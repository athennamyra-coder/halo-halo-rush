using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>Scrolls a one-line title sideways when it is too long to fit (like a car radio display).</summary>
    public class PhoneMarquee : MonoBehaviour
    {
        public float speed = 40f;
        public float pause = 1.4f;

        RectTransform viewport;
        TextMeshProUGUI label;
        float offset;
        float wait;
        string shown;

        public TextMeshProUGUI Label => label;

        public static PhoneMarquee Create(Transform parent, string name, float width, float height, float fontSize, Color color, bool bold)
        {
            var root = PhoneKit.Rect(name, parent);
            root.sizeDelta = new Vector2(width, height);
            root.gameObject.AddComponent<RectMask2D>();
            var marquee = root.gameObject.AddComponent<PhoneMarquee>();
            marquee.viewport = root;
            marquee.label = PhoneKit.Text(root, "Text", "", fontSize, color, TextAlignmentOptions.MidlineLeft, bold);
            marquee.label.overflowMode = TextOverflowModes.Overflow;
            var rect = marquee.label.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, 0f);
            return marquee;
        }

        public void SetText(string text)
        {
            if (text == shown) return;
            shown = text;
            label.text = text;
            float preferred = label.GetPreferredValues(text, 9999f, 0f).x;
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(preferred + 4f, viewport.rect.width), 0f);
            offset = 0f;
            wait = pause;
            label.rectTransform.anchoredPosition = Vector2.zero;
        }

        void Update()
        {
            if (!label) return;
            float overflow = label.rectTransform.sizeDelta.x - viewport.rect.width;
            if (overflow <= 2f)
            {
                label.rectTransform.anchoredPosition = Vector2.zero;
                return;
            }
            if (wait > 0f)
            {
                wait -= Time.unscaledDeltaTime;
                return;
            }
            offset += speed * Time.unscaledDeltaTime;
            if (offset > overflow + 30f)
            {
                offset = 0f;
                wait = pause;
            }
            label.rectTransform.anchoredPosition = new Vector2(-Mathf.Min(offset, overflow), 0f);
        }
    }
}
