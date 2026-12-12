using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class HubCamera : MonoBehaviour
    {
        public HubPlayer target;
        public float targetHeight = 1.1f;
        public float distance = 4.4f;
        public float minDistance = 2.2f;
        public float maxDistance = 9.5f;
        public float zoomSpeed = 2.5f;
        public float mouseSensitivity = 3f;
        public float minPitch = -25f;
        public float maxPitch = 70f;
        public float followSmoothing = 14f;
        public float baseFov = 58f;
        public float runFov = 6f;
        public float collisionRadius = 0.3f;
        public LayerMask collisionLayers = 1 << 0 | 1 << 9 | 1 << 10;
        public float detailCullDistance = 85f;
        public int detailLayer = -1;

        public static HubCamera Instance { get; private set; }

        Camera cam;
        FollowCameraCollision collision;
        Renderer[] targetRenderers;
        bool targetHidden;
        public float hideAvatarDistance = 0.9f;
        float yaw;
        float pitch = 14f;
        float currentDistance;
        float desiredDistance;
        Vector3 focus;

        public Camera Camera => cam;
        public float Yaw => yaw;
        public float Pitch => pitch;

        void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            collision = GetComponent<FollowCameraCollision>();
            if (!collision)
            {
                collision = gameObject.AddComponent<FollowCameraCollision>();
                collision.collisionLayers = collisionLayers;
            }
            collision.radius = Mathf.Max(collisionRadius, 0.3f);
            desiredDistance = distance;
            currentDistance = distance;
            if (detailLayer >= 0)
            {
                var distances = new float[32];
                distances[detailLayer] = detailCullDistance;
                cam.layerCullDistances = distances;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SnapBehind()
        {
            if (!target) return;
            yaw = target.transform.eulerAngles.y;
            pitch = 14f;
            focus = target.transform.position + Vector3.up * targetHeight;
            if (collision) collision.Snap(desiredDistance);
            currentDistance = desiredDistance;
            Apply(1f);
        }

        void Start()
        {
            SnapBehind();
        }

        void LateUpdate()
        {
            if (!target) return;
            float dt = Time.unscaledDeltaTime;
            bool look = !HubPlayer.Locked && CursorManager.MouseLookActive;
            if (look)
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, minPitch, maxPitch);
            }
            if (!HubPlayer.Locked)
            {
                float scroll = WorldPointer.OverUI ? 0f : Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f) desiredDistance = Mathf.Clamp(desiredDistance - scroll * zoomSpeed * 4f, minDistance, maxDistance);
                if (Input.GetKey(KeyCode.Q)) yaw -= 90f * dt;
                if (Input.GetKey(KeyCode.E) && !(HubManager.Instance && HubManager.Instance.NearEntrance)) yaw += 90f * dt;
            }
            focus = Vector3.Lerp(focus, target.transform.position + Vector3.up * (target.Crouching ? targetHeight * 0.65f : targetHeight), 1f - Mathf.Exp(-followSmoothing * dt));
            Apply(dt);
            float fov = baseFov + (target.Running ? runFov : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-5f * dt));
        }

        void Apply(float dt)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rotation * Vector3.back;
            currentDistance = collision ? collision.Resolve(focus, back, desiredDistance, dt) : desiredDistance;
            transform.SetPositionAndRotation(focus + back * currentDistance, rotation);
            UpdateAvatarVisibility(currentDistance < hideAvatarDistance);
        }

        void UpdateAvatarVisibility(bool hide)
        {
            if (hide == targetHidden) return;
            targetHidden = hide;
            if (targetRenderers == null && target && target.visual) targetRenderers = target.visual.GetComponentsInChildren<Renderer>(true);
            if (targetRenderers == null) return;
            foreach (var r in targetRenderers) if (r) r.enabled = !hide;
        }
    }
}
