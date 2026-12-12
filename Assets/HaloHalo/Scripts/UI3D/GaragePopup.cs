using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class GaragePopup : MonoBehaviour
    {
        public static readonly Vector2 PanelSize = new Vector2(1460f, 700f);
        public static readonly Vector2 SwatchSize = new Vector2(180f, 250f);
        public static readonly Vector2 ConfirmSize = new Vector2(820f, 330f);

        static GaragePopup instance;

        Canvas canvas;
        RectTransform panel;
        TextMeshProUGUI walletText;
        TextMeshProUGUI noteText;
        readonly List<Button> swatches = new List<Button>();
        readonly List<TextMeshProUGUI> swatchStatus = new List<TextMeshProUGUI>();
        Button closeButton;
        RectTransform confirm;
        TextMeshProUGUI confirmText;
        Button confirmYes;
        Button confirmNo;
        GaragePaint.Paint pending;
        Action onClosed;
        bool open;

        public static bool IsOpen => instance && instance.open;

        public static void Open(Action closed = null)
        {
            if (!instance)
            {
                var canvas = UILayout.CreateCanvas("GarageCanvas", 82);
                instance = canvas.gameObject.AddComponent<GaragePopup>();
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
            panel = UILayout.NewRect("Panel", safe);
            UILayout.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UILayout.Panel(panel, UILayout.PanelColor, new Color(0.16f, 0.6f, 0.85f), 7f);
            var title = UILayout.Text(panel, "Title", "GARAHE", 46f, new Color(0.16f, 0.5f, 0.8f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(700f, 60f));
            walletText = UILayout.Text(panel, "Wallet", "", 32f, new Color(0.7f, 0.45f, 0.05f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(walletText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(900f, 44f));
            var row = UILayout.NewRect("Paints", panel);
            UILayout.Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(PanelSize.x - 60f, SwatchSize.y));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            foreach (var paint in GaragePaint.All) swatches.Add(Swatch(row, paint));
            noteText = UILayout.Text(panel, "Note", "", 24f, UILayout.Ink, TextAlignmentOptions.Center, false, false);
            UILayout.Place(noteText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(PanelSize.x - 100f, 50f));
            noteText.textWrappingMode = TextWrappingModes.Normal;
            closeButton = UILayout.MakeButton(panel, "CloseButton", "Close", new Vector2(240f, 62f), new Color(1f, 0.52f, 0.16f), null, 28f);
            UILayout.Place((RectTransform)closeButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(240f, 62f));
            closeButton.onClick.AddListener(Close);
            for (int i = 0; i < swatches.Count; i++)
                swatches[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? swatches[i - 1] : null, selectOnRight = i < swatches.Count - 1 ? swatches[i + 1] : null, selectOnDown = closeButton };
            closeButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = swatches[0] };
            BuildConfirm();
            canvas.gameObject.SetActive(false);
        }

        Button Swatch(RectTransform row, GaragePaint.Paint paint)
        {
            var button = UILayout.MakeButton(row, paint.id, "", SwatchSize, new Color(0.96f, 0.94f, 0.98f), null, 22f);
            ((RectTransform)button.transform).sizeDelta = SwatchSize;
            var chip = UILayout.NewRect("Chip", button.transform);
            UILayout.Place(chip, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(110f, 110f));
            var chipImage = chip.gameObject.AddComponent<Image>();
            chipImage.sprite = MapSprites.Circle;
            chipImage.color = paint.id == GaragePaint.DefaultId ? new Color(0.45f, 0.7f, 0.95f) : paint.color;
            chipImage.raycastTarget = false;
            var name = UILayout.Text(button.transform, "Name", paint.name, 24f, UILayout.Ink, TextAlignmentOptions.Center, true, false);
            UILayout.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(SwatchSize.x - 12f, 56f));
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 24f;
            name.textWrappingMode = TextWrappingModes.Normal;
            var status = UILayout.Text(button.transform, "Status", "", 22f, new Color(0.1f, 0.5f, 0.2f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(SwatchSize.x - 12f, 40f));
            status.enableAutoSizing = true;
            status.fontSizeMin = 14f;
            status.fontSizeMax = 22f;
            swatchStatus.Add(status);
            var p = paint;
            button.onClick.AddListener(() => Choose(p));
            return button;
        }

        void BuildConfirm()
        {
            confirm = UILayout.NewRect("Confirm", canvas.transform);
            UILayout.Place(confirm, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, ConfirmSize);
            UILayout.Panel(confirm, UILayout.PanelColor, new Color(0.95f, 0.3f, 0.3f), 7f);
            confirmText = UILayout.Text(confirm, "Text", "", 30f, UILayout.Ink, TextAlignmentOptions.Center, false, false);
            UILayout.Place(confirmText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(ConfirmSize.x - 60f, 170f));
            confirmText.textWrappingMode = TextWrappingModes.Normal;
            confirmText.enableAutoSizing = true;
            confirmText.fontSizeMin = 22f;
            confirmText.fontSizeMax = 30f;
            confirmYes = UILayout.MakeButton(confirm, "Yes", "Oo, bilhin", new Vector2(260f, 62f), new Color(0.95f, 0.3f, 0.3f), null, 26f);
            UILayout.Place((RectTransform)confirmYes.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 26f), new Vector2(260f, 62f));
            confirmNo = UILayout.MakeButton(confirm, "No", "Huwag na", new Vector2(260f, 62f), new Color(0.2f, 0.75f, 0.36f), null, 26f);
            UILayout.Place((RectTransform)confirmNo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(150f, 26f), new Vector2(260f, 62f));
            confirmYes.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = confirmNo };
            confirmNo.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = confirmYes };
            confirmYes.onClick.AddListener(() =>
            {
                var p = pending;
                HideConfirm();
                if (p != null) Purchase(p);
            });
            confirmNo.onClick.AddListener(HideConfirm);
            confirm.gameObject.SetActive(false);
        }

        void Refresh()
        {
            walletText.text = "Pitaka: " + CoinWallet.Format(CoinWallet.Balance) + (CoinWallet.FinalPending ? "   (Itabi ang " + CoinWallet.Format(CoinWallet.FinalStillNeeded) + " para sa yelo at gatas)" : "");
            string equipped = CoinWallet.EquippedPaint;
            for (int i = 0; i < GaragePaint.All.Count; i++)
            {
                var paint = GaragePaint.All[i];
                swatchStatus[i].text = paint.id == equipped ? "GAMIT NA" : CoinWallet.Owns(paint.id) ? "Gamitin" : (paint.unlock ? "Unlock " : "") + CoinWallet.Format(paint.price);
                swatchStatus[i].color = paint.id == equipped ? new Color(0.1f, 0.5f, 0.2f) : CoinWallet.Owns(paint.id) || CoinWallet.CanAfford(paint.price) ? UILayout.Ink : new Color(0.6f, 0.2f, 0.2f);
            }
        }

        void Choose(GaragePaint.Paint paint)
        {
            if (confirm.gameObject.activeSelf) return;
            if (CoinWallet.Owns(paint.id))
            {
                CoinWallet.EquippedPaint = paint.id;
                noteText.text = paint.name + " ang gamit ng Vespa mo ngayon!";
                GameAudio.Play(Sfx.Click, 0.8f);
                Refresh();
                return;
            }
            if (!CoinWallet.CanAfford(paint.price))
            {
                noteText.text = "Kulang pa ng " + CoinWallet.Format(paint.price - CoinWallet.Balance) + ". Mangolekta pa ng piso sa mga level!";
                GameAudio.Play(Sfx.Locked, 0.8f);
                return;
            }
            if (CoinWallet.PurchaseThreatensFinal(paint.price))
            {
                pending = paint;
                confirmText.text = "Kailangan mo pa ito para sa yelo at gatas! Sigurado ka?\n<size=80%><color=" + DialogueData.EnglishColor + "><i>You still need this for the yelo and gatas! Are you sure?</i></color></size>";
                confirm.gameObject.SetActive(true);
                UILayout.Select(confirmNo);
                GameAudio.Play(Sfx.Warning, 0.6f);
                return;
            }
            Purchase(paint);
        }

        void Purchase(GaragePaint.Paint paint)
        {
            if (!CoinWallet.Buy(paint.id, paint.price)) return;
            CoinWallet.EquippedPaint = paint.id;
            noteText.text = "Nabili mo ang " + paint.name + "! Gamit na ito ng Vespa mo.";
            GameAudio.Play(Sfx.Star, 0.9f, 1.2f);
            Refresh();
        }

        void HideConfirm()
        {
            pending = null;
            confirm.gameObject.SetActive(false);
            UILayout.Select(swatches[0]);
        }

        void Show()
        {
            open = true;
            canvas.gameObject.SetActive(true);
            confirm.gameObject.SetActive(false);
            noteText.text = "Pumili ng kulay para sa Vespa mo. / Pick a color for your Vespa.";
            Refresh();
            CursorManager.OpenMenu(this);
            UILayout.Select(swatches[0]);
            GameAudio.Play(Sfx.Whoosh, 0.5f, 1.1f);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            canvas.gameObject.SetActive(false);
            CursorManager.CloseMenu(this);
            CoinWallet.Save();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            var callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        void Update()
        {
            if (!open) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                if (confirm.gameObject.activeSelf) HideConfirm();
                else Close();
            }
        }
    }
}
