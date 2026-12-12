using System.IO;
using UnityEditor;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    /// <summary>
    /// Tools > Halo Halo Rush > Bake Kart Colors
    ///
    /// The Vespa uses one texture for the whole scooter (blue panels, white trim, seat, chrome, tyres), so tinting
    /// the material colors everything and blue x red only gives a muddy purple. This bakes, for each color in
    /// Resources/KartColors.asset, a copy of the texture where only the blue paint pixels are recolored (their
    /// shading, scratches and the "68" decal are kept). Metallic colors (Gintong Vespa) also get a
    /// metallic/smoothness map that makes only the painted panels shiny metal.
    ///
    /// Runs by itself (about a second after you stop editing) when a color in KartColors changes; the menu item
    /// forces a full re-bake. Output: Assets/HaloHalo/Art/KartColors. Source textures are only read, never changed.
    /// </summary>
    public static class KartColorBaker
    {
        public const string DataPath = "Assets/HaloHalo/Resources/KartColors.asset";
        const string OutFolder = "Assets/HaloHalo/Art/KartColors";
        const string BodyMaterialPath = "Assets/ModAssets/Models/Level 1 Baryo sa Umaga/_Generated/Materials/Vespa_Body.mat";
        const int MaxSize = 2048;
        const int Version = 1;

        // The original paint: hue ~208 degrees, saturation 0.3-0.5, value ~0.62 (measured on M_VespaKart_albedo).
        const float PaintHue = 208f;
        const float HueFull = 10f;
        const float HueEdge = 18f;
        const float PaintValue = 0.62f;
        const float PaintSaturation = 0.42f;

        static double changedAt = -1;

        [InitializeOnLoadMethod]
        static void Hook()
        {
            KartColorData.EditorChanged -= OnDataChanged;
            KartColorData.EditorChanged += OnDataChanged;
        }

        static void OnDataChanged(KartColorData data)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (changedAt < 0) EditorApplication.update += WaitThenBake;
            changedAt = EditorApplication.timeSinceStartup;
        }

        // Debounce: dragging the color picker calls OnValidate every frame; bake once it has settled.
        static void WaitThenBake()
        {
            if (EditorApplication.timeSinceStartup - changedAt < 1.0) return;
            EditorApplication.update -= WaitThenBake;
            changedAt = -1;
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Bake(false);
        }

        [MenuItem("Tools/Halo Halo Rush/Bake Kart Colors", false, 20)]
        static void BakeFromMenu()
        {
            int count = Bake(true);
            Debug.Log("[KartColor] Baked " + count + " paint(s) into " + OutFolder + ".");
        }

        /// <summary>Creates Resources/KartColors.asset with the default garage colors if it does not exist.</summary>
        public static KartColorData EnsureData()
        {
            var data = AssetDatabase.LoadAssetAtPath<KartColorData>(DataPath);
            if (data) return data;
            data = ScriptableObject.CreateInstance<KartColorData>();
            data.colors = KartColorData.Defaults();
            AssetDatabase.CreateAsset(data, DataPath);
            AssetDatabase.SaveAssets();
            return data;
        }

        /// <summary>Bakes the colors that changed (or all with force). Returns how many were baked.</summary>
        public static int Bake(bool force)
        {
            var data = EnsureData();
            Source source = null;
            int baked = 0;
            bool dirty = false;
            foreach (var color in data.colors)
            {
                if (color == null || string.IsNullOrEmpty(color.id)) continue;
                if (color.original || color.material)
                {
                    if (color.paintedAlbedo || color.paintedMetallic || !string.IsNullOrEmpty(color.bakedKey))
                    {
                        color.paintedAlbedo = null;
                        color.paintedMetallic = null;
                        color.bakedKey = "";
                        dirty = true;
                    }
                    continue;
                }
                bool metal = color.metallic > 0f;
                string key = Key(color);
                if (!force && color.bakedKey == key && color.paintedAlbedo && metal == (color.paintedMetallic != null)) continue;

                if (source == null) source = Source.Load();
                if (source == null) return baked;
                EnsureFolder(OutFolder);
                string albedoPath = OutFolder + "/" + color.id + "_Albedo.jpg";
                string metalPath = OutFolder + "/" + color.id + "_MetallicGloss.png";
                File.WriteAllBytes(albedoPath, source.Recolor(color.color).EncodeToJPG(92));
                Import(albedoPath, true);
                color.paintedAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (metal && source.HasMetal)
                {
                    File.WriteAllBytes(metalPath, source.Metal(color.metallic, color.smoothness).EncodeToPNG());
                    Import(metalPath, false);
                    color.paintedMetallic = AssetDatabase.LoadAssetAtPath<Texture2D>(metalPath);
                }
                else
                {
                    if (File.Exists(metalPath)) AssetDatabase.DeleteAsset(metalPath);
                    color.paintedMetallic = null;
                }
                color.bakedKey = key;
                baked++;
                dirty = true;
            }
            source?.Dispose();
            if (dirty)
            {
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }
            return baked;
        }

        static string Key(KartColorData.KartColor c)
        {
            return Version + ":" + ColorUtility.ToHtmlStringRGB(c.color) + ":" + c.metallic.ToString("0.00") + ":" + c.smoothness.ToString("0.00");
        }

        static void Import(string path, bool color)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = color;
            importer.alphaSource = color ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = MaxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        /// <summary>The Vespa's own albedo and metallic maps (read from disk), plus the blue-paint mask.</summary>
        class Source
        {
            int width, height;
            Color32[] albedo;
            Color32[] metal;
            float[] mask, value, saturation;

            public bool HasMetal => metal != null;

            public static Source Load()
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterialPath);
                if (!material)
                {
                    Debug.LogWarning("[KartColor] " + BodyMaterialPath + " not found; nothing baked.");
                    return null;
                }
                var s = new Source();
                var baseMap = Read(material.GetTexture("_BaseMap"), out s.width, out s.height);
                if (baseMap == null)
                {
                    Debug.LogWarning("[KartColor] The Vespa body material has no readable _BaseMap; nothing baked.");
                    return null;
                }
                s.albedo = baseMap;
                var metalMap = Read(material.GetTexture("_MetallicGlossMap"), out int mw, out int mh);
                if (metalMap != null) s.metal = Resample(metalMap, mw, mh, s.width, s.height);
                s.BuildMask();
                return s;
            }

            void BuildMask()
            {
                int n = albedo.Length;
                mask = new float[n];
                value = new float[n];
                saturation = new float[n];
                for (int i = 0; i < n; i++)
                {
                    Color.RGBToHSV(albedo[i], out float h, out float sat, out float v);
                    float dh = Mathf.Abs(Mathf.DeltaAngle(h * 360f, PaintHue));
                    float hue = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HueFull, HueEdge, dh));
                    float chroma = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.28f, sat));
                    float lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.18f, v));
                    mask[i] = hue * chroma * lit;
                    value[i] = v;
                    saturation[i] = sat;
                }
            }

            /// <summary>The albedo with the blue paint replaced by the target color, keeping its light and wear.</summary>
            public Texture2D Recolor(Color target)
            {
                var output = new Color32[albedo.Length];
                float targetGray = target.grayscale;
                for (int i = 0; i < albedo.Length; i++)
                {
                    float m = mask[i];
                    if (m <= 0.001f)
                    {
                        output[i] = albedo[i];
                        continue;
                    }
                    float shade = value[i] / PaintValue;
                    // Faded or dusty paint (less saturated than the clean panels) stays a bit greyer.
                    float vivid = Mathf.Pow(Mathf.Clamp01(saturation[i] / PaintSaturation), 0.6f);
                    Color paint = Color.Lerp(new Color(targetGray, targetGray, targetGray), target, vivid) * shade;
                    // Highlights baked into the texture go towards white instead of clipping.
                    if (shade > 1f) paint = Color.Lerp(paint, Color.white, Mathf.Clamp01((shade - 1f) * 0.6f));
                    paint.a = 1f;
                    output[i] = Color.Lerp(albedo[i], paint, m);
                }
                return Make(output, TextureFormat.RGB24, false);
            }

            /// <summary>Metallic (R) and smoothness (A) map: painted panels become metal; everything else is unchanged.</summary>
            public Texture2D Metal(float metallic, float smoothness)
            {
                var output = new Color32[metal.Length];
                byte metalByte = (byte)Mathf.RoundToInt(metallic * 255f);
                byte smoothByte = (byte)Mathf.RoundToInt(smoothness * 255f);
                for (int i = 0; i < metal.Length; i++)
                {
                    var o = metal[i];
                    float m = mask[i];
                    byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(o.r, metalByte, m));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(o.a, smoothByte, m));
                    output[i] = new Color32(r, r, r, a);
                }
                return Make(output, TextureFormat.RGBA32, true);
            }

            Texture2D Make(Color32[] pixels, TextureFormat format, bool linear)
            {
                var texture = new Texture2D(width, height, format, false, linear);
                texture.SetPixels32(pixels);
                texture.Apply(false);
                return texture;
            }

            public void Dispose()
            {
                albedo = metal = null;
                mask = value = saturation = null;
            }

            /// <summary>Reads a texture's source file (no import settings are touched), halved down to MaxSize.</summary>
            static Color32[] Read(Texture texture, out int w, out int h)
            {
                w = h = 0;
                if (!texture) return null;
                string path = AssetDatabase.GetAssetPath(texture);
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                var temp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!temp.LoadImage(File.ReadAllBytes(path)))
                {
                    Object.DestroyImmediate(temp);
                    return null;
                }
                var pixels = temp.GetPixels32();
                w = temp.width;
                h = temp.height;
                Object.DestroyImmediate(temp);
                while (w > MaxSize && h > MaxSize && w % 2 == 0 && h % 2 == 0) pixels = Halve(pixels, ref w, ref h);
                return pixels;
            }

            static Color32[] Halve(Color32[] src, ref int w, ref int h)
            {
                int dw = w / 2, dh = h / 2;
                var dst = new Color32[dw * dh];
                for (int y = 0; y < dh; y++)
                {
                    int r0 = (y * 2) * w, r1 = (y * 2 + 1) * w;
                    for (int x = 0; x < dw; x++)
                    {
                        Color32 a = src[r0 + x * 2], b = src[r0 + x * 2 + 1], c = src[r1 + x * 2], d = src[r1 + x * 2 + 1];
                        dst[y * dw + x] = new Color32(
                            (byte)((a.r + b.r + c.r + d.r + 2) >> 2),
                            (byte)((a.g + b.g + c.g + d.g + 2) >> 2),
                            (byte)((a.b + b.b + c.b + d.b + 2) >> 2),
                            (byte)((a.a + b.a + c.a + d.a + 2) >> 2));
                    }
                }
                w = dw;
                h = dh;
                return dst;
            }

            static Color32[] Resample(Color32[] src, int sw, int sh, int dw, int dh)
            {
                if (sw == dw && sh == dh) return src;
                var dst = new Color32[dw * dh];
                for (int y = 0; y < dh; y++)
                {
                    int sy = Mathf.Min(sh - 1, y * sh / dh);
                    for (int x = 0; x < dw; x++) dst[y * dw + x] = src[sy * sw + Mathf.Min(sw - 1, x * sw / dw)];
                }
                return dst;
            }
        }
    }
}
