using UnityEngine;

namespace HaloHaloRush
{
    public class FollowCameraCollision : MonoBehaviour
    {
        public const string EnvironmentLayerName = "Environment";
        public const string GroundLayerName = "Ground";

        public float radius = 0.3f;
        public float padding = 0.12f;
        public float minDistance = 0.3f;
        public float easeOutSpeed = 4f;
        public LayerMask collisionLayers;

        float currentDistance = -1f;

        void Awake()
        {
            if (collisionLayers.value == 0) collisionLayers = DefaultMask();
        }

        public static LayerMask DefaultMask()
        {
            int mask = 1 << 0;
            int environment = LayerMask.NameToLayer(EnvironmentLayerName);
            int ground = LayerMask.NameToLayer(GroundLayerName);
            if (environment >= 0) mask |= 1 << environment;
            if (ground >= 0) mask |= 1 << ground;
            return mask;
        }

        public float Resolve(Vector3 pivot, Vector3 direction, float desiredDistance, float dt)
        {
            float allowed = desiredDistance;
            if (Physics.SphereCast(pivot, radius, direction, out RaycastHit hit, desiredDistance, collisionLayers, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(minDistance, hit.distance - padding);
            else if (Physics.CheckSphere(pivot, radius, collisionLayers, QueryTriggerInteraction.Ignore))
                allowed = minDistance;
            if (allowed > minDistance && Physics.Linecast(pivot, pivot + direction * allowed, out RaycastHit line, collisionLayers, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(minDistance, line.distance - padding);
            if (currentDistance < 0f || allowed < currentDistance) currentDistance = allowed;
            else currentDistance = Mathf.MoveTowards(currentDistance, allowed, easeOutSpeed * dt);
            return currentDistance;
        }

        public void Snap(float distance)
        {
            currentDistance = distance;
        }
    }
}
