using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// Messages app: a conversation list (avatar, name, last message, time, unread count) and a chat
    /// thread with left-aligned bubbles (Tagalog in the bubble, English smaller underneath),
    /// newest at the bottom and scrolled down automatically.
    /// </summary>
    public class PhoneMessagesApp : MonoBehaviour
    {
        const float RowHeight = 78f;
        const float BubbleFont = 20f;
        const float EnglishFont = 15.5f;
        const float BubblePadX = 13f;
        const float BubblePadY = 9f;

        PhoneUI phone;
        RectTransform listPage;
        RectTransform chatPage;
        RectTransform listContent;
        ScrollRect listScroll;
        TextMeshProUGUI emptyLabel;
        RectTransform chatContent;
        ScrollRect chatScroll;
        Image chatAvatar;
        TextMeshProUGUI chatName;
        string speaker;
        bool chatDirty = true;
        float innerWidth;

        public string LastSpeaker => speaker;

        public void Build(PhoneUI owner, RectTransform messagesPage, RectTransform threadPage)
        {
            phone = owner;
            listPage = messagesPage;
            chatPage = threadPage;
            innerWidth = phone.Width - 2f * PhoneUI.BezelWidth;

            phone.Header(listPage, "Mensahe", "Home", () => phone.Show(PhoneUI.Page.Home), true);
            listScroll = MakeScroll(listPage, "Conversations", PhoneUI.LargeHeader + 4f, out listContent);
            emptyLabel = PhoneKit.Text(listPage, "Empty", "Wala pang mensahe.\n<size=80%><i>No messages yet.</i></size>", 18f, PhoneKit.SubText, TextAlignmentOptions.Center);
            emptyLabel.textWrappingMode = TextWrappingModes.Normal;
            PhoneKit.Place(emptyLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(innerWidth - 40f, 80f));

            var header = PhoneKit.Rect("Header", chatPage);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 58f);
            var line = PhoneKit.Image(header, "Line", PhoneKit.Hairline);
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
            var back = PhoneKit.Rect("Back", header);
            PhoneKit.Place(back, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(44f, 44f));
            PhoneKit.Tap(back.gameObject, () => phone.Show(PhoneUI.Page.Messages));
            var chevron = PhoneKit.Icon(back, "Chevron", PhoneSprites.Back, new Color(0.1f, 0.45f, 1f), 22f);
            PhoneKit.Place(chevron.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            var frame = PhoneKit.CircleImage(header, "Avatar", 38f, new Color(0.56f, 0.3f, 0.9f), out chatAvatar);
            PhoneKit.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(38f, 38f));
            chatName = PhoneKit.Text(header, "Name", "", 19f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft, true);
            PhoneKit.Place(chatName.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92f, 8f), new Vector2(innerWidth - 110f, 24f));
            var sub = PhoneKit.Text(header, "Status", "Text message", 13f, PhoneKit.SubText, TextAlignmentOptions.MidlineLeft);
            PhoneKit.Place(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92f, -12f), new Vector2(innerWidth - 110f, 18f));
            chatScroll = MakeScroll(chatPage, "Thread", 58f, out chatContent);

            MessageService.OnHistoryChanged += OnHistoryChanged;
        }

        void OnDestroy()
        {
            MessageService.OnHistoryChanged -= OnHistoryChanged;
        }

        ScrollRect MakeScroll(RectTransform page, string name, float top, out RectTransform content)
        {
            var viewport = PhoneKit.Rect(name, page);
            UILayout.Stretch(viewport, 0f, 0f, top, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            content = PhoneKit.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 12);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 28f;
            return scroll;
        }

        public void ResetForLevel()
        {
            speaker = null;
            chatDirty = true;
            Clear(listContent);
            Clear(chatContent);
        }

        public bool ShowingChatWith(string who) => chatPage.gameObject.activeInHierarchy && speaker == who;

        void OnHistoryChanged()
        {
            chatDirty = true;
            if (!phone.IsOpen) return;
            if (listPage.gameObject.activeInHierarchy) RebuildList();
            if (chatPage.gameObject.activeInHierarchy)
            {
                MessageService.MarkRead(speaker);
                if (chatDirty) RebuildChat();
            }
        }

        // ---------- Conversation list ----------

        public void ShowList()
        {
            RebuildList();
        }

        void RebuildList()
        {
            Clear(listContent);
            var latest = new List<MessageData>();
            var unread = new Dictionary<string, int>();
            var history = MessageService.History;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                var m = history[i];
                if (!unread.ContainsKey(m.speaker))
                {
                    unread[m.speaker] = 0;
                    latest.Add(m);
                }
                if (!m.read) unread[m.speaker]++;
            }
            emptyLabel.gameObject.SetActive(latest.Count == 0);
            foreach (var m in latest) Row(m, unread[m.speaker]);
            Canvas.ForceUpdateCanvases();
            listScroll.verticalNormalizedPosition = 1f;
        }

        void Row(MessageData m, int unreadCount)
        {
            var row = PhoneKit.Image(listContent, "Conversation_" + m.speaker, new Color(1f, 1f, 1f, 0.55f), 16f);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
            string who = m.speaker;
            PhoneKit.Tap(row.gameObject, () => phone.Show(PhoneUI.Page.Chat, who), false);
            var frame = PhoneKit.CircleImage(row.transform, "Avatar", 52f, new Color(0.56f, 0.3f, 0.9f), out var picture);
            PhoneKit.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(52f, 52f));
            picture.sprite = m.avatar;
            picture.enabled = m.avatar;
            float textWidth = innerWidth - 20f - 74f - 12f;
            var name = PhoneKit.Text(row.transform, "Name", m.speaker, 18f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft, true);
            PhoneKit.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -10f), new Vector2(textWidth - 60f, 24f));
            var time = PhoneKit.Text(row.transform, "Time", m.timeLabel, 13f, PhoneKit.SubText, TextAlignmentOptions.MidlineRight);
            PhoneKit.Place(time.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(76f, 22f));
            var preview = PhoneKit.Text(row.transform, "Preview", m.tagalog, 15f, unreadCount > 0 ? PhoneKit.Ink : PhoneKit.SubText, TextAlignmentOptions.TopLeft);
            preview.textWrappingMode = TextWrappingModes.Normal;
            PhoneKit.Place(preview.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -35f), new Vector2(textWidth - 34f, 38f));
            var label = PhoneKit.Badge(row.transform, "Unread", 22f, out var badge);
            PhoneKit.Place(badge.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 10f), new Vector2(22f, 22f));
            PhoneKit.SetBadge(badge, label, unreadCount);
        }

        // ---------- Chat thread ----------

        public void ShowChat(string who)
        {
            if (!string.IsNullOrEmpty(who)) speaker = who;
            MessageService.MarkRead(speaker);
            RebuildChat();
        }

        void RebuildChat()
        {
            chatDirty = false;
            Clear(chatContent);
            chatName.text = speaker;
            Sprite face = null;
            string lastTime = null;
            float maxBubble = Mathf.Round(innerWidth * 0.8f);
            foreach (var m in MessageService.History)
            {
                if (m.speaker != speaker) continue;
                if (m.avatar) face = m.avatar;
                bool showTime = m.timeLabel != lastTime;
                lastTime = m.timeLabel;
                Bubble(m, showTime, maxBubble);
            }
            if (!face && DialogueData.Instance) face = DialogueData.Instance.PortraitFor(speaker);
            chatAvatar.sprite = face;
            chatAvatar.enabled = face;
            Canvas.ForceUpdateCanvases();
            chatScroll.verticalNormalizedPosition = 0f;
            scrollFrames = 2;
        }

        // Builds one chat bubble. Text is measured on the live TextMeshPro objects (they are active here,
        // because the chat page is shown before it is rebuilt), so wrapped lines get the right height.
        void Bubble(MessageData m, bool showTime, float maxBubble)
        {
            float textMax = maxBubble - BubblePadX * 2f;
            var item = PhoneKit.Rect("Message", chatContent);
            var layout = item.gameObject.AddComponent<LayoutElement>();
            float timeHeight = showTime ? 22f : 0f;
            if (showTime)
            {
                var time = PhoneKit.Text(item, "Time", m.timeLabel, 12f, PhoneKit.SubText, TextAlignmentOptions.Center);
                PhoneKit.Place(time.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(160f, 20f));
            }
            var bubble = PhoneKit.Image(item, "Bubble", PhoneKit.BubbleGray, 18f);
            var text = PhoneKit.Text(bubble.transform, "Tagalog", m.tagalog, BubbleFont, PhoneKit.Ink, TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            float textWidth = Mathf.Min(textMax, text.GetPreferredValues(m.tagalog, 9999f, 0f).x + 2f);
            float textHeight = text.GetPreferredValues(m.tagalog, textWidth, 0f).y;
            float bubbleHeight = textHeight + BubblePadY * 2f;
            PhoneKit.Place(bubble.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -timeHeight), new Vector2(textWidth + BubblePadX * 2f, bubbleHeight));
            UILayout.Stretch(text.rectTransform, BubblePadX, BubblePadX, BubblePadY, BubblePadY - 2f);
            float englishHeight = 0f;
            if (!string.IsNullOrEmpty(m.english))
            {
                var english = PhoneKit.Text(item, "English", m.english, EnglishFont, new Color(0.38f, 0.39f, 0.45f), TextAlignmentOptions.TopLeft);
                english.fontStyle = FontStyles.Italic;
                english.textWrappingMode = TextWrappingModes.Normal;
                english.overflowMode = TextOverflowModes.Overflow;
                englishHeight = english.GetPreferredValues(m.english, maxBubble - 8f, 0f).y;
                PhoneKit.Place(english.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -timeHeight - bubbleHeight - 3f), new Vector2(maxBubble - 8f, englishHeight));
            }
            layout.preferredHeight = timeHeight + bubbleHeight + (englishHeight > 0f ? 3f + englishHeight : 0f) + 8f;
        }

        static void Clear(RectTransform content)
        {
            if (!content) return;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        int scrollFrames;

        void LateUpdate()
        {
            if (scrollFrames <= 0) return;
            scrollFrames--;
            if (chatScroll && chatPage.gameObject.activeInHierarchy) chatScroll.verticalNormalizedPosition = 0f;
        }
    }
}
