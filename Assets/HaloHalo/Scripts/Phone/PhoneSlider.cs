using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// Thin rounded slider (song progress and volume). Dragged with the mouse only; it never takes
    /// keyboard focus, so the arrow keys keep steering the kart.
    /// </summary>
    public class PhoneSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<float> onChanged;
        public Action onReleased;

        RectTransform track;
        RectTransform fill;
        RectTransform knob;
        float value;
        bool dragging;

        public bool Dragging => dragging;

        public float Value
        {
            get => value;
            set
            {
                this.value = Mathf.Clamp01(value);
                Refresh();
            }
        }

        public static PhoneSlider Create(Transform parent, string name, float width, Color fillColor, Color trackColor)
        {
            var root = PhoneKit.Rect(name, parent);
            root.sizeDelta = new Vector2(width, 28f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;
            var slider = root.gameObject.AddComponent<PhoneSlider>();
            var trackImage = PhoneKit.Image(root, "Track", trackColor, 3f);
            slider.track = trackImage.rectTransform;
            PhoneKit.Place(slider.track, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 6f));
            var fillImage = PhoneKit.Image(slider.track, "Fill", fillColor, 3f);
            slider.fill = fillImage.rectTransform;
            slider.fill.anchorMin = new Vector2(0f, 0f);
            slider.fill.anchorMax = new Vector2(0f, 1f);
            slider.fill.pivot = new Vector2(0f, 0.5f);
            slider.fill.anchoredPosition = Vector2.zero;
            var knobImage = PhoneKit.Image(slider.track, "Knob", Color.white, 0f, PhoneSprites.Circle);
            knobImage.preserveAspect = false;
            slider.knob = knobImage.rectTransform;
            slider.knob.sizeDelta = new Vector2(16f, 16f);
            slider.knob.anchorMin = slider.knob.anchorMax = new Vector2(0f, 0.5f);
            var rim = knobImage.gameObject.AddComponent<Shadow>();
            rim.effectColor = new Color(0f, 0f, 0f, 0.3f);
            rim.effectDistance = new Vector2(0f, -1.5f);
            slider.Refresh();
            return slider;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            dragging = true;
            SetFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            SetFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            dragging = false;
            onReleased?.Invoke();
        }

        void OnDisable()
        {
            dragging = false;
        }

        void SetFromPointer(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out var local)) return;
            float width = track.rect.width;
            value = Mathf.Clamp01((local.x + width * track.pivot.x) / Mathf.Max(1f, width));
            Refresh();
            onChanged?.Invoke(value);
        }

        void Refresh()
        {
            if (!track) return;
            float width = track.sizeDelta.x;
            fill.sizeDelta = new Vector2(width * value, 0f);
            knob.anchoredPosition = new Vector2(width * value, 0f);
        }
    }
}
