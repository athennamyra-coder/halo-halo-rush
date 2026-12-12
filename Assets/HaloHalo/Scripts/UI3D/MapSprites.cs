using UnityEngine;

namespace HaloHaloRush
{
    public static class MapSprites
    {
        static Sprite circle;
        static Sprite ring;
        static Sprite rounded;
        static Sprite arrow;
        static Sprite checker;
        static Sprite chevron;
        static Sprite triangle;

        public static Sprite Circle => circle ? circle : circle = Make("MapCircle", 64, (x, y, s) => Disc(x, y, s, 0.47f));
        public static Sprite Ring => ring ? ring : ring = Make("MapRing", 64, (x, y, s) => Mathf.Clamp01(Disc(x, y, s, 0.47f) - Disc(x, y, s, 0.33f)));
        public static Sprite Arrow => arrow ? arrow : arrow = Make("MapArrow", 64, ArrowShape);
        public static Sprite Triangle => triangle ? triangle : triangle = Make("MapTriangle", 64, TriangleShape);
        public static Sprite Chevron => chevron ? chevron : chevron = Make("MapChevron", 64, ChevronShape);
        public static Sprite Checker => checker ? checker : checker = MakeChecker();
        public static Sprite Star => star ? star : star = Make("MapStar", 64, StarShape);

        static Sprite star;
        static Sprite pause;
        static Sprite gear;
        static Sprite mapIcon;

        public static Sprite Pause => pause ? pause : pause = Make("IconPause", 64, (x, y, s) =>
        {
            bool bar = y > s * 0.18f && y < s * 0.82f && ((x > s * 0.22f && x < s * 0.42f) || (x > s * 0.58f && x < s * 0.78f));
            return bar ? 1f : 0f;
        });

        public static Sprite Gear => gear ? gear : gear = Make("IconGear", 64, (x, y, s) =>
        {
            float cx = s * 0.5f;
            float dx = x - cx;
            float dy = y - cx;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dy, dx);
            float teeth = Mathf.Cos(angle * 8f) > 0.3f ? s * 0.46f : s * 0.36f;
            float outer = Mathf.Clamp01(teeth - d + 0.5f);
            float hole = Mathf.Clamp01(s * 0.14f - d + 0.5f);
            return Mathf.Clamp01(outer - hole);
        });

        static Sprite phone;

        public static Sprite Phone => phone ? phone : phone = Make("IconPhone", 64, (x, y, s) =>
        {
            float u = x / s;
            float v = y / s;
            bool body = u > 0.26f && u < 0.74f && v > 0.08f && v < 0.92f;
            if (!body) return 0f;
            bool screen = u > 0.33f && u < 0.67f && v > 0.24f && v < 0.82f;
            float du = u - 0.5f;
            float dv = v - 0.15f;
            bool button = du * du + dv * dv < 0.0016f;
            return screen || button ? 0f : 1f;
        });

        public static Sprite MapIcon => mapIcon ? mapIcon : mapIcon = Make("IconMap", 64, (x, y, s) =>
        {
            float u = x / s;
            float v = y / s;
            if (u < 0.1f || u > 0.9f) return 0f;
            float panel = Mathf.Floor((u - 0.1f) / (0.8f / 3f));
            float shift = panel == 1f ? -0.06f : 0.06f;
            bool inside = v > 0.18f + shift && v < 0.82f + shift;
            float seam = Mathf.Abs(Mathf.Repeat(u - 0.1f, 0.8f / 3f));
            return inside && seam > 0.02f ? 1f : 0f;
        });

        static float StarShape(float x, float y, int size)
        {
            float cx = size * 0.5f;
            float dx = x - cx;
            float dy = y - cx;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dx, dy);
            float sector = Mathf.PI * 2f / 5f;
            float local = Mathf.Abs(Mathf.Repeat(angle + sector * 0.5f, sector) - sector * 0.5f) / (sector * 0.5f);
            float outer = size * 0.48f;
            float inner = size * 0.2f;
            float boundary = Mathf.Lerp(outer, inner, local);
            return Mathf.Clamp01(boundary - d + 0.5f);
        }

        public static Sprite Rounded
        {
            get
            {
                if (rounded) return rounded;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "MapRounded", wrapMode = TextureWrapMode.Clamp };
                float radius = 20f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                        float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f)));
                    }
                }
                texture.Apply();
                rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                rounded.name = "MapRounded";
                return rounded;
            }
        }

        delegate float Shape(float x, float y, int size);

        static Sprite Make(string name, int size, Shape shape)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(shape(x + 0.5f, y + 0.5f, size))));
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            return sprite;
        }

        static float Disc(float x, float y, int size, float radius)
        {
            float cx = size * 0.5f;
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx));
            return Mathf.Clamp01(radius * size - d + 0.5f);
        }

        static float Edge(Vector2 a, Vector2 b, Vector2 p)
        {
            return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        }

        static float Polygon(Vector2[] poly, Vector2 p, float scale)
        {
            float inside = float.MaxValue;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i] * scale;
                Vector2 b = poly[(i + 1) % poly.Length] * scale;
                float e = Edge(a, b, p) / Mathf.Max(0.001f, (b - a).magnitude);
                inside = Mathf.Min(inside, e);
            }
            return Mathf.Clamp01(inside + 0.5f);
        }

        static float ArrowShape(float x, float y, int size)
        {
            var poly = new[] { new Vector2(0.5f, 0.95f), new Vector2(0.12f, 0.08f), new Vector2(0.5f, 0.3f), new Vector2(0.88f, 0.08f) };
            var p = new Vector2(x, y);
            float a = Polygon(new[] { poly[0], poly[1], poly[2] }, p, size);
            float b = Polygon(new[] { poly[0], poly[2], poly[3] }, p, size);
            return Mathf.Max(a, b);
        }

        static float TriangleShape(float x, float y, int size)
        {
            return Polygon(new[] { new Vector2(0.5f, 0.92f), new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.12f) }, new Vector2(x, y), size);
        }

        static float ChevronShape(float x, float y, int size)
        {
            var p = new Vector2(x, y);
            float a = Polygon(new[] { new Vector2(0.5f, 0.95f), new Vector2(0.1f, 0.5f), new Vector2(0.3f, 0.5f) }, p, size);
            float b = Polygon(new[] { new Vector2(0.5f, 0.95f), new Vector2(0.7f, 0.5f), new Vector2(0.9f, 0.5f) }, p, size);
            float c = Polygon(new[] { new Vector2(0.5f, 0.55f), new Vector2(0.1f, 0.1f), new Vector2(0.3f, 0.1f) }, p, size);
            float d = Polygon(new[] { new Vector2(0.5f, 0.55f), new Vector2(0.7f, 0.1f), new Vector2(0.9f, 0.1f) }, p, size);
            return Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d));
        }

        static Sprite MakeChecker()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "MapChecker", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x < 4 || y < 4 || x >= size - 4 || y >= size - 4;
                    bool dark = ((x - 4) / 14 + (y - 4) / 14) % 2 == 0;
                    texture.SetPixel(x, y, border ? new Color(0.1f, 0.05f, 0.16f) : dark ? new Color(0.08f, 0.08f, 0.1f) : Color.white);
                }
            }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "MapChecker";
            return sprite;
        }
    }
}
