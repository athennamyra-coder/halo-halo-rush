using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Rigidbody))]
    public class TrafficVehicle : MonoBehaviour
    {
        public TrackPath path;
        public float distance;
        public int direction = 1;
        public float lane = 2.2f;
        public float speed = 5f;
        public float acceleration = 3f;
        public float stopTime = 2.5f;
        public List<float> stopPoints = new List<float>();
        public float stopRadius = 1.5f;
        public float lookAhead = 7f;
        public float kartBrakeDistance = 6f;
        public float startDelay;
        public Transform departFrom;
        public float departTime = 3f;
        public Transform wheelsRoot;
        public float wheelRadius = 0.3f;

        static readonly List<TrafficVehicle> all = new List<TrafficVehicle>();

        Rigidbody body;
        float currentSpeed;
        float stopTimer;
        float lastStop = -999f;
        float departProgress = -1f;
        Vector3 departStart;
        Quaternion departRotation;
        float bob;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void OnEnable()
        {
            if (!all.Contains(this)) all.Add(this);
        }

        void OnDisable()
        {
            all.Remove(this);
        }

        bool BlockedByTraffic()
        {
            foreach (var other in all)
            {
                if (other == this || !other) continue;
                Vector3 to = other.transform.position - transform.position;
                to.y = 0f;
                float ahead = Vector3.Dot(to, transform.forward);
                float side = Mathf.Abs(Vector3.Dot(to, transform.right));
                if (ahead > 0f && ahead < lookAhead && side < 1.6f) return true;
            }
            return false;
        }

        void Start()
        {
            if (departFrom)
            {
                departStart = departFrom.position;
                departRotation = departFrom.rotation;
                transform.SetPositionAndRotation(departStart, departRotation);
            }
            else if (path)
            {
                Place(distance);
            }
        }

        Vector3 LanePoint(float d, out Vector3 heading)
        {
            Vector3 p = path.Sample(Wrap(d), out Vector3 forward);
            Vector3 flat = new Vector3(forward.x, 0f, forward.z).normalized;
            heading = direction >= 0 ? flat : -flat;
            Vector3 right = Vector3.Cross(Vector3.up, heading).normalized;
            return p + right * lane;
        }

        float Wrap(float d)
        {
            float length = path.Length;
            if (length <= 0f) return 0f;
            if (!path.closed) return Mathf.Clamp(d, 0f, length);
            d %= length;
            return d < 0f ? d + length : d;
        }

        void Place(float d)
        {
            Vector3 p = LanePoint(d, out Vector3 heading);
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(heading, Vector3.up));
        }

        bool BlockedByKart()
        {
            var manager = LevelManager.Instance;
            if (!manager || !manager.Kart) return false;
            Vector3 toKart = manager.Kart.transform.position - transform.position;
            toKart.y = 0f;
            float ahead = Vector3.Dot(toKart, transform.forward);
            float side = Mathf.Abs(Vector3.Dot(toKart, transform.right));
            return ahead > 0f && ahead < kartBrakeDistance && side < 1.8f;
        }

        bool AtStop()
        {
            if (Time.time - lastStop < stopTime + 4f) return false;
            float length = path.Length;
            foreach (var s in stopPoints)
            {
                float delta = Mathf.Abs(Mathf.DeltaAngle(distance / length * 360f, s / length * 360f)) / 360f * length;
                if (delta < stopRadius) return true;
            }
            return false;
        }

        void FixedUpdate()
        {
            if (!path) return;
            float dt = Time.fixedDeltaTime;
            var manager = LevelManager.Instance;
            bool racing = !manager || (manager.State == RaceState.Racing && !manager.Talking);
            if (!racing)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * 2f * dt);
            }
            else if (startDelay > 0f)
            {
                startDelay -= dt;
                return;
            }

            if (departProgress < 0f && departFrom)
            {
                if (!racing) return;
                departProgress = 0f;
            }
            if (departProgress >= 0f && departProgress < 1f)
            {
                departProgress = Mathf.Min(1f, departProgress + dt / departTime);
                Vector3 target = LanePoint(distance, out Vector3 heading);
                float k = Mathf.SmoothStep(0f, 1f, departProgress);
                Vector3 control = departStart + departRotation * Vector3.forward * 4f;
                Vector3 a = Vector3.Lerp(departStart, control, k);
                Vector3 b = Vector3.Lerp(control, target, k);
                Vector3 next = Vector3.Lerp(a, b, k);
                Vector3 move = next - body.position;
                body.MovePosition(next);
                if (move.sqrMagnitude > 0.0001f) body.MoveRotation(Quaternion.LookRotation(new Vector3(move.x, 0f, move.z).normalized, Vector3.up));
                if (departProgress >= 1f) currentSpeed = speed * 0.5f;
                return;
            }

            if (stopTimer > 0f)
            {
                stopTimer -= dt;
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * 3f * dt);
            }
            else if (racing)
            {
                if (AtStop())
                {
                    stopTimer = stopTime;
                    lastStop = Time.time;
                }
                float want = BlockedByKart() || BlockedByTraffic() ? 0f : speed;
                currentSpeed = Mathf.MoveTowards(currentSpeed, want, acceleration * dt * (want < currentSpeed ? 2.5f : 1f));
            }
            distance = Wrap(distance + currentSpeed * dt * direction);
            Vector3 point = LanePoint(distance, out Vector3 dir);
            Vector3 aim = LanePoint(distance + lookAhead * 0.3f * direction, out _);
            Vector3 look = aim - point;
            look.y = 0f;
            bob += currentSpeed * dt * 2f;
            point.y += Mathf.Abs(Mathf.Sin(bob)) * 0.015f * Mathf.Clamp01(currentSpeed);
            body.MovePosition(point);
            if (look.sqrMagnitude > 0.001f) body.MoveRotation(Quaternion.Slerp(body.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), 8f * dt));
            if (wheelsRoot)
                foreach (Transform wheel in wheelsRoot) wheel.Rotate(Vector3.right, currentSpeed * dt / Mathf.Max(0.05f, wheelRadius) * Mathf.Rad2Deg, Space.Self);
        }
    }
}
