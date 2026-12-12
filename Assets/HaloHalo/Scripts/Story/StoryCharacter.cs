using UnityEngine;

namespace HaloHaloRush
{
    public class StoryCharacter : MonoBehaviour
    {
        [Header("Rig")]
        public Transform body;
        public Transform neck;
        public Transform head;
        public Transform leftArm;
        public Transform leftForeArm;
        public Transform leftHand;
        public Transform rightArm;
        public Transform rightForeArm;
        public Transform rightHand;
        public Transform portraitAnchor;
        public SkinnedMeshRenderer faceMesh;
        public SkinnedMeshRenderer teethMesh;

        [Header("Face")]
        public float fillLightIntensity = 1.2f;
        public float fillLightRange = 2.4f;
        public Color fillLightColor = new Color(1f, 0.93f, 0.85f);

        [Header("Look")]
        public float lookRadius = 7f;
        public float headYawLimit = 60f;
        public float headPitchLimit = 25f;
        public float neckShare = 0.4f;
        public float headSmoothing = 6f;
        public float bodyTurnSpeed = 150f;

        [Header("Idle")]
        public float strollRadius;
        public float walkSpeed = 0.9f;
        public float swayAmount = 1.6f;
        public float breathAmount = 0.008f;

        public Transform LookTarget { get; set; }
        public bool Cheering { get; set; }
        public bool HoldPosition { get; set; }

        Vector3 home;
        Quaternion homeRotation;
        Vector3 strollTarget;
        bool strolling;
        float strollTimer;
        Vector3 bodyRestPosition;
        Quaternion bodyRestRotation;
        Transform[] bones;
        Quaternion[] boneRest;
        float yaw;
        float pitch;
        float waveTimer;
        float talkBlend;
        float cheerBlend;
        float waveBlend;
        float walkBlend;
        bool wasNear;
        bool wasEngaged;
        bool wasTalking;
        float facingYaw;
        float phase;
        Vector3 leftUpperDir;
        Vector3 leftLowerDir;
        Vector3 rightUpperDir;
        Vector3 rightLowerDir;
        bool dirsReady;
        Light fillLight;
        int blinkLeft = -1;
        int blinkRight = -1;
        int jawOpen = -1;
        int smile = -1;
        int teethJaw = -1;
        float nextBlink;
        float blinkTime = -1f;
        float mouth;

        public bool Rigged => leftArm && rightArm && leftForeArm && rightForeArm && leftHand && rightHand;
        public Vector3 Home => home;

        public bool IsTalking
        {
            get
            {
                var box = DialogueUI.Instance;
                return box && box.IsOpen && portraitAnchor && box.CurrentSpeaker == portraitAnchor;
            }
        }

        void Start()
        {
            home = transform.position;
            homeRotation = transform.rotation;
            if (body)
            {
                bodyRestPosition = body.localPosition;
                bodyRestRotation = body.localRotation;
            }
            bones = new[] { neck, head, leftArm, leftForeArm, leftHand, rightArm, rightForeArm, rightHand };
            boneRest = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) if (bones[i]) boneRest[i] = bones[i].localRotation;
            phase = Random.value * 10f;
            strollTimer = Random.Range(4f, 9f);
            if (faceMesh && faceMesh.sharedMesh)
            {
                var mesh = faceMesh.sharedMesh;
                blinkLeft = mesh.GetBlendShapeIndex("eyeBlinkLeft");
                blinkRight = mesh.GetBlendShapeIndex("eyeBlinkRight");
                jawOpen = mesh.GetBlendShapeIndex("jawOpen");
                smile = mesh.GetBlendShapeIndex("mouthSmile");
            }
            if (teethMesh && teethMesh.sharedMesh) teethJaw = teethMesh.sharedMesh.GetBlendShapeIndex("jawOpen");
            nextBlink = Time.time + Random.Range(1.5f, 4f);
            if (portraitAnchor && fillLightIntensity > 0f)
            {
                var lightGo = new GameObject("FaceFillLight");
                lightGo.transform.SetParent(transform, false);
                fillLight = lightGo.AddComponent<Light>();
                fillLight.type = LightType.Point;
                fillLight.color = fillLightColor;
                fillLight.range = fillLightRange;
                fillLight.intensity = 0f;
                fillLight.shadows = LightShadows.None;
                fillLight.renderMode = LightRenderMode.ForcePixel;
                fillLight.enabled = false;
            }
        }

