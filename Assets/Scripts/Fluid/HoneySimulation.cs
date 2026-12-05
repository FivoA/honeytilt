using UnityEngine;

public class HoneySimulation : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private int dropletCount = 1000;
    [SerializeField] private Material material;
    [SerializeField] private float dropletSize = 0.28f;
    [SerializeField] private float floorY = 0f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f; // m/s
    [SerializeField] private float moveAcceleration = 20f;

    [Header("Honey feel")]
    [SerializeField] private float radius = 0.35f; // kernel distance
    [SerializeField] private float restDensity = 7f;
    [SerializeField] private float stiffness = 150f;
    [Range(0, 1)] [SerializeField] private float cohesion = 0.1f;  // pull between droplets; lower= more spread
    [SerializeField] private float nearStiffness = 600f;
    [SerializeField] private float viscosity = 40f;
    [Range(0, 1)] [SerializeField] private float shear = 0.35f;
    [Range(0, 1)] [SerializeField] private float floorFriction = 0.3f;

    
    [Header("Collisions")]
    public LayerMask collisionMask = ~0;
    public bool pushRigidbodies = true;
    public float dropletMass = 0.02f;
    
    const float dt = 1f / 120f;

    Transform[] drops;
    Vector3[] pos, prev, vel, velChange;
    float[] density, nearDensity;
    int[] pairA = new int[0], pairB = new int[0];
    int pairCount;
    Vector3 moveDir;
    float moveTarget, timeBank;
    // collision stuff
    SphereCollider probe;
    readonly Collider[] hits = new Collider[8];
    float CollisionRadius => dropletSize * 0.25f;
    
    public void Move(Vector2 input)
    {
        Vector3 dir = new Vector3(input.x, 0f, input.y);
        moveTarget = moveSpeed * Mathf.Clamp01(dir.magnitude);
        moveDir = dir.normalized;
    }

    void Start()
    {
        int n = dropletCount;
        drops = new Transform[n];
        pos = new Vector3[n]; prev = new Vector3[n]; vel = new Vector3[n]; velChange = new Vector3[n];
        density = new float[n]; nearDensity = new float[n];

        int honeyLayer = LayerMask.NameToLayer("Honey");
        
        var probeGo = new GameObject("HoneyProbe") { layer = honeyLayer };
        probeGo.transform.position = new Vector3(0f, -10000f, 0f);
        probe = probeGo.AddComponent<SphereCollider>();
        probe.isTrigger = true;
        
        // spawn a cube of droplets above this object
        int side = Mathf.CeilToInt(Mathf.Pow(n, 1f / 3f));
        for (int i = 0; i < n; i++)
        {
            Vector3 grid = new Vector3(i % side, (i / side) % side, i / (side * side)) * 0.08f;
            pos[i] = transform.position + grid + Random.insideUnitSphere * 0.01f;

            
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.SetParent(transform);
            
            go.layer = honeyLayer;
            go.GetComponent<Collider>().isTrigger = true;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            
            go.transform.localScale = Vector3.one * dropletSize;
            if (material) go.GetComponent<Renderer>().sharedMaterial = material;
            drops[i] = go.transform;
        }
    }

    void Update()
    {
        timeBank = Mathf.Min(timeBank + Time.deltaTime, 4 * dt); // max 4 steps per frame
        while (timeBank >= dt)
        {
            Step(); 
            timeBank -= dt;
        }
        for (int i = 0; i < drops.Length; i++)
        {
            drops[i].position = pos[i];
        }
    }

    void Step()
    {
        int n = pos.Length;

        // 1. gravity + controls
        for (int i = 0; i < n; i++)
        {
            vel[i].y -= 9.81f * dt;
            float along = vel[i].x * moveDir.x + vel[i].z * moveDir.z;
            if (along < moveTarget) vel[i] += moveDir * Mathf.Min(moveAcceleration * dt, moveTarget - along);
        }

        // 2. find neighbour pairs
        pairCount = 0;
        float r2 = radius * radius;
        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                if ((pos[j] - pos[i]).sqrMagnitude >= r2) continue;
                if (pairCount == pairA.Length)
                {
                    System.Array.Resize(ref pairA, pairCount * 2 + 256);
                    System.Array.Resize(ref pairB, pairCount * 2 + 256);
                }
                pairA[pairCount] = i;
                pairB[pairCount] = j;
                pairCount++;
            }
        }

        // 3. damp approaching droplets + blend toward neighbours' velocity
        System.Array.Clear(velChange, 0, n);
        System.Array.Clear(density, 0, n); // used as weight sum here
        for (int p = 0; p < pairCount; p++)
        {
            int i = pairA[p], j = pairB[p];
            Vector3 r = pos[j] - pos[i];
            float d = r.magnitude;
            if (d < 1e-5f) continue;
            float w = 1f - d / radius;
            Vector3 dir = r / d;
            float u = Vector3.Dot(vel[i] - vel[j], dir);
            if (u > 0f)
            {
                float impulse = Mathf.Min(dt * w * (viscosity * u + 2f * u * u), u) * 0.5f;
                vel[i] -= dir * impulse; 
                vel[j] += dir * impulse;
            }
            Vector3 dv = (vel[j] - vel[i]) * w;
            velChange[i] += dv; 
            velChange[j] -= dv;
            density[i] += w; 
            density[j] += w;
        }
        for (int i = 0; i < n; i++)
        {
            if (density[i] > 0f)
            {
                vel[i] += velChange[i] * (shear / density[i]);
            }
            vel[i] /= 1f + dt; //damping a bit 
            prev[i] = pos[i];
            pos[i] += vel[i] * dt;
        }

        // 4. push apart when crowded, pull together when sparse
        System.Array.Clear(density, 0, n);
        System.Array.Clear(nearDensity, 0, n);
        for (int p = 0; p < pairCount; p++)
        {
            int i = pairA[p], j = pairB[p];
            float q = Mathf.Max(0f, 1f - (pos[j] - pos[i]).magnitude / radius);
            density[i] += q * q; 
            density[j] += q * q;
            nearDensity[i] += q * q * q; 
            nearDensity[j] += q * q * q;
        }
        for (int p = 0; p < pairCount; p++)
        {
            int i = pairA[p], j = pairB[p];
            Vector3 r = pos[j] - pos[i];
            float d = r.magnitude;
            if (d >= radius || d < 1e-5f) continue;
            float q = 1f - d / radius;
            float pressure = stiffness * ((density[i] + density[j]) * 0.5f - restDensity);
            if (pressure < 0f) pressure *= cohesion; // damp pull so it spreads
            float nearPressure = nearStiffness * (nearDensity[i] + nearDensity[j]) * 0.5f;
            float push = Mathf.Clamp(dt * dt * (pressure * q + nearPressure * q * q), -radius * 0.5f, radius * 0.5f);
            Vector3 offset = r * (0.5f * push / d);
            pos[i] -= offset; 
            pos[j] += offset;
        }

        // 5. floor and finally new vel
        float floor = floorY + dropletSize * 0.25f;
        for (int i = 0; i < n; i++)
        {
            if (pos[i].y < floor)
            {
                pos[i].y = floor;
                Vector3 v = (pos[i] - prev[i]) / dt;
                v.y = Mathf.Max(v.y, 0f);
                v.x *= 1f - floorFriction; 
                v.z *= 1f - floorFriction;
                prev[i] = pos[i] - v * dt;
            }
            CollideWithLevel(i);
            vel[i] = (pos[i] - prev[i]) / dt;
        }
    }
    void CollideWithLevel(int i)
    {
        probe.radius = CollisionRadius;
        int mask = collisionMask & ~(1 << probe.gameObject.layer);
        int count = Physics.OverlapSphereNonAlloc(pos[i], CollisionRadius, hits, mask, QueryTriggerInteraction.Ignore);
        for (int h = 0; h < count; h++)
        {
            Collider c = hits[h];
            if (!Physics.ComputePenetration(probe, pos[i], Quaternion.identity,
                    c, c.transform.position, c.transform.rotation,
                    out Vector3 normal, out float depth)) continue;
            
            pos[i] += normal * depth;

            // velocity relative to surface
            Rigidbody rb = c.attachedRigidbody;
            Vector3 surfaceVel = rb != null ? rb.GetPointVelocity(pos[i]) : Vector3.zero;
            Vector3 v = (pos[i] - prev[i]) / dt;
            Vector3 rel = v - surfaceVel;
            float intoWall = Vector3.Dot(rel, normal);
            Vector3 slide = rel - intoWall * normal;
            Vector3 newV = slide * (1f - floorFriction) + Mathf.Max(intoWall, 0f) * normal + surfaceVel;

            if (pushRigidbodies && rb != null && !rb.isKinematic)
                rb.AddForceAtPosition((v - newV) * dropletMass, pos[i], ForceMode.Impulse);

            // since velocity is computed after this function, this sets it indirectly
            prev[i] = pos[i] - newV * dt;
        }
    }
}