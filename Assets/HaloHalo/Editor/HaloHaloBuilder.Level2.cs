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
        const string L2Road = "Plane.048";
        const string L2Sand = "Plane.061";
        const string L2Water = "Plane.069";
        const int LayerInvisibleWall = 2;
        static readonly Vector3 L2ShortcutEntry = new Vector3(245f, 0f, -288f);
        static readonly Vector3 L2ShortcutExit = new Vector3(239f, 0f, -232f);
        const float L2SeaLevel = -2.45f;

        class ShortcutInfo
        {
            public float entry;
            public float exit;
            public List<Vector3> centers = new List<Vector3>();
            public List<Vector3> shore = new List<Vector3>();
            public List<Vector3> towardRoad = new List<Vector3>();
            public int seaSide;
        }

        [MenuItem("Halo-Halo Rush/Rebuild Level 2 (Baybayin)", priority = 24)]
        public static void RebuildLevel2()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                BuildLevel2All(LevelCatalog.Get(2));
                ConfigureBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void BuildLevel2All(LevelInfo level)
        {
            Progress("Preparing Level 2 assets", 0.2f);
            Level2Assets.PrepareAll();
            ApplyNataModel();
            EnsurePesoFont();
            EnsureCoinPrefabs(false);
            WriteMessages();
            BuildLevel2Scene(level);
        }

        static void ApplyNataModel()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(ResourcesDir + "/HaloHaloAssets.asset");
            var jelly = AssetDatabase.LoadAssetAtPath<GameObject>(Level2Assets.NataJellyPrefab);
            if (!assets || !jelly) return;
            assets.ingredientModels[(int)Ingredient.NataDeCoco] = jelly;
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
        }

        static float GroundHeight(Vector3 p)
        {
            float best = -10f;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, 120f, p.z), Vector3.down, 300f, 1 << LayerGround | 1 << LayerTrack, QueryTriggerInteraction.Ignore))
                best = Mathf.Max(best, h.point.y);
            return best;
        }

        static int SeaSide(TrackPath path, float d)
        {
            Vector3 p = path.Sample(d, out Vector3 forward);
            Vector3 right = path.Right(forward);
            float a = float.MaxValue;
            float b = float.MaxValue;
            for (float o = 4f; o <= 40f; o += 1f)
            {
                if (a == float.MaxValue && GroundHeight(p + right * o) < -1f) a = o;
                if (b == float.MaxValue && GroundHeight(p - right * o) < -1f) b = o;
            }
            if (a == float.MaxValue && b == float.MaxValue) return 0;
            return a <= b ? 1 : -1;
        }

        static float ShoreDistance(TrackPath path, float d, int side)
        {
            Vector3 p = path.Sample(d, out Vector3 forward);
            Vector3 right = path.Right(forward) * side;
            for (float o = 3f; o <= 40f; o += 0.5f)
                if (GroundHeight(p + right * o) < -0.35f) return o;
            return 40f;
        }

        public static void BuildLevel2Scene(LevelInfo level)
        {
            Progress("Building Level 2: Baybayin", 0.5f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var random = new System.Random(2026);
            var world = new GameObject("World").transform;
            var scenery = new GameObject("BeachScenery").transform;
            scenery.SetParent(world, false);
            var gameplay = new GameObject("Gameplay").transform;

            var mapAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level2Assets.MapModel);
            if (!mapAsset)
            {
                Debug.LogError("Halo-Halo Rush: Level 2 map missing at " + Level2Assets.MapModel);
                return;
            }
            var map = (GameObject)PrefabUtility.InstantiatePrefab(mapAsset, world);
            map.name = "BeachRaceMap";
            MeshCollider road = null;
            MeshCollider sand = null;
            var temporary = new List<Collider>();
            var palette = Level2Assets.Get("L2_MapPalette");
            var sandPalette = Level2Assets.Get("L2_MapPaletteSand");
            var roadPalette = Level2Assets.Get("L2_MapPaletteRoad");
            foreach (var renderer in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter ? filter.sharedMesh : null;
                string n = renderer.name;
                string material = renderer.sharedMaterial ? renderer.sharedMaterial.name : "";
                if (!mesh || mesh.vertexCount == 0 || n.StartsWith("BezierCurve") || n == L2Water || material.Contains("Water"))
                {
                    renderer.gameObject.SetActive(false);
                    continue;
                }
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = n == L2Sand ? sandPalette : n == L2Road ? roadPalette : palette;
                renderer.sharedMaterials = shared;
                var b = renderer.bounds;
                bool flat = b.size.y < 0.6f;
                renderer.shadowCastingMode = flat || n == L2Sand ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.receiveShadows = true;
                if (n == L2Road)
                {
                    renderer.gameObject.layer = LayerTrack;
                    road = renderer.gameObject.AddComponent<MeshCollider>();
                    road.sharedMesh = mesh;
                }
                else if (n == L2Sand)
                {
                    renderer.gameObject.layer = LayerGround;
                    sand = renderer.gameObject.AddComponent<MeshCollider>();
                    sand.sharedMesh = mesh;
                }
                else
                {
                    var temp = renderer.gameObject.AddComponent<MeshCollider>();
                    temp.sharedMesh = mesh;
                    temporary.Add(temp);
                }
            }
            SetStatic(map);
            Physics.SyncTransforms();
            if (!road || !sand)
            {
                Debug.LogError("Halo-Halo Rush: Level 2 map has no road or sand surface.");
                return;
            }
            var mapBounds = sand.bounds;

            var traced = TraceOpenRoad(road, out float halfWidth);
            if (traced[0].x > traced[traced.Count - 1].x) traced.Reverse();
            var outGo = new GameObject("OutboundPath");
            var outPath = outGo.AddComponent<TrackPath>();
            outPath.points = traced;
            outPath.closed = false;
            outPath.roadHalfWidth = halfWidth;
            outPath.Rebuild();
            float turnDistance = outPath.Length - 5f;

            var pathGo = new GameObject("TrackPath");
            pathGo.transform.SetParent(gameplay, false);
            var path = pathGo.AddComponent<TrackPath>();
            var fullPoints = new List<Vector3>();
            for (float d = 0f; d < turnDistance; d += 1.5f) fullPoints.Add(outPath.Sample(d, out _));
            fullPoints.Add(outPath.Sample(turnDistance, out _));
            for (int i = fullPoints.Count - 2; i >= 0; i--) fullPoints.Add(fullPoints[i]);
            path.points = fullPoints;
            path.closed = false;
            path.roadHalfWidth = halfWidth;
            path.Rebuild();
            Debug.Log("Halo-Halo Rush Level 2 road: outbound " + turnDistance.ToString("F0") + " m, full route " + path.Length.ToString("F0") + " m, half width " + halfWidth.ToString("F2") + " m");

            SetupLevel2Environment(scene, level, world, mapBounds, random);

            var shortcut = TraceShortcut(outPath, halfWidth);
            var occupied = new List<Occupied>();
            float spawnDistance = 10f;
            float startDistance = 20f;
            // Out-and-back route: the finish stands on the way home, after the last checkpoint (see FinishLineSetup).
            float finishDistance = FinishLineSetup.Level2FinishDistance;

            var start = new GameObject("StartPoint").transform;
            start.SetParent(gameplay, false);
            Vector3 spawn = outPath.Sample(spawnDistance, out Vector3 spawnForward);
            start.position = spawn + Vector3.up * 0.4f;
            start.rotation = Quaternion.LookRotation(Flat(spawnForward));
            CreateStartBanner(gameplay, outPath, startDistance, halfWidth);
            FinishLineSetup.PlaceLevel2(gameplay, outPath, halfWidth);
            occupied.Add(new Occupied { position = outPath.Sample(startDistance, out _), radius = 12f });
            occupied.Add(new Occupied { position = outPath.Sample(finishDistance, out _), radius = 12f });

            BuildLevel2Walls(gameplay, outPath, halfWidth, turnDistance, shortcut, mapBounds);

            var checkpoints = new List<Checkpoint>();
            float[] outboundFractions = { 0.3f, 0.72f };
            foreach (var f in outboundFractions)
            {
                float d = AvoidShortcut(turnDistance * f, shortcut);
                var cp = CreateBambooCheckpoint(gameplay, outPath, d, halfWidth, checkpoints.Count);
                cp.directional = true;
                checkpoints.Add(cp);
                occupied.Add(new Occupied { position = outPath.Sample(d, out _), radius = 9f });
            }

            var returnWave = new GameObject("ReturnWave");
            returnWave.transform.SetParent(gameplay, false);
            var turnaround = CreateTurnaround(gameplay, outPath, turnDistance, halfWidth, checkpoints.Count, returnWave);
            checkpoints.Add(turnaround);
            occupied.Add(new Occupied { position = outPath.Sample(turnDistance - 6f, out _), radius = 12f });

            float[] returnFractions = { 0.6f, 0.2f };
            foreach (var f in returnFractions)
            {
                float d = AvoidShortcut(turnDistance * f, shortcut);
                float fullDistance = turnDistance + (turnDistance - d);
                var cp = CreateBambooCheckpoint(gameplay, path, fullDistance, halfWidth, checkpoints.Count);
                cp.directional = true;
                cp.name = "ReturnCheckpoint_" + (checkpoints.Count + 1);
                checkpoints.Add(cp);
                occupied.Add(new Occupied { position = outPath.Sample(d, out _), radius = 9f });
            }

            Transform npcRoot = null;
            int stallSide = SeaSide(outPath, 26f);
            if (stallSide == 0) stallSide = 1;
            BuildNenaStall(scenery, npcRoot, outPath, 26f, halfWidth, stallSide);
            occupied.Add(new Occupied { position = outPath.Sample(26f, out _), radius = 10f });
            float titoDistance = Mathf.Max(45f, shortcut.entry - 14f);
            BuildTitoDock(scenery, npcRoot, outPath, titoDistance, halfWidth, shortcut.seaSide != 0 ? shortcut.seaSide : SeaSide(outPath, titoDistance));
            occupied.Add(new Occupied { position = outPath.Sample(titoDistance, out _), radius = 8f });

            var pickups = new GameObject("NataDeCoco").transform;
            pickups.SetParent(gameplay, false);
            var coins = new GameObject("Coins").transform;
            coins.SetParent(gameplay, false);
            PlaceLevel2Collectibles(level, outPath, halfWidth, turnDistance, shortcut, pickups, coins, returnWave.transform, occupied);
            BuildLevel2Obstacles(gameplay, outPath, halfWidth, turnDistance, shortcut, occupied, random);
            var messages = new GameObject("MessageTriggers").transform;
            messages.SetParent(gameplay, false);
            PlaceMessageTrigger(messages, outPath, 36f, halfWidth, null, "Sundan ang daan papunta sa lagusan →");
            string shortcutSide = shortcut.seaSide > 0 ? "kanan" : "kaliwa";
            PlaceMessageTrigger(messages, outPath, Mathf.Max(40f, shortcut.entry - 22f), halfWidth, "Msg_L2_Hint", "Shortcut sa " + shortcutSide + "! Ingat sa bangka at lambat.");
            PlaceMessageTrigger(messages, outPath, turnDistance * 0.62f, halfWidth, null, "Ingat! Lambat at niyog sa unahan!");
            PlaceMessageTrigger(messages, outPath, turnDistance - 30f, halfWidth, null, "Lagusan sa unahan! Babalik ka pagkatapos.");
            PlaceMessageTrigger(messages, outPath, 70f, halfWidth, null, "Malapit na ang finish! Bilisan!", true);
            PlaceBeachDecor(scenery, outPath, halfWidth, turnDistance, mapBounds, occupied, random);
            foreach (var c in temporary) if (c) Object.DestroyImmediate(c);
            returnWave.SetActive(false);
            Object.DestroyImmediate(outGo);

            var kart = CreatePlayerKart(gameplay, start, level);
            var effects = kart.GetComponent<KartEffects>();
            if (effects)
            {
                effects.dirtLayers = 1 << LayerGround;
                effects.dustColor = new Color(0.94f, 0.85f, 0.66f);
            }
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
            managerGo.AddComponent<BeachAmbience>();
            managerGo.AddComponent<KillZone>().minimumHeight = -9f;

            var ambient = new GameObject("AmbientParticles").AddComponent<AmbientFollower>();
            ambient.leaves = false;
            ambient.pollen = true;
            ambient.pollenTint = new Color(1f, 0.93f, 0.8f);

            BakeReflections(level.SceneName, mapBounds.center, new Vector3(mapBounds.size.x, 80f, mapBounds.size.z));
            PersistMeshes(level.SceneName);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + level.SceneName + ".unity");
        }

        static void SetupLevel2Environment(UnityEngine.SceneManagement.Scene scene, LevelInfo level, Transform world, Bounds mapBounds, System.Random random)
        {
            if (!M("M_Sky_L2")) SaveMaterial("M_Sky_L2", new Material(Shader.Find("HaloHalo/FiestaSkybox")));
            SetupEnvironment(scene, level.SkyTop, level.SkyHorizon, level.SunColor, level.SunEuler, level.FogColor, "M_Sky_L2", 70f, 430f);
            var skyMaterial = M("M_Sky_L2");
            ConfigureSky(skyMaterial, level.SkyTop, level.SkyHorizon, level.SunColor, level.SunEuler, 0.3f);
            if (skyMaterial.HasProperty("_CloudShade")) skyMaterial.SetColor("_CloudShade", new Color(1f, 0.82f, 0.7f));
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.82f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(1.0f, 0.84f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.5f, 0.38f);
            RenderSettings.sun.intensity = 1.75f;
            RenderSettings.sun.shadowStrength = 0.6f;
            RenderSettings.sun.shadowNormalBias = 0.5f;
            var seaGo = new GameObject("AnimatedSea");
            seaGo.transform.SetParent(world, false);
            seaGo.transform.position = new Vector3(mapBounds.center.x, L2SeaLevel, mapBounds.center.z);
            seaGo.AddComponent<MeshFilter>();
            var seaRenderer = seaGo.AddComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = Level2Assets.Get("L2_Sea");
            seaRenderer.shadowCastingMode = ShadowCastingMode.Off;
            seaRenderer.receiveShadows = true;
            var waves = seaGo.AddComponent<SeaWaves>();
            waves.size = 1400f;
            waves.amplitude = 0.2f;
            seaGo.GetComponent<MeshFilter>().sharedMesh = SeaWaves.BuildGrid(waves.size, 40);
        }

        static float AvoidShortcut(float d, ShortcutInfo shortcut)
        {
            if (shortcut == null || shortcut.centers.Count == 0) return d;
            if (d > shortcut.entry - 8f && d < shortcut.exit + 8f) return d < (shortcut.entry + shortcut.exit) * 0.5f ? shortcut.entry - 10f : shortcut.exit + 10f;
            return d;
        }

        static ShortcutInfo TraceShortcut(TrackPath path, float halfWidth)
        {
            var info = new ShortcutInfo();
            info.entry = path.ClosestDistance(L2ShortcutEntry, out Vector3 a);
            info.exit = path.ClosestDistance(L2ShortcutExit, out Vector3 b);
            if (info.exit < info.entry)
            {
                float t = info.entry;
                info.entry = info.exit;
                info.exit = t;
                var tv = a;
                a = b;
                b = tv;
            }
            info.seaSide = SeaSide(path, (info.entry + info.exit) * 0.5f);
            var raw = new List<Vector3>();
            for (int i = 0; i <= 20; i++)
            {
                float t = i / 20f;
                Vector3 q = Vector3.Lerp(a, b, t);
                path.ClosestDistance(q, out Vector3 c);
                Vector3 toRoad = c - q;
                toRoad.y = 0f;
                Vector3 dir = toRoad.sqrMagnitude > 0.01f ? toRoad.normalized : Vector3.zero;
                if (dir == Vector3.zero)
                {
                    float d = path.ClosestDistance(q, out _);
                    path.Sample(d, out Vector3 f);
                    dir = -path.Right(f) * info.seaSide;
                }
                Vector3 water = q;
                if (GroundHeight(q) < -0.35f)
                {
                    for (int s = 0; s < 80 && GroundHeight(water) < -0.35f; s++) water += dir * 0.5f;
                }
                else
                {
                    for (int s = 0; s < 40 && GroundHeight(water - dir * 0.5f) >= -0.35f; s++) water -= dir * 0.5f;
                }
                Vector3 center = Vector3.Distance(Flat2(water), Flat2(q)) > 3.5f && GroundHeight(q) >= -0.35f ? q : water + dir * 3.5f;
                center.y = Mathf.Max(GroundHeight(center), 0f);
                raw.Add(center);
                info.shore.Add(new Vector3(water.x, 0f, water.z) - dir * 0.3f);
                info.towardRoad.Add(dir);
            }
            for (int i = 0; i < raw.Count; i++)
            {
                Vector3 sum = Vector3.zero;
                int n = 0;
                for (int k = -2; k <= 2; k++)
                {
                    int j = Mathf.Clamp(i + k, 0, raw.Count - 1);
                    sum += raw[j];
                    n++;
                }
                Vector3 avg = sum / n;
                avg.y = Mathf.Max(GroundHeight(avg), 0f);
                info.centers.Add(i == 0 || i == raw.Count - 1 ? raw[i] : avg);
            }
            float length = 0f;
            for (int i = 1; i < info.centers.Count; i++) length += Vector3.Distance(info.centers[i - 1], info.centers[i]);
            Debug.Log("Halo-Halo Rush Level 2 shortcut: road " + (info.exit - info.entry).ToString("F0") + " m, shortcut " + length.ToString("F0") + " m, sea side " + info.seaSide);
            return info;
        }

        static Vector3 Flat2(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static Vector3 ShortcutSample(ShortcutInfo s, float t, out Vector3 forward)
        {
            float f = Mathf.Clamp01(t) * (s.centers.Count - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), s.centers.Count - 2);
            float k = f - i;
            forward = Flat(s.centers[i + 1] - s.centers[i]);
            return Vector3.Lerp(s.centers[i], s.centers[i + 1], k);
        }

        static void WallSegment(Transform parent, Vector3 a, Vector3 b, float height, string name = "Wall")
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.01f) return;
            var wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.layer = LayerInvisibleWall;
            float baseY = Mathf.Min(a.y, b.y);
            wall.transform.position = new Vector3((a.x + b.x) * 0.5f, baseY + height * 0.5f - 1f, (a.z + b.z) * 0.5f);
            wall.transform.rotation = Quaternion.LookRotation(delta);
            wall.AddComponent<BoxCollider>().size = new Vector3(0.6f, height, delta.magnitude + 0.4f);
        }

        static void BuildLevel2Walls(Transform parent, TrackPath path, float halfWidth, float turnDistance, ShortcutInfo shortcut, Bounds mapBounds)
        {
            var root = new GameObject("InvisibleWalls").transform;
            root.SetParent(parent, false);
            float step = 2.5f;
            float offset = halfWidth + 0.6f;
            float openFrom = shortcut.entry + 3f;
            float openTo = shortcut.exit - 3f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (float d = 0f; d < turnDistance + 8f; d += step)
                {
                    float e = Mathf.Min(d + step, turnDistance + 8f);
                    if (side == shortcut.seaSide && e > openFrom && d < openTo) continue;
                    Vector3 a = path.Sample(d, out Vector3 fa) + path.Right(fa) * side * offset;
                    Vector3 b = path.Sample(e, out Vector3 fb) + path.Right(fb) * side * offset;
                    WallSegment(root, a, b, 5f);
                }
            }
            Vector3 startPoint = path.Sample(0.5f, out Vector3 startForward);
            var cap = new GameObject("StartCap");
            cap.transform.SetParent(root, false);
            cap.layer = LayerInvisibleWall;
            cap.transform.position = startPoint + Vector3.up * 1.5f;
            cap.transform.rotation = Quaternion.LookRotation(Flat(startForward));
            cap.AddComponent<BoxCollider>().size = new Vector3(halfWidth * 2f + 3f, 5f, 0.8f);
            Vector3 endPoint = path.Sample(turnDistance + 8f, out Vector3 endForward);
            var endCap = new GameObject("TunnelBackstop");
            endCap.transform.SetParent(root, false);
            endCap.layer = LayerInvisibleWall;
            endCap.transform.position = endPoint + Vector3.up * 1.5f;
            endCap.transform.rotation = Quaternion.LookRotation(Flat(endForward));
            endCap.AddComponent<BoxCollider>().size = new Vector3(halfWidth * 2f + 3f, 5f, 0.8f);

            var shoreLine = new List<Vector3>();
            Vector3 entryWall = path.Sample(openFrom, out Vector3 ef) + path.Right(ef) * shortcut.seaSide * offset;
            Vector3 exitWall = path.Sample(openTo, out Vector3 xf) + path.Right(xf) * shortcut.seaSide * offset;
            shoreLine.Add(entryWall);
            for (int i = 0; i < shortcut.shore.Count; i++)
            {
                Vector3 s = shortcut.shore[i];
                path.ClosestDistance(s, out Vector3 c);
                if (Vector3.Distance(Flat2(s), Flat2(c)) > offset + 0.5f) shoreLine.Add(s);
            }
            shoreLine.Add(exitWall);
            for (int i = 1; i < shoreLine.Count; i++) WallSegment(root, shoreLine[i - 1], shoreLine[i], 5f, "ShoreWall");

            float pad = 2f;
            Vector3 min = mapBounds.min;
            Vector3 max = mapBounds.max;
            WallSegment(root, new Vector3(min.x + pad, 0f, min.z + pad), new Vector3(max.x - pad, 0f, min.z + pad), 12f, "MapEdge");
            WallSegment(root, new Vector3(max.x - pad, 0f, min.z + pad), new Vector3(max.x - pad, 0f, max.z - pad), 12f, "MapEdge");
            WallSegment(root, new Vector3(max.x - pad, 0f, max.z - pad), new Vector3(min.x + pad, 0f, max.z - pad), 12f, "MapEdge");
            WallSegment(root, new Vector3(min.x + pad, 0f, max.z - pad), new Vector3(min.x + pad, 0f, min.z + pad), 12f, "MapEdge");
        }

        static Checkpoint CreateTurnaround(Transform parent, TrackPath path, float distance, float halfWidth, int index, GameObject returnWave)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            var root = new GameObject("TurnaroundTunnel");
            root.transform.SetParent(parent, false);
            root.transform.position = p;
            root.transform.rotation = Quaternion.LookRotation(Flat(forward));
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(halfWidth * 2f + 2f, 6f, 3f);
            box.center = Vector3.up * 2f;
            var exit = new GameObject("TurnExit").transform;
            exit.SetParent(root.transform, false);
            Vector3 back = path.Sample(distance - 12f, out Vector3 backForward);
            exit.position = back + Vector3.up * 0.4f;
            exit.rotation = Quaternion.LookRotation(-Flat(backForward));
            var tunnel = root.AddComponent<TurnaroundTunnel>();
            tunnel.exitPoint = exit;
            tunnel.activateOnTurn = new[] { returnWave };
            var checkpoint = root.AddComponent<Checkpoint>();
            checkpoint.index = index;
            checkpoint.respawnPoint = exit;

            Vector3 signPos = path.Sample(distance - 9f, out Vector3 signForward);
            Vector3 right = path.Right(signForward);
            var sign = new GameObject("TurnBackSign").transform;
            sign.SetParent(parent, false);
            float span = halfWidth + 1.3f;
            BambooPole(sign, signPos - right * span - Vector3.up * 0.3f, 6f);
            BambooPole(sign, signPos + right * span - Vector3.up * 0.3f, 6f);
            var banner = new GameObject("Banner").transform;
            banner.SetParent(sign, false);
            banner.position = signPos + Vector3.up * 5f;
            banner.rotation = Quaternion.LookRotation(Flat(signForward));
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(span * 2f, 1.1f, 0.25f, 0.35f), Level2Assets.Get("L2_Sign"), banner, true);
            var label = Text3D.Create("Label", banner, "LAGUSAN: BALIK NA!", 6.5f, Color.white, FiestaPalette.Purple, 3, 0.04f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.2f);
            var labelBack = Text3D.Create("LabelBack", banner, "BALIK KAY TITA NENA!", 6f, FiestaPalette.Yellow, FiestaPalette.Purple, 3, 0.04f, true);
            labelBack.transform.localPosition = new Vector3(0f, 0.02f, 0.2f);
            labelBack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Banderitas.Create("TurnBunting", sign, signPos + Vector3.up * 4.4f - right * span, signPos + Vector3.up * 4.4f + right * span, 0.7f, 0.5f, 0);
            return checkpoint;
        }

        static GameObject PlacePrefab(string prefabPath, Vector3 position, float yaw, Transform parent, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!asset) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static Vector3 OnSand(Vector3 p)
        {
            p.y = GroundHeight(p);
            if (p.y < -5f) p.y = 0f;
            return p;
        }

        static void BuildNenaStall(Transform scenery, Transform npcRoot, TrackPath path, float distance, float halfWidth, int side)
        {
            Vector3 p = path.Sample(distance, out Vector3 forward);
            Vector3 right = path.Right(forward) * side;
            Vector3 along = Flat(forward);
            Vector3 center = OnSand(p + right * (halfWidth + 5.2f));
            var stall = new GameObject("TitaNenaBeachStall").transform;
            stall.SetParent(scenery, false);
            stall.position = center;
            stall.rotation = Quaternion.LookRotation(-right);

            var counter = MeshFactory.CreateMeshObject("Counter", MeshFactory.RoundedSlab(3.4f, 0.88f, 0.8f, 0.1f, 2), Level2Assets.Get("L2_StallWood"), stall, true);
            counter.transform.localPosition = new Vector3(0f, 0.44f, 0.9f);
            counter.AddComponent<BoxCollider>();
            var top = MeshFactory.CreateMeshObject("CounterTop", MeshFactory.RoundedSlab(3.6f, 0.12f, 1f, 0.05f, 1), Level2Assets.Get("L2_StallCloth"), stall, true);
            top.transform.localPosition = new Vector3(0f, 0.94f, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -1.8f : 1.8f;
                float z = i % 2 == 0 ? 1.45f : -1.0f;
                var pole = BambooPole(stall, stall.TransformPoint(new Vector3(x, 0f, z)), z > 0f ? 2.7f : 3.1f);
                Object.DestroyImmediate(pole.GetComponent<Collider>());
            }
            for (int i = 0; i < 5; i++)
            {
                var stripe = MeshFactory.CreateMeshObject("Awning_" + i, MeshFactory.RoundedSlab(0.8f, 0.06f, 2.9f, 0.02f, 1), Level2Assets.Get(i % 2 == 0 ? "L2_StallCloth" : "L2_StallClothB"), stall, true);
                stripe.transform.localPosition = new Vector3(-1.6f + i * 0.8f, 2.95f, 0.22f);
                stripe.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
            }
            var signRoot = new GameObject("StallSign").transform;
            signRoot.SetParent(stall, false);
            signRoot.localPosition = new Vector3(0f, 3.5f, 1.55f);
            signRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(3.8f, 0.7f, 0.12f, 0.2f, 2), Level2Assets.Get("L2_Sign"), signRoot, true);
            var title = Text3D.Create("Title", signRoot, "HALO-HALO SA DALAMPASIGAN", 4.2f, FiestaPalette.Yellow, FiestaPalette.Purple, 3, 0.015f, true);
            title.transform.localPosition = new Vector3(0f, 0.02f, -0.1f);
            for (int i = 0; i < 3; i++)
            {
                var jar = PlacePrefab(Level2Assets.NataJellyPrefab, stall.TransformPoint(new Vector3(-1.1f + i * 1.1f, 1.0f, 1.0f)), stall.eulerAngles.y + i * 20f, stall, 0.42f);
                if (jar) jar.name = "NataOnCounter_" + i;
            }
            Banderitas.Create("StallBunting", stall, new Vector3(-1.9f, 2.7f, 1.5f), new Vector3(1.9f, 2.7f, 1.5f), 0.4f, 0.4f, 0);
            SetStatic(stall.gameObject);

            var shack = PlacePrefab(Level2Assets.SeaShackPrefab, OnSand(center + along * 5.5f + right * 0.8f), Quaternion.LookRotation(-right).eulerAngles.y, scenery);
            if (shack)
            {
                shack.name = "SeaShack";
                shack.layer = LayerEnvironment;
            }
            var barrelA = PlacePrefab(Level2Assets.BarrelPrefab, OnSand(center - along * 2.8f + right * 0.2f), 20f, scenery);
            var barrelB = PlacePrefab(Level2Assets.BarrelPrefab, OnSand(center - along * 3.4f + right * 1.3f), 75f, scenery, 0.85f);
            var ring = PlacePrefab(Level2Assets.LifeRingPrefab, OnSand(center + along * 2.6f + right * 1.6f), Quaternion.LookRotation(-right).eulerAngles.y, scenery);
            var tree = PlacePrefab(Level2Assets.CoconutTreePrefab, OnSand(center - along * 6f + right * 2.5f), 140f, scenery, 0.95f);
            if (tree) tree.AddComponent<Sway>().angle = 1f;

        }

        static void BuildTitoDock(Transform scenery, Transform npcRoot, TrackPath path, float distance, float halfWidth, int side)
        {
            if (side == 0) side = 1;
            Vector3 p = path.Sample(distance, out Vector3 forward);
            Vector3 right = path.Right(forward) * side;
            Vector3 along = Flat(forward);
            float shore = ShoreDistance(path, distance, side);
            float lateral = Mathf.Clamp(shore - 4f, halfWidth + 3f, halfWidth + 6f);
            Vector3 titoPos = OnSand(p + right * lateral);
            float boatLateral = Mathf.Max(lateral + 3.2f, shore - 2f);
            var bangkaA = PlacePrefab(Level2Assets.BangkaPrefab, OnSand(p + right * boatLateral - along * 4f), Quaternion.LookRotation(along).eulerAngles.y + 90f + 8f, scenery);
            var bangkaB = PlacePrefab(Level2Assets.BangkaPrefab, OnSand(p + right * (boatLateral + 1.5f) + along * 5f), Quaternion.LookRotation(along).eulerAngles.y + 90f - 12f, scenery);
            foreach (var b in new[] { bangkaA, bangkaB }) if (b) b.layer = LayerEnvironment;
            var net = PlacePrefab(Level2Assets.FishingNetPrefab, OnSand(titoPos - along * 2.2f + right * 1.2f), Quaternion.LookRotation(along).eulerAngles.y + 30f, scenery);
            if (net) net.name = "DryingNet";
            PlacePrefab(Level2Assets.BarrelPrefab, OnSand(titoPos + along * 2f + right * 0.8f), 40f, scenery, 0.8f);
        }

        static void AddGlow(Transform parent, Color color)
        {
            var glow = new GameObject("SoftGlow").AddComponent<Light>();
            glow.transform.SetParent(parent, false);
            glow.transform.localPosition = Vector3.up * 1.2f;
            glow.type = LightType.Point;
            glow.range = 3.5f;
            glow.intensity = 2.2f;
            glow.color = color;
            glow.shadows = LightShadows.None;
        }

        static void SpawnNata(LevelInfo level, Vector3 position, Transform parent)
        {
            var pickup = IngredientPickup.Spawn(level.Ingredient, position, parent);
            pickup.spinSpeed = 45f;
            pickup.bobHeight = 0.2f;
            AddGlow(pickup.transform, new Color(0.85f, 0.95f, 1f));
        }

        static void CoinLine(TrackPath path, float distance, float lateral, Transform parent)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = path.Sample(distance + i * 2.2f, out Vector3 f);
                SpawnCoin(p + path.Right(f) * lateral, parent, 1);
            }
        }

        static void PlaceLevel2Collectibles(LevelInfo level, TrackPath path, float halfWidth, float turnDistance, ShortcutInfo shortcut, Transform pickups, Transform coins, Transform returnWave, List<Occupied> occupied)
        {
            float[] outbound = { 0.12f, 0.24f, 0.4f, 0.5f, 0.62f, 0.76f, 0.9f };
            for (int i = 0; i < outbound.Length; i++)
            {
                float d = AvoidShortcut(turnDistance * outbound[i], shortcut);
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 3.5f); attempt++) d += 3f;
                Vector3 p = path.Sample(d, out Vector3 f);
                float lateral = (i % 3 - 1) * halfWidth * 0.45f;
                Vector3 position = p + path.Right(f) * lateral;
                SpawnNata(level, position, pickups);
                occupied.Add(new Occupied { position = position, radius = 3f });
            }
            if (shortcut.centers.Count > 1)
            {
                Vector3 s = ShortcutSample(shortcut, 0.55f, out _);
                SpawnNata(level, s, pickups);
                occupied.Add(new Occupied { position = s, radius = 3f });
            }
            float[] back = { 0.82f, 0.56f, 0.34f, 0.08f };
            var returnNata = new GameObject("ReturnNata").transform;
            returnNata.SetParent(returnWave, false);
            for (int i = 0; i < back.Length; i++)
            {
                float d = AvoidShortcut(turnDistance * back[i], shortcut);
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 3.5f); attempt++) d -= 3f;
                Vector3 p = path.Sample(d, out Vector3 f);
                float lateral = (i % 2 == 0 ? -1f : 1f) * halfWidth * 0.4f;
                Vector3 position = p + path.Right(f) * lateral;
                SpawnNata(level, position, returnNata);
                occupied.Add(new Occupied { position = position, radius = 3f });
            }

            float[] coinOut = { 0.08f, 0.2f, 0.34f, 0.46f, 0.68f, 0.84f };
            for (int i = 0; i < coinOut.Length; i++)
            {
                float d = AvoidShortcut(turnDistance * coinOut[i], shortcut);
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 4f); attempt++) d += 3f;
                CoinLine(path, d, (i % 2 == 0 ? 1f : -1f) * halfWidth * 0.5f, coins);
                occupied.Add(new Occupied { position = path.Sample(d + 2f, out _), radius = 3.5f });
            }
            var returnCoins = new GameObject("ReturnCoins").transform;
            returnCoins.SetParent(returnWave, false);
            float[] coinBack = { 0.74f, 0.52f, 0.3f, 0.15f };
            for (int i = 0; i < coinBack.Length; i++)
            {
                float d = AvoidShortcut(turnDistance * coinBack[i], shortcut);
                for (int attempt = 0; attempt < 6 && IsNear(path, d, occupied, 4f); attempt++) d -= 3f;
                CoinLine(path, d, (i % 2 == 0 ? -1f : 1f) * halfWidth * 0.3f, returnCoins);
            }
            if (shortcut.centers.Count > 1)
            {
                float[] fives = { 0.18f, 0.48f, 0.8f };
                foreach (var t in fives) SpawnCoin(ShortcutSample(shortcut, t, out _), coins, 5);
            }
        }

        static void FishingNetAcross(Transform parent, Vector3 position, Vector3 right)
        {
            var holder = new GameObject("Obstacle_FishingNet");
            holder.transform.SetParent(parent, false);
            holder.transform.position = position;
            holder.transform.rotation = Quaternion.LookRotation(right);
            var net = PlacePrefab(Level2Assets.FishingNetPrefab, position, holder.transform.eulerAngles.y, holder.transform);
            var box = holder.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.9f, 0f);
            box.size = new Vector3(1.6f, 1.8f, Level2Assets.NetWidth);
            var slow = holder.AddComponent<FishingNetSlow>();
            slow.netVisual = net ? net.transform : null;
            for (int i = -1; i <= 1; i += 2)
            {
                var stake = BambooPole(holder.transform, position + right * i * (Level2Assets.NetWidth * 0.5f + 0.05f), 1.2f);
                Object.DestroyImmediate(stake.GetComponent<Collider>());
            }
        }

        static void RoadBoat(Transform parent, Vector3 position, float yaw, string prefab)
        {
            var boat = PlacePrefab(prefab, position, yaw, parent);
            if (!boat) return;
            boat.name = "Obstacle_" + boat.name;
            var obstacle = boat.AddComponent<FiestaObstacle>();
            obstacle.knockback = 6.5f;
            obstacle.speedKeep = 0.35f;
            obstacle.slowDuration = 1.1f;
            obstacle.hitMessage = "Bumangga sa bangka! Atras muna!";
            obstacle.wobbleTarget = boat.transform.childCount > 0 ? boat.transform.GetChild(0) : boat.transform;
            boat.layer = LayerEnvironment;
        }

        static void FallingCoconutTree(Transform parent, Vector3 treePosition, Vector3 dropCenter, string prefab = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefab ?? Level2Assets.CoconutTreePrefab);
            if (!asset) return;
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            tree.name = "FallingCoconutTree";
            tree.transform.position = treePosition;
            var anchor = tree.transform.Find("CoconutAnchor");
            if (anchor)
            {
                Vector3 lean = Flat(anchor.position - tree.transform.position);
                Vector3 want = Flat(dropCenter - treePosition);
                if (lean.sqrMagnitude > 0.01f) tree.transform.rotation = Quaternion.FromToRotation(lean, want) * tree.transform.rotation;
                tree.transform.rotation = Quaternion.Euler(0f, tree.transform.eulerAngles.y, 0f);
            }
            var coconutAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level2Assets.CoconutPrefab);
            var falling = tree.AddComponent<FallingCoconut>();
            falling.dropCenter = dropCenter;
            if (coconutAsset && anchor)
            {
                for (int i = 0; i < 3; i++)
                {
                    var c = (GameObject)PrefabUtility.InstantiatePrefab(coconutAsset, tree.transform);
                    c.transform.position = anchor.position + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.28f + Vector3.down * (i == 0 ? 0.05f : 0.2f);
                    if (i == 0) falling.coconut = c.transform;
                }
            }
            tree.layer = LayerEnvironment;
        }

        static void WetPatch(Transform parent, Vector3 position, Vector3 forward, float width, float length)
        {
            var root = new GameObject("WetSandPatch");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(Flat(forward));
            var visual = MeshFactory.CreateMeshObject("WetSheen", MeshFactory.RoundedSlab(width, length, 0.02f, Mathf.Min(width, length) * 0.45f, 3), Level2Assets.Get("L2_WetSandSheen"), root.transform, false);
            visual.transform.localPosition = Vector3.up * 0.04f;
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.GetComponent<MeshRenderer>().receiveShadows = true;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.up * 0.6f;
            box.size = new Vector3(width, 1.2f, length);
            root.AddComponent<WetSandPatch>();
        }

        static void BuildLevel2Obstacles(Transform parent, TrackPath path, float halfWidth, float turnDistance, ShortcutInfo shortcut, List<Occupied> occupied, System.Random random)
        {
            var root = new GameObject("Obstacles").transform;
            root.SetParent(parent, false);
            float[] nets = { 0.33f, 0.5f, 0.66f, 0.86f };
            for (int i = 0; i < nets.Length; i++)
            {
                float d = AvoidShortcut(turnDistance * nets[i], shortcut);
                for (int attempt = 0; attempt < 8 && IsNear(path, d, occupied, 5f); attempt++) d += 2.5f;
                Vector3 p = path.Sample(d, out Vector3 f);
                Vector3 right = path.Right(f);
                float lane = (i % 2 == 0 ? 1f : -1f) * halfWidth * 0.48f;
                FishingNetAcross(root, p + right * lane, right);
                occupied.Add(new Occupied { position = p + right * lane, radius = 4.5f });
            }
            float[] boats = { 0.27f, 0.45f, 0.58f, 0.8f };
            for (int i = 0; i < boats.Length; i++)
            {
                float d = AvoidShortcut(turnDistance * boats[i], shortcut);
                for (int attempt = 0; attempt < 8 && IsNear(path, d, occupied, 5f); attempt++) d += 2.5f;
                Vector3 p = path.Sample(d, out Vector3 f);
                Vector3 right = path.Right(f);
                float side = i % 2 == 0 ? -1f : 1f;
                float yaw = Quaternion.LookRotation(Flat(f)).eulerAngles.y + (float)(random.NextDouble() * 24.0 - 12.0);
                RoadBoat(root, p + right * side * (halfWidth - 1.05f), yaw, Level2Assets.WoodenBoatPrefab);
                occupied.Add(new Occupied { position = p + right * side * (halfWidth - 1.05f), radius = 4.5f });
            }
            float[] trees = { 0.37f, 0.54f, 0.71f, 0.93f };
            for (int i = 0; i < trees.Length; i++)
            {
                float d = AvoidShortcut(turnDistance * trees[i], shortcut);
                for (int attempt = 0; attempt < 8 && IsNear(path, d, occupied, 4f); attempt++) d += 2.5f;
                Vector3 p = path.Sample(d, out Vector3 f);
                Vector3 right = path.Right(f);
                int side = i % 2 == 0 ? 1 : -1;
                Vector3 treePos = OnSand(p + right * side * (halfWidth + 2.2f));
                if (treePos.y < -0.5f)
                {
                    side = -side;
                    treePos = OnSand(p + right * side * (halfWidth + 2.2f));
                }
                FallingCoconutTree(root, treePos, p + right * side * halfWidth * 0.35f);
                occupied.Add(new Occupied { position = p, radius = 5f });
            }
            float[] wet = { 0.8f, 0.95f };
            foreach (var w in wet)
            {
                float d = AvoidShortcut(turnDistance * w, shortcut);
                for (int attempt = 0; attempt < 8 && IsNear(path, d, occupied, 3f); attempt++) d -= 2.5f;
                int sea = SeaSide(path, d);
                if (sea == 0) sea = 1;
                Vector3 p = path.Sample(d, out Vector3 f);
                WetPatch(root, p + path.Right(f) * sea * halfWidth * 0.45f, f, 2.8f, 4.5f);
            }

            if (shortcut.centers.Count < 2) return;
            var shortcutRoot = new GameObject("ShoreShortcut").transform;
            shortcutRoot.SetParent(root, false);
            float[] shortcutBoats = { 0.3f, 0.66f };
            for (int i = 0; i < shortcutBoats.Length; i++)
            {
                Vector3 s = ShortcutSample(shortcut, shortcutBoats[i], out Vector3 f);
                Vector3 right = Vector3.Cross(Vector3.up, f).normalized;
                float side = i % 2 == 0 ? 1f : -1f;
                float yaw = Quaternion.LookRotation(f).eulerAngles.y + 90f + (i == 0 ? 15f : -10f);
                RoadBoat(shortcutRoot, OnSand(s + right * side * 2.4f), yaw, Level2Assets.BangkaPrefab);
            }
            float[] shortcutTrees = { 0.45f, 0.86f };
            for (int i = 0; i < shortcutTrees.Length; i++)
            {
                Vector3 s = ShortcutSample(shortcut, shortcutTrees[i], out _);
                int index = Mathf.Clamp(Mathf.RoundToInt(shortcutTrees[i] * (shortcut.towardRoad.Count - 1)), 0, shortcut.towardRoad.Count - 1);
                Vector3 inland = shortcut.towardRoad[index];
                FallingCoconutTree(shortcutRoot, OnSand(s + inland * 4.2f), s, i == 0 ? Level2Assets.CoconutTreePrefab : Level2Assets.CartoonPalmPrefab);
            }
            float[] wetShortcut = { 0.22f, 0.5f, 0.74f };
            for (int i = 0; i < wetShortcut.Length; i++)
            {
                Vector3 s = ShortcutSample(shortcut, wetShortcut[i], out Vector3 f);
                int index = Mathf.Clamp(Mathf.RoundToInt(wetShortcut[i] * (shortcut.towardRoad.Count - 1)), 0, shortcut.towardRoad.Count - 1);
                Vector3 seaward = -shortcut.towardRoad[index];
                WetPatch(shortcutRoot, OnSand(s + seaward * 1.4f), f, 3.6f, 5.5f);
            }
        }

        static bool FreeBeachSpot(Vector3 candidate, TrackPath path, float clearance, List<Occupied> occupied, List<Occupied> placed, float radius)
        {
            if (!Physics.Raycast(new Vector3(candidate.x, 150f, candidate.z), Vector3.down, out RaycastHit hit, 300f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider.name != L2Sand) return false;
            if (hit.point.y < -0.25f || hit.point.y > 0.8f) return false;
            path.ClosestDistance(candidate, out Vector3 c);
            if (Vector3.Distance(Flat2(c), Flat2(candidate)) < clearance) return false;
            foreach (var o in occupied) if (Vector3.Distance(Flat2(o.position), Flat2(candidate)) < o.radius + radius) return false;
            foreach (var o in placed) if (Vector3.Distance(Flat2(o.position), Flat2(candidate)) < o.radius + radius) return false;
            return true;
        }

        static void PlaceBeachDecor(Transform parent, TrackPath path, float halfWidth, float turnDistance, Bounds mapBounds, List<Occupied> occupied, System.Random random)
        {
            var root = new GameObject("BeachDecor").transform;
            root.SetParent(parent, false);
            var placed = new List<Occupied>();
            var plan = new List<(string prefab, int count, float radius, bool sway, bool edge)>
            {
                (Level2Assets.CoconutTreePrefab, 14, 3f, true, false),
                (Level2Assets.PalmPrefabs[0], 8, 2f, true, false),
                (Level2Assets.PalmPrefabs[1], 8, 2f, true, false),
                (Level2Assets.PalmPrefabs[2], 8, 2f, true, false),
                (Level2Assets.CartoonPalmPrefab, 6, 3f, true, true),
                (Level2Assets.BangkaPrefab, 4, 4.5f, false, false),
                (Level2Assets.WoodenBoatPrefab, 3, 2.5f, false, false),
                (Level2Assets.RockPilePrefab, 10, 1.5f, false, true),
                (Level2Assets.BarrelPrefab, 6, 1f, false, true),
                (Level2Assets.LifeRingPrefab, 4, 0.8f, false, true)
            };
            foreach (var entry in plan)
            {
                int made = 0;
                for (int attempt = 0; attempt < 3000 && made < entry.count; attempt++)
                {
                    Vector3 candidate;
                    if (entry.edge)
                    {
                        float t = (float)random.NextDouble();
                        int edge = random.Next(4);
                        float inset = 4f + (float)random.NextDouble() * 14f;
                        Vector3 min = mapBounds.min;
                        Vector3 max = mapBounds.max;
                        candidate = edge == 0 ? new Vector3(Mathf.Lerp(min.x, max.x, t), 0f, min.z + inset)
                            : edge == 1 ? new Vector3(Mathf.Lerp(min.x, max.x, t), 0f, max.z - inset)
                            : edge == 2 ? new Vector3(min.x + inset, 0f, Mathf.Lerp(min.z, max.z, t))
                            : new Vector3(max.x - inset, 0f, Mathf.Lerp(min.z, max.z, t));
                        if (random.NextDouble() < 0.6)
                        {
                            float d = (float)random.NextDouble() * turnDistance;
                            Vector3 p = path.Sample(d, out Vector3 f);
                            float side = random.NextDouble() > 0.5 ? 1f : -1f;
                            candidate = p + path.Right(f) * side * (halfWidth + 3f + (float)random.NextDouble() * 10f);
                        }
                    }
                    else
                    {
                        float d = (float)random.NextDouble() * turnDistance;
                        Vector3 p = path.Sample(d, out Vector3 f);
                        float side = random.NextDouble() > 0.5 ? 1f : -1f;
                        candidate = p + path.Right(f) * side * (halfWidth + entry.radius + 1.5f + (float)random.NextDouble() * 16f);
                    }
                    if (!FreeBeachSpot(candidate, path, halfWidth + entry.radius + 0.8f, occupied, placed, entry.radius)) continue;
                    var go = PlacePrefab(entry.prefab, OnSand(candidate), (float)random.NextDouble() * 360f, root, 0.88f + (float)random.NextDouble() * 0.24f);
                    if (!go) break;
                    if (entry.sway) go.AddComponent<Sway>().angle = 0.8f;
                    else SetStatic(go);
                    go.layer = LayerEnvironment;
                    placed.Add(new Occupied { position = candidate, radius = entry.radius });
                    made++;
                }
            }
        }
    }
}
