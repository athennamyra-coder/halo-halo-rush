using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(HubPlayer))]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerStuckFix : MonoBehaviour
    {
        public const float StepOffset = 0.35f;
        public const float SlopeLimit = 45f;
        public const float SkinWidth = 0.08f;

        public float stuckTime = 1f;
        public float nudgeDistance = 0.5f;
        public float minSpeed = 0.15f;
        public float roadSearchRadius = 20f;
        public string roadPrefix = "SM_Env_Road";

        HubPlayer player;
        CharacterController controller;
        Vector3 lastPosition;
        Vector3 lastFreePosition;
        float stuckTimer;
        float freeTimer;
        int recentNudges;
        float nudgeWindow;

        void Awake()
        {
            player = GetComponent<HubPlayer>();
            controller = GetComponent<CharacterController>();
            controller.stepOffset = StepOffset;
            controller.slopeLimit = SlopeLimit;
            controller.skinWidth = SkinWidth;
            controller.minMoveDistance = 0f;
            lastPosition = transform.position;
            lastFreePosition = transform.position;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float speed = delta.magnitude / dt;
            nudgeWindow -= dt;
            if (nudgeWindow <= 0f) recentNudges = 0;

            if (HubPlayer.Locked || player.Climbing)
            {
                stuckTimer = 0f;
                return;
            }

            if (player.Grounded && speed > 1f)
            {
                freeTimer += dt;
                if (freeTimer > 0.4f)
                {
                    freeTimer = 0f;
                    lastFreePosition = transform.position;
                }
            }

            bool pushing = player.WishDirection.sqrMagnitude > 0.2f;
            if (pushing && speed < minSpeed) stuckTimer += dt;
            else stuckTimer = 0f;
            if (stuckTimer < stuckTime) return;
            stuckTimer = 0f;
            Nudge();
        }

        void Nudge()
        {
            Vector3 wish = player.WishDirection;
            wish.y = 0f;
            Vector3 toFree = lastFreePosition - transform.position;
            toFree.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, wish.sqrMagnitude > 0.01f ? wish.normalized : transform.forward);
            Vector3[] candidates = { DirectionToRoad(), toFree, -wish, side, -side, wish };
            foreach (var candidate in candidates)
            {
                Vector3 direction = candidate;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.01f) continue;
                direction.Normalize();
                Vector3 before = transform.position;
                controller.Move(Vector3.up * 0.12f);
                controller.Move(direction * nudgeDistance);
                controller.Move(Vector3.down * 0.3f);
                Vector3 moved = transform.position - before;
                moved.y = 0f;
                if (moved.magnitude >= nudgeDistance * 0.5f) break;
            }
            recentNudges++;
            nudgeWindow = 6f;
            if (recentNudges >= 3 && HubManager.Instance)
            {
                recentNudges = 0;
                HubManager.Instance.StuckHint();
            }
        }

        Vector3 DirectionToRoad()
        {
            Vector3 origin = transform.position;
            for (int ring = 1; ring <= 6; ring++)
            {
                float radius = ring * 2f;
                if (radius > roadSearchRadius) break;
                float best = float.MaxValue;
                Vector3 bestDir = Vector3.zero;
                for (int i = 0; i < 16; i++)
                {
                    float angle = i / 16f * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 probe = origin + dir * radius + Vector3.up * 4f;
                    if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!hit.collider.name.StartsWith(roadPrefix)) continue;
                    float score = Vector3.Angle(dir, -player.WishDirection);
                    if (score < best)
                    {
                        best = score;
                        bestDir = dir;
                    }
                }
                if (best < float.MaxValue) return bestDir;
            }
            return Vector3.zero;
        }
    }
}
