using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    /// <summary>
    /// The shared finish line prefab (Assets/HaloHalo/Prefabs/FinishLine.prefab) and the tools that place it.
    ///
    /// The prefab = FinishLine (the trigger script that ends the race through LevelManager) + its BoxCollider trigger
    /// + FinishGate (the look). Level 1 uses it in the "KartingArch" style (same look as before), Level 2 in the
    /// beach "Bamboo" style. The level builders call <see cref="PlaceOnPath"/> / <see cref="PlaceLevel2"/>, and the menu
    /// "Halo-Halo Rush/Finish Line/Use Finish Line Prefab In Level 1 + 2" swaps the prefab into the saved scenes
    /// without a full rebuild.
    /// </summary>
    public static class FinishLineSetup
    {
        public const string PrefabPath = "Assets/HaloHalo/Prefabs/FinishLine.prefab";
        const string ArtFolder = "Assets/HaloHalo/Art/FinishLine";
        const string CheckerTexturePath = ArtFolder + "/T_FinishChecker.png";
        const string CheckerMaterialPath = ArtFolder + "/M_FinishChecker.mat";
        const string ArchPath = "Assets/Karting/Prefabs/Props/StartFinishLine.prefab";
        const string MaterialsDir = "Assets/HaloHalo/Materials";
        const string Level1Scene = "Assets/HaloHalo/Scenes/Level1_Baryo.unity";
        const string Level2Scene = "Assets/HaloHalo/Scenes/Level2_Niyugan.unity";

        /// <summary>
        /// Level 2 (Baybayin) is out-and-back, so the race ends where it began. Its finish stands this many metres from
        /// the start of the road and faces the way home: after the last checkpoint (about 78 m) and before the start
        /// banner (20 m). Karts leaving the start pass through it backwards, which FinishLine ignores.
        /// </summary>
        public const float Level2FinishDistance = 38f;

        // ---------- Menu ----------

        [MenuItem("Halo-Halo Rush/Finish Line/Use Finish Line Prefab In Level 1 + 2")]
        public static void ApplyToLevels()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Finish line", "Stop Play mode first.", "OK");
                return;
            }
            string report = ApplyLevel1() + "\n" + ApplyLevel2();
            Debug.Log("[FinishLine] " + report);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Finish line", report, "OK");
        }

        /// <summary>Replaces Level 1's hand-built finish (arch + banner + banderitas) with the prefab at the same spot.</summary>
        public static string ApplyLevel1()
        {
            return EditScene(Level1Scene, scene =>
            {
                var old = FindFinish(scene);
                if (!old) return "Level 1: no finish line found.";
                if (old.GetComponent<FinishGate>()) return "Level 1: already uses the finish line prefab.";
                var t = old.transform;
                var box = old.GetComponent<BoxCollider>();
                float width = box ? box.size.x * Mathf.Abs(t.lossyScale.x) : 10f;
                Vector3 position = t.position;
                Vector3 forward = t.forward;
                var parent = t.parent;
                RemoveOldFinish(old);
                var gate = Place(parent, position, forward, width, FinishGate.Style.KartingArch);
                return "Level 1: finish line is now the prefab (same place, " + gate.width.ToString("F1") + " m wide).";
            });
        }

        /// <summary>Removes Level 2's old finish (near the start, facing the wrong way) and places the beach finish on the way back.</summary>
        public static string ApplyLevel2()
        {
            return EditScene(Level2Scene, scene =>
            {
                TrackPath path = null;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var p in root.GetComponentsInChildren<TrackPath>(true))
                        if (p.transform.parent && p.transform.parent.name == "Gameplay") path = p;
                if (!path) return "Level 2: no Gameplay/TrackPath found.";
                path.Rebuild();
                var old = FindFinish(scene);
                Transform parent = old ? old.transform.parent : path.transform.parent;
                if (old) RemoveOldFinish(old);
                // The route runs out and back over the same road: the point d metres from the start, on the way back,
                // is (length - d) along the full route.
                Vector3 position = path.Sample(path.Length - Level2FinishDistance, out Vector3 forward);
                var gate = Place(parent, position, forward, path.roadHalfWidth * 2f + 2.6f, FinishGate.Style.Bamboo);
                return "Level 2: beach finish line placed " + Level2FinishDistance + " m from the start, facing home, " + gate.width.ToString("F1") + " m wide.";
            });
        }

        // ---------- Placing ----------

        /// <summary>Builder helper: a finish line at <paramref name="distance"/> along a path, facing along it.</summary>
        public static FinishGate PlaceOnPath(Transform parent, TrackPath path, float distance, float halfWidth, FinishGate.Style style)
        {
            Vector3 position = path.Sample(distance, out Vector3 forward);
            return Place(parent, position, forward, halfWidth * 2f + 2.6f, style);
        }

        /// <summary>Builder helper for Level 2: <paramref name="outbound"/> runs away from the start, the finish faces back home.</summary>
        public static FinishGate PlaceLevel2(Transform parent, TrackPath outbound, float halfWidth)
        {
            Vector3 position = outbound.Sample(Level2FinishDistance, out Vector3 forward);
            return Place(parent, position, -forward, halfWidth * 2f + 2.6f, FinishGate.Style.Bamboo);
        }

        public static FinishGate Place(Transform parent, Vector3 position, Vector3 forward, float width, FinishGate.Style style)
        {
            var prefab = EnsurePrefab();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent ? parent.gameObject.scene : UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            if (parent) go.transform.SetParent(parent, true);
            go.name = "FinishLine";
            Vector3 flat = new Vector3(forward.x, 0f, forward.z);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward, Vector3.up));
            var gate = go.GetComponent<FinishGate>();
            gate.style = style;
            gate.width = width;
            if (style == FinishGate.Style.Bamboo)
            {
                gate.approachTitle = "FINISH";
                gate.approachSubtitle = "TAPOS NA!";
                gate.farTitle = "BALIK DITO!";
                gate.farSubtitle = "FINISH PAGBALIK";
                gate.checkeredStrip = true;
                gate.solidPoles = false;
            }
            var box = go.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(width, 7.2f, 1.7f);
            box.center = new Vector3(0f, 2.95f, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gate);
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            gate.Build();
            return gate;
        }

        // ---------- Prefab and assets ----------

        public static GameObject EnsurePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing) return existing;
            var checker = EnsureCheckerMaterial();
            var go = new GameObject("FinishLine");
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(10f, 7.2f, 1.7f);
            box.center = new Vector3(0f, 2.95f, 0f);
            go.AddComponent<FinishLine>();
            var gate = go.AddComponent<FinishGate>();
            gate.archPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArchPath);
            gate.bannerMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_FinishBanner.mat");
            gate.bambooMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_Bamboo.mat");
            gate.checkerMaterial = checker;
            gate.Clear(); // generated visuals are never part of the prefab
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static Material EnsureCheckerMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(CheckerMaterialPath);
            if (material) return material;
            Directory.CreateDirectory(ArtFolder);
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>(CheckerTexturePath))
            {
                // 2 x 2 squares; tiling (UVs or _BaseMap_ST) sets how many show.
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var dark = new Color32(18, 18, 20, 255);
                var light = new Color32(242, 242, 236, 255);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        pixels[y * size + x] = ((x < size / 2) ^ (y < size / 2)) ? dark : light;
                texture.SetPixels32(pixels);
                File.WriteAllBytes(CheckerTexturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(CheckerTexturePath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(CheckerTexturePath);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.maxTextureSize = 64;
                importer.SaveAndReimport();
            }
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_FinishChecker" };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CheckerTexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.2f);
            material.SetFloat("_Cull", 0f); // two-sided, so the strip and flags show from any angle
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, CheckerMaterialPath);
            return material;
        }

        // ---------- Helpers ----------

        static FinishLine FindFinish(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var finish = root.GetComponentInChildren<FinishLine>(true);
                if (finish) return finish;
            }
            return null;
        }

        /// <summary>Deletes the old builder-made finish: the arch/trigger object and its banner and banderitas siblings.</summary>
        static void RemoveOldFinish(FinishLine old)
        {
            var parent = old.transform.parent;
            var doomed = new List<GameObject> { old.gameObject };
            if (parent)
                foreach (Transform child in parent)
                    if (child.name == "FinishBanner" || child.name == "FinishBunting" || child.name == "FinishBunting2") doomed.Add(child.gameObject);
            foreach (var go in doomed) Object.DestroyImmediate(go);
        }

        static string EditScene(string path, System.Func<UnityEngine.SceneManagement.Scene, string> edit)
        {
            var scene = EditorSceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                string result = edit(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return result;
            }
            finally
            {
                if (!wasOpen && EditorSceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
