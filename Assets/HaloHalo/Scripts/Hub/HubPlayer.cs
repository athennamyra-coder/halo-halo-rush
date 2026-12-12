using System;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(CharacterController))]
    public class HubPlayer : MonoBehaviour
    {
        [Header("Speed")]
        public float walkSpeed = 3.2f;
        public float runSpeed = 6.4f;
        public float crouchSpeed = 1.6f;
        public float acceleration = 38f;
        public float deceleration = 46f;
        public float airControl = 0.55f;
        public float turnSpeed = 480f;
        public float runTurnSpeed = 360f;

        [Header("Jump")]
        public float jumpHeight = 1.25f;
        public float doubleJumpHeight = 0.85f;
        public float gravity = -24f;
        public float terminalVelocity = -40f;
        public float coyoteTime = 0.14f;
        public float jumpBuffer = 0.15f;

        [Header("Body")]
        public float standingHeight = 1.3f;
        public float crouchHeight = 0.85f;
        public float stepHeight = 0.35f;
        public float slopeLimit = 45f;
        public float ledgeClimbHeight = 1.0f;
        public float ledgeClimbTime = 0.35f;
        public float groundSnapDistance = 0.55f;

        [Header("Footsteps")]
        public float strideLength = 1.15f;
        public LayerMask groundLayers = ~0;

        [Header("Safety")]
        public float killHeight = -160f;
        public float maxFallTime = 4.5f;
        public float resetHoldTime = 1.2f;

        public static bool Locked;

        public Transform cameraPivot;
        public Transform visual;

        public event Action<float> OnLanded;
        public event Action OnJumped;

        CharacterController controller;
        Vector3 planarVelocity;
        float verticalVelocity;
        bool grounded;
        bool wasGrounded = true;
        float lastGroundedTime;
        bool doubleJumpUsed;
        bool crouching;
        float airTime;
        float strideAccumulator;
        Vector3 lastSafePosition;
        Quaternion lastSafeRotation;
        float safeTimer;
        bool climbing;
        Vector3 climbFrom;
        Vector3 climbTo;
        float climbProgress;
        float turnRate;
        float lastYaw;
        RaycastHit groundHit;
        float lastJumpPressed = -10f;
        bool jumpedThisFrame;
        float resetHold;
        Vector3 wishDirection;
        Vector3 actualPlanarVelocity;

        public float PlanarSpeed => actualPlanarVelocity.magnitude;
        public float VerticalVelocity => verticalVelocity;
        public bool Grounded => grounded;
        public bool Crouching => crouching;
        public bool Running { get; private set; }
        public bool Climbing => climbing;
        public float TurnRate => turnRate;
        public float SpeedRatio => Mathf.Clamp01(PlanarSpeed / Mathf.Max(0.01f, runSpeed));
        public Vector3 WishDirection => wishDirection;
        public float ResetProgress => Mathf.Clamp01(resetHold / Mathf.Max(0.01f, resetHoldTime));

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            groundLayers &= ~(1 << gameObject.layer);
            groundLayers &= ~(1 << UIRig3D.Layer);
            controller.height = standingHeight;
            controller.center = Vector3.up * standingHeight * 0.5f;
            controller.stepOffset = stepHeight;
            controller.slopeLimit = slopeLimit;
            controller.skinWidth = 0.08f;
            lastSafePosition = transform.position;
            lastSafeRotation = transform.rotation;
            lastYaw = transform.eulerAngles.y;
        }

        public void FaceTowards(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
            lastYaw = transform.eulerAngles.y;
            turnRate = 0f;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            climbing = false;
            lastSafePosition = position;
            lastSafeRotation = rotation;
            actualPlanarVelocity = Vector3.zero;
            lastYaw = rotation.eulerAngles.y;
            turnRate = 0f;
        }

        Vector3 ReadInput()
        {
            if (Locked) return Vector3.zero;
            float x = 0f;
            float z = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) z += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) z -= 1f;
            Vector3 input = new Vector3(x, 0f, z);
            return input.sqrMagnitude > 1f ? input.normalized : input;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (climbing)
            {
                UpdateClimb(dt);
                return;
            }

            CheckGround();
            Vector3 input = ReadInput();
            Transform view = cameraPivot ? cameraPivot : Camera.main ? Camera.main.transform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 wish = (forward * input.z + right * input.x);
            wishDirection = wish;
            jumpedThisFrame = false;
            if (!Locked && Input.GetKeyDown(KeyCode.Space)) lastJumpPressed = Time.time;

            bool wantCrouch = !Locked && (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl));
            SetCrouch(wantCrouch && grounded || (crouching && !CanStand()));
            Running = !crouching && !Locked && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && wish.sqrMagnitude > 0.01f;
            float targetSpeed = crouching ? crouchSpeed : Running ? runSpeed : walkSpeed;
            Vector3 targetVelocity = wish * targetSpeed;
            float rate = wish.sqrMagnitude > 0.01f ? acceleration : deceleration;
            if (!grounded) rate *= airControl;
            planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, rate * dt);

            if (wish.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(wish.normalized, Vector3.up);
                float angle = Quaternion.Angle(transform.rotation, look);
                float speedLimit = Running ? runTurnSpeed : turnSpeed;
                float eased = Mathf.Lerp(speedLimit * 0.35f, speedLimit, Mathf.Clamp01(angle / 60f));
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, eased * dt);
            }
            float yaw = transform.eulerAngles.y;
            turnRate = Mathf.Lerp(turnRate, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -540f, 540f), 1f - Mathf.Exp(-10f * dt));
            lastYaw = yaw;

            if (grounded)
            {
                lastGroundedTime = Time.time;
                doubleJumpUsed = false;
                if (verticalVelocity < -2f) verticalVelocity = -2f;
            }

            bool buffered = !Locked && Time.time - lastJumpPressed <= jumpBuffer;
            if (buffered)
            {
                bool canJump = grounded || Time.time - lastGroundedTime < coyoteTime;
                if (canJump && !crouching)
                {
                    verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                    lastGroundedTime = -10f;
                    lastJumpPressed = -10f;
                    jumpedThisFrame = true;
                    GameAudio.Play(Sfx.Jump, 0.5f);
                    OnJumped?.Invoke();
                }
                else if (!grounded && !doubleJumpUsed && Input.GetKeyDown(KeyCode.Space) && Time.time - lastGroundedTime > 0.12f)
                {
                    doubleJumpUsed = true;
                    lastJumpPressed = -10f;
                    jumpedThisFrame = true;
                    verticalVelocity = Mathf.Sqrt(2f * doubleJumpHeight * -gravity);
                    GameAudio.Play(Sfx.Jump, 0.45f, 1.3f);
                    OnJumped?.Invoke();
                }
            }

            verticalVelocity = Mathf.Max(verticalVelocity + gravity * dt, terminalVelocity);
            Vector3 move = planarVelocity;
            if (grounded && verticalVelocity <= 0f && groundHit.collider)
                move = Vector3.ProjectOnPlane(planarVelocity, groundHit.normal);
            move.y += verticalVelocity;
            Vector3 before = transform.position;
            var flags = controller.Move(move * dt);
            if (wasGrounded && !jumpedThisFrame && verticalVelocity <= 0f && !controller.isGrounded)
            {
                Vector3 origin = transform.position + Vector3.up * (controller.radius + 0.05f);
                if (Physics.SphereCast(origin, controller.radius * 0.9f, Vector3.down, out RaycastHit snap, groundSnapDistance + 0.1f, groundLayers, QueryTriggerInteraction.Ignore) && snap.normal.y > 0.6f)
                {
                    controller.Move(Vector3.down * (snap.distance - 0.05f + controller.skinWidth));
                }
            }
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            Vector3 measured = Vector3.ClampMagnitude(moved / dt, runSpeed * 1.25f);
            actualPlanarVelocity = Vector3.Lerp(actualPlanarVelocity, measured, 1f - Mathf.Exp(-14f * dt));
            if ((flags & CollisionFlags.Sides) != 0 && moved.sqrMagnitude < (planarVelocity * dt).sqrMagnitude * 0.25f)
                planarVelocity = Vector3.MoveTowards(planarVelocity, measured, deceleration * dt);

            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            if ((flags & CollisionFlags.Sides) != 0 && wish.sqrMagnitude > 0.1f) TryLedgeClimb(wish.normalized);

            CheckGround();
            if (grounded && !wasGrounded)
            {
                float impact = Mathf.Clamp01(airTime / 1.2f);
                if (airTime > 0.18f)
                {
                    GameAudio.Play(Sfx.Land, 0.35f + impact * 0.5f);
                    OnLanded?.Invoke(impact);
                }
                airTime = 0f;
            }
            if (!grounded) airTime += dt;
            wasGrounded = grounded;

            if (grounded && PlanarSpeed > 0.4f)
            {
                strideAccumulator += PlanarSpeed * dt;
                float stride = strideLength * (Running ? 1.25f : crouching ? 0.6f : 1f) * 0.5f;
                if (strideAccumulator >= stride)
                {
                    strideAccumulator = 0f;
                    var kind = HubSurface.Classify(groundHit.collider);
                    GameAudio.Play(HubSurface.Footstep(kind), crouching ? 0.25f : Running ? 0.6f : 0.45f, UnityEngine.Random.Range(0.9f, 1.1f));
                }
            }

            UpdateReset(dt);
            UpdateSafety(dt);
        }

        void UpdateReset(float dt)
        {
            if (!Locked && Input.GetKey(KeyCode.R))
            {
                resetHold += dt;
                if (resetHold >= resetHoldTime)
                {
                    resetHold = 0f;
                    Teleport(lastSafePosition + Vector3.up * 0.2f, lastSafeRotation);
                    GameAudio.Play(Sfx.Whoosh, 0.5f);
                    if (HubManager.Instance) HubManager.Instance.Toast("Bumalik sa ligtas na lugar!", FiestaPalette.Cyan);
                }
            }
            else resetHold = 0f;
        }

        void CheckGround()
        {
            Vector3 origin = transform.position + Vector3.up * (controller.radius + 0.05f);
            grounded = Physics.SphereCast(origin, controller.radius * 0.9f, Vector3.down, out groundHit, 0.2f + controller.skinWidth, groundLayers, QueryTriggerInteraction.Ignore) && verticalVelocity <= 0.5f;
            if (!grounded && controller.isGrounded && verticalVelocity <= 0f)
            {
                grounded = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out groundHit, 0.8f, groundLayers, QueryTriggerInteraction.Ignore);
            }
        }

        bool CanStand()
        {
            Vector3 bottom = transform.position + Vector3.up * (controller.radius + 0.05f);
            Vector3 top = transform.position + Vector3.up * (standingHeight - controller.radius);
            return !Physics.CheckCapsule(bottom, top, controller.radius * 0.95f, groundLayers, QueryTriggerInteraction.Ignore);
        }

        void SetCrouch(bool value)
        {
            if (crouching == value) return;
            crouching = value;
            float height = crouching ? crouchHeight : standingHeight;
            controller.height = height;
            controller.center = Vector3.up * height * 0.5f;
        }

        void TryLedgeClimb(Vector3 direction)
        {
            if (crouching) return;
            Vector3 chest = transform.position + Vector3.up * 0.9f;
            if (!Physics.Raycast(chest, direction, out RaycastHit wall, controller.radius + 0.5f, groundLayers, QueryTriggerInteraction.Ignore)) return;
            if (Vector3.Dot(wall.normal, Vector3.up) > 0.3f) return;
            Vector3 probe = wall.point + direction * (controller.radius + 0.15f) + Vector3.up * (ledgeClimbHeight + 0.4f);
            if (!Physics.Raycast(probe, Vector3.down, out RaycastHit top, ledgeClimbHeight + 0.4f, groundLayers, QueryTriggerInteraction.Ignore)) return;
            float rise = top.point.y - transform.position.y;
            if (rise < stepHeight || rise > ledgeClimbHeight || top.normal.y < 0.7f) return;
            Vector3 bottom = top.point + Vector3.up * (controller.radius + 0.05f);
            Vector3 head = top.point + Vector3.up * (standingHeight - controller.radius);
            if (Physics.CheckCapsule(bottom, head, controller.radius * 0.9f, groundLayers, QueryTriggerInteraction.Ignore)) return;
            climbing = true;
            climbFrom = transform.position;
            climbTo = top.point + Vector3.up * 0.02f;
            climbProgress = 0f;
            verticalVelocity = 0f;
            planarVelocity = Vector3.zero;
            GameAudio.Play(Sfx.Hop, 0.4f, 0.9f);
        }

        void UpdateClimb(float dt)
        {
            climbProgress = Mathf.MoveTowards(climbProgress, 1f, dt / ledgeClimbTime);
            float up = Mathf.Clamp01(climbProgress * 1.6f);
            float across = Mathf.Clamp01((climbProgress - 0.35f) / 0.65f);
            Vector3 target = new Vector3(Mathf.Lerp(climbFrom.x, climbTo.x, across), Mathf.Lerp(climbFrom.y, climbTo.y, up), Mathf.Lerp(climbFrom.z, climbTo.z, across));
            controller.enabled = false;
            transform.position = target;
            controller.enabled = true;
            if (climbProgress >= 1f)
            {
                climbing = false;
                GameAudio.Play(Sfx.FootWood, 0.4f);
            }
        }

        void UpdateSafety(float dt)
        {
            if (transform.position.y < killHeight || airTime > maxFallTime)
            {
                airTime = 0f;
                Teleport(lastSafePosition + Vector3.up * 0.2f, lastSafeRotation);
                GameAudio.Play(Sfx.Whoosh, 0.5f);
                if (HubManager.Instance) HubManager.Instance.Toast("Bumalik sa ligtas na lugar!", FiestaPalette.Cyan);
                return;
            }
            safeTimer -= dt;
            if (safeTimer > 0f || !grounded || !groundHit.collider) return;
            if (groundHit.normal.y < 0.85f) return;
            bool solidAround = true;
            for (int i = 0; i < 4; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 1.2f;
                if (!Physics.Raycast(transform.position + offset + Vector3.up, Vector3.down, 2.5f, groundLayers, QueryTriggerInteraction.Ignore)) { solidAround = false; break; }
            }
            if (!solidAround) return;
            safeTimer = 0.5f;
            lastSafePosition = transform.position;
            lastSafeRotation = transform.rotation;
        }
    }
}
