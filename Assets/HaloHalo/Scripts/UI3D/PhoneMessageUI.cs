using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class PhoneMessageUI : MonoBehaviour
    {
        public static readonly Vector2 PhoneSize = new Vector2(600f, 400f);
        public static readonly Vector2 PortraitSize = new Vector2(78f, 78f);
        public const float BodySize = 30f;
        public const float BodyMinSize = 24f;
        public const float ShortShowTime = 5f;
        public const float SlideTime = 0.35f;

        public class Message
        {
            public string speaker;
            public string filipino;
            public string english;
            public bool important;
            public bool read;

            public string Text
            {
                get
                {
                    if (string.IsNullOrEmpty(english)) return filipino;
                    return filipino + "\n<size=80%><color=" + DialogueData.EnglishColor + "><i>" + english + "</i></color></size>";
                }
            }
        }

        static PhoneMessageUI instance;

        readonly List<Message> history = new List<Message>();
        readonly Queue<Message> queue = new Queue<Message>();
        Canvas canvas;
        RectTransform phone;
        RectTransform bubble;
        Image portrait;
        TextMeshProUGUI nameText;
        TextMeshProUGUI pageText;
        TextMeshProUGUI body;
        Button okButton;
        bool importantOpen;
        bool okPressed;
        bool showing;
        float previousTimeScale = 1f;
        float shake;
        int slideToken;

        public static bool Blocking => (instance && instance.importantOpen) || MessageHistory.IsOpen;
        public static IReadOnlyList<Message> History => instance ? instance.history : (IReadOnlyList<Message>)new List<Message>();

        public static int Unread
        {
            get
            {
                if (!instance) return 0;
                int n = 0;
                foreach (var m in instance.history) if (!m.read) n++;
                return n;
            }
        }

        public static PhoneMessageUI Ensure()
        {
            if (instance) return instance;
            var canvas = UILayout.CreateCanvas("PhoneCanvas", 66);
            instance = canvas.gameObject.AddComponent<PhoneMessageUI>();
            instance.canvas = canvas;
            instance.Build(UILayout.SafeArea(canvas));
            return instance;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (importantOpen) Time.timeScale = previousTimeScale;
        }

        void Build(RectTransform safe)
        {
            phone = UILayout.NewRect("Phone", safe);
            UILayout.Place(phone, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 96f), PhoneSize);
            UILayout.Panel(phone, new Color(0.12f, 0.1f, 0.16f, 0.97f), new Color(1f, 0.32f, 0.62f), 6f);
            var screen = UILayout.NewRect("Screen", phone);
            UILayout.Stretch(screen, 16f, 16f, 16f, 16f);
            var screenImage = screen.gameObject.AddComponent<Image>();
            screenImage.sprite = MapSprites.Rounded;
            screenImage.type = Image.Type.Sliced;
            screenImage.color = new Color(0.95f, 0.97f, 1f);
            screenImage.raycastTarget = true;

            var header = UILayout.NewRect("Header", screen);
            UILayout.Place(header, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(PhoneSize.x - 32f, 92f));
            var headerImage = header.gameObject.AddComponent<Image>();
            headerImage.color = new Color(0.56f, 0.3f, 0.9f);
            headerImage.raycastTarget = false;
            var frame = UILayout.NewRect("Portrait", header);
            UILayout.Place(frame, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), PortraitSize);
            var frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = MapSprites.Circle;
            frameImage.color = Color.white;
            var mask = frame.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            var pic = UILayout.NewRect("Picture", frame);
            UILayout.Stretch(pic, 4f, 4f, 4f, 4f);
            portrait = pic.gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            nameText = UILayout.Text(header, "Sender", "", 32f, new Color(1f, 0.86f, 0.2f), TextAlignmentOptions.MidlineLeft, true, true);
            UILayout.Place(nameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, 6f), new Vector2(PhoneSize.x - 250f, 44f));
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 22f;
            nameText.fontSizeMax = 32f;
            var status = UILayout.Text(header, "Status", "Text message", 18f, new Color(0.92f, 0.88f, 1f), TextAlignmentOptions.MidlineLeft, false, false);
            UILayout.Place(status.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, -26f), new Vector2(260f, 24f));
            pageText = UILayout.Text(header, "Page", "", 20f, Color.white, TextAlignmentOptions.MidlineRight, true, false);
            UILayout.Place(pageText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(90f, 30f));

            bubble = UILayout.NewRect("Bubble", screen);
            bubble.anchorMin = new Vector2(0f, 0f);
            bubble.anchorMax = new Vector2(1f, 1f);
            bubble.offsetMin = new Vector2(14f, 14f);
            bubble.offsetMax = new Vector2(-14f, -104f);
            var bubbleImage = bubble.gameObject.AddComponent<Image>();
            bubbleImage.sprite = MapSprites.Rounded;
            bubbleImage.type = Image.Type.Sliced;
            bubbleImage.color = new Color(0.86f, 0.97f, 0.86f);
            bubbleImage.raycastTarget = false;
            body = UILayout.Text(bubble, "Body", "", BodySize, UILayout.Ink, TextAlignmentOptions.TopLeft, false, false);
            UILayout.Stretch(body.rectTransform, 18f, 18f, 12f, 12f);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = BodyMinSize;
            body.fontSizeMax = BodySize;
            body.overflowMode = TextOverflowModes.Ellipsis;
            body.lineSpacing = 4f;

            okButton = UILayout.MakeButton(phone, "OkButton", "OK", new Vector2(170f, 58f), new Color(0.2f, 0.75f, 0.36f), null, 28f);
            UILayout.Place((RectTransform)okButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 22f), new Vector2(170f, 58f));
            okButton.onClick.AddListener(() => okPressed = true);
            okButton.gameObject.SetActive(false);
            phone.gameObject.SetActive(false);
        }

        public static Message Make(string speaker, string filipino, string english, bool important, int missing = 0)
        {
            return new Message { speaker = speaker, filipino = CoinWallet.Fill(filipino, missing), english = CoinWallet.Fill(english, missing), important = important };
        }

        public static List<Message> FromConversation(string id, bool important, int missing = 0)
        {
            var list = new List<Message>();
            var data = DialogueData.Instance;
            var conversation = data ? data.Find(id) : null;
            if (conversation == null) return list;
            foreach (var e in conversation.entries) list.Add(Make(e.speaker, e.filipino, e.english, important, missing));
            return list;
        }

        public static void Send(string conversationId, int missing = 0)
        {
            foreach (var m in FromConversation(conversationId, false, missing)) SendMessage(m);
        }

        public static void SendMessage(Message message)
        {
            var ui = Ensure();
            ui.queue.Enqueue(message);
            if (!ui.showing && !ui.importantOpen) ui.StartCoroutine(ui.ShowQueue());
        }

        public static IEnumerator ShowImportant(string conversationId, int missing = 0)
        {
            var list = FromConversation(conversationId, true, missing);
            if (list.Count == 0) yield break;
            yield return Ensure().Important(list);
        }

        public static IEnumerator ShowImportant(List<Message> list)
        {
            if (list == null || list.Count == 0) yield break;
            yield return Ensure().Important(list);
        }

        void Present(Message m, int page, int pages)
        {
            nameText.text = m.speaker;
            var sprite = DialogueData.Instance ? DialogueData.Instance.PortraitFor(m.speaker) : null;
            portrait.sprite = sprite;
            portrait.enabled = sprite;
            body.text = m.Text;
            pageText.text = pages > 1 ? page + "/" + pages : "";
            if (!history.Contains(m)) history.Add(m);
            shake = 1f;
            GameAudio.Play(Sfx.Hover, 0.7f, 1.8f);
            GameAudio.Play(Sfx.Hover, 0.5f, 2.2f);
        }

        IEnumerator Slide(bool show)
        {
            int token = ++slideToken;
            if (show) phone.gameObject.SetActive(true);
            float start = phone.anchoredPosition.x;
            float t = 0f;
            while (t < SlideTime)
            {
                if (token != slideToken) yield break;
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / SlideTime);
                float offset = Mathf.Lerp(start, show ? 0f : PhoneSize.x + 80f, k);
                phone.anchoredPosition = new Vector2(offset, 96f);
                yield return null;
            }
            if (token != slideToken) yield break;
            phone.anchoredPosition = new Vector2(show ? 0f : PhoneSize.x + 80f, 96f);
            if (!show) phone.gameObject.SetActive(false);
        }

        IEnumerator ShowQueue()
        {
            showing = true;
            while (queue.Count > 0)
            {
                while (importantOpen || MessageHistory.IsOpen) yield return null;
                var m = queue.Dequeue();
                okButton.gameObject.SetActive(false);
                bubble.offsetMin = new Vector2(14f, 14f);
                Present(m, 1, 1);
                yield return Slide(true);
                float t = 0f;
                while (t < ShortShowTime && !importantOpen)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (!importantOpen) yield return Slide(false);
            }
            showing = false;
        }

        IEnumerator Important(List<Message> list)
        {
            while (importantOpen) yield return null;
            importantOpen = true;
            phone.anchoredPosition = new Vector2(PhoneSize.x + 80f, 96f);
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            HaloKartInput.Locked = true;
            CursorManager.OpenMenu(this);
            okButton.gameObject.SetActive(true);
            bubble.offsetMin = new Vector2(14f, 84f);
            for (int i = 0; i < list.Count; i++)
            {
                Present(list[i], i + 1, list.Count);
                if (i == 0) yield return Slide(true);
                if (!phone.gameObject.activeSelf || phone.anchoredPosition.x > 1f)
                {
                    phone.gameObject.SetActive(true);
                    phone.anchoredPosition = new Vector2(0f, 96f);
                }
                UILayout.Select(okButton);
                okPressed = false;
                float guard = 0.25f;
                while (!okPressed)
                {
                    guard -= Time.unscaledDeltaTime;
                    if (guard <= 0f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))) okPressed = true;
                    yield return null;
                }
                list[i].read = true;
                GameAudio.Play(Sfx.Click, 0.7f);
            }
            okButton.gameObject.SetActive(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            yield return Slide(false);
            Time.timeScale = previousTimeScale;
            HaloKartInput.Locked = false;
            CursorManager.CloseMenu(this);
            importantOpen = false;
            if (queue.Count > 0 && !showing) StartCoroutine(ShowQueue());
        }

        public static void MarkAllRead()
        {
            if (!instance) return;
            foreach (var m in instance.history) m.read = true;
        }

        void Update()
        {
            if (!phone || !phone.gameObject.activeSelf) return;
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.5f);
            phone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 60f) * shake * 3f);
        }
    }
}
