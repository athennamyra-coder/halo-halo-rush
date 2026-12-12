using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class CreditsPopup : MonoBehaviour
    {
        public static readonly Vector2 PanelSize = new Vector2(1300f, 760f);

        static CreditsPopup instance;

        Canvas canvas;
        ScrollRect scroll;
        Button close;
        Action onClosed;
        bool open;

        public static bool IsOpen => instance && instance.open;

        public static void Open(Action closed = null)
        {
            if (!instance)
            {
                var canvas = UILayout.CreateCanvas("CreditsCanvas", 82);
                instance = canvas.gameObject.AddComponent<CreditsPopup>();
                instance.canvas = canvas;
                instance.Build(UILayout.SafeArea(canvas));
            }
            instance.onClosed = closed;
            instance.Show();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Build(RectTransform safe)
        {
            var dim = UILayout.NewRect("Dim", canvas.transform);
            UILayout.Stretch(dim);
            dim.SetAsFirstSibling();
            dim.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.02f, 0.1f, 0.6f);
            var panel = UILayout.NewRect("Panel", safe);
            UILayout.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UILayout.Panel(panel, UILayout.PanelColor, new Color(0.2f, 0.75f, 0.36f), 7f);
            var title = UILayout.Text(panel, "Title", "CREDITS", 44f, new Color(0.2f, 0.65f, 0.3f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(800f, 60f));

            var viewport = UILayout.NewRect("Viewport", panel);
            UILayout.Place(viewport, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(PanelSize.x - 80f, PanelSize.y - 200f));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.01f);
            var content = UILayout.NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Line(content, LevelCatalog.GameTitle, 32f, true);
            int currentLevel = -1;
            foreach (var entry in GameCredits.Models)
            {
                if (entry.level != currentLevel)
                {
                    currentLevel = entry.level;
                    Line(content, " ", 14f, false);
                    Line(content, "Level " + entry.level + ": " + LevelCatalog.Get(entry.level).Title + " - 3D models", 28f, true);
                }
                Line(content, entry.Line, 24f, false);
            }
            Line(content, " ", 14f, false);
            Line(content, "Licensed under Creative Commons Attribution 4.0 (creativecommons.org/licenses/by/4.0). Models were resized and re-materialed for the game.", 20f, false);

            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            close = UILayout.MakeButton(panel, "CloseButton", "Close", new Vector2(240f, 62f), new Color(1f, 0.52f, 0.16f), null, 28f);
            UILayout.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(240f, 62f));
            close.onClick.AddListener(Close);
            canvas.gameObject.SetActive(false);
        }

        static void Line(RectTransform parent, string text, float size, bool bold)
        {
            var t = UILayout.Text(parent, "Line", text, size, UILayout.Ink, TextAlignmentOptions.Left, bold, false);
            t.textWrappingMode = TextWrappingModes.Normal;
            var element = t.gameObject.AddComponent<LayoutElement>();
            element.minHeight = size * 1.3f;
        }

        void Show()
        {
            open = true;
            canvas.gameObject.SetActive(true);
            scroll.verticalNormalizedPosition = 1f;
            CursorManager.OpenMenu(this);
            UILayout.Select(close);
            GameAudio.Play(Sfx.Whoosh, 0.5f, 1.1f);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            canvas.gameObject.SetActive(false);
            CursorManager.CloseMenu(this);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            var callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        void Update()
        {
            if (!open) return;
            float axis = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(axis) > 0.3f) scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + axis * Time.unscaledDeltaTime * 0.6f);
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) Close();
        }
    }
}
