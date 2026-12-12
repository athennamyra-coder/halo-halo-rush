using System.Collections.Generic;
using System.IO;
using KartGame.KartSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        const string L5RunFlag = Level5Assets.MapFolder + "/.run_level5_map";
        const string L5NewMapName = "World_MushroomCity";

        [InitializeOnLoadMethod]
        static void Level5AutoRun()
        {
            if (File.Exists(L5RunFlag)) EditorApplication.delayCall += Level5AutoRunWhenIdle;
        }

        static void Level5AutoRunWhenIdle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Level5AutoRunWhenIdle;
                return;
            }
            if (!File.Exists(L5RunFlag)) return;
            File.Delete(L5RunFlag);
            ApplyLevel5MushroomCityMapMenu();
        }

        [MenuItem("Halo-Halo Rush/Level 5 Map/Apply Mushroom City Map", priority = 28)]
        public static void ApplyLevel5MushroomCityMapMenu()
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            try
            {
                Debug.Log("Level5Map: start");
                var level = LevelCatalog.Get(5);
                var scene = EditorSceneManager.OpenScene(Level5Assets.ScenePath, OpenSceneMode.Single);
                ApplyLevel5MushroomCityMap(scene, level);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Level5ConnectBuildSettings();
                AssetDatabase.SaveAssets();
                Debug.Log("Level5Map: done, saved " + scene.path);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Level5Map FAILED: " + e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void Level5ConnectBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            bool placed = false;
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == Level5Assets.ScenePath) continue;
                if (s.path == Level5Assets.OldScenePath)
                {
                    list.Add(new EditorBuildSettingsScene(Level5Assets.ScenePath, true));
                    placed = true;
                    continue;
                }
                list.Add(s);
            }
            if (!placed) list.Add(new EditorBuildSettingsScene(Level5Assets.ScenePath, true));
            list.Add(new EditorBuildSettingsScene(Level5Assets.OldScenePath, false));
            EditorBuildSettings.scenes = list.ToArray();
            int index = 0;
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                if (s.path == Level5Assets.ScenePath) Debug.Log("Level5Map: build index of " + s.path + " = " + index);
                index++;
            }
        }

        static void ApplyLevel5MushroomCityMap(Scene scene, LevelInfo level)
        {
            Progress("Level 5: placing the Mushroom City map", 0.6f);
            GameObject world = null, gameplay = null, cameraRoot = null, probeRoot = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "World") world = root;
                else if (root.name == "Gameplay") gameplay = root;
                else if (root.name == "Main Camera") cameraRoot = root;
                else if (root.name == "ReflectionProbe") probeRoot = root;
            }
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == L5NewMapName)
                    throw new System.Exception("the Mushroom City map is already in this scene");
            var data = Level5Assets.LoadRoute();
            var cityAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level5Assets.CityGlb);
            var path = gameplay ? gameplay.GetComponentInChildren<TrackPath>(true) : null;
            if (!world || !gameplay || !path || data == null || !cityAsset)
                throw new System.Exception("missing World/Gameplay/TrackPath/route data/MushroomCity.glb");

            var oldPathGo = new GameObject("L5_OldPathSnapshot");
            var oldPath = oldPathGo.AddComponent<TrackPath>();
            oldPath.points = new List<Vector3>(path.points);
            oldPath.closed = path.closed;
            oldPath.roadHalfWidth = path.roadHalfWidth;
            oldPath.Rebuild();

            int oldMapObjects = world.GetComponentsInChildren<Transform>(true).Length;
            Object.DestroyImmediate(world);

            var mapRoot = new GameObject(L5NewMapName).transform;
            var city = (GameObject)PrefabUtility.InstantiatePrefab(cityAsset, mapRoot);
            city.name = "MushroomCity";
            Debug.Log("Level5Map: shaders " + Level5Assets.DescribeShaders(city));

            int colliders = 0;
            foreach (var r in city.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || r.GetComponent<Collider>()) continue;
                string n = r.gameObject.name;
                if (Level5Assets.IsFloor(n)) r.gameObject.layer = LayerTrack;
                else if (Level5Assets.IsWall(n)) r.gameObject.layer = LayerEnvironment;
                else continue;
                r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                colliders++;
            }
            SetStatic(city);
            Physics.SyncTransforms();

            Progress("Level 5: laying the route on the race track", 0.7f);
            var points = new List<Vector3>();
            int count = data.route.Length / 3, misses = 0;
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(data.route[i * 3], data.route[i * 3 + 1], data.route[i * 3 + 2]);
                if (Level5TrackHeight(p, city.transform, out float y)) p.y = y;
                else misses++;
                points.Add(p);
            }
            if (misses > count / 3) throw new System.Exception("route does not line up with the track (" + misses + " of " + count + " points missed the road)");
            path.points = points;
            path.Rebuild();

            var walls = new GameObject("RouteWalls").transform;
            walls.SetParent(mapRoot, false);
            int wallCount = data.walls.Length / 6, capped = 0;
            int solidMask = 1 << LayerTrack | 1 << LayerEnvironment;
            for (int i = 0; i < wallCount; i++)
            {
                var a = new Vector3(data.walls[i * 6], data.walls[i * 6 + 1], data.walls[i * 6 + 2]);
                var b = new Vector3(data.walls[i * 6 + 3], data.walls[i * 6 + 4], data.walls[i * 6 + 5]);
                Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z);
                if (flat.sqrMagnitude < 0.0001f) continue;
                Vector3 mid = (a + b) * 0.5f;
                path.ClosestDistance(mid, out Vector3 near);
                float bottom = near.y - 1.5f, top = near.y + 3.5f;
                if (Physics.Raycast(new Vector3(mid.x, near.y + 0.3f, mid.z), Vector3.up, out RaycastHit over, 3.5f, solidMask, QueryTriggerInteraction.Ignore) && over.collider.transform.IsChildOf(city.transform))
                {
                    top = Mathf.Max(near.y + 1.2f, over.point.y - 0.2f);
                    capped++;
                }
                var wall = new GameObject("Wall");
                wall.transform.SetParent(walls, false);
                wall.layer = LayerInvisibleWall;
                wall.transform.position = new Vector3(mid.x, (bottom + top) * 0.5f, mid.z);
                wall.transform.rotation = Quaternion.LookRotation(flat);
                wall.AddComponent<BoxCollider>().size = new Vector3(0.6f, top - bottom, flat.magnitude + 0.3f);
            }
            SetStatic(walls.gameObject);
            Physics.SyncTransforms();

            Progress("Level 5: moving gameplay objects onto the new track", 0.8f);
            ArcadeKart kart = gameplay.GetComponentInChildren<ArcadeKart>(true);
            Vector3 kartPos = kart ? kart.transform.position : Vector3.zero;
            Quaternion kartRot = kart ? kart.transform.rotation : Quaternion.identity;
            int moved = 0;
            foreach (var t in Level5Movers(gameplay.transform, path.transform))
            {
                Level5Remap(t, oldPath, path, city.transform);
                moved++;
            }
            if (kart && cameraRoot)
            {
                Quaternion delta = kart.transform.rotation * Quaternion.Inverse(kartRot);
                cameraRoot.transform.position = kart.transform.position + delta * (cameraRoot.transform.position - kartPos);
                cameraRoot.transform.rotation = delta * cameraRoot.transform.rotation;
            }

            ApplyLevel5Sky(level);

            Bounds routeBounds = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) routeBounds.Encapsulate(p);
            if (probeRoot && probeRoot.TryGetComponent(out ReflectionProbe probe))
            {
                probeRoot.transform.position = routeBounds.center + Vector3.up * 8f;
                probe.size = new Vector3(routeBounds.size.x + 80f, 80f, routeBounds.size.z + 80f);
                Lightmapping.BakeReflectionProbe(probe, Level5Assets.ReflectionPath);
            }

            float oldLength = oldPath.Length;
            Object.DestroyImmediate(oldPathGo);
            Debug.Log("Level5Map: deleted " + oldMapObjects + " old map objects. Old route " + oldLength.ToString("F0") + " m -> new route " + path.Length.ToString("F0") + " m (" + points.Count + " points, " + misses + " without road hit), moved " + moved
                + " gameplay objects, " + colliders + " colliders, " + wallCount + " edge walls (" + capped + " capped under overpasses).");
        }

        static bool Level5TrackHeight(Vector3 p, Transform city, out float y)
        {
            y = p.y;
            float best = float.MaxValue;
            bool found = false;
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, p.y + 3f, p.z), Vector3.down, 8f, 1 << LayerTrack, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(city) || hit.distance >= best) continue;
                best = hit.distance;
                y = hit.point.y;
                found = true;
            }
            return found;
        }

        static List<Transform> Level5Movers(Transform gameplay, Transform trackPath)
        {
            var list = new List<Transform>();
            foreach (Transform child in gameplay)
            {
                if (child == trackPath) continue;
                bool container = child.childCount > 0 && child.GetComponents<Component>().Length == 1
                    && child.position.sqrMagnitude < 0.01f && child.rotation == Quaternion.identity;
                if (container)
                    foreach (Transform inner in child) list.Add(inner);
                else
                    list.Add(child);
            }
            return list;
        }

        static Vector3 Level5Anchor(Transform t)
        {
            bool any = false;
            Bounds b = default;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            Vector3 p = t.position;
            if (!any) return p;
            bool inside = p.x >= b.min.x - 1f && p.x <= b.max.x + 1f && p.z >= b.min.z - 1f && p.z <= b.max.z + 1f;
            return inside ? p : new Vector3(b.center.x, b.min.y, b.center.z);
        }

        static void Level5Remap(Transform t, TrackPath oldPath, TrackPath newPath, Transform city)
        {
            bool shop = t.GetComponent<FinalShopPurchase>() != null;
            Vector3 anchor = shop ? t.position : Level5Anchor(t);
            float dOld = oldPath.ClosestDistance(anchor, out Vector3 oldClosest);
            oldPath.Sample(dOld, out Vector3 oldForward);
            Vector3 oldFlat = Flat(oldForward);
            Vector3 rel = anchor - oldClosest;
            float lateral = Vector3.Dot(rel, oldPath.Right(oldForward));
            float along = Vector3.Dot(rel, oldFlat);
            float height = anchor.y - oldClosest.y;

            float dNew = dOld / Mathf.Max(1f, oldPath.Length) * newPath.Length;
            if (t.name == "BoostPad") dNew = FindStraight(newPath, dNew, 30f);
            else if (t.name == "JumpRamp") dNew = FindStraight(newPath, dNew, 40f);
            else if (shop) dNew = Level5ShopSpot(t, anchor, oldFlat, newPath, dNew, city);
            Vector3 newPoint = newPath.Sample(dNew, out Vector3 newForward);
            Vector3 newFlat = Flat(newForward);
            Vector3 target = newPoint + newPath.Right(newForward) * lateral + newFlat * along;
            target.y = (Level5TrackHeight(new Vector3(target.x, newPoint.y, target.z), city, out float roadY) ? roadY : newPoint.y) + height;

            Quaternion yaw = Quaternion.Euler(0f, Vector3.SignedAngle(oldFlat, newFlat, Vector3.up), 0f);
            Vector3 pivotOffset = t.position - anchor;
            t.position = target + yaw * pivotOffset;
            t.rotation = yaw * t.rotation;
        }

        static float Level5ShopSpot(Transform shop, Vector3 anchor, Vector3 oldFlat, TrackPath newPath, float preferred, Transform city)
        {
            var building = shop.GetComponent<FinalShopPurchase>().building;
            Vector3 offset = building ? building.position - anchor : Vector3.zero;
            float best = FindStraight(newPath, preferred, 30f);
            float bestScore = float.MaxValue;
            for (float d = preferred - 120f; d <= preferred + 120f; d += 4f)
            {
                float s = FindStraight(newPath, d, 20f);
                Vector3 p = newPath.Sample(s, out Vector3 f);
                Quaternion yaw = Quaternion.Euler(0f, Vector3.SignedAngle(oldFlat, Flat(f), Vector3.up), 0f);
                Vector3 spot = p + yaw * offset + Vector3.up * 2f;
                bool blocked = false;
                foreach (var c in Physics.OverlapBox(spot, new Vector3(3.5f, 1.6f, 2.5f), yaw, 1 << LayerEnvironment, QueryTriggerInteraction.Ignore))
                    if (c.transform.IsChildOf(city)) { blocked = true; break; }
                if (blocked) continue;
                float score = Mathf.Abs(s - preferred);
                if (score < bestScore) { bestScore = score; best = s; }
            }
            Debug.Log("Level5Map: shop placed at " + best.ToString("F0") + " m along the route (preferred " + preferred.ToString("F0") + " m, clear spot " + (bestScore < float.MaxValue) + ")");
            return best;
        }

        static void ApplyLevel5Sky(LevelInfo level)
        {
            Color top = new Color(0.14f, 0.16f, 0.40f);
            Color horizon = new Color(0.96f, 0.58f, 0.44f);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Level5Assets.SkyMaterialPath);
            if (!sky && RenderSettings.skybox)
            {
                Level5Assets.EnsureFolder(Level5Assets.MapFolder);
                sky = new Material(RenderSettings.skybox) { name = "M_Sky_L5_MushroomCity" };
                AssetDatabase.CreateAsset(sky, Level5Assets.SkyMaterialPath);
            }
            if (!sky) return;
            ConfigureSky(sky, top, horizon, level.SunColor, level.SunEuler, 0.25f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientSkyColor = Color.Lerp(top, Color.white, 0.3f) * 0.95f;
            RenderSettings.ambientEquatorColor = Color.Lerp(horizon, Color.white, 0.15f) * 0.75f;
            RenderSettings.fogColor = Color.Lerp(horizon, top, 0.35f);
        }
    }
}
