using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        public const string Root = "Assets/HaloHalo";
        const string TexturesDir = Root + "/Textures";
        const string MaterialsDir = Root + "/Materials";
        const string PrefabsDir = Root + "/Prefabs";
        const string MeshesDir = Root + "/Meshes";
        const string ScenesDir = Root + "/Scenes";
        const string ResourcesDir = Root + "/Resources";
        const string SettingsDir = Root + "/Settings";

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        [MenuItem("Halo-Halo Rush/Build Game (Everything)", priority = 0)]
        public static void BuildEverything()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Prepare();
                BuildMainMenuScene();
                foreach (var level in LevelCatalog.Levels) BuildLevelScene(level);
                BuildHubScene();
                ConfigureBuildSettings();
                EditorSceneManager.OpenScene(ScenesDir + "/" + LevelCatalog.MainMenuScene + ".unity");
                Debug.Log("Halo-Halo Rush: Fiesta Run built successfully.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Halo-Halo Rush/Rebuild Assets Only", priority = 20)]
        public static void Prepare()
        {
            EnsureFolders();
            EnsureLayer(UIRig3D.LayerName, 30);
            ConfigureProject();
            FixProjectMaterials();
            CreateTextures();
            CreateMaterials();
            CreateIngredientPrefabs();
            CreateConfettiPrefab();
            CreateVolumeProfile();
            CreateGameAssets();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Halo-Halo Rush/Reset Save Data", priority = 40)]
        public static void ResetSave()
        {
            SaveSystem.ResetProgress();
            Debug.Log("Halo-Halo Rush save data cleared.");
        }

        static void Progress(string message, float value)
        {
            EditorUtility.DisplayProgressBar("Halo-Halo Rush: Fiesta Run", message, value);
        }

        static void EnsureFolders()
        {
            foreach (var dir in new[] { TexturesDir, MaterialsDir, PrefabsDir, MeshesDir, ScenesDir, ResourcesDir, SettingsDir, PrefabsDir + "/Ingredients" })
            {
                if (AssetDatabase.IsValidFolder(dir)) continue;
                string parent = Path.GetDirectoryName(dir).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(dir));
            }
        }

        static void EnsureLayer(string name, int preferred)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == name) return;
            int slot = preferred;
            if (!string.IsNullOrEmpty(layers.GetArrayElementAtIndex(slot).stringValue))
            {
                for (slot = 31; slot > 8; slot--)
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(slot).stringValue)) break;
            }
            layers.GetArrayElementAtIndex(slot).stringValue = name;
            tagManager.ApplyModifiedProperties();
        }

        static void ConfigureProject()
        {
            Progress("Project and quality settings", 0.02f);
            PlayerSettings.productName = LevelCatalog.GameTitle;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            QualitySettings.vSyncCount = 1;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.lodBias = 1.5f;

            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline) return;
            var so = new SerializedObject(pipeline);
            SetInt(so, "m_MSAA", 4);
            SetBool(so, "m_SupportsHDR", true);
            SetFloat(so, "m_RenderScale", 1f);
            SetFloat(so, "m_ShadowDistance", 120f);
            SetInt(so, "m_ShadowCascadeCount", 2);
            SetFloat(so, "m_Cascade2Split", 0.28f);
            SetInt(so, "m_MainLightShadowmapResolution", 2048);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_SoftShadowQuality", 2);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 512);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 2);
            SetBool(so, "m_RequireDepthTexture", true);
            SetBool(so, "m_UseSRPBatcher", true);
            SetFloat(so, "m_ShadowDepthBias", 1f);
            SetFloat(so, "m_ShadowNormalBias", 0.8f);
            so.ApplyModifiedProperties();

            var rendererList = so.FindProperty("m_RendererDataList");
            if (rendererList == null || rendererList.arraySize == 0) return;
            var rendererData = rendererList.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
            if (!rendererData) return;
            bool hasSsao = false;
            foreach (var feature in rendererData.rendererFeatures)
                if (feature is ScreenSpaceAmbientOcclusion) hasSsao = true;
            if (!hasSsao)
            {
                var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "ScreenSpaceAmbientOcclusion";
                AssetDatabase.AddObjectToAsset(ssao, rendererData);
                var rendererSo = new SerializedObject(rendererData);
                var features = rendererSo.FindProperty("m_RendererFeatures");
                var map = rendererSo.FindProperty("m_RendererFeatureMap");
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = ssao;
                if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long localId))
                {
                    map.arraySize++;
                    map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                }
                rendererSo.ApplyModifiedProperties();
                var ssaoSo = new SerializedObject(ssao);
                SetFloat(ssaoSo, "m_Settings.Intensity", 1.4f);
                SetFloat(ssaoSo, "m_Settings.Radius", 0.3f);
                SetFloat(ssaoSo, "m_Settings.DirectLightingStrength", 0.2f);
                SetBool(ssaoSo, "m_Settings.Downsample", true);
                SetInt(ssaoSo, "m_Settings.Samples", 1);
                ssaoSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(rendererData);
            }
        }

        static void SetInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }

        static void SetBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        static void FixProjectMaterials()
        {
            Progress("Fixing materials", 0.05f);
            var unlitParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Karting", "Assets/ModAssets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material || !material.shader) continue;
                string shaderName = material.shader.name;
                if (shaderName.StartsWith("Legacy Shaders/Particles") || shaderName.StartsWith("Particles/"))
                {
                    var texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                    Color tint = material.HasProperty("_TintColor") ? material.GetColor("_TintColor") * 2f : Color.white;
                    bool additive = shaderName.Contains("Additive");
                    material.shader = unlitParticles;
                    ConfigureParticle(material, texture, tint, additive);
                    EditorUtility.SetDirty(material);
                }
                else if (shaderName == "Standard" || shaderName.Contains("InternalErrorShader") || !material.shader.isSupported)
                {
                    var texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                    Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
                    material.shader = lit;
                    material.SetTexture("_BaseMap", texture);
                    material.SetColor("_BaseColor", color);
                    EditorUtility.SetDirty(material);
                }

                if (material.shader == lit) NormalizeLit(material, path);
                if (material.name == "Modular_Track_Road")
                {
                    material.SetColor("_BaseColor", new Color(0.47f, 0.44f, 0.45f));
                    material.SetFloat("_Smoothness", 0.18f);
                    EditorUtility.SetDirty(material);
                }
            }
        }

        static void NormalizeLit(Material material, string path)
        {
            string lower = (material.name + path).ToLowerInvariant();
            bool metalLike = lower.Contains("metal") || lower.Contains("chrome") || lower.Contains("exhaust") || lower.Contains("rim");
            bool glossy = lower.Contains("crystal") || lower.Contains("gummy") || lower.Contains("lollipop") || lower.Contains("candy");
            if (material.HasProperty("_Metallic"))
            {
                float metallic = material.GetFloat("_Metallic");
                material.SetFloat("_Metallic", metalLike ? Mathf.Clamp(metallic, 0.3f, 0.8f) : Mathf.Min(metallic, 0.05f));
            }
            if (material.HasProperty("_Smoothness"))
            {
                float smoothness = material.GetFloat("_Smoothness");
                float max = glossy ? 0.75f : metalLike ? 0.6f : 0.38f;
                material.SetFloat("_Smoothness", Mathf.Clamp(smoothness, 0.12f, max));
            }
            if (material.HasProperty("_BaseColor") && !material.GetTexture("_BaseMap"))
            {
                Color color = material.GetColor("_BaseColor");
                Color.RGBToHSV(color, out float h, out float s, out float v);
                if (v < 0.12f) v = 0.12f;
                s = Mathf.Min(s, 0.85f);
                Color fixedColor = Color.HSVToRGB(h, s, v);
                fixedColor.a = color.a;
                material.SetColor("_BaseColor", fixedColor);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        static void ConfigureParticle(Material material, Texture texture, Color tint, bool additive)
        {
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.enableInstancing = true;
        }

        static string TexturePath(string name) => TexturesDir + "/" + name + ".png";

        static Texture2D MakeTexture(string name, int size, Func<float, float, Color> pixel, bool alpha = false, bool normalMap = false)
        {
            string path = TexturePath(name);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = pixel(x / (float)size, y / (float)size);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = alpha;
            importer.wrapMode = alpha ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            textures[name] = asset;
            return asset;
        }

        static float Fbm(float x, float y, int octaves, float frequency, float seed)
        {
            float value = 0f;
            float amplitude = 0.5f;
            for (int i = 0; i < octaves; i++)
            {
                value += Tileable(x, y, frequency, seed + i * 17.3f) * amplitude;
                frequency *= 2f;
                amplitude *= 0.5f;
            }
            return value;
        }

        static float Tileable(float x, float y, float frequency, float seed)
        {
            float a = Mathf.PerlinNoise(x * frequency + seed, y * frequency + seed);
            float b = Mathf.PerlinNoise((x - 1f) * frequency + seed, y * frequency + seed);
            float c = Mathf.PerlinNoise(x * frequency + seed, (y - 1f) * frequency + seed);
            float d = Mathf.PerlinNoise((x - 1f) * frequency + seed, (y - 1f) * frequency + seed);
            float ab = Mathf.Lerp(a, b, x);
            float cd = Mathf.Lerp(c, d, x);
            return Mathf.Lerp(ab, cd, y);
        }

        static void CreateTextures()
        {
            Progress("Painting stylized textures", 0.1f);
            MakeTexture("T_Grass", 256, (x, y) =>
            {
                float n = Fbm(x, y, 4, 6f, 3f);
                float blades = Fbm(x, y, 2, 40f, 11f);
                Color a = new Color(0.36f, 0.62f, 0.22f);
                Color b = new Color(0.52f, 0.74f, 0.28f);
                Color c = Color.Lerp(a, b, n);
                return Color.Lerp(c, new Color(0.62f, 0.8f, 0.34f), Mathf.Clamp01(blades - 0.55f) * 1.5f);
            });
            MakeTexture("T_Dirt", 256, (x, y) =>
            {
                float n = Fbm(x, y, 5, 5f, 7f);
                float pebbles = Mathf.Clamp01((Fbm(x, y, 2, 30f, 21f) - 0.6f) * 4f);
                Color c = Color.Lerp(new Color(0.62f, 0.45f, 0.30f), new Color(0.78f, 0.62f, 0.44f), n);
                return Color.Lerp(c, new Color(0.88f, 0.80f, 0.68f), pebbles * 0.6f);
            });
            MakeTexture("T_Paper", 128, (x, y) =>
            {
                float n = Fbm(x, y, 3, 8f, 2f);
                return Color.Lerp(new Color(0.95f, 0.93f, 0.88f), Color.white, n);
            });
            MakeTexture("T_Bamboo", 128, (x, y) =>
            {
                float rings = Mathf.Abs(Mathf.Sin(y * Mathf.PI * 4f));
                float node = Mathf.Clamp01((rings - 0.96f) * 25f);
                float grain = Fbm(x, y, 3, 12f, 5f) * 0.25f;
                Color c = Color.Lerp(new Color(0.78f, 0.66f, 0.36f), new Color(0.9f, 0.8f, 0.5f), grain + x * 0.2f);
                return Color.Lerp(c, new Color(0.55f, 0.42f, 0.2f), node);
            });
            MakeTexture("T_Mango", 128, (x, y) =>
            {
                float n = Fbm(x, y, 3, 6f, 4f) * 0.15f;
                Color top = new Color(0.55f, 0.72f, 0.16f);
                Color mid = new Color(1.0f, 0.74f, 0.12f);
                Color bottom = new Color(1.0f, 0.46f, 0.16f);
                Color c = y < 0.5f ? Color.Lerp(bottom, mid, y * 2f) : Color.Lerp(mid, top, Mathf.Pow((y - 0.5f) * 2f, 1.6f));
                return c * (0.92f + n);
            });
            MakeTexture("T_UbeSkin", 128, (x, y) =>
            {
                float n = Fbm(x, y, 4, 8f, 9f);
                float spots = Mathf.Clamp01((Fbm(x, y, 2, 24f, 31f) - 0.62f) * 5f);
                Color c = Color.Lerp(new Color(0.38f, 0.22f, 0.36f), new Color(0.52f, 0.32f, 0.5f), n);
                return Color.Lerp(c, new Color(0.25f, 0.14f, 0.2f), spots);
            });
            MakeTexture("T_UbeFlesh", 128, (x, y) =>
            {
                float dx = x - 0.5f, dy = y - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float n = Fbm(x, y, 3, 10f, 13f) * 0.2f;
                Color c = Color.Lerp(new Color(0.72f, 0.42f, 0.95f), new Color(0.5f, 0.22f, 0.78f), r + n);
                return r > 0.92f ? new Color(0.38f, 0.22f, 0.36f) : c;
            });
            MakeTexture("T_Banana", 128, (x, y) =>
            {
                float n = Fbm(x, y, 3, 10f, 15f) * 0.1f;
                float tip = Mathf.Clamp01((Mathf.Abs(x - 0.5f) * 2f - 0.86f) * 8f);
                float stem = Mathf.Clamp01((x - 0.85f) * 6f);
                Color c = new Color(1f, 0.86f, 0.22f) * (0.94f + n);
                float ridge = Mathf.Abs(Mathf.Sin(y * Mathf.PI * 5f)) * 0.08f;
                c *= 1f - ridge;
                c = Color.Lerp(c, new Color(0.45f, 0.62f, 0.2f), stem * 0.7f);
                return Color.Lerp(c, new Color(0.35f, 0.24f, 0.12f), tip);
            });
            MakeTexture("T_Pinipig", 128, (x, y) =>
            {
                float n = Fbm(x, y, 4, 14f, 19f);
                return Color.Lerp(new Color(0.62f, 0.72f, 0.36f), new Color(0.92f, 0.86f, 0.58f), n);
            });
            MakeTexture("T_Weave", 128, (x, y) =>
            {
                float u = Mathf.Repeat(x * 8f, 1f);
                float v = Mathf.Repeat(y * 8f, 1f);
                bool over = (Mathf.FloorToInt(x * 8f) + Mathf.FloorToInt(y * 8f)) % 2 == 0;
                float strand = over ? Mathf.Sin(u * Mathf.PI) : Mathf.Sin(v * Mathf.PI);
                return Color.Lerp(new Color(0.48f, 0.32f, 0.16f), new Color(0.82f, 0.64f, 0.38f), strand);
            });
            MakeTexture("T_Soft", 64, (x, y) =>
            {
                float dx = x - 0.5f, dy = y - 0.5f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2f);
                return new Color(1f, 1f, 1f, a * a);
            }, true);
            MakeTexture("T_Spark", 64, (x, y) =>
            {
                float dx = Mathf.Abs(x - 0.5f) * 2f, dy = Mathf.Abs(y - 0.5f) * 2f;
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                float star = Mathf.Clamp01(1f - dx * 6f) * Mathf.Clamp01(1f - dy) + Mathf.Clamp01(1f - dy * 6f) * Mathf.Clamp01(1f - dx);
                float a = Mathf.Clamp01(core * core * 1.4f + star * 0.8f);
                return new Color(1f, 1f, 1f, a);
            }, true);
            MakeTexture("T_Dust", 64, (x, y) =>
            {
                float dx = x - 0.5f, dy = y - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float n = Fbm(x, y, 3, 4f, 41f);
                float a = Mathf.Clamp01((1f - r) * (0.6f + n));
                return new Color(1f, 1f, 1f, a * a);
            }, true);
        }

        static Material SaveMaterial(string name, Material material)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
            {
                existing.shader = material.shader;
                existing.CopyPropertiesFromMaterial(material);
                existing.shaderKeywords = material.shaderKeywords;
                existing.renderQueue = material.renderQueue;
                existing.SetOverrideTag("RenderType", material.GetTag("RenderType", false, "Opaque"));
                UnityEngine.Object.DestroyImmediate(material);
                EditorUtility.SetDirty(existing);
                materials[name] = existing;
                return existing;
            }
            AssetDatabase.CreateAsset(material, path);
            materials[name] = material;
            return material;
        }

        static Material Lit(string name, Color color, float smoothness = 0.25f, float metallic = 0f, Texture texture = null, Vector2? tiling = null, Color? emission = null, bool doubleSided = false)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (texture)
            {
                material.SetTexture("_BaseMap", texture);
                if (tiling.HasValue) material.SetTextureScale("_BaseMap", tiling.Value);
            }
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (doubleSided)
            {
                material.SetFloat("_Cull", 0f);
                material.doubleSidedGI = true;
            }
            material.enableInstancing = true;
            return SaveMaterial(name, material);
        }

        static Material Transparent(string name, Color color, float smoothness)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return SaveMaterial(name, material);
        }

        static Material Particle(string name, Texture texture, bool additive, Color tint)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            ConfigureParticle(material, texture, tint, additive);
            return SaveMaterial(name, material);
        }

        static Material ParticleLit(string name, Color tint)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit"));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Cull", 0f);
            material.enableInstancing = true;
            return SaveMaterial(name, material);
        }

        static Material M(string name) => materials.TryGetValue(name, out var m) ? m : AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/" + name + ".mat");

        static Texture2D T(string name) => textures.TryGetValue(name, out var t) ? t : AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(name));

        static void CreateMaterials()
        {
            Progress("Creating PBR materials", 0.18f);
            Lit("M_Grass", Color.white, 0.12f, 0f, T("T_Grass"), new Vector2(60f, 60f));
            Lit("M_Dirt", Color.white, 0.1f, 0f, T("T_Dirt"), new Vector2(4f, 4f));
            Lit("M_Panel", Color.white, 0.3f, 0f, T("T_Paper"));
            Lit("M_PanelEdge", Color.white, 0.4f, 0f);
            Lit("M_StarGold", new Color(1f, 0.78f, 0.15f), 0.72f, 0.65f, null, null, new Color(0.45f, 0.3f, 0.02f));
            Lit("M_StarEmpty", new Color(0.55f, 0.52f, 0.62f), 0.3f, 0f);
            Lit("M_Lock", new Color(0.92f, 0.72f, 0.2f), 0.6f, 0.6f);
            Lit("M_FlagString", new Color(0.95f, 0.92f, 0.85f), 0.1f, 0f);
            for (int i = 0; i < FiestaPalette.Bunting.Length; i++)
                Lit("M_Flag" + i, FiestaPalette.Bunting[i], 0.2f, 0f, T("T_Paper"), null, null, true);
            Lit("M_Bamboo", Color.white, 0.3f, 0f, T("T_Bamboo"), new Vector2(1f, 3f));
            Lit("M_Stage", Color.white, 0.25f, 0f, T("T_Weave"), new Vector2(4f, 4f));
            Lit("M_BoostPad", FiestaPalette.Cyan, 0.6f, 0f, null, null, FiestaPalette.Cyan * 1.6f);
            Lit("M_CheckpointGlow", FiestaPalette.Yellow, 0.4f, 0f, null, null, FiestaPalette.Yellow * 0.5f);
            Lit("M_FinishBanner", FiestaPalette.Pink, 0.3f, 0f, T("T_Paper"), null, FiestaPalette.Pink * 0.25f, true);

            Lit("M_Mango", Color.white, 0.55f, 0f, T("T_Mango"));
            Lit("M_Leaf", new Color(0.24f, 0.6f, 0.2f), 0.4f, 0f, null, null, null, true);
            Lit("M_Stem", new Color(0.4f, 0.26f, 0.12f), 0.2f, 0f);
            Lit("M_UbeSkin", Color.white, 0.2f, 0f, T("T_UbeSkin"));
            Lit("M_UbeFlesh", Color.white, 0.35f, 0f, T("T_UbeFlesh"), null, new Color(0.12f, 0.02f, 0.2f));
            Lit("M_Banana", Color.white, 0.45f, 0f, T("T_Banana"));
            Lit("M_Pinipig", Color.white, 0.2f, 0f, T("T_Pinipig"), new Vector2(2f, 2f));
            Lit("M_Bilao", Color.white, 0.2f, 0f, T("T_Weave"), new Vector2(2f, 2f));
            Transparent("M_NataDeCoco", new Color(0.92f, 0.98f, 1f, 0.72f), 0.92f);
            Lit("M_NataSyrup", new Color(1f, 0.92f, 0.7f), 0.85f, 0f);
            Lit("M_Glass", new Color(0.78f, 0.95f, 1f), 0.9f, 0.1f);

            Lit("M_NipaHut", Color.white, 0.15f, 0f, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ModAssets/Models/Baryo/NipaHut/building_nipa_hut.png"));
            Lit("M_Rocks", Color.white, 0.18f, 0f, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ModAssets/Models/Baryo/Rocks/Rocks_Stylized_Color.png"));
            Lit("M_Rooster", Color.white, 0.15f, 0f, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ModAssets/Models/Baryo/Rooster/chicken.png"));
            Lit("M_Chicken", Color.white, 0.15f, 0f, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ModAssets/Models/Baryo/Chicken/Chicken1.TGA.png"));

            Particle("M_ParticleSoft", T("T_Soft"), false, Color.white);
            Particle("M_ParticleSpark", T("T_Spark"), true, Color.white);
            Particle("M_ParticleDust", T("T_Dust"), false, new Color(1f, 1f, 1f, 0.85f));
            Particle("M_Confetti", T("T_Soft"), false, Color.white);
            ParticleLit("M_ParticleLeaf", Color.white);

            var sky = new Material(Shader.Find("HaloHalo/FiestaSkybox"));
            SaveMaterial("M_SkyMenu", sky);
            foreach (var level in LevelCatalog.Levels)
            {
                var levelSky = new Material(Shader.Find("HaloHalo/FiestaSkybox"));
                SaveMaterial("M_Sky_L" + level.Number, levelSky);
            }
            AssetDatabase.SaveAssets();
        }

        static void ConfigureSky(Material sky, Color top, Color horizon, Color sun, Vector3 sunEuler, float cover)
        {
            sky.SetColor("_TopColor", top);
            sky.SetColor("_HorizonColor", horizon);
            sky.SetColor("_BottomColor", Color.Lerp(horizon, new Color(0.45f, 0.55f, 0.4f), 0.6f));
            sky.SetColor("_SunColor", sun);
            Vector3 direction = -(Quaternion.Euler(sunEuler) * Vector3.forward);
            sky.SetVector("_SunDirection", new Vector4(direction.x, direction.y, direction.z, 0f));
            sky.SetFloat("_CloudCover", cover);
            sky.SetColor("_CloudShade", Color.Lerp(horizon, top, 0.35f));
            EditorUtility.SetDirty(sky);
        }

        static void CreateVolumeProfile()
        {
            Progress("Post-processing profile", 0.3f);
            string path = SettingsDir + "/FiestaVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                var component = profile.components[i];
                profile.components.RemoveAt(i);
                if (component) UnityEngine.Object.DestroyImmediate(component, true);
            }

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.32f);
            bloom.scatter.Override(0.62f);
            bloom.highQualityFiltering.Override(false);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.35f);
            color.contrast.Override(10f);
            color.saturation.Override(14f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.92f));

            var white = profile.Add<WhiteBalance>(true);
            white.temperature.Override(9f);
            white.tint.Override(2f);

            var shadows = profile.Add<ShadowsMidtonesHighlights>(true);
            shadows.shadows.Override(new Vector4(0.98f, 0.96f, 1.06f, 0.02f));
            shadows.highlights.Override(new Vector4(1.04f, 1.0f, 0.94f, 0f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.2f, 0.06f, 0.18f));

            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        static VolumeProfile Profile() => AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/FiestaVolumeProfile.asset");

        static void CreateGameAssets()
        {
            Progress("Linking game assets", 0.36f);
            string path = ResourcesDir + "/HaloHaloAssets.asset";
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(path);
            if (!assets)
            {
                assets = ScriptableObject.CreateInstance<GameAssets>();
                AssetDatabase.CreateAsset(assets, path);
            }
            assets.titleFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/ModAssets/Fonts/Bangers-Regular SDF.asset");
            assets.bodyFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Karting/Art/Fonts/Roboto-Black SDF.asset");
            if (!assets.bodyFont) assets.bodyFont = assets.titleFont;
            assets.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Karting/Audio/Music.mp3");
            assets.raceMusic = assets.menuMusic;
            assets.countdownClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Karting/Audio/StartSound01.wav");
            assets.goClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Karting/Audio/StartSound02.wav");
            assets.ingredientModels = new GameObject[IngredientInfo.Count];
            for (int i = 0; i < IngredientInfo.Count; i++)
                assets.ingredientModels[i] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Ingredients/Ingredient_" + (Ingredient)i + ".prefab");
            assets.confettiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/FiestaConfetti.prefab");
            assets.particleSoft = M("M_ParticleSoft");
            assets.particleSpark = M("M_ParticleSpark");
            assets.particleLeaf = M("M_ParticleLeaf");
            assets.dustMaterial = M("M_ParticleDust");
            assets.panelMaterial = M("M_Panel");
            assets.panelEdgeMaterial = M("M_PanelEdge");
            assets.starGoldMaterial = M("M_StarGold");
            assets.starEmptyMaterial = M("M_StarEmpty");
            assets.lockMaterial = M("M_Lock");
            assets.flagStringMaterial = M("M_FlagString");
            assets.flagMaterials = new Material[FiestaPalette.Bunting.Length];
            for (int i = 0; i < FiestaPalette.Bunting.Length; i++) assets.flagMaterials[i] = M("M_Flag" + i);
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
        }

        static void CreateConfettiPrefab()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ModAssets/Prefabs/Particle Prefabs/ConfettiCelebration.prefab");
            if (!source) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "FiestaConfetti";
            var confetti = M("M_Confetti");
            foreach (var renderer in instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = confetti;
                renderer.sharedMaterials = shared;
                if (renderer.renderMode == ParticleSystemRenderMode.Mesh && !renderer.mesh) renderer.renderMode = ParticleSystemRenderMode.Billboard;
            }
            foreach (var system in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.playOnAwake = true;
                main.loop = false;
            }
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabsDir + "/FiestaConfetti.prefab");
            UnityEngine.Object.DestroyImmediate(instance);
        }

        static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenesDir + "/" + LevelCatalog.MainMenuScene + ".unity", true)
            };
            string hubPath = ScenesDir + "/" + LevelCatalog.HubScene + ".unity";
            if (System.IO.File.Exists(hubPath)) scenes.Add(new EditorBuildSettingsScene(hubPath, true));
            foreach (var level in LevelCatalog.Levels)
                scenes.Add(new EditorBuildSettingsScene(ScenesDir + "/" + level.SceneName + ".unity", true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
