using UnityEngine;

namespace HaloHaloRush
{
    public enum EntranceKind
    {
        Main,
        Extra,
        Secret
    }

    public class LevelEntrance : MonoBehaviour
    {
        public int levelNumber = 1;
        public EntranceKind kind = EntranceKind.Main;
        public string landmarkName;
        public Transform doorPoint;
        public Transform returnPoint;
        public Transform promptAnchor;
        public GameObject visualsRoot;
        public GameObject lockVisual;
        public Renderer[] portalRenderers;
        public Light portalLight;
        public Transform marker;
        public ParticleSystem sparkles;
        public float interactRadius = 4f;
        public float infoRadius = 9f;

        public bool IsOpen => HubSave.IsOpen(levelNumber);
        public bool IsSecret => kind == EntranceKind.Secret;
        public bool IsActive => !IsSecret || HubSave.AllMainWon();
        public Vector3 DoorPosition => doorPoint ? doorPoint.position : transform.position;

        MaterialPropertyBlock block;
        float pulse;

        void Start()
        {
            block = new MaterialPropertyBlock();
            Refresh();
        }

        public void Refresh()
        {
            bool open = IsOpen;
            if (IsSecret)
            {
                if (visualsRoot) visualsRoot.SetActive(IsActive);
                return;
            }
            if (lockVisual) lockVisual.SetActive(!open);
            if (portalLight) portalLight.enabled = open;
            if (marker) marker.gameObject.SetActive(kind == EntranceKind.Main && StorySave.EntranceDiscovered(levelNumber));
        }

        void Update()
        {
            pulse += Time.deltaTime;
            bool open = IsOpen && IsActive;
            Color baseColor = levelNumber == HubSave.SecretLevel ? new Color(1f, 0.82f, 0.25f) : FiestaPalette.Bunting[(levelNumber - 1) % FiestaPalette.Bunting.Length];
            Color glow = open ? baseColor * (1.6f + Mathf.Sin(pulse * 3f) * 0.5f) : new Color(0.25f, 0.25f, 0.28f);
            if (portalRenderers != null)
            {
                block.SetColor("_BaseColor", open ? baseColor : new Color(0.4f, 0.4f, 0.45f));
                block.SetColor("_EmissionColor", glow);
                foreach (var r in portalRenderers) if (r) r.SetPropertyBlock(block);
            }
            if (portalLight && open) portalLight.intensity = 2.2f + Mathf.Sin(pulse * 3f) * 0.6f;

            if (IsSecret && IsActive && sparkles && HubManager.Instance && HubManager.Instance.Player)
            {
                float distance = Vector3.Distance(HubManager.Instance.Player.transform.position, DoorPosition);
                var emission = sparkles.emission;
                emission.rateOverTime = distance < 22f ? Mathf.Lerp(18f, 2f, distance / 22f) : 0f;
                if (portalLight) portalLight.intensity = distance < 22f ? Mathf.Lerp(2.5f, 0.2f, distance / 22f) : 0f;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.GetComponent<HubPlayer>() || !HubManager.Instance) return;
            HubManager.Instance.TryEnter(this, true);
        }
    }
}
