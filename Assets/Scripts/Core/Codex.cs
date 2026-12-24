using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>Lasting help that black earth can write into the book, for every wood after.</summary>
    public sealed class Leaf
    {
        public readonly string Id, Name, Words;
        /// <summary>How many woods must stand before it can be written.</summary>
        public readonly int Needs;
        /// <summary>Black earth for each time it can be written.</summary>
        public readonly int[] Prices;
        Leaf(string id, string name, string words, int needs, params int[] prices) { Id = id; Name = name; Words = words; Needs = needs; Prices = prices; }

        public const int Seedbag = 0, Dew = 1, Green = 2, Peace = 3, Saw = 4, Glade = 5, Survivor = 6, Cards = 7;
        public const int BagHolds = 25, DewGives = 2;

        public static readonly IReadOnlyList<Leaf> All = new[]
        {
            new Leaf("seedbag", "A Fuller Seed Bag", $"Each wood begins with {BagHolds} more sugar.", 0, 4, 9, 18),
            new Leaf("dew", "Morning Dew", $"Every place gathers {DewGives} more water a day.", 0, 6, 14),
            new Leaf("green", "Greener Leaves", "Every plant at work makes 1 more sugar a day.", 0, 8, 18, 34),
            new Leaf("peace", "A Longer Peace", "The great storm comes a year later.", 1, 10, 22, 40),
            new Leaf("saw", "The Forester's Axe", "Clearing a place costs half the sugar.", 1, 18),
            new Leaf("glade", "A Wider Glade", "Each wood begins with one more place cleared.", 2, 26),
            new Leaf("survivor", "The One That Stood", "The greatest tree lives on, young again, in the next wood.", 2, 30),
            new Leaf("cards", "A Fourth Card", "Choose from four gifts, not three.", 2, 36),
        };
    }

    /// <summary>A piece of ground, and the wood that must grow there before it can stand for good.</summary>
    public sealed class Goal
    {
        public string Name, Land, Words;
        public Site Site;
        /// <summary>How far the wood has come, and how far it must, in rings of wood. An ancient tree has three.</summary>
        public Func<Wood, (int have, int want)> Count;

        static int Rings(Plant p) => p.Here ? Math.Min(p.Rings, Kind.Ancient) : 0;

        /// <summary>The rings of the greatest trees, so many of them.</summary>
        static int Greatest(Wood w, int trees)
        {
            var rings = new List<int>();
            foreach (var p in w.S.places) rings.Add(Rings(p.tree));
            rings.Sort();
            int sum = 0;
            for (int i = 0; i < trees && i < rings.Count; i++) sum += rings[rings.Count - 1 - i];
            return sum;
        }

        /// <summary>The rings of the greatest two neighbours that are of different kinds, or of the greatest tree alone.</summary>
        static int Pair(Wood w)
        {
            int best = Greatest(w, 1);
            for (int i = 0; i + 1 < w.S.places.Count; i++)
            {
                Plant a = w.S.places[i].tree, b = w.S.places[i + 1].tree;
                if (a.Here && b.Here && a.kind != b.kind) best = Math.Max(best, Rings(a) + Rings(b));
            }
            return best;
        }

        public static readonly IReadOnlyList<Goal> All = new[]
        {
            new Goal { Name = "The Old Field", Site = Site.Glade, Land = "Good soil and an open sky.", Words = "one mature pine", Count = w => (Greatest(w, 1), 2) },
            new Goal { Name = "The Stony Bank", Site = Site.Stony, Land = "Thin soil that holds half the water.", Words = "an ancient pine beside an ancient birch", Count = w => (Pair(w), 6) },
            new Goal { Name = "The Windy Corner", Site = Site.Windy, Land = "Each autumn a gale breaks the greatest tree.", Words = "four ancient trees", Count = w => (Greatest(w, 4), 12) },
        };
    }

    /// <summary>Everything that is saved: the wood that grows now, and what the woods before it have left.</summary>
    [Serializable]
    public class CodexState
    {
        public int version = 4;
        public int earth, earthEver, woods, bestEarth;
        /// <summary>How many riddles are answered, and how many woods stand for good.</summary>
        public int found, standing;
        /// <summary>Whether the next riddle has shown itself, and how many trials went wrong in all.</summary>
        public bool riddle;
        public int wrong;
        public bool finished;
        public int survivor = -1;
        public int[] leaves = Array.Empty<int>();
        public bool growing;
        public WoodState wood = new WoodState();
        public double played;
        public int pace = 1;
        /// <summary>Whether the player has let the days hurry by at least once, and whether the sound is off.</summary>
        public bool skipped, mute;
    }

    /// <summary>What passes from one wood to the next: black earth, what has been found out, the woods that stand, and lasting help.</summary>
    public sealed class Codex
    {
        public readonly CodexState S;
        /// <summary>The wood that is growing, or null between woods.</summary>
        public Wood Wood { get; private set; }

        public Codex(CodexState state = null)
        {
            S = state ?? new CodexState();
            var fit = new int[Leaf.All.Count];
            if (S.leaves != null) Array.Copy(S.leaves, fit, Math.Min(S.leaves.Length, fit.Length));
            S.leaves = fit;
            if (S.growing && (S.wood == null || S.wood.places.Count != Wood.Places)) S.growing = false;
            if (S.growing) Take(new Wood(S.wood));
        }

        int Times(int leaf) => S.leaves[leaf];

        public bool Can(Power power) => (int)power < S.found;
        /// <summary>Pine is there from the first day, and birch once the player knows what company is worth.</summary>
        public bool Knows(int kind) => kind == Kind.Find("pine") || kind == Kind.Find("birch") && Can(Power.Company);

        void Take(Wood w)
        {
            w.Known = Knows;
            w.Can = Can;
            w.MoreSugar = Times(Leaf.Green);
            w.MoreDew = Leaf.DewGives * Times(Leaf.Dew);
            w.Choices = 3 + Times(Leaf.Cards);
            w.CheapClearing = Times(Leaf.Saw) > 0;
            Wood = w;
        }

        /// <summary>What must grow on the ground that is being sown now, or null when every wood of the chapter stands.</summary>
        public Goal Goal => S.standing < Goal.All.Count ? Goal.All[S.standing] : null;
        public (int have, int want) Progress => Goal != null && Wood != null ? Goal.Count(Wood) : (0, 1);
        public bool WillStand => Wood != null && Goal != null && Progress.have >= Progress.want;

        public void Begin(int seed)
        {
            if (S.growing) return;
            var w = Wood.Begin(1 + Times(Leaf.Glade), seed);
            S.wood = w.S;
            S.growing = true;
            w.S.years = Math.Min(FirstYears + S.woods, MostYears) + Times(Leaf.Peace);
            w.S.site = (int)(Goal?.Site ?? Site.Glade);
            w.S.sugar += Leaf.BagHolds * Times(Leaf.Seedbag);
            if (Can(Power.Soil)) foreach (var p in w.S.places) p.rich = RichFrom;
            Take(w);
            if (Times(Leaf.Survivor) > 0 && S.survivor >= 0) w.Plant(S.survivor);
        }

        /// <summary>The first wood is short, the second a year longer, and all after them have five years.</summary>
        public const int FirstYears = 3, MostYears = 5;

        /// <summary>How rich the soil of a new wood is, once the player knows what fallen wood is good for.</summary>
        public const int RichFrom = 3;

        /// <summary>Black earth that the woods which stand send after every storm.</summary>
        public const int StandingGives = 4;

        /// <summary>The great storm: the wood falls and turns to black earth, or it stands for good. Returns the black earth.</summary>
        public int Fall()
        {
            if (!S.growing) return 0;
            int earth = Wood.BlackEarth + StandingGives * S.standing;
            S.earth += earth;
            S.earthEver += earth;
            S.woods++;
            S.bestEarth = Math.Max(S.bestEarth, earth);
            S.survivor = Wood.Greatest();
            if (WillStand) S.standing++;
            S.growing = false;
            Wood = null;
            return earth;
        }

        // ---------- riddles ----------

        /// <summary>The riddle that waits for an answer, or null.</summary>
        public Discovery Riddle => S.riddle && S.found < Discovery.All.Count ? Discovery.All[S.found] : null;

        /// <summary>Looks whether the wood has shown the next riddle today. Returns true when it has just come up.</summary>
        public bool Meet()
        {
            if (!S.growing || S.riddle || S.found >= Discovery.All.Count || !Discovery.All[S.found].Met(this)) return false;
            return S.riddle = true;
        }

        /// <summary>A trial has ended. When it found the answer, the power is open.</summary>
        public bool Judge(Trial trial)
        {
            if (Riddle == null || trial.Of != Riddle || !trial.Over) return false;
            if (!trial.Found) { S.wrong++; return false; }
            S.found++;
            S.riddle = false;
            if (S.growing) Wood.S.vain = false;
            return true;
        }

        // ---------- writing in the book ----------

        public int LeafCost(int leaf) => S.leaves[leaf] < Leaf.All[leaf].Prices.Length ? Leaf.All[leaf].Prices[S.leaves[leaf]] : -1;
        public bool LeafOpen(int leaf) => S.standing >= Leaf.All[leaf].Needs;

        public bool WriteLeaf(int leaf)
        {
            int cost = LeafCost(leaf);
            if (S.growing || cost < 0 || !LeafOpen(leaf) || S.earth < cost) return false;
            S.earth -= cost;
            S.leaves[leaf]++;
            return true;
        }
    }
}
