using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Collider))]
    public class FishingNetSlow : MonoBehaviour
    {
        public const string PowerupId = "FishingNet";

        public float slowDuration = 2f;
        public float topSpeedPenalty = -6.5f;
        public float accelerationPenalty = -3.5f;
        public float instantSpeedKeep = 0.55f;
        public float cooldown = 2.5f;
        public Transform netVisual;
        public string message = "Nasabit sa lambat! Bagal muna!";

        float lastHit = -10f;
        float shake;
        Quaternion restRotation;
        Vector3 restScale;

        void Start()
        {
            GetComponent<Collider>().isTrigger = true;
            if (!netVisual && transform.childCount > 0) netVisual = transform.GetChild(0);
            if (netVisual)
            {
                restRotation = netVisual.localRotation;
                restScale = netVisual.localScale;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = KartLookup.FromCollider(other);
            if (!kart || Time.time - lastHit < cooldown || kart.HasPowerup(PowerupId)) return;
            var manager = LevelManager.Instance;
            if (manager && manager.State != RaceState.Racing) return;
            lastHit = Time.time;
            shake = 1f;
            Tangle(kart);
        }

        void Tangle(ArcadeKart kart)
        {
            var body = kart.Rigidbody;
            Vector3 v = body.linearVelocity;
            body.linearVelocity = new Vector3(v.x * instantSpeedKeep, v.y, v.z * instantSpeedKeep);
            kart.AddPowerup(new ArcadeKart.StatPowerup
            {
                PowerUpID = PowerupId,
                MaxTime = slowDuration,
                modifiers = new ArcadeKart.Stats { TopSpeed = topSpeedPenalty, Acceleration = accelerationPenalty }
            });
            GameAudio.Play(Sfx.Whoosh, 0.8f, 0.55f);
            GameAudio.Play(Sfx.Bonk, 0.4f, 0.7f);
            ChaseCamera.Shake(0.12f, 0.25f);
            var manager = LevelManager.Instance;
            if (manager) manager.HandleObstacleHit(message);
        }

        void Update()
        {
            if (!netVisual || shake <= 0f) return;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 0.8f);
            float sway = Mathf.Sin(Time.time * 16f) * shake;
            netVisual.localRotation = restRotation * Quaternion.Euler(sway * 12f, 0f, sway * 4f);
            netVisual.localScale = new Vector3(restScale.x, restScale.y * (1f - shake * 0.15f), restScale.z);
        }
    }
}
