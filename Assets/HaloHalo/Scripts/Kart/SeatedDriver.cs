using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>
    /// Poses Nelar (the rider) on the Vespa every frame, after the idle animation: hips on the seat, a little lean
    /// into turns, feet on the floorboard and hands on the grips (two-bone IK).
    ///
    /// Head: the "Nalar Idle" clip is a standing idle whose hips are turned about 60 degrees while the head bone turns
    /// back 60-100 degrees to face the viewer. Once the hips are put square on the seat, that head turn made Nelar look
    /// sideways. The head and neck are therefore re-aimed here along the kart's forward direction, with only a small
    /// smoothed look into the steering (max <see cref="maxHeadTurn"/> degrees) and a little of the idle's nodding kept.
    /// The component lives on the VespaKartRig / PlayerKart prefabs, so the menu Vespa, the hub and all 5 levels use it.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class SeatedDriver : MonoBehaviour
    {
        public ArcadeKart kart;
        public VespaKartVisual vespa;
        public Animator animator;
        public SkinnedMeshRenderer referenceSkin;

        public Transform hips;
        public Transform spine;
        public Transform chest;
        public Transform leftUpLeg;
        public Transform leftLeg;
        public Transform leftFoot;
        public Transform rightUpLeg;
        public Transform rightLeg;
        public Transform rightFoot;
        public Transform leftArm;
        public Transform leftForeArm;
        public Transform leftHand;
        public Transform rightArm;
        public Transform rightForeArm;
        public Transform rightHand;
        [Tooltip("mixamorig:Neck. Found by name when empty.")]
        public Transform neck;
        [Tooltip("mixamorig:Head. Found by name when empty.")]
        public Transform head;

        public Transform seat;
        public Transform leftFootTarget;
        public Transform rightFootTarget;
        public Transform leftHandTarget;
        public Transform rightHandTarget;

        public float forwardLean = 14f;
        public float steerLean = 10f;
        public float bounceStrength = 0.05f;

        [Header("Head look")]
        [Tooltip("How far Nelar turns his head into the steering, in degrees. Never more than this, never backward.")]
        [Range(0f, 30f)] public float maxHeadTurn = 15f;
        [Tooltip("How quickly the head follows the steering (higher = snappier).")]
        public float headTurnSpeed = 5f;
        [Tooltip("How much of the idle animation's head nod/tilt is kept (0 = head perfectly still, 1 = all of it).")]
        [Range(0f, 1f)] public float idleHeadMotion = 0.35f;

        Quaternion hipsRest = Quaternion.identity;
        // Bind-pose (T-pose) rotations of the neck and head in the driver's root space: facing straight ahead.
        Quaternion neckRest = Quaternion.identity;
        Quaternion headRest = Quaternion.identity;
        bool headReady;
        float headYaw;
        float bounce;
        float bounceVelocity;
        float lastVerticalSpeed;
        float bodyLean;
        float pendingImpulse;

        void Awake()
        {
            foreach (var c in GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var b in GetComponentsInChildren<Rigidbody>(true)) Destroy(b);
        }

        void FixedUpdate()
        {
            float verticalSpeed = kart && kart.Rigidbody ? kart.Rigidbody.linearVelocity.y : 0f;
            pendingImpulse += (verticalSpeed - lastVerticalSpeed) / Time.fixedDeltaTime;
            lastVerticalSpeed = verticalSpeed;
        }

        void Start()
        {
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Update(0f);
            }
            if (!neck) neck = FindBone("mixamorig:Neck");
            if (!head) head = FindBone("mixamorig:Head");
            if (referenceSkin && hips)
            {
                var bones = referenceSkin.bones;
                var bindposes = referenceSkin.sharedMesh.bindposes;
                Matrix4x4 meshInRoot = Matrix4x4.TRS(transform.InverseTransformPoint(referenceSkin.transform.position), Quaternion.Inverse(transform.rotation) * referenceSkin.transform.rotation, Vector3.one);
                int found = 0;
                for (int i = 0; i < bones.Length; i++)
                {
                    Quaternion rest = (meshInRoot * bindposes[i].inverse).rotation;
                    if (bones[i] == hips) hipsRest = rest;
                    else if (neck && bones[i] == neck) { neckRest = rest; found++; }
                    else if (head && bones[i] == head) { headRest = rest; found++; }
                }
                headReady = head && neck && found == 2;
            }
        }

        Transform FindBone(string boneName)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == boneName) return t;
            return null;
        }

        void LateUpdate()
        {
            if (!hips || !seat) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);

            float impulse = pendingImpulse;
            pendingImpulse = 0f;
            bounceVelocity += Mathf.Clamp(-impulse * 0.002f, -0.4f, 0.4f);
            bounceVelocity += (-bounce * 180f - bounceVelocity * 14f) * dt;
            bounce = Mathf.Clamp(bounce + bounceVelocity * dt, -bounceStrength, bounceStrength);

            float turn = kart ? kart.Input.TurnInput : 0f;
            float drift = kart && kart.IsDrifting ? 1.4f : 1f;
            bodyLean = Mathf.Lerp(bodyLean, -turn * steerLean * drift, 1f - Mathf.Exp(-6f * dt));

            Transform frame = seat;
            hips.position = frame.position + frame.up * bounce;
            hips.rotation = frame.rotation * Quaternion.Euler(0f, 0f, bodyLean) * hipsRest;

            if (spine) spine.rotation = Quaternion.AngleAxis(forwardLean, frame.right) * spine.rotation;
            if (chest) chest.rotation = Quaternion.AngleAxis(bodyLean * 0.4f, frame.forward) * chest.rotation;
            if (headReady) AimHead(frame, turn, dt);

            Vector3 up = frame.up;
            Vector3 forward = frame.forward;
            Vector3 right = frame.right;

            if (leftFootTarget) SolveTwoBone(leftUpLeg, leftLeg, leftFoot, leftFootTarget.position, leftUpLeg ? leftUpLeg.position + up * 0.6f + forward * 0.4f - right * 0.1f : Vector3.zero);
            if (rightFootTarget) SolveTwoBone(rightUpLeg, rightLeg, rightFoot, rightFootTarget.position, rightUpLeg ? rightUpLeg.position + up * 0.6f + forward * 0.4f + right * 0.1f : Vector3.zero);
            if (leftHandTarget) SolveTwoBone(leftArm, leftForeArm, leftHand, leftHandTarget.position, leftArm ? leftArm.position - up * 0.5f - right * 0.35f - forward * 0.1f : Vector3.zero);
            if (rightHandTarget) SolveTwoBone(rightArm, rightForeArm, rightHand, rightHandTarget.position, rightArm ? rightArm.position - up * 0.5f + right * 0.35f - forward * 0.1f : Vector3.zero);
        }

        /// <summary>
        /// Points the neck and head along the kart's forward direction (plus a small look into the turn), replacing
        /// the idle clip's sideways head turn. Runs after the hips are placed, so it works the same on every kart.
        /// </summary>
        void AimHead(Transform frame, float turn, float dt)
        {
            float targetYaw = Mathf.Clamp(turn * maxHeadTurn, -maxHeadTurn, maxHeadTurn);
            headYaw = Mathf.Lerp(headYaw, targetYaw, 1f - Mathf.Exp(-headTurnSpeed * dt));
            headYaw = Mathf.Clamp(headYaw, -maxHeadTurn, maxHeadTurn);
            Vector3 up = frame.up;

            // Neck: remove its twist, keeping half of the look.
            Quaternion neckStraight = frame.rotation * Quaternion.Euler(0f, headYaw * 0.5f, 0f) * neckRest;
            neck.rotation = RemoveYaw(neck.rotation, neckStraight, neckRest, up);

            // Head: upright and facing the look direction, with a little of the idle's nod/tilt blended back in.
            Quaternion headStraight = frame.rotation * Quaternion.Euler(0f, headYaw, 0f) * headRest;
            Quaternion idle = RemoveYaw(head.rotation, headStraight, headRest, up);
            head.rotation = Quaternion.Slerp(headStraight, idle, idleHeadMotion);
        }

        /// <summary>Turns an animated bone rotation about <paramref name="up"/> so it faces the same way as <paramref name="target"/>.</summary>
        static Quaternion RemoveYaw(Quaternion animated, Quaternion target, Quaternion rest, Vector3 up)
        {
            Vector3 localForward = Quaternion.Inverse(rest) * Vector3.forward;
            Vector3 have = Vector3.ProjectOnPlane(animated * localForward, up);
            Vector3 want = Vector3.ProjectOnPlane(target * localForward, up);
            if (have.sqrMagnitude < 0.0001f || want.sqrMagnitude < 0.0001f) return target;
            return Quaternion.AngleAxis(Vector3.SignedAngle(have, want, up), up) * animated;
        }

        static void SolveTwoBone(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole)
        {
            if (!upper || !lower || !end) return;
            Vector3 a = upper.position;
            Vector3 b = lower.position;
            Vector3 c = end.position;
            float upperLength = Vector3.Distance(a, b);
            float lowerLength = Vector3.Distance(b, c);
            Vector3 toTarget = target - a;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
            Vector3 direction = toTarget.sqrMagnitude > 0.000001f ? toTarget.normalized : upper.forward;
            Vector3 poleDirection = pole - a;
            Vector3 perpendicular = poleDirection - direction * Vector3.Dot(poleDirection, direction);
            if (perpendicular.sqrMagnitude < 0.000001f) perpendicular = Vector3.Cross(direction, Vector3.right);
            perpendicular.Normalize();
            float cosAngle = Mathf.Clamp((upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * upperLength * distance), -1f, 1f);
            float angle = Mathf.Acos(cosAngle);
            Vector3 desiredB = a + (direction * Mathf.Cos(angle) + perpendicular * Mathf.Sin(angle)) * upperLength;
            upper.rotation = Quaternion.FromToRotation(b - a, desiredB - a) * upper.rotation;
            Vector3 newB = lower.position;
            Vector3 newC = end.position;
            Vector3 desiredC = a + direction * distance;
            lower.rotation = Quaternion.FromToRotation(newC - newB, desiredC - newB) * lower.rotation;
        }
    }
}
