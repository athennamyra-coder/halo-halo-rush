using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class SettingsPopup : MonoBehaviour
    {
        public static readonly Vector2 PanelSize = new Vector2(680f, 600f);

        static SettingsPopup instance;
        static int closedFrame = -10;

        Canvas canvas;
        RectTransform panel;
        CanvasGroup group;
        readonly List<Selectable> items = new List<Selectable>();
        float previousTimeScale = 1f;
        bool open;

        public static bool IsOpen => instance && instance.open;
        public static bool BlocksEscape => IsOpen || Time.frameCount - closedFrame <= 1;

        public static void Toggle()
        {
            if (IsOpen) instance.Close();
            else Open();
        }

        public static void Open()
        {
            if (!instance)
            {
                var canvas = UILayout.CreateCanvas("SettingsCanvas", 80);
                instance = canvas.gameObject.AddComponent<SettingsPopup>();
                instance.canvas = canvas;
                instance.Build(UILayout.SafeArea(canvas));
            }
            instance.Show();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (open) Time.timeScale = previousTimeScale;
        }

        void Build(RectTransform safe)
        {
            var dim = UILayout.NewRect("Dim", canvas.transform);
            UILayout.Stretch(dim);
            dim.SetAsFirstSibling();
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0.05f, 0.02f, 0.1f, 0.55f);
            dimImage.raycastTarget = true;

            panel = UILayout.NewRect("Panel", safe);
            UILayout.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UILayout.Panel(panel, UILayout.PanelColor, new Color(0.56f, 0.3f, 0.9f), 7f);
            group = panel.gameObject.AddComponent<CanvasGroup>();
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 30, 30);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = UILayout.Text(panel, "Title", "SETTINGS", 40f, new Color(0.56f, 0.3f, 0.9f), TextAlignmentOptions.Center, true, false);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;

            AddSlider("Music", () => GameAudio.MusicLevel, v => GameAudio.MusicLevel = v);
            AddSlider("Sounds", () => GameAudio.SfxLevel, v => GameAudio.SfxLevel = v);
            AddToggle("Map turns with you", () => MapSettings.RotateMinimap, v => MapSettings.RotateMinimap = v);
            AddToggle("Pause while big map is open", () => MapSettings.PauseOnFullMap, v => MapSettings.PauseOnFullMap = v);
            AddToggle("Hide cursor while driving", () => CursorManager.HideCursorWhileDriving, v => CursorManager.HideCursorWhileDriving = v);
            AddToggle("Fullscreen", () => Screen.fullScreen, v => Screen.fullScreen = v);

            var close = UILayout.MakeButton(panel, "CloseButton", "Close", new Vector2(260f, 64f), new Color(1f, 0.52f, 0.16f), null, 28f);
            var closeElement = close.GetComponent<LayoutElement>();
            closeElement.preferredHeight = 64f;
            close.onClick.AddListener(Close);
            items.Add(close);
            UILayout.LinkVertical(items);
            canvas.gameObject.SetActive(false);
        }

        RectTransform Row(string label)
        {
            var row = UILayout.NewRect(label + "Row", panel);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
            var text = UILayout.Text(row, "Label", label, 26f, UILayout.Ink, TextAlignmentOptions.MidlineLeft, false, false);
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = 26f;
            return row;
        }

        void AddSlider(string label, Func<float> get, Action<float> set)
        {
            var row = Row(label);
            var sliderRect = UILayout.NewRect("Slider", row);
            sliderRect.anchorMin = new Vector2(0.58f, 0.5f);
            sliderRect.anchorMax = new Vector2(1f, 0.5f);
            sliderRect.sizeDelta = new Vector2(0f, 28f);
            var background = UILayout.NewRect("Background", sliderRect);
            UILayout.Stretch(background, 0f, 0f, 6f, 6f);
            var bg = background.gameObject.AddComponent<Image>();
            bg.sprite = MapSprites.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.85f, 0.8f, 0.9f);
            var fillArea = UILayout.NewRect("FillArea", sliderRect);
            UILayout.Stretch(fillArea, 6f, 6f, 6f, 6f);
            var fill = UILayout.NewRect("Fill", fillArea);
            UILayout.Stretch(fill);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = MapSprites.Rounded;
            fillImage.type = Image.Type.Sliced;
            fillImage.color = new Color(1f, 0.32f, 0.62f);
            var handleArea = UILayout.NewRect("HandleArea", sliderRect);
            UILayout.Stretch(handleArea, 14f, 14f, 0f, 0f);
            var handle = UILayout.NewRect("Handle", handleArea);
            handle.sizeDelta = new Vector2(30f, 0f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = MapSprites.Circle;
            handleImage.color = new Color(1f, 0.82f, 0.18f);
            var outline = handle.gameObject.AddComponent<Outline>();
            outline.effectColor = UILayout.Ink;
            outline.effectDistance = new Vector2(2f, -2f);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = get();
            slider.onValueChanged.AddListener(v => set(v));
            sliderRect.gameObject.AddComponent<SliderMouseWheel>();
            sliderRect.gameObject.AddComponent<UIButtonFeedback>().hoverScale = 1.02f;
            items.Add(slider);
        }

        void AddToggle(string label, Func<bool> get, Action<bool> set)
        {
            var row = Row(label);
            var toggleRect = UILayout.NewRect("Toggle", row);
            toggleRect.anchorMin = new Vector2(1f, 0.5f);
            toggleRect.anchorMax = new Vector2(1f, 0.5f);
            toggleRect.pivot = new Vector2(1f, 0.5f);
            toggleRect.sizeDelta = new Vector2(96f, 44f);
            var bg = toggleRect.gameObject.AddComponent<Image>();
            bg.sprite = MapSprites.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.85f, 0.8f, 0.9f);
            var offKnob = UILayout.NewRect("OffKnob", toggleRect);
            offKnob.anchorMin = new Vector2(0f, 0.5f);
            offKnob.anchorMax = new Vector2(0f, 0.5f);
            offKnob.pivot = new Vector2(0f, 0.5f);
            offKnob.anchoredPosition = new Vector2(4f, 0f);
            offKnob.sizeDelta = new Vector2(36f, 36f);
            var offImage = offKnob.gameObject.AddComponent<Image>();
            offImage.sprite = MapSprites.Circle;
            offImage.color = new Color(0.55f, 0.5f, 0.6f);
            offImage.raycastTarget = false;
            var knob = UILayout.NewRect("Check", toggleRect);
            knob.anchorMin = new Vector2(1f, 0.5f);
            knob.anchorMax = new Vector2(1f, 0.5f);
            knob.pivot = new Vector2(1f, 0.5f);
            knob.anchoredPosition = new Vector2(-4f, 0f);
            knob.sizeDelta = new Vector2(36f, 36f);
            var knobImage = knob.gameObject.AddComponent<Image>();
            knobImage.sprite = MapSprites.Circle;
            knobImage.color = new Color(0.2f, 0.75f, 0.36f);
            var toggle = toggleRect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = knobImage;
            toggle.isOn = get();
            offImage.enabled = !toggle.isOn;
            toggle.onValueChanged.AddListener(v =>
            {
                offImage.enabled = !v;
                set(v);
            });
            toggleRect.gameObject.AddComponent<UIButtonFeedback>();
            items.Add(toggle);
        }

        void Show()
        {
            if (open) return;
            open = true;
            canvas.gameObject.SetActive(true);
            group.interactable = true;
            group.blocksRaycasts = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            CursorManager.OpenMenu(this);
            HaloKartInput.Locked = true;
            UILayout.Select(items[0]);
            GameAudio.Play(Sfx.Whoosh, 0.5f, 1.1f);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            closedFrame = Time.frameCount;
            group.interactable = false;
            group.blocksRaycasts = false;
            canvas.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
            CursorManager.CloseMenu(this);
            HaloKartInput.Locked = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        void Update()
        {
            if (!open) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) Close();
        }
    }

    public class SliderMouseWheel : MonoBehaviour, IScrollHandler
    {
        public float step = 0.05f;

        public void OnScroll(PointerEventData eventData)
        {
            var slider = GetComponent<Slider>();
            if (!slider || !slider.IsInteractable()) return;
            slider.value = Mathf.Clamp(slider.value + Mathf.Sign(eventData.scrollDelta.y) * step, slider.minValue, slider.maxValue);
        }
    }
}
