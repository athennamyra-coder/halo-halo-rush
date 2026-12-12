using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    // Two-lane layout for coins and barriers (Lane 1 = left, Lane 2 = right of the driving direction).
    // Barriers alternate lanes, coins sit in the free lane and lead the player around each barrier.
    // Also makes coins and ingredient pickups bigger and easier to see.
    public static partial class HaloHaloBuilder
    {
        public const float CoinVisualScale = 1.75f;
        public const float CoinSpinHeight = 1.15f;
        public const float PickupModelScale = 1.75f;
        public const float PickupColliderScale = 1.5f;
        const float PickupRaise = 0.25f;

        const float LaneCoinRadius = 0.55f;
        const float LaneCoinSpacing = 3.5f;
        const float LaneLeadLength = 14f;
        const float LaneFreeUntil = 5f;
        const float LaneBlockedFrom = 16f;

        class LaneBarrier
        {
            public Transform t;
            public string label;
            public float d, lat, he, hl, pivotLat, yOffset;
            public int lane;
            public float newD, newLat;
        }

        class LaneCoin
        {
            public Transform t;
            public int value;
            public float d, lat, yOffset;
        }

        [MenuItem("Halo-Halo Rush/Coins & Barriers/Fix Lanes + Bigger Coins (All Levels)", priority = 40)]
        public static void FixCoinBarrierLanesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(FixCoinBarrierLanesAllLevels());
        }

        [MenuItem("Halo-Halo Rush/Coins & Barriers/Check Lanes (All Levels)", priority = 41)]
        public static void CheckCoinBarrierLanesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var sb = new StringBuilder();
            foreach (var level in LevelCatalog.Levels)
            {
                EditorSceneManager.OpenScene(ScenesDir + "/" + level.SceneName + ".unity");
                sb.AppendLine("Level " + level.Number + ": " + CheckLaneLayout());
            }
            Debug.Log(sb.ToString());
        }

        public static string FixCoinBarrierLanesAllLevels()
        {
            var sb = new StringBuilder();
            sb.AppendLine(UpgradeCoinPrefabs());
            foreach (var level in LevelCatalog.Levels)
            {
                var scene = EditorSceneManager.OpenScene(ScenesDir + "/" + level.SceneName + ".unity");
                sb.AppendLine("=== Level " + level.Number + " (" + level.SceneName + ")");
                sb.AppendLine(ApplyLaneLayout());
                sb.AppendLine(UpgradePickupsInScene());
                sb.AppendLine("Check: " + CheckLaneLayout());
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return sb.ToString();
        }

        // ---------- visibility ----------

        public static string UpgradeCoinPrefabs()
        {
            var sb = new StringBuilder("Coin prefabs: ");
            var gold = M("M_PisoGold");
            if (gold)
            {
                gold.SetColor("_BaseColor", new Color(1f, 0.8f, 0.16f));
                gold.SetColor("_EmissionColor", new Color(0.9f, 0.62f, 0.1f));
                gold.SetKeyword(new UnityEngine.Rendering.LocalKeyword(gold.shader, "_EMISSION"), true);
                gold.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(gold);
            }
            var dark = M("M_PisoGoldDark");
            if (dark)
            {
                dark.SetColor("_EmissionColor", new Color(0.45f, 0.28f, 0.05f));
                dark.SetKeyword(new UnityEngine.Rendering.LocalKeyword(dark.shader, "_EMISSION"), true);
                dark.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(dark);
            }
            foreach (var path in new[] { Coin1Prefab, Coin5Prefab })
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    UpgradeCoinRoot(root, sb);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        static void UpgradeCoinRoot(GameObject root, StringBuilder sb)
        {
            var spin = root.transform.Find("Spin");
            var trigger = root.GetComponent<SphereCollider>();
            if (spin && spin.localScale.x < 1.5f)
            {
                spin.localScale = Vector3.one * CoinVisualScale;
                spin.localPosition = Vector3.up * CoinSpinHeight;
                if (trigger)
                {
                    trigger.radius *= CoinVisualScale;
                    trigger.center = Vector3.up * CoinSpinHeight;
                }
                sb.Append(root.name + " x" + CoinVisualScale + " (collider r=" + (trigger ? trigger.radius.ToString("F2") : "-") + ") ");
            }
            if (!root.transform.Find("Sparkle"))
            {
                var sparkle = ParticleFactory.IdleSparkle(root.transform, new Color(1f, 0.86f, 0.25f));
                sparkle.transform.localPosition = Vector3.up * CoinSpinHeight;
                var shape = sparkle.shape;
                shape.radius = 0.55f;
                sb.Append("+sparkle ");
            }
        }

        static string UpgradePickupsInScene()
        {
            int changed = 0, total = 0;
            foreach (var p in Object.FindObjectsByType<IngredientPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                total++;
                var col = p.GetComponent<SphereCollider>();
                if (!col || col.radius > 1.9f) continue;
                col.radius *= PickupColliderScale;
                col.center += Vector3.up * PickupRaise;
                if (p.model)
                {
                    p.model.localScale *= PickupModelScale;
                    p.model.localPosition += Vector3.up * PickupRaise;
                }
                foreach (Transform child in p.transform)
                {
                    if (child == p.model) continue;
                    var ps = child.GetComponent<ParticleSystem>();
                    if (ps)
                    {
                        var shape = ps.shape;
                        shape.radius *= PickupColliderScale;
                    }
                    if (ps || child.GetComponent<Light>()) child.localPosition += Vector3.up * PickupRaise;
                }
                EditorUtility.SetDirty(p);
                changed++;
            }
            return "Pickups: " + changed + "/" + total + " scaled (model x" + PickupModelScale + ", collect radius x" + PickupColliderScale + ")";
        }

        // ---------- lane layout ----------

        static TrackPath MainTrackPath()
        {
            var paths = Object.FindObjectsByType<TrackPath>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            return paths.FirstOrDefault(p => p.name == "TrackPath") ?? paths.FirstOrDefault();
        }

        static void LaneFrame(TrackPath path, Vector3 position, out float d, out float lat, out float pathY, out Vector3 right, out Vector3 forward)
        {
            d = path.ClosestDistance(position, out Vector3 near);
            path.Sample(d, out forward);
            right = path.Right(forward);
            lat = Vector3.Dot(position - near, right);
            pathY = near.y;
        }

        static Bounds VisualBounds(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.one);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        // Footprint measured along the road's own axes from each mesh's local box (tight for rotated objects).
        static void OrientedExtents(Transform t, Vector3 origin, Vector3 right, Vector3 forward, out Vector3 center, out float halfAcross, out float halfAlong)
        {
            float rMin = float.MaxValue, rMax = float.MinValue, fMin = float.MaxValue, fMax = float.MinValue;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var lb = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 w = r.transform.TransformPoint(corner) - origin;
                    float a = Vector3.Dot(w, right), b = Vector3.Dot(w, forward);
                    rMin = Mathf.Min(rMin, a); rMax = Mathf.Max(rMax, a);
                    fMin = Mathf.Min(fMin, b); fMax = Mathf.Max(fMax, b);
                }
            }
            if (rMin == float.MaxValue)
            {
                center = origin;
                halfAcross = halfAlong = 0.5f;
                return;
            }
            center = origin + right * (rMin + rMax) * 0.5f + forward * (fMin + fMax) * 0.5f;
            halfAcross = (rMax - rMin) * 0.5f;
            halfAlong = (fMax - fMin) * 0.5f;
        }

        static bool IsCrosser(WanderingAnimal w, TrackPath path, float halfWidth)
        {
            LaneFrame(path, w.pointA, out _, out float la, out _, out _, out _);
            LaneFrame(path, w.pointB, out _, out float lb, out _, out _, out _);
            return Mathf.Abs(la - lb) > halfWidth;
        }

        static List<LaneBarrier> CollectBarriers(TrackPath path, float halfWidth, List<float> crossers)
        {
            var list = new List<LaneBarrier>();
            var seen = new HashSet<Transform>();
            var candidates = new List<Component>();
            candidates.AddRange(Object.FindObjectsByType<FiestaObstacle>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            candidates.AddRange(Object.FindObjectsByType<FishingNetSlow>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            candidates.AddRange(Object.FindObjectsByType<ScatterCrate>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            foreach (var c in candidates)
            {
                var t = c.transform;
                if (!seen.Add(t)) continue;
                if (t.GetComponent<TrafficVehicle>() || t.GetComponent<PushCartCrosser>()) continue;
                if (t.GetComponentsInParent<Transform>(true).Any(p => p.name == "ShoreShortcut" || p.name == "Level5_RouteLock")) continue; // off the 2-lane road
                var walker = t.GetComponent<WanderingAnimal>();
                if (walker && IsCrosser(walker, path, halfWidth))
                {
                    LaneFrame(path, t.position, out float cd, out _, out _, out _, out _);
                    crossers.Add(cd);
                    continue;
                }
                var bounds = VisualBounds(t);
                LaneFrame(path, bounds.center, out _, out _, out _, out Vector3 right, out Vector3 forward);
                OrientedExtents(t, bounds.center, right, forward, out Vector3 center, out float he, out float hl);
                LaneFrame(path, center, out float d, out float lat, out _, out _, out _);
                if (Mathf.Abs(lat) - he > halfWidth - 0.3f) continue; // off the road (beach shortcut, market alleys)
                LaneFrame(path, t.position, out _, out float pivotLat, out float pathY, out _, out _);
                list.Add(new LaneBarrier
                {
                    t = t,
                    label = t.name.Replace("Obstacle_", ""),
                    d = d,
                    lat = lat,
                    he = he,
                    hl = hl,
                    pivotLat = pivotLat - lat,
                    yOffset = t.position.y - pathY
                });
            }
            foreach (var k in Object.FindObjectsByType<PushCartCrosser>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                LaneFrame(path, (k.sideA + k.sideB) * 0.5f, out float cd, out _, out _, out _, out _);
                crossers.Add(cd);
            }
            return list;
        }

        static float PathD(TrackPath path, Component c)
        {
            return c ? path.ClosestDistance(c.transform.position, out _) : -1f;
        }

        public static string ApplyLaneLayout()
        {
            var path = MainTrackPath();
            if (!path) return "no TrackPath";
            float L = path.Length;
            bool loop = path.closed;
            float halfWidth = path.roadHalfWidth;
            float laneCenter = halfWidth * 0.5f;
            var sb = new StringBuilder();

            // ---- playable range (unwrapped distance) ----
            var kart = Object.FindFirstObjectByType<KartGame.KartSystems.ArcadeKart>(FindObjectsInactive.Include);
            var finish = Object.FindFirstObjectByType<FinishLine>(FindObjectsInactive.Include);
            var tunnel = Object.FindFirstObjectByType<TurnaroundTunnel>(FindObjectsInactive.Include);
            float kartD = PathD(path, kart);
            float finishD = finish ? PathD(path, finish) : kartD;
            float cut = loop ? finishD : 0f;
            System.Func<float, float> U = d => loop ? (d < cut ? d + L : d) : d;
            float lo, hi, coinLo, coinHi;
            if (loop)
            {
                lo = cut + 25f;
                hi = cut + L - 15f;
                coinLo = cut + 12f;
                coinHi = cut + L - 6f;
            }
            else if (tunnel)
            {
                lo = Mathf.Max(kartD, finishD) + 20f;
                hi = PathD(path, tunnel) - 25f;
                coinLo = Mathf.Max(kartD, finishD) + 8f;
                coinHi = (tunnel.exitPoint ? PathD(path, tunnel.exitPoint) : PathD(path, tunnel)) - 8f;
            }
            else
            {
                lo = kartD + 20f;
                hi = finishD - 15f;
                coinLo = kartD + 10f;
                coinHi = finishD - 6f;
            }

            // ---- barriers ----
            var crossers = new List<float>();
            var barriers = CollectBarriers(path, halfWidth, crossers);
            foreach (var b in barriers) b.d = U(b.d);
            barriers = barriers.OrderBy(b => b.d).ToList();
            int n = barriers.Count;
            if (n == 0) return "no barriers on the road";
            lo = Mathf.Max(lo, barriers.Min(b => b.d) - 15f);
            hi = Mathf.Min(hi, barriers.Max(b => b.d) + 15f);

            // alternate lanes, starting with the lane that needs the fewest side swaps
            int flipsIfLeftFirst = 0;
            for (int k = 0; k < n; k++)
            {
                int want = k % 2 == 0 ? -1 : 1;
                if (Mathf.Abs(barriers[k].lat) > 0.3f && Mathf.Sign(barriers[k].lat) != want) flipsIfLeftFirst++;
            }
            int first = flipsIfLeftFirst <= n - flipsIfLeftFirst ? -1 : 1;
            for (int k = 0; k < n; k++) barriers[k].lane = k % 2 == 0 ? first : -first;

            // forbidden stretches: boost pads, crossing animals / push carts, ingredient pickups in the same lane
            var boosts = Object.FindObjectsByType<BoostPadFeedback>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(b => U(PathD(path, b))).ToList();
            var pickups = new List<(float d, float lat)>();
            foreach (var p in Object.FindObjectsByType<IngredientPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                LaneFrame(path, p.transform.position, out float pd, out float plat, out _, out _, out _);
                if (Mathf.Abs(plat) <= halfWidth + 0.5f) pickups.Add((U(pd), plat));
            }
            System.Func<LaneBarrier, float, float> blockedUntil = (b, x) =>
            {
                float end = -1f;
                foreach (var bd in boosts) if (Mathf.Abs(x - bd) < 7f + b.hl) end = Mathf.Max(end, bd + 7f + b.hl);
                foreach (var cd in crossers.Select(U)) if (Mathf.Abs(x - cd) < 6f + b.hl) end = Mathf.Max(end, cd + 6f + b.hl);
                foreach (var p in pickups)
                {
                    bool sameLane = p.lat * b.lane > -0.6f;
                    if (sameLane && Mathf.Abs(x - p.d) < 5f + b.hl) end = Mathf.Max(end, p.d + 5f + b.hl);
                }
                return end;
            };
            System.Func<LaneBarrier, float, float> blockedFrom = (b, x) =>
            {
                float start = float.MaxValue;
                foreach (var bd in boosts) if (Mathf.Abs(x - bd) < 7f + b.hl) start = Mathf.Min(start, bd - 7f - b.hl);
                foreach (var cd in crossers.Select(U)) if (Mathf.Abs(x - cd) < 6f + b.hl) start = Mathf.Min(start, cd - 6f - b.hl);
                foreach (var p in pickups)
                {
                    bool sameLane = p.lat * b.lane > -0.6f;
                    if (sameLane && Mathf.Abs(x - p.d) < 5f + b.hl) start = Mathf.Min(start, p.d - 5f - b.hl);
                }
                return start == float.MaxValue ? -1f : start;
            };

            float gap = Mathf.Min(30f, (hi - lo) / Mathf.Max(1, n - 1) * 0.9f);
            float[] x = new float[n];
            for (int attempt = 0; attempt < 12; attempt++)
            {
                for (int k = 0; k < n; k++)
                {
                    float v = barriers[k].d;
                    if (k > 0) v = Mathf.Max(v, x[k - 1] + gap);
                    v = Mathf.Max(v, lo);
                    for (int i = 0; i < 6; i++)
                    {
                        float end = blockedUntil(barriers[k], v);
                        if (end < 0f) break;
                        v = end + 0.1f;
                    }
                    x[k] = v;
                }
                if (x[n - 1] > hi)
                {
                    x[n - 1] = Mathf.Min(x[n - 1], hi);
                    for (int k = n - 1; k >= 0; k--)
                    {
                        float v = x[k];
                        if (k < n - 1) v = Mathf.Min(v, x[k + 1] - gap);
                        v = Mathf.Min(v, hi);
                        for (int i = 0; i < 6; i++)
                        {
                            float start = blockedFrom(barriers[k], v);
                            if (start < 0f) break;
                            v = start - 0.1f;
                        }
                        x[k] = v;
                    }
                }
                bool ok = x[0] >= lo - 0.01f && x[n - 1] <= hi + 0.01f;
                for (int k = 1; k < n && ok; k++) if (x[k] - x[k - 1] < gap - 0.01f) ok = false;
                for (int k = 0; k < n && ok; k++) if (blockedUntil(barriers[k], x[k]) >= 0f) ok = false;
                if (ok) break;
                gap *= 0.92f;
            }

            sb.AppendLine("Barriers: " + n + " on the road, min gap " + gap.ToString("F0") + " m, lane centres +/-" + laneCenter.ToString("F2") + " m");
            for (int k = 0; k < n; k++)
            {
                var b = barriers[k];
                b.newD = x[k];
                float minLat = b.he + 0.35f;
                float maxLat = Mathf.Max(minLat, halfWidth - 0.2f);
                b.newLat = b.lane * Mathf.Clamp(Mathf.Abs(b.lat), minLat, maxLat);
                MoveBarrier(path, b);
                sb.AppendLine("  " + b.label + ": d " + Wrap(b.d, L, loop).ToString("F0") + " -> " + Wrap(b.newD, L, loop).ToString("F0") + ", lat " + b.lat.ToString("F1") + " -> " + b.newLat.ToString("F1") + " (Lane " + (b.lane < 0 ? 1 : 2) + ")");
            }

            // ---- coins ----
            var allCoins = Object.FindObjectsByType<CoinCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var forward = new List<LaneCoin>();
            var reverse = new List<LaneCoin>();
            int offRoad = 0;
            foreach (var c in allCoins)
            {
                LaneFrame(path, c.transform.position, out float cd, out float clat, out float cy, out _, out _);
                if (Mathf.Abs(clat) > halfWidth + 0.5f)
                {
                    offRoad++;
                    continue;
                }
                var lc = new LaneCoin { t = c.transform, value = c.value, d = U(cd), lat = clat, yOffset = c.transform.position.y - cy };
                bool isReturn = c.transform.parent && c.transform.parent.name == "ReturnCoins";
                (isReturn ? reverse : forward).Add(lc);
            }
            sb.AppendLine("Coins: " + forward.Count + " on-road" + (reverse.Count > 0 ? " + " + reverse.Count + " return-trip" : "") + ", " + offRoad + " off-road (left in place)");
            sb.AppendLine("  " + LayCoins(path, barriers, forward, 1, coinLo, coinHi, laneCenter, L, loop));
            if (reverse.Count > 0) sb.AppendLine("  return: " + LayCoins(path, barriers, reverse, -1, coinLo, coinHi, laneCenter, L, loop));
            Physics.SyncTransforms();
            return sb.ToString();
        }

        static float Wrap(float d, float L, bool loop) => loop ? Mathf.Repeat(d, L) : d;

        static void MoveBarrier(TrackPath path, LaneBarrier b)
        {
            var t = b.t;
            LaneFrame(path, t.position, out _, out _, out _, out _, out Vector3 oldForward);
            Vector3 p = path.Sample(b.newD, out Vector3 f);
            Vector3 right = path.Right(f);
            Vector3 oldPos = t.position;
            float yaw = Vector3.SignedAngle(Flat(oldForward), Flat(f), Vector3.up);
            Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up);
            Vector3 newPos = p + right * (b.newLat + b.pivotLat) + Vector3.up * b.yOffset;
            Undo.RecordObject(t, "Lane layout");
            t.SetPositionAndRotation(newPos, turn * t.rotation);
            var walker = t.GetComponent<WanderingAnimal>();
            if (walker)
            {
                Undo.RecordObject(walker, "Lane layout");
                walker.pointA = newPos + turn * (walker.pointA - oldPos);
                walker.pointB = newPos + turn * (walker.pointB - oldPos);
                EditorUtility.SetDirty(walker);
            }
            EditorUtility.SetDirty(t);
        }

        static string LayCoins(TrackPath path, List<LaneBarrier> barriersByD, List<LaneCoin> coins, int dir, float coinLo, float coinHi, float laneCenter, float L, bool loop)
        {
            var order = dir > 0 ? barriersByD : Enumerable.Reverse(barriersByD).ToList();
            int B = order.Count;
            var fives = coins.Where(c => c.value >= 5).OrderBy(c => c.d * dir).ToList();
            var ones = coins.Where(c => c.value < 5).OrderBy(c => c.d * dir).ToList();
            int total = coins.Count;

            // coins per barrier, spread evenly
            int[] count = new int[B];
            for (int i = 0; i < total; i++) count[(int)((i + 0.5f) * B / total) % B]++;
            // room before each barrier (towards where the player comes from)
            float[] room = new float[B];
            for (int k = 0; k < B; k++)
            {
                float prev;
                if (k > 0) prev = order[k - 1].newD + dir * (order[k - 1].hl + 3f);
                else if (loop) prev = order[B - 1].newD - dir * L + dir * (order[B - 1].hl + 3f);
                else prev = dir > 0 ? coinLo : coinHi;
                room[k] = Mathf.Abs(order[k].newD - prev);
            }
            // shift coins away from barriers whose lead-in is too short
            for (int pass = 0; pass < 3; pass++)
                for (int k = 0; k < B; k++)
                {
                    int fit = Mathf.Max(1, Mathf.FloorToInt(room[k] / 2.6f) + 1);
                    while (count[k] > fit)
                    {
                        int best = -1;
                        for (int j = 0; j < B; j++)
                            if (j != k && count[j] < Mathf.FloorToInt(room[j] / 2.6f) + 1 && (best < 0 || count[j] < count[best])) best = j;
                        if (best < 0) break;
                        count[k]--;
                        count[best]++;
                    }
                }

            // which barriers get the 5-piso coins (alongside slot)
            var fiveAt = new HashSet<int>();
            for (int i = 0; i < fives.Count && i < B; i++) fiveAt.Add((int)((i + 0.5f) * B / Mathf.Max(1, fives.Count)) % B);

            int oneIndex = 0, fiveIndex = 0;
            var placed = new StringBuilder();
            for (int k = 0; k < B; k++)
            {
                var b = order[k];
                int m = count[k];
                if (m == 0) continue;
                // evenly spaced line that always reaches back into the blocked lane (~14 m ahead)
                float lead = dir > 0 ? LaneLeadLength : LaneLeadLength - 3f; // return lines stop short of the outbound ones
                float spacing = m > 1 ? Mathf.Max(LaneCoinSpacing, lead / (m - 1)) : LaneCoinSpacing;
                if (m > 1 && (m - 1) * spacing > room[k]) spacing = Mathf.Max(2.2f, room[k] / (m - 1));
                for (int i = 0; i < m; i++)
                {
                    LaneCoin coin = null;
                    if (i == 0 && fiveAt.Contains(k) && fiveIndex < fives.Count) coin = fives[fiveIndex++];
                    if (coin == null && oneIndex < ones.Count) coin = ones[oneIndex++];
                    if (coin == null && fiveIndex < fives.Count) coin = fives[fiveIndex++];
                    if (coin == null) break;
                    // return-trip lines start 3 m further on so they never sit on top of the outbound coins
                    float a = (dir < 0 ? 3f : 0f) + i * spacing;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LaneFreeUntil, LaneBlockedFrom, a));
                    float lat = Mathf.Lerp(-b.lane * laneCenter, b.lane * laneCenter, t);
                    float d = b.newD - dir * a;
                    PlaceLaneCoin(path, coin, Wrap(d, L, loop), lat);
                }
                placed.Append(m + " ");
            }
            int left = (ones.Count - oneIndex) + (fives.Count - fiveIndex);
            return "coins per barrier: " + placed + (left > 0 ? " (" + left + " not placed!)" : "");
        }

        static void PlaceLaneCoin(TrackPath path, LaneCoin coin, float d, float lat)
        {
            Vector3 p = path.Sample(d, out Vector3 f);
            Undo.RecordObject(coin.t, "Lane layout");
            coin.t.position = p + path.Right(f) * lat + Vector3.up * Mathf.Clamp(coin.yOffset, -0.2f, 0.3f);
            EditorUtility.SetDirty(coin.t);
        }

        // ---------- check ----------

        public static string CheckLaneLayout()
        {
            var path = MainTrackPath();
            if (!path) return "no TrackPath";
            float halfWidth = path.roadHalfWidth;
            float L = path.Length;
            Physics.SyncTransforms();
            var crossers = new List<float>();
            var barriers = CollectBarriers(path, halfWidth, crossers);
            var coins = Object.FindObjectsByType<CoinCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int ahead = 0, overlap = 0, close = 0, bothLanes = 0;
            var problems = new StringBuilder();
            System.Func<float, float, float> dd = (a, b) =>
            {
                float v = a - b;
                if (path.closed) v = Mathf.Repeat(v + L * 0.5f, L) - L * 0.5f;
                return v;
            };
            foreach (var c in coins)
            {
                LaneFrame(path, c.transform.position, out float cd, out float clat, out _, out _, out _);
                float r = (c.value >= 5 ? 0.9f : 0.62f) * 0.5f * CoinVisualScale;
                foreach (var b in barriers)
                {
                    float along = Mathf.Abs(dd(cd, b.d));
                    bool sameLane = clat * Mathf.Sign(b.lat) > -0.2f && Mathf.Abs(clat) <= halfWidth + 0.5f;
                    if (sameLane && along < b.hl + 6f)
                    {
                        ahead++;
                        problems.Append(" [coin in " + b.t.name + "'s lane at " + along.ToString("F1") + "m]");
                    }
                    float sideGap = Mathf.Abs(clat - b.lat) - b.he - r;
                    if (along < b.hl + r + 0.3f && sideGap < 0.3f)
                    {
                        overlap++;
                        problems.Append(" [coin touching " + b.t.name + "]");
                    }
                }
                foreach (var o in coins)
                {
                    if (o == c) continue;
                    if (Vector3.Distance(o.transform.position, c.transform.position) < 1.8f) close++;
                }
            }
            for (int i = 0; i < barriers.Count; i++)
                for (int j = i + 1; j < barriers.Count; j++)
                    if (Mathf.Abs(dd(barriers[i].d, barriers[j].d)) < barriers[i].hl + barriers[j].hl + 6f && Mathf.Sign(barriers[i].lat) != Mathf.Sign(barriers[j].lat))
                    {
                        bothLanes++;
                        problems.Append(" [" + barriers[i].t.name + " + " + barriers[j].t.name + " block both lanes]");
                    }
            var sorted = barriers.OrderBy(b => b.d).ToList();
            int sameInRow = 0;
            for (int i = 1; i < sorted.Count; i++) if (Mathf.Sign(sorted[i].lat) == Mathf.Sign(sorted[i - 1].lat)) sameInRow++;
            return coins.Length + " coins, " + barriers.Count + " barriers | coins in a barrier's lane: " + ahead + ", coins touching barriers: " + overlap + ", coin pairs closer than 1.8 m: " + close / 2 + ", spots with both lanes blocked: " + bothLanes + ", non-alternating neighbours: " + sameInRow + problems;
        }
    }
}
