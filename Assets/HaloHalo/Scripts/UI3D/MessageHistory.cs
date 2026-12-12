using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class MessageHistory : MonoBehaviour
    {
        public static readonly Vector2 PanelSize = new Vector2(1000f, 700f);

        static MessageHistory instance;

        Canvas canvas;
        RectTransform content;
        ScrollRect scroll;
        Button close;
        bool open;
        float previousTimeScale = 1f;
        int closedFrame = -10;

        public static bool IsOpen => instance && instance.open;
        public static bool BlocksEscape => IsOpen || (instance && Time.frameCount - instance.closedFrame <= 1);

        public static void Toggle()
        {
            if (IsOpen) instance.Close();
            else Open();
        }

        public static void Open()
        {
            if (PhoneMessageUI.Blocking && !IsOpen) return;
            if (!instance)
            {
                var canvas = UILayout.CreateCanvas("MessageHistoryCanvas", 78);
                instance = canvas.gameObject.AddComponent<MessageHistory>();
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
            dim.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.02f, 0.1f, 0.6f);
            var panel = UILayout.NewRect("Panel", safe);
            UILayout.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UILayout.Panel(panel, UILayout.PanelColor, new Color(0.56f, 0.3f, 0.9f), 7f);
            var title = UILayout.Text(panel, "Title", "MGA MENSAHE", 42f, new Color(0.56f, 0.3f, 0.9f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(700f, 56f));
            var viewport = UILayout.NewRect("Viewport", panel);
            UILayout.Place(viewport, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(PanelSize.x - 70f, PanelSize.y - 190f));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            content = UILayout.NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            close = UILayout.MakeButton(panel, "CloseButton", "Close", new Vector2(240f, 62f), new Color(1f, 0.52f, 0.16f), null, 28f);
            UILayout.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(240f, 62f));
            close.onClick.AddListener(Close);
            canvas.gameObject.SetActive(false);
        }

        void Fill()
        {
            foreach (Transform child in content) Destroy(child.gameObject);
            var list = PhoneMessageUI.History;
            if (list.Count == 0)
            {
                var empty = UILayout.Text(content, "Empty", "Wala pang mensahe. / No messages yet.", 28f, UILayout.Ink, TextAlignmentOptions.Center, false, false);
                empty.gameObject.AddComponent<LayoutElement>().minHeight = 60f;
                return;
            }
            foreach (var m in list)
            {
                var card = UILayout.NewRect("Message", content);
                var bg = card.gameObject.AddComponent<Image>();
                bg.sprite = MapSprites.Rounded;
                bg.type = Image.Type.Sliced;
                bg.color = m.read ? new Color(0.9f, 0.96f, 0.9f) : new Color(1f, 0.93f, 0.7f);
                bg.raycastTarget = false;
                var cardLayout = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                cardLayout.padding = new RectOffset(14, 18, 12, 12);
                cardLayout.spacing = 14f;
                cardLayout.childControlWidth = true;
                cardLayout.childControlHeight = true;
                cardLayout.childForceExpandWidth = false;
                cardLayout.childForceExpandHeight = false;
                cardLayout.childAlignment = TextAnchor.UpperLeft;
                var pic = UILayout.NewRect("Portrait", card);
                var picElement = pic.gameObject.AddComponent<LayoutElement>();
                picElement.preferredWidth = picElement.minWidth = 64f;
                picElement.preferredHeight = picElement.minHeight = 64f;
                var circle = pic.gameObject.AddComponent<Image>();
                circle.sprite = MapSprites.Circle;
                circle.color = new Color(0.56f, 0.3f, 0.9f);
                var mask = pic.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = true;
                var sprite = DialogueData.Instance ? DialogueData.Instance.PortraitFor(m.speaker) : null;
                if (sprite)
                {
                    var face = UILayout.NewRect("Face", pic);
                    UILayout.Stretch(face, 3f, 3f, 3f, 3f);
                    var img = face.gameObject.AddComponent<Image>();
                    img.sprite = sprite;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
                var textColumn = UILayout.NewRect("Text", card);
                var column = textColumn.gameObject.AddComponent<VerticalLayoutGroup>();
                column.childControlWidth = true;
                column.childControlHeight = true;
                column.childForceExpandWidth = true;
                column.childForceExpandHeight = false;
                column.spacing = 4f;
                textColumn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                var name = UILayout.Text(textColumn, "Sender", m.speaker, 26f, new Color(0.56f, 0.3f, 0.9f), TextAlignmentOptions.Left, true, false);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                var text = UILayout.Text(textColumn, "Body", m.Text, 26f, UILayout.Ink, TextAlignmentOptions.Left, false, false);
                text.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        void Show()
        {
            open = true;
            canvas.gameObject.SetActive(true);
            Fill();
            PhoneMessageUI.MarkAllRead();
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            HaloKartInput.Locked = true;
            CursorManager.OpenMenu(this);
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0f;
            UILayout.Select(close);
            GameAudio.Play(Sfx.Whoosh, 0.5f, 1.2f);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            closedFrame = Time.frameCount;
            canvas.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
            HaloKartInput.Locked = false;
            CursorManager.CloseMenu(this);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        void Update()
        {
            if (!open) return;
            float axis = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(axis) > 0.3f) scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + axis * Time.unscaledDeltaTime * 0.7f);
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.JoystickButton1)) Close();
        }
    }
}
