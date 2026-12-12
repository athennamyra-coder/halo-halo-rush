using UnityEngine;

namespace HaloHaloRush
{
    public class BeachAmbience : MonoBehaviour
    {
        const int SampleRate = 44100;

        public float waveVolume = 0.34f;
        public float windVolume = 0.16f;
        public float gullVolume = 0.22f;
        public float musicTempo = 104f;

        AudioSource waves;
        AudioSource wind;
        AudioSource oneShots;
        AudioClip[] gulls;
        AudioClip music;
        float nextGull;
        System.Random random = new System.Random(23);

        public AudioClip Music
        {
            get
            {
                if (!music) music = MakeMusic();
                return music;
            }
        }

        void Start()
        {
            waves = Loop(MakeWaves(), waveVolume);
            wind = Loop(MakeWind(), windVolume);
            oneShots = gameObject.AddComponent<AudioSource>();
            oneShots.spatialBlend = 0f;
            gulls = new[] { MakeGull(2100f, 1300f, 3), MakeGull(2500f, 1500f, 2), MakeGull(1800f, 1100f, 4) };
            nextGull = Time.time + 2f;
        }

        AudioSource Loop(AudioClip clip, float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = 0f;
            source.Play();
            return source;
        }

        void Update()
        {
            if (Time.time < nextGull || gulls == null) return;
            nextGull = Time.time + Random.Range(3f, 8f);
            oneShots.panStereo = Random.Range(-0.8f, 0.8f);
            oneShots.pitch = Random.Range(0.92f, 1.1f);
            oneShots.PlayOneShot(gulls[Random.Range(0, gulls.Length)], gullVolume * Random.Range(0.6f, 1f));
        }

        float Noise() => (float)random.NextDouble() * 2f - 1f;

