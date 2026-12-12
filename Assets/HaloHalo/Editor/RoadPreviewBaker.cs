using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    public static class RoadPreviewBaker
    {
        const string Folder = "Assets/HaloHalo/Textures/RoadPreviews";
        const string AssetsPath = "Assets/HaloHalo/Resources/HaloHaloAssets.asset";
        const int Size = 512;

        [MenuItem("Halo-Halo Rush/Bake Road Previews", priority = 26)]
        public static void BakeAllMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BakeAll();
        }

        public static void BakeAll()
        {
            string previous = EditorSceneManager.GetActiveScene().path;
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
            try
            {
                for (int i = 0; i < LevelCatalog.Levels.Length; i++)
                {
                    var info = LevelCatalog.Levels[i];
                    EditorUtility.DisplayProgressBar("Halo-Halo Rush", "Baking road preview " + info.Title, i / (float)LevelCatalog.Levels.Length);
                    string scenePath = FindScene(info.SceneName);
                    if (scenePath == null) continue;
                    EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    var texture = BakeOpenScene(assets);
                    if (!texture) continue;
                    string path = Folder + "/RoadPreview_Level" + info.Number + ".png";
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                    Object.DestroyImmediate(texture);
                    AssetDatabase.ImportAsset(path);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = true;
                    importer.anisoLevel = 4;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
                AssignPreviews();
            }
        }

        public static void AssignPreviews()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
            if (!assets) return;
            assets.roadPreviews = new Texture2D[LevelCatalog.Levels.Length];
            for (int i = 0; i < LevelCatalog.Levels.Length; i++)
                assets.roadPreviews[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/RoadPreview_Level" + LevelCatalog.Levels[i].Number + ".png");
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssetIfDirty(assets);
        }

        static string FindScene(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Scene"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return path;
            }
            return null;
        }

        static Texture2D BakeOpenScene(GameAssets assets)
        {
            var track = Object.FindAnyObjectByType<TrackPath>();
            if (!track || track.points.Count < 2) return null;
            track.Rebuild();
            var texture = RoadMapRenderer.Bake(track.points, track.closed, track.roadHalfWidth, Size, assets ? assets.minimapMaterial : null, out Rect area);
            if (!texture) return null;
            var manager = Object.FindAnyObjectByType<LevelManager>();
            var checkpoints = Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
            System.Array.Sort(checkpoints, (a, b) => a.index.CompareTo(b.index));
            foreach (var cp in checkpoints) RoadMapRenderer.DrawDisc(texture, RoadMapRenderer.ToUv(area, cp.transform.position), Size * 0.016f, new Color(0.3f, 0.75f, 1f), RoadMapRenderer.OutlineColor);
            if (manager && manager.startPoint) RoadMapRenderer.DrawDisc(texture, RoadMapRenderer.ToUv(area, manager.startPoint.position), Size * 0.02f, new Color(0.25f, 0.85f, 0.4f), RoadMapRenderer.OutlineColor);
            var finish = Object.FindAnyObjectByType<FinishLine>();
            if (finish) RoadMapRenderer.DrawChecker(texture, RoadMapRenderer.ToUv(area, finish.transform.position), Size * 0.022f);
            texture.Apply();
            return texture;
        }
    }
}
