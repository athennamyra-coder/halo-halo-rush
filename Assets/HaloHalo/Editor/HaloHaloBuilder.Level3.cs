using System.Collections.Generic;
using KartGame.KartSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        const string PlayerKartPrefab = PrefabsDir + "/PlayerKart.prefab";
        static readonly Vector3 L3AlleyTop = new Vector3(-40f, 0f, -4f);
        static readonly Vector3 L3AlleyBottom = new Vector3(-40f, 0f, -56f);
        const float L3AlleyHalfWidth = 2.4f;
        const float L3SidewalkWidth = 2.6f;
        const float L3FrontageGap = 0.4f;

        struct Footprint
        {
            public Vector3 center;
            public Vector3 forward;
            public float halfWidth;
            public float halfDepth;
        }

        class Zone
        {
            public string name;
            public float from;
            public float to;
        }

        static readonly Zone[] L3Zones =
        {
            new Zone { name = "Entrance", from = 0f, to = 0.14f },
            new Zone { name = "FruitVeg", from = 0.14f, to = 0.42f },
            new Zone { name = "WetMarket", from = 0.42f, to = 0.6f },
            new Zone { name = "DryGoods", from = 0.6f, to = 0.8f },
            new Zone { name = "Residential", from = 0.8f, to = 1f }
        };

        static int ZoneAt(float fraction)
        {
            fraction = Mathf.Repeat(fraction, 1f);
            for (int i = 0; i < L3Zones.Length; i++) if (fraction >= L3Zones[i].from && fraction < L3Zones[i].to) return i;
            return L3Zones.Length - 1;
        }

        [MenuItem("Halo-Halo Rush/Rebuild Level 3 (Palengke Panic)", priority = 25)]
        public static void RebuildLevel3()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                BuildLevel3All(LevelCatalog.Get(3));
                ConfigureBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Halo-Halo Rush/Rebuild Shared Player Kart Prefab", priority = 30)]
        public static void RebuildPlayerKartPrefab()
        {
            EnsurePlayerKartPrefab(true);
        }

        static void BuildLevel3All(LevelInfo level)
        {
            Progress("Preparing Level 3 assets", 0.2f);
            Level3Assets.PrepareAll();
            ApplyMangoModel();
            EnsurePesoFont();
            EnsureCoinPrefabs(false);
            WriteMessages();
            BuildLevel3Scene(level);
        }

        static void ApplyMangoModel()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(ResourcesDir + "/HaloHaloAssets.asset");
            var mango = AssetDatabase.LoadAssetAtPath<GameObject>(Level3Assets.MangoPrefab);
            if (!assets || !mango) return;
            assets.ingredientModels[(int)Ingredient.Mango] = mango;
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
        }

        public static GameObject EnsurePlayerKartPrefab(bool rebuild)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerKartPrefab);
            if (existing && !rebuild) return existing;
            if (!AssetDatabase.IsValidFolder(PrefabsDir)) AssetDatabase.CreateFolder(Root, "Prefabs");
            var temp = new GameObject("TempStart").transform;
            var kart = CreateKart(null, temp, LevelCatalog.Get(1));
            ConvertToVespa(kart);
            kart.gameObject.name = "PlayerKart";
            kart.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            kart.gameObject.AddComponent<KartColorApplier>(); // garage color in every level
            var prefab = PrefabUtility.SaveAsPrefabAsset(kart.gameObject, PlayerKartPrefab);
            Object.DestroyImmediate(kart.gameObject);
            Object.DestroyImmediate(temp.gameObject);
            return prefab;
        }

        static ArcadeKart CreatePlayerKart(Transform parent, Transform start, LevelInfo level)
        {
            var prefab = EnsurePlayerKartPrefab(false);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = "PlayerKart";
            go.transform.SetPositionAndRotation(start.position, start.rotation);
            var kart = go.GetComponent<ArcadeKart>();
            var effects = go.GetComponent<KartEffects>();
            if (effects)
            {
                bool rural = level.Theme == Theme.Baryo || level.Theme == Theme.Niyugan || level.Theme == Theme.Manggahan;
                effects.dirtLayers = rural ? (1 << LayerGround | 1 << LayerEnvironment | 1 << LayerTrack) : (1 << LayerGround | 1 << LayerEnvironment);
                effects.dustColor = level.Theme == Theme.UbeHills ? new Color(0.76f, 0.66f, 0.72f) : new Color(0.8f, 0.66f, 0.48f);
            }
            return kart;
        }

        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        static bool Overlaps(Footprint a, Footprint b)
        {
            Vector2 ca = XZ(a.center), cb = XZ(b.center);
            Vector2 fa = XZ(a.forward).normalized, fb = XZ(b.forward).normalized;
            Vector2 ra = new Vector2(fa.y, -fa.x), rb = new Vector2(fb.y, -fb.x);
            Vector2[] axes = { fa, ra, fb, rb };
            Vector2 d = cb - ca;
            foreach (var axis in axes)
            {
                float pa = Mathf.Abs(Vector2.Dot(fa, axis)) * a.halfDepth + Mathf.Abs(Vector2.Dot(ra, axis)) * a.halfWidth;
                float pb = Mathf.Abs(Vector2.Dot(fb, axis)) * b.halfDepth + Mathf.Abs(Vector2.Dot(rb, axis)) * b.halfWidth;
                if (Mathf.Abs(Vector2.Dot(d, axis)) > pa + pb) return false;
            }
            return true;
        }

        static IEnumerable<Vector3> Corners(Footprint f)
        {
            Vector3 fw = Flat(f.forward);
            Vector3 rt = Vector3.Cross(Vector3.up, fw);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    yield return f.center + fw * f.halfDepth * i + rt * f.halfWidth * j;
            yield return f.center;
            yield return f.center + fw * f.halfDepth;
            yield return f.center - fw * f.halfDepth;
            yield return f.center + rt * f.halfWidth;
            yield return f.center - rt * f.halfWidth;
        }

        static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 pp = XZ(p), aa = XZ(a), bb = XZ(b);
            Vector2 ab = bb - aa;
            float t = Mathf.Clamp01(Vector2.Dot(pp - aa, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(pp, aa + ab * t);
        }

        class TownPlan
        {
            public TrackPath path;
            public float halfWidth;
            public float roadY;
            public Vector3 alleyA;
            public Vector3 alleyB;
            public float alleyFrom;
            public float alleyTo;
            public List<Footprint> placed = new List<Footprint>();
            public Bounds area;

            public bool Clear(Footprint f, float roadClearance)
            {
                foreach (var c in Corners(f))
                {
                    path.ClosestDistance(c, out Vector3 closest);
                    if (Vector2.Distance(XZ(c), XZ(closest)) < roadClearance) return false;
                    if (SegmentDistance(c, alleyA, alleyB) < L3AlleyHalfWidth + 0.8f) return false;
                    if (!area.Contains(new Vector3(c.x, area.center.y, c.z))) return false;
                }
                foreach (var p in placed) if (Overlaps(f, p)) return false;
                return true;
            }
        }

        public static void BuildLevel3Scene(LevelInfo level)
        {
            Progress("Building Level 3: Palengke Panic", 0.5f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var random = new System.Random(3303);
            var world = new GameObject("World").transform;
            var town = new GameObject("PalengkeTown").transform;
            town.SetParent(world, false);
            var gameplay = new GameObject("Gameplay").transform;

            var roadPattern = new GameObject("RoadPattern").transform;
            roadPattern.SetParent(world, false);
            var trackAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TrackPrefab(level.Layout));
            var track = (GameObject)PrefabUtility.InstantiatePrefab(trackAsset, roadPattern);
            track.name = "Track_" + level.Layout;
            var trackBounds = RendererBounds(track);
            track.transform.position += new Vector3(-trackBounds.center.x, -(trackBounds.min.y), -trackBounds.center.z);
            foreach (var t in track.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LayerTrack;
            foreach (var r in track.GetComponentsInChildren<MeshRenderer>(true))
            {
                string material = r.sharedMaterial ? r.sharedMaterial.name : "";
                r.sharedMaterial = material.Contains("Lane") ? Level3Assets.Get("L3_FadedLane") : Level3Assets.Get("L3_WetRoad");
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            SetStatic(track);
            Physics.SyncTransforms();

            var points = TrackTracer.Trace(track.transform, out float halfWidth);
            if (level.Reversed) points.Reverse();
            var pathGo = new GameObject("TrackPath");
            pathGo.transform.SetParent(roadPattern, false);
            var path = pathGo.AddComponent<TrackPath>();
            path.points = points;
            path.roadHalfWidth = Mathf.Clamp(halfWidth, 3.5f, 5.5f);
            path.closed = true;
            path.Rebuild();
            halfWidth = path.roadHalfWidth;
            float length = path.Length;
            float roadY = 0f;
            foreach (var p in points) roadY += p.y;
            roadY /= Mathf.Max(1, points.Count);
            trackBounds = RendererBounds(track);
            var waypoints = BuildWaypointPath(roadPattern, path);
            Debug.Log("Halo-Halo Rush Level 3 road pattern: " + points.Count + " points, " + length.ToString("F0") + " m, half width " + halfWidth.ToString("F1") + ", road y " + roadY.ToString("F2") + ", waypoints " + waypoints.childCount);

            SetupLevel3Environment(scene, level, world, trackBounds, roadY);

            var plan = new TownPlan
            {
                path = path,
                halfWidth = halfWidth,
                roadY = roadY,
                area = new Bounds(trackBounds.center, new Vector3(trackBounds.size.x + 70f, 200f, trackBounds.size.z + 70f))
            };
            float alleyFrom = path.ClosestDistance(L3AlleyTop, out Vector3 alleyA);
            float alleyTo = path.ClosestDistance(L3AlleyBottom, out Vector3 alleyB);
            plan.alleyA = alleyA;
            plan.alleyB = alleyB;
            plan.alleyFrom = alleyFrom;
            plan.alleyTo = alleyTo;

            BuildStreetEdges(world, path, halfWidth, roadY, plan);
            BuildAlley(world, gameplay, plan, random);
            BuildLevel3Walls(gameplay, plan);

            prefabSizes.Clear();
            var occupied = new List<Occupied>();
            float finishDistance = 9f;
            var start = new GameObject("StartPoint").transform;
            start.SetParent(gameplay, false);
            Vector3 startPos = path.Sample(0f, out Vector3 startForward);
            start.position = startPos + Vector3.up * 0.3f;
            start.rotation = Quaternion.LookRotation(Flat(startForward));
            CreateFinishLine(gameplay, path, finishDistance, halfWidth);
            occupied.Add(new Occupied { position = path.Sample(finishDistance, out _), radius = 10f });
            BarangayArch(town, path, 26f, halfWidth);
            occupied.Add(new Occupied { position = path.Sample(26f, out _), radius = 6f });

            var checkpoints = new List<Checkpoint>();
            float[] cpFractions = { 0.2f, 0.4f, 0.62f, 0.86f };
            foreach (var f in cpFractions)
            {
                float d = SkipAlleyRange(length * f, plan, length);
                var cp = CreateBambooCheckpoint(gameplay, path, d, halfWidth, checkpoints.Count);
                checkpoints.Add(cp);
                occupied.Add(new Occupied { position = path.Sample(d, out _), radius = 8f });
            }

            Transform npcRoot = null;
            BuildNenaFruitStall(town, npcRoot, plan, length - 14f, -1);
            float titoDistance = length * 0.27f;
            BuildTitoFruitStall(town, npcRoot, plan, titoDistance, 1);

            BuildEntranceZone(town, gameplay, plan, random, occupied);
            BuildFrontage(town, plan, random);
            BuildBackRows(town, plan, random);
            FillTown(town, plan, random);
            BuildTownDetails(town, plan, random, occupied);
            var people = BuildPeople(town, plan, random);

            var pickups = new GameObject("Mangoes").transform;
            pickups.SetParent(gameplay, false);
            PlaceMangoes(level, plan, pickups, occupied, random);
            BuildLevel3Obstacles(gameplay, plan, occupied, random);
            var traffic = BuildTraffic(gameplay, plan, random);
            PlaceLevel3Coins(gameplay, plan);
            PlaceLevel3Messages(gameplay, plan);

            var kart = CreatePlayerKart(gameplay, start, level);
            var camera = CreateCamera(kart);
            camera.distance = 5.6f;
            camera.height = 2.2f;
            camera.obstructionLayers = 0;

            var managerGo = new GameObject("LevelManager");
            var manager = managerGo.AddComponent<LevelManager>();
            manager.levelNumber = level.Number;
            manager.kart = kart;
            manager.chaseCamera = camera;
            manager.track = path;
            manager.startPoint = start;
            manager.checkpoints = checkpoints;
            manager.pickupRoot = pickups;
            managerGo.AddComponent<MarketAmbience>();
            managerGo.AddComponent<RainFX>();
            managerGo.AddComponent<KillZone>().minimumHeight = -12f;

            BakeReflections(level.SceneName, trackBounds.center, new Vector3(trackBounds.size.x + 60f, 50f, trackBounds.size.z + 60f));
            PersistMeshes(level.SceneName);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + level.SceneName + ".unity");
            Debug.Log("Halo-Halo Rush Level 3 built: " + plan.placed.Count + " buildings, " + people + " people, " + traffic + " vehicles.");
        }

        static void PlaceLevel3Coins(Transform gameplay, TownPlan plan)
        {
            var root = new GameObject("Coins").transform;
            root.SetParent(gameplay, false);
            var path = plan.path;
            float L = path.Length;
            float a = Mathf.Min(plan.alleyFrom, plan.alleyTo);
            float b = Mathf.Max(plan.alleyFrom, plan.alleyTo);
            System.Func<Vector3, bool> skip = pos => Physics.CheckSphere(pos + Vector3.up * 0.9f, 0.8f, ~(1 << LayerTrack | 1 << LayerGround | 1 << LayerInvisibleWall), QueryTriggerInteraction.Collide);
            int placed = PlaceCoinGroups(root, path, 14f, a - 6f, 5, plan.halfWidth, 301, skip);
            placed += PlaceCoinGroups(root, path, b + 6f, L - 4f, 8, plan.halfWidth, 302, skip);
            placed += PlaceCoinGroups(root, path, a + 2f, b - 2f, 1, plan.halfWidth, 303, skip);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = Vector3.Lerp(plan.alleyA, plan.alleyB, 0.25f + i * 0.25f);
                SpawnCoin(new Vector3(p.x, plan.roadY, p.z), root, 5);
            }
            float[] edges = { 0.33f, 0.71f };
            foreach (var f in edges)
            {
                Vector3 p = path.Sample(SkipAlleyRange(L * f, plan, L), out Vector3 fw);
                SpawnCoin(p + path.Right(fw) * (plan.halfWidth - 0.6f), root, 5);
            }
            Debug.Log("Halo-Halo Rush Level 3 coins: " + (placed + 5) + " pieces");
        }

        static void PlaceLevel3Messages(Transform gameplay, TownPlan plan)
        {
            var root = new GameObject("MessageTriggers").transform;
            root.SetParent(gameplay, false);
            var path = plan.path;
            float L = path.Length;
            float alleyStart = Mathf.Min(plan.alleyFrom, plan.alleyTo);
            path.Sample(alleyStart, out Vector3 f);
            Vector3 toAlley = Flat(plan.alleyB - plan.alleyA);
            string side = Vector3.Dot(path.Right(f), toAlley) > 0f ? "kanan" : "kaliwa";
            PlaceMessageTrigger(root, path, 16f, plan.halfWidth, null, "Sundan ang daan papunta sa palengke →");
            PlaceMessageTrigger(root, path, L * 0.17f, plan.halfWidth, "Msg_L3_Coins", "Ingat! Traysikel sa unahan!");
            PlaceMessageTrigger(root, path, Mathf.Max(20f, alleyStart - 18f), plan.halfWidth, "Msg_L3_Hint", "Shortcut sa " + side + "! Eskinita sa pagitan ng mga puwesto.");
            PlaceMessageTrigger(root, path, SkipAlleyRange(L * 0.43f, plan, L), plan.halfWidth, null, "Basang palengke! Madulas ang daan.");
            PlaceMessageTrigger(root, path, SkipAlleyRange(L * 0.62f, plan, L), plan.halfWidth, null, "Kariton sa unahan! Dahan-dahan.");
            PlaceMessageTrigger(root, path, L * 0.92f, plan.halfWidth, null, "Malapit na ang finish! Bilisan!");
        }

        static float SkipAlleyRange(float d, TownPlan plan, float length)
        {
            float a = Mathf.Min(plan.alleyFrom, plan.alleyTo) - 6f;
            float b = Mathf.Max(plan.alleyFrom, plan.alleyTo) + 6f;
            if (d > a && d < b) return d - a < b - d ? a - 4f : b + 4f;
            return d;
        }

        static Transform BuildWaypointPath(Transform parent, TrackPath path)
        {
            var root = new GameObject("WaypointPath").transform;
            root.SetParent(parent, false);
            float step = 6f;
            int index = 0;
            for (float d = 0f; d < path.Length; d += step)
            {
                Vector3 p = path.Sample(d, out Vector3 f);
                var w = new GameObject("Waypoint_" + index.ToString("000")).transform;
                w.SetParent(root, false);
                w.position = p;
                w.rotation = Quaternion.LookRotation(Flat(f));
                index++;
            }
            return root;
        }

        static void SetupLevel3Environment(UnityEngine.SceneManagement.Scene scene, LevelInfo level, Transform world, Bounds trackBounds, float roadY)
        {
            if (!M("M_Sky_L3")) SaveMaterial("M_Sky_L3", new Material(Shader.Find("HaloHalo/FiestaSkybox")));
            SetupEnvironment(scene, level.SkyTop, level.SkyHorizon, level.SunColor, level.SunEuler, level.FogColor, "M_Sky_L3", 35f, 230f);
            var sky = M("M_Sky_L3");
            ConfigureSky(sky, level.SkyTop, level.SkyHorizon, level.SunColor, level.SunEuler, 0.85f);
            if (sky.HasProperty("_CloudShade")) sky.SetColor("_CloudShade", new Color(0.62f, 0.66f, 0.72f));
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.7f, 0.74f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.4f, 0.38f);
            RenderSettings.sun.intensity = 0.95f;
            RenderSettings.sun.shadowStrength = 0.35f;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "TownGround";
            ground.transform.SetParent(world, false);
            ground.transform.position = new Vector3(trackBounds.center.x, roadY - 0.06f, trackBounds.center.z);
            ground.transform.localScale = Vector3.one * 60f;
            var mat = Level3Assets.Get("L3_Ground");
            ground.GetComponent<MeshRenderer>().sharedMaterial = mat;
            ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            ground.layer = LayerGround;
            SetStatic(ground);
        }

        static Mesh StripMesh(TrackPath path, float inner, float outer, float yInner, float yOuter, float uvScale, System.Func<Vector3, bool> skip = null)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int side = -1; side <= 1; side += 2)
            {
                int baseIndex = -1;
                float v = 0f;
                Vector3 last = Vector3.zero;
                for (float d = 0f; d <= path.Length + 0.01f; d += 1f)
                {
                    Vector3 a = path.Sample(Mathf.Min(d, path.Length - 0.001f), out Vector3 f);
                    Vector3 right = path.Right(f);
                    Vector3 pi = a + right * side * inner;
                    Vector3 po = a + right * side * outer;
                    if (d > 0f) v += Vector3.Distance(last, a) / uvScale;
                    last = a;
                    if (skip != null && (skip(pi) || skip(po)))
                    {
                        baseIndex = -1;
                        continue;
                    }
                    pi.y = a.y + yInner;
                    po.y = a.y + yOuter;
                    int index = vertices.Count;
                    vertices.Add(pi);
                    vertices.Add(po);
                    uvs.Add(new Vector2(0f, v));
                    uvs.Add(new Vector2((outer - inner) / uvScale, v));
                    if (baseIndex >= 0)
                    {
                        triangles.Add(baseIndex); triangles.Add(index); triangles.Add(baseIndex + 1);
                        triangles.Add(baseIndex + 1); triangles.Add(index); triangles.Add(index + 1);
                    }
                    baseIndex = index;
                }
            }
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 p0 = vertices[triangles[i]], p1 = vertices[triangles[i + 1]], p2 = vertices[triangles[i + 2]];
                if (Vector3.Cross(p1 - p0, p2 - p0).y < 0f)
                {
                    int swap = triangles[i + 1];
                    triangles[i + 1] = triangles[i + 2];
                    triangles[i + 2] = swap;
                }
            }
            var mesh = new Mesh { name = "Strip" };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void BuildStreetEdges(Transform parent, TrackPath path, float halfWidth, float roadY, TownPlan plan)
        {
            var root = new GameObject("StreetEdges").transform;
            root.SetParent(parent, false);
            System.Func<Vector3, bool> alley = p => SegmentDistance(p, plan.alleyA, plan.alleyB) < L3AlleyHalfWidth + 0.3f;
            float canalIn = halfWidth + 0.05f;
            float canalOut = halfWidth + 0.75f;
            var canal = MeshFactory.CreateMeshObject("Canal", StripMesh(path, canalIn, canalOut, -0.35f, -0.35f, 2f, alley), Level3Assets.Get("L3_CanalWater"), root);
            canal.layer = LayerGround;
            var canalWall = MeshFactory.CreateMeshObject("CanalLip", StripMesh(path, canalOut, canalOut + 0.18f, 0.12f, 0.12f, 1f, alley), Level3Assets.Get("L3_CanalWall"), root);
            var sidewalk = MeshFactory.CreateMeshObject("Sidewalk", StripMesh(path, canalOut + 0.18f, canalOut + 0.18f + L3SidewalkWidth, 0.15f, 0.15f, 2.5f, alley), Level3Assets.Get("L3_Sidewalk"), root);
            sidewalk.GetComponent<MeshRenderer>().receiveShadows = true;
            var curb = MeshFactory.CreateMeshObject("Curb", StripMesh(path, halfWidth - 0.05f, halfWidth + 0.05f, 0.02f, 0.14f, 1f, alley), Level3Assets.Get("L3_Curb"), root);
            foreach (Transform t in root) t.gameObject.layer = LayerGround;
            SetStatic(root.gameObject);
        }

        static void BuildAlley(Transform parent, Transform gameplay, TownPlan plan, System.Random random)
        {
            var root = new GameObject("MarketAlley").transform;
            root.SetParent(parent, false);
            Vector3 a = plan.alleyA;
            Vector3 b = plan.alleyB;
            Vector3 dir = Flat(b - a);
            float len = Vector3.Distance(XZ(a), XZ(b));
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "AlleyFloor";
            floor.transform.SetParent(root, false);
            floor.transform.position = (a + b) * 0.5f + Vector3.down * 0.05f;
            floor.transform.rotation = Quaternion.LookRotation(dir);
            floor.transform.localScale = new Vector3(L3AlleyHalfWidth * 2f + 0.6f, 0.12f, len);
            floor.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Sidewalk");
            floor.layer = LayerTrack;
            SetStatic(floor);
            var sign = new GameObject("EskinitaSign").transform;
            sign.SetParent(root, false);
            sign.position = a + dir * 3f + Vector3.up * 3.2f;
            sign.rotation = Quaternion.LookRotation(-dir);
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(3.2f, 0.7f, 0.12f, 0.2f, 2), Level3Assets.Get("L3_Tarp2"), sign, true);
            var label = Text3D.Create("Label", sign, "ESKINITA", 4.5f, FiestaPalette.Ink, Color.white, 2, 0.015f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.1f);
            var signB = Object.Instantiate(sign.gameObject, root).transform;
            signB.position = b - dir * 3f + Vector3.up * 3.2f;
            signB.rotation = Quaternion.LookRotation(dir);
            for (int i = 0; i < 6; i++)
            {
                float t = (i + 0.5f) / 6f;
                Vector3 p = Vector3.Lerp(a, b, t);
                var tarp = MeshFactory.CreateMeshObject("AlleyTarp", MeshFactory.RoundedSlab(L3AlleyHalfWidth * 2f + 1.2f, 0.04f, len / 6f - 0.2f, 0.05f, 1), Level3Assets.Get("L3_Tarp" + (i % 6)), root, true);
                tarp.transform.position = p + Vector3.up * 3.1f;
                tarp.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 4f : -4f);
            }
        }

        static void BuildLevel3Walls(Transform parent, TownPlan plan)
        {
            var root = new GameObject("InvisibleWalls").transform;
            root.SetParent(parent, false);
            var path = plan.path;
            float offset = plan.halfWidth + 0.35f;
            float step = 2f;
            Vector3 dir = Flat(plan.alleyB - plan.alleyA);
            for (int side = -1; side <= 1; side += 2)
            {
                for (float d = 0f; d < path.Length; d += step)
                {
                    Vector3 a = path.Sample(d, out Vector3 fa) + path.Right(fa) * side * offset;
                    Vector3 b = path.Sample(Mathf.Min(d + step, path.Length), out Vector3 fb) + path.Right(fb) * side * offset;
                    Vector3 mid = (a + b) * 0.5f;
                    if (SegmentDistance(mid, plan.alleyA, plan.alleyB) < L3AlleyHalfWidth + 0.2f) continue;
                    WallSegment(root, a, b, 5f);
                }
            }
            Vector3 rightA = Vector3.Cross(Vector3.up, dir);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = plan.alleyA + rightA * side * (L3AlleyHalfWidth + 0.2f) + dir * (plan.halfWidth - 0.5f);
                Vector3 b = plan.alleyB + rightA * side * (L3AlleyHalfWidth + 0.2f) - dir * (plan.halfWidth - 0.5f);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 3f));
                for (int i = 0; i < n; i++) WallSegment(root, Vector3.Lerp(a, b, i / (float)n), Vector3.Lerp(a, b, (i + 1) / (float)n), 5f, "AlleyWall");
            }
        }

        static void BarangayArch(Transform parent, TrackPath path, float distance, float halfWidth)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            Vector3 right = path.Right(forward);
            var root = new GameObject("BarangaySign").transform;
            root.SetParent(parent, false);
            float span = halfWidth + 3.2f;
            for (int s = -1; s <= 1; s += 2)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "ArchPost";
                post.transform.SetParent(root, false);
                post.transform.position = p + right * s * span + Vector3.up * 3f;
                post.transform.rotation = Quaternion.LookRotation(Flat(forward));
                post.transform.localScale = new Vector3(0.6f, 6f, 0.6f);
                post.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Trim");
                post.layer = LayerEnvironment;
            }
            var banner = new GameObject("Banner").transform;
            banner.SetParent(root, false);
            banner.position = p + Vector3.up * 5.6f;
            banner.rotation = Quaternion.LookRotation(Flat(forward));
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(span * 2f + 0.6f, 1.3f, 0.3f, 0.3f, 2), Level3Assets.Get("L3_Tarp0"), banner, true);
            var label = Text3D.Create("Label", banner, "PALENGKE NG BARANGAY", 6.2f, FiestaPalette.Yellow, FiestaPalette.Ink, 3, 0.03f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.2f);
            var back = Text3D.Create("Back", banner, "SALAMAT PO! BALIK KAYO!", 5.4f, Color.white, FiestaPalette.Ink, 3, 0.03f, true);
            back.transform.localPosition = new Vector3(0f, 0.02f, 0.2f);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Banderitas.Create("ArchBunting", root, p + Vector3.up * 4.7f - right * span, p + Vector3.up * 4.7f + right * span, 0.8f, 0.5f, 0);
            SetStatic(root.gameObject);
        }

        static GameObject PlaceL3(string prefabPath, Vector3 position, Quaternion rotation, Transform parent, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!asset) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static readonly Dictionary<string, Vector2> prefabSizes = new Dictionary<string, Vector2>();

        static Vector2 PrefabSize(string prefabPath)
        {
            if (prefabSizes.TryGetValue(prefabPath, out var cached)) return cached;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!asset) return Vector2.one;
            var instance = (GameObject)Object.Instantiate(asset);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var bounds = RendererBounds(instance);
            Object.DestroyImmediate(instance);
            var size = new Vector2(Mathf.Max(0.5f, bounds.size.x), Mathf.Max(0.5f, bounds.size.z));
            prefabSizes[prefabPath] = size;
            return size;
        }

        static void Recolor(GameObject go, string materialName, System.Func<Renderer, bool> filter = null)
        {
            var m = Level3Assets.Get(materialName);
            if (!m) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (filter != null && !filter(r)) continue;
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = m;
                r.sharedMaterials = shared;
            }
        }

        static bool TryPlaceFacingRoad(TownPlan plan, string prefab, float d, int side, float frontOffset, float roadClearance, Transform parent, bool frontIsMinusZ, out GameObject go, out Footprint footprint, float extraYaw = 0f)
        {
            go = null;
            Vector2 size = PrefabSize(prefab);
            Vector3 p = plan.path.Sample(d, out Vector3 f);
            Vector3 right = plan.path.Right(f) * side;
            float depth = size.y;
            Vector3 center = p + right * (frontOffset + depth * 0.5f);
            Vector3 towardRoad = -right;
            Vector3 forward = frontIsMinusZ ? -towardRoad : towardRoad;
            footprint = new Footprint { center = center, forward = forward, halfWidth = size.x * 0.5f + 0.2f, halfDepth = depth * 0.5f + 0.2f };
            if (!plan.Clear(footprint, roadClearance)) return false;
            center.y = plan.roadY + 0.15f;
            go = PlaceL3(prefab, center, Quaternion.LookRotation(forward) * Quaternion.Euler(0f, extraYaw, 0f), parent);
            if (!go) return false;
            plan.placed.Add(footprint);
            return true;
        }

        static void StallDressing(GameObject stall, int zone, System.Random random, string fruitKey)
        {
            var bounds = RendererBounds(stall);
            Vector3 front = stall.transform.forward;
            Vector3 right = stall.transform.right;
            Vector3 top = new Vector3(bounds.center.x, bounds.max.y + 0.05f, bounds.center.z);
            var tarp = MeshFactory.CreateMeshObject("Tarpaulin", MeshFactory.RoundedSlab(bounds.size.x + 1.4f, 0.05f, Mathf.Max(bounds.size.z, 3f) + 1.6f, 0.05f, 1), Level3Assets.Get("L3_Tarp" + random.Next(6)), stall.transform, true);
            tarp.transform.position = top + front * 0.6f + Vector3.up * 0.25f;
            tarp.transform.rotation = Quaternion.LookRotation(front) * Quaternion.Euler(-8f, 0f, 0f);
            var bulb = MeshFactory.CreateMeshObject("HangingBulb", MeshFactory.RoundedSlab(0.14f, 0.18f, 0.14f, 0.06f, 2), Level3Assets.Get("L3_Bulb"), stall.transform, false);
            bulb.transform.position = top + front * 0.9f - Vector3.up * 0.35f;
            Vector3 counter = new Vector3(bounds.center.x, bounds.min.y + 0.95f, bounds.center.z) + front * (bounds.extents.magnitude * 0.18f);
            if (zone == 2)
            {
                string[] goods = { "L3_Fish", "L3_Meat", "L3_Ice" };
                for (int i = 0; i < 5; i++)
                {
                    var item = MeshFactory.CreateMeshObject("WetGoods", MeshFactory.RoundedSlab(0.45f, 0.12f, 0.22f, 0.05f, 2), Level3Assets.Get(goods[(i + random.Next(3)) % 3]), stall.transform, true);
                    item.transform.position = counter + right * ((i - 2) * 0.48f) + Vector3.up * 0.05f;
                    item.transform.rotation = Quaternion.LookRotation(front) * Quaternion.Euler(0f, random.Next(-25, 25), 0f);
                }
                return;
            }
            if (zone == 3)
            {
                for (int i = 0; i < 4; i++)
                {
                    var cloth = MeshFactory.CreateMeshObject("HangingClothes", MeshFactory.RoundedSlab(0.45f, 0.65f, 0.02f, 0.05f, 1), Level3Assets.Get("L3_Cloth" + random.Next(4)), stall.transform, true);
                    cloth.transform.position = top + front * 0.4f + right * ((i - 1.5f) * 0.55f) - Vector3.up * 0.6f;
                    cloth.transform.rotation = Quaternion.LookRotation(front);
                }
                return;
            }
            if (string.IsNullOrEmpty(fruitKey) || !Level3Assets.FruitPrefabs.ContainsKey(fruitKey))
            {
                fruitKey = new[] { "Mango", "Banana", "Watermelon", "Mandarin_Orange", "Pumpkin" }[random.Next(5)];
                if (!Level3Assets.FruitPrefabs.ContainsKey(fruitKey)) return;
            }
            FruitPile(stall.transform, Level3Assets.FruitPrefabs[fruitKey], counter, front, right, random);
            if (random.NextDouble() < 0.6)
            {
                string other = new[] { "Banana", "Mango", "Red_Pear", "Apple", "Pomegranate" }[random.Next(5)];
                if (Level3Assets.FruitPrefabs.ContainsKey(other)) FruitPile(stall.transform, Level3Assets.FruitPrefabs[other], counter + right * 0.75f, front, right, random);
            }
        }

        static void FruitPile(Transform parent, string fruitPrefab, Vector3 center, Vector3 front, Vector3 right, System.Random random)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fruitPrefab);
            if (!asset) return;
            var bounds = RendererBounds(asset);
            float s = Mathf.Max(0.06f, Mathf.Max(bounds.size.x, bounds.size.z));
            float scale = Mathf.Clamp(0.14f / s, 1f, 1.6f);
            int layers = 3;
            for (int layer = 0; layer < layers; layer++)
            {
                int per = 4 - layer;
                for (int i = 0; i < per; i++)
                    for (int j = 0; j < per - 1; j++)
                    {
                        Vector3 p = center + right * ((i - (per - 1) * 0.5f) * s * scale) + front * ((j - (per - 2) * 0.5f) * s * scale) + Vector3.up * layer * s * scale * 0.65f;
                        var fruit = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
                        fruit.transform.position = p;
                        fruit.transform.rotation = Quaternion.Euler(random.Next(-20, 20), random.Next(0, 360), random.Next(-20, 20));
                        fruit.transform.localScale = Vector3.one * scale / Mathf.Max(0.0001f, parent.lossyScale.x);
                    }
            }
        }

        static void BuildFrontage(Transform town, TownPlan plan, System.Random random)
        {
            var root = new GameObject("Frontage").transform;
            root.SetParent(town, false);
            float L = plan.path.Length;
            float front = plan.halfWidth + 0.75f + 0.18f + L3SidewalkWidth + L3FrontageGap;
            for (int side = -1; side <= 1; side += 2)
            {
                float d = 3f;
                int guard = 0;
                while (d < L - 2f && guard++ < 600)
                {
                    int zone = ZoneAt(d / L);
                    string prefab;
                    bool frontMinusZ = false;
                    bool isHouse = false;
                    if (zone == 4 && random.NextDouble() < 0.7)
                    {
                        prefab = Level3Assets.HousePrefabs[random.Next(Level3Assets.HousePrefabs.Length)];
                        frontMinusZ = true;
                        isHouse = true;
                    }
                    else if (zone == 3 && random.NextDouble() < 0.55)
                    {
                        prefab = Level3Assets.ShopPrefab;
                        frontMinusZ = true;
                    }
                    else prefab = Level3Assets.StallPrefabs[random.Next(Level3Assets.StallPrefabs.Length)];
                    Vector2 size = PrefabSize(prefab);
                    float stepWidth = size.x + 0.5f;
                    if (TryPlaceFacingRoad(plan, prefab, d, side, front, plan.halfWidth + 3.3f, root, frontMinusZ, out GameObject go, out _))
                    {
                        if (isHouse) Recolor(go, Level3Assets.WallColors[random.Next(Level3Assets.WallColors.Length)], r => r.name == "Walls");
                        else if (prefab == Level3Assets.ShopPrefab) ShopSign(go, random);
                        else StallDressing(go, zone, random, zone == 1 ? (random.NextDouble() < 0.5 ? "Mango" : null) : null);
                        go.layer = LayerEnvironment;
                        d += stepWidth * 0.5f + PrefabSize(prefab).x * 0.5f;
                    }
                    else d += 1.2f;
                }
            }
        }

        static readonly string[] ShopNames = { "SARI-SARI STORE", "CARINDERIA NI ALING BEBANG", "TINDAHAN NI MANG TONYO", "BIGASAN", "PANCITERIA", "LOAD / PISO WIFI", "MERYENDAHAN", "UKAY-UKAY", "HARDWARE", "BAKERY - PANDESAL" };

        static void ShopSign(GameObject shop, System.Random random)
        {
            var bounds = RendererBounds(shop);
            var sign = new GameObject("ShopSign").transform;
            sign.SetParent(shop.transform, false);
            Vector3 front = -shop.transform.forward;
            sign.position = new Vector3(bounds.center.x, bounds.max.y + 0.45f, bounds.center.z) + front * (bounds.extents.z * 0.6f);
            sign.rotation = Quaternion.LookRotation(-front);
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(3.4f, 0.65f, 0.1f, 0.15f, 2), Level3Assets.Get("L3_Tarp" + random.Next(6)), sign, true);
            var label = Text3D.Create("Label", sign, ShopNames[random.Next(ShopNames.Length)], 3.4f, Color.white, FiestaPalette.Ink, 2, 0.012f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.08f);
            label.SetWidth(3.2f);
        }

        static void BuildBackRows(Transform town, TownPlan plan, System.Random random)
        {
            var root = new GameObject("Houses").transform;
            root.SetParent(town, false);
            float L = plan.path.Length;
            float baseFront = plan.halfWidth + 0.93f + L3SidewalkWidth + L3FrontageGap + 5.4f;
            for (int row = 0; row < 3; row++)
            {
                float front = baseFront + row * 8.2f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float d = 1f + row * 2f;
                    int guard = 0;
                    while (d < L - 1f && guard++ < 600)
                    {
                        int zone = ZoneAt(d / L);
                        string prefab = Level3Assets.HousePrefabs[random.Next(Level3Assets.HousePrefabs.Length)];
                        bool rural = zone == 4 && row == 2 && random.NextDouble() < 0.6;
                        if (rural)
                        {
                            var spec = random.NextDouble() < 0.5 ? new ModelSpec(Level1Assets.BahayKubo, 4.6f, 1f) : new ModelSpec(Level1Assets.NipaHut, 5.2f, 1f, "M_NipaHut");
                            Vector3 p = plan.path.Sample(d, out Vector3 f);
                            Vector3 right = plan.path.Right(f) * side;
                            var fp = new Footprint { center = p + right * (front + 3f), forward = -right, halfWidth = 3.4f, halfDepth = 3.4f };
                            if (plan.Clear(fp, plan.halfWidth + 6f))
                            {
                                var hut = Place(spec, new Vector3(fp.center.x, plan.roadY, fp.center.z), Quaternion.LookRotation(-right).eulerAngles.y, root);
                                if (hut)
                                {
                                    AddBoxCollider(hut, 0.85f, LayerEnvironment);
                                    SetStatic(hut);
                                    plan.placed.Add(fp);
                                    d += 7.5f;
                                    continue;
                                }
                            }
                        }
                        if (TryPlaceFacingRoad(plan, prefab, d, side, front, plan.halfWidth + 6f, root, true, out GameObject go, out _))
                        {
                            Recolor(go, Level3Assets.WallColors[random.Next(Level3Assets.WallColors.Length)], r => r.name == "Walls");
                            go.layer = LayerEnvironment;
                            d += PrefabSize(prefab).x + 0.9f;
                        }
                        else d += 1.5f;
                    }
                }
            }
        }

        static void FillTown(Transform town, TownPlan plan, System.Random random)
        {
            var root = new GameObject("InfillHouses").transform;
            root.SetParent(town, false);
            int made = 0;
            for (int attempt = 0; attempt < 4000 && made < 140; attempt++)
            {
                float x = plan.area.min.x + (float)random.NextDouble() * plan.area.size.x;
                float z = plan.area.min.z + (float)random.NextDouble() * plan.area.size.z;
                string prefab = Level3Assets.HousePrefabs[random.Next(Level3Assets.HousePrefabs.Length)];
                Vector2 size = PrefabSize(prefab);
                Vector3 c = new Vector3(x, plan.roadY, z);
                plan.path.ClosestDistance(c, out Vector3 closest);
                Vector3 toRoad = Flat(closest - c);
                var fp = new Footprint { center = c, forward = -toRoad, halfWidth = size.x * 0.5f + 0.5f, halfDepth = size.y * 0.5f + 0.5f };
                if (!plan.Clear(fp, plan.halfWidth + 9f)) continue;
                var go = PlaceL3(prefab, c + Vector3.up * 0.15f, Quaternion.LookRotation(-toRoad), root);
                if (!go) continue;
                Recolor(go, Level3Assets.WallColors[random.Next(Level3Assets.WallColors.Length)], r => r.name == "Walls");
                go.layer = LayerEnvironment;
                plan.placed.Add(fp);
                made++;
            }
        }

        static void BuildEntranceZone(Transform town, Transform gameplay, TownPlan plan, System.Random random, List<Occupied> occupied)
        {
            var path = plan.path;
            float L = path.Length;
            int outside = OutsideSide(plan, 14f);
            if (TryPlaceFacingRoad(plan, Level3Assets.GasStationPrefab, 14f, outside, plan.halfWidth + 3.6f, plan.halfWidth + 3.2f, town, false, out GameObject gas, out _, 90f) || TryPlaceFacingRoad(plan, Level3Assets.GasStationPrefab, 14f, outside, plan.halfWidth + 3.6f, plan.halfWidth + 3.2f, town, false, out gas, out _))
            {
                gas.name = "OldGasStation_Palengke";
                gas.layer = LayerEnvironment;
                var bounds = RendererBounds(gas);
                Vector3 canopy = new Vector3(bounds.center.x, plan.roadY, bounds.center.z);
                for (int i = 0; i < 3; i++)
                {
                    var stall = PlaceL3(Level3Assets.StallPrefabs[i % 3], canopy + gas.transform.right * ((i - 1) * 3.6f) + gas.transform.forward * 3f, gas.transform.rotation, gas.transform);
                    if (stall)
                    {
                        Object.DestroyImmediate(stall.GetComponent<BoxCollider>());
                        StallDressing(stall, 1, random, i == 1 ? "Mango" : null);
                    }
                }
                var tarp = Text3D.Create("Tarp", gas.transform, "BAGSAK-PRESYO! MANGGA, SAGING, PAKWAN", 3.2f, Color.white, FiestaPalette.Pink, 2, 0.012f, true);
                tarp.transform.position = canopy + Vector3.up * 3.2f + gas.transform.forward * 5f;
                tarp.transform.rotation = Quaternion.LookRotation(-gas.transform.forward);
                tarp.SetWidth(6f);
            }
            int terminalSide = -outside;
            var terminal = new GameObject("TricycleTerminal").transform;
            terminal.SetParent(town, false);
            float td = 34f;
            Vector3 tp = path.Sample(td, out Vector3 tf);
            Vector3 tr = path.Right(tf) * terminalSide;
            terminal.position = tp + tr * (plan.halfWidth + 6.5f);
            terminal.rotation = Quaternion.LookRotation(Flat(tf));
            var fp = new Footprint { center = terminal.position, forward = Flat(tf), halfWidth = 4.5f, halfDepth = 9f };
            plan.placed.Add(fp);
            var shed = MeshFactory.CreateMeshObject("TerminalRoof", MeshFactory.RoundedSlab(8f, 0.1f, 16f, 0.05f, 1), Level3Assets.Get("L3_GIRoof"), terminal, true);
            shed.transform.localPosition = Vector3.up * 3f;
            for (int i = 0; i < 6; i++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(post.GetComponent<Collider>());
                post.transform.SetParent(terminal, false);
                post.transform.localPosition = new Vector3(i % 2 == 0 ? -3.8f : 3.8f, 1.5f, -7.5f + (i / 2) * 7.5f);
                post.transform.localScale = new Vector3(0.18f, 1.5f, 0.18f);
                post.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Pole");
            }
            var sign = Text3D.Create("TerminalSign", terminal, "TODA TERMINAL", 4f, FiestaPalette.Yellow, FiestaPalette.Ink, 3, 0.015f, true);
            sign.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            sign.transform.rotation = Quaternion.LookRotation(tr);
            for (int i = 0; i < 4; i++)
            {
                var tri = PlaceL3(Level3Assets.TraysikelPrefabs[i % 4], terminal.TransformPoint(new Vector3(-1.4f + (i % 2) * 2.8f, 0.15f, -5f + (i / 2) * 3.2f)), Quaternion.LookRotation(-tr), terminal);
                if (tri)
                {
                    tri.name = "ParkedTricycle";
                    tri.layer = LayerEnvironment;
                }
            }
            var spots = new GameObject("PullOutSpots").transform;
            spots.SetParent(terminal, false);
            for (int i = 0; i < 2; i++)
            {
                var spot = new GameObject("Spot_" + i).transform;
                spot.SetParent(spots, false);
                spot.localPosition = new Vector3(-1.4f + i * 2.8f, 0.15f, 3.5f);
                spot.rotation = Quaternion.LookRotation(Flat(-tr + Flat(tf) * 0.6f));
            }
            occupied.Add(new Occupied { position = tp, radius = 6f });
        }

        static int OutsideSide(TownPlan plan, float d)
        {
            Vector3 p = plan.path.Sample(d, out Vector3 f);
            Vector3 right = plan.path.Right(f);
            Vector3 c = plan.area.center;
            return Vector3.Dot(right, Flat(p - c)) > 0f ? 1 : -1;
        }

        static void BuildMarketVendorStall(Transform town, Transform npcRoot, TownPlan plan, float distance, int side, string npcPrefab, string npcName, float height, string first, string repeat, string fruit, string signText)
        {
            var path = plan.path;
            float front = plan.halfWidth + 0.93f + L3SidewalkWidth + L3FrontageGap;
            if (side == 0) side = 1;
            GameObject stall = null;
            for (int attempt = 0; attempt < 8 && !stall; attempt++)
            {
                float d = distance + (attempt % 2 == 0 ? attempt : -attempt) * 1.5f;
                if (TryPlaceFacingRoad(plan, Level3Assets.StallPrefabs[2], d, side, front, plan.halfWidth + 3.3f, town, false, out stall, out _)) distance = d;
            }
            Vector3 p = path.Sample(distance, out Vector3 f);
            Vector3 right = path.Right(f) * side;
            if (!stall) stall = PlaceL3(Level3Assets.StallPrefabs[2], p + right * (front + 2.4f), Quaternion.LookRotation(-right), town);
            stall.name = npcName.Replace(" ", "") + "_FruitStall";
            var random = new System.Random(npcName.Length * 31);
            StallDressing(stall, 1, random, fruit);
            var sign = new GameObject("StallSign").transform;
            sign.SetParent(stall.transform, false);
            var bounds = RendererBounds(stall);
            sign.position = new Vector3(bounds.center.x, bounds.max.y + 0.9f, bounds.center.z) - right * 0.4f;
            sign.rotation = Quaternion.LookRotation(right);
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(3.6f, 0.6f, 0.1f, 0.15f, 2), Level3Assets.Get("L3_Tarp3"), sign, true);
            var label = Text3D.Create("Label", sign, signText, 3.2f, FiestaPalette.Yellow, FiestaPalette.Ink, 2, 0.012f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.08f);
            label.SetWidth(3.4f);

        }

        static void BuildNenaFruitStall(Transform town, Transform npcRoot, TownPlan plan, float distance, int side)
        {
            BuildMarketVendorStall(town, npcRoot, plan, distance, OutsideSide(plan, distance), Level1Assets.TitaPrefab, StoryObjectives.NenaName, CharacterHeightFitter.TitaHeight, "L3_Nena_Repeat", "L3_Nena_Repeat", "Mango", "PRUTASAN SA PASUKAN");
        }

        static void BuildTitoFruitStall(Transform town, Transform npcRoot, TownPlan plan, float distance, int side)
        {
            BuildMarketVendorStall(town, npcRoot, plan, distance, OutsideSide(plan, distance), Level1Assets.TitoPrefab, StoryObjectives.TitoName, CharacterHeightFitter.TitoHeight, "L3_Tito_First", "L3_Tito_Repeat", "Banana", "SARIWANG PRUTAS");
        }

        static void BuildTownDetails(Transform town, TownPlan plan, System.Random random, List<Occupied> occupied)
        {
            var root = new GameObject("TownDetails").transform;
            root.SetParent(town, false);
            var path = plan.path;
            float L = path.Length;
            float poleLateral = plan.halfWidth + 1.15f;
            var poles = new List<Vector3>[2] { new List<Vector3>(), new List<Vector3>() };
            for (int side = -1; side <= 1; side += 2)
            {
                for (float d = 6f; d < L; d += 17f)
                {
                    Vector3 p = path.Sample(d, out Vector3 f);
                    Vector3 pos = p + path.Right(f) * side * poleLateral;
                    if (SegmentDistance(pos, plan.alleyA, plan.alleyB) < L3AlleyHalfWidth + 1f) continue;
                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pole.name = "ElectricPost";
                    pole.transform.SetParent(root, false);
                    pole.transform.position = new Vector3(pos.x, plan.roadY + 4.2f, pos.z);
                    pole.transform.localScale = new Vector3(0.24f, 4.2f, 0.24f);
                    pole.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Pole");
                    Object.DestroyImmediate(pole.GetComponent<Collider>());
                    var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(arm.GetComponent<Collider>());
                    arm.transform.SetParent(pole.transform, false);
                    arm.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                    arm.transform.localScale = new Vector3(6f, 0.03f, 0.5f);
                    arm.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Pole");
                    poles[side < 0 ? 0 : 1].Add(new Vector3(pos.x, plan.roadY + 7.9f, pos.z));
                }
            }
            foreach (var list in poles)
                for (int i = 0; i < list.Count; i++)
                {
                    Vector3 a = list[i];
                    Vector3 b = list[(i + 1) % list.Count];
                    if (Vector3.Distance(a, b) > 30f) continue;
                    for (int w = 0; w < 3; w++)
                    {
                        Vector3 sag = Vector3.down * (0.4f + w * 0.25f);
                        Vector3 off = Vector3.up * w * 0.12f + Vector3.right * (w - 1) * 0.1f;
                        WireSegment(root, a + off, (a + b) * 0.5f + sag + off);
                        WireSegment(root, (a + b) * 0.5f + sag + off, b + off);
                    }
                }
            for (int i = 0; i < 7; i++)
            {
                float d = L * (0.06f + i * 0.135f);
                if (IsNear(path, d, occupied, 5f)) d += 6f;
                Vector3 p = path.Sample(d, out Vector3 f);
                if (SegmentDistance(p, plan.alleyA, plan.alleyB) < 8f) continue;
                BuntingAcross(root, p, path.Right(f), plan.halfWidth + 3.2f, 6.2f);
            }
            int bannerCount = 0;
            string[] banners = { "MALIGAYANG PISTA!", "BAWAL MAGTAPON NG BASURA DITO", "LIBRENG BAKUNA SA BARANGAY HALL", "CONGRATULATIONS GRADUATES!", "BASKETBALL LEAGUE - SABADO" };
            for (float d = 40f; d < L && bannerCount < banners.Length; d += L / 5.3f)
            {
                Vector3 p = path.Sample(d, out Vector3 f);
                int side = bannerCount % 2 == 0 ? 1 : -1;
                Vector3 pos = p + path.Right(f) * side * (plan.halfWidth + 2.9f) + Vector3.up * (plan.roadY + 3.4f - p.y);
                var tarp = new GameObject("Tarpaulin").transform;
                tarp.SetParent(root, false);
                tarp.position = pos;
                tarp.rotation = Quaternion.LookRotation(-path.Right(f) * side);
                MeshFactory.CreateMeshObject("Cloth", MeshFactory.RoundedSlab(4.2f, 1f, 0.03f, 0.05f, 1), Level3Assets.Get("L3_Tarp" + bannerCount % 6), tarp, false);
                var text = Text3D.Create("Text", tarp, banners[bannerCount], 2.6f, Color.white, FiestaPalette.Ink, 2, 0.01f, true);
                text.transform.localPosition = new Vector3(0f, 0f, 0.05f);
                text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                text.SetWidth(4f);
                bannerCount++;
            }
            float shedD = L * 0.9f;
            int shedSide = -OutsideSide(plan, shedD);
            Vector3 sp = path.Sample(shedD, out Vector3 sf);
            Vector3 sr = path.Right(sf) * shedSide;
            var shedRoot = new GameObject("WaitingShed").transform;
            shedRoot.SetParent(root, false);
            shedRoot.position = new Vector3(sp.x, plan.roadY + 0.15f, sp.z) + sr * (plan.halfWidth + 2.3f);
            shedRoot.rotation = Quaternion.LookRotation(sr);
            var roof = MeshFactory.CreateMeshObject("Roof", MeshFactory.RoundedSlab(3.6f, 0.08f, 2f, 0.05f, 1), Level3Assets.Get("L3_GIRoof"), shedRoot, true);
            roof.transform.localPosition = Vector3.up * 2.5f;
            var bench = MeshFactory.CreateMeshObject("Bench", MeshFactory.RoundedSlab(3f, 0.1f, 0.5f, 0.04f, 1), Level3Assets.Get("L3_DoorWood"), shedRoot, true);
            bench.transform.localPosition = new Vector3(0f, 0.45f, 0.5f);
            var shedSign = Text3D.Create("ShedSign", shedRoot, "WAITING SHED - Donated by Brgy. Council", 1.8f, Color.white, FiestaPalette.Ink, 2, 0.008f, true);
            shedSign.transform.localPosition = new Vector3(0f, 2.75f, -1f);
            shedSign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            plan.placed.Add(new Footprint { center = shedRoot.position, forward = sr, halfWidth = 1.9f, halfDepth = 1.1f });
            BuildBasketballCourt(root, plan, random);
            for (int i = 0; i < 4; i++)
            {
                float d = L * (0.82f + i * 0.04f);
                Vector3 p = path.Sample(d, out Vector3 f);
                int side = i % 2 == 0 ? 1 : -1;
                Vector3 pos = p + path.Right(f) * side * (plan.halfWidth + 2.6f);
                Bike(root, new Vector3(pos.x, plan.roadY + 0.15f, pos.z), Quaternion.LookRotation(Flat(f)) * Quaternion.Euler(0f, random.Next(-20, 20), 0f), i);
            }
            for (int i = 0; i < 10; i++)
            {
                float d = L * (0.05f + i * 0.095f);
                Vector3 p = path.Sample(d, out Vector3 f);
                int side = i % 2 == 0 ? -1 : 1;
                Vector3 pos = p + path.Right(f) * side * (plan.halfWidth + 3.0f);
                if (SegmentDistance(pos, plan.alleyA, plan.alleyB) < L3AlleyHalfWidth + 1f) continue;
                if (i % 3 == 0)
                {
                    var cart = PlaceL3(Level3Assets.CartPrefab, new Vector3(pos.x, plan.roadY + 0.15f, pos.z), Quaternion.LookRotation(Flat(f)), root);
                    if (cart) cart.name = "ParkedKariton";
                }
                else Umbrella(root, new Vector3(pos.x, plan.roadY + 0.15f, pos.z), i);
            }
        }

        static void WireSegment(Transform parent, Vector3 a, Vector3 b)
        {
            var wire = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wire.name = "Wire";
            Object.DestroyImmediate(wire.GetComponent<Collider>());
            wire.transform.SetParent(parent, false);
            wire.transform.position = (a + b) * 0.5f;
            wire.transform.rotation = Quaternion.LookRotation(b - a);
            wire.transform.localScale = new Vector3(0.025f, 0.025f, Vector3.Distance(a, b));
            var r = wire.GetComponent<MeshRenderer>();
            r.sharedMaterial = Level3Assets.Get("L3_Wire");
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Umbrella(Transform parent, Vector3 pos, int index)
        {
            var root = new GameObject("MarketUmbrella").transform;
            root.SetParent(parent, false);
            root.position = pos;
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.SetParent(root, false);
            pole.transform.localPosition = Vector3.up * 1.1f;
            pole.transform.localScale = new Vector3(0.06f, 1.1f, 0.06f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Pole");
            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(top.GetComponent<Collider>());
            top.transform.SetParent(root, false);
            top.transform.localPosition = Vector3.up * 2.2f;
            top.transform.localScale = new Vector3(2.4f, 0.5f, 2.4f);
            top.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Tarp" + index % 6);
            var stand = MeshFactory.CreateMeshObject("FruitTable", MeshFactory.RoundedSlab(1.2f, 0.75f, 0.7f, 0.05f, 1), Level3Assets.Get("L3_DoorWood"), root, true);
            stand.transform.localPosition = Vector3.up * 0.375f;
        }

        static void Bike(Transform parent, Vector3 pos, Quaternion rot, int index)
        {
            var root = new GameObject("KidsBike").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(pos, rot);
            for (int w = -1; w <= 1; w += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(wheel.GetComponent<Collider>());
                wheel.transform.SetParent(root, false);
                wheel.transform.localPosition = new Vector3(0f, 0.25f, w * 0.38f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
                wheel.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Wire");
            }
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(frame.GetComponent<Collider>());
            frame.transform.SetParent(root, false);
            frame.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            frame.transform.localScale = new Vector3(0.05f, 0.05f, 0.8f);
            frame.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Tarp" + index % 6);
            var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(seat.GetComponent<Collider>());
            seat.transform.SetParent(root, false);
            seat.transform.localPosition = new Vector3(0f, 0.6f, -0.2f);
            seat.transform.localScale = new Vector3(0.12f, 0.05f, 0.22f);
            seat.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Wire");
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            bar.transform.SetParent(root, false);
            bar.transform.localPosition = new Vector3(0f, 0.68f, 0.3f);
            bar.transform.localScale = new Vector3(0.42f, 0.04f, 0.04f);
            bar.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Wire");
        }

        static void BuildBasketballCourt(Transform parent, TownPlan plan, System.Random random)
        {
            float w = 15f;
            float h = 26f;
            for (int attempt = 0; attempt < 3000; attempt++)
            {
                float x = plan.area.min.x + (float)random.NextDouble() * plan.area.size.x;
                float z = plan.area.min.z + (float)random.NextDouble() * plan.area.size.z;
                Vector3 c = new Vector3(x, plan.roadY, z);
                plan.path.ClosestDistance(c, out Vector3 closest);
                Vector3 toRoad = Flat(closest - c);
                var fp = new Footprint { center = c, forward = toRoad, halfWidth = w * 0.5f + 1f, halfDepth = h * 0.5f + 1f };
                if (!plan.Clear(fp, plan.halfWidth + 4.5f)) continue;
                var root = new GameObject("BasketballCourt").transform;
                root.SetParent(parent, false);
                root.position = c + Vector3.up * 0.05f;
                root.rotation = Quaternion.LookRotation(toRoad);
                var slab = MeshFactory.CreateMeshObject("Court", MeshFactory.RoundedSlab(w, 0.1f, h, 0.1f, 1), Level3Assets.Get("L3_Court"), root, false);
                slab.transform.localPosition = Vector3.up * 0.05f;
                var mid = MeshFactory.CreateMeshObject("CenterLine", MeshFactory.RoundedSlab(w - 0.4f, 0.02f, 0.1f, 0.01f, 1), Level3Assets.Get("L3_CourtLine"), root, false);
                mid.transform.localPosition = Vector3.up * 0.12f;
                for (int end = -1; end <= 1; end += 2)
                {
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    post.transform.SetParent(root, false);
                    post.transform.localPosition = new Vector3(0f, 1.6f, end * (h * 0.5f - 0.4f));
                    post.transform.localScale = new Vector3(0.2f, 1.6f, 0.2f);
                    post.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Pole");
                    var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(board.GetComponent<Collider>());
                    board.transform.SetParent(root, false);
                    board.transform.localPosition = new Vector3(0f, 3.3f, end * (h * 0.5f - 0.6f));
                    board.transform.localScale = new Vector3(1.8f, 1.1f, 0.06f);
                    board.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Trim");
                    var hoop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(hoop.GetComponent<Collider>());
                    hoop.transform.SetParent(root, false);
                    hoop.transform.localPosition = new Vector3(0f, 3.05f, end * (h * 0.5f - 1f));
                    hoop.transform.localScale = new Vector3(0.45f, 0.02f, 0.45f);
                    hoop.GetComponent<MeshRenderer>().sharedMaterial = Level3Assets.Get("L3_Tarp4");
                }
                plan.placed.Add(fp);
                return;
            }
        }

        static int BuildPeople(Transform town, TownPlan plan, System.Random random)
        {
            var root = new GameObject("VendorsAndShoppers").transform;
            root.SetParent(town, false);
            var path = plan.path;
            float L = path.Length;
            Color[] shirts = { new Color(0.95f, 0.4f, 0.45f), new Color(0.3f, 0.6f, 0.95f), new Color(0.98f, 0.85f, 0.3f), new Color(0.35f, 0.75f, 0.45f), new Color(0.75f, 0.5f, 0.9f), Color.white };
            string[] calls = { "Mangga! Mangga! Bili na kayo!", "Suki, bili na!", "Sariwang isda dito!", "Saging, pakwan, mura lang!", "Tawad? Sige na nga!" };
            int count = 0;
            for (int i = 0; i < 22; i++)
            {
                float d = L * (0.04f + i * 0.044f);
                Vector3 p = path.Sample(d, out Vector3 f);
                int side = i % 2 == 0 ? 1 : -1;
                bool vendor = i % 3 != 2;
                float lateral = vendor ? plan.halfWidth + 0.93f + L3SidewalkWidth - 0.4f : plan.halfWidth + 1.6f;
                Vector3 pos = p + path.Right(f) * side * lateral;
                if (SegmentDistance(pos, plan.alleyA, plan.alleyB) < L3AlleyHalfWidth + 1f) continue;
                pos.y = plan.roadY + 0.15f;
                var holder = new GameObject(vendor ? "Vendor" : "Shopper");
                holder.transform.SetParent(root, false);
                holder.transform.position = pos;
                holder.transform.rotation = Quaternion.LookRotation(vendor ? -path.Right(f) * side : Flat(f) * (random.NextDouble() < 0.5 ? 1f : -1f));
                float height = 1.5f + (float)random.NextDouble() * 0.25f;
                var model = InstantiateDriver(holder.transform, "Model");
                if (!model) break;
                var hips = FindDeep(model.transform, "mixamorig:Hips");
                if (hips) model.transform.localRotation = Quaternion.Euler(0f, -hips.localEulerAngles.y, 0f);
                var animator = model.GetComponent<Animator>();
                if (animator) animator.cullingMode = AnimatorCullingMode.CullCompletely;
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen = false;
                var fitter = holder.AddComponent<CharacterHeightFitter>();
                fitter.model = model.transform;
                fitter.targetHeight = height;
                fitter.FitHeight();
                var villager = holder.AddComponent<VillagerNpc>();
                villager.displayName = vendor ? "Tindera" : "Mamimili";
                villager.shirtColor = shirts[random.Next(shirts.Length)];
                villager.shortsColor = shirts[random.Next(shirts.Length)] * 0.6f;
                villager.talkRadius = 0f;
                if (vendor)
                {
                    var call = holder.AddComponent<VendorCallout>();
                    call.lines = new[] { calls[random.Next(calls.Length)], calls[random.Next(calls.Length)] };
                    call.height = height + 0.5f;
                }
                count++;
            }
            return count;
        }

        static void CrateStack(Transform parent, Vector3 position, Quaternion rotation, System.Random random, int count, bool scatter, out float topY)
        {
            var root = new GameObject(scatter ? "Obstacle_FruitCrates" : "FruitCrates").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(position, rotation);
            float y = 0f;
            topY = position.y;
            for (int i = 0; i < count; i++)
            {
                var crate = PlaceL3(Level3Assets.CratePrefabs[random.Next(Level3Assets.CratePrefabs.Count)], Vector3.zero, Quaternion.identity, root);
                if (!crate) continue;
                PrefabUtility.UnpackPrefabInstance(crate, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                int col = i % 2;
                int layer = i / 2;
                crate.transform.localPosition = new Vector3((col - 0.5f) * 0.5f * (count > 1 ? 1f : 0f), layer * 0.3f, 0f);
                crate.transform.localRotation = Quaternion.Euler(0f, random.Next(-8, 8), 0f);
                var box = crate.GetComponent<BoxCollider>();
                if (box) box.enabled = !scatter;
                if (scatter && box) box.enabled = false;
                y = Mathf.Max(y, layer * 0.3f + 0.3f);
                if (random.NextDouble() < 0.6)
                {
                    string fruit = new[] { "Mango", "Banana", "Mandarin_Orange", "Red_Pear", "Apple" }[random.Next(5)];
                    if (Level3Assets.FruitPrefabs.TryGetValue(fruit, out var fp))
                        for (int k = 0; k < 4; k++)
                        {
                            var item = PlaceL3(fp, crate.transform.position + new Vector3((k % 2 - 0.5f) * 0.16f, 0.2f, (k / 2 - 0.5f) * 0.2f), Quaternion.Euler(0f, random.Next(360), 0f), crate.transform);
                            if (item) item.transform.localScale = Vector3.one / Mathf.Max(0.0001f, crate.transform.lossyScale.x);
                        }
                }
            }
            topY = position.y + y;
            if (scatter)
            {
                var trigger = root.gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = Vector3.up * 0.5f;
                trigger.size = new Vector3(1.3f, 1f, 1f);
                root.gameObject.AddComponent<ScatterCrate>();
            }
        }

        static void SpawnMango(LevelInfo level, Vector3 position, Transform parent)
        {
            var pickup = IngredientPickup.Spawn(level.Ingredient, position, parent);
            pickup.spinSpeed = 50f;
            pickup.bobHeight = 0.18f;
            var glow = new GameObject("SoftGlow").AddComponent<Light>();
            glow.transform.SetParent(pickup.transform, false);
            glow.transform.localPosition = Vector3.up * 1.2f;
            glow.type = LightType.Point;
            glow.range = 3.2f;
            glow.intensity = 2.4f;
            glow.color = new Color(1f, 0.8f, 0.35f);
            glow.shadows = LightShadows.None;
        }

        static void PlaceMangoes(LevelInfo level, TownPlan plan, Transform parent, List<Occupied> occupied, System.Random random)
        {
            var path = plan.path;
            float L = path.Length;
            float[] fractions = { 0.08f, 0.16f, 0.2f, 0.24f, 0.28f, 0.32f, 0.36f, 0.4f, 0.47f, 0.55f, 0.66f, 0.74f, 0.9f };
            for (int i = 0; i < fractions.Length; i++)
            {
                float d = L * fractions[i];
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 3f); attempt++) d += 2.5f;
                Vector3 p = path.Sample(d, out Vector3 f);
                Vector3 right = path.Right(f);
                if (i % 4 == 1)
                {
                    int side = i % 8 == 1 ? 1 : -1;
                    Vector3 cratePos = p + right * side * (plan.halfWidth - 0.7f);
                    CrateStack(parent, cratePos, Quaternion.LookRotation(Flat(f)), random, 3, true, out float top);
                    SpawnMango(level, new Vector3(cratePos.x, top - 0.55f, cratePos.z), parent);
                    occupied.Add(new Occupied { position = cratePos, radius = 3f });
                    continue;
                }
                float lateral = Mathf.Sin(i * 1.9f) * plan.halfWidth * 0.5f;
                Vector3 pos = p + right * lateral;
                SpawnMango(level, pos, parent);
                occupied.Add(new Occupied { position = pos, radius = 2.5f });
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 a = Vector3.Lerp(plan.alleyA, plan.alleyB, 0.33f + i * 0.34f);
                SpawnMango(level, new Vector3(a.x, plan.roadY, a.z), parent);
            }
        }

        static void BuildLevel3Obstacles(Transform parent, TownPlan plan, List<Occupied> occupied, System.Random random)
        {
            var root = new GameObject("Obstacles").transform;
            root.SetParent(parent, false);
            var path = plan.path;
            float L = path.Length;
            float[] crateSpots = { 0.11f, 0.18f, 0.26f, 0.33f, 0.45f, 0.58f, 0.7f, 0.78f, 0.93f, 0.97f };
            for (int i = 0; i < crateSpots.Length; i++)
            {
                float d = L * crateSpots[i];
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 3.5f); attempt++) d += 2f;
                Vector3 p = path.Sample(d, out Vector3 f);
                int side = i % 2 == 0 ? 1 : -1;
                Vector3 pos = p + path.Right(f) * side * (plan.halfWidth - 0.75f);
                if (SegmentDistance(pos, plan.alleyA, plan.alleyB) < L3AlleyHalfWidth + 2f) continue;
                CrateStack(root, pos, Quaternion.LookRotation(Flat(f)), random, 2 + random.Next(3), true, out _);
                occupied.Add(new Occupied { position = pos, radius = 3f });
            }
            Vector3 alleyDir = Flat(plan.alleyB - plan.alleyA);
            Vector3 alleyRight = Vector3.Cross(Vector3.up, alleyDir);
            for (int i = 0; i < 5; i++)
            {
                Vector3 a = Vector3.Lerp(plan.alleyA, plan.alleyB, 0.2f + i * 0.14f);
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 pos = new Vector3(a.x, plan.roadY, a.z) + alleyRight * side * (L3AlleyHalfWidth - 0.7f);
                CrateStack(root, pos, Quaternion.LookRotation(alleyDir), random, 2 + random.Next(2), true, out _);
            }
            float[] cartSpots = { 0.22f, 0.37f, 0.52f, 0.69f };
            for (int i = 0; i < cartSpots.Length; i++)
            {
                float d = SkipAlleyRange(L * cartSpots[i], plan, L);
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 5f); attempt++) d += 2.5f;
                Vector3 p = path.Sample(d, out Vector3 f);
                Vector3 right = path.Right(f);
                var cart = PlaceL3(Level3Assets.CartPrefab, p, Quaternion.identity, root);
                if (!cart) continue;
                cart.name = "Obstacle_KaritonCrossing";
                var box = cart.GetComponent<BoxCollider>();
                if (box) box.isTrigger = true;
                var crosser = cart.AddComponent<PushCartCrosser>();
                crosser.sideA = p + right * (plan.halfWidth + 1.4f) + Vector3.up * 0.02f;
                crosser.sideB = p - right * (plan.halfWidth + 1.4f) + Vector3.up * 0.02f;
                crosser.startDelay = 1f + i * 1.7f;
                crosser.speed = 1.2f + i * 0.1f;
                if (Level3Assets.FruitPrefabs.TryGetValue(i % 2 == 0 ? "Mango" : "Watermelon", out var fruit))
                    FruitPile(cart.transform, fruit, cart.transform.position + Vector3.up * 0.62f, cart.transform.forward, cart.transform.right, random);
                var zebra = MeshFactory.CreateMeshObject("Crossing", MeshFactory.RoundedSlab(plan.halfWidth * 2f, 0.02f, 2.2f, 0.02f, 1), Level3Assets.Get("L3_FadedLane"), root, false);
                zebra.transform.position = p + Vector3.up * 0.03f;
                zebra.transform.rotation = Quaternion.LookRotation(Flat(f));
                occupied.Add(new Occupied { position = p, radius = 5f });
            }
            for (int i = 0; i < 2; i++)
            {
                float d = L * (i == 0 ? 0.07f : 0.72f);
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 6f); attempt++) d += 3f;
                Vector3 p = path.Sample(d, out Vector3 f);
                int side = i == 0 ? -OutsideSide(plan, d) : OutsideSide(plan, d);
                Vector3 pos = p + path.Right(f) * side * (plan.halfWidth - 1.3f);
                var jeep = PlaceL3(Level3Assets.JeepneyPrefab, pos, Quaternion.LookRotation(Flat(f)), root);
                if (!jeep) continue;
                jeep.name = "Obstacle_ParkedJeepney";
                jeep.layer = LayerEnvironment;
                var o = jeep.AddComponent<FiestaObstacle>();
                o.knockback = 6f;
                o.speedKeep = 0.35f;
                o.slowDuration = 1f;
                o.hitMessage = "Bumangga sa dyip! Ingat!";
                o.wobbleTarget = jeep.transform.GetChild(0);
                var stopSign = Text3D.Create("JeepStop", root, "JEEPNEY STOP", 2.6f, FiestaPalette.Yellow, FiestaPalette.Ink, 2, 0.01f, true);
                stopSign.transform.position = p + path.Right(f) * side * (plan.halfWidth + 1.4f) + Vector3.up * 2.8f;
                stopSign.transform.rotation = Quaternion.LookRotation(Flat(f));
                occupied.Add(new Occupied { position = pos, radius = 6f });
            }
            float[] wet = { 0.44f, 0.48f, 0.52f, 0.57f };
            for (int i = 0; i < wet.Length; i++)
            {
                float d = L * wet[i];
                Vector3 p = path.Sample(d, out Vector3 f);
                float lateral = (i % 2 == 0 ? 1f : -1f) * plan.halfWidth * 0.35f;
                Puddle(root, p + path.Right(f) * lateral, f, 4.5f, 6f, true);
            }
            float[] puddles = { 0.13f, 0.3f, 0.66f, 0.84f };
            for (int i = 0; i < puddles.Length; i++)
            {
                float d = L * puddles[i];
                Vector3 p = path.Sample(d, out Vector3 f);
                Puddle(root, p + path.Right(f) * (i % 2 == 0 ? -1f : 1f) * plan.halfWidth * 0.5f, f, 2.2f, 2.8f, i % 2 == 0);
            }
            Vector3 alleyMid = Vector3.Lerp(plan.alleyA, plan.alleyB, 0.55f);
            Puddle(root, new Vector3(alleyMid.x, plan.roadY, alleyMid.z), alleyDir, 2.6f, 4f, true);
        }

        static void Puddle(Transform parent, Vector3 position, Vector3 forward, float width, float length, bool slippery)
        {
            var root = new GameObject(slippery ? "WetRoadPatch" : "Puddle");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(Flat(forward));
            var visual = MeshFactory.CreateMeshObject("Water", MeshFactory.RoundedSlab(width, length, 0.015f, Mathf.Min(width, length) * 0.45f, 3), Level3Assets.Get("L3_Puddle"), root.transform, false);
            visual.transform.localPosition = Vector3.up * 0.035f;
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (!slippery) return;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.up * 0.6f;
            box.size = new Vector3(width, 1.2f, length);
            root.AddComponent<WetRoadPatch>();
        }

        static int BuildTraffic(Transform parent, TownPlan plan, System.Random random)
        {
            var root = new GameObject("Traffic").transform;
            root.SetParent(parent, false);
            var path = plan.path;
            float L = path.Length;
            var stops = new List<float>();
            foreach (var z in L3Zones) stops.Add(SkipAlleyRange(L * z.to, plan, L) % L);
            int count = 0;
            var specs = new List<(string prefab, float start, int dir, float speed, float lane, float delay)>
            {
                (Level3Assets.TraysikelPrefabs[0], 0.22f, 1, 5.2f, 2.1f, 2f),
                (Level3Assets.TraysikelPrefabs[1], 0.5f, 1, 5.6f, 2.1f, 3f),
                (Level3Assets.TricyclePrefab, 0.74f, 1, 4.8f, 2.1f, 1f),
                (Level3Assets.TraysikelPrefabs[2], 0.36f, -1, 5f, 2.1f, 4f),
                (Level3Assets.TraysikelPrefabs[3], 0.86f, -1, 5.4f, 2.1f, 6f),
                (Level3Assets.JeepneyPrefab, 0.62f, 1, 3.4f, 2.0f, 0f)
            };
            foreach (var s in specs)
            {
                var vehicle = PlaceL3(s.prefab, path.Sample(L * s.start, out _), Quaternion.identity, root);
                if (!vehicle) continue;
                vehicle.name = "Traffic_" + vehicle.name;
                SetupTraffic(vehicle, path, L * s.start, s.dir, s.speed, s.lane, s.delay, stops);
                count++;
            }
            var terminal = GameObject.Find("TricycleTerminal");
            var spots = terminal ? terminal.transform.Find("PullOutSpots") : null;
            if (spots)
            {
                int i = 0;
                foreach (Transform spot in spots)
                {
                    var vehicle = PlaceL3(Level3Assets.TraysikelPrefabs[(i + 1) % 4], spot.position, spot.rotation, root);
                    if (!vehicle) continue;
                    vehicle.name = "Traffic_TerminalPullOut";
                    float joinD = path.ClosestDistance(spot.position, out _) + 4f;
                    var traffic = SetupTraffic(vehicle, path, joinD, 1, 5f, 2.1f, 8f + i * 14f, stops);
                    traffic.departFrom = spot;
                    count++;
                    i++;
                }
            }
            return count;
        }

        static TrafficVehicle SetupTraffic(GameObject vehicle, TrackPath path, float distance, int dir, float speed, float lane, float delay, List<float> stops)
        {
            var body = vehicle.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var traffic = vehicle.AddComponent<TrafficVehicle>();
            traffic.path = path;
            traffic.distance = distance;
            traffic.direction = dir;
            traffic.speed = speed;
            traffic.lane = lane;
            traffic.startDelay = delay;
            traffic.stopPoints = new List<float>(stops);
            traffic.lookAhead = speed < 4f ? 9f : 7f;
            var obstacle = vehicle.AddComponent<FiestaObstacle>();
            obstacle.knockback = 5.5f;
            obstacle.speedKeep = 0.4f;
            obstacle.slowDuration = 1f;
            obstacle.hitMessage = speed < 4f ? "Bumangga sa dyip! Ingat!" : "Bumangga sa traysikel! Ingat!";
            obstacle.wobbleTarget = vehicle.transform.childCount > 0 ? vehicle.transform.GetChild(0) : vehicle.transform;
            vehicle.layer = LayerEnvironment;
            return traffic;
        }
    }
}
