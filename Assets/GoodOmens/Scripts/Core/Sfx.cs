using System.Collections.Generic;
using UnityEngine;

namespace GoodOmens
{
    /// <summary>Synthesised sound effects (the same recipes as the pygame version), so there are no audio files.</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 22050;
        enum Wave { Sine, Square, Saw }

        struct Seg
        {
            public float[] f;
            public float dur, slide, noise;
            public Seg(float dur, float slide, float noise, params float[] f) { this.dur = dur; this.slide = slide; this.noise = noise; this.f = f; }
        }

        AudioSource src;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.volume = 0.6f;
            var rng = new System.Random(3);
            Add("pickup", Wave.Square, 0.22f, rng, 1f, new Seg(0.06f, 0, 0, 880), new Seg(0.1f, 0, 0, 1320));
            Add("crepe", Wave.Square, 0.2f, rng, 1f, new Seg(0.07f, 0, 0, 523), new Seg(0.07f, 0, 0, 659), new Seg(0.14f, 0, 0, 784));
            Add("hit", Wave.Square, 0.4f, rng, 1f, new Seg(0.32f, -0.6f, 0.5f, 200));
            Add("miracle", Wave.Sine, 0.55f, rng, 1f, new Seg(0.9f, 0.03f, 0, 523, 659, 784, 1047));
            Add("bentley", Wave.Saw, 0.35f, rng, 1f, new Seg(0.7f, 1.2f, 0.25f, 70, 105));
            Add("hiss", Wave.Saw, 0.25f, rng, 1f, new Seg(0.45f, -0.3f, 0.9f, 2400));
            Add("holywater", Wave.Sine, 0.5f, rng, 1f, new Seg(0.5f, -0.5f, 0.1f, 1047, 1319));
            Add("strike", Wave.Square, 0.45f, rng, 1f, new Seg(0.5f, -0.5f, 0.8f, 90));
            Add("spotted", Wave.Square, 0.25f, rng, 1f, new Seg(0.12f, 0, 0, 880), new Seg(0.12f, 0, 0, 660), new Seg(0.12f, 0, 0, 880));
            Add("shove", Wave.Square, 0.3f, rng, 1f, new Seg(0.12f, -0.4f, 0.4f, 150));
            Add("saved", Wave.Sine, 0.35f, rng, 1f, new Seg(0.08f, 0, 0, 523), new Seg(0.08f, 0, 0, 784), new Seg(0.2f, 0, 0, 1047));
            Add("clear", Wave.Square, 0.2f, rng, 1f, new Seg(0.12f, 0, 0, 523), new Seg(0.12f, 0, 0, 659), new Seg(0.12f, 0, 0, 784), new Seg(0.4f, 0, 0, 1047));
            Add("lose", Wave.Square, 0.22f, rng, 1f, new Seg(0.2f, 0, 0, 392), new Seg(0.2f, 0, 0, 330), new Seg(0.2f, 0, 0, 262), new Seg(0.6f, -0.1f, 0, 196));
            Add("tick", Wave.Square, 0.12f, rng, 1f, new Seg(0.03f, 0, 0, 1200));
            Add("select", Wave.Square, 0.15f, rng, 1f, new Seg(0.05f, 0, 0, 660));
            Add("nope", Wave.Square, 0.15f, rng, 1f, new Seg(0.12f, 0, 0, 220));
            Add("thunder", Wave.Saw, 0.9f, rng, 0.04f, new Seg(2.0f, -0.4f, 0.9f, 38, 52));
            Add("boom", Wave.Saw, 0.9f, rng, 0.06f, new Seg(1.2f, -0.6f, 0.95f, 50, 70));
            Add("plasma", Wave.Saw, 0.45f, rng, 0.5f, new Seg(0.12f, 2.5f, 0.1f, 300, 450), new Seg(0.5f, -0.7f, 0.6f, 160));
            Add("spines", Wave.Square, 0.25f, rng, 1f, new Seg(0.05f, 0, 0.3f, 1400), new Seg(0.05f, 0, 0.3f, 1200), new Seg(0.05f, 0, 0.3f, 1500));
            Add("lava", Wave.Saw, 0.5f, rng, 0.08f, new Seg(0.8f, -0.3f, 0.7f, 60, 90));
            Add("flame", Wave.Saw, 0.45f, rng, 0.15f, new Seg(0.6f, 0.4f, 0.85f, 120));
            Add("gas", Wave.Sine, 0.3f, rng, 0.2f, new Seg(0.5f, -0.2f, 0.95f, 200));
            Add("calm", Wave.Sine, 0.45f, rng, 1f, new Seg(0.9f, -0.1f, 0, 392, 494, 587));
            Add("roar", Wave.Saw, 0.8f, rng, 0.1f, new Seg(1.2f, -0.35f, 0.5f, 90, 135, 180));
            Add("ice", Wave.Sine, 0.4f, rng, 1f, new Seg(0.4f, -0.4f, 0.3f, 2093, 2637));
            Add("bola", Wave.Square, 0.2f, rng, 0.6f, new Seg(0.25f, 1.5f, 0.6f, 300));
            Add("break", Wave.Square, 0.35f, rng, 0.3f, new Seg(0.25f, -0.5f, 0.9f, 400));
        }

        void Add(string name, Wave wave, float vol, System.Random rng, float lowpass, params Seg[] segs)
        {
            var data = new List<float>();
            float lp = 0f;
            foreach (var s in segs)
            {
                int n = (int)(Rate * s.dur);
                var ph = new double[s.f.Length];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)n;
                    double v = 0;
                    for (int k = 0; k < s.f.Length; k++)
                    {
                        ph[k] += s.f[k] * (1 + s.slide * t) / Rate;
                        double p = ph[k] % 1.0;
                        v += wave == Wave.Sine ? System.Math.Sin(System.Math.PI * 2 * p) : wave == Wave.Square ? (p < 0.5 ? 1 : -1) : 2 * p - 1;
                    }
                    v /= s.f.Length;
                    if (s.noise > 0) v = v * (1 - s.noise) + (rng.NextDouble() * 2 - 1) * s.noise;
                    lp += ((float)v - lp) * lowpass;
                    float env = Mathf.Min(1f, i / 150f) * Mathf.Pow(1f - t, 1.4f);
                    data.Add(Mathf.Clamp(lp * env * vol * (lowpass < 1f ? 3f : 1f), -1f, 1f));
                }
            }
            var clip = AudioClip.Create(name, data.Count, 1, Rate, false);
            clip.SetData(data.ToArray(), 0);
            clips[name] = clip;
        }

        public void Play(string name, float volume = 1f)
        {
            if (clips.TryGetValue(name, out var c)) src.PlayOneShot(c, volume);
        }
    }
}
