using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class CoinHUD : MonoBehaviour
    {
        public static readonly Vector2 PanelSize = new Vector2(250f, 74f);
        /// <summary>Distance of the coin panel below the top of the safe area (the phone banner sits under it).</summary>
        public const float PanelTop = 178f;

        Canvas canvas;
        RectTransform panel;
        RectTransform icon;
        TextMeshProUGUI label;
        CanvasGroup group;
        float bounce;
        bool wanted = true;

        public static CoinHUD Create(Transform parent)
        {
            var canvas = UILayout.CreateCanvas("CoinHUDCanvas", 33, parent);
            var hud = canvas.gameObject.AddComponent<CoinHUD>();
            hud.canvas = canvas;
            hud.Build(UILayout.SafeArea(canvas));
            hud.Refresh();
            CoinWallet.Changed += hud.OnChanged;
            return hud;
        }

        void OnDestroy()
        {
            CoinWallet.Changed -= OnChanged;
        }

        void Build(RectTransform safe)
        {
            panel = UILayout.NewRect("CoinPanel", safe);
            UILayout.Place(panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -PanelTop), PanelSize);
            UILayout.Panel(panel, new Color(0.15f, 0.08f, 0.25f, 0.82f), new Color(1f, 0.82f, 0.18f), 4f);
            group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            icon = UILayout.NewRect("Coin", panel);
            UILayout.Place(icon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40f, 0f), new Vector2(52f, 52f));
            var disc = icon.gameObject.AddComponent<Image>();
            disc.sprite = MapSprites.Circle;
            disc.color = new Color(1f, 0.8f, 0.2f);
            disc.raycastTarget = false;
            var rim = icon.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(0.6f, 0.4f, 0.05f);
            rim.effectDistance = new Vector2(3f, -3f);
            var sun = UILayout.Icon(icon, "Sun", MapSprites.Star, new Color(1f, 0.95f, 0.6f), new Vector2(30f, 30f));
            sun.rectTransform.anchorMin = sun.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sun.rectTransform.anchoredPosition = Vector2.zero;
            label = UILayout.Text(panel, "Amount", "", 40f, new Color(1f, 0.86f, 0.2f), TextAlignmentOptions.MidlineLeft, true, true);
            UILayout.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(78f, 0f), new Vector2(PanelSize.x - 90f, 60f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 40f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void OnChanged(int balance)
        {
            Refresh();
            bounce = 1f;
        }

        public void Refresh()
        {
            if (label) label.text = CoinWallet.Format(CoinWallet.Balance);
        }

        public void Bounce()
        {
            bounce = 1f;
        }

        public void SetVisible(bool visible)
        {
            wanted = visible;
        }

        void Update()
        {
            if (!panel) return;
            float dt = Time.unscaledDeltaTime;
            bounce = Mathf.MoveTowards(bounce, 0f, dt * 2.5f);
            float s = 1f + Mathf.Sin(bounce * Mathf.PI) * 0.22f;
            panel.localScale = Vector3.one * s;
            icon.localRotation = Quaternion.Euler(0f, bounce * 720f, 0f);
            bool busy = PhoneMessageUI.Blocking || (DialogueUI.Instance && DialogueUI.Instance.IsOpen);
            group.alpha = Mathf.MoveTowards(group.alpha, wanted && !busy ? 1f : 0f, dt * 6f);
        }
    }
}
