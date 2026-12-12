using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        const string Karting = "Assets/Karting/";
        const string Mod = "Assets/ModAssets/";

        const int LayerGround = 9;
        const int LayerEnvironment = 10;
        const int LayerTrack = 11;

        public class ModelSpec
        {
            public string path;
            public float height;
            public float weight;
            public string material;
            public bool collider = true;
            public float yaw = -1f;

            public ModelSpec(string path, float height, float weight = 1f, string material = null, bool collider = true)
            {
                this.path = path;
                this.height = height;
                this.weight = weight;
                this.material = material;
                this.collider = collider;
            }
        }

        static readonly ModelSpec NipaHut = new ModelSpec(Mod + "Models/Baryo/NipaHut/building_nipa_hut.obj", 7f, 2f, "M_NipaHut");
        static readonly ModelSpec PalmTree = new ModelSpec(Mod + "Models/NatureProps/PalmTree.fbx", 10f, 3f);
        static readonly ModelSpec FlowerBush = new ModelSpec(Mod + "Models/NatureProps/FlowerBush.fbx", 1.6f, 3f, null, false);
        static readonly ModelSpec TreeRound = new ModelSpec(Karting + "Prefabs/Environment/TreeRound.prefab", 8.5f, 3f);
        static readonly ModelSpec TreeBox = new ModelSpec(Karting + "Prefabs/Environment/TreeBox.prefab", 10f, 2f);
        static readonly ModelSpec FirTree = new ModelSpec(Mod + "Models/NatureProps/FirTree.fbx", 9f, 4f);
        static readonly ModelSpec Rooster = new ModelSpec(Mod + "Models/Baryo/Rooster/Chicken2.obj", 0.9f, 1f, "M_Rooster", false);
        static readonly ModelSpec Chicken = new ModelSpec(Mod + "Models/Baryo/Chicken/TheChicken.fbx", 0.65f, 1f, "M_Chicken", false);
        static readonly ModelSpec Rocks = new ModelSpec(Mod + "Models/Baryo/Rocks/RocksStylized.fbx", 1.6f, 1.5f, "M_Rocks");
        static readonly ModelSpec StoneRound = new ModelSpec(Karting + "Prefabs/Environment/StoneRound.prefab", 1.1f, 1f);
        static readonly ModelSpec FallenTree = new ModelSpec(Mod + "Models/NatureProps/FallenTree.fbx", 1.6f, 1f);
        static readonly ModelSpec Mushroom = new ModelSpec(Mod + "Models/NatureProps/Mushroom.fbx", 2.2f, 2f);
        static readonly ModelSpec Crystal = new ModelSpec(Mod + "Models/SpaceProps/Crystal.fbx", 3f, 2f);
        static readonly ModelSpec Lollipop = new ModelSpec(Mod + "Models/FoodProps/Lollipop.fbx", 3.2f, 2f);
        static readonly ModelSpec Donut = new ModelSpec(Mod + "Models/FoodProps/Donut.fbx", 1.2f, 1f);
        static readonly ModelSpec Cookie = new ModelSpec(Mod + "Models/FoodProps/Cookie.fbx", 0.9f, 1f);
        static readonly ModelSpec GummyBear = new ModelSpec(Mod + "Models/FoodProps/GummyBear.fbx", 3f, 1f);
        static readonly ModelSpec BuildingShort = new ModelSpec(Karting + "Prefabs/Environment/BuildingShort.prefab", 8f, 2f);
        static readonly ModelSpec BuildingMedium = new ModelSpec(Karting + "Prefabs/Environment/BuildingMedium.prefab", 13f, 1f);
        static readonly ModelSpec Pillar = new ModelSpec(Mod + "Models/AncientProps/Pillar.fbx", 6.5f, 1f);
        static readonly ModelSpec Cloud = new ModelSpec(Karting + "Prefabs/Environment/Cloud.prefab", 14f, 1f, null, false);

        static ModelSpec[] SceneryFor(Theme theme)
        {
            switch (theme)
            {
                case Theme.Baryo: return new[] { NipaHut, PalmTree, FlowerBush, TreeRound, Rooster, Chicken, Rocks };
                case Theme.Niyugan: return new[] { W(PalmTree, 7f), FlowerBush, W(NipaHut, 1f), Rocks, Chicken };
                case Theme.Manggahan: return new[] { W(TreeRound, 6f), TreeBox, FlowerBush, W(NipaHut, 1f), Rooster, Rocks };
                case Theme.UbeHills: return new[] { FirTree, Crystal, Mushroom, W(Rocks, 2f), FlowerBush };
                default: return new[] { BuildingShort, BuildingMedium, PalmTree, Lollipop, Donut, GummyBear, NipaHut, FlowerBush };
            }
        }

        static ModelSpec[] ObstaclesFor(Theme theme)
        {
            switch (theme)
            {
                case Theme.Baryo: return new[] { Sized(Rocks, 1.2f), Sized(FallenTree, 1.4f), Sized(StoneRound, 1.0f) };
                case Theme.Niyugan: return new[] { Sized(FallenTree, 1.4f), Sized(Rocks, 1.2f), Sized(StoneRound, 1.0f) };
                case Theme.Manggahan: return new[] { Sized(FallenTree, 1.4f), Sized(Rocks, 1.2f), Sized(Mushroom, 1.6f) };
                case Theme.UbeHills: return new[] { Sized(Crystal, 1.6f), Sized(Rocks, 1.3f), Sized(Mushroom, 1.5f) };
                default: return new[] { Sized(GummyBear, 1.6f), Sized(Donut, 1.0f), Sized(Cookie, 0.9f), Sized(Lollipop, 1.9f) };
            }
        }

        static ModelSpec W(ModelSpec spec, float weight) => new ModelSpec(spec.path, spec.height, weight, spec.material, spec.collider);

        static ModelSpec Sized(ModelSpec spec, float height) => new ModelSpec(spec.path, height, 1f, spec.material, true);

        static Bounds RendererBounds(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        static GameObject Place(ModelSpec spec, Vector3 groundPosition, float yaw, Transform parent, float scaleJitter = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(spec.path);
            if (!asset) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.position = Vector3.zero;
            var bounds = RendererBounds(go);
            if (bounds.size.y > 0.0001f) go.transform.localScale *= spec.height * scaleJitter / bounds.size.y;
            bounds = RendererBounds(go);
            go.transform.position = groundPosition + new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            if (!string.IsNullOrEmpty(spec.material))
            {
                var material = M(spec.material);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var shared = r.sharedMaterials;
                    for (int i = 0; i < shared.Length; i++) shared[i] = material;
                    r.sharedMaterials = shared;
                }
            }
            return go;
        }

        static void AddBoxCollider(GameObject go, float shrink, int layer)
        {
            foreach (var existing in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(existing);
            var bounds = RendererBounds(go);
            var box = go.AddComponent<BoxCollider>();
            Vector3 lossy = go.transform.lossyScale;
            Vector3 localCenter = go.transform.InverseTransformPoint(bounds.center);
            Vector3 size = Quaternion.Inverse(go.transform.rotation) * bounds.size;
            size = new Vector3(Mathf.Abs(size.x) / lossy.x, Mathf.Abs(size.y) / lossy.y, Mathf.Abs(size.z) / lossy.z);
            box.center = localCenter;
            box.size = new Vector3(size.x * shrink, size.y, size.z * shrink);
            go.layer = layer;
        }

        static void SetStatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        static ModelSpec Pick(ModelSpec[] specs, System.Random random)
        {
            float total = 0f;
            foreach (var s in specs) total += s.weight;
            float roll = (float)random.NextDouble() * total;
            foreach (var s in specs)
            {
                roll -= s.weight;
                if (roll <= 0f) return s;
            }
            return specs[specs.Length - 1];
        }

        static void SetupEnvironment(Scene scene, Color skyTop, Color horizon, Color sunColor, Vector3 sunEuler, Color fog, string skyName, float fogStart, float fogEnd)
        {
            var sky = M(skyName);
            ConfigureSky(sky, skyTop, horizon, sunColor, sunEuler, 0.42f);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(skyTop, Color.white, 0.25f) * 0.95f;
            RenderSettings.ambientEquatorColor = Color.Lerp(horizon, Color.white, 0.15f) * 0.75f;
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.38f, 0.3f) * 0.6f;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.7f;

            var sunGo = new GameObject("Sun");
            sunGo.transform.rotation = Quaternion.Euler(sunEuler);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = sunColor;
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;
            var sunData = sunGo.AddComponent<UniversalAdditionalLightData>();
            sunData.softShadowQuality = SoftShadowQuality.Medium;
            RenderSettings.sun = sun;

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = Profile();

            var lightingSettings = new LightingSettings
            {
                bakedGI = false,
                realtimeGI = false,
                autoGenerate = false
            };
            Lightmapping.lightingSettings = lightingSettings;
        }

        static void BakeReflections(string sceneName, Vector3 center, Vector3 size)
        {
            var probeGo = new GameObject("ReflectionProbe");
            probeGo.transform.position = center + Vector3.up * 6f;
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = size;
            probe.resolution = 128;
            probe.intensity = 0.8f;
            probe.boxProjection = false;
            string folder = ScenesDir + "/" + sceneName;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(ScenesDir, sceneName);
            Lightmapping.BakeReflectionProbe(probe, folder + "/ReflectionProbe.exr");
        }

        static GameObject Ground(Transform parent, Vector3 center, float size)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Karting + "Art/Models/GroundPlane.fbx");
            var ground = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            ground.name = "Ground";
            float scale = size / 157.27f;
            ground.transform.position = new Vector3(center.x, 0f, center.z);
            ground.transform.localScale = Vector3.one * scale;
            var grass = M("M_Grass");
            grass.SetTextureScale("_BaseMap", new Vector2(size / 6f, size / 6f));
            foreach (var r in ground.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = grass;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var mf in ground.GetComponentsInChildren<MeshFilter>())
            {
                var collider = mf.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mf.sharedMesh;
                mf.gameObject.layer = LayerGround;
            }
            ground.layer = LayerGround;
            SetStatic(ground);
            return ground;
        }

        static void Horizon(Transform parent, Vector3 center, float size, Color tint)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Karting + "Art/Models/Horizon.FBX");
            if (!asset) return;
            var horizon = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            horizon.name = "HorizonHills";
            float scale = size / 141.77f;
            horizon.transform.position = new Vector3(center.x, -1f, center.z);
            horizon.transform.localScale = new Vector3(scale, scale * 0.9f, scale);
            string name = "M_Hills_" + ColorUtility.ToHtmlStringRGB(tint);
            var hills = M(name);
            if (!hills) hills = Lit(name, tint, 0.1f, 0f, T("T_Grass"), new Vector2(20f, 6f));
            foreach (var r in horizon.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = hills;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            SetStatic(horizon);
        }

        static void Clouds(Transform parent, Vector3 center, float radius, System.Random random, int count)
        {
            var cloudMaterial = M("M_Cloud");
            if (!cloudMaterial) cloudMaterial = Lit("M_Cloud", new Color(1f, 0.98f, 0.96f), 0.05f, 0f, null, null, new Color(0.25f, 0.24f, 0.26f));
            for (int i = 0; i < count; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = radius * (0.6f + (float)random.NextDouble() * 0.6f);
                Vector3 position = center + new Vector3(Mathf.Cos(angle) * distance, 55f + (float)random.NextDouble() * 35f, Mathf.Sin(angle) * distance);
                var spec = new ModelSpec(Cloud.path, 10f + (float)random.NextDouble() * 10f, 1f, null, false);
                var cloud = Place(spec, position, (float)random.NextDouble() * 360f, parent);
                if (!cloud) continue;
                foreach (var r in cloud.GetComponentsInChildren<MeshRenderer>())
                {
                    r.sharedMaterial = cloudMaterial;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                SetStatic(cloud);
            }
        }

        static GameObject BambooPole(Transform parent, Vector3 basePosition, float height)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "BambooPole";
            pole.transform.SetParent(parent, false);
            pole.transform.position = basePosition + Vector3.up * height * 0.5f;
            pole.transform.localScale = new Vector3(0.22f, height * 0.5f, 0.22f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = M("M_Bamboo");
            var capsule = pole.GetComponent<CapsuleCollider>();
            if (capsule) Object.DestroyImmediate(capsule);
            var collider = pole.AddComponent<CapsuleCollider>();
            collider.radius = 0.5f;
            collider.height = 2f;
            pole.layer = LayerEnvironment;
            SetStatic(pole);
            return pole;
        }

        static void BuntingAcross(Transform parent, Vector3 center, Vector3 right, float halfSpan, float height)
        {
            Vector3 left = center - right * halfSpan;
            Vector3 rightPoint = center + right * halfSpan;
            BambooPole(parent, new Vector3(left.x, 0f, left.z) + Vector3.up * Mathf.Min(0f, center.y), height + Mathf.Max(0f, center.y));
            BambooPole(parent, new Vector3(rightPoint.x, 0f, rightPoint.z) + Vector3.up * Mathf.Min(0f, center.y), height + Mathf.Max(0f, center.y));
            float top = Mathf.Max(0f, center.y) + height - 0.3f;
            var from = new Vector3(left.x, top, left.z);
            var to = new Vector3(rightPoint.x, top, rightPoint.z);
            var bunting = Banderitas.Create("Banderitas", parent, from, to, 1.2f, 0.7f, 0);
            for (int i = 0; i < 2; i++)
            {
                Vector3 offset = Vector3.Cross(right, Vector3.up) * (i == 0 ? 0.4f : -0.4f);
                var extra = Banderitas.Create("BanderitasB", parent, from + offset + Vector3.down * 0.5f, to + offset + Vector3.down * 0.5f, 1.6f, 0.55f, 0);
                extra.transform.SetParent(bunting.transform, true);
            }
        }
    }
}
