using System.Collections;
using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class FallingCoconut : MonoBehaviour
    {
        enum Phase
        {
            Ready,
            Warning,
            Falling,
            Resting
        }

        public Transform coconut;
        public Vector3 dropCenter;
        public float dropSpread = 3f;
        public float triggerDistance = 18f;
        public float warningTime = 1.1f;
        public float fallTime = 0.55f;
        public float hitRadius = 1.7f;
        public float slowDuration = 1.4f;
        public float speedKeep = 0.5f;
        public float rearmTime = 7f;
        public float wobbleTime = 0.9f;
        public float wobbleStrength = 2.6f;
        public Color shadowColor = new Color(0.08f, 0.04f, 0.02f, 0.55f);

        Phase phase = Phase.Ready;
        Vector3 hangPosition;
        Quaternion hangRotation;
        Vector3 hangScale = Vector3.one;
        Vector3 target;
        float timer;
        Transform shadow;
        Material shadowMaterial;

        void Start()
        {
            if (coconut)
            {
                hangPosition = coconut.position;
                hangRotation = coconut.rotation;
                hangScale = coconut.localScale;
            }
            BuildShadow();
        }

        void OnDestroy()
        {
            if (shadowMaterial) Destroy(shadowMaterial);
        }

        void BuildShadow()
        {
            var assets = GameAssets.Instance;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CoconutShadow";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (assets && assets.fadeMaterial)
            {
                shadowMaterial = new Material(assets.fadeMaterial);
                shadowMaterial.SetTexture("_BaseMap", MapSprites.Circle.texture);
                shadowMaterial.mainTexture = MapSprites.Circle.texture;
                shadowMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                renderer.sharedMaterial = shadowMaterial;
            }
            shadow = quad.transform;
            shadow.gameObject.SetActive(false);
        }

        void Update()
        {
            var manager = LevelManager.Instance;
            if (!manager || !coconut) return;
            switch (phase)
            {
                case Phase.Ready:
                    if (manager.State == RaceState.Racing && !manager.Talking && ShouldDrop(manager.Kart)) BeginWarning(manager.Kart);
                    break;
                case Phase.Warning:
                    timer += Time.deltaTime;
                    UpdateShadow(Mathf.Clamp01(timer / warningTime));
                    coconut.position = hangPosition + Random.insideUnitSphere * 0.04f * (timer / warningTime);
                    if (timer >= warningTime)
                    {
                        phase = Phase.Falling;
                        timer = 0f;
                    }
                    break;
                case Phase.Falling:
                    timer += Time.deltaTime;
                    float k = Mathf.Clamp01(timer / fallTime);
                    coconut.position = Vector3.Lerp(hangPosition, target + Vector3.up * 0.2f, k * k);
                    coconut.Rotate(Vector3.right, 540f * Time.deltaTime, Space.Self);
                    UpdateShadow(1f);
                    if (k >= 1f) Impact(manager);
                    break;
                case Phase.Resting:
                    timer += Time.deltaTime;
                    float fade = Mathf.Clamp01((timer - rearmTime + 1f));
                    coconut.localScale = hangScale * Mathf.Lerp(1f, 0.01f, fade);
                    if (timer >= rearmTime) Rearm();
                    break;
            }
        }

        bool ShouldDrop(ArcadeKart kart)
        {
            if (!kart) return false;
            Vector3 toDrop = dropCenter - kart.transform.position;
            toDrop.y = 0f;
            if (toDrop.magnitude > triggerDistance) return false;
            Vector3 velocity = kart.Rigidbody.linearVelocity;
            velocity.y = 0f;
            return velocity.magnitude > 2f && Vector3.Dot(velocity, toDrop) > 0f;
        }

        void BeginWarning(ArcadeKart kart)
        {
            Vector3 velocity = kart.Rigidbody.linearVelocity;
            velocity.y = 0f;
            Vector3 predicted = kart.transform.position + velocity * (warningTime + fallTime);
            Vector3 offset = predicted - dropCenter;
            offset.y = 0f;
            target = dropCenter + Vector3.ClampMagnitude(offset, dropSpread);
            if (Physics.Raycast(target + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) target = hit.point;
            else target.y = dropCenter.y;
            phase = Phase.Warning;
            timer = 0f;
            shadow.gameObject.SetActive(true);
            GameAudio.Play(Sfx.Warning, 0.35f, 1.4f);
        }

        void UpdateShadow(float amount)
        {
            if (!shadow) return;
            shadow.position = target + Vector3.up * 0.05f;
            shadow.rotation = Quaternion.Euler(90f, 0f, 0f);
            float size = Mathf.Lerp(0.4f, hitRadius * 1.6f, amount);
            shadow.localScale = Vector3.one * size / Mathf.Max(0.0001f, transform.lossyScale.x);
            if (shadowMaterial)
            {
                var c = shadowColor;
                c.a *= Mathf.Lerp(0.3f, 1f, amount) * (0.8f + Mathf.Sin(Time.time * 18f) * 0.2f);
                shadowMaterial.SetColor("_BaseColor", c);
            }
        }

        void Impact(LevelManager manager)
        {
            phase = Phase.Resting;
            timer = 0f;
            shadow.gameObject.SetActive(false);
            coconut.position = target + Vector3.up * 0.18f;
            ParticleFactory.PickupBurst(target + Vector3.up * 0.3f, new Color(0.85f, 0.72f, 0.5f));
            GameAudio.Play(Sfx.Land, 0.8f, 0.8f);
            var kart = manager.Kart;
            if (!kart) return;
            Vector3 delta = kart.transform.position - target;
            delta.y = 0f;
            if (delta.magnitude > hitRadius) return;
            var feedback = KartBonkFeedback.For(kart);
            if (feedback.Protected) return;
            feedback.Bonk(target, slowDuration, speedKeep, 1.4f, 0.8f, "Tinamaan ng niyog! Bagal muna!");
            StartCoroutine(Wobble(kart));
        }

        IEnumerator Wobble(ArcadeKart kart)
        {
            float t = 0f;
            var body = kart.Rigidbody;
            while (t < wobbleTime && kart)
            {
                t += Time.fixedDeltaTime;
                float fall = 1f - t / wobbleTime;
                float yaw = Mathf.Sin(t * 22f) * wobbleStrength * fall;
                body.angularVelocity = new Vector3(body.angularVelocity.x, yaw, body.angularVelocity.z);
                yield return new WaitForFixedUpdate();
            }
        }

        void Rearm()
        {
            phase = Phase.Ready;
            coconut.SetPositionAndRotation(hangPosition, hangRotation);
            coconut.localScale = hangScale;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(dropCenter, dropSpread);
            Gizmos.DrawWireSphere(dropCenter, triggerDistance);
        }
    }
}
