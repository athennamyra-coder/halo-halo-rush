using System.Collections.Generic;
using KartGame.KartSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        struct Occupied
        {
            public Vector3 position;
            public float radius;
        }

        static string TrackPrefab(TrackLayout layout)
        {
            switch (layout)
            {
                case TrackLayout.Winding: return Karting + "Prefabs/Tracks/WindingTrack.prefab";
                case TrackLayout.Country: return Karting + "Prefabs/Tracks/CountryTrack.prefab";
                case TrackLayout.Mountain: return Karting + "Prefabs/Tracks/MountainTrack.prefab";
                default: return Karting + "Prefabs/Tracks/OvalTrack.prefab";
            }
        }

        [MenuItem("Halo-Halo Rush/Rebuild Level Scenes", priority = 21)]
        public static void RebuildLevels()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                foreach (var level in LevelCatalog.Levels) BuildLevelScene(level);
                ConfigureBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        public static void BuildLevelScene(LevelInfo level)
        {
            if (level.Number == 1)
            {
                Level1Assets.PrepareAll();
                ApplyPinipigModel();
                EnsurePesoFont();
                EnsureCoinPrefabs(false);
                WriteMessages();
                BuildLevel1Scene(level);
                return;
            }
            if (level.Number == 2)
            {
                BuildLevel2All(level);
                return;
            }
            if (level.Number == 3)
            {
                BuildLevel3All(level);
                return;
            }

            Progress("Building level " + level.Number + ": " + level.Title, 0.4f + level.Number * 0.1f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var random = new System.Random(1000 + level.Number * 77);

            var world = new GameObject("World").transform;
            var scenery = new GameObject("Scenery").transform;
            scenery.SetParent(world, false);
            var gameplay = new GameObject("Gameplay").transform;

            var trackAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TrackPrefab(level.Layout));
            var track = (GameObject)PrefabUtility.InstantiatePrefab(trackAsset, world);
            track.name = "Track_" + level.Layout;
            var trackBounds = RendererBounds(track);
            track.transform.position += new Vector3(-trackBounds.center.x, -(trackBounds.min.y), -trackBounds.center.z);
            foreach (var t in track.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LayerTrack;
            SetStatic(track);
            Physics.SyncTransforms();

            var points = TrackTracer.Trace(track.transform, out float halfWidth);
            if (level.Reversed) points.Reverse();
            var pathGo = new GameObject("TrackPath");
            pathGo.transform.SetParent(gameplay, false);
            var path = pathGo.AddComponent<TrackPath>();
            path.points = points;
            path.roadHalfWidth = Mathf.Clamp(halfWidth, 3.5f, 5.5f);
            path.closed = true;
            path.Rebuild();
            halfWidth = path.roadHalfWidth;
            float length = path.Length;
            trackBounds = RendererBounds(track);

            SetupEnvironment(scene, level.SkyTop, level.SkyHorizon, level.SunColor, level.SunEuler, level.FogColor, "M_Sky_L" + level.Number, 70f, 420f);
            float worldSize = Mathf.Max(trackBounds.size.x, trackBounds.size.z) + 260f;
            Ground(world, trackBounds.center, worldSize);
            Horizon(world, trackBounds.center, worldSize * 0.92f, HillsTint(level.Theme));
            Clouds(world, trackBounds.center, worldSize * 0.55f, random, 10);
            if (level.Layout == TrackLayout.Mountain) Supports(world, path, track.transform);

            var occupied = new List<Occupied>();
            float finishDistance = 9f;
            float startDistance = 0f;

            var start = new GameObject("StartPoint").transform;
            start.SetParent(gameplay, false);
            Vector3 startPos = path.Sample(startDistance, out Vector3 startForward);
            start.position = startPos + Vector3.up * 0.3f;
            start.rotation = Quaternion.LookRotation(Flat(startForward));

            CreateFinishLine(gameplay, path, finishDistance, halfWidth);
            occupied.Add(new Occupied { position = path.Sample(finishDistance, out _), radius = 12f });

            var checkpoints = new List<Checkpoint>();
            float usable = length - finishDistance - 6f;
            for (int i = 0; i < level.Checkpoints; i++)
            {
                float d = finishDistance + usable * (i + 1) / (level.Checkpoints + 1);
                checkpoints.Add(CreateCheckpoint(gameplay, path, d, halfWidth, i));
                occupied.Add(new Occupied { position = path.Sample(d, out _), radius = 9f });
            }

            var boostDistances = new List<float>();
            for (int i = 0; i < level.BoostPads; i++)
            {
                float target = finishDistance + usable * (i + 0.55f) / level.BoostPads;
                float d = FindStraight(path, target, 30f);
                if (IsNear(path, d, occupied, 6f)) d += 8f;
                boostDistances.Add(d);
                CreateBoostPad(gameplay, path, d, (i % 2 == 0 ? -1f : 1f) * halfWidth * 0.3f);
                occupied.Add(new Occupied { position = path.Sample(d, out _), radius = 6f });
            }

            for (int i = 0; i < level.Ramps; i++)
            {
                float target = finishDistance + usable * (i + 0.3f) / Mathf.Max(1, level.Ramps);
                float d = FindStraight(path, target + 12f, 40f);
                if (IsNear(path, d, occupied, 8f)) d += 10f;
                CreateRamp(gameplay, path, d, (i % 2 == 0 ? 1f : -1f) * halfWidth * 0.45f);
                occupied.Add(new Occupied { position = path.Sample(d, out _), radius = 8f });
            }

            var pickups = new GameObject("Ingredients").transform;
            pickups.SetParent(gameplay, false);
            for (int i = 0; i < level.Placed; i++)
            {
                float d = finishDistance + 18f + (usable - 24f) * (i + 0.5f) / level.Placed;
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 3.5f); attempt++) d += 3f;
                Vector3 p = path.Sample(d, out Vector3 forward);
                float lateral = Mathf.Sin(i * 1.7f + level.Number) * halfWidth * 0.55f;
                Vector3 position = p + path.Right(forward) * lateral;
                IngredientPickup.Spawn(level.Ingredient, position, pickups);
                occupied.Add(new Occupied { position = position, radius = 2.5f });
            }

            var obstacleRoot = new GameObject("Obstacles").transform;
            obstacleRoot.SetParent(gameplay, false);
            var obstacleSpecs = ObstaclesFor(level.Theme);
            for (int i = 0; i < level.Obstacles; i++)
            {
                float d = finishDistance + 24f + (usable - 30f) * (i + 0.15f) / level.Obstacles;
                for (int attempt = 0; attempt < 8 && IsNear(path, d, occupied, 5f); attempt++) d += 2.5f;
                Vector3 p = path.Sample(d, out Vector3 forward);
                float side = (i % 2 == 0 ? 1f : -1f) * (random.NextDouble() > 0.75 ? -1f : 1f);
                float lateral = side * Mathf.Lerp(halfWidth * 0.25f, halfWidth * 0.62f, (float)random.NextDouble());
                Vector3 position = p + path.Right(forward) * lateral;
                var spec = obstacleSpecs[random.Next(obstacleSpecs.Length)];
                var obstacle = Place(spec, position, (float)random.NextDouble() * 360f, obstacleRoot);
                if (!obstacle) continue;
                var holder = new GameObject("Obstacle_" + System.IO.Path.GetFileNameWithoutExtension(spec.path));
                holder.transform.SetParent(obstacleRoot, false);
                holder.transform.position = position;
                obstacle.transform.SetParent(holder.transform, true);
                AddBoxCollider(obstacle, 0.75f, 0);
                var box = obstacle.GetComponent<BoxCollider>();
                if (box)
                {
                    var trigger = holder.AddComponent<BoxCollider>();
                    trigger.isTrigger = true;
                    Vector3 obstacleSize = Vector3.Scale(box.size, obstacle.transform.lossyScale);
                    trigger.size = new Vector3(Mathf.Max(obstacleSize.x, 1.2f) + 0.6f, Mathf.Max(obstacleSize.y, 1f) + 0.5f, Mathf.Max(obstacleSize.z, 1.2f) + 0.6f);
                    trigger.center = Vector3.up * trigger.size.y * 0.5f;
                    Object.DestroyImmediate(box);
                }
                var fiesta = holder.AddComponent<FiestaObstacle>();
                fiesta.wobbleTarget = obstacle.transform;
                occupied.Add(new Occupied { position = position, radius = 3f });
            }

            Transform shopRoot = null;
            if (level.Number == LevelCatalog.Levels.Length)
            {
                EnsurePesoFont();
                EnsureCoinPrefabs(false);
                WriteMessages();
                float shopD = FindStraight(path, finishDistance + usable * 0.52f, 30f);
                shopRoot = BuildHaloHaloShop(gameplay, path, shopD, halfWidth);
                occupied.Add(new Occupied { position = path.Sample(shopD, out _), radius = 12f });
            }
            for (int i = 0; i < 6; i++)
            {
                float d = finishDistance + usable * (i + 0.75f) / 6f;
                if (IsNear(path, d, occupied, 7f)) continue;
                Vector3 p = path.Sample(d, out Vector3 forward);
                if (p.y > 1.2f) continue;
                BuntingAcross(scenery, p, path.Right(forward), halfWidth + 2.2f, 6.5f);
            }

            PopulateScenery(scenery, path, level.Theme, occupied, random, Mathf.Clamp(Mathf.RoundToInt(length / 3.2f), 70, 150), halfWidth);
            DirtShoulders(world, path, halfWidth);
            EnsurePesoFont();
            EnsureCoinPrefabs(false);
            WriteMessages();
            Physics.SyncTransforms();
            PlaceGenericCoins(gameplay, path, level, finishDistance, usable, halfWidth);
            PlaceGenericMessages(gameplay, path, level, finishDistance, usable, halfWidth, shopRoot);

            var kart = CreatePlayerKart(gameplay, start, level);
            var camera = CreateCamera(kart);

            var managerGo = new GameObject("LevelManager");
            var manager = managerGo.AddComponent<LevelManager>();
            manager.levelNumber = level.Number;
            manager.kart = kart;
            manager.chaseCamera = camera;
            manager.track = path;
            manager.startPoint = start;
            manager.checkpoints = checkpoints;
            manager.pickupRoot = pickups;
            var kill = managerGo.AddComponent<KillZone>();
            kill.minimumHeight = -12f;

            var ambient = new GameObject("AmbientParticles").AddComponent<AmbientFollower>();
            ambient.leaves = level.Theme != Theme.FiestaPlaza;
            ambient.pollen = true;
            ambient.leafTint = level.Theme == Theme.UbeHills ? new Color(0.7f, 0.45f, 0.85f) : level.Theme == Theme.Manggahan ? new Color(0.55f, 0.7f, 0.2f) : new Color(0.4f, 0.68f, 0.25f);
            ambient.pollenTint = level.Theme == Theme.FiestaPlaza ? FiestaPalette.Pink : new Color(1f, 0.95f, 0.7f);

            BakeReflections(level.SceneName, trackBounds.center, new Vector3(worldSize, 60f, worldSize));
            PersistMeshes(level.SceneName);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + level.SceneName + ".unity");
        }

        static bool CoinBlocked(Vector3 pos)
        {
            return Physics.CheckSphere(pos + Vector3.up * 0.9f, 0.9f, ~(1 << LayerTrack | 1 << LayerGround | 1 << 2), QueryTriggerInteraction.Collide);
        }

        static void PlaceGenericCoins(Transform gameplay, TrackPath path, LevelInfo level, float finishDistance, float usable, float halfWidth)
        {
            var root = new GameObject("Coins").transform;
            root.SetParent(gameplay, false);
            bool fiesta = level.Number == 4;
            int groups = fiesta ? 13 : 8;
            int fives = fiesta ? 6 : 2;
            int placed = PlaceCoinGroups(root, path, finishDistance + 12f, finishDistance + usable - 4f, groups, halfWidth, 400 + level.Number, CoinBlocked);
            var risky = new List<Vector3>();
            foreach (var t in Object.FindObjectsByType<FiestaObstacle>(FindObjectsSortMode.None)) risky.Add(t.transform.position);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "JumpRamp") risky.Add(t.position + t.forward * 6f);
            int made = 0;
            for (int i = 0; i < risky.Count && made < fives; i++)
            {
                Vector3 r = risky[(i * 3) % risky.Count];
                float d = path.ClosestDistance(r, out Vector3 c);
                Vector3 p = path.Sample(d, out Vector3 f);
                float side = Vector3.Dot(r - p, path.Right(f)) > 0f ? -1f : 1f;
                Vector3 pos = p + path.Right(f) * side * halfWidth * 0.55f;
                if (CoinBlocked(pos)) continue;
                SpawnCoin(pos, root, 5);
                made++;
            }
            Debug.Log("Halo-Halo Rush Level " + level.Number + " coins: " + placed + " x1, " + made + " x5");
        }

        static void PlaceGenericMessages(Transform gameplay, TrackPath path, LevelInfo level, float finishDistance, float usable, float halfWidth, Transform shop)
        {
            var root = new GameObject("MessageTriggers").transform;
            root.SetParent(gameplay, false);
            bool final = level.Number == LevelCatalog.Levels.Length;
            PlaceMessageTrigger(root, path, finishDistance + 10f, halfWidth, null, final ? "Hanapin ang Halo-Halo shop! Sundan ang arrow." : "Sundan ang daan papunta sa pista →");
            if (final && shop)
            {
                float shopD = path.ClosestDistance(shop.position, out _);
                PlaceMessageTrigger(root, path, Mathf.Max(finishDistance + 20f, shopD - 28f), halfWidth, "Msg_L5_Hint", "Halo-Halo shop sa unahan!");
            }
            else PlaceMessageTrigger(root, path, finishDistance + usable * 0.32f, halfWidth, "Msg_L" + level.Number + "_Hint", "Maraming tao sa unahan! Dahan-dahan.");
            PlaceMessageTrigger(root, path, finishDistance + usable * 0.92f, halfWidth, null, final ? "Bumili ka na ba ng yelo at gatas? Tapos, sa finish!" : "Malapit na ang finish! Bilisan!");
        }

        static Transform BuildHaloHaloShop(Transform parent, TrackPath path, float distance, float halfWidth)
        {
            Vector3 p = path.Sample(distance, out Vector3 f);
            Vector3 right = path.Right(f);
            var root = new GameObject("HaloHaloShop").transform;
            root.SetParent(parent, false);
            root.position = p;
            root.rotation = Quaternion.LookRotation(Flat(f));
            var building = new GameObject("ShopBuilding").transform;
            building.SetParent(root, false);
            building.position = p + right * (halfWidth + 4.6f);
            building.rotation = Quaternion.LookRotation(-right);
            var stallAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level3Assets.StallPrefabs[2]);
            if (stallAsset)
            {
                var stall = (GameObject)PrefabUtility.InstantiatePrefab(stallAsset, building);
                stall.transform.localPosition = Vector3.zero;
                stall.transform.localRotation = Quaternion.identity;
                stall.transform.localScale = Vector3.one * 1.2f;
            }
            else
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.transform.SetParent(building, false);
                block.transform.localPosition = Vector3.up * 1.5f;
                block.transform.localScale = new Vector3(5f, 3f, 3f);
                block.GetComponent<MeshRenderer>().sharedMaterial = M("M_Flag0");
            }
            var awning = MeshFactory.CreateMeshObject("Awning", MeshFactory.RoundedSlab(6.4f, 0.08f, 4f, 0.05f, 1), M("M_Flag0"), building, true);
            awning.transform.localPosition = new Vector3(0f, 3.4f, 0.8f);
            awning.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            var signRoot = new GameObject("Sign").transform;
            signRoot.SetParent(building, false);
            signRoot.localPosition = new Vector3(0f, 4.6f, 1.2f);
            signRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(6.2f, 1.1f, 0.2f, 0.3f, 2), M("M_FinishBanner"), signRoot, true);
            var title = Text3D.Create("Title", signRoot, "HALO-HALO SHOP", 7f, FiestaPalette.Yellow, FiestaPalette.Purple, 4, 0.025f, true);
            title.transform.localPosition = new Vector3(0f, 0.12f, -0.15f);
            var sub = Text3D.Create("Sub", signRoot, "YELO + GATAS", 3.6f, Color.white, FiestaPalette.Purple, 2, 0.015f, true);
            sub.transform.localPosition = new Vector3(0f, -0.38f, -0.15f);
            var poles = new[] { -3.1f, 3.1f };
            foreach (var x in poles) BambooPole(building, building.TransformPoint(new Vector3(x, 0f, 2f)), 4.2f);
            Banderitas.Create("ShopBunting", building, new Vector3(-3.1f, 3.9f, 2f), new Vector3(3.1f, 3.9f, 2f), 0.6f, 0.5f, 0);
            var trigger = root.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 2f, 0f);
            trigger.size = new Vector3(halfWidth * 2f + 2f, 4f, 3f);
            var shop = root.gameObject.AddComponent<FinalShopPurchase>();
            shop.building = building;
            shop.clickCenter = new Vector3(0f, 1.8f, 0f);
            shop.clickSize = new Vector3(7f, 4f, 5f);
            var marker = MeshFactory.CreateMeshObject("DriveInStripe", MeshFactory.RoundedSlab(halfWidth * 2f, 0.03f, 1.6f, 0.03f, 1), M("M_FinishBanner"), root, false);
            marker.transform.localPosition = Vector3.up * 0.05f;
            return building;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }

        static Color HillsTint(Theme theme)
        {
            switch (theme)
            {
                case Theme.Niyugan: return new Color(0.55f, 0.78f, 0.5f);
                case Theme.Manggahan: return new Color(0.7f, 0.78f, 0.42f);
                case Theme.UbeHills: return new Color(0.62f, 0.55f, 0.78f);
                case Theme.FiestaPlaza: return new Color(0.78f, 0.62f, 0.6f);
                default: return new Color(0.6f, 0.78f, 0.45f);
            }
        }

        static bool IsNear(TrackPath path, float distance, List<Occupied> occupied, float radius)
        {
            Vector3 p = path.Sample(distance, out _);
            foreach (var o in occupied)
                if ((o.position - p).sqrMagnitude < (o.radius + radius) * (o.radius + radius)) return true;
            return false;
        }

        static float FindStraight(TrackPath path, float target, float window)
        {
            float best = target;
            float bestCurve = float.MaxValue;
            for (float d = target - window * 0.5f; d <= target + window * 0.5f; d += 2f)
            {
                path.Sample(d - 8f, out Vector3 a);
                path.Sample(d + 8f, out Vector3 b);
                Vector3 p0 = path.Sample(d - 8f, out _);
                Vector3 p1 = path.Sample(d + 8f, out _);
                float curve = 1f - Vector3.Dot(Flat(a), Flat(b)) + Mathf.Abs(p1.y - p0.y) * 0.2f;
                if (curve < bestCurve)
                {
                    bestCurve = curve;
                    best = d;
                }
            }
            return best;
        }

        static void CreateFinishLine(Transform parent, TrackPath path, float distance, float halfWidth)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Karting + "Prefabs/Props/StartFinishLine.prefab");
            var finish = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            PrefabUtility.UnpackPrefabInstance(finish, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            finish.name = "FinishLine";
            foreach (var behaviour in finish.GetComponents<MonoBehaviour>())
                if (!(behaviour is FinishLine)) Object.DestroyImmediate(behaviour);
            finish.transform.position = p;
            finish.transform.rotation = Quaternion.LookRotation(Flat(forward));
            float width = halfWidth * 2f + 2.6f;
            finish.transform.localScale = new Vector3(width / 13.62f, 1f, 1f);
            var collider = finish.GetComponent<BoxCollider>();
            if (collider) collider.isTrigger = true;
            finish.AddComponent<FinishLine>();

            Vector3 right = path.Right(forward);
            var bannerRoot = new GameObject("FinishBanner").transform;
            bannerRoot.SetParent(parent, false);
            bannerRoot.position = p + Vector3.up * 7.4f;
            bannerRoot.rotation = Quaternion.LookRotation(-Flat(forward));
            var slab = MeshFactory.CreateMeshObject("Banner", MeshFactory.RoundedSlab(width * 0.72f, 1.5f, 0.25f, 0.4f), M("M_FinishBanner"), bannerRoot, true);
            slab.transform.localPosition = Vector3.zero;
            var text = Text3D.Create("FinishText", bannerRoot, "HALO-HALO RUSH", 9f, FiestaPalette.Yellow, FiestaPalette.Purple, 4, 0.04f, true);
            text.transform.localPosition = new Vector3(0f, 0.05f, -0.2f);
            var back = Text3D.Create("FinishTextBack", bannerRoot, "FIESTA FINISH!", 8f, FiestaPalette.Yellow, FiestaPalette.Purple, 4, 0.04f, true);
            back.transform.localPosition = new Vector3(0f, 0.05f, 0.2f);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Banderitas.Create("FinishBunting", parent, p - right * (width * 0.5f) + Vector3.up * 6.4f, p + right * (width * 0.5f) + Vector3.up * 6.4f, 1.0f, 0.75f, 0);
            Banderitas.Create("FinishBunting2", parent, p - right * (width * 0.5f) + Vector3.up * 5.6f + Flat(forward) * 1.2f, p + right * (width * 0.5f) + Vector3.up * 5.6f + Flat(forward) * 1.2f, 1.4f, 0.6f, 0);
        }

        static Checkpoint CreateCheckpoint(Transform parent, TrackPath path, float distance, float halfWidth, int index)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            Vector3 flatForward = Flat(forward);
            Vector3 right = path.Right(forward);
            var root = new GameObject("Checkpoint_" + (index + 1));
            root.transform.SetParent(parent, false);
            root.transform.position = p;
            root.transform.rotation = Quaternion.LookRotation(flatForward);

            var glow = new List<Renderer>();
            float span = halfWidth + 2.4f;
            for (int side = -1; side <= 1; side += 2)
            {
                var pillar = Place(Pillar, p + right * span * side, 0f, root.transform);
                if (pillar)
                {
                    pillar.transform.rotation = Quaternion.LookRotation(flatForward);
                    glow.AddRange(pillar.GetComponentsInChildren<Renderer>());
                    AddBoxCollider(pillar, 0.8f, LayerEnvironment);
                }
            }
            var banner = new GameObject("Banner").transform;
            banner.SetParent(root.transform, false);
            banner.localPosition = Vector3.up * 6.9f;
            banner.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var slab = MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(span * 2f + 1.2f, 1.1f, 0.3f, 0.35f), M("M_CheckpointGlow"), banner, true);
            glow.Add(slab.GetComponent<Renderer>());
            var label = Text3D.Create("Number", banner, "CHECKPOINT " + (index + 1), 8f, Color.white, FiestaPalette.Purple, 3, 0.04f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.22f);
            var labelBack = Text3D.Create("NumberBack", banner, "CHECKPOINT " + (index + 1), 8f, Color.white, FiestaPalette.Purple, 3, 0.04f, true);
            labelBack.transform.localPosition = new Vector3(0f, 0.02f, 0.22f);
            labelBack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Banderitas.Create("Bunting", root.transform, Vector3.up * 6.2f - Vector3.right * span, Vector3.up * 6.2f + Vector3.right * span, 0.9f, 0.6f, 0);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(span * 2f, 6f, 2.5f);
            trigger.center = Vector3.up * 2.5f;

            var respawn = new GameObject("Respawn").transform;
            respawn.SetParent(root.transform, false);
            respawn.localPosition = Vector3.forward * 3f + Vector3.up * 0.3f;
            respawn.localRotation = Quaternion.identity;

            var checkpoint = root.AddComponent<Checkpoint>();
            checkpoint.index = index;
            checkpoint.respawnPoint = respawn;
            checkpoint.glowRenderers = glow.ToArray();
            return checkpoint;
        }

        static void CreateBoostPad(Transform parent, TrackPath path, float distance, float lateral)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            Vector3 position = p + path.Right(forward) * lateral + Vector3.up * 0.05f;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "Prefabs/SpeedPad.prefab");
            var pad = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            pad.name = "BoostPad";
            pad.transform.position = position;
            pad.transform.rotation = Quaternion.LookRotation(Flat(forward));
            pad.transform.localScale = new Vector3(3.2f, 1f, 2.6f);
            var boost = M("M_BoostPad");
            foreach (var r in pad.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                    if (!shared[i] || shared[i].shader.name == "Standard" || shared[i].name.StartsWith("Default")) shared[i] = boost;
                r.sharedMaterials = shared;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var powerup = pad.GetComponent<ArcadeKartPowerup>();
            if (powerup)
            {
                powerup.boostStats = new ArcadeKart.StatPowerup
                {
                    PowerUpID = "SpeedPad",
                    MaxTime = 1.6f,
                    modifiers = new ArcadeKart.Stats { TopSpeed = 6f, Acceleration = 8f }
                };
                powerup.cooldown = 1.2f;
                powerup.disableGameObjectWhenActivated = false;
            }
            var box = pad.GetComponent<BoxCollider>();
            if (box)
            {
                box.isTrigger = true;
                box.size = new Vector3(1f, 2f, 1f);
                box.center = new Vector3(0f, 0.8f, 0f);
            }
            pad.AddComponent<BoostPadFeedback>();
        }

        static void CreateRamp(Transform parent, TrackPath path, float distance, float lateral)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Karting + "Prefabs/Props/JumpRamp.prefab");
            var ramp = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            ramp.name = "JumpRamp";
            ramp.transform.rotation = Quaternion.LookRotation(Flat(forward));
            ramp.transform.position = p + path.Right(forward) * lateral - Flat(forward) * 2.6f;
            ramp.transform.localScale = new Vector3(0.9f, 0.55f, 1.1f);
            foreach (var t in ramp.GetComponentsInChildren<Transform>()) t.gameObject.layer = LayerTrack;
        }

        static void Supports(Transform parent, TrackPath path, Transform track)
        {
            var root = new GameObject("TrackSupports").transform;
            root.SetParent(parent, false);
            float spacing = 14f;
            for (float d = 0f; d < path.Length; d += spacing)
            {
                Vector3 p = path.Sample(d, out Vector3 forward);
                if (p.y < 2.2f) continue;
                Vector3 right = path.Right(forward);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 basePoint = p + right * side * (path.roadHalfWidth + 0.6f);
                    basePoint.y = 0f;
                    if (Physics.Raycast(new Vector3(basePoint.x, p.y - 0.6f, basePoint.z), Vector3.down, out RaycastHit hit, p.y, 1 << LayerTrack)) continue;
                    var spec = new ModelSpec(Pillar.path, p.y - 0.2f, 1f, null, true);
                    var pillar = Place(spec, basePoint, 0f, root);
                    if (!pillar) continue;
                    pillar.transform.rotation = Quaternion.LookRotation(Flat(forward));
                    AddBoxCollider(pillar, 0.8f, LayerEnvironment);
                    SetStatic(pillar);
                }
            }
        }

        static void PopulateScenery(Transform parent, TrackPath path, Theme theme, List<Occupied> occupied, System.Random random, int count, float halfWidth)
        {
            var specs = SceneryFor(theme);
            var placed = new List<Occupied>();
            int attempts = 0;
            int created = 0;
            while (created < count && attempts < count * 8)
            {
                attempts++;
                var spec = Pick(specs, random);
                float d = (float)random.NextDouble() * path.Length;
                Vector3 p = path.Sample(d, out Vector3 forward);
                Vector3 right = path.Right(forward);
                float side = random.NextDouble() > 0.5 ? 1f : -1f;
                float radius = Mathf.Max(0.8f, spec.height * 0.45f);
                if (spec == BuildingShort || spec == BuildingMedium) radius = 10f;
                if (spec == NipaHut) radius = 4.5f;
                float near = halfWidth + 2.5f + radius;
                bool far = random.NextDouble() < 0.35;
                float lateral = near + (float)random.NextDouble() * (far ? 45f : 12f);
                Vector3 candidate = p + right * side * lateral;
                candidate.y = 0f;
                path.ClosestDistance(candidate, out Vector3 closest);
                Vector3 delta = candidate - closest;
                delta.y = 0f;
                if (delta.magnitude < near) continue;
                if (Physics.Raycast(candidate + Vector3.up * 80f, Vector3.down, 80f, 1 << LayerTrack)) continue;
                bool blocked = false;
                foreach (var o in placed) if ((o.position - candidate).sqrMagnitude < (o.radius + radius) * (o.radius + radius) * 0.7f) { blocked = true; break; }
                if (!blocked) foreach (var o in occupied) if ((o.position - candidate).sqrMagnitude < (o.radius + radius) * (o.radius + radius)) { blocked = true; break; }
                if (blocked) continue;

                float yaw = (float)random.NextDouble() * 360f;
                if (spec == NipaHut || spec == BuildingShort || spec == BuildingMedium)
                {
                    Vector3 toRoad = closest - candidate;
                    yaw = Quaternion.LookRotation(Flat(toRoad)).eulerAngles.y + (spec == NipaHut ? 0f : 90f);
                }
                var go = Place(spec, candidate, yaw, parent, 0.85f + (float)random.NextDouble() * 0.35f);
                if (!go) continue;
                if (spec.collider) AddBoxCollider(go, spec == PalmTree || spec == FirTree || spec == TreeRound || spec == TreeBox ? 0.2f : 0.8f, LayerEnvironment);
                else foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                if (spec == PalmTree || spec == TreeRound) go.AddComponent<Sway>().angle = 1.2f;
                else SetStatic(go);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    if (spec.height < 1.2f) r.shadowCastingMode = ShadowCastingMode.Off;
                placed.Add(new Occupied { position = candidate, radius = radius });
                created++;
            }
        }

        static void DirtShoulders(Transform parent, TrackPath path, float halfWidth)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            int n = path.points.Count;
            float v = 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                int baseIndex = -1;
                for (int i = 0; i <= n; i++)
                {
                    Vector3 a = path.points[i % n];
                    Vector3 b = path.points[(i + 1) % n];
                    bool low = a.y < 0.8f;
                    Vector3 right = path.Right(b - a);
                    Vector3 inner = a + right * side * (halfWidth + 0.6f);
                    Vector3 outer = a + right * side * (halfWidth + 4.2f);
                    inner.y = 0.025f;
                    outer.y = 0.02f;
                    if (i > 0) v += Vector3.Distance(path.points[(i - 1) % n], a) / 4f;
                    if (!low)
                    {
                        baseIndex = -1;
                        continue;
                    }
                    int index = vertices.Count;
                    vertices.Add(inner);
                    vertices.Add(outer);
                    uvs.Add(new Vector2(0f, v));
                    uvs.Add(new Vector2(0.9f, v));
                    if (baseIndex >= 0)
                    {
                        if (side > 0)
                        {
                            triangles.Add(baseIndex); triangles.Add(index); triangles.Add(baseIndex + 1);
                            triangles.Add(baseIndex + 1); triangles.Add(index); triangles.Add(index + 1);
                        }
                        else
                        {
                            triangles.Add(baseIndex); triangles.Add(baseIndex + 1); triangles.Add(index);
                            triangles.Add(baseIndex + 1); triangles.Add(index + 1); triangles.Add(index);
                        }
                    }
                    baseIndex = index;
                }
            }
            var mesh = new Mesh { name = "DirtShoulders" };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            bool flipped = false;
            foreach (var normal in normals) if (normal.y < 0f) { flipped = true; break; }
            if (flipped)
            {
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
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            var go = MeshFactory.CreateMeshObject("DirtShoulders", mesh, M("M_Dirt"), parent);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            go.layer = LayerGround;
            SetStatic(go);
        }

        static ArcadeKart CreateKart(Transform parent, Transform start, LevelInfo level)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Karting + "Prefabs/KartClassic/KartClassic_Player.prefab");
            var kartGo = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            kartGo.name = "PlayerKart";
            kartGo.transform.SetPositionAndRotation(start.position, start.rotation);
            foreach (var keyboard in kartGo.GetComponents<KeyboardInput>()) Object.DestroyImmediate(keyboard, true);
            if (!kartGo.GetComponent<HaloKartInput>()) kartGo.AddComponent<HaloKartInput>();
            var hop = kartGo.AddComponent<KartHop>();
            var visual = kartGo.transform.Find("KartVisual");
            hop.visual = visual;
            var effects = kartGo.AddComponent<KartEffects>();
            bool rural = level.Theme == Theme.Baryo || level.Theme == Theme.Niyugan || level.Theme == Theme.Manggahan;
            effects.dirtLayers = rural ? (1 << LayerGround | 1 << LayerEnvironment | 1 << LayerTrack) : (1 << LayerGround | 1 << LayerEnvironment);
            effects.dustColor = level.Theme == Theme.UbeHills ? new Color(0.76f, 0.66f, 0.72f) : new Color(0.8f, 0.66f, 0.48f);
            var body = kartGo.GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var kart = kartGo.GetComponent<ArcadeKart>();
            foreach (var r in kartGo.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            return kart;
        }

        static ChaseCamera CreateCamera(ArcadeKart kart)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 900f;
            cam.allowMSAA = true;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = true;
            data.requiresDepthOption = CameraOverrideOption.UsePipelineSettings;
            var chase = camGo.AddComponent<ChaseCamera>();
            chase.target = kart;
            chase.obstructionLayers = 1 << LayerEnvironment;
            camGo.transform.position = kart.transform.position - kart.transform.forward * 6.4f + Vector3.up * 2.5f;
            camGo.transform.LookAt(kart.transform.position + Vector3.up);
            return chase;
        }

        static void PersistMeshes(string sceneName)
        {
            string folder = ScenesDir + "/" + sceneName;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(ScenesDir, sceneName);
            string meshFolder = folder + "/Meshes";
            if (AssetDatabase.IsValidFolder(meshFolder)) AssetDatabase.DeleteAsset(meshFolder);
            AssetDatabase.CreateFolder(folder, "Meshes");
            var saved = new Dictionary<Mesh, Mesh>();
            int counter = 0;
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mesh = filter.sharedMesh;
                if (!mesh || AssetDatabase.Contains(mesh)) continue;
                if (!saved.TryGetValue(mesh, out var asset))
                {
                    asset = Object.Instantiate(mesh);
                    asset.name = mesh.name;
                    AssetDatabase.CreateAsset(asset, meshFolder + "/" + mesh.name + "_" + counter++ + ".asset");
                    saved[mesh] = asset;
                }
                filter.sharedMesh = asset;
            }
            foreach (var renderer in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mesh = renderer.mesh;
                if (!mesh || AssetDatabase.Contains(mesh)) continue;
                if (!saved.TryGetValue(mesh, out var asset))
                {
                    asset = Object.Instantiate(mesh);
                    AssetDatabase.CreateAsset(asset, meshFolder + "/" + mesh.name + "_" + counter++ + ".asset");
                    saved[mesh] = asset;
                }
                renderer.mesh = asset;
            }
        }
    }
}
