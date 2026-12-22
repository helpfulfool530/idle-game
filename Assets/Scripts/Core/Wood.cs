using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum Sky { Clear, Cloud, Rain, Heat }
    /// <summary>What a plant was short of today.</summary>
    public enum Short { Nothing, Light, Water, Leaves }

    [Serializable]
    public class Plant
    {
        /// <summary>Which kind, or -1 for an empty place. (Unity's JSON has no null.)</summary>
        public int kind = -1;
        public int age, water;
        public List<int> boons = new List<int>();

        public bool Here => kind >= 0;
        public Kind Kind => Kind.All[kind];
        public bool Has(int boon) => Here && boons.Contains(boon);
        public void Clear() { kind = -1; age = water = 0; boons.Clear(); }
        public void Set(int k, int a) { Clear(); kind = k; age = a; }
        public void Take(Plant p) { kind = p.kind; age = p.age; water = p.water; boons = new List<int>(p.boons); p.Clear(); }
    }

    /// <summary>One place in the wood: a tree, whatever grows beneath it, and the soil they share.</summary>
    [Serializable]
    public class Place
    {
        public Plant tree = new Plant(), under = new Plant();
        public int water = 20, rich, logs;
    }

    /// <summary>What one plant did today, for the picture to show.</summary>
    public struct Deed
    {
        public int Rays, Leaves, Drank, Made, Burnt;
        public Short Short;
    }

    [Serializable]
    public class WoodState
    {
        public List<Place> places = new List<Place>();
        public List<int> friends = new List<int>();
        public int day, years = 12, sugar = 12, seed, made, rolls;
        public bool freeSapling, over;
        /// <summary>A choice that waits: 0 none, 1 a boon for the plant at (offerPlace, offerUnder), 2 a friend.</summary>
        public int offer, offerPlace;
        public bool offerUnder;
        public List<int> choices = new List<int>();
    }

    /// <summary>
    /// The rules of one wood, from the first sapling to the great storm. Everything is counted in whole numbers.
    ///
    /// Each day the sun sends the same rays down on every place. Taller neighbours take some first, then the tree, then what grows
    /// beneath, and the last reach the ground. A leaf with a ray and a drink of water makes one sugar.
    /// </summary>
    public sealed class Wood
    {
        public const int SeasonDays = 5, YearDays = 4 * SeasonDays;
        public const int BaseHold = 40, RichHold = 6;
        static readonly int[] SunBySeason = { 9, 13, 9, 4 };
        static readonly int[] Burns = { 0, 1, 3, 6 };
        static readonly int[] Worth = { 0, 1, 3, 9 };

        public readonly WoodState S;
        /// <summary>Lasting help from the book: extra leaves, roots, and boons to choose from.</summary>
        public int MoreLeaves, MoreRoots, Choices = 3;
        public Func<int, bool> Known = k => k == 0;

        public Deed[] TreeDeeds = new Deed[0], UnderDeeds = new Deed[0];
        /// <summary>Rays that came down on each place, that neighbours took from it, and that reached the ground.</summary>
        public int[] Sun = new int[0], Overhung = new int[0], Ground = new int[0];
        public int MadeToday, BurntToday;

        public Wood(WoodState s) { S = s; Fit(); }

        void Fit()
        {
            int n = S.places.Count;
            TreeDeeds = new Deed[n]; UnderDeeds = new Deed[n];
            Sun = new int[n]; Overhung = new int[n]; Ground = new int[n];
        }

        public static Wood Begin(int places, int seed)
        {
            var s = new WoodState { seed = seed };
            for (int i = 0; i < places; i++) s.places.Add(new Place());
            return new Wood(s);
        }

        // ---------- the calendar ----------

        public int Year => S.day / YearDays;
        public int DayOfYear => S.day % YearDays;
        public Season Season => (Season)(DayOfYear / SeasonDays);
        public int DayOfSeason => DayOfYear % SeasonDays;
        /// <summary>Broad leaves are not yet open on the first two days of spring.</summary>
        public bool EarlySpring => Season == Season.Spring && DayOfSeason < 2;
        public Sky Now => SkyOn(S.day);

        public Sky SkyOn(int day)
        {
            int roll = Roll(day, 1, 100);
            switch ((Season)(day % YearDays / SeasonDays))
            {
                case Season.Spring: return roll < 40 ? Sky.Rain : roll < 60 ? Sky.Cloud : Sky.Clear;
                case Season.Summer: return roll < 20 ? Sky.Rain : roll < 32 ? Sky.Cloud : roll < 58 ? Sky.Heat : Sky.Clear;
                case Season.Autumn: return roll < 45 ? Sky.Rain : roll < 70 ? Sky.Cloud : Sky.Clear;
                default: return roll < 35 ? Sky.Rain : roll < 65 ? Sky.Cloud : Sky.Clear;
            }
        }

        int Roll(int a, int b, int below)
        {
            unchecked
            {
                uint h = (uint)S.seed * 2654435761u ^ (uint)a * 1597334677u ^ (uint)b * 3812015801u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (int)(h % (uint)below);
            }
        }

        // ---------- the plants ----------

        bool Friendly(int friend) => S.friends.Contains(friend);
        IEnumerable<int> Next(int i)
        {
            if (i > 0) yield return i - 1;
            if (i < S.places.Count - 1) yield return i + 1;
        }

        public int LeavesOf(Plant p) => !p.Here ? 0 : p.Kind.Leaves[p.age] + MoreLeaves + (p.Has(Boon.ManyLeaves) ? 4 : 0);
        public int RootsOf(Plant p) => !p.Here ? 0 : p.Kind.Roots[p.age] + MoreRoots + (p.Has(Boon.DeepRoots) ? 5 : 0);
        public int HoldOf(Place p) => BaseHold + RichHold * p.rich + (Friendly(Friend.Moss) ? 12 : 0);
        public int BurnOf(Plant p) => !p.Here || p.Has(Boon.SlowHeart) ? 0 : Math.Max(0, Burns[p.age] - (Friendly(Friend.Woodpecker) ? 1 : 0));
        int LetsOf(Plant p) => p.Kind.Lets + (p.Has(Boon.HighBranches) ? 3 : 0);
        int RankOf(Plant p) => !p.Here ? -1 : p.age * 20 + p.Kind.Height + (p.Has(Boon.TallTrunk) ? 10 : 0);

        public bool InLeaf(Plant p)
        {
            if (p.Kind.Evergreen) return true;
            if (Season == Season.Winter) return false;
            if (p.Has(Boon.EarlyLeaves) || p.Kind.Nature == Nature.EarlyLeaf && Season == Season.Spring) return true;
            return !EarlySpring && !(Season == Season.Autumn && DayOfSeason >= 3);
        }

        /// <summary>Rays a grown tree takes from above each lower neighbour.</summary>
        int ReachOf(Plant p) => !p.Here || p.age < Kind.Mature || !InLeaf(p) ? 0
            : (p.age == Kind.Ancient ? 3 : 2) + (p.Kind.Nature == Nature.DeepShade ? 2 : 0) + (p.Has(Boon.WideBranches) ? 2 : 0);

        // ---------- a day ----------

        public int Rays(Sky sky) => Math.Max(1, SunBySeason[(int)Season] + (sky == Sky.Cloud ? -3 : sky == Sky.Rain ? -4 : sky == Sky.Heat ? 2 : 0));

        /// <summary>Lives one day: rain, light, water, sugar, and whatever the season brings at its end.</summary>
        public void Day()
        {
            if (S.over || S.offer != 0) return;
            int n = S.places.Count;
            if (Sun.Length != n) Fit();
            var sky = Now;
            int rays = Rays(sky), bright = Rays(Sky.Clear);
            MadeToday = BurntToday = 0;

            var above = new int[n]; // rays each tree takes over its neighbours
            for (int i = 0; i < n; i++)
            {
                var p = S.places[i];
                p.water = Math.Min(HoldOf(p), p.water + 3 + p.rich + (sky == Sky.Rain ? 22 : 0) + (p.tree.Has(Boon.DeepRoots) ? 4 : 0) + (p.under.Has(Boon.DeepRoots) ? 4 : 0));
                if (sky == Sky.Heat) p.water = Math.Max(0, p.water - 5);
                Sun[i] = rays;
                int left = rays;
                foreach (int j in Next(i))
                {
                    var big = S.places[j].tree;
                    if (RankOf(big) <= RankOf(p.tree)) continue;
                    int taken = Math.Min(left, ReachOf(big));
                    above[j] += taken;
                    left -= taken;
                }
                Overhung[i] = rays - left;
            }

            for (int i = 0; i < n; i++)
            {
                var p = S.places[i];
                int left = Sun[i] - Overhung[i];
                TreeDeeds[i] = UnderDeeds[i] = default;
                if (p.tree.Here)
                {
                    int open = InLeaf(p.tree) ? LeavesOf(p.tree) : 0;
                    int own = Math.Min(open, Math.Max(0, left - (open > 0 ? LetsOf(p.tree) : 0)));
                    int lit = Math.Min(open, own + above[i]);
                    if (p.tree.Kind.Nature == Nature.RainLover && open > 0) lit = Math.Min(open, lit + Math.Max(0, bright - rays));
                    left -= own;
                    TreeDeeds[i] = Work(i, p.tree, open, lit, Overhung[i] > 0);
                }
                if (p.under.Here)
                {
                    int open = InLeaf(p.under) ? LeavesOf(p.under) : 0, lit = Math.Min(open, left);
                    left -= lit;
                    UnderDeeds[i] = Work(i, p.under, open, lit, p.tree.Here);
                }
                Ground[i] = left;
                if (Friendly(Friend.Ferns) && Season != Season.Winter && left > 0) { int m = Math.Min(3, left); MadeToday += m; left -= m; }
                if (Friendly(Friend.Bluebells) && EarlySpring && p.tree.Here && !p.tree.Kind.Evergreen) MadeToday += Math.Min(6, left);
            }
            if (Friendly(Friend.Fungus)) BurntToday += 3;
            S.made += MadeToday;
            S.sugar = Math.Max(0, S.sugar + MadeToday - BurntToday);

            if (Season == Season.Autumn && DayOfSeason == SeasonDays - 1) LeafFall();
            S.day++;
            if (Year >= S.years) { S.over = true; return; }
            if (DayOfYear == 0) NewYear();
        }

        Deed Work(int i, Plant p, int open, int lit, bool shaded)
        {
            var d = new Deed { Rays = lit, Leaves = open, Burnt = BurnOf(p) };
            bool waxed = p.Has(Boon.WaxedLeaves);
            int need = Math.Min(waxed ? (lit + 1) / 2 : lit, RootsOf(p));
            d.Drank = Drink(i, p, need);
            int works = Math.Min(lit, waxed ? d.Drank * 2 : d.Drank);
            int made = works;
            if (works > 0)
            {
                if (p.Kind.Nature == Nature.ShadeWorker && shaded) made += works;
                if (p.Has(Boon.ShadeLeaves) && lit * 2 <= open) made += 4;
                if (p.Kind.Nature == Nature.Hospitable && p.age >= Kind.Young) made += S.friends.Count * p.age;
                foreach (int j in Next(i))
                {
                    var q = S.places[j].tree;
                    if (q.Here && q.Kind.Nature == Nature.Nitrogen && q.age >= Kind.Young) made += 1 + q.age;
                }
                if (ReferenceEquals(p, S.places[i].under) && S.places[i].tree.Has(Boon.HighBranches)) made += 3;
            }
            d.Made = made;
            d.Short = open == 0 ? Short.Nothing : works < lit ? Short.Water : lit < open ? Short.Light : Short.Leaves;
            MadeToday += made;
            BurntToday += d.Burnt;
            return d;
        }

        int Drink(int i, Plant p, int need)
        {
            int got = Sip(S.places[i], need);
            if (got < need && p.Has(Boon.WideRoots)) foreach (int j in Next(i)) got += Sip(S.places[j], need - got);
            if (got < need && Friendly(Friend.Fungus))
                for (int j = 0; j < S.places.Count && got < need; j++) got += Sip(S.places[j], need - got);
            if (!p.Has(Boon.StoutTrunk)) return got;
            int stored = Math.Min(p.water, need - got);
            p.water -= stored;
            got += stored;
            if (S.places[i].water > 10) { int fill = Math.Min(30 - p.water, Math.Min(6, S.places[i].water - 10)); p.water += fill; S.places[i].water -= fill; }
            return got;
        }

        static int Sip(Place p, int want)
        {
            int got = Math.Min(p.water, Math.Max(0, want));
            p.water -= got;
            return got;
        }

        // ---------- the turning year ----------

        void LeafFall()
        {
            for (int i = 0; i < S.places.Count; i++)
            {
                var t = S.places[i].tree;
                if (!t.Here) continue;
                if (t.Kind.Nature == Nature.Litter && t.age >= Kind.Young)
                {
                    Enrich(i);
                    foreach (int j in Next(i)) Enrich(j);
                }
                if (Friendly(Friend.Worms) && !t.Kind.Evergreen && t.age >= Kind.Young) Enrich(i);
            }
            for (int i = 0; i < S.places.Count; i++)
                foreach (var p in new[] { S.places[i].tree, S.places[i].under })
                {
                    if (p.Has(Boon.FarSeeds)) Sprout(p.kind);
                    if (p.Here && p.age >= Kind.Mature && p.Kind.Nature == Nature.Berries) Sprout(-1);
                }
            if (Friendly(Friend.Jay)) Sprout(Kind.Find("oak"));
        }

        void Enrich(int i) => S.places[i].rich = Math.Min(8, S.places[i].rich + 1);

        /// <summary>A sapling comes up by itself, in the first open place or else beneath a tree.</summary>
        void Sprout(int kind)
        {
            if (kind < 0)
            {
                var known = new List<int>();
                for (int k = 0; k < Kind.All.Count; k++) if (Known(k)) known.Add(k);
                kind = known[Roll(S.day, 77 + S.rolls++, known.Count)];
            }
            int n = S.places.Count, from = Roll(S.day, 50 + S.rolls++, n);
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < n; k++)
                {
                    int i = (from + k) % n;
                    var p = S.places[i];
                    if (pass == 0 && !p.tree.Here && !Kind.All[kind].UnderOnly) { p.tree.Set(kind, Kind.Sapling); return; }
                    if (pass == 1 && p.tree.Here && !p.under.Here) { p.under.Set(kind, Kind.Sapling); return; }
                }
        }

        void NewYear()
        {
            if (Friendly(Friend.Bees)) S.freeSapling = true;
            var left = new List<int>();
            for (int f = 0; f < Friend.All.Count; f++) if (!Friendly(f)) left.Add(f);
            Offer(2, left);
        }

        void Offer(int what, List<int> from)
        {
            S.choices.Clear();
            for (int c = 0; c < Choices && from.Count > 0; c++)
            {
                int at = Roll(S.day, 200 + S.rolls++, from.Count);
                S.choices.Add(from[at]);
                from.RemoveAt(at);
            }
            S.offer = S.choices.Count > 0 ? what : 0;
        }

        // ---------- what the player does ----------

        public int Count
        {
            get
            {
                int n = 0;
                foreach (var p in S.places) n += (p.tree.Here ? 1 : 0) + (p.under.Here ? 1 : 0);
                return n;
            }
        }

        public Plant At(int place, bool under) => under ? S.places[place].under : S.places[place].tree;

        public int SowCost(int kind) => S.freeSapling ? 0 : Kind.All[kind].Cost[0] + 3 * Count;

        public bool CanSow(int kind, int place, bool under)
            => !S.over && Known(kind) && !At(place, under).Here && (under ? S.places[place].tree.Here : !Kind.All[kind].UnderOnly) && S.sugar >= SowCost(kind);

        public bool Sow(int kind, int place, bool under)
        {
            if (!CanSow(kind, place, under)) return false;
            S.sugar -= SowCost(kind);
            S.freeSapling = false;
            At(place, under).Set(kind, Kind.Sapling);
            return true;
        }

        public int GrowCost(Plant p) => Math.Max(1, p.Kind.Cost[p.age + 1] - (p.age == 0 && Friendly(Friend.Owl) ? 6 : 0));

        /// <summary>Under another tree there is room to wait, but not to grow up, unless the plant belongs there.</summary>
        public bool Waits(int place, bool under)
        {
            var p = At(place, under);
            return under && p.age >= Kind.Young && !p.Kind.UnderOnly && p.Kind.Nature != Nature.ShadeWorker;
        }

        public bool CanGrow(int place, bool under)
        {
            var p = At(place, under);
            return !S.over && S.offer == 0 && p.Here && p.age < Kind.Ancient && !Waits(place, under) && S.sugar >= GrowCost(p);
        }

        public bool Grow(int place, bool under)
        {
            if (!CanGrow(place, under)) return false;
            var p = At(place, under);
            S.sugar -= GrowCost(p);
            p.age++;
            var open = new List<int>();
            for (int b = 0; b < Boon.All.Count; b++)
            {
                if (p.boons.Contains(b)) continue;
                if (b == Boon.EarlyLeaves && p.Kind.Evergreen) continue;
                if (under && (b == Boon.WideBranches || b == Boon.HighBranches || b == Boon.TallTrunk)) continue;
                open.Add(b);
            }
            Offer(1, open);
            S.offerPlace = place;
            S.offerUnder = under;
            return true;
        }

        public bool Choose(int index)
        {
            if (S.offer == 0 || index < 0 || index >= S.choices.Count) return false;
            if (S.offer == 1) At(S.offerPlace, S.offerUnder).boons.Add(S.choices[index]);
            else S.friends.Add(S.choices[index]);
            S.offer = 0;
            S.choices.Clear();
            return true;
        }

        /// <summary>Lets a tree fall. It feeds the soil, and what waited beneath it has the light.</summary>
        public bool Fell(int place)
        {
            var p = S.places[place];
            if (S.over || S.offer != 0 || !p.tree.Here) return false;
            if (p.tree.age >= Kind.Young) p.logs += p.tree.age;
            for (int k = 0; k < p.tree.age; k++) Enrich(place);
            p.tree.Clear();
            if (p.under.Here && !p.under.Kind.UnderOnly) p.tree.Take(p.under);
            return true;
        }

        // ---------- the great storm ----------

        /// <summary>Black earth this wood would leave if it fell now.</summary>
        public int BlackEarth
        {
            get
            {
                int earth = 0, logs = 0;
                foreach (var p in S.places)
                {
                    if (p.tree.Here) earth += Worth[p.tree.age];
                    if (p.under.Here) earth += Worth[p.under.age];
                    logs += p.logs;
                }
                return earth * (Friendly(Friend.Beetles) ? 2 : 1) + logs * (Friendly(Friend.Beetles) ? 2 : 1) + S.friends.Count;
            }
        }

        /// <summary>The five marks of an old growth forest, as foresters count them.</summary>
        public (string words, int have, int want)[] Marks()
        {
            var kinds = new HashSet<int>();
            int ancient = 0, below = 0, logs = 0;
            foreach (var p in S.places)
            {
                foreach (var q in new[] { p.tree, p.under })
                {
                    if (!q.Here) continue;
                    kinds.Add(q.kind);
                    if (q.age == Kind.Ancient) ancient++;
                }
                if (p.under.Here && p.under.age >= Kind.Young) below++;
                if (p.logs > 0) logs++;
            }
            return new[] { ("kinds of tree", kinds.Count, 6), ("ancient trees", ancient, 4), ("trees beneath the trees", below, 3), ("places with fallen wood", logs, 2), ("friends", S.friends.Count, 8) };
        }

        public bool OldGrowth
        {
            get
            {
                foreach (var m in Marks()) if (m.have < m.want) return false;
                return true;
            }
        }
    }
}
