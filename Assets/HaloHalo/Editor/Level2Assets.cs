using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaloHaloRush.EditorTools
{
    public static class Level2Assets
    {
        public const string Folder = "Assets/Models/Level2_Baybayin";
        public const string Generated = Folder + "/_Generated";
        const string Materials = Generated + "/Materials";
        const string Textures = Generated + "/Textures";
        const string Meshes = Generated + "/Meshes";

        public const string MapModel = Folder + "/beach-race-game-prototype-map/source/RaceGameBeach2Sketchfab.fbx";
        const string MapPalette = Folder + "/beach-race-game-prototype-map/textures/Sprite-0001-export-export.png";
        public const string CartoonBeachModel = Folder + "/beach-low-poly-cartoon-free/source/GameEnvirontmentUTSJefthaBackup.fbx";
        const string CoconutModel = Folder + "/coconut-tree/source/coconut tree/coconut tree.fbx";
        const string CoconutTexture = Folder + "/coconut-tree/textures/coconut tree.png";
        const string PalmModel = Folder + "/palm-tree-pack-lowpoly/source/PalmLOWPack.fbx";
        const string PalmFrondTexture = Folder + "/palm-tree-pack-lowpoly/textures/Palm2k.png";
        const string PalmTrunkTexture = Folder + "/palm-tree-pack-lowpoly/textures/trunk1k.png";
        const string PalmBaseTexture = Folder + "/palm-tree-pack-lowpoly/textures/Retopo_Palm_Palm_PBR StoA_Diffuse.png";
        const string PalmBaseNormal = Folder + "/palm-tree-pack-lowpoly/textures/Retopo_Palm_Palm_PBR StoA_Normal.png";
        const string CanoeModel = Folder + "/canoe-outrigged/source/Canoe sketch.obj";
        const string CanoeWood = Folder + "/canoe-outrigged/textures/91_cracked paint wood PBR texture-seamless.jpeg";
        const string CanoeWoodNormal = Folder + "/canoe-outrigged/source/91_cracked paint wood PBR texture-seamless_n.png";
        const string CanoeWoodOcclusion = Folder + "/canoe-outrigged/textures/91_cracked paint wood PBR texture-seamless_o.png";
        const string CanoeRope = Folder + "/canoe-outrigged/textures/TexturesCom_Carpet0011_1_seamless_S.jpeg";
        const string CanoeRopeNormal = Folder + "/canoe-outrigged/source/TexturesCom_Carpet0011_1_seamless_S_n.png";
        const string BoatModel = Folder + "/wooden-boat/source/boat0902.fbx";
        const string BoatBase = Folder + "/wooden-boat/textures/boat0902_PBR_BaseColor.png";
        const string BoatNormal = Folder + "/wooden-boat/textures/boat0902_PBR_Normal.png";
        const string BoatAO = Folder + "/wooden-boat/textures/boat0902_PBR_AO.png";
        const string BoatMetallic = Folder + "/wooden-boat/textures/boat0902_PBR_Metallic.png";
        const string BoatRoughness = Folder + "/wooden-boat/textures/boat0902_PBR_Roughness.png";
        const string NetModel = Folder + "/fishing-net-rede-de-pesca/source/RedePesca.fbx";
        const string NetAlbedo = Folder + "/fishing-net-rede-de-pesca/textures/RedePesca_RedeMaterial_AlbedoTransparency.png";
        const string NetNormal = Folder + "/fishing-net-rede-de-pesca/textures/RedePesca_RedeMaterial_Normal.png";
        const string NetGloss = Folder + "/fishing-net-rede-de-pesca/source/RedePesca_RedeMaterial_MetallicSmoothness.png";
        const string WoodAlbedo = Folder + "/fishing-net-rede-de-pesca/textures/RedePesca_Madeira_AlbedoTransparency.png";
        const string WoodNormal = Folder + "/fishing-net-rede-de-pesca/textures/RedePesca_Madeira_Normal.png";
        const string WoodGloss = Folder + "/fishing-net-rede-de-pesca/source/RedePesca_Madeira_MetallicSmoothness.png";
        const string ShackFolder = Folder + "/animated-sea-shack";
        const string ShackSand = ShackFolder + "/textures/Sand_texture.png";
        const string JellyFolder = Folder + "/jelly-cube";
        const string NipaHutFallback = "Assets/ModAssets/Models/Baryo/NipaHut/building_nipa_hut.obj";

        public const string CoconutTreePrefab = Generated + "/CoconutTree.prefab";
        public const string CoconutPrefab = Generated + "/Coconut.prefab";
        public const string BangkaPrefab = Generated + "/Bangka.prefab";
        public const string WoodenBoatPrefab = Generated + "/WoodenBoat.prefab";
        public const string FishingNetPrefab = Generated + "/FishingNet.prefab";
        public const string SeaShackPrefab = Generated + "/SeaShack.prefab";
        public const string NataJellyPrefab = Generated + "/NataDeCocoJelly.prefab";
        public const string BarrelPrefab = Generated + "/Barrel.prefab";
        public const string LifeRingPrefab = Generated + "/LifeRing.prefab";
        public const string RockPilePrefab = Generated + "/RockPile.prefab";
        public const string CartoonPalmPrefab = Generated + "/CartoonCoconutTree.prefab";
        public static readonly string[] PalmPrefabs = { Generated + "/Palm_1.prefab", Generated + "/Palm_2.prefab", Generated + "/Palm_3.prefab" };

        public const float CoconutTreeHeight = 7.5f;
        public const float PalmHeight = 6.5f;
        public const float BangkaLength = 7f;
        public const float WoodenBoatLength = 3.6f;
        public const float ShackHeight = 3f;
        public const float NetWidth = 3.6f;
        public const float NataSize = 0.75f;

        public static bool ShackFromBlend { get; private set; }
        public static bool JellyFromBlend { get; private set; }

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static void PrepareAll()
        {
            EnsureFolder(Materials);
            EnsureFolder(Textures);
            EnsureFolder(Meshes);
            cache.Clear();
            ConfigureModelImport(MapModel, false);
            ConfigureModelImport(CartoonBeachModel, false);
            ConfigureModelImport(CoconutModel, false);
            ConfigureModelImport(PalmModel, false);
            ConfigureModelImport(CanoeModel, false);
            ConfigureModelImport(BoatModel, false);
            ConfigureModelImport(NetModel, false);
            PrepareMapMaterials();
            BuildCoconutTree();
            BuildCoconut();
            BuildPalms();
            BuildBangka();
            BuildWoodenBoat();
            BuildFishingNet();
            BuildSeaShack();
            BuildNataJelly();
            BuildCartoonProps();
            AssetDatabase.SaveAssets();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void ConfigureModelImport(string path, bool animation)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!importer) return;
            bool dirty = false;
            if (importer.importAnimation != animation) { importer.importAnimation = animation; dirty = true; }
            if (importer.importCameras) { importer.importCameras = false; dirty = true; }
            if (importer.importLights) { importer.importLights = false; dirty = true; }
            if (!importer.useFileScale) { importer.useFileScale = true; dirty = true; }
            if (Mathf.Abs(importer.globalScale - 1f) > 0.0001f) { importer.globalScale = 1f; dirty = true; }
            if (importer.isReadable != true) { importer.isReadable = true; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }

        static Texture2D Tex(string path, bool normal = false, int maxSize = 2048, bool alpha = false, bool linear = false, FilterMode filter = FilterMode.Bilinear, bool mips = true)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
            {
                Debug.LogWarning("Halo-Halo Rush Level 2: texture missing at " + path);
                return null;
            }
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type) { importer.textureType = type; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (!normal && importer.sRGBTexture == linear) { importer.sRGBTexture = !linear; dirty = true; }
            var source = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (!normal && importer.alphaSource != source) { importer.alphaSource = source; dirty = true; }
            if (importer.alphaIsTransparency != (alpha && !linear)) { importer.alphaIsTransparency = alpha && !linear; dirty = true; }
            if (importer.filterMode != filter) { importer.filterMode = filter; dirty = true; }
            if (importer.mipmapEnabled != mips) { importer.mipmapEnabled = mips; dirty = true; }
            if (alpha && !linear && !importer.mipMapsPreserveCoverage) { importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = 0.4f; dirty = true; }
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

        public static Material Lit(string name, Texture albedo, Color tint, float smoothness, Texture normal = null, Texture occlusion = null, Texture metallicGloss = null, bool cutout = false, bool doubleSided = false, Vector2? tiling = null, Color? emission = null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", tint);
            if (albedo) material.SetTexture("_BaseMap", albedo);
            if (tiling.HasValue) material.SetTextureScale("_BaseMap", tiling.Value);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            if (normal)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            if (occlusion)
            {
                material.SetTexture("_OcclusionMap", occlusion);
                material.SetFloat("_OcclusionStrength", 1f);
                material.EnableKeyword("_OCCLUSIONMAP");
            }
            if (metallicGloss)
            {
                material.SetTexture("_MetallicGlossMap", metallicGloss);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_GlossMapScale", smoothness);
            }
            if (cutout)
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.4f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
                material.SetOverrideTag("RenderType", "TransparentCutout");
            }
            if (doubleSided)
            {
                material.SetFloat("_Cull", 0f);
                material.doubleSidedGI = true;
            }
            if (emission.HasValue)
            {
                material.SetColor("_EmissionColor", emission.Value);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            material.enableInstancing = true;
            return Save(name, material);
        }

        public static Material Transparent(string name, Color color, float smoothness, Texture albedo = null, Texture normal = null, Color? emission = null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            if (albedo) material.SetTexture("_BaseMap", albedo);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (normal)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 0.6f);
                material.EnableKeyword("_NORMALMAP");
            }
            if (emission.HasValue)
            {
                material.SetColor("_EmissionColor", emission.Value);
                material.EnableKeyword("_EMISSION");
            }
            material.renderQueue = (int)RenderQueue.Transparent;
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

        static Texture2D MetallicGloss(string metallicPath, string roughnessPath, string name)
        {
            string output = Textures + "/" + name + "_MetallicGloss.png";
            if (!File.Exists(output))
            {
                var metallic = LoadPixels(metallicPath, 2048);
                var roughness = LoadPixels(roughnessPath, 2048);
                int w = metallic.width;
                int h = metallic.height;
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float m = metallic.GetPixel(x, y).r;
                        float r = roughness.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r;
                        pixels[y * w + x] = new Color(m, m, m, Mathf.Clamp01(1f - r));
                    }
                var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
                result.SetPixels(pixels);
                result.Apply();
                File.WriteAllBytes(output, result.EncodeToPNG());
                Object.DestroyImmediate(metallic);
                Object.DestroyImmediate(roughness);
                Object.DestroyImmediate(result);
                AssetDatabase.ImportAsset(output);
            }
            return Tex(output, false, 2048, true, true);
        }

        static void PrepareMapMaterials()
        {
            var palette = Tex(MapPalette, false, 256, false, false, FilterMode.Point, false);
            Lit("L2_MapPalette", palette, Color.white, 0.12f);
            Lit("L2_MapPaletteRoad", palette, new Color(2.1f, 2.0f, 1.9f), 0.2f);
            Lit("L2_MapPaletteSand", palette, new Color(1.04f, 1.0f, 0.95f), 0.08f);
            var sea = Transparent("L2_Sea", new Color(0.18f, 0.62f, 0.72f, 0.82f), 0.92f, null, null, new Color(0.02f, 0.08f, 0.1f));
            sea.SetFloat("_EnvironmentReflections", 1f);
            sea.SetFloat("_SpecularHighlights", 1f);
            Lit("L2_WetSand", null, new Color(0.62f, 0.52f, 0.4f), 0.75f);
            Transparent("L2_WetSandSheen", new Color(0.45f, 0.38f, 0.3f, 0.55f), 0.85f);
            Lit("L2_Coconut", null, new Color(0.45f, 0.29f, 0.14f), 0.25f);
            Lit("L2_CoconutGreen", null, new Color(0.38f, 0.58f, 0.2f), 0.3f);
            Lit("L2_StallWood", null, new Color(0.62f, 0.42f, 0.24f), 0.2f);
            Lit("L2_StallCloth", null, new Color(1f, 0.38f, 0.62f), 0.15f);
            Lit("L2_StallClothB", null, new Color(1f, 0.92f, 0.78f), 0.15f);
            Lit("L2_Thatch", null, new Color(0.78f, 0.62f, 0.36f), 0.05f);
            Lit("L2_Sign", null, new Color(0.18f, 0.62f, 0.72f), 0.25f);
        }

        static Bounds Measure(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled) continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        static GameObject Holder(string name, GameObject model, float target, int axis)
        {
            var holder = new GameObject(name);
            model.transform.SetParent(holder.transform, true);
            model.transform.position = Vector3.zero;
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

        static void SavePrefab(GameObject holder, string path)
        {
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            PrefabUtility.SaveAsPrefabAsset(holder, path);
            Object.DestroyImmediate(holder);
        }

        static GameObject Spawn(string modelPath)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (!asset)
            {
                Debug.LogWarning("Halo-Halo Rush Level 2: model missing at " + modelPath);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return go;
        }

        static void Assign(GameObject go, System.Func<string, Material> pick)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var m = pick(shared[i] ? shared[i].name : "");
                    if (m) shared[i] = m;
                }
                r.sharedMaterials = shared;
            }
        }

        static Vector3 TrunkBase(GameObject go, float band)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            float minY = Measure(go).min.y;
            foreach (var f in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.sharedMesh) continue;
                var m = f.transform.localToWorldMatrix;
                foreach (var v in f.sharedMesh.vertices)
                {
                    Vector3 w = m.MultiplyPoint3x4(v);
                    if (w.y > minY + band) continue;
                    sum += w;
                    count++;
                }
            }
            return count > 0 ? sum / count : go.transform.position;
        }

        static void TrunkCollider(GameObject holder, float radius, float height)
        {
            Vector3 trunk = TrunkBase(holder, 0.6f);
            var box = holder.AddComponent<BoxCollider>();
            box.center = new Vector3(trunk.x, height * 0.5f, trunk.z) - holder.transform.position;
            box.size = new Vector3(radius * 2f, height, radius * 2f);
        }

        static void BoxFromBounds(GameObject holder, float shrink, float heightScale = 1f)
        {
            var bounds = Measure(holder);
            var box = holder.AddComponent<BoxCollider>();
            box.center = holder.transform.InverseTransformPoint(bounds.center) - Vector3.up * bounds.size.y * (1f - heightScale) * 0.5f;
            box.size = new Vector3(bounds.size.x * shrink, bounds.size.y * heightScale, bounds.size.z * shrink);
        }

        static void BuildCoconutTree()
        {
            var tex = Tex(CoconutTexture, false, 1024);
            var material = Lit("L2_CoconutTree", tex, Color.white, 0.12f, null, null, null, false, true);
            var model = Spawn(CoconutModel);
            if (!model) return;
            Assign(model, n => material);
            var holder = Holder("CoconutTree", model, CoconutTreeHeight, 1);
            TrunkCollider(holder, 0.28f, 3.2f);
            var bounds = Measure(holder);
            var anchor = new GameObject("CoconutAnchor").transform;
            anchor.SetParent(holder.transform, false);
            anchor.position = new Vector3(bounds.center.x, bounds.max.y - 1.4f, bounds.center.z);
            SavePrefab(holder, CoconutTreePrefab);
        }

        static void BuildCoconut()
        {
            var holder = new GameObject("Coconut");
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.name = "Husk";
            ball.transform.SetParent(holder.transform, false);
            ball.transform.localScale = new Vector3(0.3f, 0.34f, 0.3f);
            ball.GetComponent<MeshRenderer>().sharedMaterial = Get("L2_Coconut");
            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.name = "Top";
            cap.transform.SetParent(holder.transform, false);
            cap.transform.localPosition = Vector3.up * 0.12f;
            cap.transform.localScale = new Vector3(0.16f, 0.1f, 0.16f);
            cap.GetComponent<MeshRenderer>().sharedMaterial = Get("L2_CoconutGreen");
            SavePrefab(holder, CoconutPrefab);
        }

        static void BuildPalms()
        {
            var frond = Lit("L2_PalmFrond", Tex(PalmFrondTexture, false, 2048, true), Color.white, 0.15f, null, null, null, true, true);
            var trunk = Lit("L2_PalmTrunk", Tex(PalmTrunkTexture, false, 1024), Color.white, 0.1f);
            var baseMaterial = Lit("L2_PalmBase", Tex(PalmBaseTexture, false, 2048), Color.white, 0.12f, Tex(PalmBaseNormal, true, 2048));
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(PalmModel);
            if (!source) return;
            string[] names = { "PALMLOW", "PALMLOW2", "PALMLOW3" };
            float[] heights = { 6.2f, 5.6f, 7.6f };
            for (int i = 0; i < names.Length; i++)
            {
                var model = Spawn(PalmModel);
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
                Assign(keep.gameObject, n =>
                {
                    string l = n.ToLowerInvariant();
                    if (l.Contains("frond")) return frond;
                    if (l.Contains("trunk")) return trunk;
                    return baseMaterial;
                });
                var holder = Holder("Palm_" + (i + 1), keep.gameObject, heights[i], 1);
                TrunkCollider(holder, 0.25f, 3f);
                SavePrefab(holder, PalmPrefabs[i]);
            }
        }

        static void BuildBangka()
        {
            var wood = Tex(CanoeWood, false, 1024);
            var woodNormal = Tex(CanoeWoodNormal, true, 1024);
            var woodAO = Tex(CanoeWoodOcclusion, false, 1024, false, true);
            var hull = Lit("L2_BangkaHull", wood, new Color(1f, 0.98f, 0.94f), 0.25f, woodNormal, woodAO);
            var strip = Lit("L2_BangkaStrip", wood, new Color(0.28f, 0.5f, 0.95f), 0.3f, woodNormal, woodAO);
            var inner = Lit("L2_BangkaInner", wood, new Color(0.38f, 0.82f, 0.48f), 0.25f, woodNormal, woodAO);
            var bamboo = Lit("L2_BangkaBamboo", wood, new Color(0.86f, 0.74f, 0.5f), 0.2f, woodNormal, woodAO);
            var rope = Lit("L2_BangkaRope", Tex(CanoeRope, false, 1024), new Color(0.92f, 0.84f, 0.66f), 0.05f, Tex(CanoeRopeNormal, true, 1024), null, null, false, false, new Vector2(20f, 20f));
            var model = Spawn(CanoeModel);
            if (!model) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name.ToLowerInvariant();
                Material m = n.Contains("tali") ? rope : n.Contains("strip") ? strip : n.Contains("inner") ? inner : n.Contains("bamboo") || n.Contains("rigger") || n.Contains("seats") ? bamboo : hull;
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = m;
                r.sharedMaterials = shared;
            }
            var holder = Holder("Bangka", model, BangkaLength, 3);
            BoxFromBounds(holder, 0.9f, 1.4f);
            SavePrefab(holder, BangkaPrefab);
        }

        static void BuildWoodenBoat()
        {
            var gloss = MetallicGloss(BoatMetallic, BoatRoughness, "WoodenBoat");
            var material = Lit("L2_WoodenBoat", Tex(BoatBase, false, 2048), Color.white, 0.8f, Tex(BoatNormal, true, 2048), Tex(BoatAO, false, 2048, false, true), gloss);
            var model = Spawn(BoatModel);
            if (!model) return;
            Assign(model, n => material);
            var holder = Holder("WoodenBoat", model, WoodenBoatLength, 3);
            BoxFromBounds(holder, 0.92f, 1.6f);
            SavePrefab(holder, WoodenBoatPrefab);
        }

        static void BuildFishingNet()
        {
            var net = Lit("L2_NetMesh", Tex(NetAlbedo, false, 2048, true), Color.white, 0.5f, Tex(NetNormal, true, 2048), null, Tex(NetGloss, false, 2048, true, true), true, true);
            var wood = Lit("L2_NetWood", Tex(WoodAlbedo, false, 2048), Color.white, 0.5f, Tex(WoodNormal, true, 2048), null, Tex(WoodGloss, false, 2048, true, true));
            var model = Spawn(NetModel);
            if (!model) return;
            Assign(model, n => n.ToLowerInvariant().Contains("rede") ? net : wood);
            var holder = Holder("FishingNet", model, NetWidth, 2);
            SavePrefab(holder, FishingNetPrefab);
        }

        static string FindModelIn(string folder)
        {
            string full = Path.GetFullPath(folder);
            if (!Directory.Exists(full)) return null;
            foreach (var ext in new[] { "*.fbx", "*.glb", "*.gltf", "*.obj", "*.blend" })
                foreach (var file in Directory.GetFiles(full, ext, SearchOption.AllDirectories))
                {
                    if (file.Contains("~")) continue;
                    string rel = "Assets" + file.Substring(Path.GetFullPath("Assets").Length).Replace('\\', '/');
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(rel)) return rel;
                }
            return null;
        }

        static bool BlenderInstalled()
        {
            string foundation = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles), "Blender Foundation");
            return Directory.Exists(foundation) && Directory.GetDirectories(foundation).Length > 0;
        }

        static void RestoreBlend(string folder)
        {
            if (!BlenderInstalled()) return;
            string archive = Path.GetFullPath(folder + "/archives~");
            if (!Directory.Exists(archive)) return;
            bool copied = false;
            foreach (var blend in Directory.GetFiles(archive, "*.blend"))
            {
                string target = Path.Combine(Path.GetFullPath(folder + "/source"), Path.GetFileName(blend));
                if (File.Exists(target)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(blend, target);
                copied = true;
            }
            if (copied) AssetDatabase.Refresh();
        }

        static void BuildSeaShack()
        {
            RestoreBlend(ShackFolder);
            string path = FindModelIn(ShackFolder);
            ShackFromBlend = path != null;
            GameObject model = path != null ? Spawn(path) : Spawn(NipaHutFallback);
            if (!model) return;
            if (ShackFromBlend)
            {
                var sand = Tex(ShackSand, false, 1024);
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    if (r.name.ToLowerInvariant().Contains("sea") || r.name.ToLowerInvariant().Contains("water") || r.name.ToLowerInvariant().Contains("shark")) r.gameObject.SetActive(false);
            }
            else
            {
                var nipa = AssetDatabase.LoadAssetAtPath<Material>(HaloHaloBuilder.Root + "/Materials/M_NipaHut.mat");
                if (nipa) Assign(model, n => nipa);
            }
            var holder = Holder("SeaShack", model, ShackHeight, 1);
            BoxFromBounds(holder, 0.85f);
            SavePrefab(holder, SeaShackPrefab);
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = Meshes + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) AssetDatabase.DeleteAsset(path);
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void BuildNataJelly()
        {
            RestoreBlend(JellyFolder);
            string path = FindModelIn(JellyFolder);
            JellyFromBlend = path != null;
            var jelly = Transparent("L2_NataJelly", new Color(0.97f, 0.98f, 1f, 0.66f), 0.95f, null, null, new Color(0.32f, 0.34f, 0.38f));
            var core = Lit("L2_NataCore", null, new Color(1f, 1f, 0.97f), 0.6f, null, null, null, false, false, null, new Color(0.25f, 0.26f, 0.27f));
            GameObject holder;
            if (JellyFromBlend)
            {
                var model = Spawn(path);
                Assign(model, n => jelly);
                holder = Holder("NataDeCocoJelly", model, NataSize, 3);
            }
            else
            {
                holder = new GameObject("NataDeCocoJelly");
                var cubeMesh = SaveMesh(MeshFactory.RoundedSlab(0.42f, 0.42f, 0.42f, 0.09f, 4), "NataCube");
                var coreMesh = SaveMesh(MeshFactory.RoundedSlab(0.24f, 0.24f, 0.24f, 0.06f, 3), "NataCore");
                Vector3[] offsets = { new Vector3(0f, 0.21f, 0f), new Vector3(0.24f, 0.17f, 0.12f), new Vector3(-0.12f, 0.53f, -0.06f) };
                float[] scales = { 1f, 0.8f, 0.72f };
                for (int i = 0; i < offsets.Length; i++)
                {
                    var cube = MeshFactory.CreateMeshObject("NataCube_" + i, cubeMesh, jelly, holder.transform, false);
                    cube.transform.localPosition = offsets[i];
                    cube.transform.localRotation = Quaternion.Euler(0f, i * 23f, i * 9f);
                    cube.transform.localScale = Vector3.one * scales[i];
                    var inner = MeshFactory.CreateMeshObject("Core", coreMesh, core, cube.transform, false);
                    inner.transform.localPosition = Vector3.zero;
                }
            }
            foreach (var r in holder.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(holder, NataJellyPrefab);
            Object.DestroyImmediate(holder);
        }

        static void BuildCartoonProps()
        {
            ExtractProp(new[] { "Barrel (Tabung Anggur)" }, 1.0f, 1, BarrelPrefab, true);
            ExtractProp(new[] { "Torus" }, 0.75f, 3, LifeRingPrefab, false);
            ExtractProp(new[] { "Pebbles (Kerikil)" }, 1.1f, 1, RockPilePrefab, false);
            ExtractProp(new[] { "Tree", "CoconutLeave1(Daun kelapa)", "Sphere", "Sphere.001", "Sphere.002" }, 7f, 1, CartoonPalmPrefab, false);
        }

        static void ExtractProp(string[] names, float target, int axis, string prefabPath, bool collider)
        {
            var model = Spawn(CartoonBeachModel);
            if (!model) return;
            var parts = new List<Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                foreach (var n in names)
                    if (t.name == n && t.GetComponent<Renderer>()) parts.Add(t);
            if (parts.Count == 0)
            {
                Object.DestroyImmediate(model);
                return;
            }
            var group = new GameObject("Model");
            foreach (var p in parts) p.SetParent(group.transform, true);
            Object.DestroyImmediate(model);
            var holder = Holder(Path.GetFileNameWithoutExtension(prefabPath), group, target, axis);
            if (collider) BoxFromBounds(holder, 0.85f);
            if (prefabPath == CartoonPalmPrefab) TrunkCollider(holder, 0.3f, 3f);
            SavePrefab(holder, prefabPath);
        }
    }
}
