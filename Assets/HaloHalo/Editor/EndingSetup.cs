using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    /// <summary>
    /// Ending set-up (Dec 2026, requested by the user):
    /// 1. The 3D halo-halo of the ending (<see cref="HaloHaloDessert"/>): saves one URP Lit material per part in
    ///    Assets/HaloHalo/Art/HaloHaloDessert and the prefab Resources/HaloHaloDessert with them assigned, so a
    ///    build includes the glass's transparent material. Existing materials are kept (your colour tweaks stay).
    /// 2. Tita Nena at the hub's Halo-Halo shop is drawn bigger (<see cref="CharacterHeightFitter.NenaShopHeight"/>)
    ///    so she no longer looks tiny behind the 1 m counter; her name tag and talk prompt move up with her.
    /// The hub builder uses the same height, so a rebuild keeps it. Safe to run again.
    /// </summary>
    public static class EndingSetup
    {
        public const string MaterialsDir = "Assets/HaloHalo/Art/HaloHaloDessert";
        public const string PrefabPath = "Assets/HaloHalo/Resources/" + HaloHaloDessert.ResourcePath + ".prefab";
        public const string HubScenePath = "Assets/HaloHalo/Scenes/Hub_BarangayFarm.unity";

        [MenuItem("Halo-Halo Rush/Ending/Set Up Halo-Halo Dessert + Tita Nena Size")]
        public static void SetUpAll()
        {
            EnsureDessert();
            string nena = ApplyNenaSize();
            Debug.Log("Halo-Halo Rush: halo-halo dessert prefab ready at " + PrefabPath + ". " + nena);
        }

        /// <summary>Creates any missing dessert material and the prefab, and fills empty material slots.</summary>
        public static HaloHaloDessert EnsureDessert()
        {
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            AssetDatabase.Refresh();

            var prefab = AssetDatabase.LoadAssetAtPath<HaloHaloDessert>(PrefabPath);
            if (!prefab)
            {
                var go = new GameObject("HaloHaloDessert");
                go.AddComponent<HaloHaloDessert>();
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
                Object.DestroyImmediate(go);
                prefab = AssetDatabase.LoadAssetAtPath<HaloHaloDessert>(PrefabPath);
            }

            foreach (HaloHaloDessert.Part part in System.Enum.GetValues(typeof(HaloHaloDessert.Part)))
            {
                string path = MaterialsDir + "/M_HaloHalo_" + part + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material = HaloHaloDessert.NewMaterial(part);
                    AssetDatabase.CreateAsset(material, path);
                }
                prefab.Assign(part, material);
            }
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        /// <summary>Makes the hub's shop Tita Nena <see cref="CharacterHeightFitter.NenaShopHeight"/> tall.</summary>
        public static string ApplyNenaSize()
        {
            var scene = EditorSceneManager.GetSceneByPath(HubScenePath);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Additive);
            try
            {
                var story = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StoryDirector>(true)).FirstOrDefault();
                if (!story || !story.tita) return "Tita Nena not found in the hub; size unchanged.";
                float height = CharacterHeightFitter.NenaShopHeight;
                var fitter = story.tita.GetComponent<CharacterHeightFitter>();
                if (!fitter) return "Tita Nena has no CharacterHeightFitter; size unchanged.";
                Undo.RecordObject(fitter, "Tita Nena size");
                if (fitter.model) Undo.RecordObject(fitter.model, "Tita Nena size");
                fitter.targetHeight = height;
                fitter.FitHeight();
                PrefabUtility.RecordPrefabInstancePropertyModifications(fitter);
                if (fitter.model) PrefabUtility.RecordPrefabInstancePropertyModifications(fitter.model);

                var npc = story.tita.GetComponent<VillagerNpc>();
                if (npc && npc.promptAnchor)
                {
                    Undo.RecordObject(npc.promptAnchor, "Tita Nena size");
                    npc.promptAnchor.localPosition = Vector3.up * (height + 0.75f);
                }
                var tag = story.tita.GetComponentInChildren<NPCNameTag>(true);
                if (tag)
                {
                    Undo.RecordObject(tag, "Tita Nena size");
                    tag.height = height + 0.3f;
                    tag.transform.localPosition = Vector3.up * tag.height;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return "Tita Nena is now " + height.ToString("0.00") + " m (measured " + fitter.MeasuredHeight.ToString("0.00") + " m).";
            }
            finally
            {
                if (!wasOpen && EditorSceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
