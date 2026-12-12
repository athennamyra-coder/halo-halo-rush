using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    public static class TrackTracer
    {
        const float Step = 1.5f;
        const float MaxHalfWidth = 7f;

        static Transform root;

        static bool Surface(Vector3 p, float referenceY, out Vector3 hitPoint)
        {
            hitPoint = p;
            var hits = Physics.RaycastAll(new Vector3(p.x, referenceY + 3f, p.z), Vector3.down, 7f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            foreach (var hit in hits)
            {
                if (!hit.collider.transform.IsChildOf(root)) continue;
                if (hit.normal.y < 0.5f) continue;
                float d = Mathf.Abs(hit.point.y - referenceY);
                if (d < best)
                {
                    best = d;
                    hitPoint = hit.point;
                    found = true;
                }
            }
            return found;
        }

        static float Edge(Vector3 surface, Vector3 side)
        {
            float last = 0f;
            float y = surface.y;
            for (float o = 0.5f; o <= MaxHalfWidth; o += 0.5f)
            {
                if (!Surface(surface + side * o, y, out Vector3 q) || Mathf.Abs(q.y - y) > 0.45f) break;
                y = q.y;
                last = o;
            }
            return last;
        }

        public static List<Vector3> Trace(Transform trackRoot, out float halfWidth)
        {
            root = trackRoot;
            halfWidth = 4.5f;
            Physics.SyncTransforms();
            Transform straight = null;
            foreach (Transform child in trackRoot)
            {
                if (child.name.StartsWith("ModularTrackStraight") && child.GetComponent<MeshRenderer>())
                {
                    straight = child;
                    break;
                }
            }
            var points = new List<Vector3>();
            if (!straight) return points;
            var bounds = straight.GetComponent<MeshRenderer>().bounds;
            Vector3 dir = straight.forward;
            dir.y = 0f;
            dir.Normalize();
            if (!Surface(bounds.center, bounds.min.y + 0.3f, out Vector3 start)) return points;

            Vector3 pos = start;
            points.Add(pos);
            float travelled = 0f;
            var widths = new List<float>();
            for (int i = 0; i < 4000; i++)
            {
                if (!Surface(pos + dir * Step, pos.y, out Vector3 s)) break;
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                float r = Edge(s, right);
                float l = Edge(s, -right);
                Vector3 c = s;
                if (r + l < 11.5f)
                {
                    c = s + right * ((r - l) * 0.5f);
                    widths.Add((r + l) * 0.5f);
                }
                if (Surface(c, s.y, out Vector3 centered)) c = centered;
                Vector3 nd = c - pos;
                nd.y = 0f;
                if (nd.sqrMagnitude > 0.01f) dir = Vector3.Slerp(dir, nd.normalized, 0.5f).normalized;
                travelled += Vector3.Distance(pos, c);
                pos = c;
                points.Add(pos);
                if (travelled > 40f && Vector3.Distance(pos, start) < Step * 1.5f) break;
            }
            if (widths.Count > 0)
            {
                widths.Sort();
                halfWidth = widths[widths.Count / 2];
            }
            return Smooth(points);
        }

        static List<Vector3> Smooth(List<Vector3> points)
        {
            if (points.Count < 5) return points;
            var result = new List<Vector3>(points.Count);
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 sum = Vector3.zero;
                for (int k = -2; k <= 2; k++) sum += points[(i + k + n) % n];
                Vector3 averaged = sum / 5f;
                averaged.y = points[i].y;
                result.Add(averaged);
            }
            return result;
        }
    }
}
