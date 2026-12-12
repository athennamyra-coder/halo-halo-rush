using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class ChaseCamera : MonoBehaviour
    {
        public ArcadeKart target;
        public float distance = 6.4f;
        public float height = 2.5f;
        public float lookAhead = 3f;
        public float lookHeight = 1.0f;
        public float positionSmoothing = 7f;
        public float rotationSmoothing = 9f;
        public float baseFov = 60f;
        public float speedFov = 12f;
        public float boostFov = 6f;
        public LayerMask obstructionLayers = 1 << 9 | 1 << 10;

        static ChaseCamera instance;

        Camera cam;
        Vector3 smoothedPosition;
        Quaternion smoothedRotation;
        Vector3 smoothedForward;
        float shakeAmount;
        float shakeTime;
        float shakeDuration;
        float intro = 1f;
        Vector3 introOffset = new Vector3(6f, 3f, 8f);

        public static ChaseCamera Instance => instance;
        public Camera Camera => cam;

        void Awake()
        {
            instance = this;
            cam = GetComponent<Camera>();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Shake(float amount, float duration)
        {
            if (!instance) return;
            if (amount >= instance.shakeAmount * (instance.shakeTime / Mathf.Max(0.01f, instance.shakeDuration)))
            {
                instance.shakeAmount = amount;
                instance.shakeDuration = duration;
                instance.shakeTime = duration;
            }
        }

        public void SnapToTarget()
        {
            if (!target) return;
            smoothedForward = Flat(target.transform.forward);
            smoothedPosition = DesiredPosition();
            smoothedRotation = Quaternion.LookRotation(LookPoint() - smoothedPosition);
            transform.SetPositionAndRotation(smoothedPosition, smoothedRotation);
        }

        public void PlayIntro()
        {
            intro = 1f;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }

        Vector3 DesiredPosition()
        {
            return target.transform.position - smoothedForward * distance + Vector3.up * height;
        }

        Vector3 LookPoint()
        {
            return target.transform.position + smoothedForward * lookAhead + Vector3.up * lookHeight;
        }

        void Start()
        {
            SnapToTarget();
        }

        void LateUpdate()
        {
            if (!target) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var rb = target.Rigidbody;
            Vector3 velocity = rb ? rb.linearVelocity : Vector3.zero;
            Vector3 heading = Flat(target.transform.forward);
            Vector3 flatVelocity = new Vector3(velocity.x, 0f, velocity.z);
            if (flatVelocity.magnitude > 4f && Vector3.Dot(flatVelocity.normalized, heading) > 0.2f)
                heading = Vector3.Slerp(heading, flatVelocity.normalized, 0.35f).normalized;
            smoothedForward = Vector3.Slerp(smoothedForward, heading, 1f - Mathf.Exp(-rotationSmoothing * 0.5f * dt)).normalized;

            Vector3 desired = DesiredPosition();
            if (intro > 0f)
            {
                intro = Mathf.MoveTowards(intro, 0f, dt * 0.6f);
                float eased = intro * intro * (3f - 2f * intro);
                desired += Quaternion.LookRotation(smoothedForward) * introOffset * eased;
            }

            Vector3 pivot = target.transform.position + Vector3.up * 1.2f;
            Vector3 toCamera = desired - pivot;
            if (Physics.SphereCast(pivot, 0.3f, toCamera.normalized, out RaycastHit hit, toCamera.magnitude, obstructionLayers, QueryTriggerInteraction.Ignore))
                desired = pivot + toCamera.normalized * Mathf.Max(1.5f, hit.distance - 0.2f);

            smoothedPosition = Vector3.Lerp(smoothedPosition, desired, 1f - Mathf.Exp(-positionSmoothing * dt));
            Quaternion desiredRotation = Quaternion.LookRotation(LookPoint() - smoothedPosition);
            smoothedRotation = Quaternion.Slerp(smoothedRotation, desiredRotation, 1f - Mathf.Exp(-rotationSmoothing * dt));

            Vector3 shakeOffset = Vector3.zero;
            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                float strength = shakeAmount * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDuration));
                float t = Time.time * 32f;
                shakeOffset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * strength * 2f;
            }

            transform.SetPositionAndRotation(smoothedPosition + smoothedRotation * shakeOffset, smoothedRotation);

            float maxSpeed = Mathf.Max(1f, target.TopSpeed);
            float speedRatio = Mathf.Clamp01(flatVelocity.magnitude / Mathf.Max(10f, maxSpeed));
            bool boosting = target.HasPowerup("SpeedPad") || target.HasPowerup("MiniTurbo");
            float fov = baseFov + speedFov * speedRatio * speedRatio + (boosting ? boostFov : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-4f * dt));
        }
    }
}
