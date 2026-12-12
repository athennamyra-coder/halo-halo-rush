using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace HaloHaloRush
{
    /// <summary>
    /// Root of the kart-paired smartphone. One copy is loaded from Resources/PhoneSystem before the
    /// first scene and kept with DontDestroyOnLoad, so it never duplicates when a level loads,
    /// restarts or returns to the menu. It owns the phone Canvas (banner, phone, Now Playing pill),
    /// reads the P / Esc / K / N / B keys in levels, keeps the phone clock and routes audio.
    /// The phone UI only shows inside the 5 levels; the music keeps playing everywhere.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(MessageService))]
    [RequireComponent(typeof(MusicPlayer))]
    public class PhoneSystem : MonoBehaviour
    {
        public const string ResourcePath = "PhoneSystem";
        public const int CanvasSortOrder = 70;

        static readonly int[] DefaultClock = { 450, 615, 760, 920, 1125 };

        [Header("Messages")]
        [Tooltip("Level1Messages ... Level5Messages.")]
        public LevelMessages[] levelMessages = new LevelMessages[0];
        [Tooltip("Roll back: use the old bottom-right card and the MGA MENSAHE window instead of the phone.")]
        public bool useLegacyPopups;

        [Header("Phone")]
        [Tooltip("Freeze the race while the phone is open. Off = the game keeps running.")]
        public bool pauseWhilePhoneOpen;
        public KeyCode phoneKey = KeyCode.P;
        public KeyCode playPauseKey = KeyCode.K;
        public KeyCode nextKey = KeyCode.N;
        public KeyCode previousKey = KeyCode.B;
        [Tooltip("Phone height as a fraction of the 1080p reference screen.")]
        [Range(0.4f, 0.85f)] public float phoneHeight = 0.7f;
        [Tooltip("Shrinks the whole phone on screen (its layout stays the same). It opens on the left, beside the road.")]
        [Range(0.5f, 1f)] public float phoneScale = 0.78f;

        [Header("Sounds")]
        [Tooltip("Played for every new message. Empty = a short synthesized ding.")]
        public AudioClip dingClip;
        [Range(0f, 1f)] public float dingVolume = 0.8f;

        [Header("Audio Mixer (optional)")]
        public AudioMixer mixer;
        public AudioMixerGroup musicGroup;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup uiGroup;
        [Tooltip("Exposed mixer parameter on the Music group, used to duck music under the message ding.")]
        public string musicVolumeParameter = "MusicVolume";

        [Header("Optional icon overrides")]
        public Sprite messagesAppIcon;
        public Sprite musicAppIcon;
        public Sprite mapAppIcon;
        public Sprite listAppIcon;

        static PhoneSystem instance;

        Canvas canvas;
        RectTransform canvasRect;
        PhoneBanner banner;
        PhoneUI phone;
        NowPlayingPill pill;
        AudioSource uiSource;
        bool inLevel;
        int clockStart = 450;
        int closedFrame = -10;
        float previousTimeScale = 1f;
        bool pausedByPhone;

        public static PhoneSystem Instance => instance;
        public static bool LegacyPopups => instance && instance.useLegacyPopups;
        public static bool IsOpen => instance && instance.phone && instance.phone.IsOpen;

        /// <summary>True while the phone is open or was closed this frame, so Esc does not also pause the game.</summary>
        public static bool BlocksEscape => IsOpen || (instance && Time.frameCount - instance.closedFrame <= 1);

        public RectTransform CanvasRect => canvasRect;
        public PhoneBanner Banner => banner;
        public PhoneUI Phone => phone;
        public bool InLevel => inLevel && LevelManager.Instance && !useLegacyPopups;

        /// <summary>Phone clock with AM/PM, stamped on each message ("7:31 AM").</summary>
        public static string ClockLabel => FormatClock(ClockMinutes, true);

        /// <summary>Phone clock for the status bar ("7:31").</summary>
        public static string ClockShort => FormatClock(ClockMinutes, false);

        static int ClockMinutes => (instance ? instance.clockStart : 450) + Mathf.FloorToInt(Time.timeSinceLevelLoad / 60f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance) return;
            var prefab = Resources.Load<PhoneSystem>(ResourcePath);
            var system = prefab ? Instantiate(prefab) : new GameObject().AddComponent<PhoneSystem>();
            system.name = "PhoneSystem";
        }

        void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            uiSource = gameObject.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;
            uiSource.spatialBlend = 0f;
            uiSource.ignoreListenerPause = false;
            BuildCanvas();
            SceneManager.sceneLoaded += OnSceneLoaded;
            MessageService.OnMessageReceived += OnMessage;
            MusicPlayer.SongStarted += OnSongStarted;
        }

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            MessageService.OnMessageReceived -= OnMessage;
            MusicPlayer.SongStarted -= OnSongStarted;
            RestoreTimeScale();
            instance = null;
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortOrder;
            UILayout.ConfigureScaler(go);
            canvasRect = (RectTransform)go.transform;
            pill = NowPlayingPill.Create(canvasRect, this);
            phone = PhoneUI.Create(canvasRect, this);
            banner = PhoneBanner.Create(canvasRect, this);
            canvas.enabled = false;
        }

        // ---------- Level lifecycle ----------

        /// <summary>Called by LevelManager.Start in every level (also after a restart).</summary>
        public static void BeginLevel(LevelManager manager)
        {
            if (!instance || !manager) return;
            int number = manager.Level != null ? manager.Level.Number : manager.levelNumber;
            var asset = instance.MessagesFor(number);
            instance.clockStart = asset ? asset.clockStartMinutes : DefaultClock[Mathf.Clamp(number - 1, 0, DefaultClock.Length - 1)];
            instance.inLevel = true;
            instance.RestoreTimeScale();
            MessageService.BeginLevel(number);
            instance.banner.Clear();
            instance.phone.ResetForLevel(manager);
            instance.RouteAudio();
            if (MusicPlayer.Instance) MusicPlayer.Instance.OnLevelStarted();
        }

        /// <summary>The LevelMessages asset for a level number, or null.</summary>
        public LevelMessages MessagesFor(int levelNumber)
        {
            if (levelMessages == null) return null;
            foreach (var asset in levelMessages)
                if (asset && asset.levelNumber == levelNumber) return asset;
            return null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            inLevel = false;
            RestoreTimeScale();
            if (phone) phone.Close(true);
            CursorManager.CloseMenu(this);
            if (banner) banner.Clear();
            RouteAudio();
        }

        // ---------- Opening and closing ----------

        public static void Toggle()
        {
            if (!instance || !instance.InLevel) return;
            if (IsOpen) instance.ClosePhone();
            else instance.OpenPhone(instance.phone.LastPage, null);
        }

        public static void OpenApp(PhoneUI.Page page)
        {
            if (!instance || !instance.InLevel) return;
            if (IsOpen && instance.phone.Current == page) instance.ClosePhone();
            else instance.OpenPhone(page, null);
        }

        /// <summary>Banner tap or P while a banner shows: open the phone on that message's chat.</summary>
        public void OpenFromBanner(MessageData message, SongData song)
        {
            if (!InLevel) return;
            if (message != null) OpenPhone(PhoneUI.Page.Chat, message.speaker);
            else if (song) OpenPhone(PhoneUI.Page.NowPlaying, null);
            else OpenPhone(phone.LastPage, null);
        }

        void OpenPhone(PhoneUI.Page page, string speaker)
        {
            var manager = LevelManager.Instance;
            if (!manager || manager.State == RaceState.Finished || manager.Paused || manager.Talking) return;
            bool wasOpen = phone.IsOpen;
            banner.Suppress(true);
            phone.Open(page, speaker);
            if (wasOpen) return;
            CursorManager.OpenMenu(this);
            if (manager.Hud) manager.Hud.SetPhoneDim(true);
            if (pauseWhilePhoneOpen && !pausedByPhone)
            {
                pausedByPhone = true;
                previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                HaloKartInput.Locked = true;
            }
        }

        public void ClosePhone()
        {
            if (!phone.IsOpen) return;
            phone.Close(false);
            closedFrame = Time.frameCount;
            AfterClose();
        }

        void AfterClose()
        {
            CursorManager.CloseMenu(this);
            var manager = LevelManager.Instance;
            if (manager && manager.Hud) manager.Hud.SetPhoneDim(false);
            RestoreTimeScale();
            banner.Suppress(false);
        }

        void RestoreTimeScale()
        {
            if (!pausedByPhone) return;
            pausedByPhone = false;
            Time.timeScale = previousTimeScale;
            HaloKartInput.Locked = false;
        }

        // ---------- Every frame ----------

        void Update()
        {
            var manager = LevelManager.Instance;
            bool level = InLevel;
            bool hidden = !level || manager.Paused || SettingsPopup.IsOpen || MusicManager.InEnding;
            if (canvas.enabled == hidden) canvas.enabled = !hidden;
            if (level && phone.IsOpen && (manager.State == RaceState.Finished || manager.Talking))
            {
                phone.Close(false);
                AfterClose();
            }
            if (!level || manager.Paused || SettingsPopup.IsOpen) return;
            // The pause menu resets timeScale when it closes; keep the race frozen if the phone asked for it.
            if (pausedByPhone && Time.timeScale > 0f) Time.timeScale = 0f;
            HandleKeys(manager);
        }

        void HandleKeys(LevelManager manager)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && phone.IsOpen)
            {
                ClosePhone();
                return;
            }
            if (Input.GetKeyDown(phoneKey) && !manager.Talking && manager.State != RaceState.Finished)
            {
                if (phone.IsOpen) ClosePhone();
                else if (banner.CurrentMessage != null || banner.CurrentSong) OpenFromBanner(banner.CurrentMessage, banner.CurrentSong);
                else OpenPhone(phone.LastPage, null);
            }
            var music = MusicPlayer.Instance;
            // K / N / B do nothing from Level 5's finish until the ending is over (Halo Halo Song can't be replaced).
            if (!music || manager.Talking || MusicManager.Locked) return;
            if (Input.GetKeyDown(playPauseKey)) music.TogglePlay();
            if (Input.GetKeyDown(nextKey)) music.Next();
            if (Input.GetKeyDown(previousKey)) music.Previous();
        }

        // ---------- Messages and songs ----------

        void OnMessage(MessageData message)
        {
            if (!InLevel) return;
            // The banner and the in-phone toast each play the ding when the message actually shows.
            if (phone.IsOpen) phone.ShowToast(message);
            else banner.Enqueue(message);
        }

        void OnSongStarted(SongData song)
        {
            if (!InLevel || phone.IsOpen || !song) return;
            banner.EnqueueSong(song);
        }

        /// <summary>Notification sound; also ducks the music to about half for a second.</summary>
        public void PlayDing()
        {
            if (dingClip) uiSource.PlayOneShot(dingClip, dingVolume * GameAudio.SfxLevel);
            else
            {
                GameAudio.Play(Sfx.Hover, 0.7f, 1.8f);
                GameAudio.Play(Sfx.Hover, 0.5f, 2.2f);
            }
            MusicManager.Duck();
        }

        // ---------- Layout helpers ----------

        /// <summary>
        /// Left "lane" used by the phone and its message banner, so neither covers the road in the middle of the
        /// screen: below the coin counter (top-left) and, for the phone, just right of the halo-halo cup.
        /// Canvas units; every HUD canvas uses the same scaler, so these line up with the HUD panels.
        /// </summary>
        public static float LeftLaneTop => UILayout.SafeMargin + CoinHUD.PanelTop + CoinHUD.PanelSize.y + 12f;

        /// <summary>Left edge for the phone: right of the halo-halo cup panel.</summary>
        public static float LeftLanePhoneX => UILayout.SafeMargin + HaloHaloProgressUI.PanelWidth + 14f;

        /// <summary>Bottom edge of the HUD's timer / checkpoint row, in canvas units from the top of the screen.</summary>
        public float TopRowBottom()
        {
            var manager = LevelManager.Instance;
            float scale = canvas ? Mathf.Max(0.0001f, canvas.scaleFactor) : 1f;
            if (manager && manager.Hud && manager.Hud.TryGetTopRowBottom(out float screenY)) return (Screen.height - screenY) / scale;
            return 128f;
        }

        /// <summary>Routes the phone songs into the mixer's Music group and the game's sound effects into SFX.
        /// (The theme is routed by MusicManager; it and the phone songs share the Music group and its volume.)</summary>
        void RouteAudio()
        {
            if (uiSource) uiSource.outputAudioMixerGroup = uiGroup;
            if (MusicPlayer.Instance) MusicPlayer.Instance.SetOutput(musicGroup);
            if (!sfxGroup) return;
            var audio = GameAudio.Instance;
            if (!audio) return;
            foreach (var source in audio.GetComponents<AudioSource>()) source.outputAudioMixerGroup = sfxGroup;
        }

        static string FormatClock(int minutes, bool ampm)
        {
            minutes = ((minutes % 1440) + 1440) % 1440;
            int hour = minutes / 60;
            int minute = minutes % 60;
            int h12 = hour % 12 == 0 ? 12 : hour % 12;
            string text = h12 + ":" + minute.ToString("00");
            if (ampm) text += hour < 12 ? " AM" : " PM";
            return text;
        }
    }
}
