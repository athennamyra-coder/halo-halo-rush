using UnityEngine;

namespace HaloHaloRush
{
    public class DiscoveryItem : MonoBehaviour
    {
        public int index;
        public string itemName = "Kayamanan";
        public Transform visual;
        public Light glow;

        float phase;
        Vector3 rest;

        void Start()
        {
            if (StorySave.ItemFound(index))
            {
                gameObject.SetActive(false);
                return;
            }
            phase = Random.value * 6f;
            if (visual) rest = visual.localPosition;
        }

        void Update()
        {
            if (!visual) return;
            phase += Time.deltaTime;
            visual.localPosition = rest + Vector3.up * Mathf.Sin(phase * 2f) * 0.12f;
            visual.Rotate(Vector3.up, 50f * Time.deltaTime, Space.World);
            if (glow) glow.intensity = 1.4f + Mathf.Sin(phase * 3f) * 0.4f;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.GetComponent<HubPlayer>() || StorySave.ItemFound(index)) return;
            StorySave.FindItem(index);
            ParticleFactory.PickupBurst(visual ? visual.position : transform.position + Vector3.up, new Color(1f, 0.85f, 0.35f));
            GameAudio.Play(Sfx.Star, 0.9f);
            GameAudio.Play(Sfx.Pickup, 0.6f, 1.2f);
            if (StoryDirector.Instance) StoryDirector.Instance.OnItemFound(this);
            gameObject.SetActive(false);
        }
    }
}
