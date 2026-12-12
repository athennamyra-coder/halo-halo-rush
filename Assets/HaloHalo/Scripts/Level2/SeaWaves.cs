using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SeaWaves : MonoBehaviour
    {
        public float size = 1400f;
        public int resolution = 160;
        public float amplitude = 0.22f;
        public float wavelength = 32f;
        public float speed = 0.9f;
        public float detail = 0.05f;
        public Vector2 direction = new Vector2(0.6f, 0.8f);
        public float textureScroll = 0.012f;

        Mesh mesh;
        Vector3[] baseVertices;
        Vector3[] vertices;
        Material material;
        float updateTimer;

        void Awake()
        {
            mesh = BuildGrid(size, resolution);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            baseVertices = mesh.vertices;
            vertices = mesh.vertices;
            material = GetComponent<MeshRenderer>().material;
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }

        public static Mesh BuildGrid(float size, int resolution)
        {
            var mesh = new Mesh { name = "SeaGrid" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            int n = resolution + 1;
            var verts = new Vector3[n * n];
            var uvs = new Vector2[n * n];
            var tris = new int[resolution * resolution * 6];
            float half = size * 0.5f;
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)resolution;
                    float v = z / (float)resolution;
                    verts[z * n + x] = new Vector3(-half + u * size, 0f, -half + v * size);
                    uvs[z * n + x] = new Vector2(u * size / 20f, v * size / 20f);
                }
            }
            int t = 0;
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    int i = z * n + x;
                    tris[t++] = i;
                    tris[t++] = i + n;
                    tris[t++] = i + 1;
                    tris[t++] = i + 1;
                    tris[t++] = i + n;
                    tris[t++] = i + n + 1;
                }
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, 4f, size));
            return mesh;
        }

        void Update()
        {
            float time = Time.time * speed;
            if (material) material.SetTextureOffset("_BaseMap", new Vector2(time * textureScroll, time * textureScroll * 0.6f));
            updateTimer -= Time.deltaTime;
            if (updateTimer > 0f) return;
            updateTimer = 1f / 30f;
            Vector2 dir = direction.normalized;
            float k = 2f * Mathf.PI / Mathf.Max(0.5f, wavelength);
            Vector3 origin = transform.position;
            for (int i = 0; i < baseVertices.Length; i++)
            {
                Vector3 b = baseVertices[i];
                float wx = b.x + origin.x;
                float wz = b.z + origin.z;
                float phase = (wx * dir.x + wz * dir.y) * k - time * 2f;
                float cross = (wx * dir.y - wz * dir.x) * k * 0.37f + time * 1.3f;
                float h = Mathf.Sin(phase) * amplitude + Mathf.Sin(cross) * amplitude * 0.45f + Mathf.Sin(wx * detail + time * 2.7f) * Mathf.Cos(wz * detail * 1.3f - time * 2.1f) * amplitude * 0.35f;
                vertices[i] = new Vector3(b.x, h, b.z);
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
        }
    }
}
