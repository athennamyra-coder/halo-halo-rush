using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        [MenuItem("Halo-Halo Rush/Rebuild Main Menu Scene", priority = 22)]
        public static void RebuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                BuildMainMenuScene();
                ConfigureBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        public static void BuildMainMenuScene()
        {
            Progress("Building main menu", 0.38f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var random = new System.Random(9);
            SetupEnvironment(scene, new Color(0.34f, 0.58f, 0.96f), new Color(1f, 0.84f, 0.72f), new Color(1f, 0.9f, 0.75f), new Vector3(35f, -30f, 0f), new Color(0.96f, 0.86f, 0.8f), "M_SkyMenu", 40f, 260f);

            var world = new GameObject("FiestaPlaza").transform;
            Ground(world, Vector3.zero, 260f);
            Horizon(world, Vector3.zero, 230f, new Color(0.58f, 0.78f, 0.45f));
            Clouds(world, Vector3.zero, 120f, random, 8);

            var stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stage.name = "Stage";
            stage.transform.SetParent(world, false);
            stage.transform.localScale = new Vector3(7f, 0.18f, 7f);
            stage.transform.position = new Vector3(0f, 0.18f, 0f);
            stage.GetComponent<MeshRenderer>().sharedMaterial = M("M_Stage");
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "StageRim";
            rim.transform.SetParent(world, false);
            rim.transform.localScale = new Vector3(7.5f, 0.12f, 7.5f);
            rim.transform.position = new Vector3(0f, 0.1f, 0f);
            rim.GetComponent<MeshRenderer>().sharedMaterial = M("M_Flag0");

            var turntable = new GameObject("Turntable").transform;
            turntable.SetParent(world, false);
            turntable.position = new Vector3(0f, 0.36f, 0f);
            var spinner = turntable.gameObject.AddComponent<Spinner>();
            spinner.speed = 18f;
            spinner.bobHeight = 0f;
            CreateShowcaseVespa(turntable);

            for (int i = 0; i < IngredientInfo.Count; i++)
            {
                float angle = (i / (float)IngredientInfo.Count) * Mathf.PI * 2f + 0.3f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 6.2f, 0.36f, Mathf.Sin(angle) * 6.2f);
                var podium = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                podium.name = "Podium_" + (Ingredient)i;
                podium.transform.SetParent(world, false);
                podium.transform.position = position + Vector3.up * 0.45f;
                podium.transform.localScale = new Vector3(1.1f, 0.45f, 1.1f);
                podium.GetComponent<MeshRenderer>().sharedMaterial = M("M_Flag" + (i % FiestaPalette.Bunting.Length));
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Ingredients/Ingredient_" + (Ingredient)i + ".prefab");
                if (!model) continue;
                var holder = new GameObject("Showcase_" + (Ingredient)i).transform;
                holder.SetParent(world, false);
                holder.position = position + Vector3.up * 1.35f;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
                instance.transform.localScale = Vector3.one * 1.3f;
                var spin = holder.gameObject.AddComponent<Spinner>();
                spin.speed = 50f;
                spin.bobHeight = 0.18f;
            }

            for (int i = 0; i < 6; i++)
            {
                float a0 = i / 6f * Mathf.PI * 2f;
                float a1 = (i + 2) / 6f * Mathf.PI * 2f;
                Vector3 from = new Vector3(Mathf.Cos(a0) * 9f, 6.5f, Mathf.Sin(a0) * 9f);
                Vector3 to = new Vector3(Mathf.Cos(a1) * 9f, 6.5f, Mathf.Sin(a1) * 9f);
                BambooPole(world, new Vector3(from.x, 0f, from.z), 6.8f);
                Banderitas.Create("PlazaBunting" + i, world, from, to, 2.2f, 0.8f, 0);
            }

            var props = new ModelSpec[] { W(NipaHut, 2f), W(PalmTree, 3f), W(FlowerBush, 3f), W(TreeRound, 2f), Rooster, Chicken, Lollipop, Rocks };
            int placed = 0;
            int attempts = 0;
            var spots = new System.Collections.Generic.List<Vector3>();
            while (placed < 46 && attempts < 600)
            {
                attempts++;
                var spec = Pick(props, random);
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = 11f + (float)random.NextDouble() * 38f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                bool blocked = false;
                foreach (var s in spots) if ((s - position).sqrMagnitude < 16f) { blocked = true; break; }
                if (blocked) continue;
                float yaw = spec == NipaHut ? Quaternion.LookRotation(-position).eulerAngles.y : (float)random.NextDouble() * 360f;
                var go = Place(spec, position, yaw, world, 0.85f + (float)random.NextDouble() * 0.3f);
                if (!go) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                if (spec == PalmTree) go.AddComponent<Sway>().angle = 1.2f;
                else SetStatic(go);
                spots.Add(position);
                placed++;
            }

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 600f;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            camGo.transform.position = new Vector3(0f, 4.2f, -11f);
            camGo.transform.LookAt(new Vector3(0f, 1.6f, 0f));

            var orbit = new GameObject("OrbitCenter").transform;
            orbit.position = new Vector3(0f, 0f, 0f);

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();

            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas));
            MenuOverlay.Configure(canvasGo);
            var overlay = canvasGo.AddComponent<MenuOverlay>();

            var menuGo = new GameObject("MainMenu3D");
            var menu = menuGo.AddComponent<MainMenu3D>();
            menu.menuCamera = cam;
            menu.orbitCenter = orbit;
            menu.overlay = overlay;

            var ambient = new GameObject("AmbientParticles").AddComponent<AmbientFollower>();
            ambient.leaves = true;
            ambient.pollen = true;

            BakeReflections(LevelCatalog.MainMenuScene, Vector3.zero, new Vector3(200f, 60f, 200f));
            PersistMeshes(LevelCatalog.MainMenuScene);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + LevelCatalog.MainMenuScene + ".unity");
        }

        static void CreateShowcaseVespa(Transform turntable)
        {
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.VespaRigPrefab);
            if (!rigAsset)
            {
                Debug.LogWarning("Halo-Halo Rush: VespaKartRig prefab missing. Run Halo-Halo Rush > Rebuild Level 1 first.");
                return;
            }
            var vespa = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset, turntable);
            PrefabUtility.UnpackPrefabInstance(vespa, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            vespa.name = "ShowcaseVespaKart";
            vespa.transform.localPosition = Vector3.zero;
            vespa.transform.localRotation = Quaternion.identity;
            vespa.transform.localScale = Vector3.one * 1.35f;
            foreach (var collider in vespa.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var renderer in vespa.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = ShadowCastingMode.On;
            vespa.AddComponent<KartColorApplier>(); // shows the garage color, repaints on "Gamitin"
        }
    }
}
