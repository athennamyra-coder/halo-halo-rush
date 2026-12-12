using UnityEngine;

namespace HaloHaloRush
{
    public class AmbientFollower : MonoBehaviour
    {
        public bool leaves = true;
        public bool pollen = true;
        public Color leafTint = new Color(0.45f, 0.7f, 0.25f);
        public Color pollenTint = new Color(1f, 0.95f, 0.7f);

        Transform target;

        void Start()
        {
            var cam = Camera.main;
            target = cam ? cam.transform : null;
            if (leaves) ParticleFactory.Ambient(transform, true, leafTint);
            if (pollen) ParticleFactory.Ambient(transform, false, pollenTint);
        }

        void LateUpdate()
        {
            if (!target) return;
            Vector3 forward = target.forward;
            forward.y = 0f;
            transform.position = target.position + forward.normalized * 6f;
            transform.rotation = Quaternion.LookRotation(forward.sqrMagnitude > 0.001f ? forward : Vector3.forward);
        }
    }
}
