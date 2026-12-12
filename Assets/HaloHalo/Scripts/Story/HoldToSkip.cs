using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class HoldToSkip : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float HoldTime = 1f;

        static HoldToSkip instance;

        Canvas canvas;
        RectTransform root;
        Image fill;
        float progress;
        bool pointerHeld;
        bool completed;
        bool shown;

        public static HoldToSkip Ensure()
        {
            if (instance) return instance;
            var canvas = UILayout.CreateCanvas("SkipCanvas", 70);
            instance = canvas.gameObject.AddComponent<HoldToSkip>();
            instance.canvas = canvas;
            instance.Build(UILayout.SafeArea(canvas));
            return instance;
        }

        public static void Show(bool value)
        {
            var skip = Ensure();
            skip.shown = value;
            skip.progress = 0f;
            skip.completed = false;
            skip.pointerHeld = false;
            skip.root.gameObject.SetActive(value);
        }

        public static bool ConsumeCompleted()
        {
            if (!instance || !instance.completed) return false;
            instance.completed = false;
            instance.progress = 0f;
            return true;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Build(RectTransform safe)
        {
            root = UILayout.NewRect("HoldToSkip", safe);
            UILayout.Place(root, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(360f, 64f));
            var background = UILayout.Panel(root, new Color(0.15f, 0.08f, 0.25f, 0.92f), new Color(1f, 0.82f, 0.18f), 4f);
            var hit = root.GetComponent<Image>();
            hit.raycastTarget = true;
            var fillRect = UILayout.NewRect("Fill", root);
            UILayout.Stretch(fillRect, 6f, 6f, 6f, 6f);
            fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = MapSprites.Rounded;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            fill.color = new Color(1f, 0.32f, 0.62f, 0.85f);
            fill.raycastTarget = false;
            var label = UILayout.Text(root, "Label", "Pindutin nang matagal: Esc / Click para laktawan", 22f, Color.white, TextAlignmentOptions.Center, true, true);
            UILayout.Stretch(label.rectTransform, 12f, 12f, 4f, 4f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 22f;
            root.gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) pointerHeld = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pointerHeld = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerHeld = false;
        }

        void Update()
        {
            if (!shown) return;
            float dt = Time.unscaledDeltaTime;
            bool held = pointerHeld || Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.JoystickButton1) || Input.GetKey(KeyCode.JoystickButton7);
            if (held) CursorManager.RequestIcon(CursorIcon.Hand);
            progress = held ? progress + dt / HoldTime : Mathf.MoveTowards(progress, 0f, dt * 2f);
            if (progress >= 1f && !completed)
            {
                completed = true;
                progress = 0f;
                pointerHeld = false;
                GameAudio.Play(Sfx.Whoosh, 0.6f);
            }
            fill.fillAmount = Mathf.Clamp01(progress);
        }
    }
}
