using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>Little bouncing bars that move while a phone song is playing and rest flat when paused.</summary>
    public class PhoneEqualizer : MonoBehaviour
    {
        RectTransform[] bars;
        float height;
        float level;

        public static PhoneEqualizer Create(Transform parent, string name, int count, Vector2 size, Color color)
        {
            var root = PhoneKit.Rect(name, parent);
            root.sizeDelta = size;
            var eq = root.gameObject.AddComponent<PhoneEqualizer>();
            eq.height = size.y;
            eq.bars = new RectTransform[count];
            float gap = size.x * 0.12f;
            float barWidth = (size.x - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                var bar = PhoneKit.Image(root, "Bar" + i, color, barWidth * 0.5f);
                var rect = bar.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
                rect.pivot = new Vector2(0f, 0f);
                rect.anchoredPosition = new Vector2(i * (barWidth + gap), 0f);
                rect.sizeDelta = new Vector2(barWidth, size.y * 0.25f);
                eq.bars[i] = rect;
            }
            return eq;
        }

        public void SetColor(Color color)
        {
            foreach (var bar in bars) bar.GetComponent<Image>().color = color;
        }

        void Update()
        {
            var player = MusicPlayer.Instance;
            bool playing = player && player.IsPlaying && !AudioListener.pause;
            level = Mathf.MoveTowards(level, playing ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            float t = Time.unscaledTime;
            for (int i = 0; i < bars.Length; i++)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(t * (7.3f + i * 2.1f) + i * 1.7f) * Mathf.Sin(t * (3.1f + i) + i);
                float h = Mathf.Lerp(0.22f, 0.3f + 0.7f * Mathf.Abs(wave), level);
                var size = bars[i].sizeDelta;
                bars[i].sizeDelta = new Vector2(size.x, Mathf.Max(size.x, height * h));
            }
        }
    }
}
