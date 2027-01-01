using System;
using System.Collections.Generic;
using System.Linq;

namespace Fishing.Core
{
    /// <summary>What can be found out about an old fish before it is met.</summary>
    public enum Clue { Place, Hour, Bait }

    /// <summary>What the lake knows of one of its old fish: how many went before it, since when it is there, and until when it stays hidden. Belongs to the save.</summary>
    [Serializable] public sealed class Elder { public int Number, Life, Since, Away; }

    /// <summary>What one angler knows of an old fish: the pages about it in the journal.</summary>
    [Serializable]
    public sealed class Tale
    {
        public string Name, Kind, Place; public int Lake, Number, Life;
        /// <summary>The place is good until the fish moves on, at the end of this stretch of days.</summary>
        public int Moon = -1;
        public float Hour = -1; public int Bait = -1;
        /// <summary>How often it was on the hook, how often in the net, and what it weighed the first and the last time.</summary>
        public int Hooked, Met; public float First, Last; public double When; public bool Kept;
    }

    /// <summary>A fish that was let go with a mark, and may be met again.</summary>
    [Serializable]
    public sealed class Tag
    {
        public string Kind; public int Lake; public float X, Z, First, Weight;
        /// <summary>What it weighs today, to the last digit: by that it is known again.</summary>
        public float Now;
        public double Begun, Free; public int Times;
    }

    /// <summary>One thing that is told at the lodge.</summary>
    public struct Hearsay { public string Text; public Shoal Fish; public Clue Clue; }

    /// <summary>The names of the old fish, and how people speak of them.</summary>
    public static class Lore
    {
        static readonly Dictionary<string, string[]> names = new Dictionary<string, string[]>
        {
            ["bluegill"] = new[] { "Button", "Old Penny", "Thimble", "Skillet" },
            ["perch"] = new[] { "The Sergeant", "Old Brass", "Picket", "Candy Cane" },
            ["crappie"] = new[] { "Paper Moon", "The Lantern", "Widow Gray", "Pepper" },
            ["cutthroat"] = new[] { "Red Collar", "Ember", "The Vicar", "Old Flint", "Cinder", "The Creek Ghost" },
            ["rainbow"] = new[] { "Silver Dollar", "The Duchess", "Tin Whistle", "Quicksilver", "The Acrobat", "Old Comet", "Northern Light", "Lady Slipper", "Sixpence" },
            ["bullhead"] = new[] { "Whiskers", "The Night Clerk", "Old Mud", "Moustache" },
            ["pikeminnow"] = new[] { "The Tax Man", "Grindstone", "Hook Nose", "Old Needle" },
            ["bass"] = new[] { "The Landlord", "Trapdoor", "Mossback", "Big Olive", "The Bouncer", "Bucket", "Green Door", "Old Hammer", "Swamp King" },
            ["carp"] = new[] { "Old Copper", "The Deacon", "Granddad", "The Plow", "Bronze Bell", "The Miller", "Cathedral", "Rusty Anchor", "The Judge", "Barrel", "Old Tub", "Goliath" },
            ["brook"] = new[] { "Marble", "The Quilt", "Old Snowmelt", "Speckle Jack", "The Hermit", "Juniper" },
            ["golden"] = new[] { "First Light", "The Nugget", "Alpenglow", "Old Sunrise", "The Forty-Niner", "Brass Lamp" },
            ["grayling"] = new[] { "The Sailmaker", "Blue Fan", "Thyme", "Peacock" },
            ["whitefish"] = new[] { "The Needle's Eye", "Old Pewter", "Frost", "The Surveyor" },
            ["steelhead"] = new[] { "Chrome Mary", "The Commuter", "Cold Iron", "Second Winter", "The Trapeze", "Old Tidewater" },
            ["coho"] = new[] { "The Cartwheel", "Old Hooknose", "October", "The Silver Clerk" },
            ["chinook"] = new[] { "The Freight Train", "Old Kingdom", "The Alderman", "Broadside", "The Long Haul", "King Lear" },
            ["sturgeon"] = new[] { "Great-Grandmother", "The Submarine", "Methuselah", "Armor Plate", "The Dredge", "Eighteen Ninety", "Old Timber", "The Archbishop", "The Bell Buoy" },
            ["smallmouth"] = new[] { "The Bricklayer", "Red Eye", "Old Quarry", "The Bailiff", "Gravel Voice", "Sergeant Bronze" },
        };

        /// <param name="which">Its place among the old ones of its kind.</param>
        /// <param name="life">How many had that place before it.</param>
        public static string Name(Species kind, int lake, int which, int life)
        {
            if (!names.TryGetValue(kind.Id, out var all)) return "The old " + kind.Name.ToLowerInvariant();
            var r = new Rand((ulong)(lake * 53 + Array.IndexOf(Species.All, kind))); var order = Enumerable.Range(0, all.Length).ToArray();
            for (int i = order.Length - 1; i > 0; i--) { int k = r.Pick(i + 1); (order[i], order[k]) = (order[k], order[i]); }
            int n = which + life * Math.Max(1, kind.Olds), again = n / all.Length + 1; string name = all[order[n % all.Length]];
            // When all names of a kind were borne once, they come back with a number, as in old families.
            return again < 2 ? name : name + " " + (again < 9 ? new[] { "II", "III", "IV", "V", "VI", "VII", "VIII" }[again - 2] : again.ToString());
        }

        public static string When(float h) => h < 4 || h > 22 ? "in the middle of the night" : h < 7 ? "at first light" : h < 11 ? "in the morning" : h < 16 ? "in the middle of the day" : h < 19 ? "late in the afternoon" : "at dusk"; 
        public static string BaitWord(int bait) => bait < 0 || bait >= Shop.BaitSize.Length ? "" : Shop.IsLure(bait) ? Array.Find(Shop.Lures, l => (int)l.Kind == bait).Many : Array.Find(Shop.Baits, b => (int)b.Bait == bait).Name.ToLowerInvariant();

        /// <summary>One sentence about a fish. It names the fish, so that the sentences of several days can be put together.</summary>
        public static string Tell(Shoal s, Clue c, Rand r)
        {
            string kind = s.Kind.Name.ToLowerInvariant(), n = s.Called;
            switch (c)
            {
                case Clue.Place: return new[] { $"{n}, a very large {kind}, was seen {s.Where}.", $"{n}, that very large {kind}, keeps to a place {s.Where}." }[r.Pick(2)];
                case Clue.Hour: return new[] { $"{n}, a very large {kind}, comes up {When(s.Hour)}.", $"Try for {n}, the very large {kind}, {When(s.Hour)}." }[r.Pick(2)];
                default: return new[] { $"Somebody had {n}, the very large {kind}, on the line for a moment, with {BaitWord((int)s.Loves)}.", $"{n}, that very large {kind}, cannot leave {BaitWord((int)s.Loves)} alone." }[r.Pick(2)];
            }
        }
    }
}
