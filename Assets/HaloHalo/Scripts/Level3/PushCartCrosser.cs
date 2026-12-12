using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class PushCartCrosser : MonoBehaviour
    {
        public Vector3 sideA;
        public Vector3 sideB;
        public float speed = 1.3f;
        public float waitMin = 2f;
        public float waitMax = 5f;
        public float startDelay;
        public float slowDuration = 1.6f;
        public float speedKeep = 0.45f;
        public float knockback = 0.8f;
        public float cooldown = 2f;
        public Transform wheels;
        public string message = "Kariton! Dahan-dahan!";

        float t;
        int heading = 1;
        float wait;
        float lastHit = -10f;

        void Start()
        {
            wait = startDelay;
            transform.position = sideA;
            Face(sideB - sideA);
        }

        void Face(Vector3 d)
        {
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        void Update()
        {
            var manager = LevelManager.Instance;
            if (manager && (manager.State != RaceState.Racing || manager.Talking)) return;
            if (wait > 0f)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f) Face(heading > 0 ? sideB - sideA : sideA - sideB);
                return;
            }
            float length = Mathf.Max(0.1f, Vector3.Distance(sideA, sideB));
            t += heading * speed * Time.deltaTime / length;
            if (t >= 1f || t <= 0f)
            {
                t = Mathf.Clamp01(t);
                heading = -heading;
                wait = Random.Range(waitMin, waitMax);
            }
            transform.position = Vector3.Lerp(sideA, sideB, t);
            if (wheels)
                foreach (Transform w in wheels) w.Rotate(Vector3.right, speed * Time.deltaTime * 180f, Space.Self);
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = KartLookup.FromCollider(other);
            if (!kart || Time.time - lastHit < cooldown) return;
            var feedback = KartBonkFeedback.For(kart);
            if (feedback.Protected) return;
            lastHit = Time.time;
            feedback.Bonk(transform.position, slowDuration, speedKeep, cooldown, knockback, message);
        }
    }
}
