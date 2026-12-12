using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [DefaultExecutionOrder(50)]
    public class VespaKartVisual : MonoBehaviour
    {
        public ArcadeKart kart;
        public Transform leanPivot;
        public Transform rearWheel;
        public Transform frontLeftSpin;
        public Transform frontRightSpin;
        public Transform frontLeftSteer;
        public Transform frontRightSteer;
        public float rearRadius = 0.285f;
        public float frontRadius = 0.136f;
        public float maxSteerAngle = 28f;
        public float maxLean = 9f;
        public float driftLean = 6f;
        public float pitchAmount = 2.5f;

        float steer;
        float lean;
        float pitch;
        float rearAngle;
        float frontAngle;
        float lastSpeed;
        float acceleration;

        public float Lean => lean;

        void FixedUpdate()
        {
            if (!kart || !kart.Rigidbody) return;
            float forwardSpeed = Vector3.Dot(kart.Rigidbody.linearVelocity, kart.transform.forward);
            float sample = (forwardSpeed - lastSpeed) / Time.fixedDeltaTime;
            lastSpeed = forwardSpeed;
            acceleration = Mathf.Lerp(acceleration, sample, 0.35f);
        }

        void LateUpdate()
        {
            if (!kart) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 velocity = kart.Rigidbody ? kart.Rigidbody.linearVelocity : Vector3.zero;
            float forwardSpeed = Vector3.Dot(velocity, kart.transform.forward);
            float turn = kart.Input.TurnInput;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(1f, kart.TopSpeed));

            steer = Mathf.Lerp(steer, turn * maxSteerAngle, 1f - Mathf.Exp(-10f * dt));
            float targetLean = -turn * maxLean * Mathf.Lerp(0.3f, 1f, speedRatio);
            if (kart.IsDrifting) targetLean += -Mathf.Sign(turn) * driftLean;
            lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-6f * dt));

            float targetPitch = Mathf.Clamp(-acceleration * 0.25f, -pitchAmount, pitchAmount);
            pitch = Mathf.Lerp(pitch, targetPitch, 1f - Mathf.Exp(-5f * dt));

            if (leanPivot) leanPivot.localRotation = Quaternion.Euler(pitch, 0f, lean);

            if (kart.GroundPercent > 0f || Mathf.Abs(forwardSpeed) > 0.1f)
            {
                rearAngle += forwardSpeed / Mathf.Max(0.01f, rearRadius) * Mathf.Rad2Deg * dt;
                frontAngle += forwardSpeed / Mathf.Max(0.01f, frontRadius) * Mathf.Rad2Deg * dt;
                rearAngle = Mathf.Repeat(rearAngle, 360f);
                frontAngle = Mathf.Repeat(frontAngle, 360f);
            }

            if (rearWheel) rearWheel.localRotation = Quaternion.Euler(rearAngle, 0f, 0f);
            if (frontLeftSpin) frontLeftSpin.localRotation = Quaternion.Euler(frontAngle, 0f, 0f);
            if (frontRightSpin) frontRightSpin.localRotation = Quaternion.Euler(frontAngle, 0f, 0f);
            if (frontLeftSteer) frontLeftSteer.localRotation = Quaternion.Euler(0f, steer, 0f);
            if (frontRightSteer) frontRightSteer.localRotation = Quaternion.Euler(0f, steer, 0f);
        }
    }
}
