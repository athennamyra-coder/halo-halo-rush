using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(ArcadeKart))]
    public class KartEffects : MonoBehaviour
    {
        public LayerMask dirtLayers = 1 << 9 | 1 << 10;
        public Color dustColor = new Color(0.78f, 0.64f, 0.46f);

        ArcadeKart kart;
        KartHop hop;
        ParticleSystem[] dust = new ParticleSystem[2];
        ParticleSystem[] smoke = new ParticleSystem[2];
        ParticleSystem[] sparks = new ParticleSystem[2];
        ParticleSystem boostBurst;
        WheelCollider[] rearWheels;
        bool wasGrounded = true;
        float airTime;
        int lastPowerups;

        void Start()
        {
            kart = GetComponent<ArcadeKart>();
            hop = GetComponent<KartHop>();
            rearWheels = new[] { kart.RearLeftWheel, kart.RearRightWheel };
            for (int i = 0; i < 2; i++)
            {
                if (!rearWheels[i]) continue;
                dust[i] = ParticleFactory.Dust(transform, dustColor);
                smoke[i] = ParticleFactory.DriftSmoke(transform);
                sparks[i] = ParticleFactory.Sparks(transform, FiestaPalette.Cyan);
            }
            boostBurst = ParticleFactory.BoostBurst(transform);
            boostBurst.transform.localPosition = new Vector3(0f, 0.4f, -1.1f);
            KartHop.OnMiniTurbo += HandleMiniTurbo;
        }

        void OnDestroy()
        {
            KartHop.OnMiniTurbo -= HandleMiniTurbo;
        }

        void HandleMiniTurbo(int level)
        {
            if (boostBurst) boostBurst.Play();
        }

        public void PlayBoost()
        {
            if (boostBurst) boostBurst.Play();
        }

        void Update()
        {
            if (!kart) return;
            float dt = Time.deltaTime;
            float speed = kart.Rigidbody.linearVelocity.magnitude;
            bool grounded = kart.GroundPercent > 0f;
            Color sparkColor = hop && hop.DriftLevel == 2 ? FiestaPalette.Pink : hop && hop.DriftLevel == 1 ? FiestaPalette.Orange : FiestaPalette.Cyan;

            for (int i = 0; i < 2; i++)
            {
                var wheel = rearWheels[i];
                if (!wheel || !dust[i]) continue;
                Vector3 contact = wheel.transform.position - transform.up * wheel.radius * 0.9f;
                dust[i].transform.position = contact;
                smoke[i].transform.position = contact + transform.up * 0.1f;
                sparks[i].transform.position = contact + transform.up * 0.05f;
                sparks[i].transform.rotation = transform.rotation;

                bool onDirt = false;
                if (grounded && wheel.GetGroundHit(out WheelHit hit) && hit.collider)
                {
                    onDirt = (dirtLayers.value & (1 << hit.collider.gameObject.layer)) != 0;
                }

                if (onDirt && speed > 2.5f)
                {
                    int count = Mathf.Clamp(Mathf.RoundToInt(speed * dt * 4f + Random.value * 0.6f), 0, 3);
                    if (count > 0) dust[i].Emit(count);
                }

                if (kart.IsDrifting && grounded)
                {
                    if (Random.value < dt * 30f) smoke[i].Emit(1);
                    if (hop && hop.DriftCharge > 0.35f)
                    {
                        var main = sparks[i].main;
                        main.startColor = sparkColor;
                        if (Random.value < dt * 40f) sparks[i].Emit(Random.Range(1, 3));
                    }
                }
            }

            if (!grounded) airTime += dt;
            if (grounded && !wasGrounded)
            {
                if (airTime > 0.45f)
                {
                    ChaseCamera.Shake(Mathf.Clamp(airTime * 0.25f, 0.08f, 0.3f), 0.25f);
                    foreach (var d in dust) if (d) d.Emit(8);
                }
                airTime = 0f;
            }
            wasGrounded = grounded;

            int powerups = kart.ActivePowerupCount;
            if (powerups > lastPowerups && kart.HasPowerup("SpeedPad"))
            {
                PlayBoost();
            }
            lastPowerups = powerups;
        }
    }
}
