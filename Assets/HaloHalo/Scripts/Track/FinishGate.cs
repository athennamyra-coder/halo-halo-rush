using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>
    /// The look of a finish line, built from a few settings so one prefab (Assets/HaloHalo/Prefabs/FinishLine.prefab)
    /// serves every level. It sits on the same GameObject as <see cref="FinishLine"/> (the trigger script that ends the
    /// race through LevelManager) and its BoxCollider (the trigger, sized here to <see cref="width"/>).
    ///
    /// The object's position is the road centre at the line and its forward (blue arrow) is the driving direction:
    /// FinishLine ignores karts crossing the other way.
    ///
    /// Styles:
    ///  - KartingArch: Level 1's look (Karting start/finish arch, "FIESTA FINISH!" banner, two banderitas).
    ///  - Bamboo: Level 2's beach look (bamboo poles and beam, big "FINISH / TAPOS NA!" banner, banderitas,
    ///    checkered flags on the poles and a checkered strip painted on the road).
    ///
    /// The visuals are generated (in the editor too, but never saved into the scene), so changing a setting in the
    /// Inspector rebuilds them. Edit the prefab's settings, not the generated children.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(FinishLine))]
    [RequireComponent(typeof(BoxCollider))]
    public class FinishGate : MonoBehaviour
    {
        public enum Style { KartingArch, Bamboo }

        public Style style = Style.KartingArch;
        [Tooltip("Width between the poles in metres: the road width plus about 1.3 m on each side.")]
        public float width = 10f;

        [Header("Banner (approach = the side drivers see while heading to the finish)")]
        public string approachTitle = "FIESTA FINISH!";
        public string approachSubtitle = "";
        public string farTitle = "HALO-HALO RUSH";
        public string farSubtitle = "";

        [Header("Extras")]
        [Tooltip("Black-and-white checkered strip painted across the road.")]
        public bool checkeredStrip;
        [Tooltip("Solid colliders on the bamboo poles. Leave off when the road has side walls (the poles stand outside them), so karts can never snag on them.")]
        public bool solidPoles;

        [Header("Assets")]
        public GameObject archPrefab;
        public Material bannerMaterial;
        public Material bambooMaterial;
        public Material checkerMaterial;

        const string VisualName = "FinishGate_Visual";
        static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

        Transform visual;
#if UNITY_EDITOR
        bool rebuildQueued;
#endif

        void OnEnable()
        {
            FitTrigger();
            Build();
        }

        void OnDisable()
        {
            Clear();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            width = Mathf.Max(4f, width);
            if (rebuildQueued) return;
            rebuildQueued = true;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                rebuildQueued = false;
                if (!this || !isActiveAndEnabled) return;
                FitTrigger();
                Build();
            };
        }
