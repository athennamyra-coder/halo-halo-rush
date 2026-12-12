using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class CoinCollectible : MonoBehaviour
    {
        static readonly List<CoinCollectible> all = new List<CoinCollectible>();

        public int value = 1;
        public Transform spin;
        public float spinSpeed = 120f;
        public float bobHeight = 0.12f;
        public Transform beacon;
        public Transform tutorialArrow;

        bool collected;
        Vector3 origin;
        float phase;
        Collider trigger;

        public static bool HighlightOnMap { get; private set; }
        public static IReadOnlyList<CoinCollectible> All => all;
        public bool Available => !collected && gameObject.activeInHierarchy;

        void OnEnable()
        {
            if (!all.Contains(this)) all.Add(this);
        }

        void OnDestroy()
        {
            all.Remove(this);
        }

        void Awake()
        {
            trigger = GetComponent<Collider>();
            HighlightOnMap = false;
        }

        void Start()
        {
            if (spin) origin = spin.localPosition;
            phase = transform.position.x * 0.37f + transform.position.z * 0.21f;
            if (beacon) beacon.gameObject.SetActive(false);
        }

        public static int TotalValue(bool includeInactive)
        {
            int total = 0;
            foreach (var c in Object.FindObjectsByType<CoinCollectible>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None)) total += c.value;
            return total;
        }

        public static void SetHighlight(bool on)
        {
            HighlightOnMap = on;
            foreach (var c in all) if (c && c.beacon) c.beacon.gameObject.SetActive(on && c.Available);
        }

        public static int RespawnCollected()
        {
            int count = 0;
            foreach (var c in all)
            {
                if (!c || !c.collected) continue;
                c.collected = false;
                if (c.spin) c.spin.gameObject.SetActive(true);
                if (c.trigger) c.trigger.enabled = true;
                if (c.beacon) c.beacon.gameObject.SetActive(HighlightOnMap);
                count++;
            }
            return count;
        }

        public void ShowTutorialArrow(bool show)
        {
            if (tutorialArrow) tutorialArrow.gameObject.SetActive(show);
        }

        void Update()
        {
            if (!spin || collected) return;
            float t = Time.time;
            spin.localRotation = Quaternion.Euler(0f, t * spinSpeed + phase * 57f, 0f);
            spin.localPosition = origin + Vector3.up * Mathf.Sin(t * 2.6f + phase) * bobHeight;
            if (tutorialArrow && tutorialArrow.gameObject.activeSelf)
            {
                tutorialArrow.localPosition = new Vector3(0f, 2.4f + Mathf.Abs(Mathf.Sin(t * 4f)) * 0.4f, 0f);
                tutorialArrow.localRotation = Quaternion.Euler(0f, t * 90f, 0f);
            }
            if (beacon && beacon.gameObject.activeSelf) beacon.localScale = new Vector3(1f, 1f + Mathf.Sin(t * 5f + phase) * 0.08f, 1f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected || !KartLookup.FromCollider(other)) return;
            var manager = LevelManager.Instance;
            if (!manager || !manager.CanCollect) return;
            collected = true;
            if (trigger) trigger.enabled = false;
            if (beacon) beacon.gameObject.SetActive(false);
            if (tutorialArrow) tutorialArrow.gameObject.SetActive(false);
            manager.HandleCoinCollected(value);
            Vector3 at = spin ? spin.position : transform.position + Vector3.up;
            ParticleFactory.PickupBurst(at, value >= 5 ? new Color(0.9f, 0.92f, 1f) : FiestaPalette.Yellow);
            GameAudio.Play(Sfx.Star, 0.55f, value >= 5 ? 1.75f : 2.1f);
            GameAudio.Play(Sfx.Pickup, 0.25f, 2.4f);
            StartCoroutine(Popup(at));
            if (spin) spin.gameObject.SetActive(false);
        }

        IEnumerator Popup(Vector3 at)
        {
            var text = Text3D.Create("CoinPopup", null, "+" + value, value >= 5 ? 5f : 4f, FiestaPalette.Yellow, FiestaPalette.Ink, 3, 0.015f, true);
            text.transform.position = at + Vector3.up * 0.4f;
            float t = 0f;
            var cam = Camera.main;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                text.transform.position = at + Vector3.up * (0.4f + t * 1.6f);
                if (cam)
                {
                    Vector3 f = text.transform.position - cam.transform.position;
                    if (f.sqrMagnitude > 0.01f) text.transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
                }
                text.transform.localScale = Vector3.one * (1f - Mathf.Clamp01((t - 0.6f) / 0.3f));
                yield return null;
            }
            Destroy(text.gameObject);
        }
    }
}
