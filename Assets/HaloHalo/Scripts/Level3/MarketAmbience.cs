using UnityEngine;

namespace HaloHaloRush
{
    public class MarketAmbience : MonoBehaviour
    {
        const int SampleRate = 44100;

        public float rainVolume = 0.3f;
        public float roofVolume = 0.18f;
        public float crowdVolume = 0.22f;
        public float engineVolume = 0.12f;
        public float bellVolume = 0.2f;

        AudioSource oneShots;
        AudioClip[] bells;
        float nextBell;
        System.Random random = new System.Random(31);

        void Start()
        {
            Loop(MakeRain(), rainVolume);
            Loop(MakeRoofTaps(), roofVolume);
            Loop(MakeCrowd(), crowdVolume);
            Loop(MakeEngines(), engineVolume);
            oneShots = gameObject.AddComponent<AudioSource>();
            bells = new[] { MakeBell(1800f), MakeBell(2300f) };
            nextBell = Time.time + 4f;
        }

        void Loop(AudioClip clip, float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = 0f;
            source.Play();
        }

        void Update()
        {
            if (Time.time < nextBell) return;
            nextBell = Time.time + Random.Range(6f, 14f);
            oneShots.panStereo = Random.Range(-0.7f, 0.7f);
            oneShots.PlayOneShot(bells[Random.Range(0, bells.Length)], bellVolume);
        }

        float Noise() => (float)random.NextDouble() * 2f - 1f;

        AudioClip Make(string name, float[] data)
        {
            float max = 0.0001f;
            foreach (var v in data) max = Mathf.Max(max, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= 0.8f / max;
            int fade = SampleRate / 3;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] = data[i] * k + data[data.Length - fade + i] * (1f - k);
            }
            var clip = AudioClip.Create(name, data.Length - fade, 1, SampleRate, false);
            var trimmed = new float[data.Length - fade];
            System.Array.Copy(data, trimmed, trimmed.Length);
            clip.SetData(trimmed, 0);
            return clip;
        }

        AudioClip MakeRain()
        {
            var data = new float[SampleRate * 8];
            float hp = 0f;
            float last = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float n = Noise();
                hp = 0.92f * (hp + n - last);
                last = n;
                float t = i / (float)SampleRate;
                data[i] = hp * (0.8f + 0.2f * Mathf.Sin(t * 0.9f));
            }
            return Make("Rain", data);
        }

        AudioClip MakeRoofTaps()
        {
            var data = new float[SampleRate * 6];
            for (int tap = 0; tap < 900; tap++)
            {
                int at = random.Next(data.Length - 2000);
                float freq = 1800f + (float)random.NextDouble() * 2600f;
                float amp = 0.2f + (float)random.NextDouble() * 0.8f;
                for (int i = 0; i < 900; i++)
                {
                    float t = i / (float)SampleRate;
                    data[at + i] += Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 90f) * amp;
                }
            }
            return Make("RoofTaps", data);
        }

        AudioClip MakeCrowd()
        {
            var data = new float[SampleRate * 10];
            float a = 0f;
            float b = 0f;
            for (int voice = 0; voice < 9; voice++)
            {
                float pitch = 140f + (float)random.NextDouble() * 160f;
                float rate = 3f + (float)random.NextDouble() * 3f;
                float phase = 0f;
                float offset = (float)random.NextDouble() * 10f;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)SampleRate;
                    float syll = Mathf.Max(0f, Mathf.Sin((t + offset) * rate * Mathf.PI * 2f)) * Mathf.Max(0f, Mathf.Sin((t + offset) * 0.37f * Mathf.PI * 2f));
                    float f = pitch * (1f + 0.15f * Mathf.Sin((t + offset) * 2.1f));
                    phase += f / SampleRate;
                    float s = Mathf.Sin(phase * 2f * Mathf.PI) * 0.6f + Mathf.Sin(phase * 4f * Mathf.PI) * 0.3f + Mathf.Sin(phase * 6f * Mathf.PI) * 0.15f;
                    data[i] += s * syll * 0.12f;
                }
            }
            for (int i = 0; i < data.Length; i++)
            {
                a += (data[i] - a) * 0.25f;
                b += (Noise() - b) * 0.05f;
                data[i] = a + b * 0.15f;
            }
            return Make("Crowd", data);
        }

        AudioClip MakeEngines()
        {
            var data = new float[SampleRate * 9];
            float swell = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 11f)), 6f);
                float pulse2 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 14.5f + 1f)), 6f);
                swell = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / 9f);
                data[i] = (pulse * swell + pulse2 * (1f - swell)) * (0.6f + Noise() * 0.4f);
            }
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                lp += (data[i] - lp) * 0.08f;
                data[i] = lp;
            }
            return Make("Tricycles", data);
        }

        AudioClip MakeBell(float freq)
        {
            int length = SampleRate;
            var data = new float[length];
            for (int ring = 0; ring < 2; ring++)
            {
                int start = ring * SampleRate / 6;
                for (int i = 0; start + i < length; i++)
                {
                    float t = i / (float)SampleRate;
                    data[start + i] += (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * t)) * Mathf.Exp(-t * 7f) * 0.5f;
                }
            }
            var clip = AudioClip.Create("Bell", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
