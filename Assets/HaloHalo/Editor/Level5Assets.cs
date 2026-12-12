using UnityEditor;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    public static class Level5Assets
    {
        public const string MapFolder = "Assets/Levels/Level5_MushroomCity";
        public const string ScenePath = MapFolder + "/Level5_MushroomCity.unity";
        public const string OldScenePath = "Assets/HaloHalo/Scenes/Level5_FiestaPlaza.unity";
        public const string CityGlb = MapFolder + "/Map/converted/MushroomCity.glb";
        public const string RouteDataPath = MapFolder + "/Level5_RouteData.json";
        public const string SkyMaterialPath = MapFolder + "/M_Sky_L5_MushroomCity.mat";
        public const string ReflectionPath = MapFolder + "/Level5_ReflectionProbe.exr";

        [System.Serializable]
        public class RouteData
        {
            public float[] route;
            public float[] walls;
            public float roadHalfWidth;
        }

        public static RouteData LoadRoute()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(RouteDataPath);
            return asset ? JsonUtility.FromJson<RouteData>(asset.text) : null;
        }

        public static string DescribeShaders(GameObject root)
        {
            var counts = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    string key = m && m.shader ? m.shader.name : "(none)";
                    counts.TryGetValue(key, out int c);
                    counts[key] = c + 1;
                }
            var parts = new System.Collections.Generic.List<string>();
            foreach (var kv in counts) parts.Add(kv.Key + " x" + kv.Value);
            return string.Join(", ", parts);
        }

        public static bool IsFloor(string objectName) => objectName.EndsWith("_floor");
        public static bool IsWall(string objectName) => objectName.EndsWith("_wall");

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
