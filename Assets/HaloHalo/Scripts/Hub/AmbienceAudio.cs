using UnityEngine;

namespace HaloHaloRush
{
    public class AmbienceAudio : MonoBehaviour
    {
        public float breezeVolume = 0.22f;
        public float birdVolume = 0.25f;
        public float chickenVolume = 0.18f;

        const int SampleRate = 44100;
        AudioSource breeze;
        AudioSource oneShots;
        AudioClip[] birds;
        AudioClip[] clucks;
        float nextBird;
        float nextCluck;
        System.Random random = new System.Random(11);

        void Start()
        {
            breeze = gameObject.AddComponent<AudioSource>();
            breeze.clip = MakeBreeze();
            breeze.loop = true;
            breeze.volume = breezeVolume;
            breeze.Play();
            oneShots = gameObject.AddComponent<AudioSource>();
            oneShots.spatialBlend = 0f;
            birds = new[] { MakeBird(2600f, 4200f, 3), MakeBird(3200f, 2400f, 2), MakeBird(2000f, 3600f, 5) };
            clucks = new[] { MakeCluck(420f, 4), MakeCluck(520f, 3), MakeCrow() };
            nextBird = Time.time + 1f;
            nextCluck = Time.time + 4f;
        }

        void Update()
        {
            if (Time.time > nextBird)
            {
                nextBird = Time.time + Random.Range(1.6f, 5f);
                oneShots.panStereo = Random.Range(-0.8f, 0.8f);
                oneShots.PlayOneShot(birds[Random.Range(0, birds.Length)], birdVolume * Random.Range(0.6f, 1f));
            }
            if (Time.time > nextCluck)
            {
                nextCluck = Time.time + Random.Range(5f, 12f);
                oneShots.PlayOneShot(clucks[Random.Range(0, clucks.Length)], chickenVolume * Random.Range(0.5f, 1f));
            }
        }

        float Noise() => (float)random.NextDouble() * 2f - 1f;

        AudioClip MakeBreeze()
        {
            int length = SampleRate * 8;
            var data = new float[length];
            float low = 0f;
            float lower = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                low = Mathf.Lerp(low, Noise(), 0.05f);
                lower = Mathf.Lerp(lower, low, 0.1f);
                float swell = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2f / 8f) * Mathf.Sin(t * 0.9f + 1f);
                data[i] = lower * swell * 2.2f;
            }
            int fade = SampleRate / 2;
            for (int i = 0; i < fade; i++)
            {
                float w = i / (float)fade;
                data[i] = data[i] * w + data[length - fade + i] * (1f - w);
            }
            var clip = AudioClip.Create("Breeze", length - fade, 1, SampleRate, false);
            var trimmed = new float[length - fade];
            System.Array.Copy(data, trimmed, trimmed.Length);
            clip.SetData(trimmed, 0);
            return clip;
        }

        AudioClip MakeBird(float from, float to, int chirps)
        {
            float chirp = 0.09f;
            float gap = 0.05f;
            int length = Mathf.CeilToInt((chirp + gap) * chirps * SampleRate);
            var data = new float[length];
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float local = t % (chirp + gap);
                if (local > chirp) continue;
                float k = local / chirp;
                float freq = Mathf.Lerp(from, to, k) * (1f + 0.05f * Mathf.Sin(local * 300f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Sin(k * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * 0.5f;
            }
            var clip = AudioClip.Create("Bird", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip MakeCluck(float baseFreq, int count)
        {
            float cluck = 0.08f;
            float gap = 0.07f;
            int length = Mathf.CeilToInt((cluck + gap) * count * SampleRate);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float local = t % (cluck + gap);
                if (local > cluck) continue;
                float k = local / cluck;
                float freq = baseFreq * Mathf.Lerp(1.3f, 0.8f, k);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * local) + 0.5f * Mathf.Sin(4f * Mathf.PI * freq * local);
                data[i] = (tone * 0.35f + Noise() * 0.15f) * Mathf.Sin(k * Mathf.PI) * 0.6f;
            }
            var clip = AudioClip.Create("Cluck", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip MakeCrow()
        {
            float duration = 0.9f;
            int length = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[length];
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float k = t / duration;
                float freq = k < 0.3f ? Mathf.Lerp(500f, 900f, k / 0.3f) : Mathf.Lerp(900f, 650f, (k - 0.3f) / 0.7f);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Clamp01(k * 10f) * Mathf.Clamp01((1f - k) * 4f);
                data[i] = (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 2f) + Noise() * 0.1f) * env * 0.3f;
            }
            var clip = AudioClip.Create("Rooster", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
