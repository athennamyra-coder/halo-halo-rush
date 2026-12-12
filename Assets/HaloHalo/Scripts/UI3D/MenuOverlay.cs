using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Canvas))]
    public class MenuOverlay : MonoBehaviour
    {
        Canvas canvas;
        Image fade;
        TextMeshProUGUI hint;
        float hintVisible = 1f;
        bool showHint;

        public float FadeAlpha
        {
            get => fade ? fade.color.a : 0f;
            set
            {
                if (!fade) return;
                var c = fade.color;
                c.a = Mathf.Clamp01(value);
                fade.color = c;
                fade.enabled = c.a > 0.001f;
            }
        }

        public static MenuOverlay Ensure(UIRig3D rig, string hintText)
        {
            EnsureEventSystem();
            var overlay = FindAnyObjectByType<MenuOverlay>();
            if (!overlay)
            {
                var go = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas));
                overlay = go.AddComponent<MenuOverlay>();
            }
            overlay.Build(hintText);
            return overlay;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current || FindAnyObjectByType<EventSystem>()) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static void Configure(GameObject go)
        {
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = go.GetComponent<CanvasScaler>();
            if (!scaler) scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (!go.GetComponent<GraphicRaycaster>()) go.AddComponent<GraphicRaycaster>();
        }

        void Build(string hintText)
        {
            canvas = GetComponent<Canvas>();
            Configure(gameObject);
            if (!fade)
            {
                var fadeGo = new GameObject("Fade", typeof(RectTransform));
                fadeGo.transform.SetParent(transform, false);
                var rect = (RectTransform)fadeGo.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                fade = fadeGo.AddComponent<Image>();
                fade.raycastTarget = false;
                fade.color = new Color(1f, 0.97f, 0.9f, 0f);
                fade.enabled = false;
            }
            if (!hint)
            {
                var hintGo = new GameObject("Hint", typeof(RectTransform));
                hintGo.transform.SetParent(transform, false);
                var rect = (RectTransform)hintGo.transform;
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, UILayout.SafeMargin);
                rect.sizeDelta = new Vector2(1600f, 64f);
                hint = hintGo.AddComponent<TextMeshProUGUI>();
                var assets = GameAssets.Instance;
                if (assets && assets.titleFont) hint.font = assets.titleFont;
                hint.fontSize = 32f;
                hint.fontStyle = FontStyles.Bold;
                hint.alignment = TextAlignmentOptions.Center;
                hint.color = Color.white;
                hint.raycastTarget = false;
                hint.textWrappingMode = TextWrappingModes.NoWrap;
                var material = hint.fontMaterial;
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.8f));
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.7f);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.7f);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
                hint.outlineWidth = 0.24f;
                hint.outlineColor = new Color32(51, 20, 66, 255);
            }
            hint.text = hintText;
            hint.transform.SetAsLastSibling();
            fade.transform.SetAsLastSibling();
            showHint = true;
        }

        public void ShowHint(bool value)
        {
            showHint = value;
        }

        public IEnumerator FadeTo(float target, float duration)
        {
            float start = FadeAlpha;
            float t = 0f;
            while (t < duration)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                FadeAlpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            FadeAlpha = target;
        }

        void Update()
        {
            if (!hint) return;
            hintVisible = Mathf.MoveTowards(hintVisible, showHint ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            float pulse = 0.82f + Mathf.Sin(Time.unscaledTime * 2.6f) * 0.18f;
            hint.alpha = hintVisible * pulse;
            hint.enabled = hintVisible > 0.001f;
        }
    }
}
