using UnityEngine;

namespace Fishing.View
{
    /// <summary>One thing that the game shows to help, and that a player who wants only the float and the rod can switch off.</summary>
    public sealed class Help
    {
        readonly string key; readonly bool first; bool read, on; public readonly string Name, About; public Help(string key, string name, string about, bool first = true) { this.key = key; Name = name; About = about; this.first = first; }
        public bool On { get { if (!read) { on = PlayerPrefs.GetInt(key, first ? 1 : 0) == 1; read = true; } return on; } set { read = true; on = value; if (Helps.Keep) PlayerPrefs.SetInt(key, value ? 1 : 0); } }
    }

    /// <summary>All the switches. Without them it is as on a real lake: nobody says how hard the line is pulled.</summary>
    public static class Helps
    {
        /// <summary>False in tests, which must not change what the player has chosen.</summary>
        public static bool Keep = true;
        public static readonly Help Keys = new Help("hints", "List of keys", "In the corner. H shows and hides it too."), Call = new Help("help_call", "Call at a bite", "Says when a fish has the bait in its mouth."), Bar = new Help("help_bar", "Load bar in a fight", "How close the weakest part is to breaking."),
            Words = new Help("help_words", "What the fish does", "Says when it runs, turns its head or has to rest."), Thoughts = new Help("help_thoughts", "Thoughts at a quiet float", "Why nothing bites, as far as one can see."), Losses = new Help("help_losses", "How a fish got away", "Shows the last seconds, and what to do better.");
        /// <summary>Not a help but a way to use the hand, and off at first: it is not among all.</summary>
        public static readonly Help OneClick = new Help("one_click", "One click winds", "Until the next click, without holding the button.", false);
        public static readonly Help[] All = { Keys, Call, Bar, Words, Thoughts, Losses };
    }
}
