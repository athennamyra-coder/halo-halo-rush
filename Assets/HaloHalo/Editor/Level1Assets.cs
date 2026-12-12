using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaloHaloRush.EditorTools
{
    public static partial class Level1Assets
    {
        public const string Folder = "Assets/ModAssets/Models/Level 1 Baryo sa Umaga";
        public const string Generated = Folder + "/_Generated";
        public const string RoadModel = Folder + "/update-dirt-road-through-forest/SOURCE/Dirt road scene.fbx";
        const string RoadTextures = Folder + "/update-dirt-road-through-forest/TEXTURES";
        public const string Carabao = Folder + "/carabao/Carabao with Texture/Philipines Carabao.fbx";
        public const string BahayKubo = Folder + "/bahay-kubo/02-bahay-kubo-v1.glb";
        public const string Farm = Folder + "/low-poly-farm-v2/LowPoly Farm V2.obj";
        public const string RicePotBlend = Folder + "/rice-sack-pot/RicePot.blend";
        public const string Vespa = "Assets/ModAssets/Models/vespa-kart/source/SM_VespaKart.fbx";
        const string VespaTextures = "Assets/ModAssets/Models/vespa-kart/textures";
        public const string Nalar = "Assets/ModAssets/Models/nalar-idle-2/source/Nalar Idle.fbx";
        const string NalarTextures = "Assets/ModAssets/Models/nalar-idle-2/textures";
        public const string NipaHut = "Assets/ModAssets/Models/Baryo/NipaHut/building_nipa_hut.obj";
        public const string Rocks = "Assets/ModAssets/Models/Baryo/Rocks/RocksStylized.fbx";
        public const string Rooster = "Assets/ModAssets/Models/Baryo/Rooster/Chicken2.obj";
        public const string Ps1Chicken = "Assets/ModAssets/Models/Baryo/Chicken/TheChicken.fbx";
        public const string VespaRigPrefab = Generated + "/VespaKartRig.prefab";
        public const string RicePotPrefab = Generated + "/RiceSackPot.prefab";

        public static readonly Vector3 RearWheelCenter = new Vector3(0f, 0.284f, -0.998f);
        public static readonly Vector3 SeatPoint = new Vector3(0f, 0.37f, -0.3f);
        public static readonly Vector3 LeftFootPoint = new Vector3(-0.15f, 0.14f, 0.2f);
        public static readonly Vector3 RightFootPoint = new Vector3(0.15f, 0.14f, 0.2f);
        public static readonly Vector3 LeftGripPoint = new Vector3(-0.23f, 0.6f, 0.17f);
        public static readonly Vector3 RightGripPoint = new Vector3(0.23f, 0.6f, 0.17f);
        public const float DriverScale = 1.6f;

        static readonly Dictionary<string, Material> created = new Dictionary<string, Material>();

        class RoadMaterial
        {
            public string name;
            public string diffuse;
            public string normal;
            public string opacity;
            public float smoothness;
            public bool doubleSided;
            public Color tint = Color.white;
            public float tiling = 1f;
        }

        public static void PrepareAll()
        {
            EnsureFolder(Generated);
            EnsureFolder(Generated + "/Materials");
            EnsureFolder(Generated + "/Textures");
            EnsureFolder(Generated + "/Meshes");
            PrepareRoad();
            PrepareVespa();
            PrepareNalar();
            PrepareProps();
            PrepareRicePot();
            AssetDatabase.SaveAssets();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Texture2D ConfigureTexture(string path, bool normal, int maxSize, bool alpha = false, FilterMode filter = FilterMode.Bilinear)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return null;
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type) { importer.textureType = type; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (importer.alphaIsTransparency != alpha) { importer.alphaIsTransparency = alpha; dirty = true; }
            var source = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (!normal && importer.alphaSource != source) { importer.alphaSource = source; dirty = true; }
            if (importer.filterMode != filter) { importer.filterMode = filter; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (alpha && !importer.mipMapsPreserveCoverage) { importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = 0.45f; dirty = true; }
            if (importer.anisoLevel < 4) { importer.anisoLevel = 4; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D LoadPixels(string path, int maxSize)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            if (texture.width <= maxSize && texture.height <= maxSize) return texture;
            int width = Mathf.Min(maxSize, texture.width);
            int height = Mathf.Max(1, Mathf.RoundToInt(texture.height * (width / (float)texture.width)));
            var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(texture, rt);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var resized = new Texture2D(width, height, TextureFormat.RGBA32, false);
            resized.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            resized.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(texture);
            return resized;
        }

        static string BakeAlpha(string diffusePath, string opacityPath, string name)
        {
            string output = Generated + "/Textures/" + name + "_RGBA.png";
            if (!File.Exists(output))
            {
                var diffuse = LoadPixels(diffusePath, 2048);
                var opacity = LoadPixels(opacityPath, 2048);
                var pixels = diffuse.GetPixels32();
                int w = diffuse.width;
                int h = diffuse.height;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Color o = opacity.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
                        var p = pixels[y * w + x];
                        p.a = (byte)Mathf.Clamp(Mathf.RoundToInt(o.r * 255f), 0, 255);
                        pixels[y * w + x] = p;
                    }
                }
                var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
                result.SetPixels32(pixels);
                result.Apply();
                File.WriteAllBytes(output, result.EncodeToPNG());
                Object.DestroyImmediate(diffuse);
                Object.DestroyImmediate(opacity);
                Object.DestroyImmediate(result);
                AssetDatabase.ImportAsset(output);
            }
            ConfigureTexture(output, false, 2048, true);
            return output;
        }

        static string Find(string folder, string fileName)
        {
            foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta")) continue;
                if (Path.GetFileNameWithoutExtension(file) == fileName) return file.Replace('\\', '/');
            }
            return null;
        }

        public static Material SaveMaterial(string name, Material material)
        {
            string path = Generated + "/Materials/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
            {
                existing.shader = material.shader;
                existing.CopyPropertiesFromMaterial(material);
                existing.shaderKeywords = material.shaderKeywords;
                existing.renderQueue = material.renderQueue;
                Object.DestroyImmediate(material);
                EditorUtility.SetDirty(existing);
                created[name] = existing;
                return existing;
            }
            AssetDatabase.CreateAsset(material, path);
            created[name] = material;
            return material;
        }

        public static Material Get(string name)
        {
            if (created.TryGetValue(name, out var material) && material) return material;
            return AssetDatabase.LoadAssetAtPath<Material>(Generated + "/Materials/" + name + ".mat");
        }

        public static Material MakeLit(string name, Texture albedo, Texture normal, float smoothness, bool cutout, bool doubleSided, Color tint, float tiling = 1f, Texture metallicGloss = null, float metallic = 0f)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", tint);
            if (albedo) material.SetTexture("_BaseMap", albedo);
            if (tiling != 1f) material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            if (normal)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            if (metallicGloss)
            {
                material.SetTexture("_MetallicGlossMap", metallicGloss);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Smoothness", 1f);
            }
            else
            {
                material.SetFloat("_Smoothness", smoothness);
            }
            material.SetFloat("_Metallic", metallic);
            if (cutout)
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.45f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
                material.SetOverrideTag("RenderType", "TransparentCutout");
            }
            if (doubleSided)
            {
                material.SetFloat("_Cull", 0f);
                material.doubleSidedGI = true;
            }
            material.enableInstancing = true;
            return SaveMaterial(name, material);
        }

        static void Remap(string modelPath, Dictionary<string, Material> map, System.Action<ModelImporter> configure = null)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (!importer) return;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importCameras = false;
            importer.importLights = false;
            foreach (var pair in map)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            configure?.Invoke(importer);
            importer.SaveAndReimport();
        }

        static void PrepareRoad()
        {
            var specs = new List<RoadMaterial>
            {
                new RoadMaterial { name = "Dirt_Road", diffuse = "Dirt_Road_Diffuse", normal = "Dirt_Road_Normal", opacity = "Dirt_Road_Opacity", smoothness = 0.12f, tint = new Color(1.15f, 1.08f, 1f) },
                new RoadMaterial { name = "Dirt_Road_Bare", diffuse = "Dirt_Road_Bare_Diffuse", normal = "Dirt_Road_Bare_Normal", smoothness = 0.1f },
                new RoadMaterial { name = "Dirt_Road_Trails", diffuse = "Dirt_Road_Trails_Diffuse", normal = "Dirt_Road_Trails_Normal", opacity = "Dirt_Road_Trails_Opacity", smoothness = 0.12f },
                new RoadMaterial { name = "Road_Edge_Gravel_Dusty", diffuse = "Dusty_Road_Edge_Gravel_Diffuse", normal = "Dusty_Road_Edge_Gravel_Normal", opacity = "Dusty_Road_Edge_Gravel_Opacity", smoothness = 0.1f },
                new RoadMaterial { name = "Puddle_Streaks", diffuse = "Puddle_Streaks_Diffuse", normal = "Puddle_Streaks_Normal", opacity = "Puddle_Streaks_Opacity", smoothness = 0.55f },
                new RoadMaterial { name = "Mud_Pile", diffuse = "Wall_Mud_Diffuse", normal = "Wall_Mud_Normal", smoothness = 0.15f },
                new RoadMaterial { name = "Aerial_Grass", diffuse = "Aerial_Grass_Diffuse", normal = "Aerial_Grass_Normal", smoothness = 0.06f, tint = new Color(0.92f, 1f, 0.82f) },
                new RoadMaterial { name = "Grass_Close", diffuse = "Grass_Close_Diffuse", normal = "Grass_Close_Normal", smoothness = 0.06f, tint = new Color(0.92f, 1f, 0.82f) },
                new RoadMaterial { name = "Ground_Dirt", diffuse = "Ground_Dirt_Diffuse", normal = "Ground_Dirt_Normal", smoothness = 0.08f },
                new RoadMaterial { name = "Terrain_Far", diffuse = "Terrain_Far_Diffuse", smoothness = 0.05f, tint = new Color(0.9f, 1f, 0.85f) },
                new RoadMaterial { name = "Broken_Rocks", diffuse = "Broken_Rocks_Diffuse", normal = "Broken_Rocks_Normal", smoothness = 0.2f },
                new RoadMaterial { name = "Cobblestone", diffuse = "Cobblestone_Diffuse", normal = "Cobblestone_Normal", smoothness = 0.2f },
                new RoadMaterial { name = "Sloped_Rock", diffuse = "Rock_Sloped_Diffuse", normal = "Rock_Sloped_Normal", smoothness = 0.18f },
                new RoadMaterial { name = "Tall_Cliff", diffuse = "Tall_Cliff_Diffuse", normal = "Tall_Cliff_Normal", smoothness = 0.18f },
                new RoadMaterial { name = "Rock_Decal", diffuse = "Rock_Decal_Diffuse", normal = "Rock_Decal_Normal", opacity = "Rock_Decal_Opacity", smoothness = 0.15f },
                new RoadMaterial { name = "Fallen_Generic_Leaves", diffuse = "Fallen_Generic_Leaves_Diffuse", normal = "Fallen_Generic_Leaves_Normal", opacity = "Fallen_Generic_Leaves_Opacity", smoothness = 0.1f, doubleSided = true },
                new RoadMaterial { name = "Fallen_Maple_Leaves", diffuse = "Fallen_Maple_Leaves_Diffuse", normal = "Fallen_Maple_Leaves_Normal", opacity = "Fallen_Maple_Leaves_Opacity", smoothness = 0.1f, doubleSided = true },
                new RoadMaterial { name = "Grass_Vegetation_Green", diffuse = "Grass_Vegetation_Green_Diffuse", normal = "Grass_Vegetation_Green_Normal", opacity = "Grass_Vegetation_Opacity", smoothness = 0.08f, doubleSided = true },
                new RoadMaterial { name = "Grass_Vegetation_Dry", diffuse = "Grass_Vegetation_Dry_Diffuse", opacity = "Grass_Vegetation_Opacity", smoothness = 0.08f, doubleSided = true, tint = new Color(0.85f, 1f, 0.7f) },
                new RoadMaterial { name = "Forest_Bush", diffuse = "Bush_Leaves_Diffuse", normal = "Bush_Leaves_Normal", opacity = "Bush_Leaves_Opacity", smoothness = 0.1f, doubleSided = true, tint = new Color(1.2f, 1.3f, 1.05f) },
                new RoadMaterial { name = "Background_Tree_Atlas", diffuse = "Background_Tree_Atlas_Diffuse", normal = "Background_Tree_Atlas_Normal", opacity = "Background_Tree_Atlas_Opacity", smoothness = 0.1f, doubleSided = true, tint = new Color(1.25f, 1.3f, 1.1f) },
                new RoadMaterial { name = "Trunk_Birch", diffuse = "Trunk_Birch_Diffuse", normal = "Trunk_Birch_Normal", smoothness = 0.12f, tint = new Color(1.15f, 1.12f, 1.08f) },
                new RoadMaterial { name = "Trunk_Oak", diffuse = "Trunk_Oak_Diffuse", normal = "Trunk_Oak_Normal", smoothness = 0.12f, tint = new Color(1.15f, 1.12f, 1.08f) },
                new RoadMaterial { name = "Wood_Log", diffuse = "Wood_Log_Diffuse", smoothness = 0.15f },
                new RoadMaterial { name = "Wood_Fence", diffuse = "Wooden Fence Diffuse", smoothness = 0.15f },
                new RoadMaterial { name = "Metal_Fence", diffuse = "Metal_Fence_Diffuse", normal = "Metal_Fence_Normal", opacity = "Metal_Fence_Opacity", smoothness = 0.35f, doubleSided = true }
            };

            var map = new Dictionary<string, Material>();
            foreach (var spec in specs)
            {
                string diffusePath = Find(RoadTextures, spec.diffuse);
                string normalPath = string.IsNullOrEmpty(spec.normal) ? null : Find(RoadTextures, spec.normal);
                string opacityPath = string.IsNullOrEmpty(spec.opacity) ? null : Find(RoadTextures, spec.opacity);
                Texture albedo = null;
                if (diffusePath != null && opacityPath != null) albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(BakeAlpha(diffusePath, opacityPath, spec.name));
                else if (diffusePath != null) albedo = ConfigureTexture(diffusePath, false, 2048);
                Texture normal = normalPath != null ? ConfigureTexture(normalPath, true, 2048) : null;
                if (!albedo) Debug.LogWarning("Halo-Halo Rush: missing diffuse texture for " + spec.name);
                var material = MakeLit("Road_" + spec.name, albedo, normal, spec.smoothness, opacityPath != null, spec.doubleSided, spec.tint, spec.tiling);
                map[spec.name] = material;
            }
            Remap(RoadModel, map, importer =>
            {
                importer.addCollider = false;
                importer.isReadable = true;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.importAnimation = false;
            });
        }

        static void PrepareVespa()
        {
            var albedo = ConfigureTexture(VespaTextures + "/M_VespaKart_albedo.jpg", false, 2048);
            var normal = ConfigureTexture(VespaTextures + "/M_VespaKart_normal.png", true, 2048);
            var metallicGloss = BuildMetallicGloss(VespaTextures + "/M_VespaKart_metallic.jpg", VespaTextures + "/M_VespaKart_roughness.jpg", "VespaKart");
            var body = MakeLit("Vespa_Body", albedo, normal, 0.5f, false, false, Color.white, 1f, metallicGloss, 1f);
            var lights = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            lights.SetColor("_BaseColor", new Color(1f, 0.97f, 0.88f));
            lights.SetFloat("_Smoothness", 0.92f);
            lights.EnableKeyword("_EMISSION");
            lights.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.7f) * 1.4f);
            lights.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            var headlights = SaveMaterial("Vespa_Headlights", lights);
            Remap(Vespa, new Dictionary<string, Material> { { "M_VespaKart", body }, { "headlights", headlights } }, importer =>
            {
                importer.isReadable = true;
                importer.importAnimation = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
            });
            BuildVespaRig(body, headlights);
        }

        static Texture2D BuildMetallicGloss(string metallicPath, string roughnessPath, string name)
        {
            string output = Generated + "/Textures/" + name + "_MetallicGloss.png";
            if (!File.Exists(output))
            {
                var metallic = LoadPixels(metallicPath, 2048);
                var roughness = LoadPixels(roughnessPath, 2048);
                int w = metallic.width;
                int h = metallic.height;
                var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float m = metallic.GetPixel(x, y).r;
                        float r = roughness.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r;
                        float gloss = Mathf.Clamp01(1f - r) * 0.85f;
                        pixels[y * w + x] = new Color(m, m, m, gloss);
                    }
                result.SetPixels(pixels);
                result.Apply();
                File.WriteAllBytes(output, result.EncodeToPNG());
                Object.DestroyImmediate(metallic);
                Object.DestroyImmediate(roughness);
                Object.DestroyImmediate(result);
                AssetDatabase.ImportAsset(output);
                var importer = (TextureImporter)AssetImporter.GetAtPath(output);
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(output);
        }

        class Island
        {
            public List<int> vertices = new List<int>();
            public Bounds bounds;
        }

        static int Root(int[] parent, int a)
        {
            while (parent[a] != a)
            {
                parent[a] = parent[parent[a]];
                a = parent[a];
            }
            return a;
        }

        static void BuildVespaRig(Material body, Material headlights)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Vespa);
            var filter = model.GetComponentInChildren<MeshFilter>();
            var source = filter.sharedMesh;
            Matrix4x4 toRig = filter.transform.localToWorldMatrix;
            var vertices = source.vertices;
            var normals = source.normals;
            var tangents = source.tangents;
            var uv = source.uv;
            int count = vertices.Length;
            var rigVertices = new Vector3[count];
            var rigNormals = new Vector3[count];
            var rigTangents = new Vector4[count];
            for (int i = 0; i < count; i++)
            {
                rigVertices[i] = toRig.MultiplyPoint3x4(vertices[i]);
                rigNormals[i] = toRig.MultiplyVector(normals[i]).normalized;
                if (tangents.Length == count)
                {
                    Vector3 t = toRig.MultiplyVector(tangents[i]).normalized;
                    rigTangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
                }
            }

            var parent = new int[count];
            for (int i = 0; i < count; i++) parent[i] = i;
            var weld = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < count; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(vertices[i].x * 100000f), Mathf.RoundToInt(vertices[i].y * 100000f), Mathf.RoundToInt(vertices[i].z * 100000f));
                if (weld.TryGetValue(key, out int other)) parent[Root(parent, i)] = Root(parent, other);
                else weld[key] = i;
            }
            var subTriangles = new List<int[]>();
            for (int s = 0; s < source.subMeshCount; s++)
            {
                var tris = source.GetTriangles(s);
                subTriangles.Add(tris);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int a = Root(parent, tris[t]);
                    int b = Root(parent, tris[t + 1]);
                    int c = Root(parent, tris[t + 2]);
                    if (a != b) parent[a] = b;
                    c = Root(parent, c);
                    b = Root(parent, b);
                    if (c != b) parent[c] = b;
                }
            }
            var islands = new Dictionary<int, Island>();
            for (int i = 0; i < count; i++)
            {
                int r = Root(parent, i);
                if (!islands.TryGetValue(r, out var island))
                {
                    island = new Island { bounds = new Bounds(rigVertices[i], Vector3.zero) };
                    islands[r] = island;
                }
                island.vertices.Add(i);
                island.bounds.Encapsulate(rigVertices[i]);
            }

            var part = new int[count];
            Vector3 frontLeftCenter = new Vector3(-0.4f, 0.134f, 0.586f);
            Vector3 frontRightCenter = new Vector3(0.4f, 0.134f, 0.586f);
            float leftTire = 0f;
            float rightTire = 0f;
            foreach (var pair in islands)
            {
                var b = pair.Value.bounds;
                int id = 0;
                bool isRear = Mathf.Abs(b.center.y - RearWheelCenter.y) < 0.04f && Mathf.Abs(b.center.z - RearWheelCenter.z) < 0.06f && Mathf.Max(b.size.y, b.size.z) > 0.15f && Mathf.Abs(b.size.y - b.size.z) < 0.05f;
                bool isFront = Mathf.Abs(b.center.y - 0.134f) < 0.03f && Mathf.Abs(b.center.z - 0.586f) < 0.045f && Mathf.Abs(b.center.x) > 0.2f && Mathf.Abs(b.size.y - b.size.z) < 0.04f;
                if (isRear) id = 1;
                else if (isFront && b.center.x < 0f)
                {
                    id = 2;
                    if (b.size.y > leftTire) { leftTire = b.size.y; frontLeftCenter = b.center; }
                }
                else if (isFront && b.center.x > 0f)
                {
                    id = 3;
                    if (b.size.y > rightTire) { rightTire = b.size.y; frontRightCenter = b.center; }
                }
                foreach (var v in pair.Value.vertices) part[v] = id;
            }

            Vector3[] centers = { Vector3.zero, RearWheelCenter, frontLeftCenter, frontRightCenter };
            string[] names = { "VespaBody", "VespaRearWheel", "VespaFrontLeftWheel", "VespaFrontRightWheel" };
            var meshes = new Mesh[4];
            for (int p = 0; p < 4; p++)
            {
                var map = new Dictionary<int, int>();
                var pv = new List<Vector3>();
                var pn = new List<Vector3>();
                var pt = new List<Vector4>();
                var pu = new List<Vector2>();
                var subs = new List<List<int>>();
                for (int s = 0; s < subTriangles.Count; s++)
                {
                    var list = new List<int>();
                    var tris = subTriangles[s];
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (part[tris[t]] != p) continue;
                        for (int k = 0; k < 3; k++)
                        {
                            int original = tris[t + k];
                            if (!map.TryGetValue(original, out int index))
                            {
                                index = pv.Count;
                                map[original] = index;
                                pv.Add(rigVertices[original] - centers[p]);
                                pn.Add(rigNormals[original]);
                                pt.Add(rigTangents[original]);
                                pu.Add(uv.Length == count ? uv[original] : Vector2.zero);
                            }
                            list.Add(index);
                        }
                    }
                    subs.Add(list);
                }
                var mesh = new Mesh { name = names[p] };
                mesh.indexFormat = pv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(pv);
                mesh.SetNormals(pn);
                mesh.SetTangents(pt);
                mesh.SetUVs(0, pu);
                mesh.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
                mesh.RecalculateBounds();
                string path = Generated + "/Meshes/" + names[p] + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                meshes[p] = mesh;
            }

            var materials = new[] { body, headlights };
            var root = new GameObject("VespaKartRig");
            var lean = new GameObject("LeanPivot").transform;
            lean.SetParent(root.transform, false);
            AddMeshObject("Body", meshes[0], materials, lean, Vector3.zero);
            var rear = new GameObject("RearWheel").transform;
            rear.SetParent(lean, false);
            rear.localPosition = RearWheelCenter;
            AddMeshObject("RearWheelMesh", meshes[1], materials, rear, Vector3.zero);
            var leftSteer = new GameObject("FrontLeftSteer").transform;
            leftSteer.SetParent(root.transform, false);
            leftSteer.localPosition = frontLeftCenter;
            var leftSpin = new GameObject("FrontLeftSpin").transform;
            leftSpin.SetParent(leftSteer, false);
            AddMeshObject("FrontLeftMesh", meshes[2], materials, leftSpin, Vector3.zero);
            var rightSteer = new GameObject("FrontRightSteer").transform;
            rightSteer.SetParent(root.transform, false);
            rightSteer.localPosition = frontRightCenter;
            var rightSpin = new GameObject("FrontRightSpin").transform;
            rightSpin.SetParent(rightSteer, false);
            AddMeshObject("FrontRightMesh", meshes[3], materials, rightSpin, Vector3.zero);

            Transform Anchor(string name, Vector3 position, Transform parentTransform)
            {
                var anchor = new GameObject(name).transform;
                anchor.SetParent(parentTransform, false);
                anchor.localPosition = position;
                return anchor;
            }
            var seat = Anchor("SeatAnchor", SeatPoint, lean);
            var leftFoot = Anchor("LeftFootTarget", LeftFootPoint, lean);
            var rightFoot = Anchor("RightFootTarget", RightFootPoint, lean);
            var leftGrip = Anchor("LeftGripTarget", LeftGripPoint, lean);
            var rightGrip = Anchor("RightGripTarget", RightGripPoint, lean);

            var visual = root.AddComponent<VespaKartVisual>();
            visual.leanPivot = lean;
            visual.rearWheel = rear;
            visual.frontLeftSpin = leftSpin;
            visual.frontRightSpin = rightSpin;
            visual.frontLeftSteer = leftSteer;
            visual.frontRightSteer = rightSteer;
            visual.rearRadius = 0.285f;
            visual.frontRadius = Mathf.Max(0.12f, leftTire * 0.5f);

            var driverAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Nalar);
            if (driverAsset)
            {
                var driver = (GameObject)PrefabUtility.InstantiatePrefab(driverAsset, lean);
                PrefabUtility.UnpackPrefabInstance(driver, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                driver.name = "Driver_Nalar";
                driver.transform.localScale = Vector3.one * DriverScale;
                driver.transform.localPosition = SeatPoint - Vector3.up * 0.38f * DriverScale;
                driver.transform.localRotation = Quaternion.identity;
                var animator = driver.GetComponent<Animator>();
                if (!animator) animator = driver.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Generated + "/NalarIdle.controller");
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var seated = driver.AddComponent<SeatedDriver>();
                seated.animator = animator;
                seated.vespa = visual;
                Transform Bone(string boneName)
                {
                    foreach (var t in driver.GetComponentsInChildren<Transform>(true))
                        if (t.name == "mixamorig:" + boneName) return t;
                    return null;
                }
                seated.hips = Bone("Hips");
                seated.spine = Bone("Spine1");
                seated.chest = Bone("Spine2");
                seated.leftUpLeg = Bone("LeftUpLeg");
                seated.leftLeg = Bone("LeftLeg");
                seated.leftFoot = Bone("LeftFoot");
                seated.rightUpLeg = Bone("RightUpLeg");
                seated.rightLeg = Bone("RightLeg");
                seated.rightFoot = Bone("RightFoot");
                seated.leftArm = Bone("LeftArm");
                seated.leftForeArm = Bone("LeftForeArm");
                seated.leftHand = Bone("LeftHand");
                seated.rightArm = Bone("RightArm");
                seated.rightForeArm = Bone("RightForeArm");
                seated.rightHand = Bone("RightHand");
                seated.neck = Bone("Neck");
                seated.head = Bone("Head");
                seated.seat = seat;
                seated.leftFootTarget = leftFoot;
                seated.rightFootTarget = rightFoot;
                seated.leftHandTarget = leftGrip;
                seated.rightHandTarget = rightGrip;
                foreach (var skin in driver.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    skin.updateWhenOffscreen = true;
                    skin.shadowCastingMode = ShadowCastingMode.On;
                    if (skin.name == "Body") seated.referenceSkin = skin;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, VespaRigPrefab);
            Object.DestroyImmediate(root);
        }

        static void AddMeshObject(string name, Mesh mesh, Material[] materials, Transform parent, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var shared = new Material[mesh.subMeshCount];
            for (int i = 0; i < shared.Length; i++) shared[i] = materials[Mathf.Min(i, materials.Length - 1)];
            renderer.sharedMaterials = shared;
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }

        static void PrepareNalar()
        {
            var map = new Dictionary<string, Material>
            {
                { "BODY", MakeLit("Nalar_Body", ConfigureTexture(NalarTextures + "/lambert3_Diffuse.jpeg", false, 2048), null, 0.25f, false, false, Color.white) },
                { "HAIR", MakeLit("Nalar_Hair", ConfigureTexture(NalarTextures + "/lambert2_Diffuse.jpeg", false, 1024), null, 0.3f, false, true, Color.white) },
                { "EYES", MakeLit("Nalar_Eyes", ConfigureTexture(NalarTextures + "/lambert6_Diffuse.jpeg", false, 1024), null, 0.75f, false, false, Color.white) },
                { "SHOCKS", MakeLit("Nalar_Socks", ConfigureTexture(NalarTextures + "/lambert9_Diffuse.jpeg", false, 512), null, 0.15f, false, false, Color.white) },
                { "SHOES", MakeLit("Nalar_Shoes", ConfigureTexture(NalarTextures + "/lambert10_diffuse.png", false, 1024), null, 0.3f, false, false, Color.white) },
                { "CLOTHES", MakeLit("Nalar_Clothes", ConfigureTexture(NalarTextures + "/Baju.jpeg", false, 2048), null, 0.2f, false, true, Color.white) }
            };
            Remap(Nalar, map, importer =>
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
                var clips = importer.defaultClipAnimations;
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].loopTime = true;
                    clips[i].loopPose = true;
                    clips[i].name = "NalarIdle";
                }
                importer.clipAnimations = clips;
            });

            AnimationClip clip = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Nalar))
                if (asset is AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
            string controllerPath = Generated + "/NalarIdle.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)) AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var state = controller.layers[0].stateMachine.AddState("Idle");
            state.motion = clip;
            state.speed = 0.85f;
            controller.layers[0].stateMachine.defaultState = state;
        }

        static void PrepareProps()
        {
            var carabaoTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/carabao/Carabao with Texture/carabao texture.jpg");
            ConfigureTexture(AssetDatabase.GetAssetPath(carabaoTexture), false, 2048);
            var carabaoSkin = MakeLit("Carabao_Skin", carabaoTexture, null, 0.18f, false, false, new Color(0.95f, 0.92f, 0.9f));
            var carabaoHorn = MakeLit("Carabao_Horn", null, null, 0.35f, false, false, new Color(0.18f, 0.16f, 0.15f));
            Remap(Carabao, new Dictionary<string, Material> { { "Material.004", carabaoSkin }, { "Material.005", carabaoHorn } }, importer => importer.importAnimation = false);

            var palette = ConfigureTexture(Folder + "/low-poly-farm-v2/Palette.png", false, 256, false, FilterMode.Point);
            var paletteImporter = (TextureImporter)AssetImporter.GetAtPath(Folder + "/low-poly-farm-v2/Palette.png");
            if (paletteImporter.mipmapEnabled)
            {
                paletteImporter.mipmapEnabled = false;
                paletteImporter.SaveAndReimport();
            }
            var farm = MakeLit("Farm_Palette", palette, null, 0.15f, false, false, new Color(0.96f, 0.94f, 0.9f));
            var farmImporter = (ModelImporter)AssetImporter.GetAtPath(Farm);
            if (farmImporter)
            {
                var names = new HashSet<string>();
                var farmAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Farm);
                foreach (var r in farmAsset.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) if (m) names.Add(m.name);
                for (int i = 1; i <= 15; i++) names.Add("M" + i);
                names.Add("defaultMat");
                var map = new Dictionary<string, Material>();
                foreach (var n in names) map[n] = farm;
                Remap(Farm, map);
            }

            var ps1Path = "Assets/ModAssets/Models/Baryo/Chicken/Chicken1.TGA.png";
            var ps1Importer = (TextureImporter)AssetImporter.GetAtPath(ps1Path);
            if (ps1Importer)
            {
                ps1Importer.filterMode = FilterMode.Bilinear;
                ps1Importer.mipmapEnabled = true;
                ps1Importer.anisoLevel = 4;
                ps1Importer.SaveAndReimport();
            }
            var chicken = AssetDatabase.LoadAssetAtPath<Material>(HaloHaloBuilder.Root + "/Materials/M_Chicken.mat");
            if (chicken)
            {
                chicken.SetColor("_BaseColor", new Color(1f, 0.93f, 0.86f));
                chicken.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(chicken);
            }
        }

        public static bool RicePotAvailable => AssetDatabase.LoadAssetAtPath<GameObject>(RicePotBlend) != null;

        static void PrepareRicePot()
        {
            string sourceBlend = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Level 1 Baryo sa Umaga", "rice-sack-pot", "source", "RicePot.blend"));
            string targetFolder = Folder + "/rice-sack-pot";
            if (!File.Exists(Path.GetFullPath(RicePotBlend)) && File.Exists(sourceBlend) && BlenderInstalled())
            {
                EnsureFolder(targetFolder);
                File.Copy(sourceBlend, Path.GetFullPath(RicePotBlend));
                string textures = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Level 1 Baryo sa Umaga", "rice-sack-pot", "textures"));
                if (Directory.Exists(textures))
                    foreach (var file in Directory.GetFiles(textures)) File.Copy(file, Path.Combine(Path.GetFullPath(targetFolder), Path.GetFileName(file)), true);
                AssetDatabase.Refresh();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RicePotBlend);
            if (!model) return;
            var rice = MakeLit("RicePot_Rice", ConfigureTexture(targetFolder + "/rice.jpeg", false, 1024), null, 0.2f, false, false, Color.white);
            var sack = MakeLit("RicePot_Sack", ConfigureTexture(targetFolder + "/sack-5026598.png", false, 1024), null, 0.1f, false, false, Color.white);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    string n = shared[i] ? shared[i].name.ToLowerInvariant() : "";
                    shared[i] = n.Contains("rice") || n.Contains("grain") ? rice : sack;
                }
                r.sharedMaterials = shared;
            }
            foreach (var c in instance.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
            foreach (var l in instance.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
            var bounds = new Bounds(instance.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in instance.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var holder = new GameObject("RiceSackPot");
            instance.transform.SetParent(holder.transform, true);
            if (size > 0.0001f) instance.transform.localScale *= 0.9f / size;
            bounds = new Bounds(instance.transform.position, Vector3.zero);
            first = true;
            foreach (var r in instance.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            instance.transform.position -= bounds.center;
            PrefabUtility.SaveAsPrefabAsset(holder, RicePotPrefab);
            Object.DestroyImmediate(holder);
        }

        static bool BlenderInstalled()
        {
            string programFiles = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles);
            string foundation = Path.Combine(programFiles, "Blender Foundation");
            return Directory.Exists(foundation) && Directory.GetDirectories(foundation).Length > 0;
        }
    }
}
