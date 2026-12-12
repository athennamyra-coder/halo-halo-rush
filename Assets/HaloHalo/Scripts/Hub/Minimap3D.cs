using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class Minimap3D : MonoBehaviour
    {
        class Pin
        {
            public LevelEntrance entrance;
            public Transform root;
            public Transform bob;
        }

        Rect area;
        Vector2 size = new Vector2(3.2f, 1.45f);
        Transform panel;
        Transform playerArrow;
        Transform secretStar;
        Transform questPin;
        Material faceMaterial;
        Texture2D snapshot;
        readonly List<Pin> pins = new List<Pin>();
        RenderTexture texture;
        HubManager manager;

        public static Minimap3D Create(HubManager manager, Transform parent, Rect worldArea)
        {
            var go = new GameObject("Minimap3D");
            go.transform.SetParent(parent, false);
            var map = go.AddComponent<Minimap3D>();
            map.manager = manager;
            map.area = worldArea;
            map.Build();
            return map;
        }

        void Build()
        {
            var assets = GameAssets.Instance;
            texture = new RenderTexture(1024, Mathf.RoundToInt(1024 * size.y / size.x), 16, RenderTextureFormat.ARGB32);
            texture.name = "MinimapRT";
            var camGo = new GameObject("MinimapCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            float halfHeight = area.height * 0.5f;
            float halfWidth = area.width * 0.5f;
            cam.orthographicSize = Mathf.Max(halfHeight, halfWidth * texture.height / (float)texture.width);
            cam.transform.position = new Vector3(area.center.x, -40f, area.center.y);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 200f;
            cam.cullingMask = ~(1 << UIRig3D.Layer | 1 << 2);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.62f, 0.38f);
            cam.targetTexture = texture;
            var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            area = new Rect(cam.transform.position.x - cam.orthographicSize * texture.width / (float)texture.height, cam.transform.position.z - cam.orthographicSize, cam.orthographicSize * 2f * texture.width / texture.height, cam.orthographicSize * 2f);
            StartCoroutine(CaptureOnce(camGo));

            panel = UIPanels.Panel("MapFrame", transform, size + new Vector2(0.18f, 0.18f), FiestaPalette.Green, 0.12f);
            var material = assets && assets.minimapMaterial ? new Material(assets.minimapMaterial) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetTexture("_BaseMap", texture);
            material.mainTexture = texture;
            faceMaterial = material;
            var face = MeshFactory.CreateMeshObject("MapFace", MeshFactory.RoundedSlab(size.x, size.y, 0.04f, 0.18f, 3), material, transform);
            face.transform.localPosition = new Vector3(0f, 0f, -0.1f);

            var arrowGo = MeshFactory.CreateMeshObject("PlayerArrow", MeshFactory.Pennant(0.16f, 0.24f, 0.04f), assets ? assets.flagMaterials[0] : null, transform);
            playerArrow = arrowGo.transform;

            foreach (var entrance in manager.Entrances)
            {
                if (entrance.kind != EntranceKind.Main) continue;
                var pin = new Pin { entrance = entrance };
                pin.root = new GameObject("Pin" + entrance.levelNumber).transform;
                pin.root.SetParent(transform, false);
                pin.bob = new GameObject("Bob").transform;
                pin.bob.SetParent(pin.root, false);
                var disc = MeshFactory.CreateMeshObject("Disc", MeshFactory.RoundedSlab(0.22f, 0.22f, 0.06f, 0.1f, 4), assets ? assets.flagMaterials[(entrance.levelNumber - 1) % assets.flagMaterials.Length] : null, pin.bob);
                disc.transform.localPosition = Vector3.zero;
                var label = Text3D.Create("Number", pin.bob, entrance.levelNumber.ToString(), 1.6f, Color.white, FiestaPalette.Ink, 1, 0.004f, true);
                label.transform.localPosition = new Vector3(0f, 0f, -0.06f);
                pins.Add(pin);
                Place(pin.root, entrance.DoorPosition);
            }

            var secret = manager.SecretEntrance;
            if (secret)
            {
                secretStar = new GameObject("SecretStar").transform;
                secretStar.SetParent(transform, false);
                UIPanels.Star(secretStar, true, 0.12f);
                Place(secretStar, secret.DoorPosition);
            }

            questPin = new GameObject("QuestPin").transform;
            questPin.SetParent(transform, false);
            var questStar = MeshFactory.CreateMeshObject("Star", MeshFactory.Star(0.14f, 0.06f, 0.06f), assets && assets.goldMaterial ? assets.goldMaterial : assets ? assets.starGoldMaterial : null, questPin);
            questStar.transform.localPosition = Vector3.zero;
            var questArrow = MeshFactory.CreateMeshObject("Point", MeshFactory.Pennant(0.12f, 0.14f, 0.04f), assets && assets.goldMaterial ? assets.goldMaterial : null, questPin);
            questArrow.transform.localPosition = Vector3.down * 0.12f;

            var title = Text3D.Create("Title", transform, "Mapa ng Baryo", 1.6f, Color.white, FiestaPalette.Ink, 2, 0.006f, true);
            title.transform.localPosition = new Vector3(0f, size.y * 0.5f + 0.16f, -0.12f);
            var north = Text3D.Create("North", transform, "N", 1.6f, FiestaPalette.Yellow, FiestaPalette.Ink, 2, 0.006f, true);
            north.transform.localPosition = new Vector3(size.x * 0.5f - 0.12f, size.y * 0.5f - 0.12f, -0.12f);
            MeshFactory.SetLayerRecursive(gameObject, UIRig3D.Layer);
        }

        System.Collections.IEnumerator CaptureOnce(GameObject camGo)
        {
            var cam = camGo.GetComponent<Camera>();
            if (!texture.IsCreated()) texture.Create();
            cam.enabled = true;
            for (int i = 0; i < 3; i++) yield return null;
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = texture };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, request)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
            yield return null;
            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            snapshot = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            snapshot.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            snapshot.Apply();
            RenderTexture.active = previous;
            if (faceMaterial)
            {
                faceMaterial.SetTexture("_BaseMap", snapshot);
                faceMaterial.mainTexture = snapshot;
            }
            cam.enabled = false;
            cam.targetTexture = null;
            Destroy(camGo);
            texture.Release();
        }

        void Place(Transform item, Vector3 world)
        {
            float u = Mathf.InverseLerp(area.xMin, area.xMax, world.x) - 0.5f;
            float v = Mathf.InverseLerp(area.yMin, area.yMax, world.z) - 0.5f;
            item.localPosition = new Vector3(u * size.x, v * size.y, -0.16f);
        }

        void Update()
        {
            if (manager && manager.Player)
            {
                Place(playerArrow, manager.Player.transform.position);
                playerArrow.localPosition += Vector3.back * 0.04f;
                playerArrow.localRotation = Quaternion.Euler(0f, 0f, -manager.Player.transform.eulerAngles.y + 180f);
            }
            int next = HubSave.NextOpenLevel();
            float t = Time.unscaledTime;
            if (questPin)
            {
                var story = StoryDirector.Instance;
                bool known = false;
                var target = story ? story.QuestTarget(out known) : null;
                bool show = story && known && target.HasValue && !story.InCutscene;
                questPin.gameObject.SetActive(show);
                if (show)
                {
                    Place(questPin, target.Value);
                    questPin.localPosition += new Vector3(0f, 0.1f + Mathf.Abs(Mathf.Sin(t * 4f)) * 0.06f, -0.06f);
                    questPin.localRotation = Quaternion.Euler(0f, t * 120f, 0f);
                }
            }
            foreach (var pin in pins)
            {
                pin.root.gameObject.SetActive(StorySave.EntranceDiscovered(pin.entrance.levelNumber));
                bool isNext = pin.entrance.levelNumber == next;
                pin.bob.localPosition = isNext ? new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 4f)) * 0.08f, -0.02f) : Vector3.zero;
                pin.bob.localScale = Vector3.one * (isNext ? 1.3f : pin.entrance.IsOpen ? 1f : 0.75f);
            }
            if (secretStar)
            {
                secretStar.gameObject.SetActive(HubSave.SecretDiscovered);
                secretStar.localRotation = Quaternion.Euler(0f, t * 90f, 0f);
            }
        }

        void OnDestroy()
        {
            if (texture) texture.Release();
            if (snapshot) Destroy(snapshot);
        }
    }
}
