using TMPro;
using UnityEngine;

namespace HaloHaloRush
{
    public class Text3D : MonoBehaviour
    {
        [SerializeField] TextMeshPro face;
        [SerializeField] TextMeshPro[] layers;
        [SerializeField] Color faceColor;
        [SerializeField] Color depthColor;

        public TextMeshPro Face => face;

        public string Text
        {
            get => face.text;
            set
            {
                if (face.text == value) return;
                face.text = value;
                foreach (var layer in layers) layer.text = value;
            }
        }

        public Color Color
        {
            get => faceColor;
            set
            {
                faceColor = value;
                face.color = value;
            }
        }

        public Color DepthColor
        {
            get => depthColor;
            set
            {
                depthColor = value;
                for (int i = 0; i < layers.Length; i++)
                {
                    float shade = Mathf.Lerp(1f, 0.55f, i / (float)Mathf.Max(1, layers.Length - 1));
                    layers[i].color = new Color(value.r * shade, value.g * shade, value.b * shade, value.a);
                }
            }
        }

        public float Alpha
        {
            set
            {
                face.alpha = value;
                foreach (var layer in layers) layer.alpha = value;
            }
        }

        public static Text3D Create(string name, Transform parent, string text, float size, Color color, Color depth, int depthLayers = 4, float depthStep = 0.012f, bool title = false, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var result = root.AddComponent<Text3D>();
            result.Initialize(text, size, color, depth, depthLayers, depthStep, title, alignment);
            return result;
        }

        public int VisibleCharacters
        {
            set
            {
                face.maxVisibleCharacters = value;
                foreach (var layer in layers) layer.maxVisibleCharacters = value;
            }
        }

        void Initialize(string text, float size, Color color, Color depth, int depthLayers, float depthStep, bool title, TextAlignmentOptions alignment)
        {
            var root = gameObject;
            var result = this;
            var assets = GameAssets.Instance;
            TMP_FontAsset font = assets ? (title ? assets.titleFont : assets.bodyFont) : null;

            result.layers = new TextMeshPro[depthLayers];
            for (int i = depthLayers - 1; i >= 0; i--)
            {
                var layerGo = new GameObject("Depth" + i);
                layerGo.transform.SetParent(root.transform, false);
                layerGo.transform.localPosition = new Vector3(0f, -depthStep * (i + 1) * 0.6f, depthStep * (i + 1));
                var tmp = Configure(layerGo.AddComponent<TextMeshPro>(), text, size, font, alignment);
                result.layers[i] = tmp;
            }
            var faceGo = new GameObject("Face");
            faceGo.transform.SetParent(root.transform, false);
            result.face = Configure(faceGo.AddComponent<TextMeshPro>(), text, size, font, alignment);
            if (Application.isPlaying)
            {
                result.face.outlineWidth = 0.18f;
                result.face.outlineColor = new Color32((byte)(depth.r * 160), (byte)(depth.g * 160), (byte)(depth.b * 160), 255);
            }
            result.Color = color;
            result.DepthColor = depth;
        }

        static TextMeshPro Configure(TextMeshPro tmp, string text, float size, TMP_FontAsset font, TextAlignmentOptions alignment)
        {
            if (font) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(20f, 2f);
            tmp.richText = true;
            var renderer = tmp.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return tmp;
        }

        public void SetBold()
        {
            face.fontStyle |= FontStyles.Bold;
            foreach (var layer in layers) layer.fontStyle |= FontStyles.Bold;
        }

        public void SetOutline(float width, Color color)
        {
            face.outlineWidth = width;
            face.outlineColor = color;
        }

        public void SetWidth(float width)
        {
            face.rectTransform.sizeDelta = new Vector2(width, face.rectTransform.sizeDelta.y);
            foreach (var layer in layers) layer.rectTransform.sizeDelta = face.rectTransform.sizeDelta;
        }

        public void SetWrapping(float width, float height)
        {
            face.textWrappingMode = TextWrappingModes.Normal;
            face.rectTransform.sizeDelta = new Vector2(width, height);
            foreach (var layer in layers)
            {
                layer.textWrappingMode = TextWrappingModes.Normal;
                layer.rectTransform.sizeDelta = face.rectTransform.sizeDelta;
            }
        }
    }
}
