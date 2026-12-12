using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class TrackPath : MonoBehaviour
    {
        public List<Vector3> points = new List<Vector3>();
        public float roadHalfWidth = 4.5f;
        public bool closed = true;

        [SerializeField] List<float> distances = new List<float>();

        public float Length => distances.Count > 0 ? distances[distances.Count - 1] : 0f;

        public void Rebuild()
        {
            distances.Clear();
            float total = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) total += Vector3.Distance(points[i - 1], points[i]);
                distances.Add(total);
            }
            if (closed && points.Count > 1)
            {
                total += Vector3.Distance(points[points.Count - 1], points[0]);
                distances.Add(total);
            }
        }

        Vector3 PointAt(int index) => points[index % points.Count];

        public Vector3 Sample(float distance, out Vector3 forward)
        {
            forward = Vector3.forward;
            if (points.Count < 2) return points.Count == 1 ? points[0] : transform.position;
            if (distances.Count == 0) Rebuild();
            float length = Length;
            distance = closed ? Mathf.Repeat(distance, length) : Mathf.Clamp(distance, 0f, length);
            int low = 0;
            int high = distances.Count - 1;
            while (low < high - 1)
            {
                int mid = (low + high) / 2;
                if (distances[mid] <= distance) low = mid;
                else high = mid;
            }
            Vector3 a = PointAt(low);
            Vector3 b = PointAt(low + 1);
            float span = Mathf.Max(0.0001f, distances[low + 1] - distances[low]);
            float t = (distance - distances[low]) / span;
            forward = (b - a).normalized;
            return Vector3.Lerp(a, b, t);
        }

        public Vector3 Right(Vector3 forward)
        {
            Vector3 flat = new Vector3(forward.x, 0f, forward.z);
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            return Vector3.Cross(Vector3.up, flat.normalized);
        }

        public float ClosestDistance(Vector3 position, out Vector3 closest)
        {
            closest = position;
            if (points.Count < 2) return 0f;
            if (distances.Count == 0) Rebuild();
            float best = float.MaxValue;
            float bestDistance = 0f;
            int segments = closed ? points.Count : points.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = PointAt(i);
                Vector3 b = PointAt(i + 1);
                Vector3 ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(position - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                Vector3 p = a + ab * t;
                float d = (position - p).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    closest = p;
                    bestDistance = distances[i] + ab.magnitude * t;
                }
            }
            return bestDistance;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            for (int i = 0; i + 1 < points.Count; i++) Gizmos.DrawLine(points[i] + Vector3.up * 0.3f, points[i + 1] + Vector3.up * 0.3f);
        }
    }
}
