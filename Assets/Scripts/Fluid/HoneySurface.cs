using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(HoneySimulation))]
public class HoneySurface : MonoBehaviour
{
    [SerializeField] private Material surfaceMaterial;// material using the shader
    [SerializeField] private float areaSize = 16f; 
    [SerializeField] private int resolution = 256;
    [SerializeField] private float blobRadius = 0.45f;
    [SerializeField] private int smoothing = 2;
    [SerializeField] private float heightOffset = 0.01f; 

    HoneySimulation sim;
    Texture2D tex;
    float[] amount, temp;
    Transform quad;

    void Start()
    {
        sim = GetComponent<HoneySimulation>();
        amount = new float[resolution * resolution];
        temp = new float[resolution * resolution];
        tex = new Texture2D(resolution, resolution, TextureFormat.RFloat, false, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "HoneySurface";
        Destroy(go.GetComponent<Collider>());
        quad = go.transform;
        quad.rotation = Quaternion.Euler(90f, 0f, 0f);

        var mat = new Material(surfaceMaterial);
        mat.SetTexture("_HeightTex", tex);
        var rend = go.GetComponent<MeshRenderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        Vector3[] pos = sim.Positions;
        int live = sim.LiveCount;
        if (pos == null || live == 0) { quad.gameObject.SetActive(false); return; }
        quad.gameObject.SetActive(true);

        // 1. centre the grid on the blob, snapped to whole cells so the honey doesn't shimmer
        float cell = areaSize / resolution;
        Vector3 c = Vector3.zero;
        for (int i = 0; i < live; i++) c += pos[i];
        c /= live;
        c.x = Mathf.Round(c.x / cell) * cell;
        c.z = Mathf.Round(c.z / cell) * cell;
        float originX = c.x - areaSize * 0.5f, originZ = c.z - areaSize * 0.5f;

        // 2. every droplet adds a soft bump: 1 at its centre, fading to 0 at blobRadius
        System.Array.Clear(amount, 0, amount.Length);
        float r = blobRadius / cell, r2 = r * r;
        int reach = Mathf.CeilToInt(r);
        int minX = resolution, maxX = -1, minZ = resolution, maxZ = -1;  // area that got honey
        for (int i = 0; i < live; i++)
        {
            float px = (pos[i].x - originX) / cell - 0.5f;   // cell centres sit at +0.5
            float pz = (pos[i].z - originZ) / cell - 0.5f;
            int cx = Mathf.RoundToInt(px), cz = Mathf.RoundToInt(pz);
            int x0 = Mathf.Max(cx - reach, 0), x1 = Mathf.Min(cx + reach, resolution - 1);
            int z0 = Mathf.Max(cz - reach, 0), z1 = Mathf.Min(cz + reach, resolution - 1);
            minX = Mathf.Min(minX, x0); maxX = Mathf.Max(maxX, x1);
            minZ = Mathf.Min(minZ, z0); maxZ = Mathf.Max(maxZ, z1);
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x - px, dz = z - pz;
                float t = 1f - (dx * dx + dz * dz) / r2;
                if (t > 0f) amount[z * resolution + x] += t * t;
            }
        }
        if (maxX >= 0) Smooth(minX, maxX, minZ, maxZ);
        tex.SetPixelData(amount, 0);
        tex.Apply(false);

        // 3. put the quad on the floor under the blob
        quad.position = new Vector3(c.x, sim.FloorY + heightOffset, c.z);
        quad.localScale = new Vector3(areaSize, areaSize, 1f);
    }

    void Smooth(int minX, int maxX, int minZ, int maxZ)
    {
        int res = resolution;
        minX = Mathf.Max(minX - smoothing, 1); maxX = Mathf.Min(maxX + smoothing, res - 2);
        minZ = Mathf.Max(minZ - smoothing, 1); maxZ = Mathf.Min(maxZ + smoothing, res - 2);
        for (int pass = 0; pass < smoothing; pass++)
        {
            for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++)
            {
                int k = z * res + x;
                temp[k] = 0.25f * amount[k - 1] + 0.5f * amount[k] + 0.25f * amount[k + 1];
            }
            for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++)
            {
                int k = z * res + x;
                amount[k] = 0.25f * temp[k - res] + 0.5f * temp[k] + 0.25f * temp[k + res];
            }
        }
    }
}