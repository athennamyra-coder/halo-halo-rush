using System.Collections.Generic;
using System.Text;
using KartGame.KartSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        const string L5LockRootName = "Level5_RouteLock";
        const string L5GuideName = "Level5_RouteGuide";
        const string L5WallPhysicsPath = Level5Assets.MapFolder + "/Level5_RouteWall.physicMaterial";
        const string L5ArrowMaterialPath = Level5Assets.MapFolder + "/Level5_RouteArrow.mat";
        const string L5ConeMaterialPath = Level5Assets.MapFolder + "/Level5_RouteCone.mat";
        const string L5StartTriggerName = "MessageTrigger_Level5Start";
        const string L5AfterShopTriggerName = "MessageTrigger_Level5AfterShop";
        const string L5StartPrompt = "Sundan ang arrow: Checkpoint 1 hanggang 6, tapos ang Halo-Halo shop!";
        const float L5Step = 1f;
        const float L5OpenEdge = 9.5f;
        const float L5WallInset = 0.35f;
        const float L5MinHalf = 3.4f;
        const float L5MaxHalf = 8.2f;
        const float L5WallThickness = 0.5f;
        const int L5WallChunk = 40;
        const float L5WallSlope = 0.2f;

        class L5Sample
        {
            public int index;
            public float d;
            public Vector3 point;
            public Vector3 forward;
            public Vector3 right;
            public readonly float[] raw = new float[2];
            public readonly float[] wall = new float[2];
            public readonly bool[] open = new bool[2];
            public readonly float[] top = new float[2];
            public readonly float[] bottom = new float[2];
        }

        class L5Run
        {
            public int side;
            public int start;
            public int count;
        }

        class L5Context
        {
            public Scene scene;
            public GameObject world;
            public GameObject gameplay;
            public Transform city;
            public LevelManager manager;
            public TrackPath path;
            public List<L5Sample> samples;
            public List<L5Run> runs;
        }

        [MenuItem("Halo-Halo Rush/Level 5 Map/Report Off-Route Roads", priority = 29)]
        public static void ReportLevel5RouteMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Level5Route: stop Play mode first.");
                return;
            }
            try
            {
                var scene = EditorSceneManager.GetActiveScene();
                if (scene.path != Level5Assets.ScenePath)
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                    scene = EditorSceneManager.OpenScene(Level5Assets.ScenePath, OpenSceneMode.Single);
                }
                var context = Level5Context(scene);
                var routeWalls = context.world.transform.Find("RouteWalls");
                bool wasActive = routeWalls && routeWalls.gameObject.activeSelf;
                if (routeWalls) routeWalls.gameObject.SetActive(false);
                var lockRoot = context.world.transform.Find(L5LockRootName);
                bool lockActive = lockRoot && lockRoot.gameObject.activeSelf;
                if (lockRoot) lockRoot.gameObject.SetActive(false);
                Physics.SyncTransforms();
                Level5Analyse(context);
                if (routeWalls) routeWalls.gameObject.SetActive(wasActive);
                if (lockRoot) lockRoot.gameObject.SetActive(lockActive);
                Debug.Log("Level5Route report:\n" + Level5RouteText(context));
            }
            catch (System.Exception e)
            {
                Debug.LogError("Level5Route report FAILED: " + e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Halo-Halo Rush/Level 5 Map/Lock Route To Minimap", priority = 30)]
        public static void LockLevel5RouteMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Level5Route: stop Play mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                var scene = EditorSceneManager.OpenScene(Level5Assets.ScenePath, OpenSceneMode.Single);
                string report = LockLevel5Route(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                foreach (var path in new[] { L5WallPhysicsPath, L5ArrowMaterialPath, L5ConeMaterialPath })
                {
                    var asset = AssetDatabase.LoadMainAssetAtPath(path);
                    if (asset) AssetDatabase.SaveAssetIfDirty(asset);
                }
                Debug.Log("Level5Route: done.\n" + report);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Level5Route FAILED: " + e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static L5Context Level5Context(Scene scene)
        {
            var context = new L5Context { scene = scene };
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == L5NewMapName) context.world = root;
                else if (root.name == "Gameplay") context.gameplay = root;
            }
            context.city = context.world ? context.world.transform.Find("MushroomCity") : null;
            context.manager = Object.FindAnyObjectByType<LevelManager>();
            context.path = context.manager ? context.manager.track : null;
            if (!context.world || !context.gameplay || !context.city || !context.manager || !context.path)
                throw new System.Exception("missing World_MushroomCity/MushroomCity, Gameplay, LevelManager or TrackPath in " + scene.path);
            context.path.Rebuild();
            return context;
        }

        static void Level5Analyse(L5Context context)
        {
            Progress("Level 5: measuring the road edges", 0.1f);
            context.samples = Level5Measure(context.path, context.city);
            Level5FitWalls(context.samples);
            Level5Pinch(context.samples, context.city);
            Level5MarkOpen(context.samples, context.city);
            Level5LimitSlope(context.samples, L5WallSlope);
            Level5Heights(context.samples, context.city);
            context.runs = Level5Runs(context.samples);
        }

        static string LockLevel5Route(Scene scene)
        {
            var context = Level5Context(scene);
            var report = new StringBuilder();
            var oldLock = context.world.transform.Find(L5LockRootName);
            if (oldLock) Object.DestroyImmediate(oldLock.gameObject);
            var oldGuide = context.gameplay.transform.Find(L5GuideName);
            if (oldGuide) Object.DestroyImmediate(oldGuide.gameObject);
            var routeWalls = context.world.transform.Find("RouteWalls");
            if (routeWalls) routeWalls.gameObject.SetActive(false);
            Physics.SyncTransforms();

            Level5Analyse(context);
            report.AppendLine(Level5RouteText(context));
            var samples = context.samples;
            float length = context.path.Length;

            var lockRoot = new GameObject(L5LockRootName).transform;
            lockRoot.SetParent(context.world.transform, false);

            Progress("Level 5: building smooth side walls", 0.3f);
            int chunks = Level5BuildWalls(lockRoot, samples, Level5WallPhysics());
            report.AppendLine("Side walls: " + chunks + " low-friction wall pieces along both road edges (" + samples.Count + " samples, old RouteWalls disabled).");

            Progress("Level 5: lining up checkpoints and the finish", 0.45f);
            var checkpoints = new List<Checkpoint>(context.manager.checkpoints);
            checkpoints.Sort((a, b) => a.index.CompareTo(b.index));
            var cpDistances = new List<float>();
            float previous = context.manager.startPoint ? context.path.ClosestDistance(context.manager.startPoint.position, out _) : 0f;
            float startDistance = previous;
            foreach (var cp in checkpoints)
            {
                float d = Level5Unwrap(context.path.ClosestDistance(cp.transform.position, out _), previous, length);
                Level5FitCheckpoint(cp, samples, d, length);
                cpDistances.Add(d);
                previous = d;
                report.AppendLine("Checkpoint " + (cp.index + 1) + " at " + d.ToString("F0") + " m along the route.");
            }

            Progress("Level 5: moving the Halo-Halo shop after checkpoint 6", 0.55f);
            var shop = context.gameplay.GetComponentInChildren<FinalShopPurchase>(true);
            var finish = context.gameplay.GetComponentInChildren<FinishLine>(true);
            float finishDistance = finish ? Level5Unwrap(context.path.ClosestDistance(finish.transform.position, out _), previous, length) : previous + 60f;
            float shopDistance = previous + 40f;
            int shopSide = 1;
            Vector3 shopBuilding = Vector3.zero;
            if (shop)
            {
                shopDistance = Level5Unwrap(Level5PlaceShop(shop, samples, previous + 42f, finishDistance - 22f, finishDistance - 44f, length, context.city, out shopSide, out shopBuilding), previous, length);
                Physics.SyncTransforms();
                report.AppendLine("Halo-Halo shop moved to " + shopDistance.ToString("F0") + " m (after checkpoint 6, before the finish at " + finishDistance.ToString("F0") + " m), stall on the " + (shopSide == 1 ? "right" : "left") + " side.");
            }
            if (finish)
            {
                Level5FitFinish(finish, samples, finishDistance, length);
                report.AppendLine("Finish line at " + finishDistance.ToString("F0") + " m, widened to the full road.");
            }
            Level5FitMessages(context.gameplay.transform, context.path, samples, shopDistance, length, report);

            Progress("Level 5: fiesta barriers on blocked side roads", 0.7f);
            var barrierStats = Level5BuildBarriers(lockRoot, context, shopDistance, shopSide, shopBuilding, length);
            report.AppendLine("Blocked openings: " + barrierStats);

            Progress("Level 5: road arrows at turns and junctions", 0.85f);
            report.AppendLine("Road markers: " + Level5BuildMarkers(lockRoot, context));

            var guideGo = new GameObject(L5GuideName);
            guideGo.transform.SetParent(context.gameplay.transform, false);
            var guide = guideGo.AddComponent<Level5RouteGuide>();
            guide.track = context.path;
            guide.shop = shop;
            guide.shopTrigger = shop ? shop.GetComponent<Collider>() : null;
            guide.startDistance = startDistance;
            guide.checkpointDistances = cpDistances.ToArray();
            guide.shopDistance = shopDistance;
            guide.finishDistance = Level5Unwrap(finishDistance, shopDistance, length);

            SetStatic(lockRoot.gameObject);
            Physics.SyncTransforms();
            report.AppendLine(Level5CorridorCheck(context));
            return report.ToString();
        }

        static float Level5Sign(int side) => side == 0 ? -1f : 1f;

        static float Level5Unwrap(float d, float after, float length)
        {
            while (d <= after) d += length;
            while (d - length > after) d -= length;
            return d;
        }

        static bool Level5Floor(Vector3 p, float refY, float window, Transform city, out float y)
        {
            y = refY;
            float best = window;
            bool found = false;
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, refY + 2.2f, p.z), Vector3.down, 2.7f + window, 1 << LayerTrack, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(city)) continue;
                float dy = Mathf.Abs(hit.point.y - refY);
                if (dy > best) continue;
                best = dy;
                y = hit.point.y;
                found = true;
            }
            return found;
        }

        static bool Level5FloorHit(Vector3 p, float refY, Transform city, out RaycastHit result)
        {
            result = default;
            float best = 1.5f;
            bool found = false;
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, refY + 2.2f, p.z), Vector3.down, 4f, 1 << LayerTrack, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(city)) continue;
                float dy = Mathf.Abs(hit.point.y - refY);
                if (dy > best) continue;
                best = dy;
                result = hit;
                found = true;
            }
            return found;
        }

        static List<L5Sample> Level5Measure(TrackPath path, Transform city)
        {
            var list = new List<L5Sample>();
            float length = path.Length;
            int count = Mathf.Max(8, Mathf.RoundToInt(length / L5Step));
            float step = length / count;
            for (int i = 0; i < count; i++)
            {
                float d = i * step;
                Vector3 p = path.Sample(d, out _);
                Vector3 ahead = path.Sample(d + 2.5f, out _);
                Vector3 behind = path.Sample(d - 2.5f, out _);
                var s = new L5Sample { index = i, d = d, forward = Flat(ahead - behind) };
                s.right = Vector3.Cross(Vector3.up, s.forward);
                s.point = Level5Floor(p, p.y, 1.5f, city, out float y) ? new Vector3(p.x, y, p.z) : p;
                for (int k = 0; k < 2; k++) s.raw[k] = Level5Edge(s.point, s.right * Level5Sign(k), city);
                list.Add(s);
            }
            return list;
        }

        static float Level5Edge(Vector3 c, Vector3 dir, Transform city)
        {
            float edge = 30f;
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                foreach (var hit in Physics.RaycastAll(c + Vector3.up * 0.45f, dir, 16f, 1 << LayerTrack | 1 << LayerEnvironment, QueryTriggerInteraction.Ignore))
                    if (hit.collider.transform.IsChildOf(city) && hit.distance < edge) edge = hit.distance;
            }
            finally
            {
                Physics.queriesHitBackfaces = backfaces;
            }
            float previous = c.y;
            float limit = Mathf.Min(edge, 14f);
            for (float o = 0.5f; o <= limit; o += 0.25f)
            {
                if (!Level5Floor(c + dir * o, previous, 0.45f, city, out float y)) return o;
                if (y - previous > 0.2f || previous - y > 0.35f) return o;
                previous = y;
            }
            return edge;
        }

        static void Level5FitWalls(List<L5Sample> samples)
        {
            int n = samples.Count;
            for (int k = 0; k < 2; k++)
            {
                var w = new float[n];
                var valid = new bool[n];
                bool any = false;
                for (int i = 0; i < n; i++)
                {
                    valid[i] = samples[i].raw[k] <= L5OpenEdge;
                    w[i] = samples[i].raw[k] - L5WallInset;
                    any |= valid[i];
                }
                for (int i = 0; i < n; i++)
                {
                    if (valid[i]) continue;
                    if (!any)
                    {
                        w[i] = 5f;
                        continue;
                    }
                    int back = 1, ahead = 1;
                    while (!valid[(i - back + n) % n]) back++;
                    while (!valid[(i + ahead) % n]) ahead++;
                    float a = w[(i - back + n) % n];
                    float b = w[(i + ahead) % n];
                    w[i] = Mathf.Min(L5MaxHalf, Mathf.Lerp(a, b, back / (float)(back + ahead)));
                }
                var eroded = new float[n];
                for (int i = 0; i < n; i++)
                    eroded[i] = Mathf.Min(w[i], Mathf.Min(w[(i - 1 + n) % n], w[(i + 1) % n]));
                for (int i = 0; i < n; i++)
                {
                    float sum = 0f;
                    for (int j = -2; j <= 2; j++) sum += eroded[(i + j + n) % n];
                    float smooth = Mathf.Clamp(sum / 5f, L5MinHalf, L5MaxHalf);
                    if (valid[i]) smooth = Mathf.Min(smooth, samples[i].raw[k] - 0.15f);
                    samples[i].wall[k] = Mathf.Max(1.8f, smooth);
                }
            }
        }

        static int Level5Pinch(List<L5Sample> samples, Transform city)
        {
            int n = samples.Count;
            int pinched = 0;
            int mask = 1 << LayerTrack | 1 << LayerEnvironment | 1;
            float[] heights = { 0.4f, 0.9f, 1.6f };
            var limits = new float[n, 2];
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                for (int i = 0; i < n; i++)
                {
                    limits[i, 0] = float.MaxValue;
                    limits[i, 1] = float.MaxValue;
                    var a = samples[i];
                    var b = samples[(i + 1) % n];
                    if ((a.point - b.point).sqrMagnitude > 9f) continue;
                    for (int k = 0; k < 2; k++)
                    {
                        for (int u = 0; u < 4; u++)
                        {
                            float t = u * 0.25f;
                            Vector3 c = Vector3.Lerp(a.point, b.point, t);
                            Vector3 dir = Vector3.Lerp(a.right, b.right, t).normalized * Level5Sign(k);
                            float reach = Mathf.Lerp(a.wall[k], b.wall[k], t) + 0.25f;
                            foreach (float h in heights)
                                foreach (var hit in Physics.RaycastAll(c + Vector3.up * h, dir, reach, mask, QueryTriggerInteraction.Ignore))
                                {
                                    if (!hit.collider.transform.IsChildOf(city)) continue;
                                    if (hit.collider.gameObject.layer == LayerTrack && Mathf.Abs(hit.normal.y) > 0.6f) continue;
                                    limits[i, k] = Mathf.Min(limits[i, k], hit.distance);
                                }
                        }
                    }
                }
            }
            finally
            {
                Physics.queriesHitBackfaces = backfaces;
            }
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 2; k++)
                {
                    if (limits[i, k] == float.MaxValue) continue;
                    float target = Mathf.Max(1.8f, limits[i, k] - 0.3f);
                    for (int j = -4; j <= 5; j++)
                    {
                        var s = samples[(i + j + n) % n];
                        int steps = j < 0 ? -j : Mathf.Max(0, j - 1);
                        float allowed = target + 0.3f * steps;
                        if (s.wall[k] <= allowed) continue;
                        s.wall[k] = allowed;
                        pinched++;
                    }
                }
            return pinched;
        }

        static void Level5LimitSlope(List<L5Sample> samples, float slope)
        {
            int n = samples.Count;
            for (int k = 0; k < 2; k++)
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        var a = samples[i];
                        var b = samples[(i + 1) % n];
                        if ((a.point - b.point).sqrMagnitude > 9f) continue;
                        b.wall[k] = Mathf.Min(b.wall[k], a.wall[k] + slope);
                    }
                    for (int i = n - 1; i >= 0; i--)
                    {
                        var a = samples[i];
                        var b = samples[(i + 1) % n];
                        if ((a.point - b.point).sqrMagnitude > 9f) continue;
                        a.wall[k] = Mathf.Min(a.wall[k], b.wall[k] + slope);
                    }
                }
        }

        static void Level5Heights(List<L5Sample> samples, Transform city)
        {
            int mask = 1 << LayerTrack | 1 << LayerEnvironment;
            foreach (var s in samples)
                for (int k = 0; k < 2; k++)
                {
                    Vector3 e = s.point + s.right * Level5Sign(k) * s.wall[k];
                    float top = s.point.y + 2.4f;
                    foreach (var hit in Physics.RaycastAll(new Vector3(e.x, s.point.y + 0.35f, e.z), Vector3.up, 2.2f, mask, QueryTriggerInteraction.Ignore))
                        if (hit.collider.transform.IsChildOf(city)) top = Mathf.Min(top, Mathf.Max(s.point.y + 1.3f, hit.point.y - 0.05f));
                    s.top[k] = top;
                    s.bottom[k] = s.point.y - 0.7f;
                }
        }

        static void Level5MarkOpen(List<L5Sample> samples, Transform city)
        {
            int mask = 1 << LayerTrack | 1 << LayerEnvironment;
            foreach (var s in samples)
                for (int k = 0; k < 2; k++)
                {
                    s.open[k] = false;
                    if (s.raw[k] < s.wall[k] + 2.2f) continue;
                    Vector3 dir = s.right * Level5Sign(k);
                    Vector3 e = s.point + dir * s.wall[k];
                    if (!Level5Floor(e + dir * 1.5f, s.point.y, 1f, city, out _) || !Level5Floor(e + dir * 4f, s.point.y, 1f, city, out _)) continue;
                    bool blocked = false;
                    foreach (var hit in Physics.RaycastAll(e + Vector3.up * 0.9f, dir, 4f, mask, QueryTriggerInteraction.Ignore))
                        if (hit.collider.transform.IsChildOf(city)) blocked = true;
                    s.open[k] = !blocked;
                }
        }

        static List<L5Run> Level5Runs(List<L5Sample> samples)
        {
            int n = samples.Count;
            var runs = new List<L5Run>();
            for (int k = 0; k < 2; k++)
            {
                int first = -1;
                for (int i = 0; i < n; i++)
                    if (!samples[i].open[k])
                    {
                        first = i;
                        break;
                    }
                if (first < 0) continue;
                L5Run current = null;
                int gap = 0;
                for (int j = 1; j <= n; j++)
                {
                    int i = (first + j) % n;
                    if (samples[i].open[k])
                    {
                        if (current == null) current = new L5Run { side = k, start = i, count = 0 };
                        current.count += gap + 1;
                        gap = 0;
                    }
                    else if (current != null)
                    {
                        gap++;
                        if (gap > 2)
                        {
                            if (current.count >= 3) runs.Add(current);
                            current = null;
                            gap = 0;
                        }
                    }
                }
                if (current != null && current.count >= 3) runs.Add(current);
            }
            runs.Sort((a, b) => a.start.CompareTo(b.start));
            return runs;
        }

        static L5Sample Level5At(List<L5Sample> samples, float d, float length)
        {
            float step = length / samples.Count;
            int i = Mathf.RoundToInt(Mathf.Repeat(d, length) / step) % samples.Count;
            return samples[i];
        }

        static string Level5RouteText(L5Context context)
        {
            var text = new StringBuilder();
            var samples = context.samples;
            float length = context.path.Length;
            var items = new List<KeyValuePair<float, string>>();
            if (context.manager.startPoint) items.Add(new KeyValuePair<float, string>(context.path.ClosestDistance(context.manager.startPoint.position, out _), "START"));
            foreach (var cp in context.manager.checkpoints)
                items.Add(new KeyValuePair<float, string>(context.path.ClosestDistance(cp.transform.position, out _), "Checkpoint " + (cp.index + 1)));
            var shop = context.gameplay.GetComponentInChildren<FinalShopPurchase>(true);
            if (shop) items.Add(new KeyValuePair<float, string>(context.path.ClosestDistance(shop.transform.position, out _), "Halo-Halo shop"));
            var finish = context.gameplay.GetComponentInChildren<FinishLine>(true);
            if (finish) items.Add(new KeyValuePair<float, string>(context.path.ClosestDistance(finish.transform.position, out _), "Finish line"));
            items.Sort((a, b) => a.Key.CompareTo(b.Key));
            text.AppendLine("Route (" + length.ToString("F0") + " m loop, minimap order by distance):");
            foreach (var item in items) text.AppendLine("  " + item.Key.ToString("F0").PadLeft(4) + " m  " + item.Value);
            text.AppendLine("Off-route roads and open areas next to the route (" + context.runs.Count + "):");
            int number = 1;
            foreach (var run in context.runs)
            {
                var a = samples[run.start];
                var b = samples[(run.start + run.count - 1) % samples.Count];
                var mid = samples[(run.start + run.count / 2) % samples.Count];
                float far = 0f;
                for (int j = 0; j < run.count; j++) far = Mathf.Max(far, samples[(run.start + j) % samples.Count].raw[run.side]);
                Vector3 at = mid.point + mid.right * Level5Sign(run.side) * (mid.wall[run.side] + 2f);
                string kind = Level5Crossing(context.path, mid.point) ? "overpass crossing (figure-8)" : far >= 16f ? "side street / open lot" : "wide shoulder / plaza gap";
                text.AppendLine("  " + number++ + ". " + kind + ", " + (run.side == 0 ? "left" : "right") + " side, " + a.d.ToString("F0") + "-" + b.d.ToString("F0") + " m (" + run.count + " m wide) near (" + at.x.ToString("F0") + ", " + at.y.ToString("F1") + ", " + at.z.ToString("F0") + ")");
            }
            return text.ToString();
        }

        static bool Level5Crossing(TrackPath path, Vector3 point)
        {
            int n = path.points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = path.points[i];
                if (Mathf.Abs(p.y - point.y) < 2.5f) continue;
                if (new Vector2(p.x - point.x, p.z - point.z).sqrMagnitude < 196f) return true;
            }
            return false;
        }

        static PhysicsMaterial Level5WallPhysics()
        {
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(L5WallPhysicsPath);
            if (!material)
            {
                material = new PhysicsMaterial("Level5_RouteWall");
                AssetDatabase.CreateAsset(material, L5WallPhysicsPath);
            }
            material.dynamicFriction = 0f;
            material.staticFriction = 0f;
            material.bounciness = 0f;
            material.frictionCombine = PhysicsMaterialCombine.Minimum;
            material.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Level5Material(string path, Color color, Color emission, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            if (emission.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        static int Level5BuildWalls(Transform root, List<L5Sample> samples, PhysicsMaterial physics)
        {
            var holder = new GameObject("SideWalls").transform;
            holder.SetParent(root, false);
            int n = samples.Count;
            int made = 0;
            for (int k = 0; k < 2; k++)
            {
                float s = Level5Sign(k);
                for (int start = 0; start < n; start += L5WallChunk)
                {
                    int count = Mathf.Min(L5WallChunk, n - start) + 1;
                    var vertices = new List<Vector3>();
                    var triangles = new List<int>();
                    for (int j = 0; j < count; j++)
                    {
                        var p = samples[(start + j) % n];
                        Vector3 inner = p.point + p.right * s * p.wall[k];
                        Vector3 outer = inner + p.right * s * L5WallThickness;
                        vertices.Add(new Vector3(inner.x, p.bottom[k], inner.z));
                        vertices.Add(new Vector3(inner.x, p.top[k], inner.z));
                        vertices.Add(new Vector3(outer.x, p.bottom[k], outer.z));
                        vertices.Add(new Vector3(outer.x, p.top[k], outer.z));
                    }
                    for (int j = 0; j < count - 1; j++)
                    {
                        int a = j * 4;
                        int b = a + 4;
                        Level5Quad(triangles, a, b, a + 1, b + 1, s > 0f);
                        Level5Quad(triangles, a + 2, b + 2, a + 3, b + 3, s < 0f);
                        Level5Quad(triangles, a + 1, b + 1, a + 3, b + 3, s > 0f);
                    }
                    var mesh = new Mesh { name = "Level5_Wall_" + (k == 0 ? "L" : "R") + "_" + made };
                    mesh.SetVertices(vertices);
                    mesh.SetTriangles(triangles, 0);
                    mesh.RecalculateBounds();
                    mesh.RecalculateNormals();
                    var go = new GameObject("Wall_" + (k == 0 ? "Left_" : "Right_") + (start / L5WallChunk));
                    go.transform.SetParent(holder, false);
                    go.layer = LayerInvisibleWall;
                    var collider = go.AddComponent<MeshCollider>();
                    collider.sharedMesh = mesh;
                    collider.sharedMaterial = physics;
                    made++;
                }
            }
            return made;
        }

        static void Level5Quad(List<int> triangles, int a0, int a1, int b0, int b1, bool flip)
        {
            if (flip)
            {
                triangles.Add(a0); triangles.Add(a1); triangles.Add(b0);
                triangles.Add(b0); triangles.Add(a1); triangles.Add(b1);
            }
            else
            {
                triangles.Add(a0); triangles.Add(b0); triangles.Add(a1);
                triangles.Add(b0); triangles.Add(b1); triangles.Add(a1);
            }
        }

        static void Level5FitCheckpoint(Checkpoint cp, List<L5Sample> samples, float d, float length)
        {
            var s = Level5At(samples, d, length);
            float shift = (s.wall[1] - s.wall[0]) * 0.5f;
            float half = (s.wall[0] + s.wall[1]) * 0.5f;
            cp.transform.SetPositionAndRotation(s.point + s.right * shift, Quaternion.LookRotation(s.forward));
            Vector3 scale = cp.transform.localScale;
            scale.x = Mathf.Max(0.6f, (half + 1.3f) / 6.9f);
            cp.transform.localScale = scale;
            cp.directional = true;
            var box = cp.GetComponent<BoxCollider>();
            if (box)
            {
                box.isTrigger = true;
                box.center = new Vector3(0f, 2.5f, 0f);
                box.size = new Vector3(13.8f, 6f, 2.5f);
            }
            if (cp.respawnPoint)
            {
                var r = Level5At(samples, d + 4f, length);
                float rShift = (r.wall[1] - r.wall[0]) * 0.5f;
                cp.respawnPoint.SetPositionAndRotation(r.point + r.right * rShift + Vector3.up * 0.05f, Quaternion.LookRotation(r.forward));
            }
            EditorUtility.SetDirty(cp);
        }

        static void Level5FitFinish(FinishLine finish, List<L5Sample> samples, float d, float length)
        {
            var s = Level5At(samples, d, length);
            float shift = (s.wall[1] - s.wall[0]) * 0.5f;
            var t = finish.transform;
            t.SetPositionAndRotation(new Vector3(s.point.x, t.position.y, s.point.z) + s.right * shift, Quaternion.LookRotation(s.forward));
            var box = finish.GetComponent<BoxCollider>();
            float width = box ? box.size.x : 13.62f;
            Vector3 scale = t.localScale;
            scale.x = Mathf.Max(scale.x, (s.wall[0] + s.wall[1] + 1.2f) / Mathf.Max(1f, width));
            t.localScale = scale;
        }

        static float Level5PlaceShop(FinalShopPurchase shop, List<L5Sample> samples, float from, float to, float preferred, float length, Transform city, out int side, out Vector3 buildingPosition)
        {
            side = 1;
            buildingPosition = Vector3.zero;
            L5Sample best = null;
            float bestScore = float.MaxValue;
            float bestLateral = 0f;
            float bestFloor = 0f;
            int blockMask = 1 << LayerTrack | 1 << LayerEnvironment | 1;
            float step = length / samples.Count;
            for (float d = from; d <= to; d += step)
            {
                var s = Level5At(samples, d, length);
                for (int k = 0; k < 2; k++)
                {
                    float sign = Level5Sign(k);
                    float lateral = s.wall[k] + 4.3f;
                    Vector3 center = s.point + s.right * sign * lateral;
                    if (!Level5Floor(center, s.point.y, 1.2f, city, out float fy)) continue;
                    bool ok = true;
                    for (int c = 0; c < 4 && ok; c++)
                    {
                        Vector3 corner = center + s.forward * (c < 2 ? -3f : 3f) + s.right * sign * (c % 2 == 0 ? -2.6f : 2.6f);
                        ok = Level5Floor(corner, s.point.y, 1.2f, city, out _);
                    }
                    if (!ok) continue;
                    var rotation = Quaternion.LookRotation(-s.right * sign);
                    foreach (var hit in Physics.OverlapBox(new Vector3(center.x, fy + 1.9f, center.z), new Vector3(3.1f, 1.4f, 3.2f), rotation, blockMask, QueryTriggerInteraction.Ignore))
                        if (hit.transform.IsChildOf(city)) ok = false;
                    if (!ok) continue;
                    float score = Mathf.Abs(d - preferred) + (s.open[k] ? 0f : 25f) + (k == 1 ? 0f : 3f);
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = s;
                    side = k;
                    bestLateral = lateral;
                    bestFloor = fy;
                }
            }
            if (best == null)
            {
                best = Level5At(samples, preferred, length);
                side = best.raw[1] >= best.raw[0] ? 1 : 0;
                bestLateral = best.wall[side] + 4.3f;
                bestFloor = best.point.y;
                Debug.LogWarning("Level5Route: no clear lot for the shop, using " + preferred.ToString("F0") + " m");
            }
            float sideSign = Level5Sign(side);
            float shift = (best.wall[1] - best.wall[0]) * 0.5f;
            var root = shop.transform;
            var building = shop.building;
            root.SetPositionAndRotation(best.point, Quaternion.LookRotation(best.forward));
            var box = shop.GetComponent<BoxCollider>();
            if (box)
            {
                box.isTrigger = true;
                box.center = new Vector3(shift, 2f, 0f);
                box.size = new Vector3(best.wall[0] + best.wall[1] + 0.6f, 4f, 3f);
            }
            var stripe = root.Find("DriveInStripe");
            if (stripe)
            {
                stripe.localPosition = new Vector3(shift, 0.05f, 0f);
                stripe.localScale = new Vector3((best.wall[0] + best.wall[1]) / 9f, 1f, 1f);
            }
            if (building)
            {
                Vector3 spot = best.point + best.right * sideSign * bestLateral;
                buildingPosition = new Vector3(spot.x, bestFloor, spot.z);
                building.SetPositionAndRotation(buildingPosition, Quaternion.LookRotation(-best.right * sideSign));
            }
            EditorUtility.SetDirty(shop);
            return best.d;
        }

        static void Level5FitMessages(Transform gameplay, TrackPath path, List<L5Sample> samples, float shopDistance, float length, StringBuilder report)
        {
            foreach (var trigger in gameplay.GetComponentsInChildren<MessageTrigger>(true))
            {
                float d = path.ClosestDistance(trigger.transform.position, out _);
                string prompt = trigger.prompt ?? "";
                if (trigger.conversationId == "Msg_L5_Hint") d = shopDistance - 30f;
                else if (trigger.name == L5StartTriggerName || prompt.StartsWith("Hanapin ang Halo-Halo shop"))
                {
                    trigger.name = L5StartTriggerName;
                    trigger.prompt = L5StartPrompt;
                }
                else if (trigger.name == L5AfterShopTriggerName || prompt.StartsWith("Bumili ka na ba"))
                {
                    trigger.name = L5AfterShopTriggerName;
                    d = shopDistance + 14f;
                }
                var s = Level5At(samples, d, length);
                float shift = (s.wall[1] - s.wall[0]) * 0.5f;
                trigger.transform.SetPositionAndRotation(s.point, Quaternion.LookRotation(s.forward));
                var box = trigger.GetComponent<BoxCollider>();
                if (box)
                {
                    box.center = new Vector3(shift, 2f, 0f);
                    box.size = new Vector3(s.wall[0] + s.wall[1] + 0.6f, 5f, 2f);
                }
                EditorUtility.SetDirty(trigger);
                report.AppendLine("Message " + trigger.name + " (" + (string.IsNullOrEmpty(trigger.conversationId) ? trigger.prompt : trigger.conversationId) + ") at " + Mathf.Repeat(d, length).ToString("F0") + " m.");
            }
        }

        static string Level5BuildBarriers(Transform root, L5Context context, float shopDistance, int shopSide, Vector3 shopBuilding, float length)
        {
            var holder = new GameObject("FiestaBarriers").transform;
            holder.SetParent(root, false);
            var samples = context.samples;
            int n = samples.Count;
            var boardA = M("M_Flag0");
            var boardB = M("M_Flag1");
            var bamboo = M("M_Bamboo");
            var stripe = M("M_FlagString");
            var cone = Level5Material(L5ConeMaterialPath, new Color(1f, 0.45f, 0.1f), new Color(0.25f, 0.08f, 0f), 0.35f);
            var coneMesh = Level5ConeMesh();
            int barricades = 0, cones = 0, stalls = 0, buntings = 0;
            int blockMask = 1 << LayerTrack | 1 << LayerEnvironment | 1;
            var stallPrefabs = new List<GameObject>();
            foreach (var path in Level3Assets.StallPrefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab) stallPrefabs.Add(prefab);
            }
            int runNumber = 0;
            foreach (var run in context.runs)
            {
                float sign = Level5Sign(run.side);
                var first = samples[run.start];
                var group = new GameObject("Opening_" + (++runNumber) + "_" + (run.side == 0 ? "L" : "R") + "_" + first.d.ToString("F0") + "m").transform;
                group.SetParent(holder, false);
                bool nearShop = false;
                for (int j = 0; j < run.count; j++)
                {
                    var s = samples[(run.start + j) % n];
                    float gap = Mathf.Abs(Mathf.Repeat(s.d - shopDistance + length * 0.5f, length) - length * 0.5f);
                    if (run.side == shopSide && gap < 8f) nearShop = true;
                }
                var line = new List<Vector3>();
                var facing = new List<Quaternion>();
                for (int j = 0; j < run.count; j++)
                {
                    var s = samples[(run.start + j) % n];
                    if (nearShop && shopBuilding != Vector3.zero && (new Vector2(s.point.x - shopBuilding.x, s.point.z - shopBuilding.z)).magnitude < 15f) continue;
                    Vector3 q = s.point + s.right * sign * (s.wall[run.side] + L5WallThickness + 0.35f);
                    if (!Level5Floor(q, s.point.y, 1.2f, context.city, out float y)) continue;
                    line.Add(new Vector3(q.x, y, q.z));
                    facing.Add(Quaternion.LookRotation(-s.right * sign));
                }
                for (int j = 1; j < line.Count; j += 3)
                {
                    Level5Barricade(group, line[j], facing[j], (barricades & 1) == 0 ? boardA : boardB, (barricades & 1) == 0 ? boardB : boardA, bamboo);
                    barricades++;
                    if (j + 2 < line.Count)
                    {
                        Level5Cone(group, Vector3.Lerp(line[j], line[j + 2], 0.5f), coneMesh, cone, stripe);
                        cones++;
                    }
                }
                if (line.Count >= 4)
                {
                    int poles = Mathf.Max(2, Mathf.CeilToInt(line.Count / 12f) + 1);
                    Vector3 previous = Vector3.zero;
                    for (int p = 0; p < poles; p++)
                    {
                        int index = Mathf.RoundToInt(p * (line.Count - 1) / (float)(poles - 1));
                        Vector3 foot = line[index];
                        Prim(PrimitiveType.Cylinder, "BambooPole", group, foot + Vector3.up * 1.7f, Quaternion.identity, new Vector3(0.13f, 1.7f, 0.13f), bamboo);
                        Vector3 top = foot + Vector3.up * 3.2f;
                        if (p > 0)
                        {
                            Banderitas.Create("Banderitas", group, previous, top, 0.45f, 0.42f, 0);
                            buntings++;
                        }
                        previous = top;
                    }
                }
                if (run.count >= 10 && stallPrefabs.Count > 0 && !nearShop)
                {
                    var mid = samples[(run.start + run.count / 2) % n];
                    float lateral = mid.wall[run.side] + 4.4f;
                    Vector3 spot = mid.point + mid.right * sign * lateral;
                    var rotation = Quaternion.LookRotation(-mid.right * sign);
                    bool ok = Level5Floor(spot, mid.point.y, 1.2f, context.city, out float fy);
                    if (ok)
                        foreach (var hit in Physics.OverlapBox(new Vector3(spot.x, fy + 1.9f, spot.z), new Vector3(3f, 1.4f, 3.1f), rotation, blockMask, QueryTriggerInteraction.Ignore))
                            if (hit.transform.IsChildOf(context.city) || hit.transform.IsChildOf(holder)) ok = false;
                    if (ok)
                    {
                        var stall = (GameObject)PrefabUtility.InstantiatePrefab(stallPrefabs[stalls % stallPrefabs.Count], group);
                        stall.name = "FoodStall";
                        stall.transform.SetPositionAndRotation(new Vector3(spot.x, fy, spot.z), rotation);
                        stalls++;
                        Physics.SyncTransforms();
                    }
                }
            }
            return context.runs.Count + " openings closed with " + barricades + " fiesta barricades, " + cones + " cones, " + buntings + " banderitas lines and " + stalls + " food stalls (all behind the invisible walls).";
        }

        static void Level5Barricade(Transform parent, Vector3 position, Quaternion rotation, Material boardA, Material boardB, Material leg)
        {
            var root = new GameObject("FiestaBarricade").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(position, rotation);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1.05f : 1.05f;
                Prim(PrimitiveType.Cube, "Leg", root, new Vector3(x, 0.55f, 0.16f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(0.09f, 1.15f, 0.09f), leg);
                Prim(PrimitiveType.Cube, "Leg", root, new Vector3(x, 0.55f, -0.16f), Quaternion.Euler(14f, 0f, 0f), new Vector3(0.09f, 1.15f, 0.09f), leg);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -0.9f + i * 0.6f;
                Prim(PrimitiveType.Cube, "Board", root, new Vector3(x, 1f, 0f), Quaternion.identity, new Vector3(0.6f, 0.26f, 0.07f), i % 2 == 0 ? boardA : boardB);
                Prim(PrimitiveType.Cube, "Board", root, new Vector3(x, 0.6f, 0f), Quaternion.identity, new Vector3(0.6f, 0.2f, 0.07f), i % 2 == 0 ? boardB : boardA);
            }
        }

        static void Level5Cone(Transform parent, Vector3 position, Mesh mesh, Material body, Material band)
        {
            var root = new GameObject("Cone").transform;
            root.SetParent(parent, false);
            root.position = position;
            Prim(PrimitiveType.Cube, "Base", root, new Vector3(0f, 0.025f, 0f), Quaternion.identity, new Vector3(0.5f, 0.05f, 0.5f), body);
            var cone = new GameObject("Body");
            cone.transform.SetParent(root, false);
            cone.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = cone.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = body;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Prim(PrimitiveType.Cylinder, "Band", root, new Vector3(0f, 0.36f, 0f), Quaternion.identity, new Vector3(0.25f, 0.05f, 0.25f), band);
        }

        static Mesh Level5ConeMesh()
        {
            const int segments = 12;
            const float bottom = 0.22f, top = 0.04f, height = 0.72f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(dir * bottom + Vector3.up * 0.05f);
                vertices.Add(dir * top + Vector3.up * height);
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 2);
                triangles.Add(a + 2); triangles.Add(a + 1); triangles.Add(a + 3);
            }
            var mesh = new Mesh { name = "Level5_Cone" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Level5ChevronMesh()
        {
            var vertices = new List<Vector3>
            {
                new Vector3(0f, 0f, 0.45f), new Vector3(0.8f, 0f, -0.35f), new Vector3(0.8f, 0f, -0.73f), new Vector3(0f, 0f, 0.07f),
                new Vector3(-0.8f, 0f, -0.73f), new Vector3(-0.8f, 0f, -0.35f)
            };
            var triangles = new List<int> { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };
            var mesh = new Mesh { name = "Level5_RouteChevron" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            mesh.RecalculateBounds();
            return mesh;
        }

        static string Level5BuildMarkers(Transform root, L5Context context)
        {
            var holder = new GameObject("RouteMarkers").transform;
            holder.SetParent(root, false);
            var samples = context.samples;
            int n = samples.Count;
            var arrow = Level5Material(L5ArrowMaterialPath, new Color(1f, 0.85f, 0.25f), new Color(1.6f, 1.1f, 0.25f), 0.2f);
            var bulb = M("M_Bulb");
            var bamboo = M("M_Bamboo");
            var chevron = Level5ChevronMesh();
            var placed = new List<int>();
            var avoid = new List<Vector3>();
            foreach (var pad in context.gameplay.GetComponentsInChildren<BoostPadFeedback>(true)) avoid.Add(pad.transform.position);
            foreach (var cp in context.manager.checkpoints) avoid.Add(cp.transform.position);
            var turn = new float[n];
            for (int i = 0; i < n; i++)
                turn[i] = Vector3.SignedAngle(samples[(i - 6 + n) % n].forward, samples[(i + 6) % n].forward, Vector3.up);
            int chevrons = 0, lights = 0, zones = 0;
            var visited = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (visited[i] || Mathf.Abs(turn[i]) < 22f) continue;
                int start = i;
                int end = i;
                while (Mathf.Abs(turn[(end + 1) % n]) >= 22f && end - start < n) end++;
                float peak = 0f;
                for (int j = start; j <= end; j++)
                {
                    visited[j % n] = true;
                    if (Mathf.Abs(turn[j % n]) > Mathf.Abs(peak)) peak = turn[j % n];
                }
                zones++;
                for (int j = start - 14; j <= end; j += 6) chevrons += Level5Chevron(holder, samples, (j + n) % n, chevron, arrow, placed, avoid, context.city) ? 1 : 0;
                if (Mathf.Abs(peak) > 38f)
                {
                    int outer = peak > 0f ? 0 : 1;
                    for (int j = start; j <= end; j += 4)
                    {
                        var s = samples[(j + n) % n];
                        Vector3 foot = s.point + s.right * Level5Sign(outer) * (s.wall[outer] + L5WallThickness + 0.3f);
                        if (!Level5Floor(foot, s.point.y, 1.2f, context.city, out float y)) continue;
                        foot.y = y;
                        Prim(PrimitiveType.Cylinder, "LightPost", holder, foot + Vector3.up * 0.45f, Quaternion.identity, new Vector3(0.07f, 0.45f, 0.07f), bamboo);
                        Prim(PrimitiveType.Sphere, "Light", holder, foot + Vector3.up * 0.98f, Quaternion.identity, Vector3.one * 0.26f, bulb);
                        lights++;
                    }
                }
            }
            foreach (var run in context.runs)
            {
                chevrons += Level5Chevron(holder, samples, (run.start - 6 + n) % n, chevron, arrow, placed, avoid, context.city) ? 1 : 0;
                chevrons += Level5Chevron(holder, samples, (run.start + run.count / 2) % n, chevron, arrow, placed, avoid, context.city) ? 1 : 0;
            }
            return chevrons + " glowing road arrows, " + lights + " turn lights over " + zones + " turns and " + context.runs.Count + " junction mouths.";
        }

        static bool Level5Chevron(Transform parent, List<L5Sample> samples, int index, Mesh mesh, Material material, List<int> placed, List<Vector3> avoid, Transform city)
        {
            int n = samples.Count;
            foreach (int other in placed)
            {
                int gap = Mathf.Abs(other - index);
                if (Mathf.Min(gap, n - gap) < 4) return false;
            }
            var s = samples[index];
            foreach (var a in avoid)
                if ((a - s.point).sqrMagnitude < 25f) return false;
            float shift = (s.wall[1] - s.wall[0]) * 0.5f;
            Vector3 spot = s.point + s.right * shift;
            if (!Level5FloorHit(spot, s.point.y, city, out RaycastHit hit)) return false;
            placed.Add(index);
            Vector3 forward = Vector3.ProjectOnPlane(s.forward, hit.normal).normalized;
            var go = new GameObject("RouteArrow");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(hit.point + hit.normal * 0.03f, Quaternion.LookRotation(forward, hit.normal));
            go.transform.localScale = new Vector3(1.1f, 1f, 1.1f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return true;
        }

        static string Level5CorridorCheck(L5Context context)
        {
            var samples = context.samples;
            int n = samples.Count;
            var found = new Dictionary<Collider, float>();
            int mask = ~(1 << LayerInvisibleWall);
            for (int i = 0; i < n; i++)
            {
                var s = samples[i];
                float left = s.wall[0] - 0.2f;
                float right = s.wall[1] - 0.2f;
                Vector3 center = s.point + s.right * ((right - left) * 0.5f) + Vector3.up * 1.25f;
                foreach (var c in Physics.OverlapBox(center, new Vector3((left + right) * 0.5f, 0.8f, 0.5f), Quaternion.LookRotation(s.forward), mask, QueryTriggerInteraction.Ignore))
                {
                    if (c.attachedRigidbody && c.attachedRigidbody.GetComponent<ArcadeKart>()) continue;
                    if (c.name == "JumpRamp") continue;
                    if (!found.ContainsKey(c)) found[c] = s.d;
                }
            }
            if (found.Count == 0) return "Corridor check: nothing solid inside the drivable corridor.";
            var text = new StringBuilder("Corridor check: " + found.Count + " solid colliders still inside the corridor:");
            foreach (var kv in found) text.Append("\n  " + kv.Key.name + " (" + (kv.Key.transform.parent ? kv.Key.transform.parent.name : "-") + ") at " + kv.Value.ToString("F0") + " m");
            return text.ToString();
        }
    }
}
