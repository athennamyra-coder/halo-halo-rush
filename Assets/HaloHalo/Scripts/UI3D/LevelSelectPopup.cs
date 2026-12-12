using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class LevelSelectPopup : MonoBehaviour
    {
        public static readonly Vector2 PanelSize = new Vector2(1500f, 640f);
        public static readonly Vector2 CardSize = new Vector2(260f, 400f);

        static LevelSelectPopup instance;

        Canvas canvas;
        readonly List<Selectable> items = new List<Selectable>();
        Action onClosed;
        bool open;

        public static bool IsOpen => instance && instance.open;

        public static void Open(Action closed = null)
        {
            if (!instance)
            {
                var canvas = UILayout.CreateCanvas("LevelSelectCanvas", 82);
                instance = canvas.gameObject.AddComponent<LevelSelectPopup>();
                instance.canvas = canvas;
            }
            instance.onClosed = closed;
            instance.Rebuild();
            instance.Show();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Rebuild()
        {
            foreach (Transform child in canvas.transform) Destroy(child.gameObject);
            items.Clear();
            var dim = UILayout.NewRect("Dim", canvas.transform);
            UILayout.Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0.05f, 0.02f, 0.1f, 0.6f);
            var safe = UILayout.SafeArea(canvas);
            var panel = UILayout.NewRect("Panel", safe);
            UILayout.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UILayout.Panel(panel, UILayout.PanelColor, new Color(1f, 0.32f, 0.62f), 7f);
            var title = UILayout.Text(panel, "Title", "PUMILI NG LEVEL", 44f, new Color(1f, 0.32f, 0.62f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(900f, 60f));
            var wallet = UILayout.Text(panel, "Wallet", "Pitaka: " + CoinWallet.Format(CoinWallet.Balance) + "   Kailangan sa dulo: " + CoinWallet.Format(CoinWallet.FinalCost), 26f, new Color(0.7f, 0.45f, 0.05f), TextAlignmentOptions.Right, true, false);
            UILayout.Place(wallet.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(520f, 40f));
            wallet.enableAutoSizing = true;
            wallet.fontSizeMin = 16f;
            wallet.fontSizeMax = 26f;
            var row = UILayout.NewRect("Cards", panel);
            UILayout.Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(PanelSize.x - 60f, CardSize.y));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            foreach (var level in LevelCatalog.Levels) items.Add(Card(row, level));
            var close = UILayout.MakeButton(panel, "CloseButton", "Close", new Vector2(240f, 62f), new Color(1f, 0.52f, 0.16f), null, 28f);
            UILayout.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(240f, 62f));
            close.onClick.AddListener(Close);
            items.Add(close);
            for (int i = 0; i < items.Count; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                if (i < items.Count - 1)
                {
                    nav.selectOnLeft = i > 0 ? items[i - 1] : null;
                    nav.selectOnRight = i < items.Count - 2 ? items[i + 1] : null;
                    nav.selectOnDown = close;
                }
                else
                {
                    nav.selectOnUp = items[0];
                }
                items[i].navigation = nav;
            }
        }

        Selectable Card(RectTransform parent, LevelInfo level)
        {
            bool unlocked = SaveSystem.IsUnlocked(level.Number);
            Color tint = unlocked ? IngredientInfo.Color(level.Ingredient) : new Color(0.55f, 0.52f, 0.6f);
            var button = UILayout.MakeButton(parent, "Level" + level.Number, "", CardSize, Color.Lerp(tint, Color.white, 0.35f), null, 24f);
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = CardSize;
            var number = UILayout.Text(rect, "Number", "LEVEL " + level.Number, 30f, UILayout.Ink, TextAlignmentOptions.Center, true, false);
            UILayout.Place(number.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(CardSize.x - 20f, 40f));
            var name = UILayout.Text(rect, "Title", level.Title, 26f, UILayout.Ink, TextAlignmentOptions.Center, true, false);
            UILayout.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(CardSize.x - 20f, 70f));
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 26f;
            var ingredient = UILayout.Text(rect, "Ingredient", IngredientInfo.Name(level.Ingredient), 22f, UILayout.Ink, TextAlignmentOptions.Center, false, false);
            UILayout.Place(ingredient.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(CardSize.x - 20f, 34f));
            var starRow = UILayout.NewRect("Stars", rect);
            UILayout.Place(starRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(180f, 54f));
            int stars = SaveSystem.Stars(level.Number);
            for (int s = 0; s < 3; s++)
            {
                var star = UILayout.Icon(starRow, "Star" + s, MapSprites.Star, s < stars ? new Color(1f, 0.82f, 0.18f) : new Color(0.4f, 0.36f, 0.45f, 0.6f), new Vector2(50f, 50f));
                star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                star.rectTransform.anchoredPosition = new Vector2((s - 1) * 58f, 0f);
            }
            int coinBest = CoinWallet.BestFor(level.Number);
            int coinTotal = CoinWallet.TotalFor(level.Number);
            var pisoText = UILayout.Text(rect, "Piso", "Piso: " + coinBest + "/" + (coinTotal > 0 ? coinTotal.ToString() : "?"), 20f, UILayout.Ink, TextAlignmentOptions.Center, false, false);
            UILayout.Place(pisoText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(CardSize.x - 20f, 28f));
            if (CoinWallet.Masinop(level.Number))
            {
                var badge = UILayout.NewRect("MasinopBadge", rect);
                UILayout.Place(badge, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-16f, -14f), new Vector2(120f, 40f));
                UILayout.Panel(badge, new Color(1f, 0.82f, 0.18f), new Color(0.6f, 0.4f, 0.05f), 3f);
                badge.localRotation = Quaternion.Euler(0f, 0f, -12f);
                var badgeText = UILayout.Text(badge, "Label", "MASINOP!", 20f, UILayout.Ink, TextAlignmentOptions.Center, true, false);
                UILayout.Stretch(badgeText.rectTransform, 4f, 4f, 2f, 2f);
            }
            float best = SaveSystem.BestTime(level.Number);
            string info = !unlocked ? "NAKA-LOCK" : best > 0f ? "Best: " + SaveSystem.FormatTime(best) : "Best: --";
            var bestText = UILayout.Text(rect, "Best", info, 22f, UILayout.Ink, TextAlignmentOptions.Center, !unlocked, false);
            UILayout.Place(bestText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(CardSize.x - 20f, 32f));
            var play = UILayout.Text(rect, "Play", unlocked ? "Laro!" : "Tapusin muna ang Level " + (level.Number - 1), 20f, unlocked ? new Color(0.1f, 0.5f, 0.2f) : new Color(0.45f, 0.2f, 0.2f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(play.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(CardSize.x - 20f, 32f));
            play.enableAutoSizing = true;
            play.fontSizeMin = 12f;
            play.fontSizeMax = 20f;
            var levelRef = level;
            button.onClick.AddListener(() =>
            {
                if (!SaveSystem.IsUnlocked(levelRef.Number))
                {
                    GameAudio.Play(Sfx.Locked, 0.8f);
                    return;
                }
                SaveSystem.SelectedLevel = levelRef.Number;
                Close();
                LoadingScreen.LoadLevel(levelRef);
            });
            return button;
        }

        void Show()
        {
            open = true;
            canvas.gameObject.SetActive(true);
            CursorManager.OpenMenu(this);
            UILayout.Select(items[Mathf.Clamp(SaveSystem.UnlockedLevel - 1, 0, items.Count - 1)]);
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
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) Close();
        }
    }
}
