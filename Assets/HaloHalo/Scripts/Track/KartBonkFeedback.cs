using System.Collections.Generic;
using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(ArcadeKart))]
    public class KartBonkFeedback : MonoBehaviour
    {
        public float blinkInterval = 0.08f;

        ArcadeKart kart;
        readonly List<Renderer> renderers = new List<Renderer>();
        float protectedUntil = -10f;
        bool hidden;

        public bool Protected => Time.time < protectedUntil;

        public static KartBonkFeedback For(ArcadeKart kart)
        {
            var feedback = kart.GetComponent<KartBonkFeedback>();
            if (!feedback) feedback = kart.gameObject.AddComponent<KartBonkFeedback>();
            return feedback;
        }

        void Awake()
        {
            kart = GetComponent<ArcadeKart>();
        }

        void CollectRenderers()
        {
            renderers.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || !r.enabled) continue;
                renderers.Add(r);
            }
        }

        public void Bonk(Vector3 source, float slowDuration, float speedKeep, float protection, float knockback = 2f, string message = null)
        {
            protectedUntil = Time.time + protection;
            var body = kart.Rigidbody;
            Vector3 velocity = body.linearVelocity;
            Vector3 away = kart.transform.position - source;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -kart.transform.forward;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z) * speedKeep;
            body.linearVelocity = flat + away * knockback + Vector3.up * 2.4f;
            kart.AddPowerup(new ArcadeKart.StatPowerup
            {
                PowerUpID = "Bonk",
                MaxTime = slowDuration,
                modifiers = new ArcadeKart.Stats { TopSpeed = -5f, Acceleration = -3f }
            });
            GameAudio.Play(Sfx.Bonk, 1f, Random.Range(0.92f, 1.08f));
            ChaseCamera.Shake(0.22f, 0.3f);
            var hop = GetComponent<KartHop>();
            if (hop) hop.ResetDrift();
            CollectRenderers();
            if (LevelManager.Instance)
            {
                if (string.IsNullOrEmpty(message)) LevelManager.Instance.HandleObstacleHit();
                else LevelManager.Instance.HandleObstacleHit(message);
            }
        }

        void LateUpdate()
        {
            bool blinking = Protected;
            bool hide = blinking && Mathf.FloorToInt((protectedUntil - Time.time) / blinkInterval) % 2 == 0;
            if (hide == hidden) return;
            hidden = hide;
            foreach (var r in renderers) if (r) r.enabled = !hide;
        }

        void OnDisable()
        {
            if (!hidden) return;
            hidden = false;
            foreach (var r in renderers) if (r) r.enabled = true;
        }
    }
}
