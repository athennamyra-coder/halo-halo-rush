using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    [DefaultExecutionOrder(50)]
    public class HubAvatarAnimator : MonoBehaviour
    {
        public HubPlayer player;
        public Animator animator;
        public SkinnedMeshRenderer referenceSkin;
        public Transform modelRoot;

        [Header("Procedural Motion")]
        public float walkLegSwing = 32f;
        public float runLegSwing = 52f;
        public float armSwing = 28f;
        public float bobHeight = 0.04f;
        public float forwardLean = 10f;
        public float turnLean = 0.05f;
        public float crouchDrop = 0.28f;
        public float landSquash = 0.18f;
        public float armsDown = 72f;

        [Header("Head Look")]
        public float headTurnLimit = 60f;
        public float headPitchLimit = 25f;
        public float headSmoothing = 7f;
        public float neckShare = 0.4f;
        public float cameraLookHold = 2.2f;
        public float runHeadBob = 3f;

        [Header("Clip Override")]
        public bool useAnimatorClips;

        Transform hips, spine, chest, leftUpLeg, leftLeg, rightUpLeg, rightLeg, leftArm, leftForeArm, rightArm, rightForeArm;
        readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>();
        Vector3 hipsRestPosition;
        float phase;
        float crouchBlend;
        float airBlend;
        float squash;
        float squashVelocity;
        float lean;
        Vector3 baseScale;
        Transform neck, head;
        float headYaw;
        float headPitch;
        float lastCameraYaw;
        float cameraLookTimer;
        float idleTimer;
        float idleLookTarget;
        float nextIdleLook = 3f;
        float landBend;

        void Start()
        {
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Update(0f);
                foreach (var parameter in animator.parameters)
                    if (parameter.name == "Speed") useAnimatorClips = true;
            }
            if (!modelRoot) modelRoot = transform;
            baseScale = modelRoot.localScale;
            var controller = player ? player.GetComponent<CharacterController>() : null;
            if (controller && modelRoot != transform) modelRoot.localPosition += Vector3.down * controller.skinWidth;
            foreach (var c in modelRoot.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var b in modelRoot.GetComponentsInChildren<Rigidbody>(true)) Destroy(b);
            hips = Bone("Hips");
            spine = Bone("Spine");
            chest = Bone("Spine2");
            leftUpLeg = Bone("LeftUpLeg");
            leftLeg = Bone("LeftLeg");
            rightUpLeg = Bone("RightUpLeg");
            rightLeg = Bone("RightLeg");
            leftArm = Bone("LeftArm");
            leftForeArm = Bone("LeftForeArm");
            rightArm = Bone("RightArm");
            rightForeArm = Bone("RightForeArm");
            neck = Bone("Neck");
            head = Bone("Head");
            CaptureRest();
            if (player) player.OnLanded += impact =>
            {
                squashVelocity -= landSquash * 8f * (0.4f + impact);
                landBend = Mathf.Max(landBend, 0.4f + impact * 0.6f);
            };
            if (HubCamera.Instance) lastCameraYaw = HubCamera.Instance.Yaw;
        }

        Transform Bone(string name)
        {
            foreach (var t in modelRoot.GetComponentsInChildren<Transform>(true))
                if (t.name == "mixamorig:" + name || t.name == name) return t;
            return null;
        }

        void CaptureRest()
        {
            if (!referenceSkin) return;
            var bones = referenceSkin.bones;
            var bindposes = referenceSkin.sharedMesh.bindposes;
            Matrix4x4 meshInRoot = modelRoot.worldToLocalMatrix * referenceSkin.transform.localToWorldMatrix;
            for (int i = 0; i < bones.Length && i < bindposes.Length; i++)
            {
                if (!bones[i]) continue;
                Matrix4x4 boneInRoot = meshInRoot * bindposes[i].inverse;
                rest[bones[i]] = Quaternion.LookRotation(boneInRoot.GetColumn(2), boneInRoot.GetColumn(1));
                if (bones[i] == hips) hipsRestPosition = boneInRoot.GetColumn(3);
            }
        }

        Quaternion Rest(Transform bone) => rest.TryGetValue(bone, out var q) ? modelRoot.rotation * q : bone.rotation;

        static void Rotate(Transform bone, float angle, Vector3 axis)
        {
            if (bone) bone.rotation = Quaternion.AngleAxis(angle, axis) * bone.rotation;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!player || !hips || dt <= 0f) return;

            squashVelocity += (-squash * 160f - squashVelocity * 12f) * dt;
            squash += squashVelocity * dt;
            float s = Mathf.Clamp(squash, -0.1f, 0.1f);
            modelRoot.localScale = new Vector3(baseScale.x * (1f - s * 0.5f), baseScale.y * (1f + s), baseScale.z * (1f - s * 0.5f));

            if (useAnimatorClips)
            {
                animator.SetFloat("Speed", player.PlanarSpeed);
                return;
            }

            float speed = player.PlanarSpeed;
            float ratio = player.SpeedRatio;
            landBend = Mathf.MoveTowards(landBend, 0f, dt * 3.5f);
            crouchBlend = Mathf.MoveTowards(crouchBlend, player.Crouching ? 1f : landBend * 0.45f, dt * (player.Crouching ? 6f : 12f));
            airBlend = Mathf.MoveTowards(airBlend, player.Grounded || player.Climbing ? 0f : 1f, dt * 7f);
            lean = Mathf.Lerp(lean, -player.TurnRate * turnLean * Mathf.Clamp01(speed / 2f), 1f - Mathf.Exp(-8f * dt));
            float stride = Mathf.Lerp(1.1f, 1.6f, ratio) * (1f - crouchBlend * 0.4f);
            phase += speed / Mathf.Max(0.3f, stride) * Mathf.PI * dt;
            float moving = Mathf.Clamp01(speed / 0.8f) * (1f - airBlend);
            float legAmp = Mathf.Lerp(walkLegSwing, runLegSwing, ratio) * moving;
            float sinPhase = Mathf.Sin(phase);
            float breathe = Mathf.Sin(Time.time * 1.6f);

            Vector3 up = modelRoot.up;
            Vector3 forward = modelRoot.forward;
            Vector3 right = modelRoot.right;

            float bob = Mathf.Abs(Mathf.Sin(phase)) * bobHeight * moving * (1f + ratio);
            Vector3 hipsPosition = modelRoot.TransformPoint(hipsRestPosition);
            hipsPosition += up * (bob - crouchBlend * crouchDrop * modelRoot.lossyScale.y / Mathf.Max(0.01f, modelRoot.lossyScale.y));
            hips.position = hipsPosition;
            hips.rotation = Quaternion.AngleAxis(lean, forward) * Quaternion.AngleAxis(sinPhase * 4f * moving, up) * Rest(hips);

            float bodyLean = forwardLean * ratio * moving + crouchBlend * 18f + airBlend * 6f;
            if (spine)
            {
                spine.rotation = Rest(spine);
                Rotate(spine, bodyLean + breathe * 1.2f, right);
                Rotate(spine, -sinPhase * 5f * moving, up);
            }
            if (chest) Rotate(chest, breathe * 0.8f, right);

            float leftThigh = -sinPhase * legAmp - crouchBlend * 70f - airBlend * 35f;
            float rightThigh = sinPhase * legAmp - crouchBlend * 70f - airBlend * 20f;
            float leftKnee = Mathf.Max(0f, Mathf.Cos(phase)) * legAmp * 1.3f + crouchBlend * 100f + airBlend * 55f;
            float rightKnee = Mathf.Max(0f, -Mathf.Cos(phase)) * legAmp * 1.3f + crouchBlend * 100f + airBlend * 30f;

            if (leftUpLeg) { leftUpLeg.rotation = Rest(leftUpLeg); Rotate(leftUpLeg, leftThigh, right); }
            if (rightUpLeg) { rightUpLeg.rotation = Rest(rightUpLeg); Rotate(rightUpLeg, rightThigh, right); }
            if (leftLeg) { leftLeg.rotation = leftUpLeg ? leftUpLeg.rotation * Quaternion.Inverse(Rest(leftUpLeg)) * Rest(leftLeg) : Rest(leftLeg); Rotate(leftLeg, leftKnee, right); }
            if (rightLeg) { rightLeg.rotation = rightUpLeg ? rightUpLeg.rotation * Quaternion.Inverse(Rest(rightUpLeg)) * Rest(rightLeg) : Rest(rightLeg); Rotate(rightLeg, rightKnee, right); }

            float armAmp = armSwing * moving * (1f + ratio * 0.8f);
            float airArms = airBlend * 55f;
            if (leftArm)
            {
                leftArm.rotation = Rest(leftArm);
                Rotate(leftArm, armsDown - airArms - crouchBlend * 20f, forward);
                Rotate(leftArm, sinPhase * armAmp - crouchBlend * 25f, right);
            }
            if (rightArm)
            {
                rightArm.rotation = Rest(rightArm);
                Rotate(rightArm, -armsDown + airArms + crouchBlend * 20f, forward);
                Rotate(rightArm, -sinPhase * armAmp - crouchBlend * 25f, right);
            }
            float elbow = 12f + ratio * 45f * moving + crouchBlend * 30f;
            if (leftForeArm) { leftForeArm.rotation = leftArm.rotation * Quaternion.Inverse(Rest(leftArm)) * Rest(leftForeArm); Rotate(leftForeArm, -elbow, right); }
            if (rightForeArm) { rightForeArm.rotation = rightArm.rotation * Quaternion.Inverse(Rest(rightArm)) * Rest(rightForeArm); Rotate(rightForeArm, -elbow, right); }

            ApplyIdleVariation(dt, moving, up, forward);
            ApplyHeadLook(dt, ratio, moving, up, right);
        }
    
        void ApplyIdleVariation(float dt, float moving, Vector3 up, Vector3 forward)
        {
            float idle = 1f - Mathf.Clamp01(moving + airBlend + crouchBlend);
            if (idle <= 0.01f || !hips) return;
            float t = Time.time;
            float sway = Mathf.Sin(t * 0.7f) * 2.5f * idle;
            hips.rotation = Quaternion.AngleAxis(sway, forward) * hips.rotation;
            hips.position += up * Mathf.Sin(t * 1.4f) * 0.008f * idle;
        }

        void ApplyHeadLook(float dt, float ratio, float moving, Vector3 up, Vector3 right)
        {
            if (!head) return;
            Vector3 bodyForward = modelRoot.forward;
            bodyForward.y = 0f;
            bodyForward.Normalize();
            float targetYaw = 0f;
            float targetPitch = 0f;

            var cam = HubCamera.Instance;
            if (cam)
            {
                float camDelta = Mathf.Abs(Mathf.DeltaAngle(lastCameraYaw, cam.Yaw));
                lastCameraYaw = cam.Yaw;
                if (camDelta > 0.25f) cameraLookTimer = cameraLookHold;
                targetPitch = Mathf.Clamp((cam.Pitch - 14f) * 0.55f, -headPitchLimit, headPitchLimit);
            }
            cameraLookTimer -= dt;

            Vector3 wish = player.WishDirection;
            wish.y = 0f;
            if (wish.sqrMagnitude > 0.04f)
            {
                float wishAngle = Vector3.SignedAngle(bodyForward, wish.normalized, Vector3.up);
                targetYaw = wishAngle * Mathf.Clamp01((165f - Mathf.Abs(wishAngle)) / 75f);
                idleTimer = 0f;
            }
            else if (cam && cameraLookTimer > 0f)
            {
                Vector3 camForward = Quaternion.Euler(0f, cam.Yaw, 0f) * Vector3.forward;
                float angle = Vector3.SignedAngle(bodyForward, camForward, Vector3.up);
                targetYaw = angle * Mathf.Clamp01((150f - Mathf.Abs(angle)) / 60f);
                idleTimer = 0f;
            }
            else
            {
                idleTimer += dt;
                if (idleTimer > nextIdleLook)
                {
                    idleTimer = 0f;
                    nextIdleLook = Random.Range(3f, 6f);
                    idleLookTarget = Random.value < 0.35f ? 0f : Random.Range(-45f, 45f);
                }
                targetYaw = moving < 0.1f ? idleLookTarget : 0f;
            }
            targetYaw = Mathf.Clamp(targetYaw, -headTurnLimit, headTurnLimit);
            targetPitch += Mathf.Sin(phase * 2f) * runHeadBob * ratio * moving;
            float k = 1f - Mathf.Exp(-headSmoothing * dt);
            headYaw = Mathf.Lerp(headYaw, targetYaw, k);
            headPitch = Mathf.Lerp(headPitch, targetPitch, k);

            if (neck)
            {
                Rotate(neck, headYaw * neckShare, up);
                Rotate(neck, headPitch * neckShare, right);
            }
            float headShare = neck ? 1f - neckShare : 1f;
            Rotate(head, headYaw * headShare, up);
            Rotate(head, headPitch * headShare, Quaternion.AngleAxis(headYaw, up) * right);
        }
    }
}
