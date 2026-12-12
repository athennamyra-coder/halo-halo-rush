using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class RulesScreen3D : MonoBehaviour
    {
        public const string ControlsText = "<b>Kart:</b> W/S drive   A/D steer   SPACE hop + drift   R respawn   M map   ESC pause\n<b>Barangay:</b> WASD walk   SHIFT run   SPACE jump (x2)   C crouch   Mouse look   Scroll zoom   E enter";

        public const string ObstacleTip = "Babagal ka lang kapag natamaan mo ang hadlang, pero hindi mawawala ang mga sangkap mo.";

        Transform root;
        float appear;
        Action onClose;
        Material previewMaterial;

        public static RulesScreen3D Show(string levelLine, bool showSkipToggle, string goLabel, Action onGo, Action onClose = null, Texture preview = null)
        {
            var rig = UIRig3D.Instance;
            var go = new GameObject("RulesScreen3D");
            go.transform.SetParent(rig.transform, false);
            var screen = go.AddComponent<RulesScreen3D>();
            screen.Build(rig, levelLine, showSkipToggle, goLabel, onGo, onClose, preview);
            return screen;
        }

        void OnDestroy()
        {
            if (previewMaterial) Destroy(previewMaterial);
        }

        public static Transform CreatePreview(Transform parent, Texture preview, float size, out Material material)
        {
            material = null;
            var frame = UIPanels.Panel("RoadPreview", parent, new Vector2(size, size), new Color(1f, 0.82f, 0.18f), 0.16f);
            var assets = GameAssets.Instance;
            var backing = MeshFactory.CreateMeshObject("Backing", MeshFactory.RoundedSlab(size * 0.94f, size * 0.94f, 0.02f, size * 0.12f, 4), assets ? assets.panelEdgeMaterial : null, frame);
            backing.transform.localPosition = new Vector3(0f, 0f, -0.115f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.11f, 0.06f, 0.19f));
            backing.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            if (preview && assets && assets.minimapMaterial)
            {
                material = new Material(assets.minimapMaterial);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                material.SetTexture("_BaseMap", preview);
                material.mainTexture = preview;
                var face = MeshFactory.CreateMeshObject("Road", MeshFactory.RoundedSlab(size * 0.9f, size * 0.9f, 0.01f, size * 0.1f, 4), material, frame);
                face.transform.localPosition = new Vector3(0f, 0f, -0.14f);
            }
            MeshFactory.SetLayerRecursive(frame.gameObject, UIRig3D.Layer);
            return frame;
        }

        void Build(UIRig3D rig, string levelLine, bool showSkipToggle, string goLabel, Action onGo, Action close, Texture preview)
        {
            onClose = close;
            root = rig.CreateRoot("RulesRoot");
            root.SetParent(transform, true);
            root.localPosition += Vector3.back * 0.6f;
            UIPanels.Panel("Panel", root, new Vector2(8.2f, 5.3f), FiestaPalette.Pink);
            UIPanels.Bunting(root, 7.8f, 2.55f);
            var title = Text3D.Create("Title", root, "Fiesta Rules", 7.5f, FiestaPalette.Yellow, FiestaPalette.Purple, 5, 0.02f, true);
            title.transform.localPosition = new Vector3(0f, 1.62f, -0.3f);
            if (!string.IsNullOrEmpty(levelLine))
            {
                var level = Text3D.Create("Level", root, levelLine, 2.6f, FiestaPalette.Pink, FiestaPalette.Cream, 2, 0.008f, true);
                level.transform.localPosition = new Vector3(0f, 1.1f, -0.25f);
            }
            string rules =
                "1. Collect every ingredient on the road before the timer runs out.\n" +
                "2. Pass the checkpoints in order, then cross the finish line.\n" +
                "3. Bumping an obstacle only slows you down for a moment. You never lose ingredients!\n" +
                "4. Boost pads and drift mini-turbos make you faster.\n" +
                "5. Win a level to unlock the next entrance in the barangay.";
            bool hasPreview = preview != null;
            var body = Text3D.Create("Rules", root, rules, hasPreview ? 1.85f : 2f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.005f, false, TMPro.TextAlignmentOptions.Left);
            body.SetWrapping(hasPreview ? 5.1f : 7.2f, 2.2f);
            body.transform.localPosition = new Vector3(hasPreview ? -1.15f : 0f, 0.2f, -0.25f);
            var tip = Text3D.Create("Tip", root, "Tip: " + ObstacleTip, 1.7f, new Color(0.1f, 0.5f, 0.2f), FiestaPalette.Cream, 1, 0.004f, true, TMPro.TextAlignmentOptions.Left);
            tip.SetWrapping(hasPreview ? 5.1f : 7.2f, 0.6f);
            tip.transform.localPosition = new Vector3(hasPreview ? -1.15f : 0f, -0.82f, -0.25f);
            if (hasPreview)
            {
                var frame = CreatePreview(root, preview, 2.15f, out previewMaterial);
                frame.localPosition = new Vector3(2.75f, -0.25f, -0.25f);
                var caption = Text3D.Create("PreviewCaption", root, "Mapa ng daan", 1.5f, FiestaPalette.Purple, FiestaPalette.Cream, 1, 0.004f, true);
                caption.transform.localPosition = new Vector3(2.75f, 1.0f, -0.25f);
            }
            var controls = Text3D.Create("Controls", root, ControlsText, 1.55f, FiestaPalette.Purple, FiestaPalette.Cream, 1, 0.004f, false);
            controls.SetWrapping(7.6f, 0.8f);
            controls.transform.localPosition = new Vector3(0f, -1.42f, -0.25f);

            var navigator = gameObject.AddComponent<MenuNavigator3D>();
            navigator.escapeGoesBack = CursorManager.SceneIsMenu;
            var buttons = new List<Button3D>();
            var goButton = Button3D.Create("Go", root, goLabel, new Vector2(2.6f, 0.66f), FiestaPalette.Green, 4.2f);
            goButton.transform.localPosition = new Vector3(showSkipToggle ? 1.5f : 0f, -2.05f, -0.3f);
            goButton.OnClick = () =>
            {
                HubSave.RulesSeen = true;
                onClose = null;
                Destroy(gameObject);
                onGo?.Invoke();
            };
            buttons.Add(goButton);
            if (showSkipToggle)
            {
                Button3D skip = null;
                skip = Button3D.Create("Skip", root, SkipLabel(), new Vector2(3.2f, 0.6f), FiestaPalette.Purple, 3.2f);
                skip.transform.localPosition = new Vector3(-1.7f, -2.05f, -0.3f);
                skip.OnClick = () =>
                {
                    HubSave.SkipRules = !HubSave.SkipRules;
                    skip.Label.Text = SkipLabel();
                };
                buttons.Add(skip);
            }
            navigator.SetButtons(buttons);
            navigator.OnBack = () =>
            {
                if (onClose != null) Close();
            };
            MeshFactory.SetLayerRecursive(gameObject, UIRig3D.Layer);
            GameAudio.Play(Sfx.Whoosh, 0.6f);
        }

        static string SkipLabel() => (HubSave.SkipRules ? "[X]" : "[  ]") + " Skip next time";

        public void Close()
        {
            var callback = onClose;
            onClose = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        void Update()
        {
            appear = Mathf.MoveTowards(appear, 1f, Time.unscaledDeltaTime * 3f);
            float eased = 1f - Mathf.Pow(1f - appear, 3f);
            root.localScale = Vector3.one * Mathf.Lerp(0.5f, 0.82f, eased);
            root.localRotation = Quaternion.Euler(Mathf.Lerp(40f, 0f, eased), 0f, 0f);
        }
    }
}
