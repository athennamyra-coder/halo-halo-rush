using System;
using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(ArcadeKart))]
    public class KartHop : MonoBehaviour
    {
        public float hopVelocity = 4.2f;
        public float hopCooldown = 0.35f;
        public float miniTurboTime = 0.9f;
        public float superTurboTime = 2.0f;
        public Transform visual;

        public static event Action<int> OnMiniTurbo;

        ArcadeKart kart;
        float lastHop = -10f;
        bool hopping;
        bool wasGrounded = true;
        float driftTime;
        bool wasDrifting;
        float squash;
        Vector3 visualScale = Vector3.one;
        Vector3 visualPosition;
        bool carriesDriver;

        public float DriftCharge => driftTime;
        public int DriftLevel => driftTime >= superTurboTime ? 2 : driftTime >= miniTurboTime ? 1 : 0;

        void Awake()
        {
            kart = GetComponent<ArcadeKart>();
            if (visual)
            {
                visualScale = visual.localScale;
                visualPosition = visual.localPosition;
                carriesDriver = visual.GetComponentInChildren<SeatedDriver>(true) != null;
            }
        }

        void Update()
        {
            bool grounded = kart.GroundPercent > 0f;
            if (kart.CanMove && HaloKartInput.HopPressed && grounded && Time.time - lastHop > hopCooldown)
            {
                lastHop = Time.time;
                hopping = true;
                var velocity = kart.Rigidbody.linearVelocity;
                velocity += transform.up * hopVelocity;
                kart.Rigidbody.linearVelocity = velocity;
                squash = 1f;
                GameAudio.Play(Sfx.Hop, 0.7f, UnityEngine.Random.Range(0.95f, 1.05f));
            }

            if (grounded && !wasGrounded && hopping)
            {
                hopping = false;
                float turn = kart.Input.TurnInput;
                float speed = kart.Rigidbody.linearVelocity.magnitude;
                if (HaloKartInput.HopHeld && Mathf.Abs(turn) > 0.25f && speed > kart.TopSpeed * 0.35f) kart.StartDrift(turn);
                squash = -0.6f;
            }
            wasGrounded = grounded;

            if (kart.IsDrifting)
            {
                driftTime += Time.deltaTime;
                int levelBefore = DriftLevelFor(driftTime - Time.deltaTime);
                if (DriftLevel > levelBefore) GameAudio.Play(Sfx.Star, 0.35f, DriftLevel == 2 ? 1.2f : 1f);
            }
            else if (wasDrifting)
            {
                ReleaseDrift();
            }
            wasDrifting = kart.IsDrifting;

            if (visual)
            {
                squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);
                float s = Mathf.Sin(squash * Mathf.PI * 0.5f) * 0.12f;
                if (carriesDriver) visual.localPosition = visualPosition + Vector3.up * s * 0.35f;
                else visual.localScale = new Vector3(visualScale.x * (1f - s * 0.5f), visualScale.y * (1f + s), visualScale.z * (1f - s * 0.5f));
            }
        }

        int DriftLevelFor(float time) => time >= superTurboTime ? 2 : time >= miniTurboTime ? 1 : 0;

        void ReleaseDrift()
        {
            int level = DriftLevel;
            driftTime = 0f;
            if (level == 0 || !kart.CanMove) return;
            kart.AddPowerup(new ArcadeKart.StatPowerup
            {
                PowerUpID = "MiniTurbo",
                MaxTime = level == 2 ? 1.3f : 0.7f,
                modifiers = new ArcadeKart.Stats { TopSpeed = level == 2 ? 6f : 4f, Acceleration = 8f }
            });
            var forward = transform.forward;
            kart.Rigidbody.linearVelocity += forward * (level == 2 ? 4f : 2.5f);
            GameAudio.Play(Sfx.Boost, 0.6f, level == 2 ? 1.15f : 1f);
            ChaseCamera.Shake(level == 2 ? 0.25f : 0.15f, 0.3f);
            OnMiniTurbo?.Invoke(level);
        }

        public void ResetDrift()
        {
            driftTime = 0f;
            wasDrifting = false;
            hopping = false;
        }
    }
}
