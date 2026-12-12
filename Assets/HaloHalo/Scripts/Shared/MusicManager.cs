using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace HaloHaloRush
{
    /// <summary>
    /// The game's one background-music player.
    ///
    /// Created once, before the first scene (main menu) loads, from Resources/MusicManager.prefab and kept with
    /// DontDestroyOnLoad. A second copy (e.g. one placed in a scene by hand) destroys itself, so it never duplicates
    /// when scenes load, a level restarts or the player returns to the menu. The theme ("Halo Halo Song") starts on
    /// the main menu, loops, and keeps playing without a cut through the hub and Levels 1-5.
    ///
    /// Phone songs (MusicPlayer on the PhoneSystem) and the theme are never heard together:
    ///  - the player picks a song on the phone  -> 1 s crossfade theme -> song, then the theme pauses;
    ///  - the player pauses the phone music, or the playlist ends with repeat off
    ///                                          -> 1 s crossfade song -> theme (it resumes where it stopped).
    /// Both play through the AudioMixer's Music group. Its exposed volume is the Settings "Music" slider
    /// (GameAudio.MusicLevel, saved in PlayerPrefs) and is ducked for a second under each message ding.
    /// The Esc pause menu pauses both (LevelManager sets AudioListener.pause; the hub calls PauseMusic); fades wait until it closes.
    ///
    /// Finale and ending:
    ///  - Level 5 cleared (FadeOutForFinale): theme or phone song fades out over 1 s and the phone music is locked.
    ///  - "Go Home" loads the hub; the music stays silent until Nelar arrives at the barangay, where EndingMusicTrigger
    ///    calls BeginEnding: the theme restarts FROM THE BEGINNING with a 0.5 s fade-in at full music volume and loops
    ///    through the cutscene and credits. The phone can't play, and message dings don't duck it.
    ///  - EndEnding (credits closed) fades it out over 2 s; after a short rest the theme comes back as usual.
    /// Any other scene change (retry, main menu) brings the normal theme back.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class MusicManager : MonoBehaviour
    {
        const string ResourcePath = "MusicManager";

        [Header("Theme")]
        [Tooltip("Main theme, looped from the main menu through Level 5 (Assets/Audio/Music/Theme).")]
        public AudioClip theme;
        [Range(0f, 1f)] public float themeVolume = 0.8f;
        [Tooltip("Seconds to crossfade between the theme and a phone song.")]
        public float crossfadeTime = 1f;
        [Tooltip("Theme level on a level's results screen (1 = unchanged). Back to full on the next scene.")]
        [Range(0f, 1f)] public float resultsDim = 0.55f;

        [Header("Mixer (Music group)")]
        public AudioMixer mixer;
        public AudioMixerGroup musicGroup;
        [Tooltip("Exposed parameter on the Music group's volume (dB).")]
        public string volumeParameter = "MusicVolume";

        [Header("Message ding ducking")]
        [Range(0f, 1f)] public float duckLevel = 0.5f;
        public float duckHold = 1f;
        public float duckFade = 0.5f;

        [Header("Ending")]
        [Tooltip("Quiet seconds after the ending music fades out, before the theme comes back as usual.")]
        public float afterEndingRest = 2f;
        [Tooltip("Fade-in of the normal theme after the ending, or after a finale that did not go to the ending.")]
        public float themeReturnFade = 1.5f;

        enum Mode { Normal, Silenced, Ending }

        static MusicManager instance;

        AudioSource themeSource;
        bool themeStarted;
        bool themeHeld;
        float phoneMix;
        float dim = 1f;
        float dimTarget = 1f;
        float duck = 1f;
        float duckTimer;
        float stalled;
        float lastMixerDb = float.NaN;
        Mode mode = Mode.Normal;
        float master = 1f;        // fade for the finale / ending, on top of everything else
        float masterTarget = 1f;
        float masterSpeed = 1f;
        bool menuPaused;          // hub pause menu
        bool resting;             // quiet gap after the ending: the watchdog must not restart the theme
        Coroutine routine;

        public static MusicManager Instance => instance;

        /// <summary>True from Level 5's finish until the ending is over: the phone music app can't play.</summary>
        public static bool Locked => instance && instance.mode != Mode.Normal;

        /// <summary>True while the ending music plays (cutscene and credits).</summary>
        public static bool InEnding => instance && instance.mode == Mode.Ending;

        /// <summary>True while the theme is the music being heard (not handed over to a phone song).</summary>
        public static bool ThemeAudible => instance && instance.themeStarted && instance.phoneMix < 1f;

        /// <summary>Volume factor for the phone's song source: the crossfade (plus slider and duck when there is no mixer).</summary>
        public static float PhoneGain => instance ? instance.phoneMix * instance.master * instance.SourceGain : GameAudio.MusicLevel;

        /// <summary>True once a paused phone song has fully faded out, so MusicPlayer can pause its source.</summary>
        public static bool PhoneSilent => !instance || instance.phoneMix <= 0f;

        bool UsesMixer => mixer && musicGroup && !string.IsNullOrEmpty(volumeParameter);

        // With a mixer the slider and ducking are applied once on the Music group; without one, on each source.
        float SourceGain => UsesMixer ? 1f : GameAudio.MusicLevel * duck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance) return;
            var prefab = Resources.Load<MusicManager>(ResourcePath);
            if (!prefab) Debug.LogWarning("[Music] Resources/MusicManager.prefab is missing: run Tools > Halo Halo Rush > Import Music.");
            var manager = prefab ? Instantiate(prefab) : new GameObject().AddComponent<MusicManager>();
            manager.name = "MusicManager";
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
            themeSource = gameObject.AddComponent<AudioSource>();
            themeSource.playOnAwake = false;
            themeSource.loop = true;
            themeSource.spatialBlend = 0f;
            themeSource.priority = 0;
            themeSource.volume = 0f;
            // Not ignored: the Esc pause menu (AudioListener.pause) pauses the theme too.
            themeSource.ignoreListenerPause = false;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start()
        {
            ResolveMixer();
            StartTheme();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (UsesMixer) mixer.ClearFloat(volumeParameter);
            instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
        {
            if (loadMode != LoadSceneMode.Single) return;
            dimTarget = 1f;
            PauseMusic(false);
            // After Level 5: stay silent only on the way to the ending ("Go Home"); retry / menu bring the theme back.
            if (mode == Mode.Silenced && !HubSave.PlayEnding) ReturnToTheme(false);
            // Left the hub in the middle of the ending: back to the normal theme.
            else if (mode == Mode.Ending) ReturnToTheme(false);
        }

        // ---------- API ----------

        /// <summary>Makes sure the theme is playing. Safe to call from every scene: it never restarts the song.</summary>
        public static void PlayTheme()
        {
            if (instance) instance.StartTheme();
        }

        /// <summary>Lowers the music for about a second (message ding). Not during the ending.</summary>
        public static void Duck()
        {
            if (instance && instance.mode != Mode.Ending) instance.duckTimer = instance.duckHold;
        }

        /// <summary>Level 5 cleared: fade out whatever is playing (theme or phone song) and lock the phone music.</summary>
        public static void FadeOutForFinale(float seconds = 1f)
        {
            if (!instance) return;
            instance.StopRoutine();
            instance.mode = Mode.Silenced;
            instance.FadeTo(0f, seconds);
        }

        /// <summary>
        /// Nelar has reached the barangay: restart the theme from the beginning, fade it in over
        /// <paramref name="fadeIn"/> seconds at full music volume, and loop it through the ending and credits.
        /// </summary>
        public static void BeginEnding(float fadeIn = 0.5f)
        {
            if (!instance) return;
            instance.StopRoutine();
            instance.routine = instance.StartCoroutine(instance.EndingRoutine(fadeIn));
        }

        /// <summary>The ending and credits are over: fade the ending music out, then the theme returns as usual.</summary>
        public static void EndEnding(float fadeOut = 2f)
        {
            if (!instance || instance.mode != Mode.Ending) return;
            instance.StopRoutine();
            instance.routine = instance.StartCoroutine(instance.AfterEndingRoutine(fadeOut));
        }

        /// <summary>Hub pause menu: pause the theme and any phone song (levels use AudioListener.pause instead).</summary>
        public static void PauseMusic(bool paused)
        {
            if (!instance || instance.menuPaused == paused) return;
            instance.menuPaused = paused;
            if (paused) instance.themeSource.Pause();
            else if (!instance.themeHeld) instance.themeSource.UnPause();
            var phone = MusicPlayer.Instance;
            if (phone) phone.PauseForMenu(paused);
        }

        /// <summary>Softer music on a level's results screen; the next scene brings it back to full.</summary>
        public static void DimForResults(bool on)
        {
            if (instance) instance.dimTarget = on ? instance.resultsDim : 1f;
        }

        /// <summary>Re-applies the Settings music volume (called when the slider moves).</summary>
        public static void ApplyVolume()
        {
            if (!instance) return;
            instance.lastMixerDb = float.NaN;
            instance.ApplyMixer();
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (!themeSource) return;
            if (AudioListener.pause || menuPaused) return; // Esc pause menu: theme and phone song are paused; fades wait.

            float dt = Time.unscaledDeltaTime;
            var phone = MusicPlayer.Instance;
            bool phoneWanted = mode == Mode.Normal && phone && phone.IsPlaying;
            phoneMix = Mathf.MoveTowards(phoneMix, phoneWanted ? 1f : 0f, dt / Mathf.Max(0.01f, crossfadeTime));
            dim = Mathf.MoveTowards(dim, dimTarget, dt * 2f);
            master = Mathf.MoveTowards(master, masterTarget, dt * masterSpeed);
            // Finale: once everything has faded out, stop the phone song so it can't come back by itself.
            if (mode == Mode.Silenced && master <= 0f && phone && phone.IsPlaying) phone.StopForLock();

            if (mode == Mode.Ending) duckTimer = 0f;
            if (duckTimer > 0f)
            {
                duckTimer -= dt;
                duck = Mathf.MoveTowards(duck, duckLevel, dt / 0.08f);
            }
            else duck = Mathf.MoveTowards(duck, 1f, dt * (1f - duckLevel) / Mathf.Max(0.05f, duckFade));

            ApplyMixer();
            // The ending plays the theme at full music volume (the Settings slider still applies on the mixer).
            float level = mode == Mode.Ending ? 1f : themeVolume * dim;
            themeSource.volume = level * (1f - phoneMix) * master * SourceGain;

            if (!themeStarted) return;
            // Pause the theme once a phone song has fully taken over, and resume it (same spot) as soon as it fades back.
            if (phoneMix >= 1f && !themeHeld)
            {
                themeSource.Pause();
                themeHeld = true;
            }
            else if (phoneMix < 1f && themeHeld)
            {
                themeSource.UnPause();
                themeHeld = false;
            }

            // Safety net: if the audio device changed and Unity stopped the source, start the theme again.
            if (!themeHeld && !resting && !themeSource.isPlaying && theme && theme.loadState == AudioDataLoadState.Loaded)
            {
                stalled += dt;
                if (stalled > 1f)
                {
                    themeSource.Play();
                    stalled = 0f;
                }
            }
            else stalled = 0f;
        }

        void StartTheme()
        {
            if (themeStarted || !themeSource) return;
            if (!theme)
            {
                Debug.LogWarning("[Music] No theme clip on the MusicManager prefab.");
                return;
            }
            themeSource.clip = theme;
            themeSource.Play();
            themeStarted = true;
        }

        // ---------- Finale / ending ----------

        void FadeTo(float target, float seconds)
        {
            masterTarget = target;
            masterSpeed = seconds > 0.001f ? Mathf.Abs(target - master) / seconds : 1000f;
            if (masterSpeed <= 0f) masterSpeed = 1000f;
        }

        void StopRoutine()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            resting = false;
        }

        /// <summary>Waits for a master fade to finish; the pause menu holds it.</summary>
        IEnumerator WaitForFade()
        {
            while (!Mathf.Approximately(master, masterTarget)) yield return null;
        }

        IEnumerator EndingRoutine(float fadeIn)
        {
            mode = Mode.Ending;
            // Something still audible (e.g. the ending was replayed from the hub): fade it out first.
            if (master > 0.01f)
            {
                FadeTo(0f, 0.5f);
                yield return WaitForFade();
            }
            var phone = MusicPlayer.Instance;
            if (phone) phone.StopForLock();
            phoneMix = 0f;
            RestartTheme();
            FadeTo(1f, fadeIn);
            routine = null;
        }

        IEnumerator AfterEndingRoutine(float fadeOut)
        {
            FadeTo(0f, fadeOut);
            yield return WaitForFade();
            mode = Mode.Normal;
            resting = true;
            themeSource.Stop();
            float rest = 0f;
            while (rest < afterEndingRest)
            {
                if (!AudioListener.pause && !menuPaused) rest += Time.unscaledDeltaTime;
                yield return null;
            }
            resting = false;
            routine = null;
            ReturnToTheme(true);
        }

        /// <summary>Back to normal music: the theme fades in (from the start when <paramref name="restart"/>).</summary>
        void ReturnToTheme(bool restart)
        {
            StopRoutine();
            mode = Mode.Normal;
            if (restart || !themeSource.isPlaying) RestartTheme();
            FadeTo(1f, themeReturnFade);
        }

        void RestartTheme()
        {
            if (!theme || !themeSource) return;
            themeSource.Stop();
            themeSource.clip = theme;
            themeSource.loop = true;
            themeSource.time = 0f;
            themeSource.Play();
            themeStarted = true;
            themeHeld = false;
            stalled = 0f;
        }

        void ResolveMixer()
        {
            // Fall back to the phone's mixer settings when the prefab has none.
            var phone = PhoneSystem.Instance;
            if (!musicGroup && phone)
            {
                musicGroup = phone.musicGroup;
                mixer = phone.mixer;
                if (!string.IsNullOrEmpty(phone.musicVolumeParameter)) volumeParameter = phone.musicVolumeParameter;
            }
            themeSource.outputAudioMixerGroup = musicGroup;
            ApplyVolume();
        }

        void ApplyMixer()
        {
            if (!UsesMixer) return;
            float db = Mathf.Log10(Mathf.Max(0.0001f, GameAudio.MusicLevel * duck)) * 20f;
            if (Mathf.Abs(db - lastMixerDb) < 0.01f) return;
            if (mixer.SetFloat(volumeParameter, db)) lastMixerDb = db;
        }
    }
}
