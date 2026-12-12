using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    /// <summary>
    /// Music app: Library (album art, title, artist, length; tap to play), Now Playing (big album art,
    /// title, artist, seek bar with times, Previous / Play-Pause / Next, Shuffle, Repeat, volume) and the
    /// mini player bar shown at the bottom of every phone screen.
    /// </summary>
    public class PhoneMusicApp : MonoBehaviour
    {
        const float ArtTop = 72f;

        PhoneUI phone;
        RectTransform library;
        RectTransform nowPlaying;
        RectTransform listContent;
        TextMeshProUGUI emptyLabel;
        readonly List<RowRefs> rows = new List<RowRefs>();
        float innerWidth;

        Image bigFrame;
        Image bigArt;
        Image bigNote;
        TextMeshProUGUI bigTitle;
        TextMeshProUGUI bigArtist;
        PhoneSlider progress;
        TextMeshProUGUI elapsedText;
        TextMeshProUGUI totalText;
        Image playIcon;
        Image shuffleIcon;
        Image repeatIcon;
        TextMeshProUGUI repeatOne;
        PhoneSlider volume;

        RectTransform mini;
        Image miniArt;
        Image miniNote;
        TextMeshProUGUI miniTitle;
        TextMeshProUGUI miniArtist;
        Image miniPlay;

        class RowRefs
        {
            public TextMeshProUGUI title;
            public PhoneEqualizer eq;
            public TextMeshProUGUI duration;
        }

        public void Build(PhoneUI owner, RectTransform page, RectTransform screen)
        {
            phone = owner;
            innerWidth = phone.Width - 2f * PhoneUI.BezelWidth;

            library = PhoneKit.Rect("Library", page);
            UILayout.Stretch(library);
            nowPlaying = PhoneKit.Rect("NowPlaying", page);
            UILayout.Stretch(nowPlaying);

            BuildLibrary();
            BuildNowPlaying();
            BuildMiniPlayer(screen);

            MusicPlayer.SongStarted += OnSongStarted;
        }

        void OnDestroy()
        {
            MusicPlayer.SongStarted -= OnSongStarted;
        }

        // ---------- Library ----------

        void BuildLibrary()
        {
            phone.Header(library, "Musika", "Home", () => phone.Show(PhoneUI.Page.Home), true);
            var sub = PhoneKit.Rect("Paired", library);
            PhoneKit.Place(sub, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -(PhoneUI.LargeHeader + 2f)), new Vector2(innerWidth - 36f, 22f));
            var bt = PhoneKit.Icon(sub, "Bluetooth", PhoneSprites.Bluetooth, new Color(0.1f, 0.45f, 1f), 15f);
            PhoneKit.Place(bt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(15f, 15f));
            var playlistName = MusicPlayer.Instance && MusicPlayer.Instance.playlist ? MusicPlayer.Instance.playlist.playlistName : "Kart Radio";
            var label = PhoneKit.Text(sub, "Text", playlistName + "  ·  Kart", 14f, PhoneKit.SubText, TextAlignmentOptions.MidlineLeft, true);
            PhoneKit.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(innerWidth - 60f, 22f));

            var viewport = PhoneKit.Rect("Songs", library);
            UILayout.Stretch(viewport, 0f, 0f, PhoneUI.LargeHeader + 30f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            listContent = PhoneKit.Rect("Content", viewport);
            listContent.anchorMin = new Vector2(0f, 1f);
            listContent.anchorMax = new Vector2(1f, 1f);
            listContent.pivot = new Vector2(0.5f, 1f);
            listContent.sizeDelta = Vector2.zero;
            var layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 4, 10);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = listContent;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 28f;

            emptyLabel = PhoneKit.Text(library, "Empty", "Walang kanta pa.\n<size=80%><i>No songs yet. Add SongData assets to the Playlist.</i></size>", 17f, PhoneKit.SubText, TextAlignmentOptions.Center);
            emptyLabel.textWrappingMode = TextWrappingModes.Normal;
            PhoneKit.Place(emptyLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(innerWidth - 40f, 100f));
        }

        void RebuildLibrary()
        {
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                var child = listContent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            rows.Clear();
            var player = MusicPlayer.Instance;
            int count = player ? player.Songs.Count : 0;
            emptyLabel.gameObject.SetActive(count == 0);
            for (int i = 0; i < count; i++) SongRow(player.Songs[i], i);
            RefreshRows();
        }

        void SongRow(SongData song, int index)
        {
            var row = PhoneKit.Image(listContent, "Song" + index, new Color(1f, 1f, 1f, 0.55f), 14f);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 66f;
            PhoneKit.Tap(row.gameObject, () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.PlayIndex(index);
            }, false);
            var art = PhoneKit.AlbumArt(row.transform, "Art", 48f, 9f, out var picture, out var note);
            PhoneKit.Place(art, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(9f, 0f), new Vector2(48f, 48f));
            PhoneKit.SetArt(null, picture, note, song);
            float textWidth = innerWidth - 20f - 66f - 74f;
            var title = PhoneKit.Text(row.transform, "Title", song.DisplayTitle, 17f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft, true);
            PhoneKit.Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(66f, 10f), new Vector2(textWidth, 24f));
            var artist = PhoneKit.Text(row.transform, "Artist", song.DisplayArtist, 14f, PhoneKit.SubText, TextAlignmentOptions.MidlineLeft);
            PhoneKit.Place(artist.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(66f, -12f), new Vector2(textWidth, 20f));
            var duration = PhoneKit.Text(row.transform, "Duration", PhoneKit.Clock(song.Duration), 14f, PhoneKit.SubText, TextAlignmentOptions.MidlineRight);
            PhoneKit.Place(duration.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(44f, 22f));
            var eq = PhoneEqualizer.Create(row.transform, "Equalizer", 3, new Vector2(16f, 16f), PhoneKit.Accent);
            PhoneKit.Place((RectTransform)eq.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-58f, 0f), new Vector2(16f, 16f));
            rows.Add(new RowRefs { title = title, eq = eq, duration = duration });
        }

        void RefreshRows()
        {
            var player = MusicPlayer.Instance;
            for (int i = 0; i < rows.Count; i++)
            {
                bool now = player && player.CurrentIndex == i;
                rows[i].title.color = now ? PhoneKit.Accent : PhoneKit.Ink;
                rows[i].eq.gameObject.SetActive(now);
            }
        }

        // ---------- Now Playing ----------

        void BuildNowPlaying()
        {
            phone.Header(nowPlaying, "Now Playing", "Musika", () => phone.Show(PhoneUI.Page.Library), false);
            float artSize = Mathf.Min(236f, innerWidth - 70f);
            var artRect = PhoneKit.AlbumArt(nowPlaying, "AlbumArt", artSize, 22f, out bigArt, out bigNote);
            bigFrame = artRect.GetComponent<Image>();
            PhoneKit.Place(artRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -ArtTop), new Vector2(artSize, artSize));
            var artShadow = PhoneSprites.Shadow(PhoneKit.Image(nowPlaying, "ArtShadow", new Color(0f, 0f, 0f, 0.35f)), 20f).rectTransform;
            PhoneKit.Place(artShadow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -ArtTop + 20f - 8f), new Vector2(artSize + 40f, artSize + 40f));
            artShadow.SetSiblingIndex(artRect.GetSiblingIndex());

            float y = -ArtTop - artSize - 22f;
            bigTitle = PhoneKit.Text(nowPlaying, "Title", "", 23f, PhoneKit.Ink, TextAlignmentOptions.Center, true);
            PhoneKit.Place(bigTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(innerWidth - 36f, 32f));
            bigArtist = PhoneKit.Text(nowPlaying, "Artist", "", 17f, PhoneKit.SubText, TextAlignmentOptions.Center);
            PhoneKit.Place(bigArtist.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y - 34f), new Vector2(innerWidth - 36f, 24f));

            float barWidth = innerWidth - 48f;
            progress = PhoneSlider.Create(nowPlaying, "Progress", barWidth, PhoneKit.Ink, new Color(0f, 0f, 0f, 0.15f));
            PhoneKit.Place((RectTransform)progress.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y - 72f), new Vector2(barWidth, 28f));
            progress.onReleased = () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.Seek(progress.Value);
            };
            elapsedText = PhoneKit.Text(nowPlaying, "Elapsed", "0:00", 13f, PhoneKit.SubText, TextAlignmentOptions.MidlineLeft);
            PhoneKit.Place(elapsedText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(-barWidth * 0.5f, y - 98f), new Vector2(60f, 18f));
            totalText = PhoneKit.Text(nowPlaying, "Total", "0:00", 13f, PhoneKit.SubText, TextAlignmentOptions.MidlineRight);
            PhoneKit.Place(totalText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(barWidth * 0.5f, y - 98f), new Vector2(60f, 18f));

            float row = y - 154f;
            shuffleIcon = ControlButton(nowPlaying, "Shuffle", PhoneSprites.Shuffle, -118f, row, 24f, 40f, () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.Shuffle = !MusicPlayer.Instance.Shuffle;
            });
            ControlButton(nowPlaying, "Previous", PhoneSprites.Previous, -64f, row, 32f, 48f, () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.Previous();
            });
            var playCircle = PhoneKit.Image(nowPlaying, "PlayPause", PhoneKit.Ink, 0f, PhoneSprites.Circle);
            playCircle.preserveAspect = false;
            PhoneKit.Place(playCircle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, row), new Vector2(66f, 66f));
            playIcon = PhoneKit.Icon(playCircle.transform, "Icon", PhoneSprites.Play, Color.white, 30f);
            PhoneKit.Place(playIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
            PhoneKit.Tap(playCircle.gameObject, () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.TogglePlay();
            });
            ControlButton(nowPlaying, "Next", PhoneSprites.Next, 64f, row, 32f, 48f, () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.Next();
            });
            repeatIcon = ControlButton(nowPlaying, "Repeat", PhoneSprites.Repeat, 118f, row, 26f, 40f, () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.CycleRepeat();
            });
            repeatOne = PhoneKit.Text(repeatIcon.transform, "One", "1", 11f, PhoneKit.Accent, TextAlignmentOptions.Center, true);
            PhoneKit.Place(repeatOne.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(14f, 14f));

            float volumeY = row - 78f;
            var low = PhoneKit.Icon(nowPlaying, "VolumeLow", PhoneSprites.VolumeLow, PhoneKit.SubText, 20f);
            PhoneKit.Place(low.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-barWidth * 0.5f + 8f, volumeY), new Vector2(20f, 20f));
            var high = PhoneKit.Icon(nowPlaying, "VolumeHigh", PhoneSprites.Volume, PhoneKit.SubText, 22f);
            PhoneKit.Place(high.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(barWidth * 0.5f - 8f, volumeY), new Vector2(22f, 22f));
            volume = PhoneSlider.Create(nowPlaying, "Volume", barWidth - 64f, PhoneKit.SubText, new Color(0f, 0f, 0f, 0.15f));
            PhoneKit.Place((RectTransform)volume.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, volumeY), new Vector2(barWidth - 64f, 28f));
            volume.onChanged = v =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.Volume = v;
            };
            volume.onReleased = PlayerPrefs.Save;
        }

        Image ControlButton(RectTransform parent, string name, Sprite icon, float x, float y, float iconSize, float hitSize, System.Action onTap)
        {
            var hit = PhoneKit.Rect(name, parent);
            PhoneKit.Place(hit, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(hitSize, hitSize));
            PhoneKit.Tap(hit.gameObject, onTap);
            var image = PhoneKit.Icon(hit, "Icon", icon, PhoneKit.Ink, iconSize);
            PhoneKit.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
            return image;
        }

        // ---------- Mini player ----------

        void BuildMiniPlayer(RectTransform screen)
        {
            var bar = PhoneKit.Image(screen, "MiniPlayer", new Color(1f, 1f, 1f, 0.8f), 18f);
            mini = bar.rectTransform;
            PhoneKit.Place(mini, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, PhoneUI.IndicatorSpace), new Vector2(innerWidth - 16f, PhoneUI.MiniHeight));
            var shadow = bar.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.12f);
            shadow.effectDistance = new Vector2(0f, -2f);
            PhoneKit.Tap(bar.gameObject, () => phone.Show(PhoneUI.Page.NowPlaying), false);
            var art = PhoneKit.AlbumArt(mini, "Art", 44f, 9f, out miniArt, out miniNote);
            PhoneKit.Place(art, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(9f, 0f), new Vector2(44f, 44f));
            miniTitle = PhoneKit.Text(mini, "Title", "", 16f, PhoneKit.Ink, TextAlignmentOptions.MidlineLeft, true);
            PhoneKit.Place(miniTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, 9f), new Vector2(innerWidth - 16f - 62f - 54f, 22f));
            miniArtist = PhoneKit.Text(mini, "Artist", "", 13f, PhoneKit.SubText, TextAlignmentOptions.MidlineLeft);
            PhoneKit.Place(miniArtist.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, -11f), new Vector2(innerWidth - 16f - 62f - 54f, 18f));
            var play = PhoneKit.Rect("PlayPause", mini);
            PhoneKit.Place(play, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(46f, 46f));
            PhoneKit.Tap(play.gameObject, () =>
            {
                if (MusicPlayer.Instance) MusicPlayer.Instance.TogglePlay();
            });
            miniPlay = PhoneKit.Icon(play, "Icon", PhoneSprites.Play, PhoneKit.Ink, 24f);
            PhoneKit.Place(miniPlay.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
        }

        public void SetMiniVisible(bool visible)
        {
            if (mini) mini.gameObject.SetActive(visible);
        }

        // ---------- Navigation ----------

        public void ShowLibrary()
        {
            library.gameObject.SetActive(true);
            nowPlaying.gameObject.SetActive(false);
            RebuildLibrary();
        }

        public void ShowNowPlaying()
        {
            library.gameObject.SetActive(false);
            nowPlaying.gameObject.SetActive(true);
            if (MusicPlayer.Instance) volume.Value = MusicPlayer.Instance.Volume;
        }

        void OnSongStarted(SongData song)
        {
            if (library.gameObject.activeInHierarchy) RefreshRows();
        }

        void Update()
        {
            if (!phone.IsOpen) return;
            var player = MusicPlayer.Instance;
            var song = player ? player.Current : null;
            bool playing = player && player.IsPlaying;
            if (mini.gameObject.activeInHierarchy)
            {
                PhoneKit.SetArt(null, miniArt, miniNote, song);
                miniTitle.text = song ? song.DisplayTitle : "Walang tumutugtog";
                miniArtist.text = song ? song.DisplayArtist : "Not playing";
                miniPlay.sprite = playing ? PhoneSprites.Pause : PhoneSprites.Play;
            }
            if (library.gameObject.activeInHierarchy) RefreshRows();
            if (!nowPlaying.gameObject.activeInHierarchy || !player) return;
            PhoneKit.SetArt(bigFrame, bigArt, bigNote, song);
            bigTitle.text = song ? song.DisplayTitle : "Walang kanta";
            bigArtist.text = song ? song.DisplayArtist : "Add songs to the Playlist";
            float length = player.Length;
            if (!progress.Dragging) progress.Value = length > 0f ? player.Position / length : 0f;
            elapsedText.text = PhoneKit.Clock(progress.Dragging ? progress.Value * length : player.Position);
            totalText.text = PhoneKit.Clock(length);
            playIcon.sprite = playing ? PhoneSprites.Pause : PhoneSprites.Play;
            shuffleIcon.color = player.Shuffle ? PhoneKit.Accent : PhoneKit.SubText;
            repeatIcon.color = player.Repeat != MusicPlayer.RepeatMode.Off ? PhoneKit.Accent : PhoneKit.SubText;
            repeatOne.gameObject.SetActive(player.Repeat == MusicPlayer.RepeatMode.One);
            if (!volume.Dragging) volume.Value = player.Volume;
        }
    }
}