#endif

        /// <summary>The trigger spans the whole gate, 7 m tall, so a kart can't slip past it.</summary>
        void FitTrigger()
        {
            var box = GetComponent<BoxCollider>();
            if (!box) return;
            box.isTrigger = true;
            box.size = new Vector3(width, 7.2f, 1.7f);
            box.center = new Vector3(0f, 2.95f, 0f);
        }

        /// <summary>Removes the generated visuals (the editor setup calls this before saving the prefab).</summary>
        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name != VisualName) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
            visual = null;
        }

        /// <summary>Removes and regenerates the gate's visuals from the current settings.</summary>
        public void Build()
        {
            Clear();
#if UNITY_EDITOR
            // Inside the prefab editor only the trigger and the gizmo are shown, so nothing generated can end up saved in the prefab.
            if (!Application.isPlaying && UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null) return;
            if (UnityEditor.EditorUtility.IsPersistent(gameObject)) return;
#endif
            visual = new GameObject(VisualName).transform;
            visual.SetParent(transform, false);
            if (style == Style.Bamboo) BuildBamboo();
            else BuildKartingArch();
            if (checkeredStrip) BuildRoadStrip();
            if (!Application.isPlaying)
                foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
        }

        // ---------- Level 1 look ----------

        void BuildKartingArch()
        {
            if (archPrefab)
            {
                var arch = Instantiate(archPrefab, visual);
                arch.name = "Arch";
                arch.transform.localPosition = Vector3.zero;
                arch.transform.localRotation = Quaternion.identity;
                arch.transform.localScale = new Vector3(width / 13.62f, 1f, 1f);
                // Only the mesh is wanted: the trigger and scripts are on this object.
                foreach (var behaviour in arch.GetComponentsInChildren<MonoBehaviour>(true)) Kill(behaviour);
                foreach (var col in arch.GetComponentsInChildren<Collider>(true)) Kill(col);
            }
            Banner(7.4f, width * 0.72f, 1.5f, 8f, 9f, 0.05f);
            Banderitas.Create("FinishBunting", visual, new Vector3(-width * 0.5f, 6.4f, 0f), new Vector3(width * 0.5f, 6.4f, 0f), 1.0f, 0.75f, 0);
            Banderitas.Create("FinishBunting2", visual, new Vector3(-width * 0.5f, 5.6f, 1.2f), new Vector3(width * 0.5f, 5.6f, 1.2f), 1.4f, 0.6f, 0);
        }

        // ---------- Level 2 (beach) look ----------

        void BuildBamboo()
        {
            float half = width * 0.5f;
            const float poleHeight = 8.8f;
            for (int side = -1; side <= 1; side += 2)
            {
                var pole = Bamboo("BambooPole", new Vector3(side * half, -0.4f + poleHeight * 0.5f, 0f), Quaternion.identity, poleHeight, 0.34f);
                if (solidPoles && Application.isPlaying)
                {
                    var capsule = pole.AddComponent<CapsuleCollider>();
                    capsule.radius = 0.5f;
                    capsule.height = 2f;
                }
                // Checkered flag on top of each pole, leaning outward.
                var flagRoot = new GameObject("CheckeredFlag").transform;
                flagRoot.SetParent(visual, false);
                flagRoot.localPosition = new Vector3(side * half, poleHeight - 0.5f, 0f);
                flagRoot.localRotation = Quaternion.Euler(0f, 0f, -side * 12f);
                Bamboo("FlagStick", new Vector3(0f, 0.7f, 0f), Quaternion.identity, 1.4f, 0.08f, flagRoot);
                var cloth = CheckerQuad("Cloth", flagRoot, new Vector3(side * 0.75f, 1.05f, 0f), new Vector2(1.4f, 0.9f), 4, 3);
                cloth.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 4f);
            }
            // Cross beams: one at the top, one under the banner.
            Bamboo("TopBeam", new Vector3(0f, poleHeight - 0.9f, 0f), Quaternion.Euler(0f, 0f, 90f), width + 0.8f, 0.26f);
            Bamboo("LowBeam", new Vector3(0f, 4.55f, 0f), Quaternion.Euler(0f, 0f, 90f), width + 0.5f, 0.2f);

            float bannerWidth = Mathf.Min(width * 0.86f, 13f);
            float subtitleSize = Mathf.Min(Fit(approachSubtitle, 6.5f, bannerWidth), Fit(farSubtitle, 6.5f, bannerWidth));
            Banner(6.1f, bannerWidth, 2.5f, Fit(approachTitle, 13f, bannerWidth), Fit(farTitle, 13f, bannerWidth), 0.45f, subtitleSize, -0.72f);

            // Banderitas: one across the very top, two fanning down outside each pole (away from the road).
            float top = poleHeight - 0.45f;
            Banderitas.Create("TopBunting", visual, new Vector3(-half, top, 0f), new Vector3(half, top, 0f), 0.35f, 0.45f, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                Banderitas.Create("SideBuntingFront", visual, new Vector3(side * half, top - 0.3f, 0.25f), new Vector3(side * (half + 3.4f), 0.9f, 1.6f), 0.5f, 0.55f, 0);
                Banderitas.Create("SideBuntingBack", visual, new Vector3(side * half, top - 0.3f, -0.25f), new Vector3(side * (half + 3.4f), 0.9f, -1.6f), 0.5f, 0.55f, 0);
            }
        }

        // ---------- Pieces ----------

        /// <summary>Shrinks a font size so the text fits the banner (about 0.058 m per character per size unit).</summary>
        static float Fit(string text, float size, float bannerWidth)
        {
            if (string.IsNullOrEmpty(text)) return size;
            return Mathf.Min(size, 0.9f * bannerWidth / (text.Length * 0.058f));
        }

        /// <summary>The finish banner with big 3D text on both sides.</summary>
        void Banner(float height, float bannerWidth, float bannerHeight, float approachSize, float farSize, float titleY, float subtitleSize = 0f, float subtitleY = 0f)
        {
            var root = new GameObject("FinishBanner").transform;
            root.SetParent(visual, false);
            root.localPosition = Vector3.up * height;
            var slab = MeshFactory.CreateMeshObject("Banner", MeshFactory.RoundedSlab(bannerWidth, bannerHeight, 0.25f, 0.4f), bannerMaterial, root, true);
            slab.transform.localPosition = Vector3.zero;
            // TextMeshPro faces -Z: approach text sits on the near (-Z) side, the far text is turned around.
            Side(root, approachTitle, approachSubtitle, approachSize, subtitleSize, titleY, subtitleY, -0.2f, Quaternion.identity);
            Side(root, farTitle, farSubtitle, farSize, subtitleSize, titleY, subtitleY, 0.2f, Quaternion.Euler(0f, 180f, 0f));
        }

        static void Side(Transform root, string title, string subtitle, float size, float subtitleSize, float titleY, float subtitleY, float z, Quaternion rotation)
        {
            bool hasSubtitle = !string.IsNullOrEmpty(subtitle) && subtitleSize > 0f;
            if (!string.IsNullOrEmpty(title))
            {
                var text = Text3D.Create("Title", root, title, size, FiestaPalette.Yellow, FiestaPalette.Purple, 4, 0.04f, true);
                text.transform.localPosition = new Vector3(0f, hasSubtitle ? titleY : 0.05f, z);
                text.transform.localRotation = rotation;
            }
            if (hasSubtitle)
            {
                var sub = Text3D.Create("Subtitle", root, subtitle, subtitleSize, Color.white, FiestaPalette.Purple, 3, 0.03f, true);
                sub.transform.localPosition = new Vector3(0f, subtitleY, z);
                sub.transform.localRotation = rotation;
            }
        }

        /// <summary>A bamboo cylinder with node rings every metre.</summary>
        GameObject Bamboo(string name, Vector3 localPosition, Quaternion localRotation, float length, float thickness, Transform parent = null)
        {
            var go = Primitive(PrimitiveType.Cylinder, name, parent ? parent : visual);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = new Vector3(thickness, length * 0.5f, thickness);
            go.GetComponent<MeshRenderer>().sharedMaterial = bambooMaterial;
            int rings = Mathf.FloorToInt(length);
            for (int i = 1; i < rings; i++)
            {
                var ring = Primitive(PrimitiveType.Cylinder, "Node", go.transform);
                ring.transform.localPosition = new Vector3(0f, -1f + 2f * i / length, 0f);
                ring.transform.localScale = new Vector3(1.18f, 0.035f / Mathf.Max(0.01f, length * 0.5f), 1.18f);
                ring.GetComponent<MeshRenderer>().sharedMaterial = bambooMaterial;
            }
            return go;
        }

        /// <summary>A two-sided checkered rectangle (quads face -Z, so two back to back).</summary>
        GameObject CheckerQuad(string name, Transform parent, Vector3 localPosition, Vector2 size, int columns, int rows)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            for (int i = 0; i < 2; i++)
            {
                var quad = Primitive(PrimitiveType.Quad, i == 0 ? "Front" : "Back", root.transform);
                quad.transform.localScale = new Vector3(size.x, size.y, 1f);
                quad.transform.localRotation = Quaternion.Euler(0f, i * 180f, 0f);
                var renderer = quad.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = checkerMaterial;
                // The checker texture holds 2 x 2 squares.
                var block = new MaterialPropertyBlock();
                block.SetVector(BaseMapST, new Vector4(columns * 0.5f, rows * 0.5f, 0f, 0f));
                renderer.SetPropertyBlock(block);
            }
            return root;
        }

        /// <summary>Checkered strip across the road, following the ground so it never sinks into a bump.</summary>
        void BuildRoadStrip()
        {
            const int segments = 18;
            const float depth = 2.0f;
            const float square = 0.5f;
            float half = width * 0.5f - 1.1f;
            var physics = gameObject.scene.IsValid() ? gameObject.scene.GetPhysicsScene() : Physics.defaultPhysicsScene;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int row = 0; row < 2; row++)
            {
                float z = row == 0 ? -depth * 0.5f : depth * 0.5f;
                for (int i = 0; i <= segments; i++)
                {
                    float x = Mathf.Lerp(-half, half, i / (float)segments);
                    float y = 0f;
                    Vector3 from = transform.TransformPoint(new Vector3(x, 3f, z));
                    if (physics.Raycast(from, -transform.up, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<Rigidbody>())
                        y = Mathf.Clamp(transform.InverseTransformPoint(hit.point).y, -0.5f, 0.6f);
                    vertices.Add(new Vector3(x, y + 0.035f, z));
                    uvs.Add(new Vector2((x + half) / (square * 2f), (z + depth * 0.5f) / (square * 2f)));
                }
            }
            int stride = segments + 1;
            for (int i = 0; i < segments; i++)
            {
                triangles.Add(i); triangles.Add(i + stride); triangles.Add(i + 1);
                triangles.Add(i + 1); triangles.Add(i + stride); triangles.Add(i + stride + 1);
            }
            var mesh = new Mesh { name = "FinishStrip" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var strip = MeshFactory.CreateMeshObject("CheckeredStrip", mesh, checkerMaterial, visual, false);
            strip.transform.localPosition = Vector3.zero;
            strip.transform.localRotation = Quaternion.identity;
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Kill(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        static void Kill(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.9f);
            Gizmos.DrawWireCube(new Vector3(0f, 2.95f, 0f), new Vector3(width, 7.2f, 1.7f));
            // Driving direction.
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector3(0f, 0.3f, -2f), new Vector3(0f, 0.3f, 2f));
            Gizmos.DrawLine(new Vector3(0f, 0.3f, 2f), new Vector3(-0.6f, 0.3f, 1.3f));
            Gizmos.DrawLine(new Vector3(0f, 0.3f, 2f), new Vector3(0.6f, 0.3f, 1.3f));
        }
    }
}
