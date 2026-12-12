using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class FinalShopPurchase : ClickInteractable
    {
        public static readonly Vector2 PanelSize = new Vector2(940f, 600f);
        public static readonly Vector2 ItemSize = new Vector2(380f, 250f);

        public Vector3 clickCenter = new Vector3(0f, 1.5f, 0f);
        public Vector3 clickSize = new Vector3(6f, 3.5f, 5f);
        public Transform building;
        public float reopenDelay = 3f;

        static FinalShopPurchase instance;

        Canvas canvas;
        TextMeshProUGUI walletText;
        TextMeshProUGUI noteText;
        Button yeloButton;
        Button gatasButton;
        Button closeButton;
        TextMeshProUGUI yeloLabel;
        TextMeshProUGUI gatasLabel;
        bool open;
        float lastClosed = -10f;
        float previousTimeScale = 1f;

        public static FinalShopPurchase Instance => instance;
        public static bool IsOpen => instance && instance.open;
        public Vector3 Position => building ? building.position : transform.position;

        void Awake()
        {
            instance = this;
            range = 14f;
            hoverIcon = CursorIcon.Hand;
            ringRadius = 1.6f;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (open) Time.timeScale = previousTimeScale;
        }

        protected override Collider BuildVolume(GameObject holder)
        {
            var box = holder.AddComponent<BoxCollider>();
            holder.transform.position = building ? building.position : transform.position;
            holder.transform.rotation = building ? building.rotation : transform.rotation;
            box.center = clickCenter;
            box.size = clickSize;
            return box;
        }

        protected override Vector3 InteractionPoint => Position;
        protected override Vector3 RingPosition => Position;

        protected override bool Available()
        {
            var manager = LevelManager.Instance;
            return manager && manager.State == RaceState.Racing && !manager.Paused && !open && !PhoneMessageUI.Blocking;
        }

        protected override bool TryGetPlayerPosition(out Vector3 position)
        {
            position = Vector3.zero;
            var manager = LevelManager.Instance;
            if (!manager || !manager.Kart) return false;
            position = manager.Kart.transform.position;
            return true;
        }

        protected override void OnClicked()
        {
            Open();
        }

        void OnTriggerEnter(Collider other)
        {
            if (!KartLookup.FromCollider(other)) return;
            if (Time.unscaledTime - lastClosed < reopenDelay) return;
            if (CoinWallet.FinalReady) return;
            Open();
        }

        public void Open()
        {
            if (open || !Available()) return;
            if (!canvas) Build();
            open = true;
            canvas.gameObject.SetActive(true);
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            HaloKartInput.Locked = true;
            CursorManager.OpenMenu(this);
            noteText.text = "Yelo + Gatas = " + CoinWallet.Format(CoinWallet.FinalCost);
            Refresh();
            UILayout.Select(!CoinWallet.YeloBought ? yeloButton : !CoinWallet.GatasBought ? gatasButton : closeButton);
            GameAudio.Play(Sfx.Whoosh, 0.6f, 1.1f);
        }

        void Build()
        {
            canvas = UILayout.CreateCanvas("HaloHaloShopCanvas", 79, transform);
            var safe = UILayout.SafeArea(canvas);
            var dim = UILayout.NewRect("Dim", canvas.transform);
            UILayout.Stretch(dim);
            dim.SetAsFirstSibling();
            dim.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.02f, 0.1f, 0.6f);
            var panel = UILayout.NewRect("Panel", safe);
            UILayout.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UILayout.Panel(panel, UILayout.PanelColor, new Color(1f, 0.32f, 0.62f), 7f);
            var title = UILayout.Text(panel, "Title", "HALO-HALO SHOP", 46f, new Color(1f, 0.32f, 0.62f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(700f, 60f));
            walletText = UILayout.Text(panel, "Wallet", "", 36f, new Color(0.75f, 0.5f, 0.05f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(walletText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(700f, 48f));
            yeloButton = Item(panel, "Yelo", "YELO", "Shaved ice", CoinWallet.YeloPrice, new Vector2(-210f, 10f), new Color(0.6f, 0.85f, 1f), out yeloLabel);
            gatasButton = Item(panel, "Gatas", "GATAS", "Evaporated milk", CoinWallet.GatasPrice, new Vector2(210f, 10f), new Color(1f, 0.95f, 0.8f), out gatasLabel);
            yeloButton.onClick.AddListener(() => Buy(true));
            gatasButton.onClick.AddListener(() => Buy(false));
            noteText = UILayout.Text(panel, "Note", "", 26f, UILayout.Ink, TextAlignmentOptions.Center, false, false);
            UILayout.Place(noteText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(PanelSize.x - 80f, 60f));
            noteText.textWrappingMode = TextWrappingModes.Normal;
            noteText.enableAutoSizing = true;
            noteText.fontSizeMin = 20f;
            noteText.fontSizeMax = 26f;
            closeButton = UILayout.MakeButton(panel, "CloseButton", "Close", new Vector2(240f, 62f), new Color(1f, 0.52f, 0.16f), null, 28f);
            UILayout.Place((RectTransform)closeButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(240f, 62f));
            closeButton.onClick.AddListener(Close);
            Link(yeloButton, null, gatasButton, null, closeButton);
            Link(gatasButton, yeloButton, null, null, closeButton);
            Link(closeButton, null, null, yeloButton, null);
            canvas.gameObject.SetActive(false);
        }

        static void Link(Selectable s, Selectable left, Selectable right, Selectable up, Selectable down)
        {
            s.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right, selectOnUp = up, selectOnDown = down };
        }

        Button Item(RectTransform panel, string name, string title, string english, int price, Vector2 position, Color color, out TextMeshProUGUI status)
        {
            var button = UILayout.MakeButton(panel, name + "Button", "", ItemSize, color, null, 26f);
            var rect = (RectTransform)button.transform;
            UILayout.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, ItemSize);
            var head = UILayout.Text(rect, "Title", title, 52f, UILayout.Ink, TextAlignmentOptions.Center, true, false);
            UILayout.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(ItemSize.x - 30f, 64f));
            var sub = UILayout.Text(rect, "English", english, 24f, UILayout.Ink, TextAlignmentOptions.Center, false, false);
            UILayout.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(ItemSize.x - 30f, 34f));
            status = UILayout.Text(rect, "Status", "Bilhin: " + CoinWallet.Format(price), 34f, new Color(0.1f, 0.5f, 0.2f), TextAlignmentOptions.Center, true, false);
            UILayout.Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(ItemSize.x - 30f, 50f));
            return button;
        }

        void Refresh()
        {
            walletText.text = "Pera mo: " + CoinWallet.Format(CoinWallet.Balance);
            yeloLabel.text = CoinWallet.YeloBought ? "BINILI NA!" : "Bilhin: " + CoinWallet.Format(CoinWallet.YeloPrice);
            gatasLabel.text = CoinWallet.GatasBought ? "BINILI NA!" : "Bilhin: " + CoinWallet.Format(CoinWallet.GatasPrice);
            yeloButton.interactable = !CoinWallet.YeloBought;
            gatasButton.interactable = !CoinWallet.GatasBought;
        }

        void Buy(bool yelo)
        {
            bool ok = yelo ? CoinWallet.BuyYelo() : CoinWallet.BuyGatas();
            if (ok)
            {
                GameAudio.Play(Sfx.Star, 0.9f, 1.3f);
                noteText.text = yelo ? "Salamat! May yelo na tayo." : "Salamat! May gatas na tayo.";
                Refresh();
                if (CoinWallet.FinalReady) StartCoroutine(Done());
                else UILayout.Select(yelo ? gatasButton : yeloButton);
                return;
            }
            GameAudio.Play(Sfx.Locked, 0.8f);
            int missing = CoinWallet.FinalStillNeeded - CoinWallet.Balance;
            noteText.text = "Kulang pa ng " + CoinWallet.Format(Mathf.Max(1, missing)) + ". / Not enough coins yet.";
            StartCoroutine(NotEnough(Mathf.Max(1, missing)));
        }

        IEnumerator Done()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            Close();
            // Shop confirmation arrives as a phone message; the player keeps driving.
            MessageService.SendKey("Msg_L5_ShopDone", 0, true);
            DirectionPrompt.Show("Umuwi ka na! Sundan ang arrow papunta sa barangay →", 5f);
        }

        IEnumerator NotEnough(int missing)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            Close();
            int available = 0;
            foreach (var c in CoinCollectible.All) if (c && c.Available) available += c.value;
            if (available < missing) CoinCollectible.RespawnCollected();
            CoinCollectible.SetHighlight(true);
            MessageService.SendKey("Msg_L5_ShopShort", missing);
            DirectionPrompt.Show("Hanapin ang mga piso! Nakailaw sila sa mapa.", 4.5f);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            lastClosed = Time.unscaledTime;
            canvas.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
            HaloKartInput.Locked = false;
            CursorManager.CloseMenu(this);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        protected override void Update()
        {
            base.Update();
            if (open && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1))) Close();
        }
    }
}
