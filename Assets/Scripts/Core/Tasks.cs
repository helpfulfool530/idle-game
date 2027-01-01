using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>One line of what a ground asks for: so many trees that are ready in one respect.</summary>
    public sealed class Task
    {
        /// <summary>What must be there, with its numbers, as in "4 trees with 4 rings each".</summary>
        public readonly string Words;
        /// <summary>How many trees, or kinds, it takes.</summary>
        public readonly int Want;
        /// <summary>The riddle that must be answered before it can be done, or null.</summary>
        public readonly Power? Needs;
        /// <summary>Whether it counts the sugar of one day, not trees or kinds.</summary>
        public readonly bool Sugar;
        readonly Func<Wood, int> have;

        public Task(string words, int want, Func<Wood, int> count, Power? needs = null, bool sugar = false)
        {
            Sugar = sugar;
            Words = words;
            Want = want;
            have = count;
            Needs = needs;
        }

        public int Have(Wood w) => Math.Min(have(w), Want);
        public bool Done(Wood w) => have(w) >= Want;
    }

    /// <summary>The goal in plain lines. The rings that Count adds up say how far the wood has come; these say what is still to do. When all of them are done, Count is full, and the other way round.</summary>
    public sealed partial class Goal
    {
        /// <summary>Rings that every tree of the goal must have.</summary>
        public int Need => Site == Site.Glade ? Kind.Mature : Site < Site.Slope ? Kind.Ancient : 4;
        public IReadOnlyList<Task> Tasks => tasks[Site];
        /// <summary>Whether a day's sugar is asked for as well as rings.</summary>
        public bool AsksSugar { get { foreach (var task in Tasks) if (task.Sugar) return true; return false; } }

        /// <summary>Whether every riddle is answered that the goal has need of.</summary>
        public bool Open(Wood w)
        {
            foreach (var task in Tasks) if (task.Needs is Power power && !w.Can(power)) return false;
            return true;
        }

        /// <summary>What a tree still lacks to be ready, beside its rings, or null.</summary>
        public string Lacks(Place p)
        {
            if (Site == Site.Rock && !p.tree.tap) return "It counts here once it has a deep root";
            if (Site == Site.Roof && !Sheltered(p)) return "It counts here once a hazel of 2 rings stands beneath it";
            return Misses?.Invoke(p);
        }

        /// <summary>Whether a tree is all that this ground asks of a single tree.</summary>
        public bool Ready(Place p) => Grown(p) && Lacks(p) == null;

        static bool Grown(Place p, int rings) => p.tree.Here && !p.tree.old && p.tree.Rings >= rings;
        bool Grown(Place p) => Grown(p, Need);
        static bool Great(Place p) => Grown(p, 4);
        static bool Sheltered(Place p) => p.under.Here && p.under.kind == Kind.Find("hazel") && p.under.Rings >= 2;

        static int Trees(Wood w, Predicate<Place> which) => w.S.places.FindAll(which).Count;

        static int Kinds(Wood w, Predicate<Place> which)
        {
            var seen = new HashSet<int>();
            foreach (var p in w.S.places) if (which(p)) seen.Add(p.tree.kind);
            return seen.Count;
        }

        /// <summary>The most trees that are ready among so many places side by side.</summary>
        static int InARow(Wood w, int places, Predicate<Place> which)
        {
            int best = 0;
            for (int i = 0; i + places <= w.S.places.Count; i++) best = Math.Max(best, w.S.places.GetRange(i, places).FindAll(which).Count);
            return best;
        }

        /// <summary>Two ancient neighbours of different kinds, or one ancient tree that still wants its neighbour.</summary>
        static int Couple(Wood w)
        {
            for (int i = 0; i + 1 < w.S.places.Count; i++)
                if (Grown(w.S.places[i], Kind.Ancient) && Grown(w.S.places[i + 1], Kind.Ancient) && w.S.places[i].tree.kind != w.S.places[i + 1].tree.kind) return 2;
            return Math.Min(1, Trees(w, p => Grown(p, Kind.Ancient)));
        }

        /// <summary>Great trees beside those that another line asks for, of which so many are taken already.</summary>
        static int Beside(Wood w, params (string kind, int most)[] taken)
        {
            int left = Trees(w, Great);
            foreach (var (kind, most) in taken) left -= Math.Min(most, Trees(w, p => Great(p) && Is(p, kind)));
            return left;
        }

        /// <summary>So much sugar, left over in the whole wood on one day after all that the trees burn.</summary>
        static Task OneDay(string when, int sugar, Func<Wood, int> best) => new Task(sugar + " sugar left over " + when, sugar, best, Power.Hands, true);

        static bool Drops(Place p) => Great(p) && !p.tree.Kind.Evergreen;

        static readonly Dictionary<Site, Task[]> tasks = new Dictionary<Site, Task[]>
        {
            [Site.Glade] = new[] { new Task("1 pine with 2 rings", 1, w => Trees(w, p => Grown(p, Kind.Mature)), Power.Rings) },
            [Site.Stony] = new[] { new Task("A pine and a birch side by side, with 3 rings each", 2, Couple, Power.Company) },
            [Site.Windy] = new[] { new Task("4 trees with 3 rings each", 4, w => Trees(w, p => Grown(p, Kind.Ancient))) },

            [Site.Slope] = new[] { new Task("4 trees with 4 rings each", 4, w => Trees(w, Great)) },
            [Site.Rock] = new[] {
                new Task("4 trees with 4 rings each", 4, w => Trees(w, Great)),
                new Task("A deep root under each of the 4", 4, w => Trees(w, p => Great(p) && p.tree.tap), Power.Deep) },
            [Site.Drought] = new[] {
                new Task("4 trees with 4 rings each", 4, w => Trees(w, Great)),
                new Task("3 different kinds among them", 3, w => Kinds(w, Great)) },

            [Site.Roof] = new[] {
                new Task("2 trees with 4 rings each", 2, w => Trees(w, Great)),
                new Task("A hazel with 2 rings beneath each of the 2", 2, w => Trees(w, p => Great(p) && Sheltered(p)), Power.Beneath) },
            [Site.Cleft] = new[] {
                new Task("2 trees with 4 rings each in the shadow", 2, w => Trees(w, p => Great(p) && InShadow(w, p))),
                new Task("2 trees with 4 rings each outside the shadow", 2, w => Trees(w, p => Great(p) && !InShadow(w, p))) },
            [Site.Giant] = new[] {
                new Task("1 beech of thine own with 4 rings", 1, w => Trees(w, p => Great(p) && Is(p, "beech")), Power.Beech),
                new Task("2 more trees with 4 rings each, of any kind", 2, w => Beside(w, ("beech", 1))) },

            [Site.Raked] = new[] {
                new Task("5 trees with 4 rings each", 5, w => Trees(w, Great)),
                new Task("5 rich parts of soil under each of the 5", 5, w => Trees(w, p => Great(p) && p.rich >= RichEnough), Power.Food) },
            [Site.Drift] = new[] {
                new Task("5 trees side by side, with 4 rings each", 5, w => InARow(w, 5, Great)),
                new Task("3 rich parts of soil under each of the 5", 5, w => InARow(w, 5, p => Great(p) && p.rich >= 3)) },
            [Site.Needles] = new[] {
                new Task("7 trees with 4 rings each", 7, w => Trees(w, Great)),
                new Task("5 different kinds among them", 5, w => Kinds(w, Great)),
                new Task("All 7 joined to the threads", 7, w => Trees(w, p => Great(p) && p.threads), Power.Threads) },

            [Site.Meadow] = new[] {
                new Task("3 trees that drop their leaves, with 4 rings each", 3, w => Trees(w, Drops)),
                new Task("1 more tree with 4 rings, of any kind", 1, w => Trees(w, Great) - Math.Min(3, Trees(w, Drops))) },
            [Site.Saddle] = new[] {
                new Task("2 spruces with 4 rings each", 2, w => Trees(w, p => Great(p) && Is(p, "spruce")), Power.Spruce),
                new Task("3 trees of other kinds with 4 rings each", 3, w => Trees(w, p => Great(p) && !Is(p, "spruce"))) },
            [Site.Ridge] = new[] {
                new Task("1 larch with 4 rings", 1, w => Trees(w, p => Great(p) && Is(p, "larch")), Power.Larch),
                new Task("1 spruce with 4 rings", 1, w => Trees(w, p => Great(p) && Is(p, "spruce")), Power.Spruce),
                new Task("3 more trees with 4 rings each, of any kind", 3, w => Beside(w, ("larch", 1), ("spruce", 1))) },

            [Site.Mist] = new[] {
                new Task("5 trees with 4 rings each", 5, w => Trees(w, Great)),
                OneDay("on one day", MistDay, w => w.S.best) },
            [Site.Wall] = new[] {
                new Task("1 lime with 4 rings", 1, w => Trees(w, p => Great(p) && Is(p, "lime")), Power.Lime),
                new Task("4 more trees with 4 rings each, of any kind", 4, w => Beside(w, ("lime", 1))),
                OneDay("on one day", WallDay, w => w.S.best) },
            [Site.Court] = new[] {
                new Task("6 trees with 4 rings each", 6, w => Trees(w, Great)),
                OneDay("on one day of mist", CourtMist, w => w.S.bestMist),
                OneDay("on one day of glare", CourtGlare, w => w.S.bestGlare) },
        };
    }
}
