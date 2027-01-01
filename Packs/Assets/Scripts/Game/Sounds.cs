using System.Collections.Generic;
using UnityEngine;

namespace LiberSeminum
{
    /// <summary>
    /// Every short sound of the game. They are recordings in Resources/Sound, made by Tools/sound/effects.py. Those that are called
    /// card_1, card_2 and so on take turns under the name "card".
    /// </summary>
    public sealed class Sounds : MonoBehaviour
    {
        public bool Muted;
        public Minstrels Minstrels;

        // So many may be heard at one time; the oldest makes way.
        readonly AudioSource[] voices = new AudioSource[12];
        readonly Dictionary<string, List<AudioClip>> clips = new Dictionary<string, List<AudioClip>>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly Dictionary<string, int> turn = new Dictionary<string, int>();
        // What the musicians play: always in tune, and the music steps back for it.
        static readonly HashSet<string> Music = new HashSet<string> { "gild", "begin", "beaten", "grown", "sad", "season", "horn", "boss", "song" };
        int next;

        void Awake()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            // Without someone to listen, Unity plays nothing at all.
            gameObject.AddComponent<AudioListener>();
            var all = Resources.LoadAll<AudioClip>("Sound");
            System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var clip in all)
            {
                string name = clip.name.Substring(0, clip.name.LastIndexOf('_'));
                if (!clips.TryGetValue(name, out var list)) clips[name] = list = new List<AudioClip>();
                list.Add(clip);
            }
        }

        /// <summary>
        /// Plays a sound, or the next of those that share its name. The same name is not heard twice within gap seconds.
        /// With which, a certain one of them is played, counted from 0.
        /// </summary>
        public void Play(string name, float loud = 1, float gap = 0.06f, int which = -1)
        {
            if (Muted) return;
            if (last.TryGetValue(name, out float t) && Time.unscaledTime - t < gap) return;
            if (!clips.TryGetValue(name, out var list)) { Debug.LogWarning("No sound is called " + name); return; }
            last[name] = Time.unscaledTime;
            if (which < 0)
            {
                // Any but the one that was heard last.
                turn.TryGetValue(name, out int before);
                which = list.Count == 1 ? 0 : (before + Random.Range(1, list.Count)) % list.Count;
                turn[name] = which;
            }
            var clip = list[Mathf.Min(which, list.Count - 1)];
            var voice = voices[next = (next + 1) % voices.Length];
            voice.clip = clip;
            voice.volume = loud;
            voice.pitch = Music.Contains(name) ? 1 : Random.Range(0.96f, 1.04f);
            voice.Play();
            if (Music.Contains(name) && name != "gild") Minstrels.StepBack(clip.length);
        }

        /// <summary>A card was let go on the land: an animal calls, a tree rustles. more is set when one of its kind was there before.</summary>
        public void Laid(Card card, bool more, float loud)
        {
            if (card.Sort == Sort.Helper)
            {
                Play("plant", 0.35f * loud);
                Play(card.Id, loud, 0.3f, more ? 1 : 0);
            }
            else Play(card.IsTree ? "plant" : card.Id, loud, 0.1f);
        }

        /// <summary>A tree has grown by a stage, or, when it is full grown, by a bough.</summary>
        public void Grew(int stage, float loud) => Play(stage < 3 ? "leaves" : "crown", loud, loud < 1 ? 0.5f : 0.1f);
    }
}