        void UpdateFace(float dt, bool talking, bool near)
        {
            if (fillLight)
            {
                float target = (talking ? 1f : near ? 0.6f : 0f) * fillLightIntensity;
                fillLight.intensity = Mathf.MoveTowards(fillLight.intensity, target, dt * fillLightIntensity * 2f);
                fillLight.enabled = fillLight.intensity > 0.01f;
                if (fillLight.enabled) fillLight.transform.position = portraitAnchor.position + transform.forward * 0.75f + transform.right * 0.25f + Vector3.up * 0.15f;
            }
            if (!faceMesh) return;
            if (Time.time >= nextBlink)
            {
                blinkTime = 0f;
                nextBlink = Time.time + Random.Range(2.2f, 5f);
            }
            float blink = 0f;
            if (blinkTime >= 0f)
            {
                blinkTime += dt;
                blink = Mathf.Clamp01(1f - Mathf.Abs(blinkTime - 0.07f) / 0.07f);
                if (blinkTime > 0.14f) blinkTime = -1f;
            }
            SetShape(faceMesh, blinkLeft, blink);
            SetShape(faceMesh, blinkRight, blink);
            float typing = 0f;
            var box = DialogueUI.Instance;
            if (talking && box && box.IsTyping) typing = 0.25f + Mathf.Abs(Mathf.Sin(Time.time * 13f)) * 0.45f;
            mouth = Mathf.MoveTowards(mouth, typing, dt * 6f);
            SetShape(faceMesh, jawOpen, mouth * 0.6f);
            SetShape(teethMesh, teethJaw, mouth * 0.6f);
            SetShape(faceMesh, smile, Mathf.Clamp01((near || talking || Cheering ? 0.3f : 0.08f) + cheerBlend * 0.4f));
        }

        static void SetShape(SkinnedMeshRenderer renderer, int index, float amount)
        {
            if (!renderer || index < 0) return;
            var mesh = renderer.sharedMesh;
            int frames = mesh.GetBlendShapeFrameCount(index);
            float full = frames > 0 ? mesh.GetBlendShapeFrameWeight(index, frames - 1) : 100f;
            renderer.SetBlendShapeWeight(index, Mathf.Clamp01(amount) * full);
        }

