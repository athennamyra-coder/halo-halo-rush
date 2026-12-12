using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush
{
    public class UIAnchor3D : MonoBehaviour
    {
        public Vector2 viewport = new Vector2(0.5f, 0.5f);
        public Vector2 offset;
        public float depth;
        public bool tiltTowardCamera = true;

        void LateUpdate()
        {
            var rig = UIRig3D.Instance;
            if (!rig) return;
            transform.position = rig.ViewportToWorld(viewport, offset, depth);
            if (tiltTowardCamera)
            {
                Vector3 toCamera = transform.position - rig.Camera.transform.position;
                transform.rotation = Quaternion.LookRotation(Vector3.Lerp(rig.Camera.transform.forward, toCamera.normalized, 0.5f), rig.Camera.transform.up);
            }
        }

        public static UIAnchor3D Attach(GameObject go, Vector2 viewport, Vector2 offset, float depth = 0f)
        {
            var anchor = go.AddComponent<UIAnchor3D>();
            anchor.viewport = viewport;
            anchor.offset = offset;
            anchor.depth = depth;
            anchor.LateUpdate();
            return anchor;
        }
    }
}
