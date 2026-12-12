using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// Small helpers that build the phone's UI pieces in code with the same look everywhere:
    /// colours, rounded images, TextMeshPro labels, tappable areas and easing curves.
    /// </summary>
    public static class PhoneKit
    {
        public static readonly Color Ink = new Color(0.07f, 0.07f, 0.1f, 1f);
        public static readonly Color SubText = new Color(0.36f, 0.37f, 0.42f, 1f);
        public static readonly Color Hairline = new Color(0f, 0f, 0f, 0.08f);
        public static readonly Color Frost = new Color(0.96f, 0.965f, 0.985f, 0.74f);
        public static readonly Color BannerFrost = new Color(1f, 1f, 1f, 0.92f);
        public static readonly Color Bezel = new Color(0.05f, 0.05f, 0.07f, 1f);
        public static readonly Color BadgeRed = new Color(1f, 0.23f, 0.19f, 1f);
        public static readonly Color MessageGreen = new Color(0.2f, 0.8f, 0.36f, 1f);
        public static readonly Color MessageGreenDark = new Color(0.09f, 0.62f, 0.27f, 1f);
        public static readonly Color MusicOrange = new Color(1f, 0.58f, 0.2f, 1f);
        public static readonly Color MusicPink = new Color(1f, 0.22f, 0.5f, 1f);
        public static readonly Color Accent = new Color(1f, 0.22f, 0.5f, 1f);
        public static readonly Color BubbleGray = new Color(0.9f, 0.91f, 0.94f, 1f);

        public static RectTransform Rect(string name, Transform parent)
        {
            return UILayout.NewRect(name, parent);
        }

        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            UILayout.Place(rect, anchor, pivot, position, size);
            return rect;
        }

        /// <summary>Plain image that does not catch clicks. radius &gt; 0 makes it a rounded rectangle.</summary>
        public static Image Image(Transform parent, string name, Color color, float radius = 0f, Sprite sprite = null)
        {
            var rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (sprite)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
            }
            else if (radius > 0f) PhoneSprites.Round(image, radius);
            return image;
        }

        /// <summary>White icon tinted with a colour.</summary>
        public static Image Icon(Transform parent, string name, Sprite sprite, Color color, float size)
        {
            var image = Image(parent, name, color, 0f, sprite);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        /// <summary>TextMeshPro label using the game's body font (no outline), dark by default.</summary>
        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft, bool bold = false)
        {
            var tmp = UILayout.Text(parent, name, text, size, color, alignment, false, false);
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = Cut(tmp);
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>
        /// "..." when the text's font has an ellipsis for its current style, otherwise a plain cut.
        /// Uses the same lookup TextMeshPro uses (style + weight + fallbacks), because the game font has no
        /// ellipsis for bold or italic text and TextMeshPro would print a warning every time.
        /// Call it again after changing a text's fontStyle.
        /// </summary>
        public static TextOverflowModes Cut(TMP_Text tmp)
        {
            var font = tmp ? tmp.font : null;
            if (!font) return TextOverflowModes.Truncate;
            var weight = (tmp.fontStyle & FontStyles.Bold) != 0 ? FontWeight.Bold : tmp.fontWeight;
            var ellipsis = TMP_FontAssetUtilities.GetCharacterFromFontAsset(0x2026, font, true, tmp.fontStyle, weight, out _);
            return ellipsis != null ? TextOverflowModes.Ellipsis : TextOverflowModes.Truncate;
        }

        /// <summary>Makes an object clickable/tappable. It never takes keyboard focus, so Space (drift) and Enter cannot press it.</summary>
        public static PhoneTap Tap(GameObject go, Action onTap, bool pressScale = true)
        {
            var graphic = go.GetComponent<Graphic>();
            if (!graphic)
            {
                var hit = go.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);
                graphic = hit;
            }
            graphic.raycastTarget = true;
            var tap = go.GetComponent<PhoneTap>();
            if (!tap) tap = go.AddComponent<PhoneTap>();
            tap.onTap = onTap;
            tap.pressScale = pressScale;
            return tap;
        }

        /// <summary>Circular picture (avatar or album art) clipped by a circle mask.</summary>
        public static Image CircleImage(Transform parent, string name, float size, Color background, out Image picture)
        {
            var frame = Image(parent, name, background, 0f, PhoneSprites.Circle);
            frame.preserveAspect = false;
            frame.rectTransform.sizeDelta = new Vector2(size, size);
            var mask = frame.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            picture = Image(frame.transform, "Picture", Color.white);
            UILayout.Stretch(picture.rectTransform);
            picture.preserveAspect = true;
            return frame;
        }

        /// <summary>Rounded square picture used for album art; shows a coloured square with a note when there is no sprite.</summary>
        public static RectTransform AlbumArt(Transform parent, string name, float size, float radius, out Image art, out Image note)
        {
            var frame = Image(parent, name, Color.white, radius);
            frame.rectTransform.sizeDelta = new Vector2(size, size);
            var mask = frame.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            art = Image(frame.transform, "Art", Color.white);
            UILayout.Stretch(art.rectTransform);
            art.preserveAspect = false;
            note = Icon(frame.transform, "Note", PhoneSprites.MusicNote, new Color(1f, 1f, 1f, 0.92f), size * 0.5f);
            note.rectTransform.anchorMin = note.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            note.rectTransform.anchoredPosition = Vector2.zero;
            return frame.rectTransform;
        }

        /// <summary>Fills an AlbumArt with a song's image, or with its placeholder colour and note.</summary>
        public static void SetArt(Image frame, Image art, Image note, SongData song)
        {
            var sprite = song ? song.albumArt : null;
            art.sprite = sprite;
            art.color = sprite ? Color.white : (song ? song.PlaceholderColor : new Color(0.75f, 0.75f, 0.8f));
            note.enabled = !sprite;
            if (frame) frame.color = Color.white;
        }

        /// <summary>Red counter badge (hidden when count is 0).</summary>
        public static TextMeshProUGUI Badge(Transform parent, string name, float size, out Image badge)
        {
            badge = Image(parent, name, BadgeRed, 0f, PhoneSprites.Circle);
            badge.preserveAspect = false;
            badge.rectTransform.sizeDelta = new Vector2(size, size);
            var label = Text(badge.transform, "Count", "", size * 0.62f, Color.white, TextAlignmentOptions.Center, true);
            UILayout.Stretch(label.rectTransform);
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        public static void SetBadge(Image badge, TextMeshProUGUI label, int count)
        {
            if (!badge) return;
            badge.gameObject.SetActive(count > 0);
            if (count <= 0) return;
            label.text = count > 9 ? "9+" : count.ToString();
            float width = count > 9 ? badge.rectTransform.sizeDelta.y * 1.4f : badge.rectTransform.sizeDelta.y;
            badge.rectTransform.sizeDelta = new Vector2(width, badge.rectTransform.sizeDelta.y);
            badge.sprite = count > 9 ? PhoneSprites.Rounded : PhoneSprites.Circle;
            if (count > 9) PhoneSprites.Round(badge, badge.rectTransform.sizeDelta.y * 0.5f);
            else badge.type = UnityEngine.UI.Image.Type.Simple;
        }

        /// <summary>Formats seconds as m:ss.</summary>
        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        /// <summary>Height a TextMeshPro text needs at a given width, limited to maxLines (text gets "..." when cut).</summary>
        public static float FitHeight(TextMeshProUGUI tmp, string text, float width, int maxLines)
        {
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = Cut(tmp);
            tmp.text = text;
            if (string.IsNullOrEmpty(text)) return 0f;
            float line = tmp.GetPreferredValues("Ag", width, 0f).y;
            float full = tmp.GetPreferredValues(text, width, 0f).y;
            float max = line * maxLines + line * 0.25f;
            return Mathf.Min(full, max);
        }

        // ---------- Easing (all UI animation uses unscaled time) ----------

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }

        public static float EaseOutCubic(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        public static float EaseInCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }
    }
}
