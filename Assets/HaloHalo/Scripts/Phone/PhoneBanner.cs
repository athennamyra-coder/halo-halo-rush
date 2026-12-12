using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// Small phone notification in the left lane, under the coin counter, so it never covers the road.
    /// New messages slide in from the left edge, stay 3 s + 0.05 s per character (max 7 s) and slide back out.
    /// It never pauses the game and needs no click; clicking the card (or pressing P) opens the phone on that
    /// chat, which also has the full text when a long line is cut short here. Extra messages wait in a queue,
    /// shown as stacked cards with a "+N" count. Song changes use a one-line variant.
    /// Only the card catches mouse clicks, so it never blocks driving.
    /// </summary>
    public class PhoneBanner : MonoBehaviour
    {
        public const float SlideInTime = 0.25f;
        public const float SlideOutTime = 0.2f;
        public const float BaseHold = 3f;
        public const float HoldPerCharacter = 0.05f;
        public const float MaxHold = 7f;
        public const float SongHold = 2.5f;
        /// <summary>Card width in canvas units (1920 x 1080 reference), about a fifth of the screen.</summary>
        public const float CardWidth = 450f;

        const float Pad = 12f;
        const float AvatarSize = 42f;
        const float BadgeSize = 18f;
        const float Gap = 10f;
        const float Radius = 16f;
        const float SenderHeight = 24f;
        const float Peek = 6f;
        const float SongHeight = 46f;
        const float PillHeight = 22f;
        const int TagalogLines = 4;
        const int EnglishLines = 3;

        class Item
        {
            public MessageData message;
            public SongData song;
        }

        static PhoneBanner instance;

        PhoneSystem system;
        readonly List<Item> queue = new List<Item>();
        Item current;
        Coroutine runner;
        bool suppressed;
        float shake;
        float width;
        float cardHeight;
        float stackDepth;
        float posX = -2000f;
        float posY;

        RectTransform root;
        CanvasGroup group;
        RectTransform card;
        RectTransform shadow;
        RectTransform stack1;
        RectTransform stack2;
        RectTransform messageBody;
        RectTransform songBody;
        RectTransform morePill;
        RectTransform hintPill;
        Image appTile;
        Image appGlyph;
        Image avatar;
        TextMeshProUGUI avatarInitial;
        TextMeshProUGUI when;
        TextMeshProUGUI sender;
        TextMeshProUGUI tagalog;
        TextMeshProUGUI english;
        TextMeshProUGUI moreLabel;
        TextMeshProUGUI hintLabel;
        TextMeshProUGUI songLine;
        Image songArt;
        Image songNote;
        Image songTile;

        /// <summary>True while a message (not a song notice) is showing or waiting to show.</summary>
        public static bool Busy => instance && instance.HasMessages;

        public MessageData CurrentMessage => current != null ? current.message : null;
        public SongData CurrentSong => current != null ? current.song : null;

        bool HasMessages
        {
            get
            {
                if (current != null && current.message != null) return true;
                foreach (var item in queue) if (item.message != null) return true;
                return false;
            }
        }

        int PendingMessages
        {
            get
            {
                int n = 0;
                foreach (var item in queue) if (item.message != null) n++;
                return n;
            }
        }

        public static PhoneBanner Create(RectTransform canvas, PhoneSystem system)
        {
            var rect = PhoneKit.Rect("Banner", canvas);
            TopLeft(rect, Vector2.zero, Vector2.zero);
            var banner = rect.gameObject.AddComponent<PhoneBanner>();
            banner.system = system;
            banner.root = rect;
            banner.Build();
            instance = banner;
            return banner;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Build()
        {
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Everything hangs from the root's top-left corner; the card is the top-left-most piece.
            stack2 = PhoneKit.Image(root, "Stack2", new Color(1f, 1f, 1f, 0.55f), Radius).rectTransform;
            stack1 = PhoneKit.Image(root, "Stack1", new Color(1f, 1f, 1f, 0.75f), Radius).rectTransform;
            foreach (var s in new[] { stack1, stack2 }) Corner(s);
            shadow = PhoneSprites.Shadow(PhoneKit.Image(root, "Shadow", new Color(0f, 0f, 0f, 0.4f)), 16f).rectTransform;
            Corner(shadow);

            var cardImage = PhoneKit.Image(root, "Card", PhoneKit.BannerFrost, Radius);
            card = cardImage.rectTransform;
            Corner(card);
            PhoneKit.Tap(card.gameObject, OnTap, false);

            // Message: avatar (with a small Messages badge) | sender + "now" / Tagalog / English.
            messageBody = PhoneKit.Rect("Body", card);
            var frame = PhoneKit.CircleImage(messageBody, "Avatar", AvatarSize, new Color(0.56f, 0.3f, 0.9f), out avatar);
            TopLeft(frame.rectTransform, Vector2.zero, new Vector2(AvatarSize, AvatarSize));
            avatarInitial = PhoneKit.Text(frame.transform, "Initial", "", 20f, Color.white, TextAlignmentOptions.Center, true);
            UILayout.Stretch(avatarInitial.rectTransform);
            appTile = PhoneKit.Image(messageBody, "AppBadge", Color.white, 0f, system.messagesAppIcon ? system.messagesAppIcon : PhoneSprites.AppTile(PhoneKit.MessageGreen, PhoneKit.MessageGreenDark));
            float badge = AvatarSize - BadgeSize + 4f;
            TopLeft(appTile.rectTransform, new Vector2(badge, -badge), new Vector2(BadgeSize, BadgeSize));
            appGlyph = PhoneKit.Icon(appTile.transform, "Glyph", PhoneSprites.ChatBubble, Color.white, BadgeSize * 0.62f);
            appGlyph.rectTransform.anchorMin = appGlyph.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            appGlyph.enabled = !system.messagesAppIcon;
            sender = PhoneKit.Text(messageBody, "Sender", "", 19f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft, true);
            sender.textWrappingMode = TextWrappingModes.NoWrap;
            sender.overflowMode = PhoneKit.Cut(sender);
            when = PhoneKit.Text(messageBody, "When", "now", 14f, PhoneKit.SubText, TextAlignmentOptions.MidlineRight);
            when.rectTransform.anchorMin = when.rectTransform.anchorMax = new Vector2(1f, 1f);
            when.rectTransform.pivot = new Vector2(1f, 1f);
            when.rectTransform.sizeDelta = new Vector2(60f, SenderHeight);
            tagalog = PhoneKit.Text(messageBody, "Tagalog", "", 18f, PhoneKit.Ink, TextAlignmentOptions.TopLeft);
            english = PhoneKit.Text(messageBody, "English", "", 15f, new Color(0.4f, 0.41f, 0.46f), TextAlignmentOptions.TopLeft);
            english.fontStyle = FontStyles.Italic;
            english.overflowMode = PhoneKit.Cut(english);
            foreach (var t in new[] { sender, tagalog, english }) TopLeft(t.rectTransform, Vector2.zero, new Vector2(100f, SenderHeight));

            // Song: album art tile + one line "Now Playing: Title – Artist".
            songBody = PhoneKit.Rect("SongBody", card);
            UILayout.Stretch(songBody);
            songTile = PhoneKit.Image(songBody, "AppIcon", Color.white, 0f, system.musicAppIcon ? system.musicAppIcon : PhoneSprites.AppTile(PhoneKit.MusicOrange, PhoneKit.MusicPink));
            songTile.rectTransform.anchorMin = songTile.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            songTile.rectTransform.pivot = new Vector2(0f, 0.5f);
            songTile.rectTransform.anchoredPosition = new Vector2(Pad - 2f, 0f);
            songTile.rectTransform.sizeDelta = new Vector2(30f, 30f);
            var art = PhoneKit.AlbumArt(songTile.transform, "Art", 30f, 7f, out songArt, out songNote);
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
            art.anchoredPosition = Vector2.zero;
            songLine = PhoneKit.Text(songBody, "Line", "", 17f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft);
            songLine.textWrappingMode = TextWrappingModes.NoWrap;
            songLine.overflowMode = PhoneKit.Cut(songLine);
            songLine.rectTransform.anchorMin = new Vector2(0f, 0f);
            songLine.rectTransform.anchorMax = new Vector2(1f, 1f);
            songLine.rectTransform.offsetMin = new Vector2(Pad + 36f, 0f);
            songLine.rectTransform.offsetMax = new Vector2(-Pad, 0f);

            var more = PhoneKit.Image(root, "More", new Color(0.1f, 0.1f, 0.14f, 0.85f), 11f);
            morePill = more.rectTransform;
            Corner(morePill);
            morePill.sizeDelta = new Vector2(44f, PillHeight);
            moreLabel = PhoneKit.Text(morePill, "Count", "+1", 14f, Color.white, TextAlignmentOptions.Center, true);
            UILayout.Stretch(moreLabel.rectTransform);

            var hint = PhoneKit.Image(root, "Hint", new Color(0.1f, 0.1f, 0.14f, 0.7f), 11f);
            hintPill = hint.rectTransform;
            Corner(hintPill);
            hintLabel = PhoneKit.Text(hintPill, "Label", system.phoneKey + ": Phone", 14f, Color.white, TextAlignmentOptions.Center, true);
            UILayout.Stretch(hintLabel.rectTransform);
            float hintWidth = hintLabel.GetPreferredValues(hintLabel.text, 400f, 0f).x + 18f;
            hintPill.sizeDelta = new Vector2(hintWidth, PillHeight);
            Hide();
        }

        static void Corner(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
        }

        static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            Corner(rect);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // ---------- Queue ----------

        /// <summary>Queues a message. Messages go before any waiting "Now Playing" notice.</summary>
        public void Enqueue(MessageData message)
        {
            if (message == null) return;
            int index = queue.FindIndex(i => i.song);
            var item = new Item { message = message };
            if (index >= 0) queue.Insert(index, item);
            else queue.Add(item);
            Kick();
        }

        /// <summary>Queues a one-line "Now Playing" notice (replaces one that is still waiting).</summary>
        public void EnqueueSong(SongData song)
        {
            if (!song) return;
            queue.RemoveAll(i => i.song);
            queue.Add(new Item { song = song });
            Kick();
        }

        /// <summary>Hides the banner at once and drops anything waiting (new level, scene change).</summary>
        public void Clear()
        {
            if (runner != null) StopCoroutine(runner);
            runner = null;
            queue.Clear();
            current = null;
            suppressed = false;
            Hide();
        }

        /// <summary>While the phone is open the banner is hidden; messages appear inside the phone instead.</summary>
        public void Suppress(bool value)
        {
            if (suppressed == value) return;
            if (value)
            {
                Clear();
                suppressed = true;
            }
            else
            {
                suppressed = false;
                Kick();
            }
        }

        void Kick()
        {
            if (runner == null && !suppressed && queue.Count > 0 && isActiveAndEnabled) runner = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            // Wait one frame so messages sent in the same frame as a song change are shown first.
            yield return null;
            while (queue.Count > 0 && !suppressed)
            {
                current = queue[0];
                queue.RemoveAt(0);
                // Skip a "Now Playing" notice for a song that is no longer playing.
                var player = MusicPlayer.Instance;
                if (current.song && player && (player.Current != current.song || !player.IsPlaying))
                {
                    current = null;
                    continue;
                }
                Layout(current);
                // Slides in from the left edge into the left lane, lined up with the coin counter above it.
                float shownX = UILayout.SafeMargin;
                float hiddenX = -(width + 60f);
                posY = -PhoneSystem.LeftLaneTop;
                group.alpha = 1f;
                group.blocksRaycasts = true;
                if (current.message != null) system.PlayDing();
                float t = 0f;
                while (t < SlideInTime)
                {
                    t += Time.unscaledDeltaTime;
                    posX = Mathf.LerpUnclamped(hiddenX, shownX, PhoneKit.EaseOutBack(t / SlideInTime));
                    UpdateStack();
                    yield return null;
                }
                posX = shownX;
                if (current.message != null) shake = 1f;
                float hold = current.message != null ? Mathf.Clamp(BaseHold + HoldPerCharacter * current.message.ReadLength, BaseHold, MaxHold) : SongHold;
                t = 0f;
                while (t < hold)
                {
                    t += Time.unscaledDeltaTime;
                    UpdateStack();
                    yield return null;
                }
                t = 0f;
                while (t < SlideOutTime)
                {
                    t += Time.unscaledDeltaTime;
                    posX = Mathf.Lerp(shownX, hiddenX, PhoneKit.EaseInCubic(t / SlideOutTime));
                    yield return null;
                }
                current = null;
                Hide();
            }
            runner = null;
        }

        // ---------- Layout ----------

        void Layout(Item item)
        {
            float full = Mathf.Min(CardWidth, Mathf.Round(system.CanvasRect.rect.width * 0.3f));
            width = full;
            bool isMessage = item.message != null;
            messageBody.gameObject.SetActive(isMessage);
            songBody.gameObject.SetActive(!isMessage);
            if (isMessage)
            {
                var m = item.message;
                float textX = AvatarSize + Gap;
                float textWidth = width - Pad * 2f - textX;
                when.text = "now";
                when.rectTransform.anchoredPosition = Vector2.zero;
                sender.text = m.speaker;
                sender.rectTransform.anchoredPosition = new Vector2(textX, 0f);
                sender.rectTransform.sizeDelta = new Vector2(textWidth - 64f, SenderHeight);
                // Long lines are cut with "…" (the full text is in the phone's chat).
                float tagHeight = PhoneKit.FitHeight(tagalog, m.tagalog, textWidth, TagalogLines);
                tagalog.rectTransform.anchoredPosition = new Vector2(textX, -SenderHeight);
                tagalog.rectTransform.sizeDelta = new Vector2(textWidth, tagHeight);
                float engHeight = string.IsNullOrEmpty(m.english) ? 0f : PhoneKit.FitHeight(english, m.english, textWidth, EnglishLines);
                english.gameObject.SetActive(engHeight > 0f);
                english.rectTransform.anchoredPosition = new Vector2(textX, -SenderHeight - tagHeight - 2f);
                english.rectTransform.sizeDelta = new Vector2(textWidth, engHeight);
                float column = SenderHeight + tagHeight + (engHeight > 0f ? 2f + engHeight : 0f);
                float body = Mathf.Max(AvatarSize + 4f, column);
                TopLeft(messageBody, new Vector2(Pad, -(Pad - 2f)), new Vector2(width - Pad * 2f, body));
                avatar.sprite = m.avatar;
                avatar.enabled = m.avatar;
                avatarInitial.text = m.avatar || string.IsNullOrEmpty(m.speaker) ? "" : m.speaker.Substring(0, 1).ToUpperInvariant();
                cardHeight = (Pad - 2f) + body + Pad;
            }
            else
            {
                var song = item.song;
                PhoneKit.SetArt(null, songArt, songNote, song);
                songLine.text = "Now Playing: <b>" + song.DisplayTitle + "</b> – " + song.DisplayArtist;
                float preferred = songLine.GetPreferredValues(songLine.text, 4000f, 0f).x;
                width = Mathf.Clamp(preferred + Pad * 2f + 36f, 240f, full);
                cardHeight = SongHeight;
            }
            card.sizeDelta = new Vector2(width, cardHeight);
            card.anchoredPosition = Vector2.zero;
            shadow.sizeDelta = new Vector2(width + 32f, cardHeight + 32f);
            shadow.anchoredPosition = new Vector2(-16f, 16f - 5f);
            stack1.sizeDelta = new Vector2(width - 20f, 30f);
            stack2.sizeDelta = new Vector2(width - 40f, 30f);
            stack1.anchoredPosition = new Vector2(10f, -(cardHeight - 30f + Peek));
            stack2.anchoredPosition = new Vector2(20f, -(cardHeight - 30f + Peek * 2f));
            UpdateStack();
        }

        void UpdateStack()
        {
            int pending = PendingMessages;
            stack1.gameObject.SetActive(pending >= 1);
            stack2.gameObject.SetActive(pending >= 2);
            stackDepth = pending >= 2 ? Peek * 2f : pending == 1 ? Peek : 0f;
            float pillY = -(cardHeight + stackDepth + 5f);
            hintPill.gameObject.SetActive(current != null);
            hintPill.anchoredPosition = new Vector2(6f, pillY);
            morePill.gameObject.SetActive(pending > 0);
            if (pending > 0)
            {
                moreLabel.text = "+" + pending;
                morePill.anchoredPosition = new Vector2(width - morePill.sizeDelta.x - 6f, pillY);
            }
        }

        void Hide()
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            posX = -2000f;
            shake = 0f;
            root.anchoredPosition = new Vector2(posX, posY);
            // The banner is no longer at the top center, so the direction arrow never has to move down for it.
            DirectionPrompt.KeepBelow = 0f;
        }

        void OnTap()
        {
            if (current == null) return;
            system.OpenFromBanner(current.message, current.song);
        }

        void LateUpdate()
        {
            float offset = 0f;
            if (shake > 0f)
            {
                shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime / 0.4f);
                offset = Mathf.Sin(Time.unscaledTime * 62f) * 5f * shake;
            }
            root.anchoredPosition = new Vector2(posX + offset, posY);
        }
    }
}
