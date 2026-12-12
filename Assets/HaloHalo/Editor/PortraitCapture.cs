using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaloHaloRush.EditorTools
{
    public static class PortraitCapture
    {
        public const string LayerName = "PortraitCapture";
        const int PreferredLayer = 26;
        const string Folder = "Assets/HaloHalo/Textures/Portraits";
        const string DataPath = "Assets/HaloHalo/Resources/DialogueData.asset";
        const int Size = 512;
        static readonly Vector3 StagePosition = new Vector3(0f, -3000f, 0f);
        static readonly Color Background = new Color(1f, 0.86f, 0.55f, 1f);

        [MenuItem("Halo-Halo Rush/Capture Dialogue Portraits", priority = 27)]
        public static void CaptureAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            int layer = PortraitLayer();
            var data = AssetDatabase.LoadAssetAtPath<DialogueData>(DataPath);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(data, DataPath);
            }
            var tita = Capture(StoryObjectives.NenaName, AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.TitaPrefab), layer, false);
            var tito = Capture(StoryObjectives.TitoName, AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.TitoPrefab), layer, false);
            var villager = Capture("Taga-baryo", AssetDatabase.LoadAssetAtPath<GameObject>(Level1Assets.Nalar), layer, true);
            if (tita) data.SetPortrait(StoryObjectives.NenaName, tita);
            if (tito) data.SetPortrait(StoryObjectives.TitoName, tito);
            if (villager) data.villagerPortrait = villager;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
        }

        static int PortraitLayer()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == LayerName) return i;
            int slot = PreferredLayer;
            if (!string.IsNullOrEmpty(layers.GetArrayElementAtIndex(slot).stringValue))
                for (slot = 31; slot > 8; slot--)
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(slot).stringValue)) break;
            layers.GetArrayElementAtIndex(slot).stringValue = LayerName;
            tagManager.ApplyModifiedProperties();
            return slot;
        }

        static Sprite Capture(string speaker, GameObject source, int layer, bool mixamo)
        {
            if (!source) return null;
            var instance = (GameObject)Object.Instantiate(source);
            instance.hideFlags = HideFlags.HideAndDontSave;
            instance.transform.SetPositionAndRotation(StagePosition, Quaternion.identity);
            if (mixamo)
            {
                Transform hips = null;
                foreach (var t in instance.GetComponentsInChildren<Transform>(true)) if (t.name == "mixamorig:Hips") hips = t;
                if (hips) instance.transform.rotation = Quaternion.Euler(0f, -hips.localEulerAngles.y, 0f);
                var renderersBounds = Bounds(instance);
                instance.transform.localScale *= 1.8f / Mathf.Max(0.01f, renderersBounds.size.y);
                instance.transform.position = StagePosition;
            }
            foreach (var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
            foreach (var t in instance.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen = true;

            Vector3 face;
            Vector3 forward = Vector3.forward;
            var character = instance.GetComponent<StoryCharacter>();
            if (character && character.portraitAnchor)
            {
                face = character.portraitAnchor.position;
                forward = instance.transform.forward;
            }
            else
            {
                var b = Bounds(instance);
                face = new Vector3(b.center.x, b.min.y + b.size.y * 0.8f, b.center.z);
                forward = instance.transform.forward;
            }

            var root = new GameObject("PortraitRig") { hideFlags = HideFlags.HideAndDontSave };
            var camGo = new GameObject("PortraitCamera");
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.fieldOfView = 22f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 10f;
            cam.enabled = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            Vector3 eye = face + forward * (mixamo ? 1.7f : 0.95f) + Vector3.Cross(Vector3.up, forward) * -0.12f + Vector3.up * 0.04f;
            camGo.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(face - Vector3.up * 0.02f - eye, Vector3.up));

            AddLight(root.transform, layer, Quaternion.LookRotation(-forward + Vector3.down * 0.5f + Vector3.Cross(Vector3.up, forward) * 0.4f), 1.4f, new Color(1f, 0.96f, 0.9f));
            AddLight(root.transform, layer, Quaternion.LookRotation(-forward - Vector3.Cross(Vector3.up, forward) * 0.6f), 0.6f, new Color(0.85f, 0.9f, 1f));

            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);

            string path = Folder + "/Portrait_" + speaker.Replace(" ", "") + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(instance);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void AddLight(Transform parent, int layer, Quaternion rotation, float intensity, Color color)
        {
            var go = new GameObject("PortraitLight");
            go.transform.SetParent(parent, false);
            go.transform.rotation = rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.cullingMask = 1 << layer;
            light.shadows = LightShadows.None;
        }

        static Bounds Bounds(GameObject go)
        {
            bool any = false;
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }
    }
}
