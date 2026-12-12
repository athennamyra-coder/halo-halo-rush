using UnityEngine;

namespace HaloHaloRush
{
    [DefaultExecutionOrder(-200)]
    public class CharacterHeightFitter : MonoBehaviour
    {
        public const float ChildHeight = 1.3f;
        public const float LolaHeight = 1.55f;
        public const float TitaHeight = 1.6f;
        public const float TitoHeight = 1.72f;
        /// <summary>
        /// Tita Nena at the hub's Halo-Halo shop. She always stands behind its 1 m counter (she never walks
        /// around), so she is drawn bigger than the other grown-ups: at 1.6 m only her head showed above the
        /// counter and she looked tiny next to the stall and the ending's halo-halo.
        /// </summary>
        public const float NenaShopHeight = 2.15f;

        public Transform model;
        public float targetHeight = 1.6f;
        public bool fitOnAwake = true;
        public string[] ignoreNames = { "Salakot", "Hat", "NameTag", "Apron", "HoverRing", "ClickVolume", "FaceFillLight" };

        public float MeasuredHeight { get; private set; }

        void Awake()
        {
            if (fitOnAwake) FitHeight();
        }

        [ContextMenu("Fit Height")]
        public void FitHeight()
        {
            if (!model)
            {
                if (transform.childCount == 0) return;
                model = transform.GetChild(0);
            }
            if (!TryMeasure(out Bounds bounds) || bounds.size.y < 0.01f) return;
            float factor = targetHeight / bounds.size.y;
            model.localScale *= factor;
            if (!TryMeasure(out bounds)) return;
            MeasuredHeight = bounds.size.y;
            float groundY = transform.position.y;
            model.position += Vector3.up * (groundY - bounds.min.y);
        }

        bool Ignored(Transform t)
        {
            for (var p = t; p && p != transform; p = p.parent)
                foreach (var n in ignoreNames)
                    if (!string.IsNullOrEmpty(n) && p.name.Contains(n)) return true;
            return false;
        }

        bool TryMeasure(out Bounds bounds)
        {
            bounds = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.GetComponent<TMPro.TMP_Text>() || r.GetComponentInParent<Canvas>()) continue;
                if (Ignored(r.transform)) continue;
                Bounds b = r.bounds;
                if (r is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    var baked = new Mesh();
                    skin.BakeMesh(baked);
                    var vertices = baked.vertices;
                    var matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                    if (vertices.Length > 0)
                    {
                        b = new Bounds(matrix.MultiplyPoint3x4(vertices[0]), Vector3.zero);
                        for (int i = 1; i < vertices.Length; i++) b.Encapsulate(matrix.MultiplyPoint3x4(vertices[i]));
                    }
                    if (Application.isPlaying) Destroy(baked);
                    else DestroyImmediate(baked);
                }
                if (!any)
                {
                    bounds = b;
                    any = true;
                }
                else bounds.Encapsulate(b);
            }
            return any;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.8f);
            Vector3 feet = transform.position;
            Gizmos.DrawLine(feet, feet + Vector3.up * targetHeight);
            Gizmos.DrawWireCube(feet + Vector3.up * targetHeight, new Vector3(0.4f, 0.01f, 0.4f));
        }
    }
}
