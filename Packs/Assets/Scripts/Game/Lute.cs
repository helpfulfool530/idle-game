using System;
using System.Collections.Generic;
using UnityEngine;

namespace LiberSeminum
{
    /// <summary>Every sound in the game, made from plucked strings and noise when it is first wanted. No sound files.</summary>
    public sealed class Lute : MonoBehaviour
    {
        const int Rate = 22050;
        // The first mode, on D: the notes are always in tune with each other, whatever order they come in.
        static readonly float[] Mode = { 146.8f, 164.8f, 174.6f, 196f, 220f, 246.9f, 261.6f, 293.7f, 329.6f, 349.2f, 392f, 440f, 493.9f, 523.3f, 587.3f };

        public bool Muted;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        AudioSource voice;
        System.Random dice = new System.Random(5);

        void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            // Without someone to listen, Unity plays nothing at all.
            gameObject.AddComponent<AudioListener>();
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

        public void Pluck(int note, float loud = 0.35f)
        {
            note = Mathf.Clamp(note, 0, Mode.Length - 1);
            Play("pluck" + note, loud, 0.03f, () => String(Mode[note], 1.3f, 0.996f));
        }

        public void Tear() => Play("tear", 0.4f, 0.05f, () => Noise(0.28f, t => (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 160))) * (1 - t / 0.28f), 0.55f));
        public void Thud() => Play("thud", 0.3f, 0.12f, () => Tone(70, 0.22f, 40));
        public void Scratch() => Play("scratch", 0.12f, 0.1f, () => Noise(0.07f, t => 1 - t / 0.07f, 0.8f));
        public void Horn() => Play("horn", 0.35f, 1f, () => HornNote(110, 1.4f));
        public void Gild() { Pluck(7, 0.4f); Later(9, 0.09f); Later(11, 0.18f); Later(14, 0.27f); }
        public void Turn() { Pluck(0); Later(4, 0.14f); Later(7, 0.28f); Later(11, 0.46f); }
        public void Sad() { Pluck(7); Later(5, 0.25f); Later(2, 0.5f); Later(0, 0.8f); }

        readonly List<(float at, int note)> waiting = new List<(float, int)>();
        void Later(int note, float after) => waiting.Add((Time.unscaledTime + after, note));

        void Update()
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
                if (Time.unscaledTime >= waiting[i].at) { Pluck(waiting[i].note, 0.4f); waiting.RemoveAt(i); }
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

        static float[] HornNote(float pitch, float seconds)
        {
            var o = new float[(int)(Rate * seconds)];
            float turn = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = i / (float)Rate, a = Mathf.Min(1, t * 9) * Mathf.Min(1, (seconds - t) * 3), s = 0;
                // Counting the turns keeps the wave whole where the note jumps; there it would click.
                turn += pitch * (t < 0.35f ? 1 : 1.5f) / Rate;
                for (int h = 1; h <= 6; h++) s += Mathf.Sin(2 * Mathf.PI * turn * h) / (h + 0.5f);
                o[i] = s * a * 0.3f;
            }
            return o;
        }
    }
}
