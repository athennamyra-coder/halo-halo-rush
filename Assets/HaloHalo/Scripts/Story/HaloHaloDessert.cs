using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaloHaloRush
{
    /// <summary>
    /// The 3D halo-halo served in the ending, made to look like a real one in a tall footed sundae glass:
    /// a saucer with a long spoon, and inside the glass (bottom to top) red gulaman, mixed sweets
    /// (nata de coco, saging, green gulaman, red beans), mangga with ube halaya, shaved ice with milk,
    /// pinipig, and an ube ice cream scoop sprinkled with pinipig on top.
    ///
    /// Everything is generated in code (no model files). The materials are assets in
    /// Assets/HaloHalo/Art/HaloHaloDessert, assigned on the prefab Resources/HaloHaloDessert so builds
    /// include them (menu: Halo-Halo Rush > Ending > Set Up Halo-Halo Dessert + Tita Nena Size).
    /// If the prefab or a material is missing it still works with plain materials made at runtime.
    ///
    /// StoryDirector spawns it on the shop counter with <see cref="Spawn"/> and plays
    /// <see cref="Assemble"/>: the saucer and glass pop up, each layer drops into the glass with a sound
    /// and a burst in its colour, then the scoop lands on top and the dessert turns slowly.
    /// Right-click the component > Preview builds it in the editor (not saved with the scene/prefab).
    /// </summary>
    public class HaloHaloDessert : MonoBehaviour
    {
        public const string ResourcePath = "HaloHaloDessert";

        public enum Part { Glass, Saucer, Spoon, RedJelly, GreenJelly, Nata, Banana, RedBean, Mango, Ube, Ice, Milk, Pinipig }

        [Tooltip("Overall size. 1 = about 1 m tall with the scoop. 0.85 sits well next to Tita Nena on the counter.")]
        public float size = 0.85f;
        [Tooltip("Turntable speed once it is made (degrees per second). 0 = it stays still.")]
        public float spinSpeed = 18f;
        [Tooltip("Seconds each layer takes to drop into the glass.")]
        public float layerTime = 0.45f;
        [Tooltip("Pause after each layer lands.")]
        public float layerPause = 0.18f;

        [Header("Materials (Assets/HaloHalo/Art/HaloHaloDessert)")]
        public Material glass;
        public Material saucer;
        public Material spoon;
        public Material redJelly;
        public Material greenJelly;
        public Material nata;
        public Material banana;
        public Material redBean;
        public Material mango;
        public Material ube;
        public Material ice;
        public Material milk;
        public Material pinipig;

        // ---------- Shape (design units = metres at size 1) ----------

        const float SaucerTop = 0.014f;   // the glass foot stands here
        const float BowlBottom = 0.19f;   // inside floor of the bowl
        const float BowlTop = 0.79f;      // rim
        const float Wall = 0.008f;        // glass thickness
        const float PlugInset = 0.01f;    // layers sit a little inside the glass so the pieces show in front
        const int Segments = 40;

        /// <summary>Inside radius of the bowl at height y: a narrow bottom flaring out like a tulip.</summary>
        public static float BowlRadius(float y)
        {
            if (y < 0.21f) return Mathf.Lerp(0.055f, 0.085f, Mathf.InverseLerp(0.18f, 0.21f, y));
            float k = Mathf.Clamp01((y - 0.21f) / (BowlTop - 0.21f));
            return 0.085f + 0.09f * Mathf.Pow(k, 0.75f);
        }

        /// <summary>A wavy line between two layers, like the uneven layers seen through a real glass.</summary>
        struct Boundary
        {
            public float y, a1, k1, p1, a2, k2, p2;

            public Boundary(float y, float a1 = 0f, float k1 = 0f, float p1 = 0f, float a2 = 0f, float k2 = 0f, float p2 = 0f)
            {
                this.y = y; this.a1 = a1; this.k1 = k1; this.p1 = p1; this.a2 = a2; this.k2 = k2; this.p2 = p2;
            }

            public float At(float angle) => y + a1 * Mathf.Sin(k1 * angle + p1) + a2 * Mathf.Sin(k2 * angle + p2);
        }

        static readonly Boundary[] Lines =
        {
            new Boundary(BowlBottom),
            new Boundary(0.30f, 0.014f, 2f, 0.4f, 0.006f, 5f, 1.1f),   // red gulaman | mixed sweets
            new Boundary(0.43f, 0.016f, 3f, 2.0f, 0.007f, 7f, 0.3f),   // mixed sweets | mangga + ube
            new Boundary(0.56f, 0.018f, 2f, 4.1f, 0.008f, 5f, 2.6f),   // mangga + ube | yelo + gatas
            new Boundary(0.70f, 0.012f, 3f, 1.3f, 0.005f, 6f, 0.9f),   // yelo + gatas | pinipig
            new Boundary(0.785f, 0.006f, 4f, 0.5f)                      // top of the pinipig
        };

        class Layer
        {
            public string name;
            public Transform root;
            public Color color;
            public float bottom;
            public float top;
        }

        Transform saucerRoot;
        Transform spoonRoot;
        Transform cup;
        Transform glassRoot;
        Transform scoop;
        readonly List<Layer> layers = new List<Layer>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly Dictionary<Part, Material> runtimeMaterials = new Dictionary<Part, Material>();
        static readonly Dictionary<PrimitiveType, Mesh> primitives = new Dictionary<PrimitiveType, Mesh>();
        bool built;

        // ---------- Spawning ----------

        /// <summary>Makes the dessert (from Resources/HaloHaloDessert when it exists) standing at
        /// <paramref name="position"/>, its spoon side towards <paramref name="towardsViewer"/>. Nothing is visible until Assemble.</summary>
        public static HaloHaloDessert Spawn(Vector3 position, Vector3 towardsViewer)
        {
            var prefab = Resources.Load<HaloHaloDessert>(ResourcePath);
            var dessert = prefab ? Instantiate(prefab) : new GameObject("HaloHaloGlass").AddComponent<HaloHaloDessert>();
            dessert.name = "HaloHaloGlass";
            Vector3 facing = Vector3.ProjectOnPlane(towardsViewer, Vector3.up);
            dessert.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing.sqrMagnitude > 0.001f ? -facing.normalized : Vector3.forward, Vector3.up));
            dessert.Build();
            dessert.HideAll();
            return dessert;
        }

        // ---------- Assembly animation ----------

        /// <summary>Plays the "making the halo-halo" animation. <paramref name="skip"/> is checked every
        /// frame; once it returns true everything jumps to the finished dessert.</summary>
        public IEnumerator Assemble(Func<bool> skip)
        {
            Build();
            HideAll();
            bool Skipping() => skip != null && skip();

            // 1. Saucer, glass and spoon pop up.
            foreach (var t in new[] { saucerRoot, glassRoot, spoonRoot }) t.gameObject.SetActive(true);
            GameAudio.Play(Sfx.Whoosh, 0.6f);
            float time = 0f;
            while (time < 0.45f && !Skipping())
            {
                time += Time.deltaTime;
                float k = EaseOutBack(Mathf.Clamp01(time / 0.45f));
                foreach (var t in new[] { saucerRoot, glassRoot, spoonRoot }) t.localScale = Vector3.one * k;
                yield return null;
            }
            foreach (var t in new[] { saucerRoot, glassRoot, spoonRoot }) t.localScale = Vector3.one;
            yield return Wait(0.2f, Skipping);

            // 2. The layers drop in, bottom first.
            for (int i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                layer.root.gameObject.SetActive(true);
                yield return Drop(layer.root, BowlTop + 0.14f - layer.bottom, Skipping);
                Landed(layer.top, layer.color, 1f + i * 0.08f, Skipping());
                yield return Wait(layerPause, Skipping);
            }

            // 3. The ube ice cream scoop with pinipig lands on top.
            scoop.gameObject.SetActive(true);
            yield return Drop(scoop, 0.45f, Skipping);
            Landed(scoop.localPosition.y + 0.1f, ColorOf(Part.Ube), 1.5f, Skipping());
            if (!Skipping()) GameAudio.Play(Sfx.Whoosh, 0.5f, 1.3f);

            if (spinSpeed > 0f)
            {
                var spinner = gameObject.GetComponent<Spinner>();
                if (!spinner) spinner = gameObject.AddComponent<Spinner>();
                spinner.speed = spinSpeed;
                spinner.bobHeight = 0f;
            }
        }

        IEnumerator Drop(Transform piece, float height, Func<bool> skipping)
        {
            Vector3 home = piece.localPosition;
            float time = 0f;
            while (time < layerTime && !skipping())
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / layerTime);
                // Falls (ease-in) and settles with a tiny bounce.
                float fall = 1f - k * k;
                float bounce = k > 0.82f ? Mathf.Sin((k - 0.82f) / 0.18f * Mathf.PI) * 0.012f : 0f;
                piece.localPosition = home + Vector3.up * (height * fall + bounce);
                yield return null;
            }
            piece.localPosition = home;
        }

        void Landed(float localHeight, Color color, float pitch, bool skipping)
        {
            if (skipping) return;
            GameAudio.Play(Sfx.Pickup, 0.7f, pitch);
            ParticleFactory.PickupBurst(cup.TransformPoint(new Vector3(0f, localHeight, 0f)), color);
        }

        static IEnumerator Wait(float seconds, Func<bool> skipping)
        {
            float time = 0f;
            while (time < seconds && !skipping())
            {
                time += Time.deltaTime;
                yield return null;
            }
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        void HideAll()
        {
            foreach (var t in new[] { saucerRoot, glassRoot, spoonRoot }) t.localScale = Vector3.zero;
            foreach (var layer in layers) layer.root.gameObject.SetActive(false);
            scoop.gameObject.SetActive(false);
        }

        // ---------- Building ----------

        [ContextMenu("Preview")]
        void Preview()
        {
            ClearPreview();
            Build();
        }

        [ContextMenu("Clear Preview")]
        void ClearPreview()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) DestroySafe(transform.GetChild(i).gameObject);
            foreach (var o in owned) DestroySafe(o);
            owned.Clear();
            runtimeMaterials.Clear();
            layers.Clear();
            built = false;
        }

        /// <summary>Builds the whole dessert (finished state). Called by Spawn/Assemble; safe to call twice.</summary>
        public void Build()
        {
            if (built) return;
            built = true;
            transform.localScale = Vector3.one * size;
            var random = new System.Random(20261211);

            saucerRoot = Piece("Saucer", transform, Lathe("Saucer", SaucerProfile(), Segments), Get(Part.Saucer), true);
            spoonRoot = BuildSpoon(transform);

            cup = NewChild("Cup", transform);
            cup.localPosition = Vector3.up * SaucerTop;
            var glassObject = Piece("Glass", cup, Lathe("Glass", GlassProfile(), Segments), Get(Part.Glass), false);
            glassRoot = glassObject;

            // Bottom to top, as in a real halo-halo.
            var gulaman = AddLayer("RedGulaman", 0, Part.RedJelly, 0f, random);
            for (int i = 0; i < 10; i++) Bit(gulaman, i < 7 ? Part.RedJelly : Part.GreenJelly, PrimitiveType.Cube, random, 0.038f, 0.055f, true);

            var sweets = AddLayer("Sweets_Nata_Saging", 1, Part.Milk, 0f, random);
            for (int i = 0; i < 6; i++) Bit(sweets, Part.Nata, PrimitiveType.Cube, random, 0.036f, 0.046f, true);
            for (int i = 0; i < 5; i++) Slice(sweets, Part.Banana, random);
            for (int i = 0; i < 4; i++) Bit(sweets, Part.GreenJelly, PrimitiveType.Cube, random, 0.03f, 0.04f, true);
            for (int i = 0; i < 3; i++) Bit(sweets, Part.RedJelly, PrimitiveType.Cube, random, 0.03f, 0.04f, true);
            for (int i = 0; i < 9; i++) Bean(sweets, random);

            var fruit = AddLayer("Mangga_UbeHalaya", 2, Part.Milk, 0f, random);
            for (int i = 0; i < 3; i++) Blob(fruit, Part.Mango, random, new Vector3(0.12f, 0.095f, 0.065f), i / 3f);
            for (int i = 0; i < 6; i++) Blob(fruit, Part.Ube, random, new Vector3(0.04f, 0.13f, 0.03f), (i + 0.5f) / 6f);

            var iceLayer = AddLayer("Yelo_Gatas", 3, Part.Ice, 0.01f, random);
            for (int i = 0; i < 4; i++) Blob(iceLayer, Part.Ube, random, new Vector3(0.035f, 0.11f, 0.025f), (i + 0.2f) / 4f);
            for (int i = 0; i < 4; i++) Blob(iceLayer, Part.Milk, random, new Vector3(0.08f, 0.05f, 0.03f), (i + 0.7f) / 4f);
            for (int i = 0; i < 7; i++) Bit(iceLayer, Part.Ice, PrimitiveType.Cube, random, 0.03f, 0.042f, true);

            var crunch = AddLayer("Pinipig", 4, Part.Pinipig, 0.03f, random);
            for (int i = 0; i < 14; i++) Bit(crunch, Part.Pinipig, PrimitiveType.Cube, random, 0.026f, 0.034f, true, new Vector3(1f, 0.3f, 0.75f));
            float top = Lines[5].y;
            float rim = BowlRadius(top) - PlugInset;
            for (int i = 0; i < 34; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)random.NextDouble()) * rim * 0.92f;
                float y = top + 0.03f * (1f - (r / rim) * (r / rim)) + 0.004f;
                var flake = Flake(crunch.root, random);
                flake.localPosition = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
            }

            // Ube ice cream scoop with pinipig on top (it sinks a little into the pinipig).
            scoop = NewChild("UbeScoop", cup);
            Vector3 scoopSize = new Vector3(0.172f, 0.142f, 0.172f);
            scoop.localPosition = new Vector3(0f, top + 0.125f, 0f);
            var ball = Piece("Scoop", scoop, LumpySphere(18, 28, 0.07f), Get(Part.Ube), true);
            ball.localScale = scoopSize;
            for (int i = 0; i < 28; i++)
            {
                Vector3 dir;
                do dir = new Vector3((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble(), (float)random.NextDouble() * 2f - 1f);
                while (dir.sqrMagnitude > 1f || dir.sqrMagnitude < 0.05f || dir.normalized.y < 0.35f);
                dir.Normalize();
                var flake = Flake(scoop, random);
                flake.localPosition = Vector3.Scale(dir, scoopSize) * 1.02f;
                flake.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            }
        }

        Layer AddLayer(string name, int index, Part fill, float dome, System.Random random)
        {
            var layer = new Layer
            {
                name = name,
                root = NewChild(name, cup),
                color = ColorOf(fill == Part.Milk ? Part.Nata : fill),
                bottom = Lines[index].y,
                top = Lines[index + 1].y
            };
            if (name.StartsWith("Mangga")) layer.color = ColorOf(Part.Mango);
            if (name.StartsWith("Yelo")) layer.color = ColorOf(Part.Ice);
            Piece("Fill", layer.root, LayerMesh(Lines[index], Lines[index + 1], dome, index == 0), Get(fill), true);
            layers.Add(layer);
            return layer;
        }

        // A piece pressed against the inside of the glass, somewhere in the layer.
        void Bit(Layer layer, Part part, PrimitiveType shape, System.Random random, float min, float max, bool tumble, Vector3? stretch = null)
        {
            float s = Mathf.Lerp(min, max, (float)random.NextDouble());
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float y = Mathf.Lerp(layer.bottom + s * 0.6f, layer.top - s * 0.6f, (float)random.NextDouble());
            var t = Piece(part.ToString(), layer.root, Primitive(shape), Get(part), false);
            Vector3 scale = Vector3.one * s;
            if (stretch.HasValue) scale = Vector3.Scale(scale, stretch.Value);
            t.localScale = scale;
            PlaceOnWall(t, angle, y, s * 0.5f); // deep enough that a tumbled corner stays inside the glass
            if (tumble) t.localRotation *= Quaternion.Euler((float)random.NextDouble() * 40f - 20f, (float)random.NextDouble() * 90f, (float)random.NextDouble() * 40f - 20f);
        }

        // A round saging slice, its cut face against the glass.
        void Slice(Layer layer, Part part, System.Random random)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float y = Mathf.Lerp(layer.bottom + 0.03f, layer.top - 0.03f, (float)random.NextDouble());
            var t = Piece("SagingSlice", layer.root, Primitive(PrimitiveType.Cylinder), Get(part), false);
            t.localScale = new Vector3(0.055f, 0.008f, 0.055f);
            PlaceOnWall(t, angle, y, 0.012f);
            t.localRotation *= Quaternion.Euler(90f, 0f, (float)random.NextDouble() * 30f);
        }

        // A small red bean.
        void Bean(Layer layer, System.Random random)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float y = Mathf.Lerp(layer.bottom + 0.015f, layer.top - 0.015f, (float)random.NextDouble());
            var t = Piece("RedBean", layer.root, Primitive(PrimitiveType.Sphere), Get(Part.RedBean), false);
            t.localScale = new Vector3(0.024f, 0.018f, 0.016f);
            PlaceOnWall(t, angle, y, 0.005f);
            t.localRotation *= Quaternion.Euler(0f, 0f, (float)random.NextDouble() * 180f);
        }

        // A soft flattened lump against the glass (mango piece, ube halaya streak, milk).
        void Blob(Layer layer, Part part, System.Random random, Vector3 scale, float around)
        {
            float angle = (around + (float)random.NextDouble() * 0.15f) * Mathf.PI * 2f;
            float y = Mathf.Lerp(layer.bottom + scale.y * 0.35f, layer.top - scale.y * 0.35f, (float)random.NextDouble());
            var t = Piece(part.ToString(), layer.root, Primitive(PrimitiveType.Sphere), Get(part), false);
            t.localScale = scale;
            PlaceOnWall(t, angle, y, scale.z * 0.35f);
            t.localRotation *= Quaternion.Euler(0f, 0f, (float)random.NextDouble() * 30f - 15f);
        }

        Transform Flake(Transform parent, System.Random random)
        {
            var t = Piece("PinipigFlake", parent, Primitive(PrimitiveType.Cube), Get(Part.Pinipig), false);
            float s = 0.024f + (float)random.NextDouble() * 0.014f;
            t.localScale = new Vector3(s, s * 0.3f, s * 0.7f);
            t.localRotation = Quaternion.Euler((float)random.NextDouble() * 30f - 15f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 30f - 15f);
            return t;
        }

        static void PlaceOnWall(Transform t, float angle, float y, float inset)
        {
            float r = BowlRadius(y) - Wall * 0.25f - inset;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            t.localPosition = outward * r + Vector3.up * y;
            t.localRotation = Quaternion.LookRotation(outward, Vector3.up);
        }

        Transform BuildSpoon(Transform parent)
        {
            var root = NewChild("Spoon", parent);
            root.localPosition = new Vector3(0.2f, SaucerTop + 0.022f, -0.14f);
            root.localRotation = Quaternion.Euler(-3f, -50f, 0f);
            var handle = Piece("Handle", root, Primitive(PrimitiveType.Cube), Get(Part.Spoon), true);
            handle.localScale = new Vector3(0.018f, 0.008f, 0.34f);
            handle.localPosition = new Vector3(0f, 0f, -0.07f);
            var end = Piece("HandleEnd", root, Primitive(PrimitiveType.Sphere), Get(Part.Spoon), true);
            end.localScale = new Vector3(0.026f, 0.007f, 0.04f);
            end.localPosition = new Vector3(0f, 0f, -0.24f);
            var bowl = Piece("Bowl", root, Primitive(PrimitiveType.Sphere), Get(Part.Spoon), true);
            bowl.localScale = new Vector3(0.06f, 0.016f, 0.085f);
            bowl.localPosition = new Vector3(0f, 0.002f, 0.135f);
            return root;
        }

        // ---------- Meshes ----------

        static List<Vector2> SaucerProfile()
        {
            return new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(0.27f, 0f), new Vector2(0.33f, 0.012f), new Vector2(0.352f, 0.03f),
                new Vector2(0.346f, 0.037f), new Vector2(0.31f, 0.028f), new Vector2(0.22f, 0.016f), new Vector2(0f, SaucerTop)
            };
        }

        /// <summary>Footed sundae glass: foot, stem with a knob, tulip bowl, rounded rim, then back down the
        /// inside so the far wall of the glass shows through the near one.</summary>
        static List<Vector2> GlassProfile()
        {
            var p = new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.155f, 0.008f), new Vector2(0.155f, 0.018f),
                new Vector2(0.14f, 0.026f), new Vector2(0.1f, 0.042f), new Vector2(0.065f, 0.065f), new Vector2(0.045f, 0.09f),
                new Vector2(0.036f, 0.108f), new Vector2(0.05f, 0.124f), new Vector2(0.036f, 0.14f), new Vector2(0.038f, 0.16f),
                new Vector2(0.058f, 0.18f)
            };
            for (int i = 0; i <= 14; i++)
            {
                float y = Mathf.Lerp(0.2f, BowlTop, i / 14f);
                p.Add(new Vector2(BowlRadius(y) + Wall, y));
            }
            p.Add(new Vector2(BowlRadius(BowlTop) + Wall * 0.5f, BowlTop + 0.006f));
            for (int i = 14; i >= 0; i--)
            {
                float y = Mathf.Lerp(BowlBottom, BowlTop, i / 14f);
                p.Add(new Vector2(BowlRadius(y), y));
            }
            p.Add(new Vector2(0f, BowlBottom));
            return p;
        }

        /// <summary>Surface of revolution around Y from a (radius, height) profile. Going up the profile the
        /// faces point outwards, going down they point inwards.</summary>
        Mesh Lathe(string name, IList<Vector2> profile, int segments)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            int rings = profile.Count;
            for (int i = 0; i < rings; i++)
                for (int s = 0; s <= segments; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    vertices.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x));
                    uvs.Add(new Vector2(s / (float)segments, i / (float)(rings - 1)));
                }
            Grid(triangles, rings, segments);
            return Finish(name, vertices, uvs, triangles, segments, rings);
        }

        /// <summary>One layer of filling: a solid between two wavy boundaries that follows the inside of
        /// the bowl, with a (domed) top and, for the bottom layer, a floor.</summary>
        Mesh LayerMesh(Boundary lower, Boundary upper, float dome, bool floor)
        {
            const int rows = 6;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int row = 0; row <= rows; row++)
            {
                float t = row / (float)rows;
                for (int s = 0; s <= Segments; s++)
                {
                    float a = s / (float)Segments * Mathf.PI * 2f;
                    float y = Mathf.Lerp(lower.At(a), upper.At(a), t);
                    float r = BowlRadius(y) - PlugInset;
                    vertices.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2(s / (float)Segments, t));
                }
            }
            Grid(triangles, rows + 1, Segments);
            int rowLength = Segments + 1;
            int topRing = rows * rowLength;
            // Domed top: two inner rings, then the centre.
            int ringA = vertices.Count;
            foreach (float f in new[] { 0.66f, 0.33f })
            {
                for (int s = 0; s <= Segments; s++)
                {
                    float a = s / (float)Segments * Mathf.PI * 2f;
                    Vector3 edge = vertices[topRing + s];
                    float y = Mathf.Lerp(upper.y + dome, upper.At(a), f * f);
                    vertices.Add(new Vector3(edge.x * f, y, edge.z * f));
                    uvs.Add(new Vector2(s / (float)Segments, 1f));
                }
            }
            int center = vertices.Count;
            vertices.Add(new Vector3(0f, upper.y + dome, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            int[] capRings = { topRing, ringA, ringA + rowLength };
            for (int c = 0; c < capRings.Length; c++)
                for (int s = 0; s < Segments; s++)
                {
                    int a = capRings[c] + s, b = a + 1;
                    if (c < capRings.Length - 1)
                    {
                        int inner = capRings[c + 1] + s;
                        triangles.Add(a); triangles.Add(inner); triangles.Add(b);
                        triangles.Add(b); triangles.Add(inner); triangles.Add(inner + 1);
                    }
                    else
                    {
                        triangles.Add(a); triangles.Add(center); triangles.Add(b);
                    }
                }
            if (floor)
            {
                int bottomCenter = vertices.Count;
                vertices.Add(new Vector3(0f, lower.y, 0f));
                uvs.Add(new Vector2(0.5f, 0f));
                for (int s = 0; s < Segments; s++)
                {
                    triangles.Add(bottomCenter); triangles.Add(s); triangles.Add(s + 1);
                }
            }
            return Finish("Layer", vertices, uvs, triangles, Segments, rows + 1);
        }

        /// <summary>Slightly lumpy ball for the ice cream scoop (unit radius).</summary>
        Mesh LumpySphere(int lat, int lon, float lump)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= lat; i++)
            {
                float theta = i / (float)lat * Mathf.PI;
                for (int j = 0; j <= lon; j++)
                {
                    float phi = j / (float)lon * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    float n = 1f + lump * Mathf.Sin(theta) * (0.6f * Mathf.Sin(3f * phi + 1.3f) * Mathf.Sin(2f * theta) + 0.4f * Mathf.Sin(5f * phi + 3f * theta + 0.7f));
                    // A flatter bottom where the scoop sits on the pinipig.
                    if (dir.y < -0.55f) n *= Mathf.Lerp(1f, 0.82f, Mathf.InverseLerp(-0.55f, -1f, dir.y));
                    vertices.Add(dir * n);
                    uvs.Add(new Vector2(j / (float)lon, 1f - i / (float)lat));
                }
            }
            int row = lon + 1;
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * row + j, b = a + 1, c = a + row, d = c + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            return Finish("Scoop", vertices, uvs, triangles, lon, lat + 1);
        }

        static void Grid(List<int> triangles, int rings, int segments)
        {
            int row = segments + 1;
            for (int i = 0; i < rings - 1; i++)
                for (int s = 0; s < segments; s++)
                {
                    int a = i * row + s, b = a + 1, c = a + row, d = c + 1;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
        }

        Mesh Finish(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, int segments, int rings)
        {
            var mesh = new Mesh { name = "HaloHalo_" + name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // Smooth the seam where the first and last columns meet.
            var normals = mesh.normals;
            int row = segments + 1;
            for (int i = 0; i < rings; i++)
            {
                int first = i * row, last = first + segments;
                if (last >= normals.Length) break;
                Vector3 n = (normals[first] + normals[last]).normalized;
                normals[first] = n;
                normals[last] = n;
            }
            mesh.normals = normals;
            mesh.RecalculateBounds();
            Own(mesh);
            return mesh;
        }

        static Mesh Primitive(PrimitiveType type)
        {
            if (primitives.TryGetValue(type, out var mesh) && mesh) return mesh;
            var temp = GameObject.CreatePrimitive(type);
            mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            DestroySafe(temp);
            primitives[type] = mesh;
            return mesh;
        }

        // ---------- Scene objects ----------

        Transform NewChild(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        Transform Piece(string name, Transform parent, Mesh mesh, Material material, bool shadows)
        {
            var t = NewChild(name, parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows && material != Get(Part.Glass) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return t;
        }

        void Own(UnityEngine.Object o)
        {
            if (!Application.isPlaying) o.hideFlags = HideFlags.DontSave;
            owned.Add(o);
        }

        static void DestroySafe(UnityEngine.Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        void OnDestroy()
        {
            foreach (var o in owned) DestroySafe(o);
            owned.Clear();
        }

        // ---------- Materials ----------

        Material Get(Part part)
        {
            var assigned = Assigned(part);
            if (assigned) return assigned;
            if (!runtimeMaterials.TryGetValue(part, out var m) || !m)
            {
                m = NewMaterial(part);
                Own(m);
                runtimeMaterials[part] = m;
            }
            return m;
        }

        Material Assigned(Part part)
        {
            switch (part)
            {
                case Part.Glass: return glass;
                case Part.Saucer: return saucer;
                case Part.Spoon: return spoon;
                case Part.RedJelly: return redJelly;
                case Part.GreenJelly: return greenJelly;
                case Part.Nata: return nata;
                case Part.Banana: return banana;
                case Part.RedBean: return redBean;
                case Part.Mango: return mango;
                case Part.Ube: return ube;
                case Part.Ice: return ice;
                case Part.Milk: return milk;
                default: return pinipig;
            }
        }

        /// <summary>Used by the editor set-up to assign the material assets.</summary>
        public void Assign(Part part, Material material)
        {
            switch (part)
            {
                case Part.Glass: glass = material; break;
                case Part.Saucer: saucer = material; break;
                case Part.Spoon: spoon = material; break;
                case Part.RedJelly: redJelly = material; break;
                case Part.GreenJelly: greenJelly = material; break;
                case Part.Nata: nata = material; break;
                case Part.Banana: banana = material; break;
                case Part.RedBean: redBean = material; break;
                case Part.Mango: mango = material; break;
                case Part.Ube: ube = material; break;
                case Part.Ice: ice = material; break;
                case Part.Milk: milk = material; break;
                default: pinipig = material; break;
            }
        }

        public static Color ColorOf(Part part)
        {
            switch (part)
            {
                case Part.Glass: return new Color(0.88f, 0.96f, 1f, 0.2f);
                case Part.Saucer: return new Color(0.97f, 0.97f, 0.98f);
                case Part.Spoon: return new Color(0.88f, 0.89f, 0.92f);
                case Part.RedJelly: return new Color(0.86f, 0.1f, 0.17f);
                case Part.GreenJelly: return new Color(0.24f, 0.68f, 0.3f);
                case Part.Nata: return new Color(0.93f, 0.95f, 0.88f);
                case Part.Banana: return new Color(0.92f, 0.7f, 0.34f);
                case Part.RedBean: return new Color(0.42f, 0.09f, 0.12f);
                case Part.Mango: return new Color(1f, 0.74f, 0.1f);
                case Part.Ube: return new Color(0.55f, 0.3f, 0.76f);
                case Part.Ice: return new Color(0.95f, 0.97f, 1f);
                case Part.Milk: return new Color(1f, 0.93f, 0.84f);
                default: return new Color(0.82f, 0.58f, 0.22f);
            }
        }

        /// <summary>A URP Lit material for one part (the editor set-up saves these as assets).</summary>
        public static Material NewMaterial(Part part)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader) { name = "M_HaloHalo_" + part };
            m.color = ColorOf(part);
            float smooth, metal = 0f;
            switch (part)
            {
                case Part.Glass: smooth = 0.95f; break;
                case Part.Saucer: smooth = 0.85f; break;
                case Part.Spoon: smooth = 0.75f; metal = 0.55f; break; // fully metallic looked black against the stall
                case Part.RedJelly:
                case Part.GreenJelly:
                case Part.Nata: smooth = 0.78f; break;
                case Part.Ice: smooth = 0.65f; break;
                case Part.RedBean:
                case Part.Mango: smooth = 0.45f; break;
                case Part.Ube: smooth = 0.2f; break; // ice cream and halaya are matte
                case Part.Pinipig: smooth = 0.15f; break;
                default: smooth = 0.35f; break;
            }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (part == Part.Glass) MakeTransparent(m);
            return m;
        }

        /// <summary>Switches a URP Lit material to alpha-blended transparent (for the glass).</summary>
        public static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
    }
}
