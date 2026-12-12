using UnityEngine;

namespace HaloHaloRush
{
    public class WanderingAnimal : MonoBehaviour
    {
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 1.2f;
        public float pauseMin = 1.5f;
        public float pauseMax = 4f;
        public float hopHeight = 0.06f;
        public float hopRate = 9f;
        public float turnSpeed = 240f;
        public Transform visual;
        public LayerMask groundLayers = 1 << 9 | 1 << 11;

        bool towardB = true;
        float pause;
        float phase;
        Vector3 visualRest;

        void Start()
        {
            pause = Random.Range(0f, pauseMax);
            phase = Random.value * 10f;
            if (visual) visualRest = visual.localPosition;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 target = towardB ? pointB : pointA;
            Vector3 flat = target - transform.position;
            flat.y = 0f;

            if (pause > 0f)
            {
                pause -= dt;
                if (visual) visual.localPosition = Vector3.Lerp(visual.localPosition, visualRest, dt * 8f);
                return;
            }

            if (flat.magnitude < 0.15f)
            {
                towardB = !towardB;
                pause = Random.Range(pauseMin, pauseMax);
                return;
            }

            Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * dt);
            Vector3 next = transform.position + flat.normalized * Mathf.Min(speed * dt, flat.magnitude);
            if (Physics.Raycast(next + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, groundLayers, QueryTriggerInteraction.Ignore)) next.y = hit.point.y;
            transform.position = next;

            if (visual && hopHeight > 0f)
            {
                phase += dt * hopRate;
                visual.localPosition = visualRest + Vector3.up * Mathf.Abs(Mathf.Sin(phase)) * hopHeight;
            }
        }
    }
}
