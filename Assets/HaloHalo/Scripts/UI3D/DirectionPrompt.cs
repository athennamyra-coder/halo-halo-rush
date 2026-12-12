using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class DirectionPrompt : MonoBehaviour
    {
        public static readonly Vector2 BannerSize = new Vector2(1100f, 78f);
        public static readonly Vector2 ArrowSize = new Vector2(84f, 84f);
        public const float DefaultTime = 3.8f;
        const float BannerTop = 150f;
        const float ArrowTop = 280f;
        const float LabelTop = 326f;

        // Phone notification banner bottom edge (canvas units from the top of the screen); the prompt and guide arrow move below it.
        public static float KeepBelow;

        static DirectionPrompt instance;

        Canvas canvas;
        RectTransform banner;
        TextMeshProUGUI label;
        CanvasGroup bannerGroup;
        RectTransform arrow;
        CanvasGroup arrowGroup;
        TextMeshProUGUI arrowLabel;
        float timer;
        float duration;

        public static DirectionPrompt Ensure()
        {
            if (instance) return instance;
            var canvas = UILayout.CreateCanvas("DirectionCanvas", 36);
            instance = canvas.gameObject.AddComponent<DirectionPrompt>();
            instance.canvas = canvas;
            instance.Build(UILayout.SafeArea(canvas));
            return instance;
        }

        public static void Show(string text, float seconds = DefaultTime)
        {
            if (string.IsNullOrEmpty(text)) return;
            var p = Ensure();
            p.label.text = CoinWallet.Fill(text);
            p.timer = seconds;
            p.duration = seconds;
            GameAudio.Play(Sfx.Hover, 0.45f, 1.3f);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Build(RectTransform safe)
        {
            banner = UILayout.NewRect("Banner", safe);
            UILayout.Place(banner, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), BannerSize);
            UILayout.Panel(banner, new Color(0.15f, 0.08f, 0.25f, 0.88f), new Color(0.2f, 0.75f, 0.36f), 5f);
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerGroup.blocksRaycasts = false;
            label = UILayout.Text(banner, "Label", "", 34f, Color.white, TextAlignmentOptions.Center, true, true);
            UILayout.Stretch(label.rectTransform, 20f, 20f, 6f, 6f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 22f;
            label.fontSizeMax = 34f;
            label.textWrappingMode = TextWrappingModes.Normal;

            arrow = UILayout.NewRect("GuideArrow", safe);
            UILayout.Place(arrow, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), ArrowSize);
            arrowGroup = arrow.gameObject.AddComponent<CanvasGroup>();
            arrowGroup.blocksRaycasts = false;
            arrowGroup.alpha = 0f;
            var disc = arrow.gameObject.AddComponent<Image>();
            disc.sprite = MapSprites.Circle;
            disc.color = new Color(0.15f, 0.08f, 0.25f, 0.7f);
            disc.raycastTarget = false;
            var tip = UILayout.Icon(arrow, "Arrow", MapSprites.Arrow, new Color(1f, 0.86f, 0.2f), ArrowSize * 0.7f);
            tip.rectTransform.anchorMin = tip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tip.rectTransform.anchoredPosition = Vector2.zero;
            arrowLabel = UILayout.Text(safe, "GuideDistance", "", 22f, Color.white, TextAlignmentOptions.Center, true, true);
            UILayout.Place(arrowLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -326f), new Vector2(240f, 30f));
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // Push the prompt, arrow and distance label down while a phone banner covers their spot.
            float push = Mathf.Max(0f, KeepBelow + 12f - (UILayout.SafeMargin + BannerTop));
            banner.anchoredPosition = new Vector2(0f, -BannerTop - push);
            arrow.anchoredPosition = new Vector2(0f, -ArrowTop - push);
            arrowLabel.rectTransform.anchoredPosition = new Vector2(0f, -LabelTop - push);
            if (timer > 0f) timer -= dt;
            float fade = timer > 0f ? Mathf.Clamp01(Mathf.Min(duration - timer, timer) * 4f) : 0f;
            bannerGroup.alpha = fade;
            banner.localScale = Vector3.one * (0.92f + 0.08f * fade);

            var manager = LevelManager.Instance;
            var cam = Camera.main;
            bool show = manager && cam && manager.State == RaceState.Racing && !manager.Paused && !PhoneMessageUI.Blocking && manager.GuideTarget.HasValue;
            arrowGroup.alpha = Mathf.MoveTowards(arrowGroup.alpha, show ? 1f : 0f, dt * 4f);
            arrowLabel.alpha = arrowGroup.alpha;
            if (!show) return;
            Vector3 target = manager.GuideTarget.Value;
            Vector3 from = manager.Kart ? manager.Kart.transform.position : cam.transform.position;
            Vector3 to = target - from;
            to.y = 0f;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            float angle = Vector3.SignedAngle(fwd.normalized, to.normalized, Vector3.up);
            arrow.localRotation = Quaternion.Euler(0f, 0f, -angle);
            arrowLabel.text = Mathf.RoundToInt(to.magnitude) + " m";
        }
    }
}
