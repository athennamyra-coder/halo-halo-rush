using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        struct Part
        {
            public Mesh mesh;
            public Matrix4x4 matrix;
            public int material;
        }

        static Mesh primitiveSphere;
        static Mesh primitiveCylinder;
        static Mesh primitiveCapsule;

        static Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static Mesh Sphere => primitiveSphere ? primitiveSphere : (primitiveSphere = Primitive(PrimitiveType.Sphere));
        static Mesh Cylinder => primitiveCylinder ? primitiveCylinder : (primitiveCylinder = Primitive(PrimitiveType.Cylinder));
        static Mesh Capsule => primitiveCapsule ? primitiveCapsule : (primitiveCapsule = Primitive(PrimitiveType.Capsule));

        static Part P(Mesh mesh, Vector3 position, Vector3 euler, Vector3 scale, int material)
        {
            return new Part { mesh = mesh, matrix = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale), material = material };
        }

        static GameObject SaveCombined(string name, List<Part> parts, Material[] mats)
        {
            var combined = new Mesh { name = name };
            var subMeshes = new List<Mesh>();
            for (int m = 0; m < mats.Length; m++)
            {
                var instances = new List<CombineInstance>();
                foreach (var part in parts)
                {
                    if (part.material != m) continue;
                    instances.Add(new CombineInstance { mesh = part.mesh, transform = part.matrix, subMeshIndex = 0 });
                }
                var sub = new Mesh();
                sub.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                sub.CombineMeshes(instances.ToArray(), true, true);
                subMeshes.Add(sub);
            }
            var finals = new CombineInstance[subMeshes.Count];
            for (int i = 0; i < subMeshes.Count; i++) finals[i] = new CombineInstance { mesh = subMeshes[i], transform = Matrix4x4.identity };
            combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            combined.CombineMeshes(finals, false, false);
            combined.RecalculateBounds();
            combined.RecalculateTangents();
            foreach (var sub in subMeshes) Object.DestroyImmediate(sub);

            string meshPath = MeshesDir + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing) AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(combined, meshPath);

            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = combined;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = mats;
            string prefabPath = PrefabsDir + "/Ingredients/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static Mesh BananaMesh()
        {
            string path = MeshesDir + "/BananaFruit.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) AssetDatabase.DeleteAsset(path);
            int rings = 18;
            int sides = 10;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float arc = 100f * Mathf.Deg2Rad;
            float radius = 0.55f;
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float angle = -arc * 0.5f + arc * t;
                Vector3 center = new Vector3(Mathf.Sin(angle) * radius, -Mathf.Cos(angle) * radius + radius, 0f);
                Vector3 tangent = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 normalAxis = Vector3.Cross(tangent, Vector3.forward).normalized;
                float thickness = 0.11f * Mathf.Pow(Mathf.Sin(Mathf.Clamp(t, 0.03f, 0.97f) * Mathf.PI), 0.55f);
                if (t > 0.92f) thickness = Mathf.Max(thickness, 0.035f);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    float facet = 1f + 0.08f * Mathf.Cos(a * 5f);
                    Vector3 dir = (normalAxis * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a)).normalized;
                    vertices.Add(center + dir * thickness * facet);
                    normals.Add(dir);
                    uvs.Add(new Vector2(t, s / (float)sides));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s;
                    int b = a + sides + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                }
            }
            var mesh = new Mesh { name = "BananaFruit" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            var test = Vector3.Cross(vertices[sides + 1] - vertices[0], vertices[1] - vertices[0]);
            if (Vector3.Dot(test, normals[0]) < 0f)
            {
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int swap = triangles[i + 1];
                    triangles[i + 1] = triangles[i + 2];
                    triangles[i + 2] = swap;
                }
                mesh.SetTriangles(triangles, 0);
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh SavedMesh(string name, Mesh source)
        {
            string path = MeshesDir + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) AssetDatabase.DeleteAsset(path);
            var copy = Object.Instantiate(source);
            copy.name = name;
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        static void CreateIngredientPrefabs()
        {
            Progress("Modelling ingredients", 0.24f);
            var random = new System.Random(42);
            float Rand(float a, float b) => a + (float)random.NextDouble() * (b - a);

            var leaf = SavedMesh("LeafPennant", MeshFactory.Pennant(0.35f, 0.8f, 0.03f));
            var cube = SavedMesh("JellyCube", MeshFactory.RoundedSlab(0.36f, 0.36f, 0.36f, 0.08f, 3));

            var pinipig = new List<Part>
            {
                P(Cylinder, new Vector3(0f, -0.18f, 0f), Vector3.zero, new Vector3(1.25f, 0.05f, 1.25f), 0),
                P(Cylinder, new Vector3(0f, -0.12f, 0f), Vector3.zero, new Vector3(1.32f, 0.03f, 1.32f), 0)
            };
            for (int i = 0; i < 26; i++)
            {
                float angle = Rand(0f, Mathf.PI * 2f);
                float distance = Mathf.Sqrt(Rand(0f, 1f)) * 0.42f;
                float height = (0.45f - distance) * 0.55f;
                pinipig.Add(P(Sphere, new Vector3(Mathf.Cos(angle) * distance, -0.08f + height + Rand(0f, 0.05f), Mathf.Sin(angle) * distance), new Vector3(Rand(0, 360), Rand(0, 360), Rand(0, 360)), new Vector3(0.16f, 0.06f, 0.11f), 1));
            }
            SaveCombined("Ingredient_Pinipig", pinipig, new[] { M("M_Bilao"), M("M_Pinipig") });

            var nata = new List<Part>
            {
                P(Cylinder, new Vector3(0f, -0.05f, 0f), Vector3.zero, new Vector3(0.95f, 0.36f, 0.95f), 2),
                P(Cylinder, new Vector3(0f, 0.33f, 0f), Vector3.zero, new Vector3(0.88f, 0.03f, 0.88f), 1)
            };
            Vector3[] cubeSpots =
            {
                new Vector3(-0.17f, 0.42f, -0.1f), new Vector3(0.19f, 0.44f, 0.05f), new Vector3(0.0f, 0.46f, 0.2f),
                new Vector3(-0.05f, 0.7f, -0.02f), new Vector3(0.12f, 0.4f, -0.22f)
            };
            foreach (var spot in cubeSpots) nata.Add(P(cube, spot, new Vector3(Rand(-25, 25), Rand(0, 90), Rand(-25, 25)), Vector3.one, 0));
            SaveCombined("Ingredient_NataDeCoco", nata, new[] { M("M_NataDeCoco"), M("M_NataSyrup"), M("M_Glass") });

            var mango = new List<Part>
            {
                P(Sphere, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 12f), new Vector3(0.72f, 1.0f, 0.62f), 0),
                P(Cylinder, new Vector3(0.05f, 0.52f, 0f), new Vector3(0f, 0f, -10f), new Vector3(0.05f, 0.08f, 0.05f), 1),
                P(leaf, new Vector3(0.08f, 0.58f, 0f), new Vector3(0f, 90f, 120f), Vector3.one, 2)
            };
            SaveCombined("Ingredient_Mango", mango, new[] { M("M_Mango"), M("M_Stem"), M("M_Leaf") });

            var ube = new List<Part>
            {
                P(Sphere, new Vector3(-0.12f, 0f, 0f), new Vector3(0f, 0f, 18f), new Vector3(1.05f, 0.55f, 0.55f), 0),
                P(Sphere, new Vector3(0.32f, 0.1f, 0.05f), new Vector3(0f, 0f, -10f), new Vector3(0.5f, 0.42f, 0.42f), 0),
                P(Cylinder, new Vector3(0.52f, 0.12f, 0.06f), new Vector3(0f, 0f, 80f), new Vector3(0.36f, 0.015f, 0.36f), 1),
                P(Cylinder, new Vector3(-0.66f, -0.14f, 0f), new Vector3(0f, 0f, 70f), new Vector3(0.03f, 0.12f, 0.03f), 2)
            };
            SaveCombined("Ingredient_Ube", ube, new[] { M("M_UbeSkin"), M("M_UbeFlesh"), M("M_Stem") });

            var bananaMesh = BananaMesh();
            var banana = new List<Part>
            {
                P(bananaMesh, new Vector3(-0.1f, -0.3f, 0f), new Vector3(0f, 0f, -8f), Vector3.one, 0),
                P(bananaMesh, new Vector3(0.02f, -0.28f, 0.12f), new Vector3(-12f, 18f, 4f), Vector3.one * 0.96f, 0),
                P(bananaMesh, new Vector3(0.04f, -0.27f, -0.12f), new Vector3(12f, -18f, 6f), Vector3.one * 0.94f, 0),
                P(Cylinder, new Vector3(0.36f, -0.04f, 0f), new Vector3(0f, 0f, -40f), new Vector3(0.09f, 0.1f, 0.09f), 1)
            };
            SaveCombined("Ingredient_Banana", banana, new[] { M("M_Banana"), M("M_Stem") });
            AssetDatabase.SaveAssets();
        }
    }
}
