using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush
{
    public class UIRig3D : MonoBehaviour
    {
        public const string LayerName = "UI3D";
        public const float PlaneDistance = 10f;
        public const float FieldOfView = 32f;

        static UIRig3D instance;

        Camera uiCamera;
        Light uiLight;

        public static UIRig3D Instance => instance;
        public Camera Camera => uiCamera;
        public static int Layer
        {
            get
            {
                int layer = LayerMask.NameToLayer(LayerName);
                return layer < 0 ? 5 : layer;
            }
        }

        public float HalfHeight => PlaneDistance * Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
        public float HalfWidth => HalfHeight * Mathf.Max(0.5f, uiCamera.aspect);

        public static UIRig3D Ensure(Camera baseCamera)
        {
            if (instance) return instance;
            var go = new GameObject("UIRig3D");
            go.transform.position = new Vector3(0f, -2000f, 0f);
            instance = go.AddComponent<UIRig3D>();
            instance.Build(baseCamera);
            return instance;
        }

        void Build(Camera baseCamera)
        {
            var camGo = new GameObject("UICamera");
            camGo.transform.SetParent(transform, false);
            uiCamera = camGo.AddComponent<Camera>();
            uiCamera.clearFlags = CameraClearFlags.Depth;
            uiCamera.cullingMask = 1 << Layer;
            uiCamera.fieldOfView = FieldOfView;
            uiCamera.nearClipPlane = 1f;
            uiCamera.farClipPlane = 40f;
            var data = uiCamera.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            data.renderPostProcessing = false;
            data.renderShadows = false;

            if (baseCamera)
            {
                baseCamera.cullingMask &= ~(1 << Layer);
                var baseData = baseCamera.GetUniversalAdditionalCameraData();
                if (!baseData.cameraStack.Contains(uiCamera)) baseData.cameraStack.Add(uiCamera);
            }

            var lightGo = new GameObject("UIKeyLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(-4f, 5f, 2f);
            uiLight = lightGo.AddComponent<Light>();
            uiLight.type = LightType.Point;
            uiLight.range = 40f;
            uiLight.intensity = 6f;
            uiLight.color = new Color(1f, 0.96f, 0.9f);
            uiLight.shadows = LightShadows.None;
            uiLight.cullingMask = 1 << Layer;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public Vector3 ViewportToWorld(Vector2 viewport, Vector2 offset, float depth = 0f)
        {
            float x = (viewport.x * 2f - 1f) * HalfWidth + offset.x;
            float y = (viewport.y * 2f - 1f) * HalfHeight + offset.y;
            return uiCamera.transform.TransformPoint(new Vector3(x, y, PlaneDistance + depth));
        }

        public Transform CreateRoot(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, PlaneDistance);
            go.layer = Layer;
            return go.transform;
        }
    }
}
