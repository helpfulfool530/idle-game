using System;
using System.Linq;

namespace Fishing.Core
{
    /// <summary>One thing that the lodge looks at: how far somebody is, and how far one has to be.</summary>
    public struct Deeds { public string Text; public float Have, Need; public bool Done => Have >= Need - 0.0005f; }

    /// <summary>
    /// What an angler counts for at the lodge. It grows with what was found and caught, never with time or money alone, and opens the better
    /// tackle, larger orders and more talk. It is worked out from the journal, so nothing of an older save is lost. Two of the three deeds are enough
    /// for each step: who does not care for orders goes after old fish instead.
    /// </summary>
    public sealed class Standing
    {
        /// <summary>The name with its article, as in "you are now an old hand".</summary>
        public string Called => Name.StartsWith("Keeper") ? "the keeper of the Hollow" : ("AEIO".IndexOf(Name[0]) >= 0 ? "an " : "a ") + Name.ToLowerInvariant();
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
        static Func<Save, Deeds> OfOrders(int n) => s => new Deeds { Text = $"Bring {n} fish that the kitchen ordered", Have = s.Delivered, Need = n };
        /// <summary>A weight. The words for it are put in where it is shown, in the measures of the player.</summary>
        static Func<Save, Deeds> OfWeight(float kg) => s => new Deeds { Text = "Land a fish of {0}", Have = Heaviest(s), Need = kg };

        public static readonly Standing[] All =
        {
            new Standing { Name = "Newcomer", Gives = "", Asks = new Func<Save, Deeds>[0] },
            new Standing { Name = "Regular", Gives = "The pass for the trail to Marten Tarn", Asks = new[] { OfKinds(5), OfOrders(2), OfWeight(0.9f) } },
            new Standing { Name = "Good hand", Gives = "The middle shelf of the shop", Asks = new[] { OfKinds(9), OfFine(3), OfOlds(1) } },
            new Standing { Name = "Known angler", Gives = "A strong feeder rod in the shop, a daily order for a large fish, and more talk about the old ones", Asks = new[] { OfFine(5), OfOrders(12), OfOlds(3) } },
            new Standing { Name = "Old hand", Gives = "A rowing boat by the day, an echo sounder for it, a boat of your own, and the upper shelf of the shop", Asks = new[] { OfKinds(13), OfWeight(8), OfOlds(6) } },
            new Standing { Name = "Master", Gives = "The case behind the counter, with the best there is", Asks = new[] { OfFine(11), OfOrders(35), OfOlds(10) } },
            new Standing { Name = "Keeper of the Hollow", Gives = "Your name, cut into the beam over the lodge door", Asks = new[] { OfTrophies(10), OfWeight(13), OfOlds(20) } },
        };
        /// <summary>From this standing on the kitchen asks for a large fish, too, and people tell more.</summary>
        public const int Known = 3, ForTrail = 1;
        /// <summary>From these on the lodge lets and sells its boats, and the echo sounder.</summary>
        public const int ForBoat = 4, ForSounder = 4;

        /// <summary>The number of deeds that take one to a standing.</summary>
        public const int Enough = 2;
        public bool Reached(Save s) => Asks.Length == 0 || Asks.Count(a => a(s).Done) >= Enough;

        /// <summary>The standing of a save: every step needs the ones before it.</summary>
        public static int Of(Save s) { int k = 0; while (k + 1 < All.Length && All[k + 1].Reached(s)) k++; return k; }
    }
}
