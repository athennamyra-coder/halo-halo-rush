using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// Draws every phone sprite in code (rounded panels, soft shadow, app tiles and icons), so the
    /// phone works without any image files. Any sprite assigned on the PhoneSystem prefab is used instead.
    /// Shapes are signed-distance functions in 0..1 space (y up), anti-aliased over one pixel.
    /// </summary>
    public static class PhoneSprites
    {
        const int IconSize = 128;
        const int SliceSize = 160;
        const int SliceBorder = 64;

        delegate float Shape(Vector2 p);

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        // ---------- Panels ----------

        /// <summary>White rounded rectangle for 9-slicing. Use Round(image, radius) to pick the corner radius.</summary>
        public static Sprite Rounded => Cached("Rounded", MakeRounded);

        /// <summary>Blurred rounded rectangle used as a soft drop shadow.</summary>
        public static Sprite SoftShadow => Cached("SoftShadow", MakeShadow);

        /// <summary>Hollow rounded frame for the phone bezel: the middle stays see-through so the frosted screen shows the game.</summary>
        public static Sprite Frame => Cached("Frame", MakeFrame);

        /// <summary>Frame thickness in sprite pixels; on screen it is FrameInset * radius / 64 (12 for a 48 radius).</summary>
        public const int FrameInset = 16;

        public static Sprite Circle => Cached("Circle", () => MakeIcon("PhoneCircle", 256, p => Disc(p, new Vector2(0.5f, 0.5f), 0.495f)));

        // ---------- Icons ----------

        public static Sprite ChatBubble => Cached("Chat", () => MakeIcon("IconChat", IconSize, p => Mathf.Min(Box(p, new Vector2(0.5f, 0.57f), new Vector2(0.38f, 0.27f), 0.2f), Poly(p, new Vector2(0.22f, 0.36f), new Vector2(0.44f, 0.36f), new Vector2(0.17f, 0.12f)))));

        public static Sprite MusicNote => Cached("Note", () => MakeIcon("IconNote", IconSize, p =>
        {
            float d = Disc(p, new Vector2(0.3f, 0.24f), 0.12f);
            d = Mathf.Min(d, Disc(p, new Vector2(0.72f, 0.32f), 0.12f));
            d = Mathf.Min(d, Segment(p, new Vector2(0.405f, 0.26f), new Vector2(0.405f, 0.78f), 0.045f));
            d = Mathf.Min(d, Segment(p, new Vector2(0.825f, 0.34f), new Vector2(0.825f, 0.86f), 0.045f));
            return Mathf.Min(d, Segment(p, new Vector2(0.405f, 0.77f), new Vector2(0.825f, 0.85f), 0.075f));
        }));

        public static Sprite Checklist => Cached("List", () => MakeIcon("IconList", IconSize, p =>
        {
            float d = 1f;
            foreach (float y in new[] { 0.77f, 0.5f, 0.23f })
            {
                d = Mathf.Min(d, Box(p, new Vector2(0.2f, y), new Vector2(0.085f, 0.085f), 0.03f));
                d = Mathf.Min(d, Segment(p, new Vector2(0.4f, y), new Vector2(0.86f, y), 0.05f));
            }
            return d;
        }));

        public static Sprite Signal => Cached("Signal", () => MakeIcon("IconSignal", IconSize, p =>
        {
            float d = 1f;
            float[] heights = { 0.3f, 0.5f, 0.7f, 0.9f };
            for (int i = 0; i < 4; i++)
            {
                float h = heights[i];
                d = Mathf.Min(d, Box(p, new Vector2(0.14f + i * 0.24f, 0.06f + h * 0.5f), new Vector2(0.08f, h * 0.5f), 0.03f));
            }
            return d;
        }));

        public static Sprite Battery => Cached("Battery", () => MakeIcon("IconBattery", IconSize, p =>
        {
            float body = Mathf.Abs(Box(p, new Vector2(0.45f, 0.5f), new Vector2(0.37f, 0.22f), 0.07f)) - 0.035f;
            float fill = Box(p, new Vector2(0.37f, 0.5f), new Vector2(0.24f, 0.13f), 0.03f);
            float nub = Box(p, new Vector2(0.89f, 0.5f), new Vector2(0.035f, 0.09f), 0.02f);
            return Mathf.Min(body, Mathf.Min(fill, nub));
        }));

        public static Sprite Bluetooth => Cached("Bluetooth", () => MakeIcon("IconBluetooth", IconSize, p =>
        {
            const float w = 0.055f;
            float d = Segment(p, new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.92f), w);
            d = Mathf.Min(d, Segment(p, new Vector2(0.5f, 0.92f), new Vector2(0.74f, 0.7f), w));
            d = Mathf.Min(d, Segment(p, new Vector2(0.74f, 0.7f), new Vector2(0.27f, 0.29f), w));
            d = Mathf.Min(d, Segment(p, new Vector2(0.5f, 0.08f), new Vector2(0.74f, 0.3f), w));
            return Mathf.Min(d, Segment(p, new Vector2(0.74f, 0.3f), new Vector2(0.27f, 0.71f), w));
        }));

        public static Sprite Play => Cached("Play", () => MakeIcon("IconPlay", IconSize, p => Poly(p, new Vector2(0.3f, 0.16f), new Vector2(0.84f, 0.5f), new Vector2(0.3f, 0.84f)) - 0.01f));

        public static Sprite Pause => Cached("Pause", () => MakeIcon("IconPause", IconSize, p => Mathf.Min(Box(p, new Vector2(0.33f, 0.5f), new Vector2(0.1f, 0.32f), 0.04f), Box(p, new Vector2(0.67f, 0.5f), new Vector2(0.1f, 0.32f), 0.04f))));

        public static Sprite Next => Cached("Next", () => MakeIcon("IconNext", IconSize, p => Mathf.Min(Poly(p, new Vector2(0.16f, 0.18f), new Vector2(0.66f, 0.5f), new Vector2(0.16f, 0.82f)), Box(p, new Vector2(0.76f, 0.5f), new Vector2(0.06f, 0.32f), 0.03f))));

        public static Sprite Previous => Cached("Previous", () => MakeIcon("IconPrevious", IconSize, p => Mathf.Min(Poly(p, new Vector2(0.84f, 0.82f), new Vector2(0.34f, 0.5f), new Vector2(0.84f, 0.18f)), Box(p, new Vector2(0.24f, 0.5f), new Vector2(0.06f, 0.32f), 0.03f))));

        public static Sprite Shuffle => Cached("Shuffle", () => MakeIcon("IconShuffle", IconSize, p =>
        {
            float d = Segment(p, new Vector2(0.12f, 0.27f), new Vector2(0.7f, 0.72f), 0.05f);
            d = Mathf.Min(d, Segment(p, new Vector2(0.12f, 0.73f), new Vector2(0.7f, 0.28f), 0.05f));
            d = Mathf.Min(d, Poly(p, new Vector2(0.64f, 0.58f), new Vector2(0.92f, 0.72f), new Vector2(0.64f, 0.86f)));
            return Mathf.Min(d, Poly(p, new Vector2(0.64f, 0.14f), new Vector2(0.92f, 0.28f), new Vector2(0.64f, 0.42f)));
        }));

        public static Sprite Repeat => Cached("Repeat", () => MakeIcon("IconRepeat", IconSize, p =>
        {
            float loop = Mathf.Abs(Box(p, new Vector2(0.5f, 0.5f), new Vector2(0.36f, 0.24f), 0.17f)) - 0.045f;
            loop = Mathf.Max(loop, -Box(p, new Vector2(0.7f, 0.74f), new Vector2(0.07f, 0.08f), 0f));
            loop = Mathf.Max(loop, -Box(p, new Vector2(0.3f, 0.26f), new Vector2(0.07f, 0.08f), 0f));
            float a = Poly(p, new Vector2(0.6f, 0.6f), new Vector2(0.82f, 0.74f), new Vector2(0.6f, 0.88f));
            float b = Poly(p, new Vector2(0.4f, 0.4f), new Vector2(0.18f, 0.26f), new Vector2(0.4f, 0.12f));
            return Mathf.Min(loop, Mathf.Min(a, b));
        }));

        public static Sprite Volume => Cached("Volume", () => MakeIcon("IconVolume", IconSize, p =>
        {
            float d = Speaker(p);
            d = Mathf.Min(d, Arc(p, new Vector2(0.5f, 0.5f), 0.19f, 0.055f, -50f, 50f));
            return Mathf.Min(d, Arc(p, new Vector2(0.5f, 0.5f), 0.34f, 0.055f, -50f, 50f));
        }));

        public static Sprite VolumeLow => Cached("VolumeLow", () => MakeIcon("IconVolumeLow", IconSize, p => Mathf.Min(Speaker(p), Arc(p, new Vector2(0.5f, 0.5f), 0.19f, 0.055f, -50f, 50f))));

        public static Sprite Close => Cached("Close", () => MakeIcon("IconClose", IconSize, p => Mathf.Min(Segment(p, new Vector2(0.27f, 0.27f), new Vector2(0.73f, 0.73f), 0.07f), Segment(p, new Vector2(0.27f, 0.73f), new Vector2(0.73f, 0.27f), 0.07f))));

        public static Sprite Back => Cached("Back", () => MakeIcon("IconBack", IconSize, p => Mathf.Min(Segment(p, new Vector2(0.62f, 0.16f), new Vector2(0.32f, 0.5f), 0.075f), Segment(p, new Vector2(0.32f, 0.5f), new Vector2(0.62f, 0.84f), 0.075f))));

        public static Sprite Check => Cached("Check", () => MakeIcon("IconCheck", IconSize, p => Mathf.Min(Segment(p, new Vector2(0.24f, 0.52f), new Vector2(0.43f, 0.32f), 0.075f), Segment(p, new Vector2(0.43f, 0.32f), new Vector2(0.78f, 0.72f), 0.075f))));

        public static Sprite Ring => Cached("Ring", () => MakeIcon("IconRing", IconSize, p => Mathf.Abs(Disc(p, new Vector2(0.5f, 0.5f), 0.42f)) - 0.05f));

        public static Sprite Map => MapSprites.MapIcon;

        /// <summary>Plain vertical gradient (no rounded corners) for the home-screen wallpaper.</summary>
        public static Sprite VerticalGradient(Color top, Color bottom)
        {
            string key = "Grad" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
            return Cached(key, () =>
            {
                const int h = 128;
                var texture = new Texture2D(4, h, TextureFormat.RGBA32, false) { name = "PhoneGradient", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                var pixels = new Color32[4 * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < 4; x++) pixels[y * 4 + x] = Color.Lerp(bottom, top, y / (h - 1f));
                texture.SetPixels32(pixels);
                texture.Apply(false);
                return Sprite.Create(texture, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        /// <summary>App icon background: rounded square with a top-to-bottom gradient.</summary>
        public static Sprite AppTile(Color top, Color bottom)
        {
            string key = "Tile" + ColorUtility.ToHtmlStringRGB(top) + ColorUtility.ToHtmlStringRGB(bottom);
            return Cached(key, () =>
            {
                var texture = NewTexture("PhoneAppTile", IconSize);
                var pixels = new Color32[IconSize * IconSize];
                for (int y = 0; y < IconSize; y++)
                {
                    for (int x = 0; x < IconSize; x++)
                    {
                        var p = new Vector2((x + 0.5f) / IconSize, (y + 0.5f) / IconSize);
                        float a = Coverage(Box(p, new Vector2(0.5f, 0.5f), new Vector2(0.495f, 0.495f), 0.23f), IconSize);
                        var c = Color.Lerp(bottom, top, p.y);
                        c.a = a;
                        pixels[y * IconSize + x] = c;
                    }
                }
                texture.SetPixels32(pixels);
                texture.Apply(true);
                return Sprite.Create(texture, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        // ---------- Helpers for Images ----------

        /// <summary>Makes an Image a rounded rectangle with the given corner radius (in 1080p UI units).</summary>
        public static Image Round(Image image, float radius)
        {
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = SliceBorder / Mathf.Max(1f, radius);
            return image;
        }

        /// <summary>Makes an Image a hollow rounded frame with the given outer corner radius (inner radius = 0.75 x radius).</summary>
        public static Image Bezel(Image image, float radius)
        {
            image.sprite = Frame;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = SliceBorder / Mathf.Max(1f, radius);
            return image;
        }

        /// <summary>Soft shadow image behind a rounded panel; spread is how far the blur reaches past the panel.</summary>
        public static Image Shadow(Image image, float spread)
        {
            image.sprite = SoftShadow;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 96f / Mathf.Max(8f, spread * 2.4f);
            return image;
        }

        // ---------- Texture builders ----------

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var sprite) && sprite) return sprite;
            sprite = make();
            cache[key] = sprite;
            return sprite;
        }

        static Texture2D NewTexture(string name, int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
        }

        static Sprite MakeIcon(string name, int size, Shape shape)
        {
            var texture = NewTexture(name, size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    byte a = (byte)Mathf.RoundToInt(Coverage(shape(p), size) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeRounded()
        {
            int size = SliceSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "PhoneRounded", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = BoxPx(new Vector2(x + 0.5f - half, y + 0.5f - half), new Vector2(half, half), SliceBorder);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(SliceBorder, SliceBorder, SliceBorder, SliceBorder));
        }

        static Sprite MakeFrame()
        {
            int size = SliceSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "PhoneFrame", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float outer = BoxPx(p, new Vector2(half, half), SliceBorder);
                    float inner = BoxPx(p, new Vector2(half - FrameInset, half - FrameInset), SliceBorder - FrameInset);
                    float a = Mathf.Clamp01(0.5f - outer) * Mathf.Clamp01(0.5f + inner);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(SliceBorder, SliceBorder, SliceBorder, SliceBorder));
        }

        static Sprite MakeShadow()
        {
            const int size = 224;
            const int border = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "PhoneShadow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = BoxPx(new Vector2(x + 0.5f - half, y + 0.5f - half), new Vector2(half - 40f, half - 40f), 36f);
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-30f, 40f, d));
                    pixels[y * size + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a * a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        // ---------- Signed distance functions (negative inside) ----------

        static float Coverage(float distance, int size) => Mathf.Clamp01(0.5f - distance * size);

        static float Disc(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Segment(Vector2 p, Vector2 a, Vector2 b, float halfWidth)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - halfWidth;
        }

        static float Box(Vector2 p, Vector2 c, Vector2 half, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(radius, radius);
            Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static float BoxPx(Vector2 p, Vector2 half, float radius)
        {
            return Box(p, Vector2.zero, half, radius);
        }

        // Convex polygon: largest distance to any edge line (vertex order does not matter).
        static float Poly(Vector2 p, params Vector2[] v)
        {
            float area = 0f;
            for (int i = 0; i < v.Length; i++)
            {
                var a = v[i];
                var b = v[(i + 1) % v.Length];
                area += a.x * b.y - b.x * a.y;
            }
            float sign = area >= 0f ? 1f : -1f;
            float d = -1f;
            for (int i = 0; i < v.Length; i++)
            {
                var a = v[i];
                var b = v[(i + 1) % v.Length];
                var e = (b - a).normalized;
                var n = new Vector2(e.y, -e.x) * sign;
                d = Mathf.Max(d, Vector2.Dot(p - a, n));
            }
            return d;
        }

        static float Arc(Vector2 p, Vector2 c, float r, float halfWidth, float fromDeg, float toDeg)
        {
            Vector2 d = p - c;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            if (angle >= fromDeg && angle <= toDeg) return Mathf.Abs(d.magnitude - r) - halfWidth;
            var e0 = c + new Vector2(Mathf.Cos(fromDeg * Mathf.Deg2Rad), Mathf.Sin(fromDeg * Mathf.Deg2Rad)) * r;
            var e1 = c + new Vector2(Mathf.Cos(toDeg * Mathf.Deg2Rad), Mathf.Sin(toDeg * Mathf.Deg2Rad)) * r;
            return Mathf.Min((p - e0).magnitude, (p - e1).magnitude) - halfWidth;
        }

        static float Speaker(Vector2 p)
        {
            float box = Box(p, new Vector2(0.18f, 0.5f), new Vector2(0.09f, 0.12f), 0.02f);
            float cone = Poly(p, new Vector2(0.24f, 0.38f), new Vector2(0.46f, 0.18f), new Vector2(0.46f, 0.82f), new Vector2(0.24f, 0.62f));
            return Mathf.Min(box, cone);
        }
    }
}
