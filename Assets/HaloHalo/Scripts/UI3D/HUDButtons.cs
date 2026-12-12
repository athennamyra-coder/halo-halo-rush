using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class HUDButtons : MonoBehaviour
    {
        public static readonly Vector2 ButtonSize = new Vector2(96f, 96f);
        public const float Spacing = 14f;

        Canvas canvas;
        CanvasGroup group;
        readonly List<Selectable> buttons = new List<Selectable>();
        Image unreadDot;
        TMPro.TextMeshProUGUI unreadCount;

        public static HUDButtons Create(Transform parent, Action onPause, Action onMap, Action onSettings, Action onPhone = null)
        {
            var canvas = UILayout.CreateCanvas("HUDButtonsCanvas", 35, parent);
            var hud = canvas.gameObject.AddComponent<HUDButtons>();
            hud.canvas = canvas;
            hud.Build(UILayout.SafeArea(canvas), onPause, onMap, onSettings, onPhone);
            return hud;
        }

        void Build(RectTransform safe, Action onPause, Action onMap, Action onSettings, Action onPhone)
        {
            int count = onPhone != null ? 4 : 3;
            var column = UILayout.NewRect("Column", safe);
            // With the Phone button the column sits a little lower so its top button clears the minimap.
            float drop = onPhone != null ? -64f : 0f;
            UILayout.Place(column, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, drop), new Vector2(ButtonSize.x, ButtonSize.y * count + Spacing * (count - 1)));
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = Spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            group = column.gameObject.AddComponent<CanvasGroup>();
            Add(column, "PauseButton", "Pause", MapSprites.Pause, new Color(1f, 0.32f, 0.62f), onPause);
            Add(column, "MapButton", "Mapa", MapSprites.MapIcon, new Color(0.2f, 0.75f, 0.36f), onMap);
            Add(column, "SettingsButton", "Settings", MapSprites.Gear, new Color(0.56f, 0.3f, 0.9f), onSettings);
            if (onPhone != null)
            {
                Add(column, "PhoneButton", "Phone", MapSprites.Phone, new Color(0.16f, 0.6f, 0.85f), onPhone);
                var phone = buttons[buttons.Count - 1].transform;
                // Red unread badge with the number of unread phone messages.
                var dot = UILayout.NewRect("UnreadDot", phone);
                UILayout.Place(dot, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, -12f), new Vector2(34f, 34f));
                unreadDot = dot.gameObject.AddComponent<Image>();
                unreadDot.sprite = MapSprites.Circle;
                unreadDot.color = new Color(0.95f, 0.15f, 0.2f);
                unreadDot.raycastTarget = false;
                var rim = dot.gameObject.AddComponent<Outline>();
                rim.effectColor = Color.white;
                rim.effectDistance = new Vector2(2f, -2f);
                unreadCount = UILayout.Text(dot, "Count", "", 20f, Color.white, TMPro.TextAlignmentOptions.Center, true, false);
                UILayout.Stretch(unreadCount.rectTransform);
                dot.gameObject.SetActive(false);
            }
            UILayout.LinkVertical(buttons);
        }

        void Add(RectTransform parent, string name, string label, Sprite icon, Color color, Action action)
        {
            var button = UILayout.MakeButton(parent, name, label, ButtonSize, color, icon, 20f);
            button.onClick.AddListener(() => action?.Invoke());
            buttons.Add(button);
        }

        bool wanted = true;
        bool applied = true;

        public void SetVisible(bool visible)
        {
            wanted = visible;
            Apply();
        }

        void LateUpdate()
        {
            Apply();
            if (unreadDot)
            {
                int unread = MessageService.Unread;
                if (unreadDot.gameObject.activeSelf != unread > 0) unreadDot.gameObject.SetActive(unread > 0);
                if (unread > 0)
                {
                    unreadCount.text = unread > 9 ? "9+" : unread.ToString();
                    unreadDot.rectTransform.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 0.2f);
                }
            }
        }

        void Apply()
        {
            if (!group) return;
            var dialogue = DialogueUI.Instance;
            var story = StoryDirector.Instance;
            bool busy = (dialogue && dialogue.IsOpen) || (story && story.InCutscene) || SettingsPopup.IsOpen || PhoneMessageUI.Blocking || FinalShopPurchase.IsOpen;
            bool visible = wanted && !busy;
            if (visible == applied) return;
            applied = visible;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            canvas.enabled = visible;
        }
    }
}
