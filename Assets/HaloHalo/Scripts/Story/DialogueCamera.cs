using System.Collections;
using UnityEngine;

namespace HaloHaloRush
{
    public class DialogueCamera : MonoBehaviour
    {
        public float distance = 3.5f;
        public float minDistance = 2f;
        public float chestHeight = 1.1f;
        public float cameraLift = 0.4f;
        public const float EyeHeight = 1.5f;
        public float blendTime = 0.4f;
        public float probeRadius = 0.25f;
        public float wallPadding = 0.3f;
        public float fieldOfView = 42f;
        public float nearClip = 0.1f;
        public LayerMask obstacleLayers = 1 << 0 | 1 << 9 | 1 << 10;

        Camera cam;
        Coroutine routine;
        bool active;
        Transform npcHead;
        Transform npcRoot;
        Transform player;
        Vector3 shotPosition;
        Quaternion shotRotation;
        float previousNear;
        float previousFov;

        public bool Active => active;

        public static DialogueCamera For(Camera camera)
        {
            var dialogue = camera.GetComponent<DialogueCamera>();
            if (!dialogue) dialogue = camera.gameObject.AddComponent<DialogueCamera>();
            dialogue.cam = camera;
            return dialogue;
        }

        public void Begin(Transform head, Transform root, Transform playerTransform, Behaviour followCamera)
        {
            if (!cam) cam = GetComponent<Camera>();
            npcHead = head;
            npcRoot = root;
            player = playerTransform;
            if (!active)
            {
                previousNear = cam.nearClipPlane;
                previousFov = cam.fieldOfView;
            }
            active = true;
            if (followCamera) followCamera.enabled = false;
            cam.nearClipPlane = nearClip;
            ComputeShot();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(BlendIn());
        }

        public void End(Behaviour followCamera)
        {
            if (!active) return;
            active = false;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(BlendOut(followCamera));
        }

        void ComputeShot()
        {
            Vector3 face = npcHead ? npcHead.position : npcRoot.position + Vector3.up * 1.6f;
            Vector3 npcFeet = npcRoot.position;
            Vector3 playerFeet = player ? player.position : npcFeet + npcRoot.forward * 2f;
            Vector3 between = playerFeet - npcFeet;
            between.y = 0f;
            if (between.sqrMagnitude < 0.01f) between = npcRoot.forward;
            between.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, between);
            Vector3 middle = (npcFeet + playerFeet) * 0.5f + Vector3.up * chestHeight;

            Vector3[] directions =
            {
                (side * 0.85f + between * 0.55f).normalized,
                (-side * 0.85f + between * 0.55f).normalized,
                (between + side * 0.25f).normalized,
                (between - side * 0.25f).normalized
            };

            float bestClear = -1f;
            Vector3 best = middle + directions[0] * distance + Vector3.up * cameraLift;
            foreach (var dir in directions)
            {
                Vector3 target = middle + dir * distance + Vector3.up * cameraLift;
                float clear = ClearDistance(face, target, out Vector3 safe);
                float fromMiddle = Vector3.Distance(middle + Vector3.up * cameraLift, safe);
                if (fromMiddle >= distance - 0.05f)
                {
                    best = safe;
                    bestClear = fromMiddle;
                    break;
                }
                if (fromMiddle > bestClear)
                {
                    bestClear = fromMiddle;
                    best = safe;
                }
            }
            if (bestClear < minDistance)
            {
                Vector3 overShoulder = playerFeet - between * 1.6f + Vector3.up * EyeHeight;
                ClearDistance(face, overShoulder, out best);
            }
            shotPosition = best;
            Vector3 playerHead = playerFeet + Vector3.up * CharacterHeightFitter.ChildHeight * 0.92f;
            Vector3 lookPoint = Vector3.Lerp(face, playerHead, 0.35f);
            shotRotation = Quaternion.LookRotation(lookPoint - shotPosition, Vector3.up);
        }

        float ClearDistance(Vector3 from, Vector3 to, out Vector3 safe)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            safe = to;
            if (length < 0.01f) return 0f;
            Vector3 dir = delta / length;
            if (Physics.SphereCast(from, probeRadius, dir, out RaycastHit hit, length, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                float allowed = Mathf.Max(0.2f, hit.distance - wallPadding);
                safe = from + dir * allowed;
                return allowed;
            }
            if (Physics.Linecast(from, to, out RaycastHit line, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                float allowed = Mathf.Max(0.2f, line.distance - wallPadding);
                safe = from + dir * allowed;
                return allowed;
            }
            return length;
        }

        IEnumerator BlendIn()
        {
            Vector3 fromPos = cam.transform.position;
            Quaternion fromRot = cam.transform.rotation;
            float fromFov = cam.fieldOfView;
            float t = 0f;
            while (active)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / blendTime));
                cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, shotPosition, k), Quaternion.Slerp(fromRot, shotRotation, k));
                cam.fieldOfView = Mathf.Lerp(fromFov, fieldOfView, k);
                yield return null;
            }
        }

        IEnumerator BlendOut(Behaviour followCamera)
        {
            Vector3 fromPos = cam.transform.position;
            Quaternion fromRot = cam.transform.rotation;
            float fromFov = cam.fieldOfView;
            if (followCamera)
            {
                if (followCamera is HubCamera hub) hub.SnapBehind();
                else if (followCamera is ChaseCamera chase) chase.SnapToTarget();
                followCamera.enabled = false;
            }
            Vector3 toPos = cam.transform.position;
            Quaternion toRot = cam.transform.rotation;
            cam.transform.SetPositionAndRotation(fromPos, fromRot);
            float t = 0f;
            while (t < blendTime)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / blendTime));
                cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, k), Quaternion.Slerp(fromRot, toRot, k));
                cam.fieldOfView = Mathf.Lerp(fromFov, previousFov, k);
                yield return null;
            }
            cam.nearClipPlane = previousNear > 0f ? Mathf.Min(previousNear, 0.2f) : 0.1f;
            if (followCamera) followCamera.enabled = true;
            routine = null;
        }
    }
}
