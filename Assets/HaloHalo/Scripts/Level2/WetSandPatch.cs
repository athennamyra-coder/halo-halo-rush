using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Collider))]
    public class WetSandPatch : MonoBehaviour
    {
        public const string PowerupId = "WetSand";

        public float gripPenalty = 0.6f;
        public float steerBonus = 0.8f;
        public float refreshTime = 0.25f;
        public float splashInterval = 0.35f;
        public Color splashColor = new Color(0.75f, 0.9f, 1f);

        float nextSplash;
        bool warned;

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
            {
                kart.AddPowerup(new ArcadeKart.StatPowerup
                {
                    PowerUpID = PowerupId,
                    MaxTime = refreshTime,
                    modifiers = new ArcadeKart.Stats { Grip = -gripPenalty, Steer = steerBonus }
                });
            }
            float speed = kart.Rigidbody.linearVelocity.magnitude;
            if (speed > 3f && Time.time >= nextSplash)
            {
                nextSplash = Time.time + splashInterval;
                ParticleFactory.PickupBurst(kart.transform.position + Vector3.up * 0.2f - kart.transform.forward * 0.8f, splashColor);
            }
            if (!warned && manager)
            {
                warned = true;
                manager.HandleObstacleHit("Basang buhangin! Madulas!");
            }
        }

        void OnTriggerExit(Collider other)
        {
            if (KartLookup.FromCollider(other)) warned = false;
        }
    }
}