        public void Wave(float duration = 1.8f)
        {
            waveTimer = Mathf.Max(waveTimer, duration);
        }

        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            strolling = false;
        }

        public void ReturnHome()
        {
            PlaceAt(home, homeRotation);
            HoldPosition = false;
            Cheering = false;
            LookTarget = null;
        }

        Vector3? FocusPoint()
        {
            if (LookTarget) return LookTarget.position;
            var manager = HubManager.Instance;
            if (!manager || !manager.Player) return null;
            Vector3 p = manager.Player.transform.position + Vector3.up * 1.45f;
            if ((p - transform.position).sqrMagnitude > lookRadius * lookRadius) return null;
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var focus = FocusPoint();
            bool near = focus.HasValue;
            bool talking = IsTalking;
            if (near && !wasNear && !talking && !Cheering) Wave();
            wasNear = near;
            waveTimer -= dt;

            Vector3 flatHome = home;
            bool moving = false;
            bool engaged = near || talking || HoldPosition;
            if (engaged && (!wasEngaged || (talking && !wasTalking)) && focus.HasValue)
            {
                Vector3 to = focus.Value - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.04f) facingYaw = Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y;
                else facingYaw = transform.eulerAngles.y;
            }
            wasEngaged = engaged;
            wasTalking = talking;
            if (engaged)
            {
                strolling = false;
                Quaternion want = Quaternion.Euler(0f, facingYaw, 0f);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, bodyTurnSpeed * dt);
            }
            else
            {
                Vector3 destination = strolling ? strollTarget : flatHome;
                Vector3 offset = destination - transform.position;
                offset.y = 0f;
                if (offset.magnitude > 0.08f)
                {
                    moving = true;
                    Vector3 step = Vector3.ClampMagnitude(offset, walkSpeed * dt);
                    transform.position += step;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(offset.normalized, Vector3.up), bodyTurnSpeed * dt);
                }
                else if (strolling)
                {
                    strolling = false;
                    strollTimer = Random.Range(3f, 6f);
                }
                else
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, homeRotation, bodyTurnSpeed * 0.5f * dt);
                    if (strollRadius > 0.1f)
                    {
                        strollTimer -= dt;
                        if (strollTimer <= 0f)
                        {
                            Vector2 r = Random.insideUnitCircle * strollRadius;
                            strollTarget = home + new Vector3(r.x, 0f, r.y);
                            strolling = true;
                            strollTimer = Random.Range(6f, 12f);
                        }
                    }
                }
            }

            UpdateFace(dt, talking, near);
            float k = 1f - Mathf.Exp(-6f * dt);
            walkBlend = Mathf.Lerp(walkBlend, moving ? 1f : 0f, k);
            talkBlend = Mathf.Lerp(talkBlend, talking ? 1f : 0f, k);
            cheerBlend = Mathf.Lerp(cheerBlend, Cheering ? 1f : 0f, k);
            waveBlend = Mathf.Lerp(waveBlend, waveTimer > 0f && !Cheering ? 1f : 0f, k);
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float t = Time.time + phase;
            for (int i = 0; i < bones.Length; i++) if (bones[i]) bones[i].localRotation = boneRest[i];

            if (body)
            {
                float breath = Mathf.Sin(t * 1.6f) * breathAmount;
                float walkBob = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.04f * walkBlend;
                float hop = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.22f * cheerBlend;
                float waveBounce = Mathf.Abs(Mathf.Sin(t * 6f)) * 0.03f * waveBlend;
                body.localPosition = bodyRestPosition + Vector3.up * (breath + walkBob + hop + waveBounce);
                float roll = Mathf.Sin(t * 0.7f) * swayAmount + Mathf.Sin(t * 9f) * 3f * walkBlend + Mathf.Sin(t * 5f) * 4f * waveBlend * (Rigged ? 0.3f : 1f);
                float pitchSway = Mathf.Sin(t * 0.5f) * swayAmount * 0.5f + Mathf.Sin(t * 8f) * 2.5f * talkBlend * (Rigged ? 0.4f : 1f) - cheerBlend * 4f;
                body.localRotation = bodyRestRotation * Quaternion.Euler(pitchSway, 0f, roll);
            }

            if (Rigged) PoseArms(t, dt);
            ApplyHeadLook(t, dt);
        }

        void PoseArms(float t, float dt)
        {
            Vector3 up = transform.up;
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;

            Vector3 leftUpper = (-up * 0.95f - right * 0.22f + forward * 0.06f);
            Vector3 rightUpper = (-up * 0.95f + right * 0.22f + forward * 0.06f);
            Vector3 leftLower = (-up * 0.85f + forward * 0.35f - right * 0.05f);
            Vector3 rightLower = (-up * 0.85f + forward * 0.35f + right * 0.05f);

            if (talkBlend > 0.01f)
            {
                float g = Mathf.Sin(t * 3.2f);
                rightUpper = Vector3.Lerp(rightUpper, -up * 0.7f + right * 0.3f + forward * 0.35f, talkBlend);
                rightLower = Vector3.Lerp(rightLower, forward * 0.9f - up * 0.1f + right * (0.2f + g * 0.25f) + up * Mathf.Abs(g) * 0.3f, talkBlend);
                leftLower = Vector3.Lerp(leftLower, forward * 0.6f - up * 0.6f - right * 0.1f, talkBlend * 0.6f);
            }
            if (waveBlend > 0.01f)
            {
                float w = Mathf.Sin(t * 11f);
                rightUpper = Vector3.Lerp(rightUpper, up * 0.55f + right * 0.85f + forward * 0.15f, waveBlend);
                rightLower = Vector3.Lerp(rightLower, up * 0.95f + right * w * 0.55f + forward * 0.1f, waveBlend);
            }
            if (cheerBlend > 0.01f)
            {
                float pump = Mathf.Sin(t * 7f) * 0.25f;
                leftUpper = Vector3.Lerp(leftUpper, up * 0.9f - right * 0.4f + forward * 0.1f, cheerBlend);
                rightUpper = Vector3.Lerp(rightUpper, up * 0.9f + right * 0.4f + forward * 0.1f, cheerBlend);
                leftLower = Vector3.Lerp(leftLower, up - right * (0.15f + pump) + forward * 0.1f, cheerBlend);
                rightLower = Vector3.Lerp(rightLower, up + right * (0.15f + pump) + forward * 0.1f, cheerBlend);
            }

            float k = dirsReady ? 1f - Mathf.Exp(-12f * dt) : 1f;
            leftUpperDir = Vector3.Slerp(leftUpperDir, leftUpper.normalized, k);
            rightUpperDir = Vector3.Slerp(rightUpperDir, rightUpper.normalized, k);
            leftLowerDir = Vector3.Slerp(leftLowerDir, leftLower.normalized, k);
            rightLowerDir = Vector3.Slerp(rightLowerDir, rightLower.normalized, k);
            dirsReady = true;

            Aim(leftArm, leftForeArm, leftUpperDir);
            Aim(leftForeArm, leftHand, leftLowerDir);
            Aim(rightArm, rightForeArm, rightUpperDir);
            Aim(rightForeArm, rightHand, rightLowerDir);
        }

        static void Aim(Transform bone, Transform child, Vector3 direction)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f || direction.sqrMagnitude < 0.000001f) return;
            bone.rotation = Quaternion.FromToRotation(current, direction) * bone.rotation;
        }

        void ApplyHeadLook(float t, float dt)
        {
            if (!head) return;
            float targetYaw;
            float targetPitch;
            var focus = FocusPoint();
            if (focus.HasValue)
            {
                Vector3 to = focus.Value - head.position;
                Vector3 local = transform.InverseTransformDirection(to);
                targetYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                targetPitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            }
            else
            {
                targetYaw = Mathf.Sin(t * 0.35f) * 25f + Mathf.Sin(t * 0.13f) * 15f;
                targetPitch = Mathf.Sin(t * 0.27f) * 4f;
            }
            targetYaw = Mathf.Clamp(targetYaw, -headYawLimit, headYawLimit);
            targetPitch = Mathf.Clamp(targetPitch, -headPitchLimit, headPitchLimit);
            float k = 1f - Mathf.Exp(-headSmoothing * dt);
            yaw = Mathf.Lerp(yaw, targetYaw, k);
            pitch = Mathf.Lerp(pitch, targetPitch, k);
            float nod = Mathf.Sin(t * 8f) * 6f * talkBlend + Mathf.Sin(t * 6f) * 8f * waveBlend * (Rigged ? 0.3f : 1f) - 12f * cheerBlend;
            float tilt = Mathf.Sin(t * 6f) * 10f * waveBlend * (Rigged ? 0.2f : 1f);
            float totalPitch = pitch + nod;
            if (neck && neck != head)
            {
                Rotate(neck, yaw * neckShare, totalPitch * neckShare, tilt * neckShare);
                Rotate(head, yaw * (1f - neckShare), totalPitch * (1f - neckShare), tilt * (1f - neckShare));
            }
            else
            {
                Rotate(head, yaw, totalPitch, tilt);
            }
        }

        void Rotate(Transform bone, float yawAngle, float pitchAngle, float rollAngle)
        {
            Vector3 up = transform.up;
            Quaternion yawRotation = Quaternion.AngleAxis(yawAngle, up);
            Vector3 right = yawRotation * transform.right;
            Vector3 forward = yawRotation * transform.forward;
            bone.rotation = Quaternion.AngleAxis(rollAngle, forward) * Quaternion.AngleAxis(pitchAngle, right) * yawRotation * bone.rotation;
        }
    }
}
