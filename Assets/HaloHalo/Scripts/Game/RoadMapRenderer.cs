using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush
{
    public static class RoadMapRenderer
    {
        public static readonly Color RoadColor = new Color(1f, 0.95f, 0.82f);
        public static readonly Color OutlineColor = new Color(0.1f, 0.05f, 0.16f);
        public static readonly Color ShadowColor = new Color(0f, 0f, 0f, 1f);
        const float BakeDepth = -6000f;

        public static Rect MapArea(IList<Vector3> points, float halfWidth)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var p in points)
            {
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z);
                maxZ = Mathf.Max(maxZ, p.z);
            }
            float side = Mathf.Max(maxX - minX, maxZ - minZ);
            side += halfWidth * 4f + side * 0.12f;
            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            return new Rect(cx - side * 0.5f, cz - side * 0.5f, side, side);
        }

        public static Vector2 ToUv(Rect area, Vector3 world)
        {
            return new Vector2(Mathf.InverseLerp(area.xMin, area.xMax, world.x), Mathf.InverseLerp(area.yMin, area.yMax, world.z));
        }

        public static Texture2D Bake(IList<Vector3> points, bool closed, float halfWidth, int size, Material unlitSource, out Rect area)
        {
            area = MapArea(points, halfWidth);
            if (points.Count < 2) return null;
            var root = new GameObject("RoadMapBake") { hideFlags = HideFlags.HideAndDontSave };
            var created = new List<Object>();
            float side = area.width;
            float outlineWidth = halfWidth * 2f + side * 0.03f;
            float roadWidth = halfWidth * 1.7f + side * 0.012f;
            Vector3 shadowOffset = new Vector3(side * 0.008f, 0f, -side * 0.008f);
            Ribbon(root.transform, "Shadow", points, closed, outlineWidth, shadowOffset + Vector3.up * (BakeDepth - 2f), ShadowColor, unlitSource, created);
            Ribbon(root.transform, "Outline", points, closed, outlineWidth, Vector3.up * BakeDepth, OutlineColor, unlitSource, created);
            Ribbon(root.transform, "Road", points, closed, roadWidth, Vector3.up * (BakeDepth + 2f), RoadColor, unlitSource, created);

            var camGo = new GameObject("RoadMapCamera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = side * 0.5f;
            cam.transform.SetPositionAndRotation(new Vector3(area.center.x, BakeDepth + 50f, area.center.y), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = ~0;
            cam.enabled = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            var rt = new RenderTexture(size, size, 16, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "RoadMapRT" };
            rt.Create();
            cam.targetTexture = rt;
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "RoadMap", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            texture.Apply(true);
            RenderTexture.active = previous;
            cam.targetTexture = null;
            rt.Release();
            Destroy(rt);
            Destroy(camGo);
            foreach (var o in created) Destroy(o);
            Destroy(root);
            return texture;
        }

        static void Destroy(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        static void Ribbon(Transform parent, string name, IList<Vector3> points, bool closed, float width, Vector3 offset, Color color, Material source, List<Object> created)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int count = points.Count;
            float half = width * 0.5f;
            int segments = closed ? count : count - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = Flat(points[i]);
                Vector3 b = Flat(points[(i + 1) % count]);
                Vector3 dir = b - a;
                if (dir.sqrMagnitude < 0.0001f) continue;
                Vector3 right = Vector3.Cross(Vector3.up, dir.normalized) * half;
                int start = vertices.Count;
                vertices.Add(a - right);
                vertices.Add(a + right);
                vertices.Add(b - right);
                vertices.Add(b + right);
                triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
            }
            const int discSides = 14;
            for (int i = 0; i < count; i++)
            {
                Vector3 c = Flat(points[i]);
                int center = vertices.Count;
                vertices.Add(c);
                for (int s = 0; s < discSides; s++)
                {
                    float angle = s / (float)discSides * Mathf.PI * 2f;
                    vertices.Add(c + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * half);
                }
                for (int s = 0; s < discSides; s++)
                {
                    triangles.Add(center);
                    triangles.Add(center + 1 + (s + 1) % discSides);
                    triangles.Add(center + 1 + s);
                }
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(parent, false);
            go.transform.position = offset;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            material.SetTexture("_BaseMap", Texture2D.whiteTexture);
            material.SetFloat("_Cull", 0f);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            created.Add(mesh);
            created.Add(material);
        }

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        public static void DrawDisc(Texture2D texture, Vector2 uv, float radius, Color fill, Color outline)
        {
            int size = texture.width;
            int cx = Mathf.RoundToInt(uv.x * size);
            int cy = Mathf.RoundToInt(uv.y * size);
            int r = Mathf.CeilToInt(radius + 2f);
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d > radius + 2f) continue;
                    Color c = d <= radius ? fill : outline;
                    texture.SetPixel(x, y, c);
                }
            }
        }

        public static void DrawChecker(Texture2D texture, Vector2 uv, float half)
        {
            int size = texture.width;
            int cx = Mathf.RoundToInt(uv.x * size);
            int cy = Mathf.RoundToInt(uv.y * size);
            int h = Mathf.CeilToInt(half);
            int cell = Mathf.Max(2, h / 2);
            for (int y = -h - 2; y <= h + 2; y++)
            {
                for (int x = -h - 2; x <= h + 2; x++)
                {
                    int px = cx + x;
                    int py = cy + y;
                    if (px < 0 || py < 0 || px >= size || py >= size) continue;
                    bool border = Mathf.Abs(x) > h || Mathf.Abs(y) > h;
                    bool dark = ((x + h) / cell + (y + h) / cell) % 2 == 0;
                    texture.SetPixel(px, py, border ? OutlineColor : dark ? new Color(0.1f, 0.1f, 0.12f) : Color.white);
                }
            }
        }
    }
}
