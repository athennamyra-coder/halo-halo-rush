using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// HUD "Now Playing" pill above the speed display: tiny album art, scrolling song title and an
    /// equalizer that moves while music plays. Clicking it opens the phone on Now Playing.
    /// Hidden when there are no songs, outside levels and after the finish line.
    /// </summary>
    public class NowPlayingPill : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(330f, 58f);

        /// <summary>Distance of the pill's bottom edge above the bottom of the screen (keeps the speed text clear).</summary>
        public const float BottomOffset = 128f;

        PhoneSystem system;
        RectTransform root;
        CanvasGroup group;
        Image art;
        Image note;
        PhoneMarquee title;
        TextMeshProUGUI artist;
        float alpha;

        public static NowPlayingPill Create(RectTransform canvas, PhoneSystem system)
        {
            var rect = PhoneKit.Rect("NowPlayingPill", canvas);
            PhoneKit.Place(rect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-UILayout.SafeMargin, BottomOffset), Size);
            var pill = rect.gameObject.AddComponent<NowPlayingPill>();
            pill.system = system;
            pill.root = rect;
            pill.Build();
            return pill;
        }

        void Build()
        {
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var background = PhoneKit.Image(root, "Background", new Color(0.08f, 0.07f, 0.12f, 0.78f), Size.y * 0.5f);
            UILayout.Stretch(background.rectTransform);
            var rim = background.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(1f, 1f, 1f, 0.18f);
            rim.effectDistance = new Vector2(1f, -1f);
            PhoneKit.Tap(background.gameObject, () =>
            {
                if (PhoneSystem.Instance) PhoneSystem.OpenApp(PhoneUI.Page.NowPlaying);
            }, false);

            var artRect = PhoneKit.AlbumArt(root, "Art", 42f, 10f, out art, out note);
            PhoneKit.Place(artRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(42f, 42f));

            title = PhoneMarquee.Create(root, "Title", Size.x - 58f - 54f, 26f, 19f, Color.white, true);
            PhoneKit.Place((RectTransform)title.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, 8f), new Vector2(Size.x - 58f - 54f, 26f));
            artist = PhoneKit.Text(root, "Artist", "", 13f, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.MidlineLeft);
            PhoneKit.Place(artist.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, -13f), new Vector2(Size.x - 58f - 54f, 18f));

            var eq = PhoneEqualizer.Create(root, "Equalizer", 4, new Vector2(26f, 24f), new Color(1f, 0.45f, 0.7f));
            PhoneKit.Place((RectTransform)eq.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(26f, 24f));
        }

        void Update()
        {
            var player = MusicPlayer.Instance;
            var song = player ? player.Current : null;
            var manager = LevelManager.Instance;
            bool show = song && system.InLevel && manager.State != RaceState.Finished;
            alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.5f;
            if (!song) return;
            PhoneKit.SetArt(null, art, note, song);
            title.SetText(song.DisplayTitle);
            artist.text = player.IsPlaying ? song.DisplayArtist : "Naka-pause · K para tumugtog";
        }
    }
}
