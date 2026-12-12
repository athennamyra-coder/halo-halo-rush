using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class HaloHaloProgressUI : MonoBehaviour
    {
        public static readonly Vector2 GlassSize = new Vector2(84f, 120f);
        /// <summary>Width of the cup panel on the left edge (the phone opens just right of it).</summary>
        public static float PanelWidth => GlassSize.x + 28f;

        Canvas canvas;
        RectTransform glass;
        readonly List<Image> layers = new List<Image>();
        TextMeshProUGUI label;
        CanvasGroup group;
        float pulse;
        int shown;

        public static HaloHaloProgressUI Create(Transform parent)
        {
            var canvas = UILayout.CreateCanvas("HaloHaloProgressCanvas", 34, parent);
            var ui = canvas.gameObject.AddComponent<HaloHaloProgressUI>();
            ui.canvas = canvas;
            ui.Build(UILayout.SafeArea(canvas));
            ui.Refresh(false);
            return ui;
        }

        void Build(RectTransform safe)
        {
            var root = UILayout.NewRect("HaloHaloGlass", safe);
            UILayout.Place(root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -40f), new Vector2(PanelWidth, GlassSize.y + 52f));
            UILayout.Panel(root, new Color(0.15f, 0.08f, 0.25f, 0.72f), new Color(1f, 0.82f, 0.18f), 4f);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            glass = BuildGlass(root, GlassSize, layers);
            glass.anchoredPosition = new Vector2(0f, 10f);
            label = UILayout.Text(root, "Label", "", 18f, Color.white, TextAlignmentOptions.Center, true, false);
            UILayout.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(GlassSize.x + 20f, 24f));
        }

        public static RectTransform BuildGlass(RectTransform parent, Vector2 size, List<Image> layers)
        {
            var glass = UILayout.NewRect("Glass", parent);
            UILayout.Place(glass, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var outline = glass.gameObject.AddComponent<Image>();
            outline.sprite = MapSprites.Rounded;
            outline.type = Image.Type.Sliced;
            outline.color = new Color(0.85f, 0.95f, 1f, 0.35f);
            outline.raycastTarget = false;
            float inner = size.y - 14f;
            int count = LevelCatalog.Levels.Length;
            for (int i = 0; i < count; i++)
            {
                var layerRect = UILayout.NewRect("Layer_" + i, glass);
                float h = inner / count;
                UILayout.Place(layerRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 7f + h * i), new Vector2(size.x - 14f, h - 2f));
                var image = layerRect.gameObject.AddComponent<Image>();
                image.sprite = MapSprites.Rounded;
                image.type = Image.Type.Sliced;
                image.color = IngredientInfo.Color(LevelCatalog.Levels[i].Ingredient);
                image.raycastTarget = false;
                image.enabled = false;
                layers.Add(image);
            }
            var rim = UILayout.NewRect("Rim", glass);
            UILayout.Place(rim, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x + 8f, 10f));
            var rimImage = rim.gameObject.AddComponent<Image>();
            rimImage.sprite = MapSprites.Rounded;
            rimImage.type = Image.Type.Sliced;
            rimImage.color = new Color(1f, 1f, 1f, 0.85f);
            rimImage.raycastTarget = false;
            return glass;
        }

        public void Refresh(bool celebrate)
        {
            int count = 0;
            for (int i = 0; i < layers.Count; i++)
            {
                bool full = IngredientInventory.LevelComplete(LevelCatalog.Levels[i].Number);
                layers[i].enabled = full;
                if (full) count++;
            }
            if (celebrate && count > shown) pulse = 1f;
            shown = count;
            label.text = "Halo-Halo " + count + "/" + layers.Count;
        }

        public void SetVisible(bool visible)
        {
            if (group) group.alpha = visible ? 1f : 0f;
        }

        void Update()
        {
            if (!glass) return;
            var dialogue = DialogueUI.Instance;
            bool hide = dialogue && dialogue.IsOpen;
            if (group) group.alpha = Mathf.MoveTowards(group.alpha, hide ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 1.2f);
            glass.localScale = Vector3.one * (1f + Mathf.Sin(pulse * Mathf.PI * 3f) * pulse * 0.18f);
        }

        public static IEnumerator Finale()
        {
            var canvas = UILayout.CreateCanvas("HaloHaloFinaleCanvas", 75);
            var safe = UILayout.SafeArea(canvas);
            var dim = UILayout.NewRect("Dim", canvas.transform);
            UILayout.Stretch(dim);
            dim.SetAsFirstSibling();
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0.1f, 0.04f, 0.16f, 0f);
            var layers = new List<Image>();
            var glass = BuildGlass(safe, new Vector2(260f, 360f), layers);
            glass.anchoredPosition = new Vector2(0f, 30f);
            var title = UILayout.Text(safe, "Title", StoryLines.FinaleLine, 44f, new Color(1f, 0.86f, 0.2f), TextAlignmentOptions.Center, true, true);
            UILayout.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1400f, 120f));
            var caption = UILayout.Text(safe, "Caption", "", 30f, Color.white, TextAlignmentOptions.Center, true, true);
            UILayout.Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1200f, 80f));
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                dimImage.color = new Color(0.1f, 0.04f, 0.16f, Mathf.Lerp(0f, 0.8f, t / 0.5f));
                yield return null;
            }
            for (int i = 0; i < layers.Count; i++)
            {
                var ingredient = LevelCatalog.Levels[i].Ingredient;
                bool have = IngredientInventory.Has(ingredient) || i == layers.Count - 1;
                if (!have) continue;
                layers[i].enabled = true;
                var rect = layers[i].rectTransform;
                Vector3 baseScale = rect.localScale;
                caption.text = "+ " + IngredientInfo.Name(ingredient) + " (" + Mathf.Max(1, IngredientInventory.Amount(ingredient)) + ")";
                caption.color = IngredientInfo.Color(ingredient);
                GameAudio.Play(Sfx.Pickup, 0.9f, 0.9f + i * 0.08f);
                float k = 0f;
                while (k < 0.6f)
                {
                    k += Time.unscaledDeltaTime;
                    float s = Mathf.Clamp01(k / 0.35f);
                    rect.localScale = new Vector3(baseScale.x, baseScale.y * s, 1f);
                    yield return null;
                }
                rect.localScale = baseScale;
            }
            caption.text = "Halo-Halo!";
            caption.color = new Color(1f, 0.86f, 0.2f);
            GameAudio.Play(Sfx.Fanfare, 0.9f);
            float hold = 0f;
            while (hold < 2.2f)
            {
                hold += Time.unscaledDeltaTime;
                glass.localScale = Vector3.one * (1f + Mathf.Sin(hold * 6f) * 0.03f);
                yield return null;
            }
            Object.Destroy(canvas.gameObject);
        }
    }
}
