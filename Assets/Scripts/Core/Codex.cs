using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>Lasting help that black earth can write into the book, for every wood after.</summary>
    public sealed class Leaf
    {
        public readonly string Id, Name, Words;
        /// <summary>Black earth for each time it can be written.</summary>
        public readonly int[] Prices;
        Leaf(string id, string name, string words, params int[] prices) { Id = id; Name = name; Words = words; Prices = prices; }

        public const int Seedbag = 0, Humus = 1, Green = 2, Dew = 3, Glade = 4, Cards = 5, Guest = 6, Survivor = 7, Saw = 8;
        public const int BagHolds = 40, HumusSteps = 2, DewGives = 2;

        public static readonly IReadOnlyList<Leaf> All = new[]
        {
            new Leaf("seedbag", "A Fuller Seed Bag", $"Each wood begins with {BagHolds} more sugar.", 5, 12, 26, 50),
            new Leaf("humus", "Black Soil", $"Each wood begins with soil {HumusSteps} steps richer.", 8, 20, 44),
            new Leaf("green", "Greener Leaves", "Every plant at work makes 1 more sugar a day.", 10, 24, 48, 80),
            new Leaf("dew", "Morning Dew", $"Every place gathers {DewGives} more water a day.", 8, 18, 36),
            new Leaf("glade", "A Wider Glade", "Each wood begins with one more place cleared.", 16, 48),
            new Leaf("cards", "A Fourth Card", "Choose from four cards, not three.", 40),
            new Leaf("guest", "An Old Friend", "Each wood begins with a friend of your choice from three.", 22),
            new Leaf("survivor", "The One That Stood", "The greatest tree survives the storm, and stands young again in the next wood.", 34),
            new Leaf("saw", "The Forester's Axe", "Clearing a place costs half the sugar.", 30),
        };
    }

    /// <summary>Everything that is saved: the wood that grows now, and what the woods before it have left.</summary>
    [Serializable]
    public class CodexState
    {
        public int version = 3;
        public int earth, earthEver, woods, bestEarth, bestMarks;
        public bool finished;
        public int survivor = -1;
        public bool[] kinds = Array.Empty<bool>();
        public int[] leaves = Array.Empty<int>();
        public bool[] lessons = Array.Empty<bool>(), read = Array.Empty<bool>();
        public bool growing;
        public WoodState wood = new WoodState();
        public double played;
        public int pace = 1;
    }

    /// <summary>What passes from one wood to the next: black earth, the kinds in the book, and lasting help.</summary>
    public sealed class Codex
    {
        public readonly CodexState S;
        /// <summary>The wood that is growing, or null between woods.</summary>
        public Wood Wood { get; private set; }

        public Codex(CodexState state = null)
        {
            S = state ?? new CodexState();
            S.kinds = Fit(S.kinds, Kind.All.Count);
            S.leaves = Fit(S.leaves, Leaf.All.Count);
            S.lessons = Fit(S.lessons, Lesson.All.Count);
            S.read = Fit(S.read, Lesson.All.Count);
            S.kinds[0] = true;
            if (S.growing && (S.wood == null || S.wood.places.Count != Wood.Places)) S.growing = false;
            if (S.growing) Take(new Wood(S.wood));
        }

        static T[] Fit<T>(T[] a, int n)
        {
            var b = new T[n];
            if (a != null) Array.Copy(a, b, Math.Min(a.Length, n));
            return b;
        }

        int Times(int leaf) => S.leaves[leaf];

        void Take(Wood w)
        {
            w.Known = k => S.kinds[k];
            w.MoreSugar = Times(Leaf.Green);
            w.MoreDew = Leaf.DewGives * Times(Leaf.Dew);
            w.Choices = 3 + Times(Leaf.Cards);
            w.CheapClearing = Times(Leaf.Saw) > 0;
            Wood = w;
        }

        public void Begin(int seed)
        {
            if (S.growing) return;
            var w = Wood.Begin(1 + Times(Leaf.Glade), seed);
            S.wood = w.S;
            S.growing = true;
            w.S.sugar += Leaf.BagHolds * Times(Leaf.Seedbag);
            foreach (var p in w.S.places) p.rich = Leaf.HumusSteps * Times(Leaf.Humus);
            Take(w);
            if (Times(Leaf.Survivor) > 0 && S.survivor >= 0) w.Plant(S.survivor);
            if (Times(Leaf.Guest) > 0) w.OfferFriend();
        }

        /// <summary>The great storm: the wood falls, and what grew in it turns to black earth.</summary>
        public int Fall()
        {
            if (!S.growing) return 0;
            int earth = Wood.BlackEarth, marks = Wood.MarksMet;
            S.earth += earth;
            S.earthEver += earth;
            S.woods++;
            S.bestEarth = Math.Max(S.bestEarth, earth);
            S.bestMarks = Math.Max(S.bestMarks, marks);
            S.survivor = Wood.Greatest();
            S.growing = false;
            Wood = null;
            return earth;
        }

        /// <summary>A kind that comes to the wood by itself today, on the wind or with a bird. Returns it, or -1.</summary>
        public int Arrive()
        {
            if (!S.growing) return -1;
            for (int k = 0; k < Kind.All.Count; k++)
                if (!S.kinds[k] && Kind.All[k].Arrives > 0 && Wood.S.day >= Kind.All[k].Arrives) { S.kinds[k] = true; return k; }
            return -1;
        }

        // ---------- lessons ----------

        /// <summary>Lessons keep this many days apart, so there is time for each.</summary>
        public const int LessonGap = 15;

        /// <summary>Opens the first lesson the wood has earned, if it is time for one. Returns it, or -1.</summary>
        public int Meet()
        {
            if (!S.growing || Wood.S.day < Wood.S.lessonDay + LessonGap) return -1;
            for (int i = 0; i < S.lessons.Length; i++)
            {
                if (S.lessons[i] || !Lesson.All[i].Met(Wood)) continue;
                Wood.S.lessonDay = Wood.S.day;
                S.lessons[i] = true;
                return i;
            }
            return -1;
        }

        /// <summary>Reading a lesson for the first time earns black earth.</summary>
        public bool Read(int lesson)
        {
            if (!S.lessons[lesson] || S.read[lesson]) return false;
            S.earth += Lesson.Reward;
            S.earthEver += Lesson.Reward;
            return S.read[lesson] = true;
        }

        // ---------- writing in the book ----------

        bool Pay(int cost)
        {
            if (S.earth < cost) return false;
            S.earth -= cost;
            return true;
        }

        public int LeafCost(int leaf) => S.leaves[leaf] < Leaf.All[leaf].Prices.Length ? Leaf.All[leaf].Prices[S.leaves[leaf]] : -1;

        public bool WriteLeaf(int leaf)
        {
            int cost = LeafCost(leaf);
            if (S.growing || cost < 0 || !Pay(cost)) return false;
            S.leaves[leaf]++;
            return true;
        }

        public bool WriteKind(int kind)
        {
            if (S.growing || S.kinds[kind] || Kind.All[kind].Arrives > 0 || !Pay(Kind.All[kind].Page)) return false;
            return S.kinds[kind] = true;
        }
    }
}
