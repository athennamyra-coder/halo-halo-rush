using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HaloHaloRush
{
    /// <summary>
    /// Paints a Vespa kart with the garage color (CoinWallet.EquippedPaint, saved in PlayerPrefs).
    ///
    /// Sits on the PlayerKart prefab (every level, and again after a restart because the scene reloads) and is
    /// added at runtime to the main-menu showcase Vespa and the hub's parked Vespa. It repaints immediately when
    /// the player presses "Gamitin" in the garage, with a small hop and sparkles.
    ///
    /// Only the body's paint slot changes: wheels, rider, seat and headlights keep their materials. The baked
    /// paint texture (see KartColorData) is set through a MaterialPropertyBlock on this kart's renderer, so the
    /// Vespa_Body material asset is never modified. A color with its own Material swaps that one slot on this
    /// kart's renderer only (also not touching any asset).
    /// </summary>
    [DisallowMultipleComponent]
    public class KartColorApplier : MonoBehaviour
    {
        [Tooltip("Renderers to paint. Empty = found automatically (the Vespa mesh named \"Body\" using the material below).")]
        public Renderer[] bodyRenderers;
        [Tooltip("Name (start) of the body paint material on those renderers.")]
        public string bodyMaterialName = "Vespa_Body";
        [Tooltip("Small hop and sparkles when the color is changed in the garage.")]
        public bool celebrateChange = true;

        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int MetallicMapId = Shader.PropertyToID("_MetallicGlossMap");
        static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        static readonly string[] ShowroomVespas = { "ShowcaseVespaKart", "ParkedVespaKart" };

        struct Slot
        {
            public Renderer renderer;
            public int index;
            public Material original;
        }

        List<Slot> slots;
        MaterialPropertyBlock block;
        Vector3 restScale;
        Coroutine hop;

        /// <summary>The id of the color currently on this kart.</summary>
        public string AppliedId { get; private set; }

        void Awake()
        {
            restScale = transform.localScale;
        }

        void OnEnable()
        {
            GaragePaint.EquippedChanged += OnEquippedChanged;
        }

        void OnDisable()
        {
            GaragePaint.EquippedChanged -= OnEquippedChanged;
            if (hop != null)
            {
                StopCoroutine(hop);
                hop = null;
                transform.localScale = restScale;
            }
        }

        void Start()
        {
            Apply();
        }

        /// <summary>Paints the kart (adding a KartColorApplier if it has none) and returns the applier.</summary>
        public static KartColorApplier ApplyTo(GameObject kart)
        {
            if (!kart) return null;
            var applier = kart.GetComponentInChildren<KartColorApplier>(true);
            if (!applier) applier = kart.AddComponent<KartColorApplier>();
            applier.Apply();
            return applier;
        }

        /// <summary>Paints the kart with the equipped garage color.</summary>
        public void Apply()
        {
            var paint = GaragePaint.Find(CoinWallet.EquippedPaint);
            Apply(paint != null ? paint.data : null);
        }

        /// <summary>Paints the kart with one color (null = the original paint).</summary>
        public void Apply(KartColorData.KartColor color)
        {
            // Runtime only: in Edit mode this would change the scene or prefab.
            if (!Application.isPlaying) return;
            FindSlots();
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var slot in slots)
            {
                if (!slot.renderer) continue;
                var wanted = color != null && color.material ? color.material : slot.original;
                var mats = slot.renderer.sharedMaterials;
                if (slot.index < mats.Length && mats[slot.index] != wanted)
                {
                    mats[slot.index] = wanted;
                    slot.renderer.sharedMaterials = mats; // this kart's renderer only; no asset changes
                }

                block.Clear();
                if (color != null && !color.material && !color.original)
                {
                    if (color.paintedAlbedo) block.SetTexture(BaseMapId, color.paintedAlbedo);
                    else block.SetColor(BaseColorId, color.color); // not baked yet: plain tint as a fallback
                    if (color.paintedMetallic) block.SetTexture(MetallicMapId, color.paintedMetallic);
                    else if (color.metallic > 0f && !color.paintedAlbedo)
                    {
                        block.SetFloat(MetallicId, color.metallic);
                        block.SetFloat(SmoothnessId, color.smoothness);
                    }
                }
                slot.renderer.SetPropertyBlock(block, slot.index);
            }
            AppliedId = color != null ? color.id : GaragePaint.DefaultId;
        }

        void FindSlots()
        {
            if (slots != null) return;
            slots = new List<Slot>();
            bool auto = bodyRenderers == null || bodyRenderers.Length == 0;
            var renderers = auto ? GetComponentsInChildren<Renderer>(true) : bodyRenderers;
            foreach (var r in renderers)
            {
                if (!r) continue;
                // Automatic: only the scooter body mesh. Wheel meshes share the texture but stay untouched,
                // and the rider's own "Body" mesh is skipped because it uses a different material.
                if (auto && r.gameObject.name != "Body") continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && mats[i].name.StartsWith(bodyMaterialName))
                        slots.Add(new Slot { renderer = r, index = i, original = mats[i] });
            }
            if (slots.Count == 0) Debug.LogWarning("[KartColor] No \"" + bodyMaterialName + "\" body renderer found on " + name + ".", this);
        }

        // ---------- Garage feedback ----------

        void OnEquippedChanged(string id)
        {
            Apply();
            if (!celebrateChange || !isActiveAndEnabled || !Application.isPlaying) return;
            if (hop != null) StopCoroutine(hop);
            hop = StartCoroutine(Hop());
            var paint = GaragePaint.Find(id);
            var bounds = BodyBounds();
            ParticleFactory.PickupBurst(bounds.center + Vector3.up * bounds.extents.y * 0.6f, paint != null ? paint.color : Color.white);
        }

        IEnumerator Hop()
        {
            const float duration = 0.42f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                transform.localScale = restScale * (1f + Mathf.Sin(k * Mathf.PI) * 0.09f * (1f - 0.4f * k));
                yield return null;
            }
            transform.localScale = restScale;
            hop = null;
        }

        Bounds BodyBounds()
        {
            FindSlots();
            var bounds = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            foreach (var slot in slots)
            {
                if (!slot.renderer) continue;
                if (!any) bounds = slot.renderer.bounds;
                else bounds.Encapsulate(slot.renderer.bounds);
                any = true;
            }
            return bounds;
        }

        // ---------- Showroom Vespas (menu turntable, hub) ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Makes sure every Vespa in a newly loaded scene wears the garage color.</summary>
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var visual in Object.FindObjectsByType<VespaKartVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Ensure(visual.gameObject);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (System.Array.IndexOf(ShowroomVespas, t.name) >= 0) Ensure(t.gameObject);
        }

        static void Ensure(GameObject vespa)
        {
            if (vespa.GetComponentInParent<KartColorApplier>(true) || vespa.GetComponentInChildren<KartColorApplier>(true)) return;
            vespa.AddComponent<KartColorApplier>(); // Start() paints it
        }
    }
}
