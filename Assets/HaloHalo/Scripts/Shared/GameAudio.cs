using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public enum Sfx
    {
        Pickup,
        Bonk,
        CountdownBeep,
        Go,
        Checkpoint,
        Boost,
        Hop,
        Click,
        Hover,
        Locked,
        ConfettiPop,
        Fanfare,
        Lose,
        Whoosh,
        Star,
        Warning,
        FootGrass,
        FootDirt,
        FootWood,
        FootStone,
        Jump,
        Land,
        Teleport,
        Firework,
        EngineRev
    }

    public class GameAudio : MonoBehaviour
    {
        const int SampleRate = 44100;
        const int Voices = 12;
        const string MusicKey = "HHR_MusicVolume";
        const string SfxKey = "HHR_SfxVolume";

        static float musicLevel = -1f;
        static float sfxLevel = -1f;

        static GameAudio instance;

        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        AudioSource[] voices;
        int nextVoice;
        System.Random noise = new System.Random(7);

        public static GameAudio Instance
        {
            get
            {
                if (!instance)
                {
                    var go = new GameObject("GameAudio");
                    instance = go.AddComponent<GameAudio>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
                voices[i].ignoreListenerPause = true;
            }
        }

        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            Instance.PlayInternal(sfx, volume, pitch);
        }

        /// <summary>Settings "Music" slider (0-1), saved in PlayerPrefs. MusicManager applies it to the mixer's
        /// Music group, so the theme and the phone songs follow the same volume.</summary>
        public static float MusicLevel
        {
            get
            {
                if (musicLevel < 0f) musicLevel = PlayerPrefs.GetFloat(MusicKey, 1f);
                return musicLevel;
            }
            set
            {
                musicLevel = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, musicLevel);
                PlayerPrefs.Save();
                MusicManager.ApplyVolume();
            }
        }

        public static float SfxLevel
        {
            get
            {
                if (sfxLevel < 0f) sfxLevel = PlayerPrefs.GetFloat(SfxKey, 1f);
                return sfxLevel;
            }
            set
            {
                sfxLevel = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxKey, sfxLevel);
                PlayerPrefs.Save();
            }
        }

        void PlayInternal(Sfx sfx, float volume, float pitch)
        {
            var clip = Resolve(sfx);
            if (!clip) return;
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume * SfxLevel);
        }

        AudioClip Resolve(Sfx sfx)
        {
            var assets = GameAssets.Instance;
            if (assets)
            {
                if (sfx == Sfx.CountdownBeep && assets.countdownClip) return assets.countdownClip;
                if (sfx == Sfx.Go && assets.goClip) return assets.goClip;
            }
            if (!clips.TryGetValue(sfx, out var clip))
            {
                clip = Synthesize(sfx);
                clips[sfx] = clip;
            }
            return clip;
        }

        AudioClip Synthesize(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Pickup: return Build("pickup", 0.42f, Arpeggio(new[] { 784f, 988f, 1319f, 1568f }, 0.07f, 0.45f));
                case Sfx.Bonk: return Build("bonk", 0.45f, t => Bonk(t));
                case Sfx.CountdownBeep: return Build("beep", 0.25f, t => Tone(t, 660f, 0.25f, Wave.Square) * 0.35f);
                case Sfx.Go: return Build("go", 0.6f, t => (Tone(t, 1320f, 0.6f, Wave.Square) * 0.25f + Tone(t, 990f, 0.6f, Wave.Triangle) * 0.35f));
                case Sfx.Checkpoint: return Build("checkpoint", 0.4f, Arpeggio(new[] { 1047f, 1568f }, 0.1f, 0.5f));
                case Sfx.Boost: return Build("boost", 0.7f, t => Whoosh(t, 0.7f, 300f, 1400f) * 0.7f);
                case Sfx.Hop: return Build("hop", 0.16f, t => Tone(t, Mathf.Lerp(380f, 760f, t / 0.16f), 0.16f, Wave.Sine) * 0.5f);
                case Sfx.Click: return Build("click", 0.12f, t => Tone(t, Mathf.Lerp(900f, 1300f, t / 0.12f), 0.12f, Wave.Triangle) * 0.5f);
                case Sfx.Hover: return Build("hover", 0.06f, t => Tone(t, 1500f, 0.06f, Wave.Sine) * 0.25f);
                case Sfx.Locked: return Build("locked", 0.3f, t => Tone(t, Mathf.Lerp(240f, 160f, t / 0.3f), 0.3f, Wave.Square) * 0.25f);
                case Sfx.ConfettiPop: return Build("pop", 0.5f, t => Pop(t));
                case Sfx.Fanfare: return Build("fanfare", 1.6f, Fanfare());
                case Sfx.Lose: return Build("lose", 1.1f, Arpeggio(new[] { 523f, 466f, 415f, 349f }, 0.22f, 0.5f));
                case Sfx.Whoosh: return Build("whoosh", 0.35f, t => Whoosh(t, 0.35f, 600f, 1800f) * 0.4f);
                case Sfx.Star: return Build("star", 0.5f, Arpeggio(new[] { 1319f, 1760f, 2093f }, 0.06f, 0.45f));
                case Sfx.FootGrass: return Build("foot_grass", 0.11f, t => Rustle(t, 0.11f, 0.35f, 0.55f));
                case Sfx.FootDirt: return Build("foot_dirt", 0.09f, t => Rustle(t, 0.09f, 0.6f, 0.75f));
                case Sfx.FootWood: return Build("foot_wood", 0.12f, t => (Tone(t, Mathf.Lerp(220f, 150f, t / 0.12f), 0.12f, Wave.Sine) * 0.7f + Rustle(t, 0.04f, 0.9f, 0.25f)));
                case Sfx.FootStone: return Build("foot_stone", 0.07f, t => (Tone(t, 1250f, 0.05f, Wave.Triangle) * 0.25f + Rustle(t, 0.07f, 1f, 0.5f)));
                case Sfx.Jump: return Build("jump", 0.22f, t => Tone(t, Mathf.Lerp(300f, 640f, t / 0.22f), 0.22f, Wave.Triangle) * 0.45f);
                case Sfx.Land: return Build("land", 0.2f, t => (Tone(t, Mathf.Lerp(130f, 70f, t / 0.2f), 0.2f, Wave.Sine) * 0.8f + Rustle(t, 0.08f, 0.5f, 0.5f)));
                case Sfx.Teleport: return Build("teleport", 1.1f, t => Whoosh(t, 1.1f, 200f, 2400f) * 0.45f + Arpeggio(new[] { 784f, 1047f, 1319f, 1568f, 2093f }, 0.12f, 0.3f)(t));
                case Sfx.Firework: return Build("firework", 1.2f, t => Firework(t));
                case Sfx.EngineRev: return Build("engine_rev", 1.1f, EngineRev(1.1f));
                case Sfx.Warning: return Build("warning", 0.3f, t => Tone(t, 880f, 0.3f, Wave.Square) * 0.2f * (Mathf.Repeat(t, 0.15f) < 0.08f ? 1f : 0f));
            }
            return null;
        }

        enum Wave { Sine, Square, Triangle }

        delegate float Signal(float t);

        AudioClip Build(string name, float duration, Signal signal)
        {
            int length = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Clamp(signal(t), -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_" + name, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Envelope(float t, float duration)
        {
            float attack = Mathf.Clamp01(t / 0.008f);
            float release = Mathf.Clamp01((duration - t) / (duration * 0.6f));
            return attack * release * release;
        }

        static float Osc(float phase, Wave wave)
        {
            switch (wave)
            {
                case Wave.Square: return Mathf.Sin(phase) >= 0f ? 1f : -1f;
                case Wave.Triangle: return Mathf.PingPong(phase / Mathf.PI, 2f) - 1f;
                default: return Mathf.Sin(phase);
            }
        }

        static float Tone(float t, float frequency, float duration, Wave wave)
        {
            return Osc(2f * Mathf.PI * frequency * t, wave) * Envelope(t, duration);
        }

        static Signal Arpeggio(float[] notes, float step, float volume)
        {
            return t =>
            {
                float sum = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float local = t - i * step;
                    if (local < 0f) continue;
                    float duration = step * 2.6f;
                    if (local > duration) continue;
                    sum += Tone(local, notes[i], duration, Wave.Triangle) * volume;
                    sum += Tone(local, notes[i] * 2f, duration, Wave.Sine) * volume * 0.25f;
                }
                return sum;
            };
        }

        static Signal Fanfare()
        {
            float[] notes = { 523f, 659f, 784f, 1047f, 784f, 1047f };
            float[] starts = { 0f, 0.14f, 0.28f, 0.42f, 0.7f, 0.86f };
            float[] lengths = { 0.16f, 0.16f, 0.16f, 0.3f, 0.16f, 0.7f };
            return t =>
            {
                float sum = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float local = t - starts[i];
                    if (local < 0f || local > lengths[i]) continue;
                    sum += Tone(local, notes[i], lengths[i], Wave.Square) * 0.16f;
                    sum += Tone(local, notes[i] * 0.5f, lengths[i], Wave.Triangle) * 0.25f;
                }
                return sum;
            };
        }

        float Bonk(float t)
        {
            float duration = 0.45f;
            float frequency = Mathf.Lerp(320f, 120f, Mathf.Sqrt(t / duration));
            float wobble = 1f + 0.08f * Mathf.Sin(t * 70f);
            float body = Mathf.Sin(2f * Mathf.PI * frequency * wobble * t) * Envelope(t, duration);
            float knock = t < 0.02f ? ((float)noise.NextDouble() * 2f - 1f) * (1f - t / 0.02f) * 0.5f : 0f;
            return body * 0.8f + knock;
        }

        float Pop(float t)
        {
            float burst = t < 0.06f ? ((float)noise.NextDouble() * 2f - 1f) * (1f - t / 0.06f) : 0f;
            float sparkle = 0f;
            for (int i = 0; i < 4; i++)
            {
                float local = t - 0.05f - i * 0.07f;
                if (local > 0f && local < 0.2f) sparkle += Tone(local, 1800f + i * 420f, 0.2f, Wave.Sine) * 0.18f;
            }
            return burst * 0.7f + sparkle;
        }

        float lowpass;

        float Rustle(float t, float duration, float brightness, float volume)
        {
            float n = (float)noise.NextDouble() * 2f - 1f;
            lowpass = Mathf.Lerp(lowpass, n, brightness);
            return lowpass * volume * Envelope(t, duration);
        }

        float Firework(float t)
        {
            float boom = t < 0.25f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 60f, t / 0.25f) * t) * (1f - t / 0.25f) * 0.7f : 0f;
            float crackle = t > 0.25f && noise.NextDouble() < 0.02 * (1.2f - t) ? ((float)noise.NextDouble() * 2f - 1f) : 0f;
            float sparkle = 0f;
            for (int i = 0; i < 5; i++)
            {
                float local = t - 0.3f - i * 0.11f;
                if (local > 0f && local < 0.25f) sparkle += Tone(local, 2200f + i * 330f, 0.25f, Wave.Sine) * 0.12f;
            }
            return boom + crackle * 0.6f + sparkle;
        }

        Signal EngineRev(float duration)
        {
            float phase = 0f;
            return t =>
            {
                float x = t / duration;
                float frequency = x < 0.55f ? Mathf.Lerp(55f, 210f, Mathf.SmoothStep(0f, 1f, x / 0.55f)) : Mathf.Lerp(210f, 140f, (x - 0.55f) / 0.45f);
                phase += 2f * Mathf.PI * frequency / SampleRate;
                float saw = 0f;
                for (int h = 1; h <= 6; h++) saw += Mathf.Sin(phase * h) / h;
                float throb = 0.75f + 0.25f * Mathf.Sin(phase * 0.5f);
                float grit = ((float)noise.NextDouble() * 2f - 1f) * 0.12f;
                float envelope = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((duration - t) / 0.3f);
                return (saw * 0.35f * throb + grit) * envelope;
            };
        }

        float Whoosh(float t, float duration, float from, float to)
        {
            float n = (float)noise.NextDouble() * 2f - 1f;
            float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(from, to, t / duration) * t) * 0.3f;
            return (n * 0.5f + sweep) * Envelope(t, duration);
        }
    }
}

