using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    public static class Level4Assets
    {
        public const string MapFolder = "Assets/Levels/Level4_Map";
        public const string CityFolder = MapFolder + "/sun-city-strip";
        public const string CityGlb = CityFolder + "/source/CityB.glb";
        public const string RouteDataPath = MapFolder + "/Level4_RouteData.json";
        public const string MaterialsFolder = MapFolder + "/Materials";
        public const string SkyMaterialPath = MapFolder + "/M_Sky_L4_SunCity.mat";
        public const float CityScale = 0.3f;
        public const float GltfCenterLineMinX = -400f;
        public const float GltfCenterLineMaxX = 463f;

        [System.Serializable]
        public class RouteData
        {
            public float[] route;
            public float[] walls;
            public float roadHalfWidth;
        }

        public enum Surface { None, Road, Ground, Solid }

        public static RouteData LoadRoute()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(RouteDataPath);
            return asset ? JsonUtility.FromJson<RouteData>(asset.text) : null;
        }

        public static Surface Classify(string materialName, string objectName)
        {
            if (objectName.StartsWith("PropBreakable")) return Surface.None;
            if (Has(materialName, "City_Asphalt", "Sidewalk")) return Surface.Road;
            if (Has(materialName, "Natural_Grass", "Natural_Mud", "Natural_Sand", "RockAToSand", "SandTracks")) return Surface.Ground;
            if (Has(materialName, "PalmTreeLeaves", "Window", "Seagull", "Light_", "Rope", "Chain", "Flag", "Awning", "Sign", "Emissive", "Water", "Ivy", "Inflatable"))
                return Surface.None;
            if (Has(materialName, "Building_", "Props_Trailer", "Props_Cars", "Car_Paint", "Car_Wheel", "Props_Metal", "Stadium", "Carnival", "Barrel", "Crate",
                "Dumpster", "Trashcan", "Bench", "Plant_PalmTree", "TreeTrunk", "Tiki", "TreasureChest", "Pots", "FruitCart", "Natural_RockA", "Woodboards", "Boat", "GenericVertColor"))
                return Surface.Solid;
            return Surface.None;
        }

        static bool Has(string s, params string[] keys)
        {
            foreach (var k in keys)
                if (s.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public static string DescribeShaders(GameObject root)
        {
            var counts = new Dictionary<string, int>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    string key = m && m.shader ? m.shader.name : "(none)";
                    counts.TryGetValue(key, out int c);
                    counts[key] = c + 1;
                }
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add(kv.Key + " x" + kv.Value);
            return string.Join(", ", parts);
        }

        public static int FixBrokenMaterials(GameObject root)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var replaced = new Dictionary<Material, Material>();
            int count = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || !NeedsFix(m)) continue;
                    if (!replaced.TryGetValue(m, out var fixedMat))
                    {
                        fixedMat = UrpCopy(m, lit);
                        replaced[m] = fixedMat;
                    }
                    mats[i] = fixedMat;
                    changed = true;
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                    count++;
                }
            }
            return count;
        }

        static bool NeedsFix(Material m)
        {
            return !m.shader || !m.shader.isSupported || m.shader.name == "Hidden/InternalErrorShader" || m.shader.name == "Standard";
        }

        static Material UrpCopy(Material source, Shader lit)
        {
            EnsureFolder(MaterialsFolder);
            string path = MaterialsFolder + "/L4_" + source.name.Replace("/", "_") + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var mat = new Material(lit) { name = source.name };
            foreach (var prop in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                if (source.HasProperty(prop) && source.GetTexture(prop))
                {
                    mat.SetTexture("_BaseMap", source.GetTexture(prop));
                    break;
                }
            foreach (var prop in new[] { "baseColorFactor", "_BaseColor", "_Color" })
                if (source.HasProperty(prop))
                {
                    mat.SetColor("_BaseColor", source.GetColor(prop));
                    break;
                }
            mat.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
