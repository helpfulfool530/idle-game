using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum Sky { Clear, Cloud, Rain, Heat }
    /// <summary>What the almanac says of a year.</summary>
    public enum Omen { Fair, Dry, Wet, Mild, Late }
    /// <summary>What a plant was short of today.</summary>
    public enum Short { Nothing, Light, Water, Leaves, Branches, Roots }

    [Serializable]
    public class Plant
    {
        /// <summary>Which kind, or -1 for an empty place. (Unity's JSON has no null.)</summary>
        public int kind = -1;
        public int age, water;
        /// <summary>How often each part has grown (leaves, branches, roots, trunk), and how great it has become.</summary>
        public int[] parts = new int[4], size = new int[4];
        public List<int> boons = new List<int>();

        public bool Here => kind >= 0;
        public Kind Kind => Kind.All[kind];
        public bool Has(int boon) => Here && boons.Contains(boon);
        public int Growths => parts[0] + parts[1] + parts[2] + parts[3];
        public void Clear() { kind = -1; age = water = 0; parts = new int[4]; size = new int[4]; boons.Clear(); }
        public void Set(int k) { Clear(); kind = k; for (int i = 0; i < 3; i++) size[i] = Kind.First[i]; }
        public void Take(Plant p) { kind = p.kind; age = p.age; water = p.water; parts = (int[])p.parts.Clone(); size = (int[])p.size.Clone(); boons = new List<int>(p.boons); p.Clear(); }
    }

    /// <summary>One place in the wood: a tree, whatever grows beneath it, and the soil they share.</summary>
    [Serializable]
    public class Place
    {
        public Plant tree = new Plant(), under = new Plant();
        /// <summary>Whether it has been cleared for planting. Tall trees beside it may use its light either way.</summary>
        public bool open;
        public int water = 40, rich, logs;
    }

    /// <summary>What one plant did today, for the picture to show.</summary>
    [Serializable]
    public struct Deed
    {
        /// <summary>Rays above it that it could have had, rays its branches reached, leaves that were open, rays caught.</summary>
        public int Light, Reached, Leaves, Caught;
        public int Drank, Made, Burnt;
        public Short Short;
    }

    [Serializable]
    public class WoodState
    {
        public List<Place> places = new List<Place>();
        public List<int> friends = new List<int>();
        public int day, years = 8, sugar = 40, seed, made, rolls, lessonDay = -20;
        public bool freeSapling, over;
        /// <summary>What was done yesterday, so that a book opened again still shows it.</summary>
        public Deed[] treeDeeds = new Deed[0], underDeeds = new Deed[0];
        public int madeToday, burntToday;
        /// <summary>Whether an autumn gale has already broken a limb from the greatest tree.</summary>
        public bool gale;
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
        public const int BaseHold = 80, RichHold = 8, Richest = 8, MostGrowths = 16, LateGift = 13;
        /// <summary>Growths, of any parts, that bring a plant to each age.</summary>
        public static readonly int[] AgeAt = { 0, 2, 5, 9 };
        static readonly int[] Gains = { 3, 4, 6, 8 };
        static readonly int[] SunBySeason = { 24, 32, 24, 10 };
        static readonly int[] Worth = { 0, 1, 3, 8 };

        public readonly WoodState S;
        /// <summary>Lasting help from the book: sugar from every plant at work, dew in every place, and cards to choose from.</summary>
        public int MoreSugar, MoreDew, Choices = 3;
        public bool CheapClearing;
        public Func<int, bool> Known = k => k == 0;

        public Deed[] TreeDeeds => S.treeDeeds;
        public Deed[] UnderDeeds => S.underDeeds;
        /// <summary>Rays that came down on each place, that neighbours took from it, and that reached the ground.</summary>
        public int[] Sun = new int[0], Overhung = new int[0], Ground = new int[0];
        public int MadeToday { get => S.madeToday; private set => S.madeToday = value; }
        public int BurntToday { get => S.burntToday; private set => S.burntToday = value; }
        /// <summary>The place where the gale threw down a limb today, or -1.</summary>
        public int Limb { get; private set; } = -1;

        public Wood(WoodState s) { S = s; Fit(); }

        void Fit()
        {
            int n = S.places.Count;
            if (S.treeDeeds?.Length != n || S.underDeeds?.Length != n) { S.treeDeeds = new Deed[n]; S.underDeeds = new Deed[n]; }
            Sun = new int[n]; Overhung = new int[n]; Ground = new int[n];
        }

        public const int Places = 7;
        /// <summary>The order in which the places of a new wood are cleared: the middle one first.</summary>
        static readonly int[] Outward = { 3, 2, 4, 1, 5, 0, 6 };
        /// <summary>Sugar to clear one more place, by how many are clear already.</summary>
        static readonly int[] Clearing = { 0, 45, 110, 320, 700, 1200, 1900 };

        public static Wood Begin(int open, int seed)
        {
            var s = new WoodState { seed = seed };
            for (int i = 0; i < Places; i++) s.places.Add(new Place());
            for (int i = 0; i < open; i++) s.places[Outward[i]].open = true;
            return new Wood(s);
        }

        // ---------- the calendar ----------

        public int Year => S.day / YearDays;
        public int DayOfYear => S.day % YearDays;
        public Season Season => (Season)(DayOfYear / SeasonDays);
        public int DayOfSeason => DayOfYear % SeasonDays;
        /// <summary>Broad leaves are not yet open on the first two days of spring, or four when the frost stays late.</summary>
        public bool EarlySpring => Season == Season.Spring && DayOfSeason < (Omen == Omen.Late ? 4 : 2);
        public Sky Now => SkyOn(S.day);
        public Omen Omen => OmenOf(Year);
        /// <summary>The first two years are fair, so that a new wood can take hold.</summary>
        public Omen OmenOf(int year)
        {
            int roll = Roll(year, 9, 10);
            return year < 2 || roll < 4 ? Omen.Fair : roll < 6 ? Omen.Dry : roll < 8 ? Omen.Wet : roll < 9 ? Omen.Mild : Omen.Late;
        }

        public Sky SkyOn(int day)
        {
            int roll = Roll(day, 1, 100);
            var omen = OmenOf(day / YearDays);
            if (omen == Omen.Dry) roll = Math.Min(99, roll + 22);
            if (omen == Omen.Wet) roll = Math.Max(0, roll - 22);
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

        public int LeavesOf(Plant p) => !p.Here ? 0 : p.size[(int)Part.Leaves] + (p.Has(Boon.ManyLeaves) ? Boon.Catches : 0);
        public int BranchesOf(Plant p) => !p.Here ? 0 : p.size[(int)Part.Branches] + (p.Has(Boon.WideBranches) ? Boon.Reaches : 0);
        public int RootsOf(Plant p) => !p.Here ? 0 : p.size[(int)Part.Roots] + (p.Has(Boon.DeepRoots) ? Boon.Draws : 0);
        /// <summary>Water the trunk can put by for dry days.</summary>
        public int StoreOf(Plant p) => !p.Here ? 0 : p.size[(int)Part.Trunk] + (p.Has(Boon.StoutTrunk) ? Boon.Stores : 0);
        /// <summary>What one more growth would add. The older the tree, the more.</summary>
        public int GainOf(Plant p, Part part) => part == Part.Trunk ? 12 + 6 * p.age : Gains[p.age] + p.Kind.Adds[(int)part];
        public int HoldOf(Place p) => BaseHold + RichHold * p.rich + (Friendly(Friend.Moss) ? Friend.MossHolds : 0);
/// <summary>Sugar it burns each day to stay alive. A tree without leaves sleeps.</summary>
        public int BurnOf(Plant p)
        {
            if (!p.Here || p.Has(Boon.SlowHeart) || !InLeaf(p)) return 0;
            int burn = (LeavesOf(p) + BranchesOf(p) + RootsOf(p)) / (p.Kind.Frugal ? 18 : 9);
            return Math.Max(0, burn - (p.age > Kind.Sapling && Friendly(Friend.Woodpecker) ? 1 : 0));
        }
        int LetsOf(Plant p) => p.Kind.Lets + (p.Has(Boon.HighBranches) ? Boon.Lets : 0);
        /// <summary>The taller of two trees takes light from above the other.</summary>
        public int HeightOf(Plant p) => !p.Here ? 0 : 6 * p.age + 3 * p.parts[(int)Part.Trunk] + p.Kind.Height + (p.Has(Boon.TallTrunk) ? 100 : 0);

        public bool InLeaf(Plant p)
        {
            if (p.Kind.Evergreen) return true;
            if (Season == Season.Winter) return false;
            if (p.Has(Boon.EarlyLeaves) || p.Kind.Nature == Nature.EarlyLeaf && Season == Season.Spring) return true;
            return !EarlySpring && !(Season == Season.Autumn && DayOfSeason >= 3);
        }

        /// <summary>The most a grown tree can take from above each lower neighbour.</summary>
        int OverhangOf(Plant p) => !p.Here || p.age < Kind.Mature || !InLeaf(p) ? 0
            : (p.age == Kind.Ancient ? 9 : 6) + (p.Kind.Nature == Nature.DeepShade ? 4 : 0) + (p.Has(Boon.WideBranches) ? 6 : 0);

        // ---------- a day ----------

        public int Rays(Sky sky) => Math.Max(1, SunBySeason[(int)Season] + (Omen == Omen.Mild && Season == Season.Winter ? 8 : 0) + (sky == Sky.Cloud ? -6 : sky == Sky.Rain ? -8 : sky == Sky.Heat ? 4 : 0));

        /// <summary>Lives one day: rain, light, water, sugar, and whatever the season brings at its end.</summary>
        public void Day()
        {
            if (S.over || S.offer != 0) return;
            int n = S.places.Count;
            if (Sun.Length != n) Fit();
            var sky = Now;
            int rays = Rays(sky), bright = Rays(Sky.Clear);
            MadeToday = BurntToday = 0;
            Limb = -1;

            for (int i = 0; i < n; i++)
            {
                var p = S.places[i];
                p.water = Math.Min(HoldOf(p), p.water + 9 + MoreDew + (sky == Sky.Rain ? 50 : 0) + (p.tree.Has(Boon.DeepRoots) ? Boon.Brings : 0) + (p.under.Has(Boon.DeepRoots) ? Boon.Brings : 0));
                if (sky == Sky.Heat) p.water = Math.Max(0, p.water - 8);
                Sun[i] = rays;
                Overhung[i] = 0;
            }
            // Tall trees with branches to spare take light from above their lower neighbours, the tallest first.
            var order = new List<int>();
            for (int i = 0; i < n; i++) if (OverhangOf(S.places[i].tree) > 0) order.Add(i);
            order.Sort((a, b) => HeightOf(S.places[b].tree) != HeightOf(S.places[a].tree) ? HeightOf(S.places[b].tree) - HeightOf(S.places[a].tree) : a - b);
            var above = new int[n];
            foreach (int i in order)
            {
                var big = S.places[i].tree;
                int spare = Math.Min(LeavesOf(big), BranchesOf(big)) - Math.Max(0, rays - Overhung[i] - LetsOf(big));
                foreach (int j in Next(i))
                {
                    if (spare <= 0) break;
                    if (HeightOf(S.places[j].tree) >= HeightOf(big)) continue;
                    int taken = Math.Min(spare, Math.Min(rays - Overhung[j], OverhangOf(big)));
                    above[i] += taken; Overhung[j] += taken; spare -= taken;
                }
            }

            for (int i = 0; i < n; i++)
            {
                var p = S.places[i];
                int left = Sun[i] - Overhung[i];
                TreeDeeds[i] = UnderDeeds[i] = default;
                if (p.tree.Here)
                {
                    int open = InLeaf(p.tree) ? LeavesOf(p.tree) : 0, light = open > 0 ? Math.Max(0, left - LetsOf(p.tree)) : 0;
                    int reached = Math.Min(light + above[i], BranchesOf(p.tree)), caught = Math.Min(open, reached);
                    left -= Math.Max(0, Math.Min(light, caught - above[i]));
                    if (p.tree.Kind.Nature == Nature.RainLover && open > 0) { light += bright - Math.Min(bright, rays); reached = Math.Min(light + above[i], BranchesOf(p.tree)); caught = Math.Min(open, reached); }
                    TreeDeeds[i] = Work(i, p.tree, light + above[i], reached, open, caught, Overhung[i] > 0);
                }
                if (p.under.Here)
                {
                    int open = InLeaf(p.under) ? LeavesOf(p.under) : 0, reached = Math.Min(left, BranchesOf(p.under)), caught = Math.Min(open, reached);
                    UnderDeeds[i] = Work(i, p.under, left, reached, open, caught, p.tree.Here);
                    left -= caught;
                }
                Ground[i] = left;
                if (Friendly(Friend.Ferns) && Season != Season.Winter && left > 0) { int m = Math.Min(Friend.FernsGive, left); MadeToday += m; left -= m; }
                if (Friendly(Friend.Bluebells) && EarlySpring && p.tree.Here && !p.tree.Kind.Evergreen) MadeToday += Math.Min(Friend.BluebellsGive, left);
            }
            if (Friendly(Friend.Fungus)) BurntToday += Friend.FungusTakes;
            if (S.sugar < 20) BurntToday = Math.Min(BurntToday, MadeToday / 2); // when the store is low, all live on less
            S.made += MadeToday;
            S.sugar = Math.Max(0, S.sugar + MadeToday - BurntToday);

            if (Season == Season.Autumn && DayOfSeason == 2 && Year >= GaleYear && !S.gale) Gale();
            if (Season == Season.Autumn && DayOfSeason == SeasonDays - 1) LeafFall();
            S.day++;
            if (Year >= S.years) { S.over = true; return; }
            if (DayOfYear == 0) NewYear();
        }

        /// <summary>Sugar a day for each other kind that stands beside, above or beneath a plant. Mixed woods grow better.</summary>
        public const int Company = 2;
        public int CompanyOf(int place, Plant p)
        {
            var here = S.places[place];
            Plant a = place > 0 ? S.places[place - 1].tree : null, b = place < S.places.Count - 1 ? S.places[place + 1].tree : null, c = ReferenceEquals(p, here.tree) ? here.under : here.tree;
            int A = a != null && a.kind != p.kind ? a.kind : -1, B = b != null && b.kind != p.kind ? b.kind : -1, C = c.kind != p.kind ? c.kind : -1;
            return (A >= 0 ? 1 : 0) + (B >= 0 && B != A ? 1 : 0) + (C >= 0 && C != A && C != B ? 1 : 0);
        }

        Deed Work(int i, Plant p, int light, int reached, int open, int caught, bool shaded)
        {
            var d = new Deed { Light = light, Reached = reached, Leaves = open, Caught = caught, Burnt = BurnOf(p) };
            bool waxed = p.Has(Boon.WaxedLeaves);
            int need = waxed ? (caught + 1) / 2 : caught, draw = Math.Min(need, RootsOf(p));
            d.Drank = Drink(i, p, draw, need);
            int works = Math.Min(caught, waxed ? d.Drank * 2 : d.Drank);
            int made = works;
            if (works > 0)
            {
                if (p.Kind.Nature == Nature.ShadeWorker && shaded) made += works;
                if (p.Has(Boon.ShadeLeaves) && caught * 2 <= open) made += Boon.ShadeGives;
                made += MoreSugar + (S.places[i].rich + 1) / 2;
                if (p.Kind.Nature == Nature.Hospitable && p.age >= Kind.Mature) made += p.age == Kind.Ancient ? 2 * S.friends.Count : S.friends.Count;
                made += Company * CompanyOf(i, p);
                foreach (int j in Next(i))
                {
                    var q = S.places[j].tree;
                    if (q.Here && q.Kind.Nature == Nature.Nitrogen && q.age >= Kind.Young) made += Kind.AlderGives(q.age);
                }
                if (ReferenceEquals(p, S.places[i].under) && S.places[i].tree.Has(Boon.HighBranches)) made += Boon.BelowGives;
            }
            d.Made = made;
            d.Short = open == 0 ? Short.Nothing
                : works < caught ? (draw < need && d.Drank >= draw ? Short.Roots : Short.Water)
                : light <= Math.Min(open, BranchesOf(p)) ? Short.Light
                : open <= BranchesOf(p) ? Short.Leaves : Short.Branches;
            MadeToday += made;
            BurntToday += d.Burnt;
            return d;
        }

        int Drink(int i, Plant p, int draw, int need)
        {
            int got = Sip(S.places[i], draw);
            if (got < draw && p.Has(Boon.WideRoots)) foreach (int j in Next(i)) got += Sip(S.places[j], draw - got);
            if (got < draw && Friendly(Friend.Fungus))
                for (int j = 0; j < S.places.Count && got < draw; j++) got += Sip(S.places[j], draw - got);
            int store = StoreOf(p);
            if (store == 0) return got;
            int stored = Math.Min(p.water, need - got);
            p.water -= stored;
            got += stored;
            int fill = Math.Min(store - p.water, Math.Min(8, S.places[i].water - 20));
            if (fill > 0) { p.water += fill; S.places[i].water -= fill; }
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

        const int GaleYear = 3;

        /// <summary>Once in a wood, an autumn gale breaks a great limb. The tree lives on, and the limb feeds the soil.</summary>
        void Gale()
        {
            int at = -1;
            for (int i = 0; i < S.places.Count; i++)
                if (S.places[i].tree.Here && S.places[i].tree.age >= Kind.Mature && (at < 0 || S.places[i].tree.Growths > S.places[at].tree.Growths)) at = i;
            if (at < 0) return;
            S.gale = true;
            S.places[at].logs++;
            Enrich(at);
            Limb = at;
        }

        void Enrich(int i) => S.places[i].rich = Math.Min(Richest, S.places[i].rich + 1);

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
                    if (pass == 0 && p.open && !p.tree.Here && !Kind.All[kind].UnderOnly) { p.tree.Set(kind); return; }
                    if (pass == 1 && p.tree.Here && !p.under.Here) { p.under.Set(kind); return; }
                }
        }

        void NewYear()
        {
            if (Friendly(Friend.Bees)) S.freeSapling = true;
            OfferFriend();
        }

        public void OfferFriend()
        {
            var left = new List<int>();
            for (int f = 0; f < Friend.All.Count; f++) if (!Friendly(f)) left.Add(f);
            Offer(2, left);
        }

        /// <summary>A young tree that stood through the last storm.</summary>
        public void Plant(int kind)
        {
            foreach (int i in Outward)
            {
                var p = S.places[i];
                if (!p.open || p.tree.Here) continue;
                p.tree.Set(kind);
                foreach (var part in new[] { Part.Leaves, Part.Branches, Part.Roots }) { p.tree.size[(int)part] += GainOf(p.tree, part); p.tree.parts[(int)part]++; }
                p.tree.age = Kind.Young;
                return;
            }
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

        public int OpenPlaces { get { int n = 0; foreach (var p in S.places) if (p.open) n++; return n; } }
        public int OpenCost => Clearing[Math.Min(OpenPlaces, Places - 1)] / (CheapClearing ? 2 : 1);
        /// <summary>A wood grows from its edge: only the wild ground next to a clear place can be cleared.</summary>
        public bool AtEdge(int place)
        {
            if (S.places[place].open) return false;
            foreach (int j in Next(place)) if (S.places[j].open) return true;
            return false;
        }
        public bool CanOpen(int place) => !S.over && AtEdge(place) && S.sugar >= OpenCost;
        public bool Open(int place)
        {
            if (!CanOpen(place)) return false;
            S.sugar -= OpenCost;
            return S.places[place].open = true;
        }

        public Plant At(int place, bool under) => under ? S.places[place].under : S.places[place].tree;

        /// <summary>Whatever befalls, one seed is always left.</summary>
        public int SowCost(int kind) => S.freeSapling || Count == 0 ? 0 : (int)(Base * (Kind.All[kind].Price + 6 * Count));

        public bool CanSow(int kind, int place, bool under)
            => !S.over && S.places[place].open && Known(kind) && !At(place, under).Here && (under ? S.places[place].tree.Here : !Kind.All[kind].UnderOnly) && S.sugar >= SowCost(kind);

        public bool Sow(int kind, int place, bool under)
        {
            if (!CanSow(kind, place, under)) return false;
            S.sugar -= SowCost(kind);
            S.freeSapling = false;
            At(place, under).Set(kind);
            return true;
        }

        /// <summary>Each growth costs more than the last. Plain wood is half the price of living parts.</summary>
        public int GrowCost(Plant p, Part part)
        {
            double cost = Base * p.Kind.Price * Math.Pow(Dearer, p.Growths);
            if (part == Part.Trunk) cost /= 2;
            if (p.age == Kind.Sapling && Friendly(Friend.Owl)) cost /= 2;
            return Math.Max(1, (int)Math.Round(cost));
        }
        public static double Dearer = 1.42, Base = 1.3;

        /// <summary>Under another tree there is room to wait, but not to grow up, unless the plant belongs there.</summary>
        public bool Waits(int place, bool under)
        {
            var p = At(place, under);
            return under && p.Here && p.Growths >= AgeAt[Kind.Mature] - 1 && !p.Kind.Frugal;
        }

        public bool CanGrow(int place, bool under, Part part)
        {
            var p = At(place, under);
            return !S.over && S.offer == 0 && p.Here && p.Growths < MostGrowths && !Waits(place, under) && S.sugar >= GrowCost(p, part);
        }

        /// <summary>Grows one part. When that brings the plant to a new age, a boon may be chosen.</summary>
        public bool Grow(int place, bool under, Part part)
        {
            if (!CanGrow(place, under, part)) return false;
            var p = At(place, under);
            S.sugar -= GrowCost(p, part);
            p.size[(int)part] += GainOf(p, part);
            p.parts[(int)part]++;
            bool aged = p.age < Kind.Ancient && p.Growths == AgeAt[p.age + 1];
            if (aged) p.age++;
            // Beneath a tree, only what grows up there has a boon to give. A standing tree gives one at each age and one more late in life.
            if (under ? !aged || p.age < Kind.Mature : !aged && p.Growths != LateGift) return true;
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
            else { S.friends.Add(S.choices[index]); if (S.choices[index] == Friend.Bees) S.freeSapling = true; }
            S.offer = 0;
            S.choices.Clear();
            return true;
        }

        /// <summary>Lets a plant fall. It feeds the soil, and what waited beneath a tree has the light.</summary>
        public bool Fell(int place, bool under)
        {
            var p = S.places[place];
            var q = At(place, under);
            if (S.over || S.offer != 0 || !q.Here) return false;
            p.logs += q.age;
            for (int k = 0; k < q.age; k++) Enrich(place);
            q.Clear();
            if (!under && p.under.Here && !p.under.Kind.UnderOnly) p.tree.Take(p.under);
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
                    foreach (var q in new[] { p.tree, p.under }) if (q.Here) earth += Worth[q.age];
                    logs += p.logs;
                }
                return earth + logs * (Friendly(Friend.Beetles) ? 2 : 1) + S.friends.Count + 5 * MarksMet + S.made / 500;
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
            return new[] { ("kinds of tree", kinds.Count, 8), ("ancient trees", ancient, 5), ("trees beneath the trees", below, 4), ("places with fallen wood", logs, 2), ("friends", S.friends.Count, 7) };
        }

        public int MarksMet { get { int n = 0; foreach (var m in Marks()) if (m.have >= m.want) n++; return n; } }
        public bool OldGrowth => MarksMet == 5;

        /// <summary>The kind of the greatest tree that stands, or -1.</summary>
        public int Greatest()
        {
            int kind = -1, most = -1;
            foreach (var p in S.places) if (p.tree.Here && p.tree.Growths > most) { most = p.tree.Growths; kind = p.tree.kind; }
            return kind;
        }
    }
}
