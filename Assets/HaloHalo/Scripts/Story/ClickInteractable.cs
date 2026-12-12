using UnityEngine;
using UnityEngine.EventSystems;

namespace HaloHaloRush
{
    public static class WorldPointer
    {
        public const string LayerName = "Interactable";
        public const int PreferredLayer = 25;

        static int frame = -1;
        static Collider hovered;
        static readonly RaycastHit[] hits = new RaycastHit[16];

        public static int Layer
        {
            get
            {
                int layer = LayerMask.NameToLayer(LayerName);
                return layer >= 0 ? layer : PreferredLayer;
            }
        }

        public static bool OverUI => EventSystem.current && EventSystem.current.IsPointerOverGameObject();

        public static Collider Hovered
        {
            get
            {
                if (frame == Time.frameCount) return hovered;
                frame = Time.frameCount;
                hovered = Find();
                return hovered;
            }
        }

        static Collider Find()
        {
            if (CursorManager.GameplayCursorHidden || CursorManager.InMenu || OverUI) return null;
            var cam = Camera.main;
            if (!cam) return null;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            int mask = 1 << Layer | FollowCameraCollision.DefaultMask();
            int count = Physics.RaycastNonAlloc(ray, hits, 80f, mask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            Collider nearest = null;
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider;
                if (!c) continue;
                bool interactable = c.gameObject.layer == Layer;
                if (!interactable && c.isTrigger) continue;
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    nearest = interactable ? c : null;
                }
            }
            return nearest;
        }
    }

    public abstract class ClickInteractable : MonoBehaviour
    {
        public float range = 2.5f;
        public CursorIcon hoverIcon = CursorIcon.Hand;
        public float ringRadius = 0.6f;
        public Color ringColor = new Color(1f, 0.82f, 0.15f, 0.85f);

        protected Collider volume;
        Transform ring;
        Material ringMaterial;
        float ringBlend;

        protected abstract Collider BuildVolume(GameObject holder);
        protected abstract void OnClicked();
        protected virtual Vector3 InteractionPoint => transform.position;
        protected virtual Vector3 RingPosition => transform.position;
        protected virtual bool CanInteract => true;

        protected virtual void Start()
        {
            var holder = new GameObject("ClickVolume");
            holder.transform.SetParent(transform, false);
            holder.layer = WorldPointer.Layer;
            volume = BuildVolume(holder);
            if (volume) volume.isTrigger = true;
            BuildRing();
        }

        void OnDestroy()
        {
            if (ringMaterial) Destroy(ringMaterial);
        }

        void BuildRing()
        {
            var assets = GameAssets.Instance;
            if (!assets || !assets.fadeMaterial) return;
            ringMaterial = new Material(assets.fadeMaterial);
            ringMaterial.SetTexture("_BaseMap", MapSprites.Ring.texture);
            ringMaterial.mainTexture = MapSprites.Ring.texture;
            ringMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "HoverRing";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ringMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ring = quad.transform;
            ring.gameObject.SetActive(false);
        }

        protected virtual bool Available()
        {
            if (HubPlayer.Locked || !CanInteract) return false;
            var story = StoryDirector.Instance;
            if (story && story.Busy) return false;
            var manager = HubManager.Instance;
            return manager && manager.Player;
        }

        protected virtual bool TryGetPlayerPosition(out Vector3 position)
        {
            position = Vector3.zero;
            var manager = HubManager.Instance;
            if (!manager || !manager.Player) return false;
            position = manager.Player.transform.position;
            return true;
        }

        public bool PlayerInRange
        {
            get
            {
                if (!TryGetPlayerPosition(out Vector3 a)) return false;
                Vector3 b = InteractionPoint;
                a.y = 0f;
                b.y = 0f;
                return Vector3.Distance(a, b) <= range;
            }
        }

        protected virtual void Update()
        {
            bool hovered = volume && WorldPointer.Hovered == volume;
            bool active = hovered && Available() && PlayerInRange;
            if (active)
            {
                CursorManager.RequestIcon(hoverIcon);
                if (Input.GetMouseButtonDown(0)) OnClicked();
            }
            ringBlend = Mathf.MoveTowards(ringBlend, active ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (!ring) return;
            bool show = ringBlend > 0.01f;
            if (ring.gameObject.activeSelf != show) ring.gameObject.SetActive(show);
            if (!show) return;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f;
            ring.position = RingPosition + Vector3.up * 0.04f;
            ring.rotation = Quaternion.Euler(90f, 0f, 0f);
            ring.localScale = Vector3.one * ringRadius * 2f * pulse / Mathf.Max(0.0001f, transform.lossyScale.x);
            var c = ringColor;
            c.a *= ringBlend;
            ringMaterial.SetColor("_BaseColor", c);
        }
    }
}