        AudioClip MakeWaves()
        {
            int length = SampleRate * 12;
            var data = new float[length];
            float low = 0f;
            float mid = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float n = Noise();
                low += (n - low) * 0.02f;
                mid += (n - mid) * 0.12f;
                float swellA = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / 6f), 2.2f);
                float swellB = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / 4f + 1.7f), 3f);
                data[i] = low * (0.5f + swellA * 1.6f) + (mid - low) * swellB * 0.7f;
            }
            Crossfade(data, SampleRate / 2);
            Normalize(data, 0.8f);
            var clip = AudioClip.Create("BeachWaves", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip MakeWind()
        {
            int length = SampleRate * 10;
            var data = new float[length];
            float a = 0f;
            float b = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float n = Noise();
                a += (n - a) * 0.05f;
                b += (a - b) * 0.05f;
                float gust = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI / 5f) * Mathf.Sin(t * 2f * Mathf.PI / 2.3f + 0.4f);
                float rustle = (a - b) * (0.4f + 0.6f * Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI / 1.7f)));
                data[i] = b * gust * 1.4f + rustle * 0.6f;
            }
            Crossfade(data, SampleRate / 2);
            Normalize(data, 0.7f);
            var clip = AudioClip.Create("PalmWind", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip MakeGull(float high, float low, int calls)
        {
            float callLength = 0.32f;
            float gap = 0.12f;
            int length = Mathf.CeilToInt(SampleRate * (calls * (callLength + gap)));
            var data = new float[length];
            float phase = 0f;
            for (int c = 0; c < calls; c++)
            {
                int start = Mathf.FloorToInt(SampleRate * c * (callLength + gap));
                int count = Mathf.FloorToInt(SampleRate * callLength * (c == calls - 1 ? 1.4f : 1f));
                for (int i = 0; i < count && start + i < length; i++)
                {
                    float k = i / (float)count;
                    float freq = Mathf.Lerp(high, low, Mathf.Pow(k, 0.7f)) * (1f + 0.04f * Mathf.Sin(k * 60f));
                    phase += freq / SampleRate;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.3f)) * (1f - k * 0.4f);
                    float tone = Mathf.Sin(phase * 2f * Mathf.PI) + 0.35f * Mathf.Sin(phase * 4f * Mathf.PI) + 0.15f * Noise();
                    data[start + i] += tone * env * 0.4f;
                }
            }
            Normalize(data, 0.7f);
            var clip = AudioClip.Create("Seagull", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        void Pluck(float[] data, int start, float frequency, float volume, float decay)
        {
            int period = Mathf.Max(2, Mathf.RoundToInt(SampleRate / frequency));
            var buffer = new float[period];
            for (int i = 0; i < period; i++) buffer[i] = Noise() * 0.5f + (i < period / 2 ? 0.3f : -0.3f);
            int length = Mathf.Min(data.Length - start, Mathf.FloorToInt(SampleRate * 1.2f));
            int index = 0;
            for (int i = 0; i < length; i++)
            {
                int next = (index + 1) % period;
                float value = buffer[index];
                buffer[index] = (value + buffer[next]) * 0.5f * decay;
                index = next;
                float env = Mathf.Min(1f, i / 60f);
                data[(start + i) % data.Length] += value * volume * env;
            }
        }

        void Tone(float[] data, int start, float frequency, float seconds, float volume)
        {
            int length = Mathf.FloorToInt(SampleRate * seconds);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Min(1f, i / 200f) * Mathf.Exp(-t * 3.2f);
                float s = Mathf.Sin(2f * Mathf.PI * frequency * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * frequency * t);
                data[(start + i) % data.Length] += s * env * volume;
            }
        }

        void Marimba(float[] data, int start, float frequency, float volume)
        {
            int length = Mathf.FloorToInt(SampleRate * 0.6f);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Min(1f, i / 40f) * Mathf.Exp(-t * 7f);
                float s = Mathf.Sin(2f * Mathf.PI * frequency * t) + 0.18f * Mathf.Sin(2f * Mathf.PI * frequency * 3.9f * t) * Mathf.Exp(-t * 20f);
                data[(start + i) % data.Length] += s * env * volume;
            }
        }

        AudioClip MakeMusic()
        {
            float beat = 60f / musicTempo;
            int bars = 8;
            int length = Mathf.FloorToInt(SampleRate * beat * 4f * bars);
            var data = new float[length];
            int[][] chords =
            {
                new[] { 60, 64, 67, 72 },
                new[] { 55, 59, 62, 67 },
                new[] { 57, 60, 64, 69 },
                new[] { 53, 57, 60, 65 }
            };
            int[] roots = { 36, 43, 45, 41 };
            float[] strum = { 0f, 1f, 1.5f, 2.5f, 3f, 3.5f };
            bool[] down = { true, true, false, false, true, false };
            int[] melody = { 76, 74, 72, 74, 76, 79, 76, 74, 72, 71, 72, 74, 72, 69, 67, 69, 72, 72, 74, 76, 77, 76, 74, 72, 69, 72, 74, 72, 77, 76, 74, 72 };
            for (int bar = 0; bar < bars; bar++)
            {
                int c = bar % 4;
                float barStart = bar * 4f * beat;
                for (int s = 0; s < strum.Length; s++)
                {
                    int at = Mathf.FloorToInt(SampleRate * (barStart + strum[s] * beat));
                    var notes = chords[c];
                    for (int n = 0; n < notes.Length; n++)
                    {
                        int order = down[s] ? n : notes.Length - 1 - n;
                        Pluck(data, at + order * 260, Midi(notes[n]), down[s] ? 0.16f : 0.11f, 0.996f);
                    }
                }
                Tone(data, Mathf.FloorToInt(SampleRate * barStart), Midi(roots[c]), beat * 1.6f, 0.32f);
                Tone(data, Mathf.FloorToInt(SampleRate * (barStart + 2f * beat)), Midi(roots[c] + 7), beat * 1.6f, 0.24f);
                for (int e = 0; e < 8; e++)
                {
                    int at = Mathf.FloorToInt(SampleRate * (barStart + e * beat * 0.5f));
                    int shaker = Mathf.FloorToInt(SampleRate * 0.05f);
                    float accent = e % 2 == 1 ? 0.09f : 0.05f;
                    for (int i = 0; i < shaker; i++) data[(at + i) % length] += Noise() * accent * (1f - i / (float)shaker);
                }
                if (bar >= 4)
                {
                    for (int q = 0; q < 4; q++)
                    {
                        int note = melody[((bar - 4) * 4 + q) % melody.Length];
                        Marimba(data, Mathf.FloorToInt(SampleRate * (barStart + q * beat)), Midi(note), 0.2f);
                        if (q % 2 == 1) Marimba(data, Mathf.FloorToInt(SampleRate * (barStart + (q + 0.5f) * beat)), Midi(note - 3), 0.12f);
                    }
                }
            }
            Normalize(data, 0.75f);
            var clip = AudioClip.Create("BeachUkuleleLoop", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Crossfade(float[] data, int fade)
        {
            int length = data.Length;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] = data[i] * k + data[length - fade + i] * (1f - k);
            }
        }

        static void Normalize(float[] data, float peak)
        {
            float max = 0.0001f;
            foreach (var v in data) max = Mathf.Max(max, Mathf.Abs(v));
            float scale = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= scale;
        }
    }
}
