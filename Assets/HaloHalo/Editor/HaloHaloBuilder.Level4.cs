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
        const string L4BackupScene = "Level4_BACKUP_oldmap";
        const string L4RunFlag = Level4Assets.MapFolder + "/.run_level4_map";
        const string L4OldMapName = "World_OldMap (disabled)";
        const string L4NewMapName = "World_SunCityStrip";

        [InitializeOnLoadMethod]
        static void Level4AutoRun()
        {
            if (File.Exists(L4RunFlag)) EditorApplication.delayCall += Level4AutoRunWhenIdle;
        }

        static void Level4AutoRunWhenIdle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Level4AutoRunWhenIdle;
                return;
            }
            if (!File.Exists(L4RunFlag)) return;
            File.Delete(L4RunFlag);
            ApplyLevel4SunCityMapMenu();
        }

        [MenuItem("Halo-Halo Rush/Level 4 Map/Apply Sun City Strip Map", priority = 26)]
        public static void ApplyLevel4SunCityMapMenu()
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            try
            {
                Debug.Log("Level4Map: start");
                var level = LevelCatalog.Get(4);
                var grass = M("M_Grass");
                Vector2 grassTiling = grass ? grass.GetTextureScale("_BaseMap") : Vector2.one;
                string backupPath = ScenesDir + "/" + L4BackupScene + ".unity";
                if (!File.Exists(backupPath))
                {
                    BuildLevelScene(CopyLevel4Info(level, L4BackupScene));
                    Debug.Log("Level4Map: backup of the old map saved to " + backupPath);
                }
                BuildLevelScene(level);
                if (grass)
                {
                    grass.SetTextureScale("_BaseMap", grassTiling);
                    EditorUtility.SetDirty(grass);
                }
                var scene = SceneManager.GetActiveScene();
                ApplyLevel4SunCityMap(scene, level);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("Level4Map: done, saved " + scene.path);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Level4Map FAILED: " + e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Halo-Halo Rush/Level 4 Map/Delete Old Map Objects (after testing)", priority = 27)]
        public static void DeleteLevel4OldMap()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenesDir + "/" + LevelCatalog.Get(4).SceneName + ".unity");
            int removed = 0;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == L4OldMapName)
                {
                    Object.DestroyImmediate(root);
                    removed++;
                }
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Level4Map: deleted old map objects: " + removed);
        }

        static LevelInfo CopyLevel4Info(LevelInfo source, string sceneName)
        {
            var copy = new LevelInfo();
            foreach (var field in typeof(LevelInfo).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                field.SetValue(copy, field.GetValue(source));
            copy.SceneName = sceneName;
            return copy;
        }

        static void ApplyLevel4SunCityMap(Scene scene, LevelInfo level)
        {
            Progress("Level 4: placing the Sun City Strip map", 0.6f);
            GameObject world = null, gameplay = null, cameraRoot = null, probeRoot = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "World") world = root;
                else if (root.name == "Gameplay") gameplay = root;
                else if (root.name == "Main Camera") cameraRoot = root;
                else if (root.name == "ReflectionProbe") probeRoot = root;
            }
            var data = Level4Assets.LoadRoute();
            var cityAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level4Assets.CityGlb);
            var path = gameplay ? gameplay.GetComponentInChildren<TrackPath>(true) : null;
            if (!world || !gameplay || !path || data == null || !cityAsset)
                throw new System.Exception("missing World/Gameplay/TrackPath/route data/CityB.glb");

            var oldPathGo = new GameObject("L4_OldPathSnapshot");
            var oldPath = oldPathGo.AddComponent<TrackPath>();
            oldPath.points = new List<Vector3>(path.points);
            oldPath.closed = path.closed;
            oldPath.roadHalfWidth = path.roadHalfWidth;
            oldPath.Rebuild();

            world.name = L4OldMapName;
            world.SetActive(false);

            var mapRoot = new GameObject(L4NewMapName).transform;
            var holder = new GameObject("City").transform;
            holder.SetParent(mapRoot, false);
            holder.localScale = Vector3.one * Level4Assets.CityScale;
            var city = (GameObject)PrefabUtility.InstantiatePrefab(cityAsset, holder);
            city.name = "SunCityStrip";

            Level4DetectFlip(city, holder, out bool flipX, out bool flipZ);
            System.Func<float, float, Vector3> toLocal = (x, z) => new Vector3(flipX ? -x : x, 0f, flipZ ? -z : z);
            Vector3 centroid = Vector3.zero;
            int routeCount = data.route.Length / 2;
            for (int i = 0; i < routeCount; i++) centroid += toLocal(data.route[i * 2], data.route[i * 2 + 1]);
            centroid /= routeCount;
            holder.localPosition = new Vector3(-centroid.x, 0f, -centroid.z) * Level4Assets.CityScale;

            int fixedMaterials = Level4Assets.FixBrokenMaterials(city);
            Debug.Log("Level4Map: flipX=" + flipX + " flipZ=" + flipZ + ", repaired materials on " + fixedMaterials + " renderers. Shaders: " + Level4Assets.DescribeShaders(city));

            int colliders = 0;
            foreach (var r in city.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || r.GetComponent<Collider>()) continue;
                var surface = Level4Assets.Classify(r.sharedMaterial ? r.sharedMaterial.name : "", r.gameObject.name);
                if (surface == Level4Assets.Surface.None) continue;
                r.gameObject.layer = surface == Level4Assets.Surface.Road ? LayerTrack : surface == Level4Assets.Surface.Ground ? LayerGround : LayerEnvironment;
                r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                colliders++;
            }
            SetStatic(city);
            Physics.SyncTransforms();

            Progress("Level 4: laying the route on the city roads", 0.7f);
            var points = new List<Vector3>();
            int misses = 0;
            for (int i = 0; i < routeCount; i++)
            {
                Vector3 p = holder.TransformPoint(toLocal(data.route[i * 2], data.route[i * 2 + 1]));
                if (Level4CityHeight(p, holder, out float y)) p.y = y;
                else misses++;
                points.Add(p);
            }
            path.points = points;
            path.Rebuild();

            float cityHalfWidth = data.roadHalfWidth * Level4Assets.CityScale;
            int hiddenProps = 0;
            foreach (var t in city.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("PropBreakable") || !t.gameObject.activeSelf) continue;
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Vector3 c = rs[0].bounds.center;
                path.ClosestDistance(c, out Vector3 cp);
                if (new Vector2(c.x - cp.x, c.z - cp.z).magnitude < cityHalfWidth + 0.3f)
                {
                    t.gameObject.SetActive(false);
                    hiddenProps++;
                }
            }

            var walls = new GameObject("RouteWalls").transform;
            walls.SetParent(mapRoot, false);
            int wallCount = data.walls.Length / 4;
            for (int i = 0; i < wallCount; i++)
            {
                Vector3 a = holder.TransformPoint(toLocal(data.walls[i * 4], data.walls[i * 4 + 1]));
                Vector3 b = holder.TransformPoint(toLocal(data.walls[i * 4 + 2], data.walls[i * 4 + 3]));
                path.ClosestDistance((a + b) * 0.5f, out Vector3 near);
                Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z);
                if (flat.sqrMagnitude < 0.0001f) continue;
                var wall = new GameObject("Wall");
                wall.transform.SetParent(walls, false);
                wall.layer = LayerInvisibleWall;
                wall.transform.position = new Vector3((a.x + b.x) * 0.5f, near.y + 1f, (a.z + b.z) * 0.5f);
                wall.transform.rotation = Quaternion.LookRotation(flat);
                wall.AddComponent<BoxCollider>().size = new Vector3(0.6f, 5f, flat.magnitude + 0.3f);
            }
            SetStatic(walls.gameObject);
            Physics.SyncTransforms();

            Progress("Level 4: moving gameplay objects onto the new road", 0.8f);
            ArcadeKart kart = gameplay.GetComponentInChildren<ArcadeKart>(true);
            Vector3 kartPos = kart ? kart.transform.position : Vector3.zero;
            Quaternion kartRot = kart ? kart.transform.rotation : Quaternion.identity;
            int moved = 0;
            foreach (var t in Level4Movers(gameplay.transform, path.transform))
            {
                Level4Remap(t, oldPath, path, holder);
                moved++;
            }
            if (kart && cameraRoot)
            {
                Quaternion delta = kart.transform.rotation * Quaternion.Inverse(kartRot);
                cameraRoot.transform.position = kart.transform.position + delta * (cameraRoot.transform.position - kartPos);
                cameraRoot.transform.rotation = delta * cameraRoot.transform.rotation;
            }

            ApplyLevel4Sky(level);

            Bounds routeBounds = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) routeBounds.Encapsulate(p);
            if (probeRoot && probeRoot.TryGetComponent(out ReflectionProbe probe))
            {
                probeRoot.transform.position = routeBounds.center + Vector3.up * 6f;
                probe.size = new Vector3(routeBounds.size.x + 60f, 60f, routeBounds.size.z + 60f);
                Lightmapping.BakeReflectionProbe(probe, ScenesDir + "/" + level.SceneName + "/ReflectionProbe.exr");
            }

            Object.DestroyImmediate(oldPathGo);
            Debug.Log("Level4Map: old route " + oldPath.Length.ToString("F0") + " m -> new route " + path.Length.ToString("F0") + " m (" + points.Count + " points, " + misses + " without road hit), moved " + moved
                + " gameplay objects, " + colliders + " colliders, " + wallCount + " edge walls, hid " + hiddenProps + " props on the road.");
        }

        static void Level4DetectFlip(GameObject city, Transform holder, out bool flipX, out bool flipZ)
        {
            float minX = float.MaxValue, minZ = float.MaxValue;
            foreach (var r in city.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.sharedMaterial || r.sharedMaterial.name.IndexOf("Asphalt_CenterLine", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                Vector3 a = holder.InverseTransformPoint(r.bounds.min);
                Vector3 b = holder.InverseTransformPoint(r.bounds.max);
                minX = Mathf.Min(minX, Mathf.Min(a.x, b.x));
                minZ = Mathf.Min(minZ, Mathf.Min(a.z, b.z));
            }
            flipX = Mathf.Abs(minX + Level4Assets.GltfCenterLineMaxX) < Mathf.Abs(minX - Level4Assets.GltfCenterLineMinX);
            flipZ = minZ < 0f;
            Debug.Log("Level4Map: centre-line local min x=" + minX.ToString("F1") + " min z=" + minZ.ToString("F1"));
        }

        static bool Level4CityHeight(Vector3 p, Transform city, out float y)
        {
            y = p.y;
            float best = float.MaxValue;
            bool found = false;
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, p.y + 40f, p.z), Vector3.down, 90f, 1 << LayerTrack | 1 << LayerGround, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(city) || hit.distance >= best) continue;
                best = hit.distance;
                y = hit.point.y;
                found = true;
            }
            return found;
        }

        static List<Transform> Level4Movers(Transform gameplay, Transform trackPath)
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

        static Vector3 Level4Anchor(Transform t)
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

        static void Level4Remap(Transform t, TrackPath oldPath, TrackPath newPath, Transform city)
        {
            Vector3 anchor = Level4Anchor(t);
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
            Vector3 newPoint = newPath.Sample(dNew, out Vector3 newForward);
            Vector3 newFlat = Flat(newForward);
            Vector3 target = newPoint + newPath.Right(newForward) * lateral + newFlat * along;
            target.y = (Level4CityHeight(target, city, out float roadY) ? roadY : newPoint.y) + height;

            Quaternion yaw = Quaternion.Euler(0f, Vector3.SignedAngle(oldFlat, newFlat, Vector3.up), 0f);
            Vector3 pivotOffset = t.position - anchor;
            t.position = target + yaw * pivotOffset;
            t.rotation = yaw * t.rotation;
        }

        static void ApplyLevel4Sky(LevelInfo level)
        {
            Color top = new Color(0.30f, 0.54f, 0.92f);
            Color horizon = new Color(0.80f, 0.89f, 0.98f);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Level4Assets.SkyMaterialPath);
            if (!sky && RenderSettings.skybox)
            {
                Level4Assets.EnsureFolder(Level4Assets.MapFolder);
                sky = new Material(RenderSettings.skybox) { name = "M_Sky_L4_SunCity" };
                AssetDatabase.CreateAsset(sky, Level4Assets.SkyMaterialPath);
            }
            if (!sky) return;
            ConfigureSky(sky, top, horizon, new Color(1f, 0.95f, 0.86f), level.SunEuler, 0.3f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientSkyColor = Color.Lerp(top, Color.white, 0.25f) * 0.95f;
            RenderSettings.ambientEquatorColor = Color.Lerp(horizon, Color.white, 0.15f) * 0.75f;
            RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.94f);
        }
    }
}
