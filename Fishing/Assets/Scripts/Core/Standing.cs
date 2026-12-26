using System;
using System.Linq;

namespace Fishing.Core
{
    /// <summary>One thing that the lodge looks at: how far somebody is, and how far one has to be.</summary>
    public struct Deeds { public string Text; public float Have, Need; public bool Done => Have >= Need - 0.0005f; }

    /// <summary>
    /// What an angler counts for at the lodge. It grows with what was found and caught, never with time or money alone, and opens larger
    /// orders, better pay, the boats and more talk, but never tackle. It is worked out from the journal, so nothing of an older save is lost. Two of the three deeds are enough
    /// for each step: who does not care for orders goes after old fish instead.
    /// </summary>
    public sealed class Standing
    {
        /// <summary>The name with its article, as in "you are now an old hand".</summary>
        public string Called => Name.Contains(" of ") ? "the " + char.ToLowerInvariant(Name[0]) + Name.Substring(1) : ("AEIO".IndexOf(Name[0]) >= 0 ? "an " : "a ") + Name.ToLowerInvariant();
        public string Name, Gives; public Func<Save, Deeds>[] Asks;

        static int Kinds(Save s) => s.Journal.Count(j => j.Caught > 0);
        /// <summary>Whether the heaviest fish of a kind was a fine one, or a trophy.</summary>
        public static int Mark(Best b) { var k = b == null || b.Caught < 1 ? null : Species.Find(b.Kind); return k == null ? 0 : b.Heaviest >= k.Trophy ? 3 : b.Heaviest >= (k.Usual + k.Trophy) / 2 ? 2 : 1; }
        static int Fine(Save s) => s.Journal.Count(j => Mark(j) >= 2);
        static int Trophies(Save s) => s.Journal.Count(j => Mark(j) == 3);
        static int Olds(Save s) => s.Tales.Count(t => t.Met > 0);
        static float Heaviest(Save s) => s.Journal.Count == 0 ? 0 : s.Journal.Max(j => j.Heaviest);

        static Func<Save, Deeds> OfKinds(int n) => s => new Deeds { Text = $"Catch {n} kinds of fish", Have = Kinds(s), Need = n };
        static Func<Save, Deeds> OfFine(int n) => s => new Deeds { Text = $"Catch a fine fish of {n} kinds", Have = Fine(s), Need = n };
        static Func<Save, Deeds> OfTrophies(int n) => s => new Deeds { Text = $"Catch a trophy of {n} kinds", Have = Trophies(s), Need = n };
        static Func<Save, Deeds> OfOlds(int n) => s => new Deeds { Text = n == 1 ? "Have an old fish in the net" : $"Have {n} different old fish in the net", Have = Olds(s), Need = n };
        static Func<Save, Deeds> OfOrders(int n) => s => new Deeds { Text = $"Bring {n} fish that were asked for", Have = s.Delivered, Need = n };
        /// <summary>A weight. The words for it are put in where it is shown, in the measures of the player.</summary>
        static Func<Save, Deeds> OfWeight(float kg) => s => new Deeds { Text = "Land a fish of {0}", Have = Heaviest(s), Need = kg };

        public static readonly Standing[] All =
        {
            new Standing { Name = "Newcomer", Gives = "", Asks = new Func<Save, Deeds>[0] },
            new Standing { Name = "Regular", Gives = "The pass for the trail to Marten Tarn", Asks = new[] { OfKinds(5), OfOrders(2), OfWeight(0.9f) } },
            new Standing { Name = "Good hand", Gives = "A daily order for a large fish, and better pay from the kitchen and the market", Asks = new[] { OfKinds(9), OfFine(3), OfOlds(1) } },
            new Standing { Name = "Known angler", Gives = "More talk about the old fish, and again better pay", Asks = new[] { OfFine(5), OfOrders(12), OfOlds(3) } },
            new Standing { Name = "Old hand", Gives = "The licence for the river, a rowing boat by the day, an echo sounder for it, and a boat of your own if you like", Asks = new[] { OfKinds(13), OfWeight(8), OfOlds(6) } },
            new Standing { Name = "Master", Gives = "A second large order every day, better pay, and a seat at the evening table", Asks = new[] { OfFine(12), OfOrders(45), OfOlds(13) } },
            new Standing { Name = "Keeper of the Hollow", Gives = "Your name, cut into the beam over the lodge door", Asks = new[] { OfTrophies(10), OfOrders(65), OfOlds(24) } },
            // From here on it is honour, and still better pay: something to go for when the shelves are empty.
            new Standing { Name = "Warden of both waters", Gives = "The key to the lodge, to come and go as you like", Asks = new[] { OfTrophies(12), OfOrders(95), OfOlds(37) } },
            new Standing { Name = "Teller of tales", Gives = "The chair by the fire, and quiet when you speak", Asks = new[] { OfTrophies(13), OfOrders(130), OfOlds(51) } },
            new Standing { Name = "Master of the old ones", Gives = "Your old fish, carved in wood along the lodge wall", Asks = new[] { OfTrophies(14), OfOrders(175), OfOlds(70) } },
            new Standing { Name = "Legend of the Hollow", Gives = "A bench at the end of the dock with your name on it", Asks = new[] { OfTrophies(15), OfOrders(215), OfOlds(90) } },
        };
        /// <summary>From this standing on people tell more, from the others on the kitchen asks for a large fish each day, and for a second one, and from the last on there is other talk in the evening.</summary>
        public const int Known = 3, ForTrail = 1, ForLarge = 2, ForSecond = 5, ForEvenings = 5;
        /// <summary>From this one on a standing gives an honour, which counts whether anything is locked or not.</summary>
        public const int Honours = 6;
        /// <summary>From these on the lodge lets and sells its boats, and the echo sounder.</summary>
        public const int ForBoat = 4, ForSounder = 4;
        /// <summary>From this one on the hut sells the licence for the river.</summary>
        public const int ForRiver = 4;

        /// <summary>The number of deeds that take one to a standing.</summary>
        public const int Enough = 2;
        public bool Reached(Save s) => Asks.Length == 0 || Asks.Count(a => a(s).Done) >= Enough;

        /// <summary>The standing of a save: every step needs the ones before it.</summary>
        public static int Of(Save s) { int k = 0; while (k + 1 < All.Length && All[k + 1].Reached(s)) k++; return k; }
    }
}
