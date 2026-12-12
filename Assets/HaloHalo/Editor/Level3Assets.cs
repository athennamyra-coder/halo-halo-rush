using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaloHaloRush.EditorTools
{
    public static class Level3Assets
    {
        public const string Folder = "Assets/Models/Level3_PalengkePanic";
        public const string Generated = Folder + "/_Generated";
        const string Materials = Generated + "/Materials";
        const string Textures = Generated + "/Textures";
        const string Meshes = Generated + "/Meshes";

        const string GasModel = Folder + "/old-gas-station/source/Gas_station_LIGHT.fbx";
        const string GasTex = Folder + "/old-gas-station/textures/";
        const string StallModel = Folder + "/low-poly-market-stall-pack/source/Pack_MarketStalls.fbx";
        const string StallTexture = Folder + "/low-poly-market-stall-pack/textures/Texture_Medieval.png";
        const string ShopModel = Folder + "/rusty-old-tropical-shop/source/teashop_lp.fbx";
        const string ShopTex = Folder + "/rusty-old-tropical-shop/textures/teashop_";
        const string CrateModel = Folder + "/low-poly-fruit-box-assets/source/fruit_box_LOW.fbx";
        const string CrateTex = Folder + "/low-poly-fruit-box-assets/textures/fruit_box_";
        const string FruitModel = Folder + "/game-ready-fruit-asset-pack/source/Fruit Pack.fbx";
        const string FruitTex = Folder + "/game-ready-fruit-asset-pack/textures/";
        const string CartModel = Folder + "/low-poly-wooden-cart/source/WoodenCart_LoPoly.obj";
        const string CartTex = Folder + "/low-poly-wooden-cart/textures/WoodenCart_LoPoly_WoodenCart_Texture_";
        const string TraysikelModel = Folder + "/lowpoly-traysikeltricycle/source/TRAYSIKEL.obj";
        const string TricycleModel = Folder + "/philippine-tricycle/source/model.gltf";
        const string JeepFolder = Folder + "/jeepney/source/jeep";
        const string JeepModel = JeepFolder + "/jeep.obj";

        public const string GasStationPrefab = Generated + "/OldGasStation.prefab";
        public static readonly string[] StallPrefabs = { Generated + "/Stall_A.prefab", Generated + "/Stall_B.prefab", Generated + "/Stall_C.prefab" };
        public const string ShopPrefab = Generated + "/SariSariShop.prefab";
        public static readonly List<string> CratePrefabs = new List<string>();
        public const string MangoPrefab = Generated + "/MangoPickup.prefab";
        public static readonly Dictionary<string, string> FruitPrefabs = new Dictionary<string, string>();
        public const string CartPrefab = Generated + "/Kariton.prefab";
        public static readonly string[] TraysikelPrefabs = { Generated + "/Traysikel_Orange.prefab", Generated + "/Traysikel_Blue.prefab", Generated + "/Traysikel_Red.prefab", Generated + "/Traysikel_Green.prefab" };
        public const string TricyclePrefab = Generated + "/PhilippineTricycle.prefab";
        public const string JeepneyPrefab = Generated + "/Jeepney.prefab";
        public static readonly string[] HousePrefabs = { Generated + "/House_1A.prefab", Generated + "/House_1B.prefab", Generated + "/House_1C.prefab", Generated + "/House_2A.prefab", Generated + "/House_2B.prefab", Generated + "/House_2C.prefab" };
        public static readonly string[] WallColors = { "L3_WallMint", "L3_WallPink", "L3_WallYellow", "L3_WallSky", "L3_WallPeach", "L3_WallLilac" };

        public const float StallHeight = 2.5f;
        public const float ShopHeight = 3.6f;
        public const float GasCanopyHeight = 4.4f;
        public const float TricycleLength = 2.5f;
        public const float JeepneyLength = 6.8f;
        public const float CartLength = 1.8f;
        public const float MangoSize = 0.5f;

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static void PrepareAll()
        {
            EnsureFolder(Materials);
            EnsureFolder(Textures);
            EnsureFolder(Meshes);
            cache.Clear();
            foreach (var m in new[] { GasModel, StallModel, ShopModel, CrateModel, FruitModel, CartModel, TraysikelModel, JeepModel }) ConfigureModel(m);
            BuildTownMaterials();
            BuildGasStation();
            BuildStalls();
            BuildShop();
            BuildCrates();
            BuildFruits();
            BuildCart();
            BuildTraysikels();
            BuildTricycle();
            BuildJeepney();
            BuildHouses();
            AssetDatabase.SaveAssets();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void ConfigureModel(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!importer) return;
            bool dirty = false;
            if (importer.importAnimation) { importer.importAnimation = false; dirty = true; }
            if (importer.importCameras) { importer.importCameras = false; dirty = true; }
            if (importer.importLights) { importer.importLights = false; dirty = true; }
            if (!importer.isReadable) { importer.isReadable = true; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }

        static Texture2D Tex(string path, bool normal = false, int maxSize = 2048, bool alpha = false, bool linear = false, FilterMode filter = FilterMode.Bilinear, bool mips = true)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return null;
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type) { importer.textureType = type; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (!normal && importer.sRGBTexture == linear) { importer.sRGBTexture = !linear; dirty = true; }
            var source = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (!normal && importer.alphaSource != source) { importer.alphaSource = source; dirty = true; }
            if (importer.filterMode != filter) { importer.filterMode = filter; dirty = true; }
            if (importer.mipmapEnabled != mips) { importer.mipmapEnabled = mips; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Save(string name, Material material)
        {
            string path = Materials + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
            {
                existing.shader = material.shader;
                existing.CopyPropertiesFromMaterial(material);
                existing.shaderKeywords = material.shaderKeywords;
                existing.renderQueue = material.renderQueue;
                Object.DestroyImmediate(material);
                EditorUtility.SetDirty(existing);
                cache[name] = existing;
                return existing;
            }
            AssetDatabase.CreateAsset(material, path);
            cache[name] = material;
            return material;
        }

        public static Material Get(string name)
        {
            if (cache.TryGetValue(name, out var m) && m) return m;
            return AssetDatabase.LoadAssetAtPath<Material>(Materials + "/" + name + ".mat");
        }

        public static Material Lit(string name, Texture albedo, Color tint, float smoothness, Texture normal = null, Texture occlusion = null, Texture metallicGloss = null, Texture emission = null, Color? emissionColor = null, Vector2? tiling = null, bool cutout = false, bool doubleSided = false, float metallic = 0f)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", tint);
            if (albedo) material.SetTexture("_BaseMap", albedo);
            if (tiling.HasValue) material.SetTextureScale("_BaseMap", tiling.Value);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (normal)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }
            if (occlusion)
            {
                material.SetTexture("_OcclusionMap", occlusion);
                material.EnableKeyword("_OCCLUSIONMAP");
            }
            if (metallicGloss)
            {
                material.SetTexture("_MetallicGlossMap", metallicGloss);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (emission || emissionColor.HasValue)
            {
                if (emission) material.SetTexture("_EmissionMap", emission);
                material.SetColor("_EmissionColor", emissionColor ?? Color.white);
                material.EnableKeyword("_EMISSION");
            }
            if (cutout)
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.4f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (doubleSided) material.SetFloat("_Cull", 0f);
            material.enableInstancing = true;
            return Save(name, material);
        }

        public static Material Transparent(string name, Color color, float smoothness)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.enableInstancing = true;
            return Save(name, material);
        }

        static Texture2D LoadPixels(string path, int maxSize)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            if (texture.width <= maxSize && texture.height <= maxSize) return texture;
            int width = Mathf.Min(maxSize, texture.width);
            int height = Mathf.Max(1, Mathf.RoundToInt(texture.height * (width / (float)texture.width)));
            var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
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

        static Texture2D Bake(string name, int maxSize, System.Func<int, int, Color> pixel, int width, int height, bool linear, bool normal = false)
        {
            string output = Textures + "/" + name + ".png";
            if (!File.Exists(output))
            {
                var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++) pixels[y * width + x] = pixel(x, y);
                result.SetPixels(pixels);
                result.Apply();
                File.WriteAllBytes(output, result.EncodeToPNG());
                Object.DestroyImmediate(result);
                AssetDatabase.ImportAsset(output);
            }
            return Tex(output, normal, maxSize, !normal, linear);
        }

        static Texture2D MetallicGloss(string metallicPath, string roughnessPath, string name, bool glossInput = false)
        {
            if (!File.Exists(roughnessPath)) return null;
            var metallic = metallicPath != null && File.Exists(metallicPath) ? LoadPixels(metallicPath, 1024) : null;
            var rough = LoadPixels(roughnessPath, 1024);
            int w = rough.width;
            int h = rough.height;
            var tex = Bake(name + "_MetallicGloss", 1024, (x, y) =>
            {
                float r = rough.GetPixel(x, y).r;
                float m = metallic ? metallic.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r : 0f;
                float gloss = glossInput ? r : 1f - r;
                return new Color(m, m, m, Mathf.Clamp01(gloss) * 0.9f);
            }, w, h, true);
            if (metallic) Object.DestroyImmediate(metallic);
            Object.DestroyImmediate(rough);
            return tex;
        }

        static Texture2D FlipGreen(string path, string name)
        {
            if (!File.Exists(path)) return null;
            var source = LoadPixels(path, 2048);
            int w = source.width;
            int h = source.height;
            var tex = Bake(name + "_NormalGL", 2048, (x, y) =>
            {
                var c = source.GetPixel(x, y);
                return new Color(c.r, 1f - c.g, c.b, 1f);
            }, w, h, true, true);
            Object.DestroyImmediate(source);
            return tex;
        }

        static float Hash(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 2147483647;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }

        static float Noise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float fx = x - xi;
            float fy = y - yi;
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            float u = fx * fx * (3f - 2f * fx);
            float v = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static float Tile(float x, float y, float period, int seed)
        {
            float a = Noise(x, y, seed);
            float b = Noise(x - period, y, seed);
            float c = Noise(x, y - period, seed);
            float d = Noise(x - period, y - period, seed);
            float u = x / period;
            float v = y / period;
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static void BuildTownMaterials()
        {
            int size = 512;
            var asphalt = Bake("L3_CrackedAsphalt", 1024, (x, y) =>
            {
                float u = x / (float)size * 16f;
                float v = y / (float)size * 16f;
                float n = Tile(u, v, 16f, 3) * 0.5f + Tile(u * 4f, v * 4f, 64f, 5) * 0.3f + Hash(x, y, 9) * 0.2f;
                float cell = Mathf.Abs(Tile(u * 0.5f, v * 0.5f, 8f, 11) - 0.5f);
                float crack = Mathf.SmoothStep(0.012f, 0.0f, cell);
                float g = Mathf.Lerp(0.26f, 0.36f, n) * (1f - crack * 0.65f);
                float patch = Tile(u * 0.25f, v * 0.25f, 4f, 21) > 0.68f ? 0.05f : 0f;
                return new Color(g + patch, g + patch * 0.9f, g * 1.02f + patch * 0.8f, 1f);
            }, size, size, false);
            Lit("L3_WetRoad", asphalt, new Color(0.78f, 0.78f, 0.82f), 0.72f, null, null, null, null, null, new Vector2(1f, 1f));
            Lit("L3_FadedLane", null, new Color(0.78f, 0.76f, 0.62f), 0.6f);
            var concrete = Bake("L3_Concrete", 512, (x, y) =>
            {
                float u = x / 256f * 8f;
                float v = y / 256f * 8f;
                float n = Tile(u, v, 8f, 31) * 0.6f + Hash(x, y, 33) * 0.4f;
                bool joint = (x % 128) < 3 || (y % 128) < 3;
                float g = Mathf.Lerp(0.58f, 0.7f, n) * (joint ? 0.7f : 1f);
                return new Color(g, g * 0.98f, g * 0.94f, 1f);
            }, 256, 256, false);
            Lit("L3_Sidewalk", concrete, Color.white, 0.45f, null, null, null, null, null, new Vector2(1f, 1f));
            Lit("L3_Curb", concrete, new Color(0.8f, 0.8f, 0.78f), 0.35f);
            Lit("L3_CanalWall", concrete, new Color(0.55f, 0.55f, 0.5f), 0.3f);
            Transparent("L3_CanalWater", new Color(0.22f, 0.3f, 0.26f, 0.85f), 0.9f);
            Transparent("L3_Puddle", new Color(0.18f, 0.2f, 0.24f, 0.55f), 0.95f);
            Lit("L3_Ground", concrete, new Color(0.62f, 0.58f, 0.5f), 0.35f, null, null, null, null, null, new Vector2(30f, 30f));
            var corrugated = Bake("L3_Corrugated", 256, (x, y) =>
            {
                float wave = Mathf.Sin(x / 256f * Mathf.PI * 2f * 16f) * 0.5f + 0.5f;
                float rust = Tile(x / 32f, y / 32f, 8f, 41);
                float g = Mathf.Lerp(0.55f, 0.75f, wave);
                var steel = new Color(g, g * 1.02f, g * 1.05f);
                var brown = new Color(0.55f, 0.32f, 0.18f);
                return Color.Lerp(steel, brown, Mathf.Clamp01((rust - 0.55f) * 3f)) ;
            }, 256, 256, false);
            Lit("L3_GIRoof", corrugated, Color.white, 0.55f, null, null, null, null, null, new Vector2(2f, 1f), false, true, 0.3f);
            Color[] walls = { new Color(0.62f, 0.86f, 0.74f), new Color(0.95f, 0.7f, 0.74f), new Color(0.97f, 0.88f, 0.55f), new Color(0.6f, 0.8f, 0.94f), new Color(0.96f, 0.76f, 0.6f), new Color(0.78f, 0.7f, 0.9f) };
            var plaster = Bake("L3_Plaster", 512, (x, y) =>
            {
                float n = Tile(x / 64f, y / 64f, 4f, 51) * 0.5f + Hash(x, y, 53) * 0.2f + 0.3f;
                float stain = Mathf.Clamp01((Tile(x / 128f, y / 40f, 2f, 57) - 0.6f) * 2f) * (1f - y / 256f);
                float g = Mathf.Lerp(0.86f, 1f, n) - stain * 0.25f;
                return new Color(g, g, g, 1f);
            }, 256, 256, false);
            for (int i = 0; i < walls.Length; i++) Lit(WallColors[i], plaster, walls[i], 0.2f);
            Lit("L3_WindowDark", null, new Color(0.12f, 0.14f, 0.18f), 0.8f);
            Lit("L3_Grill", null, new Color(0.15f, 0.15f, 0.16f), 0.5f, null, null, null, null, null, null, false, false, 0.6f);
            Lit("L3_DoorWood", null, new Color(0.45f, 0.28f, 0.16f), 0.3f);
            Lit("L3_Trim", null, new Color(0.95f, 0.94f, 0.9f), 0.3f);
            Lit("L3_PotClay", null, new Color(0.72f, 0.38f, 0.22f), 0.2f);
            Lit("L3_PlantGreen", null, new Color(0.25f, 0.6f, 0.25f), 0.25f);
            Lit("L3_Pole", null, new Color(0.45f, 0.42f, 0.38f), 0.3f);
            Lit("L3_Wire", null, new Color(0.06f, 0.06f, 0.07f), 0.4f);
            Lit("L3_Bulb", null, new Color(1f, 0.92f, 0.7f), 0.5f, null, null, null, null, new Color(2.2f, 1.8f, 1.0f));
            Lit("L3_Court", null, new Color(0.35f, 0.5f, 0.62f), 0.5f);
            Lit("L3_CourtLine", null, Color.white, 0.4f);
            Lit("L3_Fish", null, new Color(0.62f, 0.7f, 0.78f), 0.85f, null, null, null, null, null, null, false, false, 0.2f);
            Lit("L3_Meat", null, new Color(0.85f, 0.42f, 0.42f), 0.6f);
            Lit("L3_Ice", null, new Color(0.85f, 0.95f, 1f), 0.95f);
            Color[] tarps = { new Color(0.15f, 0.45f, 0.9f), new Color(0.95f, 0.3f, 0.3f), new Color(0.98f, 0.75f, 0.15f), new Color(0.2f, 0.7f, 0.4f), new Color(0.95f, 0.5f, 0.15f), new Color(0.6f, 0.35f, 0.85f) };
            for (int i = 0; i < tarps.Length; i++) Lit("L3_Tarp" + i, null, tarps[i], 0.35f, null, null, null, null, null, null, false, true);
            Color[] cloth = { new Color(0.95f, 0.95f, 0.95f), new Color(0.9f, 0.35f, 0.45f), new Color(0.3f, 0.55f, 0.95f), new Color(0.98f, 0.82f, 0.25f) };
            for (int i = 0; i < cloth.Length; i++) Lit("L3_Cloth" + i, null, cloth[i], 0.15f, null, null, null, null, null, null, false, true);
            Lit("L3_Sign", null, new Color(0.98f, 0.95f, 0.85f), 0.3f);
        }

        static Bounds Measure(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        static GameObject Spawn(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset)
            {
                Debug.LogWarning("Halo-Halo Rush Level 3: model missing at " + path);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            if (!go) go = (GameObject)Object.Instantiate(asset);
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return go;
        }

        static GameObject Holder(string name, GameObject model, float target, int axis, float yaw = 0f)
        {
            var holder = new GameObject(name);
            model.transform.SetParent(holder.transform, true);
            model.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.rotation;
            foreach (var c in model.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
            foreach (var l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var bounds = Measure(model);
            float size = axis == 1 ? bounds.size.y : axis == 3 ? Mathf.Max(bounds.size.x, bounds.size.z) : axis == 0 ? bounds.size.x : bounds.size.z;
            if (size > 0.0001f) model.transform.localScale *= target / size;
            bounds = Measure(model);
            model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return holder;
        }

        static void Box(GameObject holder, float shrink = 1f, float heightScale = 1f)
        {
            var bounds = Measure(holder);
            var box = holder.AddComponent<BoxCollider>();
            box.center = holder.transform.InverseTransformPoint(bounds.center) - Vector3.up * bounds.size.y * (1f - heightScale) * 0.5f;
            box.size = new Vector3(bounds.size.x * shrink, bounds.size.y * heightScale, bounds.size.z * shrink);
        }

        static void Cull(GameObject holder, float screenHeight)
        {
            var renderers = holder.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var lod = holder.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(screenHeight, renderers) });
            lod.RecalculateBounds();
        }

        static void SavePrefab(GameObject holder, string path, bool shadows = true)
        {
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
            PrefabUtility.SaveAsPrefabAsset(holder, path);
            Object.DestroyImmediate(holder);
        }

        static void Assign(GameObject go, System.Func<Renderer, string, Material> pick)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var m = pick(r, shared[i] ? shared[i].name : "");
                    if (m) shared[i] = m;
                }
                r.sharedMaterials = shared;
            }
        }

        static void BuildGasStation()
        {
            var mat = Lit("L3_GasStation", Tex(GasTex + "mat_Base_Color.png", false, 2048), Color.white, 0.8f, FlipGreen(GasTex + "mat_Normal_DirectX.png", "GasStation"), Tex(GasTex + "mat_Mixed_AO.png", false, 2048, false, true), MetallicGloss(GasTex + "mat_Metallic.png", GasTex + "mat_Roughness.png", "GasStation"), Tex(GasTex + "mat_Emissive.png", false, 1024), new Color(0.6f, 0.6f, 0.6f));
            var post = Lit("L3_GasPost", Tex(GasTex + "post_Base_Color.png", false, 1024), Color.white, 0.8f, FlipGreen(GasTex + "post_Normal_DirectX.png", "GasPost"), Tex(GasTex + "post_Mixed_AO.png", false, 1024, false, true), MetallicGloss(GasTex + "post_Metallic.png", GasTex + "post_Roughness.png", "GasPost"));
            var ground = Lit("L3_GasGround", Tex(GasTex + "ground_Base_Color.png", false, 1024), Color.white, 0.6f, FlipGreen(GasTex + "ground_Normal_DirectX.png", "GasGround"), null, MetallicGloss(null, GasTex + "ground_Roughness.png", "GasGround"));
            var model = Spawn(GasModel);
            if (!model) return;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToUpperInvariant();
                if (n.StartsWith("FLOOR") || n.StartsWith("CABLE_LOW") || n.StartsWith("CABLE_2")) t.gameObject.SetActive(false);
            }
            Assign(model, (r, n) =>
            {
                string l = (n + " " + r.name).ToLowerInvariant();
                if (l.Contains("post")) return post;
                if (l.Contains("ground") || l.Contains("road") || l.Contains("base_low")) return ground;
                return mat;
            });
            var holder = Holder("OldGasStation", model, 1f, 1);
            Transform canopy = null;
            foreach (var t in holder.GetComponentsInChildren<Transform>(true)) if (t.name.ToUpperInvariant().StartsWith("CONCRETE_ROOF")) canopy = t;
            float canopyTop = canopy && canopy.GetComponent<Renderer>() ? canopy.GetComponent<Renderer>().bounds.max.y : 3.5f;
            var child = holder.transform.GetChild(0);
            child.localScale *= GasCanopyHeight / Mathf.Max(0.5f, canopyTop);
            var bounds = Measure(child.gameObject);
            child.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var t in holder.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToUpperInvariant();
                var r = t.GetComponent<Renderer>();
                if (!r) continue;
                if (n.StartsWith("CONCRETE_POST") || n.StartsWith("AUTOMAT") || n.StartsWith("GAS_CORPUS") || n.StartsWith("GENERATOR_2_LOW") || n.StartsWith("GENERATOR_FRIZE") || n.StartsWith("FENCE") || n.StartsWith("ARRAY"))
                {
                    var b = r.bounds;
                    var box = holder.AddComponent<BoxCollider>();
                    box.center = holder.transform.InverseTransformPoint(b.center);
                    box.size = b.size;
                }
            }
            SetStaticAll(holder);
            SavePrefab(holder, GasStationPrefab);
        }

        static void SetStaticAll(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        static void BuildStalls()
        {
            var palette = Tex(StallTexture, false, 256, false, false, FilterMode.Point, false);
            var stallMat = Lit("L3_StallPalette", palette, Color.white, 0.2f);
            string[] names = { "Cube.057", "Cube.067", "Cylinder.054" };
            for (int i = 0; i < names.Length; i++)
            {
                var model = Spawn(StallModel);
                if (!model) return;
                Transform keep = null;
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == names[i]) keep = t;
                if (!keep)
                {
                    Object.DestroyImmediate(model);
                    continue;
                }
                keep.SetParent(null, true);
                Object.DestroyImmediate(model);
                Assign(keep.gameObject, (r, n) => stallMat);
                var holder = Holder("Stall_" + (char)('A' + i), keep.gameObject, StallHeight, 1);
                Box(holder, 0.9f);
                Cull(holder, 0.025f);
                SavePrefab(holder, StallPrefabs[i]);
            }
        }

        static void BuildShop()
        {
            var mat = Lit("L3_SariSari", Tex(ShopTex + "d.png", false, 2048), Color.white, 0.6f, Tex(ShopTex + "n.png", true, 2048), Tex(ShopTex + "ao.png", false, 2048, false, true), MetallicGloss(null, ShopTex + "g.png", "SariSari", true));
            var model = Spawn(ShopModel);
            if (!model) return;
            Assign(model, (r, n) => mat);
            var holder = Holder("SariSariShop", model, ShopHeight, 1);
            Box(holder, 0.85f);
            Cull(holder, 0.025f);
            SavePrefab(holder, ShopPrefab);
        }

        static void BuildCrates()
        {
            var mat = Lit("L3_FruitBox", Tex(CrateTex + "BaseColor.png", false, 1024), Color.white, 0.5f, Tex(CrateTex + "Normal.png", true, 1024), Tex(CrateTex + "AO.png", false, 1024, false, true), MetallicGloss(CrateTex + "Metallic.png", CrateTex + "Roughness.png", "FruitBox"));
            CratePrefabs.Clear();
            var source = Spawn(CrateModel);
            if (!source) return;
            var names = new List<string>();
            foreach (var r in source.GetComponentsInChildren<Renderer>(true)) names.Add(r.name);
            Object.DestroyImmediate(source);
            foreach (var name in names)
            {
                var model = Spawn(CrateModel);
                Transform keep = null;
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == name) keep = t;
                keep.SetParent(null, true);
                Object.DestroyImmediate(model);
                Assign(keep.gameObject, (r, n) => mat);
                var holder = new GameObject("Crate_" + name);
                keep.SetParent(holder.transform, true);
                var b = Measure(keep.gameObject);
                keep.position -= new Vector3(b.center.x, b.min.y, b.center.z);
                Box(holder);
                string path = Generated + "/Crate_" + CratePrefabs.Count + ".prefab";
                SavePrefab(holder, path);
                CratePrefabs.Add(path);
            }
        }

        static void BuildFruits()
        {
            FruitPrefabs.Clear();
            string[] fruits = { "Mango", "Banana", "Watermelon", "Pumpkin", "Mandarin Orange", "Apple", "Red Pear", "Peach", "Pomegranate", "Decorative Gourd" };
            foreach (var fruit in fruits)
            {
                string key = fruit.Replace(" ", "_");
                var albedo = Tex(FruitTex + key + "_Albedo.jpg", false, 1024);
                var normal = Tex(FruitTex + key + "_Normal.jpg", true, 1024);
                var ao = Tex(FruitTex + key + "_Occlusion.jpg", false, 1024, false, true);
                var gloss = File.Exists(FruitTex + key + "_Roughness.jpg") ? MetallicGloss(null, FruitTex + key + "_Roughness.jpg", "Fruit_" + key) : null;
                var mat = Lit("L3_Fruit_" + key, albedo, Color.white, gloss ? 0.9f : 0.45f, normal, ao, gloss);
                var model = Spawn(FruitModel);
                if (!model) return;
                Transform keep = null;
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == fruit) keep = t;
                if (!keep)
                {
                    Object.DestroyImmediate(model);
                    continue;
                }
                keep.SetParent(null, true);
                Object.DestroyImmediate(model);
                Assign(keep.gameObject, (r, n) => mat);
                var holder = new GameObject(key);
                keep.SetParent(holder.transform, true);
                var b = Measure(keep.gameObject);
                keep.position -= new Vector3(b.center.x, b.min.y, b.center.z);
                string path = Generated + "/Fruit_" + key + ".prefab";
                SavePrefab(holder, path, false);
                FruitPrefabs[key] = path;
            }
            var mango = Spawn(Generated + "/Fruit_Mango.prefab");
            if (mango)
            {
                var holder = Holder("MangoPickup", mango, MangoSize, 3);
                foreach (var r in holder.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                PrefabUtility.SaveAsPrefabAsset(holder, MangoPrefab);
                Object.DestroyImmediate(holder);
            }
        }

        static void BuildCart()
        {
            var mat = Lit("L3_Kariton", Tex(CartTex + "Diffu.png", false, 2048), Color.white, 0.6f, Tex(CartTex + "Norma.png", true, 2048), null, MetallicGloss(CartTex + "Metal.png", CartTex + "Gloss.png", "Kariton", true));
            var model = Spawn(CartModel);
            if (!model) return;
            Assign(model, (r, n) => mat);
            var holder = Holder("Kariton", model, CartLength, 3);
            var b = Measure(holder);
            if (b.size.x > b.size.z) holder.transform.GetChild(0).rotation = Quaternion.Euler(0f, 90f, 0f) * holder.transform.GetChild(0).rotation;
            b = Measure(holder);
            holder.transform.GetChild(0).position -= new Vector3(b.center.x, b.min.y, b.center.z);
            Box(holder, 0.95f);
            SavePrefab(holder, CartPrefab);
        }

        static Dictionary<string, Color> ReadMtlColors(string mtlPath)
        {
            var colors = new Dictionary<string, Color>();
            if (!File.Exists(mtlPath)) return colors;
            string current = null;
            foreach (var raw in File.ReadAllLines(mtlPath))
            {
                var line = raw.Trim();
                if (line.StartsWith("newmtl ")) current = line.Substring(7).Trim();
                else if (line.StartsWith("Kd ") && current != null)
                {
                    var p = line.Substring(3).Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length >= 3) colors[current] = new Color(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture), float.Parse(p[2], CultureInfo.InvariantCulture));
                }
            }
            return colors;
        }

        static void BuildTraysikels()
        {
            var colors = ReadMtlColors(Path.ChangeExtension(TraysikelModel, ".mtl"));
            Color[] bodies = { new Color(0.95f, 0.6f, 0.25f), new Color(0.2f, 0.45f, 0.9f), new Color(0.9f, 0.2f, 0.25f), new Color(0.2f, 0.7f, 0.35f) };
            string[] names = { "Orange", "Blue", "Red", "Green" };
            for (int v = 0; v < bodies.Length; v++)
            {
                var model = Spawn(TraysikelModel);
                if (!model) return;
                int variant = v;
                Assign(model, (r, n) =>
                {
                    string key = n.Replace(" (Instance)", "");
                    Color c = colors.TryGetValue(key, out var kd) ? kd : new Color(0.6f, 0.6f, 0.6f);
                    if (key.StartsWith("09")) return Lit("L3_Traysikel_Body" + names[variant], null, bodies[variant], 0.55f);
                    return Lit("L3_Traysikel_" + key, null, c, key.StartsWith("03") || key.StartsWith("Material") ? 0.7f : 0.35f, null, null, null, null, null, null, false, false, key.StartsWith("03") ? 0.6f : 0f);
                });
                var holder = Holder("Traysikel_" + names[v], model, TricycleLength, 3);
                OrientLongAxis(holder);
                holder.transform.GetChild(0).RotateAround(Vector3.zero, Vector3.up, 180f);
                Box(holder, 0.95f);
                SavePrefab(holder, TraysikelPrefabs[v]);
            }
        }

        static void OrientLongAxis(GameObject holder)
        {
            var child = holder.transform.GetChild(0);
            var b = Measure(holder);
            if (b.size.x > b.size.z * 1.1f) child.rotation = Quaternion.Euler(0f, 90f, 0f) * child.rotation;
            b = Measure(holder);
            child.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        }

        static void BuildTricycle()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(TricycleModel);
            if (!asset) return;
            var model = (GameObject)Object.Instantiate(asset);
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && m.mainTexture) m.mainTexture.filterMode = FilterMode.Point;
            var holder = Holder("PhilippineTricycle", model, TricycleLength, 3);
            OrientLongAxis(holder);
            Box(holder, 0.95f);
            SavePrefab(holder, TricyclePrefab);
        }

        static Dictionary<string, string> ReadObjGroupMaterials(string objPath)
        {
            var map = new Dictionary<string, string>();
            string group = null;
            foreach (var raw in File.ReadLines(objPath))
            {
                if (raw.StartsWith("g "))
                {
                    var names = raw.Substring(2).Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    group = string.Join("_", names);
                }
                else if (raw.StartsWith("usemtl ") && group != null && group != "default")
                {
                    if (!map.ContainsKey(group)) map[group] = raw.Substring(7).Trim();
                }
            }
            return map;
        }

        static void BuildJeepney()
        {
            var groupMaterials = ReadObjGroupMaterials(JeepModel);
            var colors = ReadMtlColors(JeepFolder + "/jeep.mtl");
            var body = Lit("L3_JeepBody", Tex(JeepFolder + "/jeepney.jpg", false, 2048), Color.white, 0.75f, null, null, null, null, null, null, false, false, 0.25f);
            var placard = Lit("L3_JeepPlacard", Tex(JeepFolder + "/placard.jpg", false, 2048), Color.white, 0.4f);
            var woodA = Lit("L3_JeepWoodA", Tex(JeepFolder + "/wood002x04.jpg", false, 1024), Color.white, 0.3f);
            var woodB = Lit("L3_JeepWoodB", Tex(JeepFolder + "/wood005x04.jpg", false, 1024), Color.white, 0.3f);
            var rubber = Lit("L3_JeepRubber", Tex(JeepFolder + "/rubber map.jpg", false, 1024), new Color(0.3f, 0.3f, 0.3f), 0.2f);
            var chrome = Lit("L3_JeepChrome", null, new Color(0.85f, 0.86f, 0.9f), 0.9f, null, null, null, null, null, null, false, false, 0.9f);
            var glass = Transparent("L3_JeepGlass", new Color(0.55f, 0.7f, 0.8f, 0.45f), 0.95f);
            var seat = Lit("L3_JeepSeat", null, new Color(0.65f, 0.12f, 0.15f), 0.45f);
            var model = Spawn(JeepModel);
            if (!model) return;
            Assign(model, (r, n) =>
            {
                string mtl = groupMaterials.TryGetValue(r.name, out var m) ? m : "";
                switch (mtl)
                {
                    case "blinn1SG":
                    case "lambert7SG": return body;
                    case "lambert8SG": return placard;
                    case "lambert11SG": return woodA;
                    case "lambert12SG": return woodB;
                    case "lambert14SG": return rubber;
                    case "mi_car_paint_phen_x2SG":
                    case "silver_shader4:Silver_SG": return chrome;
                    case "mia_material_x3SG": return glass;
                    case "maya_sofa_skin_shader:maya_sofa_skin_shaderSG": return seat;
                }
                Color c = colors.TryGetValue(mtl, out var kd) ? kd : new Color(0.5f, 0.5f, 0.5f);
                if (c.maxColorComponent < 0.05f) c = new Color(0.12f, 0.12f, 0.13f);
                return Lit("L3_Jeep_" + (string.IsNullOrEmpty(mtl) ? "Default" : mtl.Replace(":", "_")), null, c, 0.5f);
            });
            var holder = Holder("Jeepney", model, JeepneyLength, 3);
            OrientLongAxis(holder);
            Box(holder, 0.95f);
            SavePrefab(holder, JeepneyPrefab);
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = Meshes + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh cube;

        static GameObject Block(Transform parent, string name, Vector3 center, Vector3 size, string material, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = cube;
            go.AddComponent<MeshRenderer>().sharedMaterial = Get(material);
            return go;
        }

        static void BuildHouses()
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            var specs = new[]
            {
                (stories: 1, width: 5f, depth: 6f, door: 0f, laundry: true, plants: 2),
                (stories: 1, width: 6.5f, depth: 6f, door: -1.5f, laundry: false, plants: 3),
                (stories: 1, width: 4.5f, depth: 5.5f, door: 1f, laundry: true, plants: 1),
                (stories: 2, width: 5.5f, depth: 6f, door: -1f, laundry: true, plants: 2),
                (stories: 2, width: 7f, depth: 6.5f, door: 1.8f, laundry: false, plants: 3),
                (stories: 2, width: 5f, depth: 5.5f, door: 0f, laundry: true, plants: 1)
            };
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var house = new GameObject("House_" + (s.stories == 1 ? "1" : "2") + (char)('A' + i % 3));
                float storyHeight = 3f;
                float height = storyHeight * s.stories;
                var walls = Block(house.transform, "Walls", new Vector3(0f, height * 0.5f, 0f), new Vector3(s.width, height, s.depth), "L3_WallMint");
                walls.tag = "Untagged";
                Block(house.transform, "Plinth", new Vector3(0f, 0.12f, 0f), new Vector3(s.width + 0.2f, 0.24f, s.depth + 0.2f), "L3_Curb");
                if (s.stories == 2) Block(house.transform, "Slab", new Vector3(0f, storyHeight, -0.15f), new Vector3(s.width + 0.3f, 0.18f, s.depth + 0.6f), "L3_Trim");
                float roofPitch = 12f;
                float half = s.depth * 0.5f + 0.5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var roof = Block(house.transform, "GIRoof", new Vector3(0f, height + 0.45f, side * half * 0.5f), new Vector3(s.width + 0.7f, 0.06f, half * 1.04f), "L3_GIRoof");
                    roof.transform.localRotation = Quaternion.Euler(side * roofPitch, 0f, 0f);
                }
                Block(house.transform, "Door", new Vector3(s.door, 1.05f, -s.depth * 0.5f - 0.03f), new Vector3(0.95f, 2.1f, 0.08f), "L3_DoorWood");
                for (int story = 0; story < s.stories; story++)
                {
                    float y = story * storyHeight + 1.6f;
                    for (int w = -1; w <= 1; w += 2)
                    {
                        float x = s.door + w * 1.6f;
                        if (Mathf.Abs(x) > s.width * 0.5f - 0.6f) x = -s.door * 0.5f + w * 0.3f;
                        if (story == 0 && Mathf.Abs(x - s.door) < 0.9f) continue;
                        Block(house.transform, "Window", new Vector3(x, y, -s.depth * 0.5f - 0.03f), new Vector3(0.9f, 0.9f, 0.06f), "L3_WindowDark");
                        for (int b = -1; b <= 1; b++) Block(house.transform, "Grill", new Vector3(x + b * 0.28f, y, -s.depth * 0.5f - 0.07f), new Vector3(0.04f, 0.9f, 0.04f), "L3_Grill");
                        Block(house.transform, "GrillBar", new Vector3(x, y, -s.depth * 0.5f - 0.07f), new Vector3(0.9f, 0.04f, 0.04f), "L3_Grill");
                        Block(house.transform, "Sill", new Vector3(x, y - 0.5f, -s.depth * 0.5f - 0.08f), new Vector3(1.1f, 0.08f, 0.16f), "L3_Trim");
                    }
                }
                if (s.laundry)
                {
                    float y = s.stories == 2 ? storyHeight + 1.9f : 2.3f;
                    float z = -s.depth * 0.5f - 0.9f;
                    Block(house.transform, "LaundryLine", new Vector3(0f, y, z), new Vector3(s.width * 0.85f, 0.02f, 0.02f), "L3_Wire");
                    Block(house.transform, "LinePostL", new Vector3(-s.width * 0.43f, y * 0.5f, z), new Vector3(0.06f, y, 0.06f), "L3_Pole");
                    Block(house.transform, "LinePostR", new Vector3(s.width * 0.43f, y * 0.5f, z), new Vector3(0.06f, y, 0.06f), "L3_Pole");
                    int pieces = Mathf.FloorToInt(s.width * 0.85f / 0.7f);
                    for (int c = 0; c < pieces; c++)
                    {
                        float x = -s.width * 0.4f + c * 0.7f + 0.2f;
                        float h = 0.45f + (c % 3) * 0.12f;
                        Block(house.transform, "Clothes", new Vector3(x, y - h * 0.5f, z), new Vector3(0.45f, h, 0.02f), "L3_Cloth" + (c + i) % 4);
                    }
                }
                for (int p = 0; p < s.plants; p++)
                {
                    float x = (p - (s.plants - 1) * 0.5f) * 0.9f + (s.door > 0 ? -1.4f : 1.4f);
                    Block(house.transform, "Pot", new Vector3(x, 0.2f, -s.depth * 0.5f - 0.4f), new Vector3(0.4f, 0.4f, 0.4f), "L3_PotClay");
                    Block(house.transform, "Plant", new Vector3(x, 0.62f, -s.depth * 0.5f - 0.4f), new Vector3(0.55f, 0.5f, 0.55f), "L3_PlantGreen", 45f);
                }
                var box = house.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, height * 0.5f, 0f);
                box.size = new Vector3(s.width, height, s.depth);
                Cull(house, 0.02f);
                SetStaticAll(house);
                SavePrefab(house, HousePrefabs[i]);
            }
        }
    }
}
