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
        /// <summary>From 0 to 1, as the player has set it.</summary>
        public float Volume = 1;
        public Minstrels Minstrels;

        // So many may be heard at one time; the oldest makes way.
        readonly AudioSource[] voices = new AudioSource[12];
        readonly Dictionary<string, List<AudioClip>> clips = new Dictionary<string, List<AudioClip>>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly Dictionary<string, int> turn = new Dictionary<string, int>();
        // What the musicians play: always in tune, and the music steps back for it.
        static readonly HashSet<string> Music = new HashSet<string> { "gild", "begin", "beaten", "grown", "sad", "season", "horn", "boss", "song" };
        // Everything is this much softer than it was recorded.
        const float Loud = 0.5f;
        // What happens at the desk is heard one after another, never at once: the newest fades out the one before.
        static readonly HashSet<string> Desk = new HashSet<string> { "buy", "open", "card" };
        const float TearAlone = 0.2f; // so long a packet is torn before a card may be heard
        readonly float[] fading = new float[12]; // how much of its loudness each voice loses in a second
        int next, desk = -1;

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
            if (Muted || Volume <= 0) return;
            if (last.TryGetValue(name, out float t) && Time.unscaledTime - t < gap) return;
            if (!clips.TryGetValue(name, out var list)) { Debug.LogWarning("No sound is called " + name); return; }
            if (name == "card" && last.TryGetValue("open", out float torn) && Time.unscaledTime - torn < TearAlone) return;
            last[name] = Time.unscaledTime;
            if (which < 0)
            {
                // Any but the one that was heard last.
                turn.TryGetValue(name, out int before);
                which = list.Count == 1 ? 0 : (before + Random.Range(1, list.Count)) % list.Count;
                turn[name] = which;
            }
            var clip = list[Mathf.Min(which, list.Count - 1)];
            next = (next + 1) % voices.Length;
            if (Desk.Contains(name))
            {
                if (desk >= 0 && desk != next) fading[desk] = Loud / (name == "card" && voices[desk].clip.name.StartsWith("open") ? 0.15f : 0.07f); // torn paper dies away more slowly
                desk = next;
            }
            else if (desk == next) desk = -1;
            var voice = voices[next];
            fading[next] = 0;
            voice.clip = clip;
            voice.volume = loud * Loud * Volume;
            voice.pitch = Music.Contains(name) ? 1 : Random.Range(0.96f, 1.04f);
            voice.Play();
            if (Music.Contains(name) && name != "gild") Minstrels.StepBack(clip.length);
        }

        void Update()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                if (fading[i] <= 0) continue;
                voices[i].volume -= fading[i] * Time.unscaledDeltaTime;
                if (voices[i].volume > 0) continue;
                voices[i].Stop();
                fading[i] = 0;
            }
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
