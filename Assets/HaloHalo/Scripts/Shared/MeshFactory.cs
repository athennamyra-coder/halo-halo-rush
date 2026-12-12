using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public static class MeshFactory
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static Mesh RoundedSlab(float width, float height, float depth, float radius, int cornerSegments = 6)
        {
            string key = "slab" + width + "_" + height + "_" + depth + "_" + radius + "_" + cornerSegments;
            if (cache.TryGetValue(key, out var cached) && cached) return cached;

            radius = Mathf.Min(radius, Mathf.Min(width, height) * 0.5f - 0.001f);
            var outline = new List<Vector2>();
            Vector2 half = new Vector2(width * 0.5f - radius, height * 0.5f - radius);
            Vector2[] centers = { new Vector2(half.x, half.y), new Vector2(-half.x, half.y), new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y) };
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= cornerSegments; s++)
                {
                    float angle = (c * 90f + s * 90f / cornerSegments) * Mathf.Deg2Rad;
                    outline.Add(centers[c] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                }
            }
            var mesh = Extrude(outline, depth, width, height);
            mesh.name = "RoundedSlab";
            cache[key] = mesh;
            return mesh;
        }

        public static Mesh Star(float outerRadius, float innerRadius, float depth, int points = 5)
        {
            string key = "star" + outerRadius + "_" + innerRadius + "_" + depth + "_" + points;
            if (cache.TryGetValue(key, out var cached) && cached) return cached;
            var outline = new List<Vector2>();
            for (int i = 0; i < points * 2; i++)
            {
                float angle = (90f + i * 180f / points) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? outerRadius : innerRadius;
                outline.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r);
            }
            var mesh = ExtrudeBevelled(outline, depth, depth * 0.35f);
            mesh.name = "Star";
            cache[key] = mesh;
            return mesh;
        }

        public static Mesh Pennant(float width, float length, float thickness)
        {
            string key = "pennant" + width + "_" + length + "_" + thickness;
            if (cache.TryGetValue(key, out var cached) && cached) return cached;
            var outline = new List<Vector2>
            {
                new Vector2(width * 0.5f, 0f),
                new Vector2(width * 0.18f, -length * 0.55f),
                new Vector2(0f, -length),
                new Vector2(-width * 0.18f, -length * 0.55f),
                new Vector2(-width * 0.5f, 0f)
            };
            var mesh = Extrude(outline, thickness, width, length);
            mesh.name = "Pennant";
            cache[key] = mesh;
            return mesh;
        }

        public static Mesh Extrude(List<Vector2> outline, float depth, float uvWidth, float uvHeight)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            int n = outline.Count;
            float front = -depth * 0.5f;
            float back = depth * 0.5f;

            Vector2 centroid = Vector2.zero;
            foreach (var p in outline) centroid += p;
            centroid /= n;

            int frontCenter = vertices.Count;
            vertices.Add(new Vector3(centroid.x, centroid.y, front));
            normals.Add(Vector3.back);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                vertices.Add(new Vector3(outline[i].x, outline[i].y, front));
                normals.Add(Vector3.back);
                uvs.Add(new Vector2(outline[i].x / uvWidth + 0.5f, outline[i].y / uvHeight + 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                triangles.Add(frontCenter);
                triangles.Add(frontCenter + 1 + (i + 1) % n);
                triangles.Add(frontCenter + 1 + i);
            }

            int backCenter = vertices.Count;
            vertices.Add(new Vector3(centroid.x, centroid.y, back));
            normals.Add(Vector3.forward);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                vertices.Add(new Vector3(outline[i].x, outline[i].y, back));
                normals.Add(Vector3.forward);
                uvs.Add(new Vector2(outline[i].x / uvWidth + 0.5f, outline[i].y / uvHeight + 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                triangles.Add(backCenter);
                triangles.Add(backCenter + 1 + i);
                triangles.Add(backCenter + 1 + (i + 1) % n);
            }

            AddSides(outline, front, back, vertices, normals, uvs, triangles);

            FixWinding(vertices, normals, triangles);
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        static Mesh ExtrudeBevelled(List<Vector2> outline, float depth, float bevel)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            int n = outline.Count;
            float half = depth * 0.5f;

            var inner = new List<Vector2>();
            foreach (var p in outline) inner.Add(p * 0.78f);

            float[] zs = { -half, half };
            Vector3[] faceNormals = { Vector3.back, Vector3.forward };
            for (int side = 0; side < 2; side++)
            {
                float z = zs[side] * 1.25f;
                int center = vertices.Count;
                vertices.Add(new Vector3(0f, 0f, z));
                normals.Add(faceNormals[side]);
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < n; i++)
                {
                    vertices.Add(new Vector3(inner[i].x, inner[i].y, zs[side] + (side == 0 ? -bevel : bevel) * 0.2f));
                    normals.Add((faceNormals[side] + (Vector3)(inner[i].normalized * 0.3f)).normalized);
                    uvs.Add(inner[i] * 0.5f + Vector2.one * 0.5f);
                }
                for (int i = 0; i < n; i++)
                {
                    int a = center + 1 + i;
                    int b = center + 1 + (i + 1) % n;
                    if (side == 0) { triangles.Add(center); triangles.Add(b); triangles.Add(a); }
                    else { triangles.Add(center); triangles.Add(a); triangles.Add(b); }
                }
                int ring = vertices.Count;
                for (int i = 0; i < n; i++)
                {
                    vertices.Add(new Vector3(inner[i].x, inner[i].y, zs[side] + (side == 0 ? -bevel : bevel) * 0.2f));
                    vertices.Add(new Vector3(outline[i].x, outline[i].y, zs[side] * 0.4f));
                    Vector3 outward = new Vector3(outline[i].x, outline[i].y, 0f).normalized;
                    normals.Add((faceNormals[side] * 0.6f + outward).normalized);
                    normals.Add((faceNormals[side] * 0.3f + outward).normalized);
                    uvs.Add(inner[i] * 0.5f + Vector2.one * 0.5f);
                    uvs.Add(outline[i] * 0.5f + Vector2.one * 0.5f);
                }
                for (int i = 0; i < n; i++)
                {
                    int a0 = ring + i * 2;
                    int a1 = a0 + 1;
                    int b0 = ring + ((i + 1) % n) * 2;
                    int b1 = b0 + 1;
                    if (side == 0)
                    {
                        triangles.Add(a0); triangles.Add(b0); triangles.Add(a1);
                        triangles.Add(a1); triangles.Add(b0); triangles.Add(b1);
                    }
                    else
                    {
                        triangles.Add(a0); triangles.Add(a1); triangles.Add(b0);
                        triangles.Add(a1); triangles.Add(b1); triangles.Add(b0);
                    }
                }
            }

            AddSides(outline, -half * 0.4f, half * 0.4f, vertices, normals, uvs, triangles);

            FixWinding(vertices, normals, triangles);
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void FixWinding(List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                Vector3 face = Vector3.Cross(b - a, c - a);
                Vector3 expected = normals[triangles[i]] + normals[triangles[i + 1]] + normals[triangles[i + 2]];
                if (Vector3.Dot(face, expected) < 0f)
                {
                    int swap = triangles[i + 1];
                    triangles[i + 1] = triangles[i + 2];
                    triangles[i + 2] = swap;
                }
            }
        }

        static void AddSides(List<Vector2> outline, float front, float back, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            int n = outline.Count;
            float perimeter = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = outline[i];
                Vector2 b = outline[(i + 1) % n];
                Vector2 edge = b - a;
                Vector3 normal = new Vector3(edge.y, -edge.x, 0f).normalized;
                if (Vector2.Dot(new Vector2(normal.x, normal.y), a) < 0f) normal = -normal;
                int start = vertices.Count;
                float u0 = perimeter;
                perimeter += edge.magnitude;
                vertices.Add(new Vector3(a.x, a.y, front));
                vertices.Add(new Vector3(b.x, b.y, front));
                vertices.Add(new Vector3(b.x, b.y, back));
                vertices.Add(new Vector3(a.x, a.y, back));
                for (int k = 0; k < 4; k++) normals.Add(normal);
                uvs.Add(new Vector2(u0, 0f));
                uvs.Add(new Vector2(perimeter, 0f));
                uvs.Add(new Vector2(perimeter, 1f));
                uvs.Add(new Vector2(u0, 1f));
                Vector3 cross = Vector3.Cross(vertices[start + 1] - vertices[start], vertices[start + 3] - vertices[start]);
                if (Vector3.Dot(cross, normal) >= 0f)
                {
                    triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                    triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
                }
                else
                {
                    triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                    triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
                }
            }
        }

        public static GameObject CreateMeshObject(string name, Mesh mesh, Material material, Transform parent, bool castShadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = castShadows;
            return go;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }
    }
}

