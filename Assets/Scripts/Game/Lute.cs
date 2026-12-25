using System;
using System.Collections.Generic;
using UnityEngine;

namespace LiberSilvae
{
    /// <summary>Every sound in the game, made from plucked strings and noise when it is first wanted. No sound files. The seed packet game has the same lute.</summary>
    public sealed class Lute : MonoBehaviour
    {
        const int Rate = 22050;
        // The first mode, on D: the notes are always in tune with each other, whatever order they come in.
        static readonly float[] Mode = { 146.8f, 164.8f, 174.6f, 196f, 220f, 246.9f, 261.6f, 293.7f, 329.6f, 349.2f, 392f, 440f, 493.9f, 523.3f, 587.3f };

        public bool Muted;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly List<(float at, int note, float loud)> waiting = new List<(float, int, float)>();
        readonly System.Random dice = new System.Random(5);
        AudioSource voice;

        void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            // Without someone to listen, Unity plays nothing at all.
            if (!FindAnyObjectByType<AudioListener>()) gameObject.AddComponent<AudioListener>();
        }

        void Play(string name, float loud, float gap, Func<float[]> make)
        {
            if (Muted) return;
            if (last.TryGetValue(name, out float t) && Time.unscaledTime - t < gap) return;
            last[name] = Time.unscaledTime;
            if (!clips.TryGetValue(name, out var clip))
            {
                var data = make();
                clip = AudioClip.Create(name, data.Length, 1, Rate, false);
                clip.SetData(data, 0);
                clips[name] = clip;
            }
            voice.PlayOneShot(clip, loud);
        }

        public void Pluck(int note, float loud = 0.3f)
        {
            note = Mathf.Clamp(note, 0, Mode.Length - 1);
            Play("pluck" + note, loud, 0.03f, () => String(Mode[note], 1.3f, 0.996f));
        }

        /// <summary>Leaves sound high and roots low. A ring is a chord.</summary>
        public void Grow(int part)
        {
            Pluck(new[] { 9, 7, 2, 0 }[part]);
            if (part == 3) { Later(4, 0.08f); Later(7, 0.16f); }
        }

        /// <summary>The seasons pass on four quiet notes.</summary>
        public void Season(int season) => Pluck(new[] { 7, 9, 5, 2 }[season], 0.1f);
        /// <summary>The days have hurried by, and something can be done again.</summary>
        public void Ready() { Pluck(7, 0.2f); Later(11, 0.1f, 0.2f); }
        public void Riddle() { Pluck(4); Later(7, 0.2f); Later(8, 0.4f); }
        public void Solved() { Pluck(7); Later(9, 0.1f); Later(11, 0.2f); Later(14, 0.3f); }
        public void Failed() { Pluck(5); Later(3, 0.22f); }
        public void Gift() { Pluck(4, 0.2f); Later(9, 0.1f, 0.2f); }
        public void Stands() { Pluck(0); Later(4, 0.14f); Later(7, 0.28f); Later(11, 0.46f); Later(14, 0.7f); }
        public void Leaf() => Play("leaf", 0.12f, 0.2f, () => Noise(0.22f, t => Mathf.Sin(Mathf.PI * t / 0.22f), 0.35f));
        public void Write() => Play("write", 0.14f, 0.1f, () => Noise(0.34f, t => Mathf.Abs(Mathf.Sin(t * 28)) * (1 - t / 0.34f), 0.8f));
        public void Snip() => Play("snip", 0.25f, 0.1f, () => Noise(0.16f, t => t < 0.05f ? 1 - t / 0.05f : Mathf.Max(0, 1 - (t - 0.05f) / 0.11f) * 0.7f, 0.7f));
        public void Thud() => Play("thud", 0.3f, 0.12f, () => Tone(70, 0.22f, 40));
        public void Gale() => Play("gale", 0.3f, 2, () => Wind(1.8f));
        public void Storm() => Play("storm", 0.45f, 3, () => Wind(4));

        void Later(int note, float after, float loud = 0.3f) => waiting.Add((Time.unscaledTime + after, note, loud));

        void Update()
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
                if (Time.unscaledTime >= waiting[i].at) { Pluck(waiting[i].note, waiting[i].loud); waiting.RemoveAt(i); }
        }

        /// <summary>A plucked string: a burst of noise going round and round, a little softer each time.</summary>
        float[] String(float pitch, float seconds, float keep)
        {
            var o = new float[(int)(Rate * seconds)];
            int n = Mathf.Max(2, Mathf.RoundToInt(Rate / pitch));
            var ring = new float[n];
            float before = 0;
            for (int i = 0; i < n; i++) ring[i] = before = before * 0.5f + ((float)dice.NextDouble() * 2 - 1) * 0.5f;
            for (int i = 0, at = 0; i < o.Length; i++, at = (at + 1) % n)
            {
                int next = (at + 1) % n;
                o[i] = ring[at] * Mathf.Min(1, (o.Length - i) / (Rate * 0.2f));
                ring[at] = (ring[at] + ring[next]) * 0.5f * keep;
            }
            return o;
        }

        float[] Noise(float seconds, Func<float, float> shape, float bright)
        {
            var o = new float[(int)(Rate * seconds)];
            float low = 0;
            for (int i = 0; i < o.Length; i++)
            {
                low += (((float)dice.NextDouble() * 2 - 1) - low) * bright;
                o[i] = low * shape(i / (float)Rate) * 0.7f;
            }
            return o;
        }

        /// <summary>Noise that swells and falls in gusts, and grows darker as it falls.</summary>
        float[] Wind(float seconds)
        {
            var o = new float[(int)(Rate * seconds)];
            float low = 0, lower = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = i / (float)Rate, gust = 0.55f + 0.3f * Mathf.Sin(t * 3.1f) + 0.15f * Mathf.Sin(t * 7.3f + 1);
                float bright = 0.03f + 0.09f * gust;
                low += (((float)dice.NextDouble() * 2 - 1) - low) * bright;
                lower += (low - lower) * 0.25f;
                o[i] = Mathf.Clamp(lower * 3.2f * gust * Mathf.Min(1, t * 2.5f) * Mathf.Min(1, (seconds - t) / (seconds * 0.4f)), -1, 1);
            }
            return o;
        }

        static float[] Tone(float pitch, float seconds, float fall)
        {
            var o = new float[(int)(Rate * seconds)];
            float turn = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = i / (float)o.Length;
                turn += 2 * Mathf.PI * (pitch - fall * t) / Rate;
                o[i] = Mathf.Sin(turn) * (1 - t) * (1 - t);
            }
            return o;
        }
    }
}
