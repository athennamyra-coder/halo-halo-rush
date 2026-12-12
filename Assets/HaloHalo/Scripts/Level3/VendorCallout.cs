using UnityEngine;

namespace HaloHaloRush
{
    public class VendorCallout : MonoBehaviour
    {
        public string[] lines = { "Mangga! Mangga! Bili na kayo!" };
        public float radius = 14f;
        public float cooldown = 9f;
        public float showTime = 2.4f;
        public float height = 2.3f;

        Text3D bubble;
        float timer;
        float nextCall;
        int index;

        void Start()
        {
            bubble = Text3D.Create("CallBubble", transform, "", 2.6f, Color.white, FiestaPalette.Purple, 3, 0.01f, true);
            bubble.transform.localPosition = Vector3.up * height;
            bubble.gameObject.SetActive(false);
            nextCall = Time.time + Random.Range(0.5f, cooldown);
            index = Random.Range(0, lines.Length);
        }

        void Update()
        {
            if (timer > 0f)
            {
                timer -= Time.deltaTime;
                var cam = Camera.main;
                if (cam)
                {
                    Vector3 f = bubble.transform.position - cam.transform.position;
                    f.y = 0f;
                    if (f.sqrMagnitude > 0.01f) bubble.transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
                }
                bubble.transform.localPosition = Vector3.up * (height + Mathf.Sin(Time.time * 6f) * 0.04f);
                if (timer <= 0f) bubble.gameObject.SetActive(false);
                return;
            }
            if (Time.time < nextCall) return;
            var manager = LevelManager.Instance;
            if (!manager || !manager.Kart || manager.Talking) return;
            if ((manager.Kart.transform.position - transform.position).sqrMagnitude > radius * radius) return;
            index = (index + 1) % lines.Length;
            bubble.Text = lines[index];
            bubble.gameObject.SetActive(true);
            timer = showTime;
            nextCall = Time.time + cooldown + Random.Range(0f, 4f);
            GameAudio.Play(Sfx.Hover, 0.35f, Random.Range(1.2f, 1.5f));
        }
    }
}
