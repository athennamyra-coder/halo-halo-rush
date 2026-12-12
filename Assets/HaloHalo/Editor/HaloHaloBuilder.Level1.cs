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
        static readonly HashSet<string> RoadDriveMaterials = new HashSet<string> { "Road_Dirt_Road" };
        static readonly HashSet<string> RoadGroundMaterials = new HashSet<string> { "Road_Aerial_Grass", "Road_Ground_Dirt", "Road_Dirt_Road_Bare", "Road_Cobblestone", "Road_Terrain_Far", "Road_Sloped_Rock", "Road_Tall_Cliff", "Road_Mud_Pile" };
        static readonly HashSet<string> RoadNoShadowMaterials = new HashSet<string> { "Road_Dirt_Road", "Road_Dirt_Road_Trails", "Road_Road_Edge_Gravel_Dusty", "Road_Puddle_Streaks", "Road_Fallen_Generic_Leaves", "Road_Fallen_Maple_Leaves", "Road_Rock_Decal", "Road_Grass_Vegetation_Green", "Road_Grass_Vegetation_Dry", "Road_Aerial_Grass", "Road_Grass_Close", "Road_Terrain_Far", "Road_Ground_Dirt" };
        static readonly HashSet<string> RoadTreeMaterials = new HashSet<string> { "Road_Background_Tree_Atlas", "Road_Trunk_Birch", "Road_Trunk_Oak", "Road_Forest_Bush" };

        [MenuItem("Halo-Halo Rush/Rebuild Level 1 (Baryo sa Umaga)", priority = 23)]
        public static void RebuildLevel1()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Level1Assets.PrepareAll();
                ApplyPinipigModel();
                EnsurePesoFont();
                EnsureCoinPrefabs(false);
                WriteMessages();
                BuildLevel1Scene(LevelCatalog.Get(1));
                ConfigureBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void ApplyPinipigModel()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(ResourcesDir + "/HaloHaloAssets.asset");
            var ricePot = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.RicePotPrefab);
            if (!assets || !ricePot) return;
            assets.ingredientModels[(int)Ingredient.Pinipig] = ricePot;
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
        }

        public static void BuildLevel1Scene(LevelInfo level)
        {
            Progress("Building Level 1: Baryo sa Umaga", 0.5f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var random = new System.Random(2024);
            var world = new GameObject("World").transform;
            var scenery = new GameObject("BarrioScenery").transform;
            scenery.SetParent(world, false);
            var gameplay = new GameObject("Gameplay").transform;

            var roadAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.RoadModel);
            var road = (GameObject)PrefabUtility.InstantiatePrefab(roadAsset, world);
            road.name = "DirtRoadThroughForest";
            Transform driveSurface = null;
            var treeColliders = new List<Collider>();
            foreach (var renderer in road.GetComponentsInChildren<MeshRenderer>(true))
            {
                string material = renderer.sharedMaterial ? renderer.sharedMaterial.name : "";
                var filter = renderer.GetComponent<MeshFilter>();
                if (material == "Road_Metal_Fence")
                {
                    renderer.gameObject.SetActive(false);
                    continue;
                }
                renderer.shadowCastingMode = RoadNoShadowMaterials.Contains(material) ? ShadowCastingMode.Off : ShadowCastingMode.On;
                if (RoadDriveMaterials.Contains(material))
                {
                    renderer.gameObject.layer = LayerTrack;
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    driveSurface = renderer.transform;
                }
                else if (RoadGroundMaterials.Contains(material))
                {
                    renderer.gameObject.layer = LayerGround;
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                }
                else if (RoadTreeMaterials.Contains(material))
                {
                    var temp = renderer.gameObject.AddComponent<MeshCollider>();
                    temp.sharedMesh = filter.sharedMesh;
                    treeColliders.Add(temp);
                }
            }
            SetStatic(road);
            Physics.SyncTransforms();
            if (!driveSurface)
            {
                Debug.LogError("Halo-Halo Rush: the dirt road scene has no Dirt_Road surface.");
                return;
            }

            var points = TraceOpenRoad(driveSurface.GetComponent<MeshCollider>(), out float halfWidth);
            var pathGo = new GameObject("TrackPath");
            pathGo.transform.SetParent(gameplay, false);
            var path = pathGo.AddComponent<TrackPath>();
            path.points = points;
            path.closed = false;
            path.roadHalfWidth = halfWidth;
            path.Rebuild();
            float length = path.Length;
            Debug.Log("Halo-Halo Rush Level 1 road: " + points.Count + " points, " + length.ToString("F0") + " m, half width " + halfWidth.ToString("F1") + " m");

            var roadBounds = RendererBounds(road);
            SetupEnvironment(scene, level.SkyTop, level.SkyHorizon, level.SunColor, level.SunEuler, level.FogColor, "M_Sky_L1", 90f, 520f);
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.9f, 1.15f);
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.95f, 0.88f);
            RenderSettings.ambientGroundColor = new Color(0.5f, 0.46f, 0.36f);
            RenderSettings.sun.intensity = 2.1f;
            RenderSettings.sun.shadowStrength = 0.72f;
            var skyMaterial = M("M_Sky_L1");
            ConfigureSky(skyMaterial, level.SkyTop, level.SkyHorizon, level.SunColor, level.SunEuler, 0.36f);
            skyMaterial.SetColor("_CloudShade", new Color(0.82f, 0.88f, 0.98f));
            Clouds(world, roadBounds.center, 320f, random, 12);

            BuildRoadWalls(gameplay, path, halfWidth);

            var occupied = new List<Occupied>();
            float startDistance = 7f;
            float finishDistance = length - 14f;
            var start = new GameObject("StartPoint").transform;
            start.SetParent(gameplay, false);
            Vector3 startPos = path.Sample(startDistance, out Vector3 startForward);
            start.position = startPos + Vector3.up * 0.4f;
            start.rotation = Quaternion.LookRotation(Flat(startForward));
            CreateStartBanner(gameplay, path, startDistance + 5f, halfWidth);
            occupied.Add(new Occupied { position = path.Sample(startDistance + 5f, out _), radius = 10f });

            FinishLineSetup.PlaceOnPath(gameplay, path, finishDistance, halfWidth, FinishGate.Style.KartingArch); // shared FinishLine.prefab
            occupied.Add(new Occupied { position = path.Sample(finishDistance, out _), radius = 12f });

            var checkpoints = new List<Checkpoint>();
            float span = finishDistance - (startDistance + 12f);
            for (int i = 0; i < level.Checkpoints; i++)
            {
                float d = startDistance + 12f + span * (i + 1) / (level.Checkpoints + 1);
                checkpoints.Add(CreateBambooCheckpoint(gameplay, path, d, halfWidth, i));
                occupied.Add(new Occupied { position = path.Sample(d, out _), radius = 8f });
            }

            for (int i = 0; i < level.BoostPads; i++)
            {
                float target = startDistance + 20f + span * (i + 0.5f) / level.BoostPads;
                float d = FindStraight(path, target, 24f);
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 6f); attempt++) d += 5f;
                CreateBoostPad(gameplay, path, d, 0f);
                occupied.Add(new Occupied { position = path.Sample(d, out _), radius = 6f });
            }

            var pickups = new GameObject("Pinipig").transform;
            pickups.SetParent(gameplay, false);
            for (int i = 0; i < level.Placed; i++)
            {
                float d = startDistance + 18f + (span - 10f) * (i + 0.5f) / level.Placed;
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 3.5f); attempt++) d += 3f;
                Vector3 p = path.Sample(d, out Vector3 forward);
                float lateral = Mathf.Sin(i * 2.1f) * halfWidth * 0.35f;
                var pickup = IngredientPickup.Spawn(level.Ingredient, p + path.Right(forward) * lateral, pickups);
                pickup.spinSpeed = 55f;
                pickup.bobHeight = 0.22f;
                var glow = new GameObject("SoftGlow").AddComponent<Light>();
                glow.transform.SetParent(pickup.transform, false);
                glow.transform.localPosition = Vector3.up * 1.2f;
                glow.type = LightType.Point;
                glow.range = 3.5f;
                glow.intensity = 2.2f;
                glow.color = new Color(1f, 0.86f, 0.55f);
                glow.shadows = LightShadows.None;
                occupied.Add(new Occupied { position = p, radius = 3f });
            }

            BuildLevel1Obstacles(gameplay, path, halfWidth, startDistance, span, occupied, random);
            Physics.SyncTransforms();
            var coinRoot = new GameObject("Coins").transform;
            coinRoot.SetParent(gameplay, false);
            int coinCount = PlaceCoinGroups(coinRoot, path, startDistance + 14f, finishDistance - 6f, 10, halfWidth, 101, CoinBlocked);
            Debug.Log("Halo-Halo Rush Level 1 coins: " + coinCount);
            var messages = new GameObject("MessageTriggers").transform;
            messages.SetParent(gameplay, false);
            PlaceMessageTrigger(messages, path, startDistance + 12f, halfWidth, null, "Sundan ang daan papunta sa baryo \u2192");
            PlaceMessageTrigger(messages, path, startDistance + span * 0.22f, halfWidth, "Msg_L1_Hint", "Ingat! Kalabaw at manok sa unahan!");
            PlaceMessageTrigger(messages, path, startDistance + span * 0.6f, halfWidth, null, "Kunin ang mga piso! Pambili ng yelo at gatas.");
            PlaceMessageTrigger(messages, path, finishDistance - 30f, halfWidth, null, "Malapit na ang finish! Bilisan!");

            for (int i = 0; i < 3; i++)
            {
                float d = startDistance + 30f + span * (i + 0.3f) / 3f;
                if (IsNear(path, d, occupied, 6f)) d += 7f;
                Vector3 p = path.Sample(d, out Vector3 forward);
                BuntingAcross(scenery, p, path.Right(forward), halfWidth + 1.6f, 6f);
            }

            PlaceBarrio(scenery, path, halfWidth, occupied, random);
            foreach (var temp in treeColliders) if (temp) Object.DestroyImmediate(temp);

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
            float lowest = float.MaxValue;
            foreach (var p in points) lowest = Mathf.Min(lowest, p.y);
            managerGo.AddComponent<KillZone>().minimumHeight = lowest - 25f;

            var ambient = new GameObject("AmbientParticles").AddComponent<AmbientFollower>();
            ambient.leaves = true;
            ambient.pollen = true;
            ambient.leafTint = new Color(0.55f, 0.72f, 0.28f);
            ambient.pollenTint = new Color(1f, 0.96f, 0.78f);

            BakeReflections(level.SceneName, roadBounds.center, new Vector3(roadBounds.size.x, 120f, roadBounds.size.z));
            PersistMeshes(level.SceneName);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + level.SceneName + ".unity");
        }

        static bool RoadSurface(MeshCollider collider, Vector3 p, float referenceY, out Vector3 hitPoint)
        {
            hitPoint = p;
            var ray = new Ray(new Vector3(p.x, referenceY + 4f, p.z), Vector3.down);
            if (collider.Raycast(ray, out RaycastHit hit, 10f) && hit.normal.y > 0.45f)
            {
                hitPoint = hit.point;
                return true;
            }
            return false;
        }

        static float RoadEdge(MeshCollider collider, Vector3 surface, Vector3 side)
        {
            float last = 0f;
            float y = surface.y;
            for (float o = 0.5f; o <= 9f; o += 0.5f)
            {
                if (!RoadSurface(collider, surface + side * o, y, out Vector3 q) || Mathf.Abs(q.y - y) > 0.6f) break;
                y = q.y;
                last = o;
            }
            return last;
        }

        static float RoadSpan(MeshCollider collider, Vector3 surface, Vector3 direction)
        {
            float last = 0f;
            float y = surface.y;
            for (float o = 1f; o <= 40f; o += 1f)
            {
                if (!RoadSurface(collider, surface + direction * o, y, out Vector3 q) || Mathf.Abs(q.y - y) > 1.5f) break;
                y = q.y;
                last = o;
            }
            return last;
        }

        static List<Vector3> TraceDirection(MeshCollider collider, Vector3 start, Vector3 direction, List<float> widths)
        {
            var points = new List<Vector3>();
            Vector3 pos = start;
            Vector3 dir = direction;
            for (int i = 0; i < 2000; i++)
            {
                if (!RoadSurface(collider, pos + dir * 1.5f, pos.y, out Vector3 s)) break;
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                float r = RoadEdge(collider, s, right);
                float l = RoadEdge(collider, s, -right);
                Vector3 c = s;
                if (r + l < 13f)
                {
                    c = s + right * ((r - l) * 0.5f);
                    widths.Add((r + l) * 0.5f);
                }
                if (RoadSurface(collider, c, s.y, out Vector3 centered)) c = centered;
                Vector3 nd = c - pos;
                nd.y = 0f;
                if (nd.sqrMagnitude > 0.01f) dir = Vector3.Slerp(dir, nd.normalized, 0.5f).normalized;
                pos = c;
                points.Add(pos);
            }
            return points;
        }

        public static List<Vector3> TraceOpenRoad(MeshCollider collider, out float halfWidth)
        {
            var mesh = collider.sharedMesh;
            var vertices = mesh.vertices;
            var toWorld = collider.transform.localToWorldMatrix;
            Vector3 seed = toWorld.MultiplyPoint3x4(vertices[0]);
            Vector3 axis = Vector3.forward;
            float bestScore = -1f;
            int stride = Mathf.Max(1, vertices.Length / 160);
            for (int v = 0; v < vertices.Length; v += stride)
            {
                Vector3 w = toWorld.MultiplyPoint3x4(vertices[v]);
                if (!RoadSurface(collider, w, w.y, out Vector3 surface)) continue;
                Vector3 cross = Vector3.zero;
                Vector3 crossDir = Vector3.right;
                float narrowest = float.MaxValue;
                for (int a = 0; a < 18; a++)
                {
                    Vector3 dir = Quaternion.Euler(0f, a * 10f, 0f) * Vector3.forward;
                    float f = RoadEdge(collider, surface, dir);
                    float back = RoadEdge(collider, surface, -dir);
                    if (f + back < narrowest)
                    {
                        narrowest = f + back;
                        crossDir = dir;
                        cross = dir * ((f - back) * 0.5f);
                    }
                }
                if (narrowest < 4f) continue;
                if (!RoadSurface(collider, surface + cross, surface.y, out Vector3 centered)) continue;
                Vector3 along = Vector3.Cross(Vector3.up, crossDir);
                float score = Mathf.Min(RoadSpan(collider, centered, along), RoadSpan(collider, centered, -along));
                if (score > bestScore)
                {
                    bestScore = score;
                    seed = centered;
                    axis = along;
                }
            }
            var widths = new List<float>();
            var forward = TraceDirection(collider, seed, axis, widths);
            var backward = TraceDirection(collider, seed, -axis, widths);
            backward.Reverse();
            var points = new List<Vector3>(backward);
            points.Add(seed);
            points.AddRange(forward);
            if (points.Count > 2 && points[0].y < points[points.Count - 1].y - 25f) points.Reverse();

            halfWidth = 3.5f;
            if (widths.Count > 0)
            {
                widths.Sort();
                halfWidth = Mathf.Clamp(widths[widths.Count / 2], 2.5f, 7f);
            }
            var smoothed = new List<Vector3>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 sum = Vector3.zero;
                int n = 0;
                for (int k = -3; k <= 3; k++)
                {
                    int j = i + k;
                    if (j < 0 || j >= points.Count) continue;
                    sum += points[j];
                    n++;
                }
                Vector3 avg = sum / n;
                if (RoadSurface(collider, avg, points[i].y, out Vector3 snapped)) avg = snapped;
                else avg.y = points[i].y;
                smoothed.Add(avg);
            }
            return smoothed;
        }

        static void BuildRoadWalls(Transform parent, TrackPath path, float halfWidth)
        {
            var root = new GameObject("RoadEdgeWalls").transform;
            root.SetParent(parent, false);
            float step = 2.5f;
            float offset = halfWidth + 0.6f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (float d = 0f; d < path.Length; d += step)
                {
                    Vector3 a = path.Sample(d, out Vector3 forwardA);
                    Vector3 b = path.Sample(Mathf.Min(d + step, path.Length), out Vector3 forwardB);
                    Vector3 pa = a + path.Right(forwardA) * side * offset;
                    Vector3 pb = b + path.Right(forwardB) * side * offset;
                    Vector3 delta = pb - pa;
                    if (delta.sqrMagnitude < 0.01f) continue;
                    var wall = new GameObject("Wall");
                    wall.transform.SetParent(root, false);
                    wall.transform.position = (pa + pb) * 0.5f + Vector3.up * 1.2f;
                    wall.transform.rotation = Quaternion.LookRotation(new Vector3(delta.x, 0f, delta.z));
                    var box = wall.AddComponent<BoxCollider>();
                    box.size = new Vector3(0.6f, 4f, new Vector2(delta.x, delta.z).magnitude + 0.4f);
                }
            }
            for (int end = 0; end < 2; end++)
            {
                float d = end == 0 ? 0.5f : path.Length - 0.5f;
                Vector3 p = path.Sample(d, out Vector3 forward);
                var cap = new GameObject(end == 0 ? "StartCap" : "EndCap");
                cap.transform.SetParent(root, false);
                cap.transform.position = p + Vector3.up * 1.5f;
                cap.transform.rotation = Quaternion.LookRotation(Flat(forward));
                cap.AddComponent<BoxCollider>().size = new Vector3(halfWidth * 2f + 3f, 5f, 0.8f);
            }
        }

        static void CreateStartBanner(Transform parent, TrackPath path, float distance, float halfWidth)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            Vector3 right = path.Right(forward);
            var root = new GameObject("StartLine").transform;
            root.SetParent(parent, false);
            root.position = p;
            root.rotation = Quaternion.LookRotation(Flat(forward));
            float span = halfWidth + 1.3f;
            BambooPole(root, p - right * span - Vector3.up * 0.3f, 6.6f);
            BambooPole(root, p + right * span - Vector3.up * 0.3f, 6.6f);
            var banner = new GameObject("Banner").transform;
            banner.SetParent(root, false);
            banner.localPosition = Vector3.up * 5.6f;
            banner.localRotation = Quaternion.identity;
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(span * 2f, 1.1f, 0.25f, 0.35f), M("M_Flag1"), banner, true);
            var label = Text3D.Create("Simula", banner, "SIMULA! START", 8f, FiestaPalette.Pink, FiestaPalette.Purple, 3, 0.04f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.2f);
            Banderitas.Create("StartBunting", root, Vector3.up * 5f - Vector3.right * span, Vector3.up * 5f + Vector3.right * span, 0.8f, 0.55f, 0);
            var stripe = MeshFactory.CreateMeshObject("StartStripe", MeshFactory.RoundedSlab(span * 2f - 1f, 0.6f, 0.04f, 0.05f), M("M_FlagString"), root, false);
            stripe.transform.localPosition = Vector3.up * 0.06f;
            stripe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float slope = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            stripe.transform.localRotation = Quaternion.Euler(90f - slope, 0f, 0f);
        }

        static Checkpoint CreateBambooCheckpoint(Transform parent, TrackPath path, float distance, float halfWidth, int index)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            Vector3 flatForward = Flat(forward);
            Vector3 right = path.Right(forward);
            var root = new GameObject("Checkpoint_" + (index + 1));
            root.transform.SetParent(parent, false);
            root.transform.position = p;
            root.transform.rotation = Quaternion.LookRotation(flatForward);
            float span = halfWidth + 1.3f;
            var glow = new List<Renderer>();
            glow.Add(BambooPole(root.transform, p - right * span - Vector3.up * 0.3f, 6.4f).GetComponent<Renderer>());
            glow.Add(BambooPole(root.transform, p + right * span - Vector3.up * 0.3f, 6.4f).GetComponent<Renderer>());
            var banner = new GameObject("Banner").transform;
            banner.SetParent(root.transform, false);
            banner.localPosition = Vector3.up * 5.4f;
            banner.localRotation = Quaternion.identity;
            var board = MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(span * 2f, 1f, 0.25f, 0.3f), M("M_CheckpointGlow"), banner, true);
            glow.Add(board.GetComponent<Renderer>());
            var label = Text3D.Create("Number", banner, "CHECKPOINT " + (index + 1), 7f, Color.white, FiestaPalette.Purple, 3, 0.04f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.2f);
            Banderitas.Create("Bunting", root.transform, Vector3.up * 4.8f - Vector3.right * span, Vector3.up * 4.8f + Vector3.right * span, 0.7f, 0.5f, 0);
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(span * 2f, 7f, 2.5f);
            trigger.center = Vector3.up * 2.5f;
            var respawn = new GameObject("Respawn").transform;
            respawn.SetParent(root.transform, false);
            respawn.localPosition = Vector3.forward * 3f + Vector3.up * 0.4f;
            Vector3 ahead = path.Sample(distance + 3f, out Vector3 aheadForward);
            respawn.position = ahead + Vector3.up * 0.4f;
            respawn.rotation = Quaternion.LookRotation(Flat(aheadForward));
            var checkpoint = root.AddComponent<Checkpoint>();
            checkpoint.index = index;
            checkpoint.respawnPoint = respawn;
            checkpoint.glowRenderers = glow.ToArray();
            return checkpoint;
        }

        static GameObject ObstacleHolder(Transform parent, string name, Vector3 position, GameObject visual, float shrink)
        {
            var holder = new GameObject("Obstacle_" + name);
            holder.transform.SetParent(parent, false);
            holder.transform.position = position;
            visual.transform.SetParent(holder.transform, true);
            foreach (var c in visual.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var bounds = RendererBounds(visual);
            var trigger = holder.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            Vector3 local = holder.transform.InverseTransformPoint(bounds.center);
            trigger.center = new Vector3(local.x, Mathf.Max(local.y, 0.6f), local.z);
            trigger.size = new Vector3(Mathf.Max(bounds.size.x * shrink, 1.1f), Mathf.Max(bounds.size.y, 1.2f) + 0.6f, Mathf.Max(bounds.size.z * shrink, 1.1f));
            var obstacle = holder.AddComponent<FiestaObstacle>();
            obstacle.wobbleTarget = visual.transform;
            return holder;
        }

        static GameObject PlaceOnSurface(ModelSpec spec, Vector3 position, float yaw, Transform parent)
        {
            if (Physics.Raycast(position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 80f, 1 << LayerTrack | 1 << LayerGround, QueryTriggerInteraction.Ignore)) position = hit.point;
            return Place(spec, position, yaw, parent);
        }

        static void BuildLevel1Obstacles(Transform parent, TrackPath path, float halfWidth, float startDistance, float span, List<Occupied> occupied, System.Random random)
        {
            var root = new GameObject("Obstacles").transform;
            root.SetParent(parent, false);
            var rock = new ModelSpec(Level1Assets.Rocks, 1.0f, 1f, "M_Rocks");
            var rooster = new ModelSpec(Level1Assets.Rooster, 0.95f, 1f, "M_Rooster");
            var chicken = new ModelSpec(Level1Assets.Ps1Chicken, 0.75f, 1f, "M_Chicken");
            var carabao = new ModelSpec(Level1Assets.Carabao, 1.7f, 1f);
            string[] plan = { "rock", "chicken", "carabao", "rock", "rooster", "rock", "carabao", "chicken", "rooster" };
            for (int i = 0; i < plan.Length; i++)
            {
                float d = startDistance + 26f + (span - 30f) * (i + 0.2f) / plan.Length;
                for (int attempt = 0; attempt < 8 && IsNear(path, d, occupied, 5f); attempt++) d += 2.5f;
                Vector3 p = path.Sample(d, out Vector3 forward);
                Vector3 right = path.Right(forward);
                float side = i % 2 == 0 ? 1f : -1f;
                GameObject holder = null;
                switch (plan[i])
                {
                    case "rock":
                    {
                        Vector3 position = p + right * side * Mathf.Lerp(halfWidth * 0.2f, halfWidth * 0.55f, (float)random.NextDouble());
                        var visual = PlaceOnSurface(rock, position, (float)random.NextDouble() * 360f, root);
                        if (visual) holder = ObstacleHolder(root, "Rock", position, visual, 0.7f);
                        break;
                    }
                    case "chicken":
                    case "rooster":
                    {
                        var spec = plan[i] == "rooster" ? rooster : chicken;
                        Vector3 a = p + right * (halfWidth + 1.8f);
                        Vector3 b = p - right * (halfWidth + 1.8f);
                        Vector3 position = Vector3.Lerp(a, b, (float)random.NextDouble());
                        var visual = PlaceOnSurface(spec, position, 0f, root);
                        if (!visual) break;
                        holder = ObstacleHolder(root, plan[i] == "rooster" ? "Rooster" : "Chicken", visual.transform.position, visual, 1f);
                        var walker = holder.AddComponent<WanderingAnimal>();
                        walker.pointA = a;
                        walker.pointB = b;
                        walker.speed = plan[i] == "rooster" ? 1.6f : 1.3f;
                        walker.visual = visual.transform;
                        walker.hopHeight = 0.07f;
                        walker.pauseMin = 1.2f;
                        walker.pauseMax = 3.5f;
                        break;
                    }
                    case "carabao":
                    {
                        Vector3 position = p + right * side * (halfWidth - 0.9f);
                        var visual = PlaceOnSurface(carabao, position, 0f, root);
                        if (!visual) break;
                        foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
                            if (child != visual.transform && child.name != "Cube" && child.GetComponent<Renderer>()) child.gameObject.SetActive(false);
                        var bounds = RendererBounds(visual);
                        visual.transform.position += new Vector3(position.x - bounds.center.x, 0f, position.z - bounds.center.z);
                        holder = ObstacleHolder(root, "Carabao", visual.transform.position, visual, 0.6f);
                        var walker = holder.AddComponent<WanderingAnimal>();
                        walker.pointA = position - Flat(forward) * 3f;
                        walker.pointB = position + Flat(forward) * 3f;
                        walker.speed = 0.45f;
                        walker.visual = visual.transform;
                        walker.hopHeight = 0.015f;
                        walker.hopRate = 4f;
                        walker.pauseMin = 3f;
                        walker.pauseMax = 7f;
                        walker.turnSpeed = 45f;
                        break;
                    }
                }
                if (holder) occupied.Add(new Occupied { position = holder.transform.position, radius = 3.5f });
            }
        }

        static bool OpenGround(Vector3 candidate, float radius, out Vector3 ground)
        {
            ground = candidate;
            if (!Physics.Raycast(candidate + Vector3.up * 200f, Vector3.down, out RaycastHit hit, 400f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider.gameObject.layer != LayerGround) return false;
            if (hit.normal.y < 0.8f) return false;
            ground = hit.point;
            for (int i = 0; i < 8; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * radius;
                if (!Physics.Raycast(candidate + offset + Vector3.up * 200f, Vector3.down, out RaycastHit h, 400f, ~0, QueryTriggerInteraction.Ignore)) return false;
                if (h.collider.gameObject.layer != LayerGround) return false;
                if (Mathf.Abs(h.point.y - ground.y) > radius * 0.5f) return false;
            }
            return true;
        }

        static void PlaceBarrio(Transform parent, TrackPath path, float halfWidth, List<Occupied> occupied, System.Random random)
        {
            var bahayKubo = new ModelSpec(Level1Assets.BahayKubo, 5.2f, 3f);
            var nipa = new ModelSpec(Level1Assets.NipaHut, 6.2f, 2f, "M_NipaHut");
            var farm = new ModelSpec(Level1Assets.Farm, 12f, 1f);
            var plan = new List<(ModelSpec spec, float radius, int count)>
            {
                (farm, 13f, 1),
                (bahayKubo, 4f, 6),
                (nipa, 4f, 4),
                (null, 6.5f, 7)
            };
            var placed = new List<Occupied>();
            foreach (var entry in plan)
            {
                int made = 0;
                for (int attempt = 0; attempt < 2500 && made < entry.count; attempt++)
                {
                    float d = (float)random.NextDouble() * path.Length;
                    Vector3 p = path.Sample(d, out Vector3 forward);
                    Vector3 right = path.Right(forward);
                    float side = random.NextDouble() > 0.5 ? 1f : -1f;
                    float near = halfWidth + 3.5f + entry.radius;
                    float lateral = near + (float)random.NextDouble() * (entry.spec == farm ? 55f : 30f);
                    Vector3 candidate = p + right * side * lateral;
                    path.ClosestDistance(candidate, out Vector3 closest);
                    Vector3 delta = candidate - closest;
                    delta.y = 0f;
                    if (delta.magnitude < near) continue;
                    bool blocked = false;
                    foreach (var o in placed) if ((o.position - candidate).sqrMagnitude < (o.radius + entry.radius) * (o.radius + entry.radius)) { blocked = true; break; }
                    if (!blocked) foreach (var o in occupied) if ((new Vector3(o.position.x, 0f, o.position.z) - new Vector3(candidate.x, 0f, candidate.z)).sqrMagnitude < (o.radius + entry.radius) * (o.radius + entry.radius)) { blocked = true; break; }
                    if (blocked) continue;
                    if (!OpenGround(candidate, entry.radius, out Vector3 ground)) continue;
                    float yaw = Quaternion.LookRotation(Flat(closest - candidate)).eulerAngles.y;
                    GameObject go;
                    if (entry.spec == null) go = RicePaddy(parent, ground, yaw, random);
                    else
                    {
                        go = Place(entry.spec, ground - Vector3.up * 0.05f, entry.spec == FlowerBush || entry.spec == PalmTree ? (float)random.NextDouble() * 360f : yaw, parent, 0.9f + (float)random.NextDouble() * 0.2f);
                        if (!go) continue;
                        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                        if (entry.spec == PalmTree) go.AddComponent<Sway>().angle = 1f;
                        else SetStatic(go);
                    }
                    placed.Add(new Occupied { position = candidate, radius = entry.radius });
                    made++;
                }
            }
        }

        static GameObject RicePaddy(Transform parent, Vector3 ground, float yaw, System.Random random)
        {
            var root = new GameObject("RicePaddy");
            root.transform.SetParent(parent, false);
            root.transform.position = ground + Vector3.up * 0.02f;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float width = 11f;
            float depth = 8f;
            var water = MeshFactory.CreateMeshObject("PaddyWater", MeshFactory.RoundedSlab(width, depth, 0.05f, 0.4f, 2), Level1Assets.Get("Road_Ground_Dirt"), root.transform, false);
            water.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            water.GetComponent<MeshRenderer>().receiveShadows = true;
            var bund = MeshFactory.CreateMeshObject("PaddyBund", MeshFactory.RoundedSlab(width + 0.8f, depth + 0.8f, 0.04f, 0.6f, 2), Level1Assets.Get("Road_Mud_Pile"), root.transform, false);
            bund.transform.localPosition = Vector3.down * 0.01f;
            bund.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (float x = -width * 0.5f + 0.5f; x < width * 0.5f - 0.3f; x += 0.7f)
            {
                for (float z = -depth * 0.5f + 0.5f; z < depth * 0.5f - 0.3f; z += 0.55f)
                {
                    float h = 0.55f + (float)random.NextDouble() * 0.25f;
                    float w = 0.45f;
                    Vector3 c = new Vector3(x + ((float)random.NextDouble() - 0.5f) * 0.12f, 0f, z);
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 axis = Quaternion.Euler(0f, k * 90f + 45f, 0f) * Vector3.right * w * 0.5f;
                        int i0 = vertices.Count;
                        vertices.Add(c - axis);
                        vertices.Add(c + axis);
                        vertices.Add(c + axis + Vector3.up * h);
                        vertices.Add(c - axis + Vector3.up * h);
                        Vector3 n = Vector3.Cross(axis, Vector3.up).normalized;
                        for (int q = 0; q < 4; q++) normals.Add((n * 0.3f + Vector3.up).normalized);
                        uvs.Add(new Vector2(0f, 0f));
                        uvs.Add(new Vector2(1f, 0f));
                        uvs.Add(new Vector2(1f, 1f));
                        uvs.Add(new Vector2(0f, 1f));
                        triangles.Add(i0); triangles.Add(i0 + 2); triangles.Add(i0 + 1);
                        triangles.Add(i0); triangles.Add(i0 + 3); triangles.Add(i0 + 2);
                    }
                }
            }
            var mesh = new Mesh { name = "RiceSeedlings" };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var rice = MeshFactory.CreateMeshObject("RiceSeedlings", mesh, Level1Assets.Get("Road_Grass_Vegetation_Green"), root.transform, false);
            rice.GetComponent<MeshRenderer>().receiveShadows = true;
            SetStatic(root);
            return root;
        }

        static void ConvertToVespa(ArcadeKart kart)
        {
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.VespaRigPrefab);
            if (!rigAsset)
            {
                Debug.LogWarning("Halo-Halo Rush: VespaKartRig prefab missing, keeping the classic kart.");
                return;
            }
            var visual = kart.transform.Find("KartVisual");
            if (visual) visual.gameObject.SetActive(false);
            var wheels = kart.transform.Find("Wheels");
            if (wheels)
                foreach (var r in wheels.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var behaviour in kart.GetComponents<MonoBehaviour>())
            {
                string typeName = behaviour.GetType().Name;
                if (typeName == "KartPlayerAnimator") behaviour.enabled = false;
            }
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset, kart.transform);
            rig.name = "VespaKart";
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.identity;
            var vespa = rig.GetComponent<VespaKartVisual>();
            vespa.kart = kart;
            var driver = rig.GetComponentInChildren<SeatedDriver>();
            if (driver) driver.kart = kart;
            var hop = kart.GetComponent<KartHop>();
            if (hop) hop.visual = rig.transform.Find("LeanPivot");
            var capsule = kart.transform.Find("KartBouncingCapsule");
            if (capsule)
            {
                var c = capsule.GetComponent<CapsuleCollider>();
                if (c) c.height = 2.4f;
                capsule.localPosition = new Vector3(0f, 0.52f, -0.25f);
            }
        }
    }
}
