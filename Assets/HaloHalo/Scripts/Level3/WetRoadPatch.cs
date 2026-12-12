using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Collider))]
    public class WetRoadPatch : MonoBehaviour
    {
        public const string PowerupId = "WetRoad";

        public float gripPenalty = 0.55f;
        public float steerBonus = 0.6f;
        public float refreshTime = 0.25f;
        public float splashInterval = 0.3f;
        public Color splashColor = new Color(0.7f, 0.82f, 0.95f);
        public string message = "Madulas ang daan!";
        public float messageCooldown = 6f;

        float nextSplash;
        static float lastMessage = -100f;

        void Start()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerStay(Collider other)
        {
            var kart = KartLookup.FromCollider(other);
            if (!kart) return;
            var manager = LevelManager.Instance;
            if (manager && manager.State != RaceState.Racing) return;
            if (!kart.HasPowerup(PowerupId))
                kart.AddPowerup(new ArcadeKart.StatPowerup
                {
                    PowerUpID = PowerupId,
                    MaxTime = refreshTime,
                    modifiers = new ArcadeKart.Stats { Grip = -gripPenalty, Steer = steerBonus }
                });
            float speed = kart.Rigidbody.linearVelocity.magnitude;
            if (speed > 3f && Time.time >= nextSplash)
            {
                nextSplash = Time.time + splashInterval;
                ParticleFactory.PickupBurst(kart.transform.position + Vector3.up * 0.15f - kart.transform.forward * 0.8f, splashColor);
            }
            if (manager && Time.time - lastMessage > messageCooldown)
            {
                lastMessage = Time.time;
                manager.HandleObstacleHit(message);
            }
        }
    }
}
