using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class FiestaObstacle : MonoBehaviour
    {
        public float slowDuration = 1f;
        public float speedKeep = 0.45f;
        public float cooldown = 1.5f;
        public Transform wobbleTarget;
        public float knockback = 2f;
        public string hitMessage;

        float lastHit = -10f;
        float wobble;
        Quaternion restRotation;

        void Start()
        {
            if (!wobbleTarget) wobbleTarget = transform.childCount > 0 ? transform.GetChild(0) : transform;
            restRotation = wobbleTarget.localRotation;
        }

        void OnCollisionEnter(Collision collision)
        {
            Hit(collision.collider);
        }

        void OnTriggerEnter(Collider other)
        {
            Hit(other);
        }

        void Hit(Collider other)
        {
            if (Time.time - lastHit < cooldown) return;
            var kart = KartLookup.FromCollider(other);
            if (!kart) return;
            var feedback = KartBonkFeedback.For(kart);
            if (feedback.Protected) return;
            lastHit = Time.time;
            wobble = 1f;
            feedback.Bonk(transform.position, slowDuration, speedKeep, cooldown, knockback, hitMessage);
        }

        void Update()
        {
            if (wobble <= 0f || !wobbleTarget) return;
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 1.6f);
            float angle = Mathf.Sin(wobble * 18f) * wobble * 10f;
            wobbleTarget.localRotation = restRotation * Quaternion.Euler(angle, 0f, angle * 0.6f);
        }
    }
}
