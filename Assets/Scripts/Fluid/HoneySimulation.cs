using System.Collections.Generic;
using NetworkController;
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
    [Range(0, 1)] [SerializeField] private float wallFriction = 0.05f;
    
    [Header("Collisions")]
    public LayerMask collisionMask = ~0;
    public bool pushRigidbodies = true;
    public float dropletMass = 0.02f;
    
    
    [Header("Trail")]
    [SerializeField] private bool leaveTrail = true;
    [SerializeField] private float dropEvery = 1.5f;//meters traveled
    [Range(0, 1)] [SerializeField] private float clumpChance = 0.9f;
    [SerializeField] private int clumpMin = 2, clumpMax = 5;
    [Range(0, 1)] [SerializeField] private float clumpTightness = 0.6f;
    [SerializeField] private float trailSpacing = 0.4f;
    [SerializeField] private Material trailMaterial;
    [SerializeField] private bool renderLiveDroplets = false;
    
    [SerializeField] private float settleTime = 1.5f;
    
    
    [Header("Input")]
    [SerializeField] private ControllerStateBuffer _controllerStateBuffer;
    [SerializeField] private int playerId;
    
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
    [SerializeField] private float collisionRadius = 0.2f; 
    float CollisionRadius => collisionRadius;
    
    public float FloorHeight => floorY + dropletSize * 0.25f;
    
    int live;
    public int LiveCount => live; // amount of honey still left
    public Vector3[] Positions => pos;   // [0, LiveCount) = blob, the rest = trail
    public float FloorY => floorY;
    
    // COUNTING SCORE
    int total; // droplets still in use (blob + trail); the rest are collected/gone
    int collected;
    public int CollectedCount => collected;
    
    public int TrailCount => total - live; // honey lost to trail
    float travelled; Vector3 lastCenter; bool hasLastCenter;
    
    readonly HashSet<Vector2Int> trailCells = new();
    readonly Dictionary<int, int> rearmost = new();
    readonly List<int> toPin = new();
    readonly List<int> clump = new();
    float nextDrop = -1f;
    
    
    public bool IsEmpty => live == 0;
    
    public void Move(Vector2 input)
    {
        if (Time.timeSinceLevelLoad < settleTime) { moveTarget = 0f; return; }
        
        Vector2 ip = playerId == 1 ? _controllerStateBuffer.Player1Tilt : _controllerStateBuffer.Player2Tilt;
        // TODO: CHANGE BACK TO PHONE INPUT
        // Vector3 dir = new Vector3(ip.x, 0f, -ip.y);
        
        
        Vector3 dir = new Vector3(input.x, 0f, input.y);

        moveTarget = moveSpeed * Mathf.Clamp01(dir.magnitude);
        moveDir = dir.normalized;
    }

    void Start()
    {
        int n = dropletCount;
        live = n;
        total = n;
        
        drops = new Transform[n];
        pos = new Vector3[n]; prev = new Vector3[n]; vel = new Vector3[n]; velChange = new Vector3[n];
        density = new float[n]; nearDensity = new float[n];

        int honeyLayer = LayerMask.NameToLayer("Honey");
        Physics.IgnoreLayerCollision(honeyLayer, honeyLayer);
        
        var probeGo = new GameObject("HoneyProbe") { layer = honeyLayer };
        probeGo.transform.position = new Vector3(0f, -10000f, 0f);
        probe = probeGo.AddComponent<SphereCollider>();
        probe.isTrigger = true;
        
        // spawn a cube of droplets above this object
        int side = Mathf.CeilToInt(Mathf.Pow(n, 1f / 3f));
        for (int i = 0; i < n; i++)
        {
            Vector3 grid = new Vector3(i % side, (i / side) % side, i / (side * side)) * 0.17f;
            pos[i] = transform.position + grid + Random.insideUnitSphere * 0.01f;

            
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.SetParent(transform);
            
            go.layer = honeyLayer;
            go.GetComponent<Collider>().isTrigger = true;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            
            go.transform.localScale = Vector3.one * dropletSize;
            if (material) go.GetComponent<Renderer>().sharedMaterial = material;
            go.GetComponent<Renderer>().enabled = renderLiveDroplets; // TRIGGER IF WE WANT TO SEE ACTUAL PARTICLES
            drops[i] = go.transform;
        }
    }

    void Update()
    {
        timeBank = Mathf.Min(timeBank + Time.deltaTime, 4 * dt); // max 4 steps per frame
        while (timeBank >= dt)
        {
            Step();
            LayTrail();
            timeBank -= dt;
        }
        for (int i = 0; i < live; i++)
        {
            drops[i].position = pos[i];
        }
    }

    void Step()
    {
        int n = live;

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
        float floor = FloorHeight;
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
            float friction = normal.y > 0.6f ? floorFriction : wallFriction; // floor-like vs wall-like surface
            Vector3 newV = slide * (1f - friction) + Mathf.Max(intoWall, 0f) * normal + surfaceVel;

            if (pushRigidbodies && rb != null && !rb.isKinematic)
                rb.AddForceAtPosition((v - newV) * dropletMass, pos[i], ForceMode.Impulse);

            // since velocity is computed after this function, this sets it indirectly
            prev[i] = pos[i] - newV * dt;
        }
    }
    
        void LayTrail()
    {
        if (!leaveTrail || moveTarget <= 0f || live == 0) { hasLastCenter = false; return; }
 
        Vector3 center = Center();
        if (hasLastCenter) { Vector3 d = center - lastCenter; d.y = 0f; travelled += d.magnitude; }
        lastCenter = center; hasLastCenter = true;
 
        if (nextDrop < 0f) nextDrop = dropEvery * Random.Range(0.5f, 1.5f);
        if (travelled < nextDrop) return;
        travelled = 0f;
        nextDrop = dropEvery * Random.Range(0.5f, 1.5f);
 
        // candidates: rearmost floor droplet in each lane across the blob
        Vector3 side = new Vector3(-moveDir.z, 0f, moveDir.x);
        float touch = FloorHeight + 0.03f;
        rearmost.Clear();
        for (int i = 0; i < live; i++)
        {
            if (pos[i].y > touch) continue;
            int lane = Mathf.FloorToInt(Vector3.Dot(pos[i], side) / trailSpacing);
            if (!rearmost.TryGetValue(lane, out int best) || Vector3.Dot(pos[i], moveDir) < Vector3.Dot(pos[best], moveDir))
                rearmost[lane] = i;
        }
        if (rearmost.Count == 0) return;
        toPin.Clear();
        toPin.AddRange(rearmost.Values);
        int seed = toPin[Random.Range(0, toPin.Count)];
 
        var cell = new Vector2Int(Mathf.FloorToInt(pos[seed].x / trailSpacing), Mathf.FloorToInt(pos[seed].z / trailSpacing));
        if (!trailCells.Add(cell)) return; //already drop here
 
        // single droplet, or the seed plus its nearest floor neighbours
        int size = Random.value < clumpChance ? Random.Range(clumpMin, clumpMax + 1) : 1;
        Vector3 spot = pos[seed];
        clump.Clear();
        for (int i = 0; i < live; i++) if (pos[i].y <= touch) clump.Add(i);
        clump.Sort((x, y) => (pos[x] - spot).sqrMagnitude.CompareTo((pos[y] - spot).sqrMagnitude));
        if (clump.Count > size) clump.RemoveRange(size, clump.Count - size);
 
        clump.Sort();
        for (int k = clump.Count - 1; k >= 0; k--) Pin(clump[k], spot); // highest index first keeps the others valid
        lastCenter = Center();
    }
 
    void Pin(int i, Vector3 spot)
    {
        live--;
        Swap(i, live);
        Vector3 p = Vector3.Lerp(pos[live], spot, clumpTightness);
        Transform t = drops[live];
        t.position = new Vector3(p.x, floorY + dropletSize * 0.1f, p.z);
        t.localScale = new Vector3(dropletSize * 1.6f, dropletSize * 0.2f, dropletSize * 1.6f); // flat splat
        // render the splats
        var rend = t.GetComponent<Renderer>();
        rend.enabled = true;
        if (trailMaterial) rend.sharedMaterial = trailMaterial;
        
        t.GetComponent<Collider>().enabled = false; // splats no longer trigger the terrain or the pot
    }
 
    void Swap(int a, int b)
    {
        (pos[a], pos[b]) = (pos[b], pos[a]);
        (prev[a], prev[b]) = (prev[b], prev[a]);
        (vel[a], vel[b]) = (vel[b], vel[a]);
        (drops[a], drops[b]) = (drops[b], drops[a]);
    }
 
    public bool Collect(Transform droplet)
    {
        for (int i = 0; i < live; i++)
        {
            if (drops[i] != droplet) continue;
            live--;  Swap(i, live); 
            total--; Swap(live, total);
            drops[total].gameObject.SetActive(false);
            collected++;
            return true;
        }
        return false;
    }
    
    public bool DropDroplet(Transform droplet)
    {
        for (int i = 0; i < live; i++)
        {
            if (drops[i] != droplet) continue;
            Pin(i, pos[i]);
            return true;
        }
        return false;
    }
    
    Vector3 Center()
    {
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < live; i++) sum += pos[i];
        return sum / live;
    }

    public void ChangeSpeed(float minus)
    {
        this.moveSpeed -= minus;
    }
    public void ChangeAcceleration(float minus)
    {
        this.moveAcceleration += minus;
    }
}
