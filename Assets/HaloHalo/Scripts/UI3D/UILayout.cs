using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public static class UILayout
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        public const float Match = 0.5f;
        public const float SafeMargin = 32f;
        public static readonly Color Ink = new Color(0.1f, 0.05f, 0.16f, 1f);
        public static readonly Color PanelColor = new Color(1f, 0.97f, 0.9f, 0.97f);
        public static readonly Color PanelRim = new Color(0.2f, 0.75f, 0.36f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ConfigureAllCanvases();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnforceSingleEventSystem();
            ConfigureAllCanvases();
        }

        public static void ConfigureAllCanvases()
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                ConfigureScaler(canvas.gameObject);
            }
        }

        public static CanvasScaler ConfigureScaler(GameObject go)
        {
            var scaler = go.GetComponent<CanvasScaler>();
            if (!scaler) scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = Match;
            scaler.referencePixelsPerUnit = 100f;
            if (!go.GetComponent<GraphicRaycaster>()) go.AddComponent<GraphicRaycaster>();
            return scaler;
        }

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            ConfigureScaler(go);
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current || Object.FindAnyObjectByType<EventSystem>()) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        public static RectTransform SafeArea(Canvas canvas)
        {
            var existing = canvas.transform.Find("SafeArea");
            if (existing) return (RectTransform)existing;
            var rect = NewRect("SafeArea", canvas.transform);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.gameObject.AddComponent<SafeAreaFitter>();
            return rect;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static Image Panel(RectTransform rect, Color fill, Color rim, float rimWidth = 6f)
        {
            var rimImage = rect.gameObject.AddComponent<Image>();
            rimImage.sprite = MapSprites.Rounded;
            rimImage.type = Image.Type.Sliced;
            rimImage.color = rim;
            rimImage.raycastTarget = false;
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(6f, -6f);
            var fillRect = NewRect("Fill", rect);
            Stretch(fillRect, rimWidth, rimWidth, rimWidth, rimWidth);
            fillRect.SetAsFirstSibling();
            var fillImage = fillRect.gameObject.AddComponent<Image>();
            fillImage.sprite = MapSprites.Rounded;
            fillImage.type = Image.Type.Sliced;
            fillImage.color = fill;
            fillImage.raycastTarget = false;
            fillRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return fillImage;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions alignment, bool title, bool outline)
        {
            var rect = NewRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            var assets = GameAssets.Instance;
            var font = assets ? (title ? assets.titleFont : assets.bodyFont) : null;
            if (font) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            tmp.richText = true;
            if (title) tmp.fontStyle = FontStyles.Bold;
            if (outline)
            {
                tmp.outlineWidth = 0.22f;
                tmp.outlineColor = new Color32(26, 13, 41, 255);
                var material = tmp.fontMaterial;
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.6f));
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.5f);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.2f);
            }
            return tmp;
        }

        public static Button MakeButton(Transform parent, string name, string label, Vector2 size, Color color, Sprite icon = null, float fontSize = 26f)
        {
            var rect = NewRect(name, parent);
            rect.sizeDelta = size;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = size.x;
            element.preferredHeight = size.y;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = MapSprites.Rounded;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(3f, -3f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.3f);
            colors.selectedColor = Color.Lerp(color, new Color(1f, 0.9f, 0.4f), 0.45f);
            colors.pressedColor = color * 0.75f;
            colors.disabledColor = Color.Lerp(color, Color.gray, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.Explicit;
            button.navigation = nav;
            rect.gameObject.AddComponent<UIButtonFeedback>();
            if (icon)
            {
                var iconImage = NewRect("Icon", rect);
                bool hasLabel = !string.IsNullOrEmpty(label);
                iconImage.anchorMin = iconImage.anchorMax = new Vector2(0.5f, hasLabel ? 0.62f : 0.5f);
                float iconSize = Mathf.Min(size.x, size.y) * (hasLabel ? 0.5f : 0.62f);
                iconImage.sizeDelta = new Vector2(iconSize, iconSize);
                var img = iconImage.gameObject.AddComponent<Image>();
                img.sprite = icon;
                img.color = Color.white;
                img.preserveAspect = true;
                img.raycastTarget = false;
                var iconOutline = iconImage.gameObject.AddComponent<Outline>();
                iconOutline.effectColor = Ink;
                iconOutline.effectDistance = new Vector2(2f, -2f);
            }
            if (!string.IsNullOrEmpty(label))
            {
                var text = Text(rect, "Label", label, fontSize, Color.white, TMPro.TextAlignmentOptions.Center, true, true);
                if (icon)
                {
                    text.rectTransform.anchorMin = new Vector2(0f, 0f);
                    text.rectTransform.anchorMax = new Vector2(1f, 0.36f);
                    text.rectTransform.offsetMin = new Vector2(4f, 4f);
                    text.rectTransform.offsetMax = new Vector2(-4f, 0f);
                }
                else Stretch(text.rectTransform, 10f, 10f, 4f, 4f);
                text.enableAutoSizing = true;
                text.fontSizeMin = 12f;
                text.fontSizeMax = fontSize;
                text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            }
            return button;
        }

        public static void LinkVertical(System.Collections.Generic.IList<Selectable> items, bool wrap = true)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var nav = items[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = i > 0 ? items[i - 1] : wrap ? items[items.Count - 1] : null;
                nav.selectOnDown = i < items.Count - 1 ? items[i + 1] : wrap ? items[0] : null;
                items[i].navigation = nav;
            }
        }

        public static void Select(Selectable selectable)
        {
            if (!selectable || !EventSystem.current) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        public static void EnforceSingleEventSystem()
        {
            var systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            for (int i = 1; i < systems.Length; i++) Object.Destroy(systems[i].gameObject);
        }

        public static Image Icon(Transform parent, string name, Sprite sprite, Color color, Vector2 size)
        {
            var rect = NewRect(name, parent);
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = size.x;
            element.preferredHeight = size.y;
            element.minWidth = size.x;
            element.minHeight = size.y;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return image;
        }
    }

    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect lastSafe;
        Vector2Int lastScreen;
        float lastScale;
        RectTransform rect;
        Canvas canvas;

        void Awake()
        {
            rect = (RectTransform)transform;
            Apply();
        }

        void Update()
        {
            if (!canvas) canvas = GetComponentInParent<Canvas>();
            float scale = canvas ? canvas.scaleFactor : 1f;
            if (Screen.safeArea != lastSafe || lastScreen.x != Screen.width || lastScreen.y != Screen.height || !Mathf.Approximately(scale, lastScale)) Apply();
        }

        void Apply()
        {
            lastSafe = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (!canvas) canvas = GetComponentInParent<Canvas>();
            float scale = canvas ? Mathf.Max(0.0001f, canvas.scaleFactor) : 1f;
            lastScale = canvas ? canvas.scaleFactor : 1f;
            Vector2 min = lastSafe.position / scale;
            Vector2 max = new Vector2(Screen.width - lastSafe.xMax, Screen.height - lastSafe.yMax) / scale;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(min.x + UILayout.SafeMargin, min.y + UILayout.SafeMargin);
            rect.offsetMax = new Vector2(-(max.x + UILayout.SafeMargin), -(max.y + UILayout.SafeMargin));
        }
    }
}
