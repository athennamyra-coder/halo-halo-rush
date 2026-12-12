using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        const string HubMap = "Assets/ModAssets/Models/chicken-gun-bigfarm-full-map/source/bigfarmfull.fbx";
        const string HubTextures = "Assets/ModAssets/Models/chicken-gun-bigfarm-full-map/textures";
        const string SpeedArrow = "Assets/ModAssets/Materials/SpeedArrow.fbx";
        const float DriverHeight = 1.8f;
        const string NpcLayerName = "NPC";
        const int NpcLayer = 27;

        static int NpcLayerIndex()
        {
            EnsureLayer(NpcLayerName, NpcLayer);
            int layer = LayerMask.NameToLayer(NpcLayerName);
            return layer >= 0 ? layer : NpcLayer;
        }

        static readonly string[] RemovedPrefixes =
        {
            "scp_we2", "DamageZone", "SA_Prop_BioBarrel", "SA_Prop_SecurityWallPiece", "SM_Prop_RubbishPile", "SM_Prop_Tool_Scythe", "LootBox"
        };

        static readonly string[] GroundPrefixes = { "SM_Generic_Ground", "SM_Env_Road", "SM_Env_Dirt_Skirt", "SM_Env_Pond_01", "SM_Bld_ConcreteBase", "SM_Bld_Silo_Base" };
        static readonly string[] DetailPrefixes = { "Grass", "Env_Plant", "SM_Prop_Plant_Wheat", "SF_Env_Elven_Flower", "SM_Env_Dirt_Rows", "SM_Generic_Grass_Patch", "SM_Env_Pebbles", "SM_Env_Vege_Rows", "SM_Envr_Nature_Farm_Vegetable", "SM_Env_Reeds", "SM_Env_Lillypads", "SM_Env_PuddlePlane", "SM_Env_Road_GrassEdge", "SM_Env_Road_Pebbles", "SM_Prop_Pumpkin" };
        static readonly string[] TreePrefixes = { "SF_Env_Tree", "SA_Prop_Tree", "_0_Tree", "Prop_Tree", "SM_Env_Tree", "SF_Env_BackgroundTree" };
        static readonly string[] SolidPropPrefixes = { "SM_Prop_Fence", "SA_Prop_Fence", "_0_CrateMedium", "Prop_Haybale", "SM_Prop_Hay_Bale", "SM_Prop_Barrel", "SM_Prop_Trough", "SM_Prop_PlantBox", "SM_Prop_SpoolWheel", "SM_Prop_Horse_Jump", "SM_Prop_LetterBox", "SM_Prop_Power_Pole", "SM_Prop_Wood_Pole", "woodPile", "SM_Prop_Ranch_Sign", "SM_Prop_Tool" };

        static bool Starts(string name, string[] prefixes)
        {
            foreach (var p in prefixes) if (name.StartsWith(p)) return true;
            return false;
        }

        [MenuItem("Halo-Halo Rush/Rebuild Hub (Barangay Farm)", priority = 24)]
        public static void RebuildHub()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                BuildHubScene();
                ConfigureBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void PrepareHubAssets()
        {
            EnsureLayer("HubDetail", 29);
            EnsureLayer(WorldPointer.LayerName, WorldPointer.PreferredLayer);
            var map = new Dictionary<string, Material>();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HubMap);
            var seen = new HashSet<string>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var source in r.sharedMaterials)
                {
                    if (!source || !seen.Add(source.name)) continue;
                    Texture texture = source.mainTexture;
                    string texName = texture ? texture.name : null;
                    if (texName != null)
                    {
                        var path = HubTextures + "/" + texName + ".png";
                        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                        if (importer && (importer.maxTextureSize != 2048 || importer.filterMode != FilterMode.Bilinear))
                        {
                            importer.maxTextureSize = 2048;
                            importer.filterMode = FilterMode.Bilinear;
                            importer.SaveAndReimport();
                        }
                        texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? texture;
                    }
                    Material material;
                    string n = source.name;
                    if (n.Contains("Glass")) material = HubTransparent("Hub_" + n, texture, new Color(0.85f, 0.95f, 1f, 0.32f), 0.92f);
                    else if (n.Contains("Water")) material = HubTransparent("Hub_" + n, texture, new Color(0.45f, 0.75f, 0.85f, 0.78f), 0.9f);
                    else if (n.Contains("Clouds"))
                    {
                        material = Level1Assets.MakeLit("Hub_" + n, texture, null, 0.05f, false, false, Color.white);
                        material.EnableKeyword("_EMISSION");
                        material.SetColor("_EmissionColor", new Color(0.35f, 0.35f, 0.38f));
                    }
                    else material = Level1Assets.MakeLit("Hub_" + n, texture, null, n.Contains("Plastic") ? 0.45f : n.Contains("Grass") || n.Contains("Nature") ? 0.06f : 0.14f, false, false, Color.white);
                    map[n] = material;
                }
            }
            var modelImporter = (ModelImporter)AssetImporter.GetAtPath(HubMap);
            modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            modelImporter.materialLocation = ModelImporterMaterialLocation.InPrefab;
            modelImporter.importCameras = false;
            modelImporter.importLights = false;
            modelImporter.importAnimation = false;
            modelImporter.isReadable = true;
            foreach (var pair in map) modelImporter.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            modelImporter.SaveAndReimport();

            var hubSky = M("M_Sky_Hub");
            if (!hubSky) SaveMaterial("M_Sky_Hub", new Material(Shader.Find("HaloHalo/FiestaSkybox")));
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            SaveMaterial("M_MinimapBase", unlit);
            var fade = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            fade.SetFloat("_Surface", 1f);
            fade.SetFloat("_Blend", 0f);
            fade.SetFloat("_ZWrite", 0f);
            fade.SetFloat("_ZTest", (float)CompareFunction.Always);
            fade.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            fade.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            fade.SetOverrideTag("RenderType", "Transparent");
            fade.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            fade.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0f));
            fade.renderQueue = 4000;
            SaveMaterial("M_Fade", fade);
            Lit("M_Portal", Color.white, 0.6f, 0f, null, null, Color.white * 1.5f);
            Lit("M_Gold", new Color(1f, 0.78f, 0.2f), 0.8f, 0.8f, null, null, new Color(0.6f, 0.42f, 0.05f));
            Lit("M_Coconut", new Color(0.42f, 0.27f, 0.14f), 0.25f, 0f, T("T_Weave"));
            Lit("M_Bulb", new Color(1f, 0.95f, 0.75f), 0.6f, 0f, null, null, new Color(1f, 0.85f, 0.5f) * 2.2f);
            Lit("M_Wood", new Color(0.72f, 0.52f, 0.32f), 0.2f, 0f, T("T_Bamboo"), new Vector2(2f, 0.6f));

            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(ResourcesDir + "/HaloHaloAssets.asset");
            if (assets)
            {
                assets.minimapMaterial = M("M_MinimapBase");
                assets.fadeMaterial = M("M_Fade");
                assets.portalMaterial = M("M_Portal");
                assets.goldMaterial = M("M_Gold");
                assets.driverModel = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.Nalar);
                assets.driverController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Level1Assets.Generated + "/NalarIdle.controller");
                EditorUtility.SetDirty(assets);
            }
            AssetDatabase.SaveAssets();
        }

        static Material HubTransparent(string name, Texture texture, Color color, float smoothness)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (texture) material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return Level1Assets.SaveMaterial(name, material);
        }

        static Mesh Torus(float radius, float tube, int segments = 40, int sides = 10)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    Vector3 normal = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));
                    vertices.Add(center + normal * tube);
                    normals.Add(normal);
                    uvs.Add(new Vector2(i / (float)segments, j / (float)sides));
                }
            }
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * (sides + 1) + j;
                    int b = a + sides + 1;
                    triangles.Add(a); triangles.Add(a + 1); triangles.Add(b);
                    triangles.Add(a + 1); triangles.Add(b + 1); triangles.Add(b);
                }
            var mesh = new Mesh { name = "PortalRing" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            var check = Vector3.Cross(vertices[1] - vertices[0], vertices[sides + 1] - vertices[0]);
            if (Vector3.Dot(check, normals[0]) < 0f)
            {
                for (int t = 0; t < triangles.Count; t += 3) { int s = triangles[t + 1]; triangles[t + 1] = triangles[t + 2]; triangles[t + 2] = s; }
                mesh.SetTriangles(triangles, 0);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        static bool GroundAt(Vector3 position, out Vector3 ground)
        {
            ground = position;
            var hits = Physics.RaycastAll(new Vector3(position.x, position.y + 30f, position.z), Vector3.down, 80f, 1 << LayerGround | 1 << LayerEnvironment | 1 << 0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.normal.y < 0.6f) continue;
                if (h.point.y > position.y + 3f) continue;
                if (h.point.y > best) { best = h.point.y; ground = h.point; found = true; }
            }
            return found;
        }

        static Bounds TotalBounds(Transform t)
        {
            var b = new Bounds(t.position, Vector3.zero);
            bool first = true;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static void DoorFrame(Transform building, float preferZ, out Vector3 door, out Vector3 outward)
        {
            var bounds = TotalBounds(building);
            Vector3 center = bounds.center;
            Vector3 toRoad = new Vector3(0f, 0f, Mathf.Sign(preferZ - center.z));
            float bestScore = float.MinValue;
            door = Vector3.zero;
            outward = toRoad;
            bool found = false;
            foreach (var r in building.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.Contains("Door") || r.name.Contains("Glass")) continue;
                Vector3 c = r.bounds.center;
                Vector3 dir = c - center;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) continue;
                Vector3 axis = Mathf.Abs(dir.x) * bounds.size.z > Mathf.Abs(dir.z) * bounds.size.x ? new Vector3(Mathf.Sign(dir.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(dir.z));
                float score = Vector3.Dot(axis, toRoad) * 2f + Vector3.Dot(axis, (Vector3.forward * 0.1f));
                if (score > bestScore)
                {
                    bestScore = score;
                    door = new Vector3(c.x, r.bounds.min.y, c.z);
                    outward = axis;
                    found = true;
                }
            }
            if (!found)
            {
                outward = toRoad;
                door = new Vector3(center.x, bounds.min.y, outward.z > 0f ? bounds.max.z : bounds.min.z);
            }
        }

        public static void BuildHubScene()
        {
            Progress("Preparing barangay farm assets", 0.1f);
            PrepareHubAssets();
            Progress("Preparing Tito Berto and Tita Nena", 0.2f);
            Level1Assets.PrepareStoryCharacters();
            PortraitCapture.CaptureAll();
            Progress("Building Hub_BarangayFarm", 0.3f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var random = new System.Random(77);

            var mapAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HubMap);
            var map = (GameObject)PrefabUtility.InstantiatePrefab(mapAsset);
            PrefabUtility.UnpackPrefabInstance(map, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            map.name = "BarangayFarmMap";
            foreach (var name in new[] { "BR_LootBoxes", "BRLobby" })
            {
                var t = map.transform.Find(name);
                if (t) Object.DestroyImmediate(t.gameObject);
            }
            var fx = map.transform.Find("Map/FX");
            if (fx) Object.DestroyImmediate(fx.gameObject);
            var removed = new List<GameObject>();
            foreach (var t in map.GetComponentsInChildren<Transform>(true))
                if (t && Starts(t.name, RemovedPrefixes)) removed.Add(t.gameObject);
            int removedCount = removed.Count;
            foreach (var go in removed) if (go) Object.DestroyImmediate(go);

            int detailLayer = LayerMask.NameToLayer("HubDetail");
            Progress("Adding colliders", 0.4f);
            foreach (var renderer in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                var go = renderer.gameObject;
                string n = go.name;
                var filter = go.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                bool underBuildings = go.transform.parent && HasAncestor(go.transform, "Buildings");
                bool underSky = HasAncestor(go.transform, "Skybox");
                if (underSky)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    continue;
                }
                if (Starts(n, GroundPrefixes))
                {
                    go.layer = LayerGround;
                    go.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                else if (underBuildings)
                {
                    go.layer = LayerEnvironment;
                    if (n.Contains("Door"))
                    {
                        if (!HasAncestor(go.transform, "SM_Bld_Silo") && !n.Contains("Shutter")) go.SetActive(false);
                    }
                    else go.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                }
                else if (Starts(n, TreePrefixes))
                {
                    var bounds = renderer.bounds;
                    var trunk = new GameObject("TrunkCollider");
                    trunk.transform.SetParent(go.transform, true);
                    trunk.transform.SetPositionAndRotation(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), Quaternion.identity);
                    Vector3 parentScale = go.transform.lossyScale;
                    trunk.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
                    trunk.transform.rotation = Quaternion.identity;
                    var capsule = trunk.AddComponent<CapsuleCollider>();
                    float trunkHeight = Mathf.Min(bounds.size.y * 0.6f, 4f);
                    capsule.direction = 1;
                    capsule.radius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.08f, 0.2f, 0.5f);
                    capsule.height = Mathf.Max(trunkHeight, capsule.radius * 2f);
                    capsule.center = Vector3.up * capsule.height * 0.5f;
                    trunk.layer = LayerEnvironment;
                }
                else if (Starts(n, SolidPropPrefixes))
                {
                    if (n.StartsWith("_0_Crate")) ScaleToHeight(go.transform, renderer, CrateHeight);
                    Vector3 lossy = go.transform.lossyScale;
                    if (lossy.x < 0f || lossy.y < 0f || lossy.z < 0f)
                    {
                        var hull = go.AddComponent<MeshCollider>();
                        hull.sharedMesh = filter.sharedMesh;
                        hull.convex = true;
                        go.layer = LayerEnvironment;
                        continue;
                    }
                    var box = go.AddComponent<BoxCollider>();
                    go.layer = LayerEnvironment;
                    if (n.StartsWith("SM_Prop_Power_Pole") || n.StartsWith("SM_Prop_Wood_Pole"))
                    {
                        box.size = new Vector3(Mathf.Min(box.size.x, 0.4f / Mathf.Max(0.01f, go.transform.lossyScale.x)), box.size.y, Mathf.Min(box.size.z, 0.4f / Mathf.Max(0.01f, go.transform.lossyScale.z)));
                    }
                }
                else if (Starts(n, DetailPrefixes))
                {
                    if (detailLayer >= 0) go.layer = detailLayer;
                    renderer.shadowCastingMode = n.StartsWith("SM_Prop_Plant_Wheat") || n.StartsWith("Env_Plant_Corn") ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                if (n.StartsWith("SM_Prop_Power_Lines")) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var t in map.GetComponentsInChildren<Transform>(true))
            {
                var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
                if (HasAncestor(t, "Buildings") || t.name.StartsWith("SM_Generic_Ground")) flags |= StaticEditorFlags.OccluderStatic;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
            }
            Physics.SyncTransforms();

            var hubSky = M("M_Sky_Hub");
            SetupEnvironment(scene, new Color(0.22f, 0.52f, 1f), new Color(0.82f, 0.91f, 1f), new Color(1f, 0.9f, 0.74f), new Vector3(36f, 60f, 0f), new Color(0.84f, 0.9f, 0.97f), "M_Sky_Hub", 120f, 650f);
            ConfigureSky(hubSky, new Color(0.22f, 0.52f, 1f), new Color(0.82f, 0.91f, 1f), new Color(1f, 0.9f, 0.74f), new Vector3(36f, 60f, 0f), 0.35f);
            RenderSettings.sun.intensity = 1.8f;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.85f, 1.1f);
            RenderSettings.ambientEquatorColor = new Color(0.9f, 0.92f, 0.86f);
            RenderSettings.ambientGroundColor = new Color(0.48f, 0.45f, 0.36f);

            var gameplay = new GameObject("Hub").transform;
            Rect area = new Rect(-285f, -35f, 510f, 190f);
            BuildBoundary(gameplay, WalkableArea(map.transform, area));

            GroundAt(new Vector3(6f, -125f, 84f), out Vector3 spawnGround);
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(gameplay, false);
            spawn.position = spawnGround + Vector3.up * 0.1f;
            spawn.rotation = Quaternion.LookRotation(Vector3.back);

            var entrances = new List<LevelEntrance>();
            var mainPlan = new (string building, int level, string landmark)[]
            {
                ("SM_Bld_Farmhouse_01", 1, "The Farmhouse"),
                ("SM_Bld_Barn_01", 2, "The Pond Barn"),
                ("SM_Bld_Greenhouse_Large_01", 3, "The Market Hall"),
                ("SM_Bld_Farmhouse_01__1_", 4, "The Silo Farmhouse")
            };
            foreach (var plan in mainPlan)
            {
                var building = FindDeep(map.transform, plan.building);
                if (!building) { Debug.LogWarning("Hub: missing building " + plan.building); continue; }
                DoorFrame(building, 88f, out Vector3 door, out Vector3 outward);
                var entrance = CreateEntrance(gameplay, building, door, outward, plan.level, EntranceKind.Main, plan.landmark);
                if (entrance) entrances.Add(entrance);
            }

            var extraPlan = new (string building, int level, string landmark)[]
            {
                ("SM_Prop_Hay_Bale_Round_01__1_", 1, "Haystack Tunnel"),
                ("SM_Bld_Greenhouse_01__1_", 2, "Seedling Shed"),
                ("SM_Bld_Garage_01__2_", 3, "Tool Shed"),
                ("SM_Bld_Greenhouse_01__3_", 4, "Flower House")
            };
            foreach (var plan in extraPlan)
            {
                var building = FindDeep(map.transform, plan.building);
                if (!building) { Debug.LogWarning("Hub: missing extra landmark " + plan.building); continue; }
                DoorFrame(building, 88f, out Vector3 door, out Vector3 outward);
                var entrance = CreateEntrance(gameplay, building, door, outward, plan.level, EntranceKind.Extra, plan.landmark);
                if (entrance) entrances.Add(entrance);
            }

            LevelEntrance secret = null;
            var secretBarn = FindDeep(map.transform, "SM_Bld_Barn_01__1_");
            if (secretBarn)
            {
                foreach (var c in secretBarn.GetComponentsInChildren<Collider>(true))
                    if (c.name.Contains("Door")) Object.DestroyImmediate(c);
                var b = TotalBounds(secretBarn);
                GroundAt(new Vector3(b.center.x, b.min.y + 1f, b.center.z), out Vector3 inside);
                DoorFrame(secretBarn, 88f, out Vector3 barnDoor, out Vector3 barnOut);
                secret = CreateEntrance(gameplay, secretBarn, inside, barnOut, HubSave.SecretLevel, EntranceKind.Secret, "The Hay Barn");
                var ret = secret.returnPoint;
                GroundAt(barnDoor + barnOut * 4f + Vector3.up, out Vector3 outside);
                ret.position = outside + Vector3.up * 0.1f;
                ret.rotation = Quaternion.LookRotation(barnOut);
            }

            var riddle = CreateRiddleSign(gameplay, spawn.position + new Vector3(-5f, 0f, -3f));
            var shelf = CreateShop(gameplay, FindDeep(map.transform, "SM_Bld_Garage_01"));
            CreateParkedVespa(gameplay, spawn.position + new Vector3(4.5f, 0f, -2f));
            CreateHubAnimals(gameplay, random, spawn.position);
            var story = CreateStory(gameplay, shelf, spawn, entrances, random);
            Banderitas.Create("PlazaBunting", gameplay, spawn.position + new Vector3(-9f, 6f, 3f), spawn.position + new Vector3(9f, 6f, 3f), 1.2f, 0.7f, 0);
            BambooPole(gameplay, new Vector3(spawn.position.x - 9f, spawn.position.y, spawn.position.z + 3f), 6.3f);
            BambooPole(gameplay, new Vector3(spawn.position.x + 9f, spawn.position.y, spawn.position.z + 3f), 6.3f);

            var player = CreateHubPlayer(spawn);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 900f;
            cam.fieldOfView = 58f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderShadows = true;
            var hubCam = camGo.AddComponent<HubCamera>();
            hubCam.target = player;
            hubCam.detailLayer = detailLayer;
            hubCam.collisionLayers = 1 << 0 | 1 << LayerGround | 1 << LayerEnvironment;
            hubCam.targetHeight = 1.1f;
            hubCam.distance = 4.4f;
            hubCam.minDistance = 1.8f;
            cam.nearClipPlane = 0.1f;
            var reference = GameObject.CreatePrimitive(PrimitiveType.Cube);
            reference.name = "ReferenceCube_1.7m";
            reference.tag = "EditorOnly";
            Object.DestroyImmediate(reference.GetComponent<Collider>());
            reference.transform.localScale = new Vector3(0.25f, 1.7f, 0.25f);
            reference.transform.position = spawn.position + spawn.right * 1.6f + Vector3.up * 0.85f;
            player.cameraPivot = camGo.transform;

            var managerGo = new GameObject("HubManager");
            var manager = managerGo.AddComponent<HubManager>();
            manager.player = player;
            manager.hubCamera = hubCam;
            manager.spawnPoint = spawn;
            manager.entrances = entrances;
            manager.secretEntrance = secret;
            manager.riddleSign = riddle;
            manager.mapArea = area;
            manager.shopShelf = shelf;
            if (story) story.transform.SetParent(managerGo.transform, false);

            var ambient = new GameObject("AmbientParticles").AddComponent<AmbientFollower>();
            ambient.leaves = true;
            ambient.pollen = true;

            Progress("Baking reflections", 0.8f);
            BakeReflections(LevelCatalog.HubScene, new Vector3(-30f, -125f, 60f), new Vector3(520f, 80f, 220f));
            PersistMeshes(LevelCatalog.HubScene);
            StaticOcclusionCulling.smallestOccluder = 6f;
            StaticOcclusionCulling.smallestHole = 0.5f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + LevelCatalog.HubScene + ".unity");
            Debug.Log("Hub built: removed " + removedCount + " off-theme objects, " + entrances.Count + " entrances, secret " + (secret ? "ready" : "missing"));
        }

        [MenuItem("Halo-Halo Rush/Bake Hub Occlusion Culling", priority = 25)]
        public static void BakeHubOcclusion()
        {
            EditorSceneManager.OpenScene(ScenesDir + "/" + LevelCatalog.HubScene + ".unity");
            StaticOcclusionCulling.GenerateInBackground();
        }

        static bool HasAncestor(Transform t, string name)
        {
            for (var p = t; p != null; p = p.parent) if (p.name == name) return true;
            return false;
        }

        static void BuildBoundary(Transform parent, Rect area)
        {
            var root = new GameObject("MapBoundary").transform;
            root.SetParent(parent, false);
            float y = -110f;
            float height = 80f;
            void Wall(string name, Vector3 center, Vector3 size)
            {
                var wall = new GameObject(name);
                wall.transform.SetParent(root, false);
                wall.transform.position = center;
                wall.AddComponent<BoxCollider>().size = size;
            }
            Wall("North", new Vector3(area.center.x, y, area.yMax), new Vector3(area.width + 4f, height, 2f));
            Wall("South", new Vector3(area.center.x, y, area.yMin), new Vector3(area.width + 4f, height, 2f));
            Wall("East", new Vector3(area.xMax, y, area.center.y), new Vector3(2f, height, area.height + 4f));
            Wall("West", new Vector3(area.xMin, y, area.center.y), new Vector3(2f, height, area.height + 4f));
        }

        static LevelEntrance CreateEntrance(Transform parent, Transform building, Vector3 door, Vector3 outward, int level, EntranceKind kind, string landmark)
        {
            Vector3 front = door + outward * (kind == EntranceKind.Secret ? 0f : 1.6f);
            if (!GroundAt(front + Vector3.up, out Vector3 ground)) ground = front;
            var root = new GameObject((kind == EntranceKind.Secret ? "SecretEntrance_L" : kind == EntranceKind.Main ? "Entrance_L" : "Shortcut_L") + level + "_" + landmark.Replace(" ", ""));
            root.transform.SetParent(parent, false);
            root.transform.position = ground;
            root.transform.rotation = Quaternion.LookRotation(-outward);
            var entrance = root.AddComponent<LevelEntrance>();
            root.AddComponent<ClickToEnter>();
            entrance.levelNumber = level;
            entrance.kind = kind;
            entrance.landmarkName = landmark;
            entrance.doorPoint = root.transform;
            bool main = kind == EntranceKind.Main;
            float ringRadius = main ? 1.35f : kind == EntranceKind.Secret ? 1.5f : 0.95f;

            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);
            entrance.visualsRoot = visuals;
            var ring = MeshFactory.CreateMeshObject("PortalRing", Torus(ringRadius, main ? 0.13f : 0.1f), kind == EntranceKind.Secret ? M("M_Gold") : M("M_Portal"), visuals.transform, false);
            ring.transform.localPosition = Vector3.up * (ringRadius + 0.15f);
            var spin = ring.AddComponent<Spinner>();
            spin.axis = Vector3.forward;
            spin.speed = 25f;
            spin.bobHeight = 0f;
            var renderers = new List<Renderer> { ring.GetComponent<Renderer>() };
            var inner = MeshFactory.CreateMeshObject("PortalGlow", Torus(ringRadius * 0.82f, 0.04f, 32, 6), M("M_Portal"), visuals.transform, false);
            inner.transform.localPosition = ring.transform.localPosition;
            renderers.Add(inner.GetComponent<Renderer>());
            entrance.portalRenderers = renderers.ToArray();
            var light = new GameObject("PortalLight").AddComponent<Light>();
            light.transform.SetParent(visuals.transform, false);
            light.transform.localPosition = Vector3.up * (ringRadius + 0.2f) + Vector3.back * 0.6f;
            light.type = LightType.Point;
            light.range = main ? 7f : 4.5f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;
            light.color = kind == EntranceKind.Secret ? new Color(1f, 0.82f, 0.3f) : FiestaPalette.Bunting[(level - 1) % FiestaPalette.Bunting.Length];
            entrance.portalLight = light;

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(ringRadius * 1.6f, ringRadius * 2.2f, 0.8f);
            trigger.center = Vector3.up * ringRadius;

            var lockRoot = new GameObject("Padlock");
            lockRoot.transform.SetParent(visuals.transform, false);
            lockRoot.transform.localPosition = Vector3.up * (ringRadius + 0.15f);
            var lockBody = MeshFactory.CreateMeshObject("LockBody", MeshFactory.RoundedSlab(0.7f, 0.6f, 0.35f, 0.08f), M("M_Lock"), lockRoot.transform, true);
            lockBody.transform.localPosition = Vector3.down * 0.1f;
            var shackle = MeshFactory.CreateMeshObject("LockShackle", Torus(0.22f, 0.05f, 20, 6), M("M_Lock"), lockRoot.transform, true);
            shackle.transform.localPosition = Vector3.up * 0.25f;
            entrance.lockVisual = lockRoot;

            Vector3 right = Vector3.Cross(Vector3.up, outward);
            if (main) BuildMainDecor(entrance, building, root.transform, ground, outward, right, level);
            else if (kind == EntranceKind.Extra) BuildExtraSign(root.transform, ground, outward, right, level);
            else BuildSecretDecor(entrance, visuals.transform);

            var prompt = new GameObject("PromptAnchor").transform;
            prompt.SetParent(root.transform, false);
            prompt.localPosition = Vector3.up * (ringRadius * 2f + 0.9f);
            entrance.promptAnchor = prompt;
            var ret = new GameObject("ReturnPoint").transform;
            ret.SetParent(root.transform, false);
            GroundAt(ground + outward * 5.5f + Vector3.up, out Vector3 retGround);
            ret.position = retGround + Vector3.up * 0.1f;
            ret.rotation = Quaternion.LookRotation(outward);
            entrance.returnPoint = ret;
            entrance.interactRadius = main ? 4f : 3f;
            entrance.infoRadius = main ? 10f : 5f;
            return entrance;
        }

        static void BuildMainDecor(LevelEntrance entrance, Transform building, Transform root, Vector3 ground, Vector3 outward, Vector3 right, int level)
        {
            var info = LevelCatalog.Get(level);
            var sign = new GameObject("Signboard").transform;
            sign.SetParent(root, false);
            sign.position = ground + right * 3.2f + outward * 0.6f;
            sign.rotation = Quaternion.LookRotation(-outward);
            BambooPole(sign, sign.position - right * 1.1f, 2.6f);
            BambooPole(sign, sign.position + right * 1.1f, 2.6f);
            var board = MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(2.8f, 1.3f, 0.14f, 0.15f, 3), M("M_Wood"), sign, true);
            board.transform.localPosition = Vector3.up * 2.05f;
            var number = Text3D.Create("Level", sign, "LEVEL " + level, 4.5f, FiestaPalette.Yellow, FiestaPalette.Purple, 3, 0.015f, true);
            number.transform.localPosition = new Vector3(-0.35f, 2.35f, -0.1f);
            var title = Text3D.Create("Title", sign, info.Title, 3.4f, Color.white, FiestaPalette.Ink, 3, 0.012f, true);
            title.transform.localPosition = new Vector3(-0.35f, 1.85f, -0.1f);
            title.SetWidth(2f);
            var icon = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Ingredients/Ingredient_" + info.Ingredient + ".prefab");
            if (level == 1 && AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.RicePotPrefab)) icon = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.RicePotPrefab);
            if (icon)
            {
                var holder = new GameObject("Icon").transform;
                holder.SetParent(sign, false);
                holder.localPosition = new Vector3(0.95f, 2.05f, -0.35f);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(icon, holder);
                model.transform.localScale = Vector3.one * 0.75f;
                var s = holder.gameObject.AddComponent<Spinner>();
                s.speed = 45f;
                s.bobHeight = 0.05f;
            }

            Vector3 ringTop = ground + Vector3.up * 3f;
            Banderitas.Create("DoorBunting", root, root.InverseTransformPoint(ringTop - right * 1.8f), root.InverseTransformPoint(sign.position + Vector3.up * 2.9f + right * 1.3f), 0.6f, 0.45f, 0);

            var bounds = TotalBounds(building);
            var arrowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SpeedArrow);
            var markerRoot = new GameObject("FloatingMarker").transform;
            markerRoot.SetParent(root, false);
            markerRoot.position = new Vector3(ground.x, bounds.max.y + 3.5f, ground.z) - outward * 1.5f;
            var bob = new GameObject("Bob").transform;
            bob.SetParent(markerRoot, false);
            var spinner = bob.gameObject.AddComponent<Spinner>();
            spinner.speed = 70f;
            spinner.bobHeight = 0.6f;
            spinner.bobSpeed = 2.2f;
            if (arrowAsset)
            {
                var arrow = (GameObject)PrefabUtility.InstantiatePrefab(arrowAsset, bob);
                arrow.transform.localScale = Vector3.one * 4f;
                arrow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (var r in arrow.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = M("M_Flag" + ((level - 1) % FiestaPalette.Bunting.Length));
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            var markerNumber = Text3D.Create("Number", bob, level.ToString(), 30f, Color.white, FiestaPalette.Bunting[(level - 1) % FiestaPalette.Bunting.Length], 4, 0.06f, true);
            markerNumber.transform.localPosition = Vector3.up * 2.4f;
            var markerNumberBack = Text3D.Create("NumberBack", bob, level.ToString(), 30f, Color.white, FiestaPalette.Bunting[(level - 1) % FiestaPalette.Bunting.Length], 4, 0.06f, true);
            markerNumberBack.transform.localPosition = Vector3.up * 2.4f;
            markerNumberBack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            entrance.marker = markerRoot;

            BuildThemeProps(root, ground, outward, right, level);
        }

        static void BuildThemeProps(Transform root, Vector3 ground, Vector3 outward, Vector3 right, int level)
        {
            var props = new GameObject("ThemeProps").transform;
            props.SetParent(root, false);
            Vector3 left = ground - right * 2.6f + outward * 0.8f;
            switch (level)
            {
                case 1:
                {
                    var ricePot = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.RicePotPrefab);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 p = left + right * (i * 0.75f - 0.3f) + outward * (i % 2) * 0.5f;
                        GroundAt(p + Vector3.up, out Vector3 g);
                        if (ricePot)
                        {
                            var pot = (GameObject)PrefabUtility.InstantiatePrefab(ricePot, props);
                            pot.transform.position = g + Vector3.up * 0.45f;
                            pot.transform.localScale = Vector3.one * 0.95f;
                        }
                        else
                        {
                            var sack = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                            Object.DestroyImmediate(sack.GetComponent<Collider>());
                            sack.transform.SetParent(props, false);
                            sack.transform.position = g + Vector3.up * 0.45f;
                            sack.transform.localScale = new Vector3(0.6f, 0.45f, 0.5f);
                            sack.GetComponent<Renderer>().sharedMaterial = M("M_Bilao");
                        }
                    }
                    break;
                }
                case 2:
                {
                    for (int i = 0; i < 5; i++)
                    {
                        var coconut = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        Object.DestroyImmediate(coconut.GetComponent<Collider>());
                        coconut.name = "Coconut";
                        coconut.transform.SetParent(props, false);
                        GroundAt(left + right * (i * 0.42f) + outward * (i % 2) * 0.4f + Vector3.up, out Vector3 g);
                        coconut.transform.position = g + Vector3.up * (0.2f + (i == 4 ? 0.33f : 0f));
                        coconut.transform.localScale = new Vector3(0.42f, 0.38f, 0.4f);
                        coconut.GetComponent<Renderer>().sharedMaterial = M("M_Coconut");
                    }
                    var net = MeshFactory.CreateMeshObject("FishingNet", MeshFactory.RoundedSlab(2.4f, 1.6f, 0.03f, 0.2f, 2), M("M_Bilao"), props, true);
                    net.transform.position = ground + right * 2.6f + Vector3.up * 2.9f - outward * 0.3f;
                    net.transform.rotation = Quaternion.LookRotation(-outward) * Quaternion.Euler(-12f, 0f, 0f);
                    break;
                }
                case 3:
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var crate = MeshFactory.CreateMeshObject("Crate", MeshFactory.RoundedSlab(0.7f, 0.5f, 0.6f, 0.04f, 1), M("M_Wood"), props, true);
                        GroundAt(left + right * (i * 0.8f) + Vector3.up, out Vector3 g);
                        crate.transform.position = g + Vector3.up * 0.25f;
                        crate.transform.rotation = Quaternion.LookRotation(outward);
                        Ingredient fruit = i == 1 ? Ingredient.Banana : Ingredient.Mango;
                        var model = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Ingredients/Ingredient_" + fruit + ".prefab");
                        if (!model) continue;
                        for (int k = 0; k < 2; k++)
                        {
                            var item = (GameObject)PrefabUtility.InstantiatePrefab(model, props);
                            item.transform.position = crate.transform.position + Vector3.up * 0.45f + right * (k - 0.5f) * 0.3f;
                            item.transform.localScale = Vector3.one * 0.45f;
                        }
                    }
                    break;
                }
                default:
                {
                    Vector3 a = ground - right * 3.2f + Vector3.up * 3.6f;
                    Vector3 b = ground + right * 3.2f + Vector3.up * 3.6f;
                    Banderitas.Create("FiestaFlags", props, props.InverseTransformPoint(a + outward * 0.8f), props.InverseTransformPoint(b + outward * 0.8f), 0.7f, 0.55f, 0);
                    for (int i = 0; i <= 8; i++)
                    {
                        float t = i / 8f;
                        Vector3 p = Vector3.Lerp(a, b, t) + outward * 0.4f;
                        p.y -= 0.9f * 4f * t * (1f - t);
                        var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        Object.DestroyImmediate(bulb.GetComponent<Collider>());
                        bulb.name = "FiestaBulb";
                        bulb.transform.SetParent(props, false);
                        bulb.transform.position = p;
                        bulb.transform.localScale = Vector3.one * 0.16f;
                        var r = bulb.GetComponent<Renderer>();
                        r.sharedMaterial = M("M_Bulb");
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    break;
                }
            }
        }

        static void BuildExtraSign(Transform root, Vector3 ground, Vector3 outward, Vector3 right, int level)
        {
            var sign = new GameObject("ShortcutSign").transform;
            sign.SetParent(root, false);
            sign.position = ground + right * 1.6f + outward * 0.4f;
            sign.rotation = Quaternion.LookRotation(-outward);
            BambooPole(sign, sign.position, 1.7f);
            var board = MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(1.1f, 0.6f, 0.1f, 0.1f, 2), M("M_Wood"), sign, true);
            board.transform.localPosition = Vector3.up * 1.55f;
            var label = Text3D.Create("Level", sign, "Lv " + level, 4f, FiestaPalette.Yellow, FiestaPalette.Purple, 3, 0.012f, true);
            label.transform.localPosition = new Vector3(0f, 1.55f, -0.08f);
            Banderitas.Create("MiniBunting", root, Vector3.up * 2.2f - Vector3.right * 1.1f, Vector3.up * 2.2f + Vector3.right * 1.1f, 0.3f, 0.3f, 0);
        }

        static void BuildSecretDecor(LevelEntrance entrance, Transform visuals)
        {
            var sparkles = ParticleFactory.IdleSparkle(visuals, new Color(1f, 0.85f, 0.25f));
            sparkles.transform.localPosition = Vector3.up * 1.4f;
            var shape = sparkles.shape;
            shape.radius = 3f;
            var main = sparkles.main;
            main.maxParticles = 60;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            entrance.sparkles = sparkles;
            entrance.lockVisual = null;
            var star = new GameObject("GoldStar").transform;
            star.SetParent(visuals, false);
            star.localPosition = Vector3.up * 3.6f;
            var starMesh = MeshFactory.CreateMeshObject("Star", MeshFactory.Star(0.45f, 0.2f, 0.18f), M("M_Gold"), star, false);
            var spin = star.gameObject.AddComponent<Spinner>();
            spin.speed = 80f;
            spin.bobHeight = 0.2f;
            foreach (Transform child in visuals)
                if (child.name == "Padlock") Object.DestroyImmediate(child.gameObject);
        }

        static GameObject CreateRiddleSign(Transform parent, Vector3 position)
        {
            GroundAt(position + Vector3.up * 2f, out Vector3 ground);
            var sign = new GameObject("RiddleSign");
            sign.transform.SetParent(parent, false);
            sign.transform.position = ground;
            sign.transform.rotation = Quaternion.LookRotation(Vector3.back);
            BambooPole(sign.transform, ground - sign.transform.right * 1.2f, 2.4f);
            BambooPole(sign.transform, ground + sign.transform.right * 1.2f, 2.4f);
            var board = MeshFactory.CreateMeshObject("Board", MeshFactory.RoundedSlab(2.9f, 1.4f, 0.12f, 0.15f, 3), M("M_Wood"), sign.transform, true);
            board.transform.localPosition = Vector3.up * 1.85f;
            var text = Text3D.Create("Riddle", sign.transform, "Where the fiesta lights wait,\nfollow the golden sparkle...\n<size=70%>East, past the last greenhouse.</size>", 2.6f, FiestaPalette.Yellow, FiestaPalette.Ink, 2, 0.01f, true);
            text.SetWrapping(2.7f, 1.3f);
            text.transform.localPosition = new Vector3(0f, 1.88f, -0.1f);
            var glow = ParticleFactory.IdleSparkle(sign.transform, new Color(1f, 0.85f, 0.3f));
            glow.transform.localPosition = Vector3.up * 2.6f;
            sign.SetActive(false);
            return sign;
        }

        static ShopShelf CreateShop(Transform parent, Transform garage)
        {
            if (!garage) return null;
            var bounds = TotalBounds(garage);
            DoorFrame(garage, 88f, out Vector3 door, out Vector3 outward);
            Vector3 front = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) + outward * (Mathf.Abs(outward.z) > 0.5f ? bounds.extents.z + 2.2f : bounds.extents.x + 2.2f);
            GroundAt(front + Vector3.up, out Vector3 ground);
            var shop = new GameObject("HaloHaloShop").transform;
            shop.SetParent(parent, false);
            shop.position = ground;
            shop.rotation = Quaternion.LookRotation(-outward);
            Vector3 right = Vector3.Cross(Vector3.up, outward);

            var counter = MeshFactory.CreateMeshObject("Counter", MeshFactory.RoundedSlab(5.2f, 0.88f, 0.9f, 0.12f, 2), M("M_Wood"), shop, true);
            counter.transform.localPosition = new Vector3(0f, 0.44f, 0.3f);
            counter.AddComponent<BoxCollider>();
            counter.layer = LayerEnvironment;
            var top = MeshFactory.CreateMeshObject("CounterTop", MeshFactory.RoundedSlab(5.4f, 0.12f, 1.1f, 0.05f, 1), M("M_Flag0"), shop, true);
            top.transform.localPosition = new Vector3(0f, 0.94f, 0.3f);
            var shelfBoard = MeshFactory.CreateMeshObject("Shelf", MeshFactory.RoundedSlab(5f, 0.1f, 0.5f, 0.04f, 1), M("M_Wood"), shop, true);
            shelfBoard.transform.localPosition = new Vector3(0f, 1.9f, 1.4f);
            var back = MeshFactory.CreateMeshObject("ShelfBack", MeshFactory.RoundedSlab(5.2f, 2.4f, 0.12f, 0.12f, 2), M("M_Flag4"), shop, true);
            back.transform.localPosition = new Vector3(0f, 2.2f, 1.75f);
            back.AddComponent<BoxCollider>();
            back.layer = LayerEnvironment;
            var shelfRoot = new GameObject("IngredientShelf");
            shelfRoot.transform.SetParent(shop, false);
            shelfRoot.transform.localPosition = new Vector3(0f, 2.15f, 1.35f);
            var shelf = shelfRoot.AddComponent<ShopShelf>();
            shop.gameObject.AddComponent<ClickToDeliver>();
            shelf.spacing = 0.95f;
            shelf.iconSize = 0.5f;

            var sign = MeshFactory.CreateMeshObject("ShopSign", MeshFactory.RoundedSlab(5.6f, 1f, 0.18f, 0.3f, 3), M("M_Flag0"), shop, true);
            sign.transform.localPosition = new Vector3(0f, 3.9f, 1.6f);
            var title = Text3D.Create("Title", shop, "HALO-HALO SHOP", 7f, FiestaPalette.Yellow, FiestaPalette.Purple, 4, 0.02f, true);
            title.transform.localPosition = new Vector3(0f, 3.92f, 1.45f);
            var hint = Text3D.Create("Hint", shop, "Collect all ingredients before the fiesta!", 2.2f, Color.white, FiestaPalette.Ink, 2, 0.008f, true);
            hint.transform.localPosition = new Vector3(0f, 0.5f, -0.22f);
            Banderitas.Create("ShopBunting", shop, new Vector3(-2.9f, 4.6f, 1.2f), new Vector3(2.9f, 4.6f, 1.2f), 0.5f, 0.45f, 0);
            BambooPole(shop, shop.TransformPoint(new Vector3(-2.9f, 0f, 1.2f)), 4.8f);
            BambooPole(shop, shop.TransformPoint(new Vector3(2.9f, 0f, 1.2f)), 4.8f);
            var bowl = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Ingredients/Ingredient_NataDeCoco.prefab");
            if (bowl)
            {
                var glass = (GameObject)PrefabUtility.InstantiatePrefab(bowl, shop);
                glass.transform.localPosition = new Vector3(-1.8f, 1.35f, 0.2f);
                glass.transform.localScale = Vector3.one * 0.6f;
            }
            return shelf;
        }

        static void CreateParkedVespa(Transform parent, Vector3 position)
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.VespaRigPrefab);
            if (!rig) return;
            GroundAt(position + Vector3.up * 2f, out Vector3 ground);
            var vespa = (GameObject)PrefabUtility.InstantiatePrefab(rig, parent);
            PrefabUtility.UnpackPrefabInstance(vespa, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            vespa.name = "ParkedVespaKart";
            vespa.transform.position = ground;
            vespa.transform.rotation = Quaternion.Euler(0f, 120f, 0f);
            var driver = vespa.GetComponentInChildren<SeatedDriver>();
            if (driver) Object.DestroyImmediate(driver.gameObject);
            var visual = vespa.GetComponent<VespaKartVisual>();
            if (visual) Object.DestroyImmediate(visual);
            var box = vespa.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, -0.25f);
            box.size = new Vector3(1.1f, 0.9f, 2.5f);
            vespa.layer = LayerEnvironment;
            vespa.AddComponent<KartColorApplier>(); // the parked Vespa wears the garage color too
        }

        static void CreateHubAnimals(Transform parent, System.Random random, Vector3 center)
        {
            var root = new GameObject("FarmAnimals").transform;
            root.SetParent(parent, false);
            var rooster = new ModelSpec(Level1Assets.Rooster, 0.85f, 1f, "M_Rooster");
            var chicken = new ModelSpec(Level1Assets.Ps1Chicken, 0.6f, 1f, "M_Chicken");
            var carabao = new ModelSpec(Level1Assets.Carabao, 1.7f, 1f);
            Vector3[] spots =
            {
                center + new Vector3(-12f, 0f, -8f), center + new Vector3(10f, 0f, -14f), new Vector3(30f, center.y, 40f), new Vector3(-30f, center.y, 50f),
                new Vector3(-60f, center.y, 70f), new Vector3(70f, center.y, 60f), new Vector3(-120f, center.y, 60f), new Vector3(140f, center.y, 70f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                if (!GroundAt(spots[i] + Vector3.up * 5f, out Vector3 g)) continue;
                var spec = i % 2 == 0 ? rooster : chicken;
                var visual = Place(spec, g, (float)random.NextDouble() * 360f, root);
                if (!visual) continue;
                foreach (var c in visual.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var holder = new GameObject(i % 2 == 0 ? "Rooster" : "Chicken");
                holder.transform.SetParent(root, false);
                holder.transform.position = g;
                visual.transform.SetParent(holder.transform, true);
                var walk = holder.AddComponent<WanderingAnimal>();
                Vector3 offset = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f) * Vector3.forward * 4f;
                walk.pointA = g - offset;
                walk.pointB = g + offset;
                walk.speed = 0.9f;
                walk.visual = visual.transform;
                walk.hopHeight = 0.05f;
                walk.groundLayers = 1 << LayerGround;
            }
            Vector3[] carabaoSpots = { new Vector3(-40f, center.y, 20f), new Vector3(110f, center.y, 30f) };
            foreach (var spot in carabaoSpots)
            {
                if (!GroundAt(spot + Vector3.up * 5f, out Vector3 g)) continue;
                var visual = Place(carabao, g, 0f, root);
                if (!visual) continue;
                foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
                    if (child != visual.transform && child.name != "Cube" && child.GetComponent<Renderer>()) child.gameObject.SetActive(false);
                foreach (var c in visual.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var holder = new GameObject("Carabao");
                holder.transform.SetParent(root, false);
                holder.transform.position = g;
                visual.transform.SetParent(holder.transform, true);
                var walk = holder.AddComponent<WanderingAnimal>();
                walk.pointA = g + Vector3.left * 5f;
                walk.pointB = g + Vector3.right * 5f;
                walk.speed = 0.4f;
                walk.visual = visual.transform;
                walk.hopHeight = 0.01f;
                walk.turnSpeed = 40f;
                walk.pauseMin = 4f;
                walk.pauseMax = 9f;
                walk.groundLayers = 1 << LayerGround;
            }
        }

        static GameObject InstantiateDriver(Transform parent, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.Nalar);
            if (!asset) return null;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            var bounds = TotalBounds(model.transform);
            model.transform.localScale = Vector3.one * (DriverHeight / Mathf.Max(0.1f, bounds.size.y));
            var animator = model.GetComponent<Animator>();
            if (!animator) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Level1Assets.Generated + "/NalarIdle.controller");
            animator.applyRootMotion = false;
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen = true;
            return model;
        }

        static HubPlayer CreateHubPlayer(Transform spawn)
        {
            var playerGo = new GameObject("Player_Nalar");
            playerGo.layer = 2;
            playerGo.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var controller = playerGo.AddComponent<CharacterController>();
            controller.height = CharacterHeightFitter.ChildHeight;
            controller.radius = 0.28f;
            controller.center = Vector3.up * CharacterHeightFitter.ChildHeight * 0.5f;
            controller.stepOffset = PlayerStuckFix.StepOffset;
            controller.slopeLimit = PlayerStuckFix.SlopeLimit;
            controller.skinWidth = PlayerStuckFix.SkinWidth;
            var player = playerGo.AddComponent<HubPlayer>();
            player.groundLayers = ~(1 << NpcLayerIndex());
            playerGo.AddComponent<PlayerStuckFix>();
            player.standingHeight = CharacterHeightFitter.ChildHeight;
            player.crouchHeight = 0.85f;
            player.ledgeClimbHeight = 1.0f;
            var model = InstantiateDriver(playerGo.transform, "Avatar");
            player.visual = model ? model.transform : null;
            if (model)
            {
                var fitter = playerGo.AddComponent<CharacterHeightFitter>();
                fitter.model = model.transform;
                fitter.targetHeight = CharacterHeightFitter.ChildHeight;
                fitter.FitHeight();
            }
            var animatorComponent = playerGo.AddComponent<HubAvatarAnimator>();
            animatorComponent.player = player;
            if (model)
            {
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                animatorComponent.modelRoot = model.transform;
                animatorComponent.animator = model.GetComponent<Animator>();
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (skin.name == "Body") animatorComponent.referenceSkin = skin;
            }
            var dust = new GameObject("LandingDust").AddComponent<LandingDust>();
            dust.transform.SetParent(playerGo.transform, false);
            dust.player = player;
            return player;
        }

        static Rect WalkableArea(Transform map, Rect core)
        {
            Bounds ground = new Bounds();
            bool first = true;
            foreach (var r in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith("SM_Generic_Ground")) continue;
                if (first) { ground = r.bounds; first = false; }
                else ground.Encapsulate(r.bounds);
            }
            if (first) return core;
            float xMin = Mathf.Max(ground.min.x + 6f, core.xMin - 160f);
            float xMax = Mathf.Min(ground.max.x - 6f, core.xMax + 160f);
            float zMin = Mathf.Max(ground.min.z + 6f, core.yMin - 140f);
            float zMax = Mathf.Min(ground.max.z - 6f, core.yMax + 160f);
            return Rect.MinMaxRect(Mathf.Min(xMin, core.xMin), Mathf.Min(zMin, core.yMin), Mathf.Max(xMax, core.xMax), Mathf.Max(zMax, core.yMax));
        }

        public const float TalkRadius = 2.5f;
        const float CrateHeight = 0.5f;

        static void ScaleToHeight(Transform t, Renderer renderer, float height)
        {
            var before = renderer.bounds;
            if (before.size.y < 0.01f || Mathf.Abs(before.size.y - height) < 0.05f) return;
            t.localScale *= height / before.size.y;
            var after = renderer.bounds;
            t.position += Vector3.up * (before.min.y - after.min.y);
        }

        static VillagerNpc CreateNpc(Transform parent, Vector3 position, Vector3 facing, string displayName, bool isNena, Color shirt, Color shorts, int greeting, float height = 1.7f)
        {
            GroundAt(position + Vector3.up * 3f, out Vector3 ground);
            var holder = new GameObject((isNena ? "AlingNena" : "Villager_") + displayName.Replace(" ", ""));
            holder.transform.SetParent(parent, false);
            holder.transform.position = ground;
            holder.transform.rotation = Quaternion.LookRotation(facing.sqrMagnitude > 0.01f ? facing : Vector3.back);
            var model = InstantiateDriver(holder.transform, "Model");
            if (model)
            {
                var hips = FindDeep(model.transform, "mixamorig:Hips");
                if (hips) model.transform.localRotation = Quaternion.Euler(0f, -hips.localEulerAngles.y, 0f);
                var animator = model.GetComponent<Animator>();
                if (animator) animator.cullingMode = AnimatorCullingMode.CullCompletely;
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen = false;
                var fitter = holder.AddComponent<CharacterHeightFitter>();
                fitter.model = model.transform;
                fitter.targetHeight = height;
                fitter.FitHeight();
            }
            var capsule = holder.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up * height * 0.5f;
            capsule.height = height;
            capsule.radius = 0.3f;
            var body = holder.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.constraints = RigidbodyConstraints.FreezeAll;
            holder.layer = NpcLayerIndex();
            var npc = holder.AddComponent<VillagerNpc>();
            holder.AddComponent<ClickToTalk>();
            npc.displayName = displayName;
            npc.isNena = isNena;
            npc.shirtColor = shirt;
            npc.shortsColor = shorts;
            npc.greetingIndex = greeting;
            npc.talkRadius = TalkRadius;
            var anchor = new GameObject("PromptAnchor").transform;
            anchor.SetParent(holder.transform, false);
            anchor.localPosition = Vector3.up * (height + 0.55f);
            npc.promptAnchor = anchor;
            NPCNameTag.Attach(holder, displayName, height + 0.3f, isNena ? FiestaPalette.Yellow : Color.white);
            var portrait = new GameObject("PortraitAnchor").transform;
            portrait.SetParent(holder.transform, false);
            portrait.localPosition = Vector3.up * (height * 0.88f);
            npc.portrait = portrait;
            return npc;
        }

        static StoryCharacter CreateStoryCharacter(Transform parent, string prefabPath, Vector3 position, Vector3 facing, string displayName, bool isNena, out VillagerNpc npc, float height)
        {
            npc = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab)
            {
                Debug.LogWarning("Halo-Halo Rush: story character prefab missing at " + prefabPath);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = displayName.Replace(" ", "");
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.back, Vector3.up));
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var character = go.GetComponent<StoryCharacter>();
            npc = go.AddComponent<VillagerNpc>();
            go.AddComponent<ClickToTalk>();
            npc.displayName = displayName;
            npc.isNena = isNena;
            npc.talkRadius = TalkRadius;
            npc.faceRadius = 7f;
            npc.portrait = character ? character.portraitAnchor : null;
            var fitter = go.GetComponent<CharacterHeightFitter>();
            if (fitter)
            {
                fitter.targetHeight = height;
                fitter.FitHeight();
            }
            var anchor = new GameObject("PromptAnchor").transform;
            anchor.SetParent(go.transform, false);
            anchor.localPosition = Vector3.up * (height + 0.75f);
            npc.promptAnchor = anchor;
            NPCNameTag.Attach(go, displayName, height + 0.3f, FiestaPalette.Yellow);
            return character;
        }

        static void BambooFence(Transform parent, Vector3 from, Vector3 to)
        {
            var root = new GameObject("KawayangBakod").transform;
            root.SetParent(parent, false);
            float length = Vector3.Distance(from, to);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 0.9f));
            for (int i = 0; i <= posts; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)posts);
                if (GroundAt(p + Vector3.up * 2f, out Vector3 g)) p = g;
                BambooPole(root, p - Vector3.up * 0.1f, 1.25f + (i % 2) * 0.1f);
            }
            for (int rail = 0; rail < 2; rail++)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bar.name = "BambooRail";
                Object.DestroyImmediate(bar.GetComponent<Collider>());
                bar.transform.SetParent(root, false);
                Vector3 mid = (from + to) * 0.5f;
                GroundAt(mid + Vector3.up * 2f, out Vector3 g);
                bar.transform.position = new Vector3(mid.x, g.y + 0.45f + rail * 0.45f, mid.z);
                bar.transform.rotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
                bar.transform.localScale = new Vector3(0.09f, length * 0.5f, 0.09f);
                bar.GetComponent<Renderer>().sharedMaterial = M("M_Bamboo");
            }
            var box = root.gameObject.AddComponent<BoxCollider>();
            root.position = Vector3.zero;
            Vector3 center = (from + to) * 0.5f;
            box.center = center + Vector3.up * 0.6f;
            box.size = new Vector3(Mathf.Abs(to.x - from.x) + 0.25f, 1.3f, Mathf.Abs(to.z - from.z) + 0.25f);
            root.gameObject.layer = LayerEnvironment;
        }

        static void Bangka(Transform parent, Vector3 position, Vector3 forward)
        {
            GroundAt(position + Vector3.up * 3f, out Vector3 ground);
            var root = new GameObject("Bangka").transform;
            root.SetParent(parent, false);
            root.position = ground + Vector3.up * 0.25f;
            root.rotation = Quaternion.LookRotation(forward);
            var hull = MeshFactory.CreateMeshObject("Hull", MeshFactory.Star(1f, 0.99f, 0.6f, 24), M("M_Wood"), root, true);
            hull.transform.localScale = new Vector3(0.55f, 0.35f, 2.6f);
            hull.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            hull.transform.localPosition = Vector3.up * 0.2f;
            var stripe = MeshFactory.CreateMeshObject("Stripe", MeshFactory.RoundedSlab(1.05f, 0.12f, 4.6f, 0.05f, 1), M("M_Flag2"), root, false);
            stripe.transform.localPosition = Vector3.up * 0.38f;
            for (int side = -1; side <= 1; side += 2)
            {
                var floatPole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(floatPole.GetComponent<Collider>());
                floatPole.name = "Outrigger";
                floatPole.transform.SetParent(root, false);
                floatPole.transform.localPosition = new Vector3(side * 1.6f, 0.05f, 0f);
                floatPole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                floatPole.transform.localScale = new Vector3(0.14f, 1.8f, 0.14f);
                floatPole.GetComponent<Renderer>().sharedMaterial = M("M_Bamboo");
                for (int k = -1; k <= 1; k += 2)
                {
                    var arm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(arm.GetComponent<Collider>());
                    arm.name = "Katig";
                    arm.transform.SetParent(root, false);
                    arm.transform.localPosition = new Vector3(side * 0.8f, 0.45f, k * 1f);
                    arm.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    arm.transform.localScale = new Vector3(0.07f, 0.85f, 0.07f);
                    arm.GetComponent<Renderer>().sharedMaterial = M("M_Bamboo");
                }
            }
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.25f;
            box.size = new Vector3(1.2f, 0.6f, 4.8f);
            root.gameObject.layer = LayerEnvironment;
        }

        static DiscoveryItem CreateDiscovery(Transform parent, Vector3 position, int index, string itemName, System.Func<Transform, GameObject> makeVisual)
        {
            if (!GroundAt(position + Vector3.up * 20f, out Vector3 ground)) return null;
            var root = new GameObject("Discovery_" + index + "_" + itemName.Replace(" ", ""));
            root.transform.SetParent(parent, false);
            root.transform.position = ground;
            var item = root.AddComponent<DiscoveryItem>();
            item.index = index;
            item.itemName = itemName;
            var holder = new GameObject("Visual").transform;
            holder.SetParent(root.transform, false);
            holder.localPosition = Vector3.up * 0.9f;
            var visual = makeVisual(holder);
            if (visual)
            {
                visual.transform.SetParent(holder, true);
                foreach (var c in visual.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (var r in visual.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            item.visual = holder;
            var sparkle = ParticleFactory.IdleSparkle(holder, new Color(1f, 0.86f, 0.4f));
            var shape = sparkle.shape;
            shape.radius = 0.5f;
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(holder, false);
            light.type = LightType.Point;
            light.range = 3.5f;
            light.intensity = 1.5f;
            light.color = new Color(1f, 0.85f, 0.45f);
            light.shadows = LightShadows.None;
            item.glow = light;
            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.3f;
            trigger.center = Vector3.up * 0.9f;
            return item;
        }

        static GameObject ModelVisual(Transform holder, string path, float size)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder);
            go.transform.localPosition = Vector3.zero;
            var b = TotalBounds(go.transform);
            float extent = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (extent > 0.0001f) go.transform.localScale *= size / extent;
            b = TotalBounds(go.transform);
            go.transform.position += holder.position - b.center;
            return go;
        }

        static GameObject MeshVisual(Transform holder, Mesh mesh, Material material, Vector3 scale)
        {
            var go = MeshFactory.CreateMeshObject("Mesh", mesh, material, holder, false);
            go.transform.localScale = scale;
            return go;
        }

        static StoryDirector CreateStory(Transform parent, ShopShelf shelf, Transform spawn, List<LevelEntrance> entrances, System.Random random)
        {
            var storyGo = new GameObject("StoryDirector");
            var story = storyGo.AddComponent<StoryDirector>();
            var npcRoot = new GameObject("Villagers").transform;
            npcRoot.SetParent(parent, false);

            if (shelf)
            {
                var shop = shelf.transform.parent;
                Vector3 front = -shop.forward;
                Vector3 nenaPos = shop.position + shop.right * 1.35f - front * 0.88f;
                // Bigger than the other grown-ups so she doesn't look tiny behind the 1 m counter (see NenaShopHeight).
                story.tita = CreateStoryCharacter(npcRoot, Level1Assets.TitaPrefab, nenaPos, front, StoryObjectives.NenaName, true, out var nenaNpc, CharacterHeightFitter.NenaShopHeight);
                story.nena = nenaNpc;
                if (!story.nena)
                {
                    Vector3 besidePos = shop.position + shop.right * 3.4f + front * 0.6f;
                    story.nena = CreateNpc(npcRoot, besidePos, front, StoryObjectives.NenaName, true, new Color(1f, 0.55f, 0.75f), new Color(0.55f, 0.35f, 0.75f), 0, CharacterHeightFitter.TitaHeight);
                }
                story.shopFocus = shop;
                var spot = new GameObject("DessertSpot").transform;
                spot.SetParent(shop, false);
                spot.localPosition = new Vector3(0.6f, 1.0f, 0.3f);
                story.dessertSpot = spot;
            }

            var villagers = new (Vector3 pos, string name, Color shirt, Color shorts, float height)[]
            {
                (new Vector3(-22f, 0f, 86f), "Mang Tonyo", new Color(0.35f, 0.65f, 1f), new Color(0.3f, 0.3f, 0.35f), 1.70f),
                (new Vector3(34f, 0f, 46f), "Lola Pacing", new Color(1f, 0.85f, 0.4f), new Color(0.6f, 0.3f, 0.5f), 1.55f),
                (new Vector3(-48f, 0f, 104f), "Kuya Jun", new Color(0.4f, 0.85f, 0.45f), new Color(0.25f, 0.35f, 0.6f), 1.75f),
                (new Vector3(-118f, 0f, 80f), "Ate Liza", new Color(0.85f, 0.45f, 1f), new Color(0.95f, 0.95f, 0.95f), 1.60f),
                (new Vector3(122f, 0f, 76f), "Tatay Ben", new Color(1f, 0.5f, 0.3f), new Color(0.35f, 0.25f, 0.2f), 1.72f)
            };
            float y = spawn.position.y;
            LevelEntrance firstEntrance = null;
            foreach (var e in entrances) if (e && e.kind == EntranceKind.Main && e.levelNumber == 1) firstEntrance = e;
            Vector3 firstDoor = firstEntrance ? firstEntrance.DoorPosition : spawn.position + spawn.forward * 25f;
            Vector3 trail = firstDoor - spawn.position;
            trail.y = 0f;
            Vector3 trailPoint = spawn.position + trail * 0.45f;
            Vector3 titoSpot = trailPoint + Vector3.Cross(Vector3.up, trail.normalized) * 3.2f;
            GroundAt(titoSpot + Vector3.up * 6f, out Vector3 titoGround);
            Vector3 titoFacing = trailPoint - titoSpot;
            titoFacing.y = 0f;
            story.tito = CreateStoryCharacter(npcRoot, Level1Assets.TitoPrefab, titoGround, titoFacing, StoryObjectives.TitoName, false, out var titoNpc, CharacterHeightFitter.TitoHeight);
            story.titoNpc = titoNpc;
            for (int i = 0; i < villagers.Length; i++)
            {
                var v = villagers[i];
                Vector3 pos = new Vector3(v.pos.x, y, v.pos.z);
                Vector3 facing = new Vector3(spawn.position.x - pos.x, 0f, 0f).normalized;
                if (facing.sqrMagnitude < 0.01f) facing = Vector3.back;
                story.villagers.Add(CreateNpc(npcRoot, pos, facing, v.name, false, v.shirt, v.shorts, i + 1, v.height));
            }

            foreach (var e in entrances)
            {
                if (e.kind != EntranceKind.Main) continue;
                Vector3 outward = -e.transform.forward;
                Vector3 right = Vector3.Cross(Vector3.up, outward);
                if (e.levelNumber == 1) BambooFence(parent, e.transform.position + outward * 2.5f - right * 7.5f, e.transform.position + outward * 2.5f - right * 3.8f);
                if (e.levelNumber == 2) Bangka(parent, e.transform.position + outward * 6f + right * 5f, right);
            }

            var itemsRoot = new GameObject("Discoveries").transform;
            itemsRoot.SetParent(parent, false);
            var plan = new (Vector3 pos, string name, int kind)[]
            {
                (new Vector3(-250f, y, 40f), "Sako ng Bigas", 0),
                (new Vector3(-205f, y, 122f), "Niyog", 1),
                (new Vector3(-160f, y, 72f), "Banderita", 2),
                (new Vector3(-92f, y, 8f), "Gintong Pinipig", 3),
                (new Vector3(-60f, y, 136f), "Parol", 4),
                (new Vector3(-6f, y, 122f), "Hinog na Mangga", 5),
                (new Vector3(42f, y, 136f), "Ube", 6),
                (new Vector3(76f, y, 62f), "Saging na Saba", 7),
                (new Vector3(130f, y, 112f), "Kawayan", 8),
                (new Vector3(160f, y, 14f), "Lumang Sombrero", 9),
                (new Vector3(204f, y, 92f), "Niyog sa Dulo", 10),
                (new Vector3(-30f, y, -12f), "Sako ng Bigas sa Bukid", 11)
            };
            string ricePot = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.RicePotPrefab) ? Level1Assets.RicePotPrefab : PrefabsDir + "/Ingredients/Ingredient_Pinipig.prefab";
            for (int i = 0; i < plan.Length; i++)
            {
                var entry = plan[i];
                System.Func<Transform, GameObject> maker;
                switch (entry.kind % 8)
                {
                    case 0: maker = h => ModelVisual(h, ricePot, 0.8f); break;
                    case 1: maker = h => MeshVisual(h, CoconutMesh(), M("M_Coconut"), Vector3.one * 0.45f); break;
                    case 2: maker = h => MeshVisual(h, MeshFactory.Pennant(0.6f, 0.75f, 0.05f), M("M_Flag" + (i % FiestaPalette.Bunting.Length)), Vector3.one); break;
                    case 3: maker = h => ModelVisual(h, PrefabsDir + "/Ingredients/Ingredient_Pinipig.prefab", 0.7f); break;
                    case 4: maker = h => MeshVisual(h, MeshFactory.Star(0.45f, 0.22f, 0.18f), M("M_Gold"), Vector3.one); break;
                    case 5: maker = h => ModelVisual(h, PrefabsDir + "/Ingredients/Ingredient_Mango.prefab", 0.6f); break;
                    case 6: maker = h => ModelVisual(h, PrefabsDir + "/Ingredients/Ingredient_Ube.prefab", 0.7f); break;
                    default: maker = h => ModelVisual(h, PrefabsDir + "/Ingredients/Ingredient_Banana.prefab", 0.7f); break;
                }
                if (entry.name == "Kawayan") maker = h => MeshVisual(h, MeshFactory.RoundedSlab(0.14f, 1.1f, 0.14f, 0.06f, 2), M("M_Bamboo"), Vector3.one);
                if (entry.name == "Lumang Sombrero") maker = h => ModelVisual(h, "Assets/ModAssets/Prefabs/Hat Prefabs/TopHat.prefab", 0.6f);
                var item = CreateDiscovery(itemsRoot, entry.pos, i, entry.name, maker);
                if (item) story.items.Add(item);
            }
            return story;
        }

        static Mesh coconutMesh;

        static Mesh CoconutMesh()
        {
            if (coconutMesh) return coconutMesh;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coconutMesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return coconutMesh;
        }
    }
}
