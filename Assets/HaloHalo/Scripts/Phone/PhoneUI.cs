using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// The portrait phone: black bezel with rounded corners, dynamic-island pill, status bar
    /// (clock, signal, Bluetooth "Kart", battery), frosted see-through screen, home indicator and the
    /// apps (Home, Listahan, Messages, Chat, Music Library, Now Playing, mini player).
    /// It slides up from the bottom into the left lane (beside the road, right of the halo-halo cup, below the
    /// coin counter), shrunk by PhoneSystem.phoneScale so it never covers the road, and back down when closed.
    /// Built in code under PhoneSystem/Canvas/PhoneRoot; the game keeps running while it is open.
    /// </summary>
    public class PhoneUI : MonoBehaviour
    {
        public enum Page
        {
            Home,
            Listahan,
            Messages,
            Chat,
            Library,
            NowPlaying
        }

        public const float OpenTime = 0.3f;
        public const float CloseTime = 0.25f;
        public const float BezelWidth = 12f;
        public const float BezelRadius = 48f;
        public const float ScreenRadius = 36f;
        public const float StatusHeight = 50f;
        public const float IndicatorSpace = 26f;
        public const float MiniHeight = 62f;
        /// <summary>Height of a big-title page header ("‹ Home" row above the title).</summary>
        public const float LargeHeader = 84f;
        const float ToastTime = 2.6f;

        PhoneSystem system;
        LevelManager manager;
        RectTransform root;
        RectTransform screen;
        RectTransform pagesRoot;
        float width;
        float height;
        bool open;
        Coroutine slide;
        Page current = Page.Home;
        Page lastPage = Page.Home;
        readonly Dictionary<Page, RectTransform> pages = new Dictionary<Page, RectTransform>();
        Coroutine pageFade;

        TextMeshProUGUI statusClock;
        Image wallpaper;
        TextMeshProUGUI homeClock;
        TextMeshProUGUI homeDate;
        Image messagesBadge;
        TextMeshProUGUI messagesBadgeLabel;
        RectTransform listRows;
        readonly List<Image> goalIcons = new List<Image>();
        readonly List<TextMeshProUGUI> goalTitles = new List<TextMeshProUGUI>();
        readonly List<TextMeshProUGUI> goalNotes = new List<TextMeshProUGUI>();
        float listTimer;

        RectTransform toast;
        CanvasGroup toastGroup;
        Image toastAvatar;
        TextMeshProUGUI toastName;
        TextMeshProUGUI toastText;
        MessageData toastMessage;
        Coroutine toastRoutine;

        PhoneMessagesApp messagesApp;
        PhoneMusicApp musicApp;

        public bool IsOpen => open;
        public Page Current => current;
        public Page LastPage => lastPage;
        public float Width => width;
        public float Height => height;
        public PhoneSystem Owner => system;
        public LevelManager Manager => manager;

        public static PhoneUI Create(RectTransform canvas, PhoneSystem system)
        {
            var rect = PhoneKit.Rect("PhoneRoot", canvas);
            var ui = rect.gameObject.AddComponent<PhoneUI>();
            ui.system = system;
            ui.root = rect;
            ui.Build();
            return ui;
        }

        // ---------- Construction ----------

        void Build()
        {
            height = Mathf.Round(UILayout.ReferenceResolution.y * system.phoneHeight);
            width = Mathf.Round(height * 9f / 19.5f);
            // Top-left pivot: the phone sits in the left lane (beside the road, under the coin counter) and is
            // shrunk with localScale, so everything inside keeps the layout it was designed with.
            PhoneKit.Place(root, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(width, height));

            var shadow = PhoneSprites.Shadow(PhoneKit.Image(root, "Shadow", new Color(0f, 0f, 0f, 0.38f)), 34f).rectTransform;
            UILayout.Stretch(shadow, -34f, -34f, -34f + 10f, -34f - 10f);

            // Hollow black frame (12 px) so the frosted screen in the middle shows the game faintly behind it.
            var bezel = PhoneSprites.Bezel(PhoneKit.Image(root, "Bezel", PhoneKit.Bezel), BezelRadius);
            UILayout.Stretch(bezel.rectTransform);
            bezel.raycastTarget = true;
            var rim = PhoneSprites.Bezel(PhoneKit.Image(bezel.transform, "Rim", new Color(0.32f, 0.32f, 0.36f, 1f)), BezelRadius + 2f);
            UILayout.Stretch(rim.rectTransform, -2f, -2f, -2f, -2f);
            rim.transform.SetAsFirstSibling();
            SideButton(bezel.transform, false, 0.27f, 48f);
            SideButton(bezel.transform, false, 0.36f, 48f);
            SideButton(bezel.transform, true, 0.31f, 74f);

            var screenImage = PhoneKit.Image(bezel.transform, "Screen", PhoneKit.Frost, ScreenRadius);
            screen = screenImage.rectTransform;
            UILayout.Stretch(screen, BezelWidth, BezelWidth, BezelWidth, BezelWidth);
            screenImage.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            wallpaper = PhoneKit.Image(screen, "Wallpaper", Color.white, 0f, PhoneSprites.VerticalGradient(new Color(1f, 0.55f, 0.72f, 0.24f), new Color(0.55f, 0.42f, 1f, 0.18f)));
            wallpaper.preserveAspect = false;
            UILayout.Stretch(wallpaper.rectTransform);

            pagesRoot = PhoneKit.Rect("Pages", screen);
            SetPagesBottom(true);

            BuildStatusBar();
            BuildHome();
            BuildListahan();

            var messagesPage = PageRect("MessagesApp");
            var chatPage = PageRect("ChatThread");
            // App scripts live on PhoneRoot (always active while the phone is open), not on their pages.
            messagesApp = root.gameObject.AddComponent<PhoneMessagesApp>();
            messagesApp.Build(this, messagesPage, chatPage);
            pages[Page.Messages] = messagesPage;
            pages[Page.Chat] = chatPage;

            var musicPage = PageRect("MusicApp");
            musicApp = root.gameObject.AddComponent<PhoneMusicApp>();
            musicApp.Build(this, musicPage, screen);
            pages[Page.Library] = musicPage;
            pages[Page.NowPlaying] = musicPage;

            BuildToast();
            BuildIndicator();
            BuildCloseButton();

            foreach (var page in pages.Values) page.gameObject.SetActive(false);
            pages[Page.Home].gameObject.SetActive(true);
            Park();
            root.gameObject.SetActive(false);
        }

        static void SideButton(Transform bezel, bool right, float fromTop, float length)
        {
            var button = PhoneKit.Image(bezel, right ? "PowerButton" : "VolumeButton", new Color(0.2f, 0.2f, 0.24f, 1f), 2f);
            var rect = button.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(right ? 1f : 0f, 1f - fromTop);
            rect.pivot = new Vector2(right ? 0f : 1f, 0.5f);
            rect.anchoredPosition = new Vector2(right ? -1f : 1f, 0f);
            rect.sizeDelta = new Vector2(4f, length);
            rect.SetAsFirstSibling();
        }

        /// <summary>Creates a page that fills the area between the status bar and the mini player.</summary>
        public RectTransform PageRect(string name)
        {
            var page = PhoneKit.Rect(name, pagesRoot);
            UILayout.Stretch(page);
            page.gameObject.AddComponent<CanvasGroup>();
            return page;
        }

        void SetPagesBottom(bool withMiniPlayer)
        {
            UILayout.Stretch(pagesRoot, 0f, 0f, StatusHeight, withMiniPlayer ? IndicatorSpace + MiniHeight + 10f : IndicatorSpace);
        }

        void BuildStatusBar()
        {
            var bar = PhoneKit.Rect("StatusBar", screen);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, StatusHeight);

            statusClock = PhoneKit.Text(bar, "Clock", "7:30", 19f, PhoneKit.Ink, TextAlignmentOptions.Center, true);
            PhoneKit.Place(statusClock.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, -2f), new Vector2(70f, 30f));

            var island = PhoneKit.Image(bar, "DynamicIsland", Color.black, 14f);
            PhoneKit.Place(island.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(80f, 26f));
            var lens = PhoneKit.Image(island.transform, "Camera", new Color(0.1f, 0.12f, 0.2f), 0f, PhoneSprites.Circle);
            PhoneKit.Place(lens.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(10f, 10f));

            var cluster = PhoneKit.Rect("Icons", bar);
            // Signal, Bluetooth + "Kart", battery: kept right of the dynamic island.
            PhoneKit.Place(cluster, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, -2f), new Vector2(92f, 24f));
            var battery = PhoneKit.Icon(cluster, "Battery", PhoneSprites.Battery, PhoneKit.Ink, 25f);
            PhoneKit.Place(battery.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(25f, 25f));
            var kart = PhoneKit.Text(cluster, "Kart", "Kart", 13f, PhoneKit.Ink, TextAlignmentOptions.MidlineRight, true);
            PhoneKit.Place(kart.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-27f, 0f), new Vector2(31f, 20f));
            var bluetooth = PhoneKit.Icon(cluster, "Bluetooth", PhoneSprites.Bluetooth, new Color(0.1f, 0.45f, 1f), 14f);
            PhoneKit.Place(bluetooth.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-59f, 0f), new Vector2(14f, 14f));
            var signal = PhoneKit.Icon(cluster, "Signal", PhoneSprites.Signal, PhoneKit.Ink, 15f);
            PhoneKit.Place(signal.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-75f, 0f), new Vector2(15f, 15f));
        }

        /// <summary>Shared page header: optional "‹ Back" button and a title.</summary>
        public TextMeshProUGUI Header(RectTransform page, string title, string backLabel, System.Action onBack, bool large)
        {
            var header = PhoneKit.Rect("Header", page);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = Vector2.zero;
            header.sizeDelta = new Vector2(0f, large ? LargeHeader : 46f);
            if (onBack != null)
            {
                var back = PhoneKit.Rect("Back", header);
                PhoneKit.Place(back, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, 0f), new Vector2(120f, 36f));
                PhoneKit.Tap(back.gameObject, onBack);
                var chevron = PhoneKit.Icon(back, "Chevron", PhoneSprites.Back, new Color(0.1f, 0.45f, 1f), 22f);
                PhoneKit.Place(chevron.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(22f, 22f));
                var label = PhoneKit.Text(back, "Label", backLabel, 17f, new Color(0.1f, 0.45f, 1f), TextAlignmentOptions.MidlineLeft);
                PhoneKit.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(90f, 30f));
            }
            var text = PhoneKit.Text(header, "Title", title, large ? 30f : 19f, PhoneKit.Ink, large ? TextAlignmentOptions.BottomLeft : TextAlignmentOptions.Center, true);
            if (large)
            {
                text.rectTransform.anchorMin = new Vector2(0f, 0f);
                text.rectTransform.anchorMax = new Vector2(1f, 1f);
                text.rectTransform.offsetMin = new Vector2(18f, 4f);
                text.rectTransform.offsetMax = new Vector2(-18f, -36f);
            }
            else PhoneKit.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(width - 170f, 34f));
            return text;
        }

        void BuildHome()
        {
            var home = PageRect("HomeScreen");
            pages[Page.Home] = home;
            homeClock = PhoneKit.Text(home, "BigClock", "7:30", 66f, PhoneKit.Ink, TextAlignmentOptions.Center, true);
            PhoneKit.Place(homeClock.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(width - 40f, 80f));
            homeDate = PhoneKit.Text(home, "LevelName", "", 17f, PhoneKit.SubText, TextAlignmentOptions.Center, true);
            PhoneKit.Place(homeDate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(width - 40f, 24f));
            var paired = PhoneKit.Rect("Paired", home);
            PhoneKit.Place(paired, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(180f, 26f));
            var pill = PhoneKit.Image(paired, "Pill", new Color(1f, 1f, 1f, 0.55f), 13f);
            UILayout.Stretch(pill.rectTransform);
            var bt = PhoneKit.Icon(paired, "Bluetooth", PhoneSprites.Bluetooth, new Color(0.1f, 0.45f, 1f), 16f);
            PhoneKit.Place(bt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(16f, 16f));
            var pairedText = PhoneKit.Text(paired, "Text", "Konektado sa Kart", 14f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft, true);
            PhoneKit.Place(pairedText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(140f, 22f));

            float columnWidth = (width - 2f * BezelWidth - 36f) / 4f;
            AppIcon(home, "Mapa", system.mapAppIcon, PhoneSprites.Map, new Color(0.3f, 0.82f, 0.45f), new Color(0.1f, 0.55f, 0.35f), new Vector2(18f + columnWidth * 0.5f, -186f), OpenMap);
            AppIcon(home, "Listahan", system.listAppIcon, PhoneSprites.Checklist, new Color(1f, 0.82f, 0.3f), new Color(1f, 0.55f, 0.12f), new Vector2(18f + columnWidth * 1.5f, -186f), () => Show(Page.Listahan));

            var dock = PhoneKit.Image(home, "Dock", new Color(1f, 1f, 1f, 0.42f), 28f);
            PhoneKit.Place(dock.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(width - 2f * BezelWidth - 20f, 100f));
            var messages = AppIcon(dock.rectTransform, "Mensahe", system.messagesAppIcon, PhoneSprites.ChatBubble, PhoneKit.MessageGreen, PhoneKit.MessageGreenDark, new Vector2(0f, 0f), () => Show(Page.Messages), true);
            PhoneKit.Place(messages, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62f, 0f), messages.sizeDelta);
            messagesBadgeLabel = PhoneKit.Badge(messages.GetChild(0), "Badge", 26f, out messagesBadge);
            PhoneKit.Place(messagesBadge.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -6f), new Vector2(26f, 26f));
            var music = AppIcon(dock.rectTransform, "Musika", system.musicAppIcon, PhoneSprites.MusicNote, PhoneKit.MusicOrange, PhoneKit.MusicPink, Vector2.zero, () => Show(Page.Library), true);
            PhoneKit.Place(music, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(62f, 0f), music.sizeDelta);
            var eq = PhoneEqualizer.Create(music.GetChild(0), "Equalizer", 4, new Vector2(22f, 18f), Color.white);
            PhoneKit.Place((RectTransform)eq.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-6f, 6f), new Vector2(22f, 18f));
        }

        RectTransform AppIcon(RectTransform parent, string label, Sprite custom, Sprite glyph, Color top, Color bottom, Vector2 position, System.Action onTap, bool inDock = false)
        {
            const float size = 62f;
            var holder = PhoneKit.Rect("App_" + label, parent);
            PhoneKit.Place(holder, new Vector2(0f, 1f), new Vector2(0.5f, 1f), position, new Vector2(78f, size + 26f));
            var tile = PhoneKit.Image(holder, "Tile", Color.white, 0f, custom ? custom : PhoneSprites.AppTile(top, bottom));
            PhoneKit.Place(tile.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(size, size));
            if (!custom)
            {
                var icon = PhoneKit.Icon(tile.transform, "Glyph", glyph, Color.white, size * 0.56f);
                PhoneKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.56f, size * 0.56f));
            }
            var text = PhoneKit.Text(holder, "Label", label, 15f, PhoneKit.Ink, TextAlignmentOptions.Center, true);
            PhoneKit.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, inDock ? 0f : 0f), new Vector2(84f, 22f));
            PhoneKit.Tap(tile.gameObject, onTap);
            return holder;
        }

        void BuildListahan()
        {
            var page = PageRect("ListahanApp");
            pages[Page.Listahan] = page;
            Header(page, "Listahan", "Home", () => Show(Page.Home), true);
            listRows = PhoneKit.Rect("Goals", page);
            listRows.anchorMin = new Vector2(0f, 1f);
            listRows.anchorMax = new Vector2(1f, 1f);
            listRows.pivot = new Vector2(0.5f, 1f);
            listRows.anchoredPosition = new Vector2(0f, -(LargeHeader + 8f));
            listRows.sizeDelta = new Vector2(-24f, 420f);
            for (int i = 0; i < 6; i++)
            {
                var row = PhoneKit.Image(listRows, "Goal" + i, new Color(1f, 1f, 1f, 0.6f), 16f);
                PhoneKit.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -i * 66f), new Vector2(width - 2f * BezelWidth - 24f, 58f));
                var icon = PhoneKit.Image(row.transform, "Check", PhoneKit.MessageGreen, 0f, PhoneSprites.Circle);
                icon.preserveAspect = false;
                PhoneKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(30f, 30f));
                var tick = PhoneKit.Icon(icon.transform, "Tick", PhoneSprites.Check, Color.white, 22f);
                PhoneKit.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
                var title = PhoneKit.Text(row.transform, "Title", "", 19f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft, true);
                PhoneKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -5f), new Vector2(width - 110f, 26f));
                var note = PhoneKit.Text(row.transform, "Note", "", 13f, PhoneKit.SubText, TextAlignmentOptions.MidlineLeft);
                PhoneKit.Place(note.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(52f, 6f), new Vector2(width - 110f, 20f));
                goalIcons.Add(icon);
                goalTitles.Add(title);
                goalNotes.Add(note);
            }
        }

        void BuildToast()
        {
            toast = PhoneKit.Rect("PhoneToast", screen);
            PhoneKit.Place(toast, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -StatusHeight), new Vector2(width - 2f * BezelWidth - 14f, 74f));
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            var shadow = PhoneSprites.Shadow(PhoneKit.Image(toast, "Shadow", new Color(0f, 0f, 0f, 0.35f)), 14f).rectTransform;
            UILayout.Stretch(shadow, -14f, -14f, -14f + 4f, -14f - 4f);
            var card = PhoneKit.Image(toast, "Card", new Color(1f, 1f, 1f, 0.97f), 18f);
            UILayout.Stretch(card.rectTransform);
            PhoneKit.Tap(card.gameObject, () =>
            {
                if (toastMessage != null) Open(Page.Chat, toastMessage.speaker);
            }, false);
            var frame = PhoneKit.CircleImage(card.transform, "Avatar", 46f, new Color(0.56f, 0.3f, 0.9f), out toastAvatar);
            PhoneKit.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(46f, 46f));
            toastName = PhoneKit.Text(card.transform, "Sender", "", 16f, PhoneKit.Ink, TextAlignmentOptions.TopLeft, true);
            PhoneKit.Place(toastName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -9f), new Vector2(width - 120f, 22f));
            toastText = PhoneKit.Text(card.transform, "Text", "", 15f, PhoneKit.Ink, TextAlignmentOptions.TopLeft);
            toastText.textWrappingMode = TextWrappingModes.Normal;
            PhoneKit.Place(toastText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -31f), new Vector2(width - 120f, 38f));
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
        }

        void BuildIndicator()
        {
            var hit = PhoneKit.Rect("HomeIndicator", screen);
            PhoneKit.Place(hit, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(170f, IndicatorSpace));
            PhoneKit.Tap(hit.gameObject, () => Show(Page.Home), false);
            var bar = PhoneKit.Image(hit, "Bar", new Color(0.05f, 0.05f, 0.08f, 0.75f), 2.5f);
            PhoneKit.Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 9f), new Vector2(118f, 5f));
        }

        void BuildCloseButton()
        {
            var button = PhoneKit.Image(root, "CloseButton", new Color(0.1f, 0.1f, 0.13f, 0.92f), 0f, PhoneSprites.Circle);
            button.preserveAspect = false;
            PhoneKit.Place(button.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -6f), new Vector2(44f, 44f));
            var rim = button.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(1f, 1f, 1f, 0.5f);
            rim.effectDistance = new Vector2(1.5f, -1.5f);
            var x = PhoneKit.Icon(button.transform, "X", PhoneSprites.Close, Color.white, 22f);
            PhoneKit.Place(x.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            PhoneKit.Tap(button.gameObject, () => system.ClosePhone());
        }

        // ---------- Open / close ----------

        float CanvasHeight()
        {
            float canvasHeight = system.CanvasRect ? system.CanvasRect.rect.height : UILayout.ReferenceResolution.y;
            return canvasHeight < 10f ? UILayout.ReferenceResolution.y : canvasHeight;
        }

        /// <summary>Open position: top-left corner in the left lane, below the coin counter.</summary>
        float ShownY() => -PhoneSystem.LeftLaneTop;

        /// <summary>Closed position: just below the bottom of the screen.</summary>
        float HiddenY() => -(CanvasHeight() + 40f);

        /// <summary>Shrinks the phone (phoneScale), and a bit more if the screen is too short for it to fit.</summary>
        void ApplyScale()
        {
            float room = CanvasHeight() - PhoneSystem.LeftLaneTop - UILayout.SafeMargin;
            float scale = Mathf.Clamp(Mathf.Min(system.phoneScale, room / Mathf.Max(1f, height)), 0.4f, 1f);
            root.localScale = new Vector3(scale, scale, 1f);
        }

        void Park()
        {
            ApplyScale();
            root.anchoredPosition = new Vector2(PhoneSystem.LeftLanePhoneX, HiddenY());
        }

        public void Open(Page page, string speaker)
        {
            if (!open)
            {
                open = true;
                if (slide == null) Park();
                root.gameObject.SetActive(true);
                if (slide != null) StopCoroutine(slide);
                slide = StartCoroutine(Slide(true));
                GameAudio.Play(Sfx.Whoosh, 0.3f, 1.6f);
            }
            Show(page, speaker);
        }

        public void Close(bool instant)
        {
            if (!open && !instant) return;
            open = false;
            HideToast();
            if (slide != null) StopCoroutine(slide);
            slide = null;
            if (instant || !root.gameObject.activeInHierarchy)
            {
                Park();
                root.gameObject.SetActive(false);
                return;
            }
            GameAudio.Play(Sfx.Whoosh, 0.25f, 1.3f);
            slide = StartCoroutine(Slide(false));
        }

        IEnumerator Slide(bool show)
        {
            float x = PhoneSystem.LeftLanePhoneX;
            float from = root.anchoredPosition.y;
            float to = show ? ShownY() : HiddenY();
            // Start from below the screen unless it is part-way through closing.
            if (show && (from > to + 1f || from < HiddenY() - 1f)) from = HiddenY();
            float duration = show ? OpenTime : CloseTime;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = show ? PhoneKit.EaseOutCubic(t / duration) : PhoneKit.EaseInCubic(t / duration);
                root.anchoredPosition = new Vector2(x, Mathf.Lerp(from, to, k));
                yield return null;
            }
            root.anchoredPosition = new Vector2(x, to);
            slide = null;
            if (!show) root.gameObject.SetActive(false);
        }

        /// <summary>Called at the start of every level: phone closed, home screen, fresh lists.</summary>
        public void ResetForLevel(LevelManager levelManager)
        {
            manager = levelManager;
            Close(true);
            lastPage = Page.Home;
            current = Page.Home;
            foreach (var page in pages.Values) page.gameObject.SetActive(false);
            pages[Page.Home].gameObject.SetActive(true);
            SetPagesBottom(true);
            var level = manager ? manager.Level : null;
            homeDate.text = level != null ? "Level " + level.Number + " · " + level.Title : "";
            messagesApp.ResetForLevel();
            musicApp.SetMiniVisible(true);
        }

        // ---------- Navigation ----------

        public void Show(Page page, string speaker = null)
        {
            if (page == Page.Chat && string.IsNullOrEmpty(speaker)) speaker = messagesApp.LastSpeaker;
            if (page == Page.Chat && string.IsNullOrEmpty(speaker)) page = Page.Messages;
            var target = pages[page];
            foreach (var pair in pages)
                if (pair.Value != target) pair.Value.gameObject.SetActive(false);
            bool changed = page != current || !target.gameObject.activeSelf;
            target.gameObject.SetActive(true);
            current = page;
            lastPage = page;
            wallpaper.enabled = page == Page.Home;
            SetPagesBottom(page != Page.NowPlaying);
            musicApp.SetMiniVisible(page != Page.NowPlaying);
            if (page == Page.Messages) messagesApp.ShowList();
            else if (page == Page.Chat) messagesApp.ShowChat(speaker);
            else if (page == Page.Library) musicApp.ShowLibrary();
            else if (page == Page.NowPlaying) musicApp.ShowNowPlaying();
            else if (page == Page.Listahan) RefreshListahan();
            if (changed)
            {
                if (pageFade != null) StopCoroutine(pageFade);
                if (isActiveAndEnabled) pageFade = StartCoroutine(FadeIn(target));
            }
        }

        IEnumerator FadeIn(RectTransform page)
        {
            var group = page.GetComponent<CanvasGroup>();
            float t = 0f;
            while (t < 0.16f)
            {
                t += Time.unscaledDeltaTime;
                float k = PhoneKit.EaseOutCubic(t / 0.16f);
                if (group) group.alpha = k;
                page.anchoredPosition = new Vector2((1f - k) * 22f, 0f);
                yield return null;
            }
            if (group) group.alpha = 1f;
            page.anchoredPosition = Vector2.zero;
            pageFade = null;
        }

        void OpenMap()
        {
            var map = RoadMinimap.Instance;
            system.ClosePhone();
            if (map && !map.FullOpen) map.OpenFull();
        }

        // ---------- In-phone notification ----------

        /// <summary>A new message while the phone is open: small banner at the top of the phone screen.</summary>
        public void ShowToast(MessageData message)
        {
            if (current == Page.Chat && messagesApp.ShowingChatWith(message.speaker))
            {
                system.PlayDing();
                return;
            }
            toastMessage = message;
            toastName.text = message.speaker;
            toastText.text = message.tagalog;
            toastAvatar.sprite = message.avatar;
            toastAvatar.enabled = message.avatar;
            system.PlayDing();
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            if (isActiveAndEnabled) toastRoutine = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            toastGroup.blocksRaycasts = true;
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float k = PhoneKit.EaseOutBack(t / 0.22f);
                toastGroup.alpha = Mathf.Clamp01(t / 0.12f);
                toast.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-StatusHeight + 80f, -StatusHeight, k));
                yield return null;
            }
            toast.anchoredPosition = new Vector2(0f, -StatusHeight);
            yield return new WaitForSecondsRealtime(ToastTime);
            t = 0f;
            while (t < 0.18f)
            {
                t += Time.unscaledDeltaTime;
                toastGroup.alpha = 1f - t / 0.18f;
                yield return null;
            }
            HideToast();
        }

        void HideToast()
        {
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = null;
            toastMessage = null;
            if (!toastGroup) return;
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
        }

        // ---------- Per-frame updates ----------

        void Update()
        {
            if (!open) return;
            statusClock.text = PhoneSystem.ClockShort;
            if (current == Page.Home)
            {
                homeClock.text = PhoneSystem.ClockShort;
                PhoneKit.SetBadge(messagesBadge, messagesBadgeLabel, MessageService.Unread);
            }
            if (current == Page.Listahan)
            {
                listTimer -= Time.unscaledDeltaTime;
                if (listTimer <= 0f) RefreshListahan();
            }
        }

        void RefreshListahan()
        {
            listTimer = 0.25f;
            var m = manager ? manager : LevelManager.Instance;
            if (!m || m.Level == null) return;
            var level = m.Level;
            int row = 0;
            Goal(ref row, IngredientInfo.Name(level.Ingredient) + "  " + m.Collected + "/" + level.Required, "Kolektahin / Collect", m.Collected >= level.Required);
            int total = m.Checkpoints.Count;
            Goal(ref row, "Checkpoint  " + Mathf.Min(m.NextCheckpoint, total) + "/" + total, "Dumaan sa lahat / Pass every checkpoint", total > 0 && m.NextCheckpoint >= total);
            if (m.IsFinalLevel)
            {
                Goal(ref row, "Yelo  " + CoinWallet.Format(CoinWallet.YeloPrice), "Bilhin sa Halo-Halo shop / Buy at the shop", CoinWallet.YeloBought);
                Goal(ref row, "Gatas  " + CoinWallet.Format(CoinWallet.GatasPrice), "Bilhin sa Halo-Halo shop / Buy at the shop", CoinWallet.GatasBought);
                Goal(ref row, "Umuwi sa barangay", "Tumawid sa finish / Cross the finish", m.State == RaceState.Finished);
            }
            else
            {
                int balance = CoinWallet.Balance;
                Goal(ref row, "Piso  " + CoinWallet.Format(balance) + " / " + CoinWallet.Format(CoinWallet.FinalCost), "Pambili ng yelo at gatas / For ice and milk", balance >= CoinWallet.FinalCost || CoinWallet.FinalReady);
            }
            Goal(ref row, "Oras  " + PhoneKit.Clock(m.TimeLeft), "Natitirang oras / Time left", false, true);
            for (int i = row; i < goalTitles.Count; i++) goalTitles[i].transform.parent.gameObject.SetActive(false);
        }

        void Goal(ref int row, string title, string note, bool done, bool info = false)
        {
            if (row >= goalTitles.Count) return;
            goalTitles[row].transform.parent.gameObject.SetActive(true);
            goalTitles[row].text = title;
            goalNotes[row].text = note;
            var icon = goalIcons[row];
            icon.sprite = done ? PhoneSprites.Circle : PhoneSprites.Ring;
            icon.color = done ? PhoneKit.MessageGreen : info ? new Color(0.1f, 0.45f, 1f) : new Color(0.55f, 0.56f, 0.6f);
            icon.transform.GetChild(0).gameObject.SetActive(done);
            row++;
        }
    }
}
