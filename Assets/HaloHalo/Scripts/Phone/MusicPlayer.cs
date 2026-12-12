using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace HaloHaloRush
{
    /// <summary>
    /// The phone's music player, "paired" to the kart like a Bluetooth car radio.
    /// Singleton on the PhoneSystem prefab, so songs keep playing through every level, restart,
    /// the hub and the main menu. The theme (MusicManager) plays until the player picks a song here;
    /// MusicManager then crossfades theme -> song (1 s), and back to the theme when the player pauses the
    /// phone music or the playlist ends (repeat off). The music pauses with the Esc pause menu
    /// (AudioListener.pause); ducking under message dings and the Settings volume are applied by MusicManager
    /// on the mixer's Music group. Phone volume, shuffle and repeat are saved with PlayerPrefs.
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public class MusicPlayer : MonoBehaviour
    {
        public enum RepeatMode
        {
            Off,
            All,
            One
        }

        const string VolumeKey = "HHR_PhoneMusicVolume";
        const string ShuffleKey = "HHR_PhoneMusicShuffle";
        const string RepeatKey = "HHR_PhoneMusicRepeat";

        [Tooltip("Songs to play. Add SongData assets to this Playlist in the Inspector.")]
        public Playlist playlist;
        [Tooltip("Start the playlist automatically the first time a level starts. Off: the theme plays until the player picks a song.")]
        public bool autoPlayInLevels = false;
        [Range(0f, 1f)] public float defaultVolume = 0.8f;

        /// <summary>Raised whenever a new song starts (used for the "Now Playing" banner).</summary>
        public static event Action<SongData> SongStarted;

        /// <summary>Raised on play/pause, shuffle, repeat or volume changes.</summary>
        public static event Action StateChanged;

        static MusicPlayer instance;

        AudioSource source;
        readonly List<SongData> songs = new List<SongData>();
        readonly List<int> order = new List<int>();
        int current = -1;
        int orderPosition;
        bool wantPlaying;
        bool startedOnce;
        int playFrame;
        bool heard;
        int failedInARow;
        float volume;
        bool shuffle;
        RepeatMode repeat;
        bool menuPaused;

        public static MusicPlayer Instance => instance;

        public IReadOnlyList<SongData> Songs => songs;
        public int CurrentIndex => current;
        public SongData Current => current >= 0 && current < songs.Count ? songs[current] : null;

        /// <summary>True when the player wants music (not paused by the user). Esc pause does not change this.</summary>
        public bool IsPlaying => wantPlaying && Current;

        public float Position => source && source.clip ? source.time : 0f;
        public float Length => source && source.clip ? source.clip.length : 0f;

        public float Volume
        {
            get => volume;
            set
            {
                volume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(VolumeKey, volume);
                StateChanged?.Invoke();
            }
        }

        public bool Shuffle
        {
            get => shuffle;
            set
            {
                shuffle = value;
                PlayerPrefs.SetInt(ShuffleKey, shuffle ? 1 : 0);
                PlayerPrefs.Save();
                BuildOrder(current);
                StateChanged?.Invoke();
            }
        }

        public RepeatMode Repeat
        {
            get => repeat;
            set
            {
                repeat = value;
                PlayerPrefs.SetInt(RepeatKey, (int)repeat);
                PlayerPrefs.Save();
                StateChanged?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            SongStarted = null;
            StateChanged = null;
            instance = null;
        }

        void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(this);
                return;
            }
            instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.ignoreListenerPause = false;
            source.volume = 0f;
            volume = PlayerPrefs.GetFloat(VolumeKey, defaultVolume);
            shuffle = PlayerPrefs.GetInt(ShuffleKey, 0) == 1;
            repeat = (RepeatMode)Mathf.Clamp(PlayerPrefs.GetInt(RepeatKey, (int)RepeatMode.All), 0, 2);
            LoadPlaylist();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
        }

        /// <summary>Reads the playlist again (call after editing it at runtime).</summary>
        public void LoadPlaylist()
        {
            var playing = Current;
            songs.Clear();
            if (playlist) songs.AddRange(playlist.Playable());
            current = playing ? songs.IndexOf(playing) : -1;
            BuildOrder(current);
        }

        /// <summary>Sends the songs into the mixer's Music group (same group and volume as the theme).</summary>
        public void SetOutput(AudioMixerGroup group)
        {
            source.outputAudioMixerGroup = group;
        }

        /// <summary>First level of the session: start the playlist if auto-play is on.</summary>
        public void OnLevelStarted()
        {
            if (startedOnce) return;
            startedOnce = true;
            if (autoPlayInLevels && songs.Count > 0 && !Current) PlayIndex(order.Count > 0 ? order[0] : 0);
        }

        // ---------- Controls ----------

        public void PlayIndex(int index)
        {
            if (MusicManager.Locked) return; // Level 5 finale / ending: Halo Halo Song can't be replaced
            if (index < 0 || index >= songs.Count) return;
            current = index;
            int position = order.IndexOf(index);
            if (position >= 0) orderPosition = position;
            var song = songs[index];
            // Assigning the clip rewinds it; Play() also restarts the same song (repeat one).
            source.clip = song.clip;
            source.Play();
            playFrame = Time.frameCount;
            heard = false;
            wantPlaying = true;
            startedOnce = true;
            SongStarted?.Invoke(song);
            StateChanged?.Invoke();
        }

        /// <summary>K key / play-pause buttons.</summary>
        public void TogglePlay()
        {
            if (MusicManager.Locked) return;
            if (!Current)
            {
                if (songs.Count > 0) PlayIndex(order.Count > 0 ? order[0] : 0);
                return;
            }
            if (wantPlaying)
            {
                // The source keeps playing while MusicManager fades it out under the theme; Update pauses it after.
                wantPlaying = false;
            }
            else
            {
                if (!source.isPlaying)
                {
                    source.UnPause();
                    if (!source.isPlaying)
                    {
                        source.Play();
                        heard = false;
                    }
                }
                playFrame = Time.frameCount;
                wantPlaying = true;
            }
            StateChanged?.Invoke();
        }

        /// <summary>N key / next button.</summary>
        public void Next()
        {
            if (songs.Count == 0 || MusicManager.Locked) return;
            PlayIndex(Step(1));
        }

        /// <summary>B key / previous button: restarts the song if it has played more than 3 seconds.</summary>
        public void Previous()
        {
            if (songs.Count == 0 || MusicManager.Locked) return;
            if (Current && source.time > 3f)
            {
                source.time = 0f;
                if (!wantPlaying) TogglePlay();
                StateChanged?.Invoke();
                return;
            }
            PlayIndex(Step(-1));
        }

        public void Seek(float normalized)
        {
            if (!source.clip || source.clip.loadState != AudioDataLoadState.Loaded) return;
            source.time = Mathf.Clamp(normalized, 0f, 0.999f) * source.clip.length;
            StateChanged?.Invoke();
        }

        public void CycleRepeat()
        {
            Repeat = (RepeatMode)(((int)repeat + 1) % 3);
        }

        /// <summary>Finale / ending: stop the phone song for good (the player can start it again once the lock is over).</summary>
        public void StopForLock()
        {
            if (!wantPlaying && !source.isPlaying) return;
            wantPlaying = false;
            source.Stop();
            StateChanged?.Invoke();
        }

        /// <summary>Hub pause menu: hold the song where it is.</summary>
        public void PauseForMenu(bool paused)
        {
            menuPaused = paused;
            if (paused) source.Pause();
            else if (wantPlaying) source.UnPause();
        }

        /// <summary>Lowers the music for about a second (message ding). Kept for old callers; MusicManager does the ducking.</summary>
        public void Duck()
        {
            MusicManager.Duck();
        }

        int Step(int direction)
        {
            if (order.Count != songs.Count) BuildOrder(current);
            if (order.Count == 0) return 0;
            int position = order.IndexOf(current);
            if (position < 0) position = 0;
            position += direction;
            if (position >= order.Count)
            {
                if (shuffle) BuildOrder(-1);
                position = 0;
            }
            if (position < 0) position = order.Count - 1;
            orderPosition = position;
            return order[position];
        }

        void BuildOrder(int first)
        {
            order.Clear();
            for (int i = 0; i < songs.Count; i++) order.Add(i);
            if (shuffle)
            {
                for (int i = order.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    int swap = order[i];
                    order[i] = order[j];
                    order[j] = swap;
                }
                if (first >= 0)
                {
                    order.Remove(first);
                    order.Insert(0, first);
                }
            }
            orderPosition = Mathf.Max(0, order.IndexOf(current));
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (AudioListener.pause || menuPaused) return; // Esc pause menu: the song is paused with everything else.

            // Song end. Clips load in the background, so "not playing" only counts after the song was heard playing.
            if (wantPlaying && source.clip)
            {
                var state = source.clip.loadState;
                if (source.isPlaying)
                {
                    heard = true;
                    failedInARow = 0;
                }
                else if ((heard || state == AudioDataLoadState.Failed) && Time.frameCount - playFrame > 2)
                {
                    if (state == AudioDataLoadState.Failed) failedInARow++;
                    if (failedInARow > songs.Count)
                    {
                        wantPlaying = false;
                        StateChanged?.Invoke();
                    }
                    else SongFinished();
                }
            }

            // Paused by the player: let the 1 s crossfade back to the theme finish, then pause the source.
            if (!wantPlaying && source.isPlaying && MusicManager.PhoneSilent) source.Pause();

            // Phone volume x crossfade (the Settings music volume and ducking are on the mixer's Music group).
            source.volume = volume * MusicManager.PhoneGain;
        }

        void SongFinished()
        {
            if (repeat == RepeatMode.One)
            {
                PlayIndex(current);
                return;
            }
            int position = order.IndexOf(current);
            if (repeat == RepeatMode.Off && position >= order.Count - 1)
            {
                wantPlaying = false;
                source.Stop();
                StateChanged?.Invoke();
                return;
            }
            Next();
        }
    }
}
