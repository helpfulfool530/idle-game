using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum Sky { Clear, Cloud, Rain, Heat }
    /// <summary>What the almanac says of a year.</summary>
    public enum Omen { Fair, Dry, Wet, Mild, Late }
    /// <summary>What a plant was short of today.</summary>
    public enum Short { Nothing, Light, Water, Leaves, Branches, Roots, Trunk }

    [Serializable]
    public class Plant
    {
        /// <summary>Which kind, or -1 for an empty place. (Unity's JSON has no null.)</summary>
        public int kind = -1;
        public int age, water;
        /// <summary>How often each part has grown (leaves, branches, roots, trunk), and how great the first three have become. The trunk grows by rings.</summary>
        public int[] parts = new int[4], size = new int[4];
        public List<int> boons = new List<int>();
        /// <summary>Sugar that cut boughs have put into the trunk, towards its next ring.</summary>
        public int laid;
        /// <summary>The season in which it was last cut back, counted from one, or 0. A cut has to heal until the next.</summary>
        public int cut;

        public bool Here => kind >= 0;
        public Kind Kind => Kind.All[kind];
        public bool Has(int boon) => Here && boons.Contains(boon);
        public int Growths => parts[0] + parts[1] + parts[2] + parts[3];
        /// <summary>Growths of the parts that work: leaves, branches and roots.</summary>
        public int Living => parts[0] + parts[1] + parts[2];
        public int Rings => parts[(int)Part.Trunk];
        public void Clear() { kind = -1; age = water = laid = cut = 0; parts = new int[4]; size = new int[4]; boons.Clear(); }
        public void Set(int k) { Clear(); kind = k; for (int i = 0; i < 3; i++) size[i] = Kind.First[i]; }
        public void Take(Plant p) { kind = p.kind; age = p.age; water = p.water; laid = p.laid; cut = p.cut; parts = (int[])p.parts.Clone(); size = (int[])p.size.Clone(); boons = new List<int>(p.boons); p.Clear(); }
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

    /// <summary>What a piece of ground is like. Each asks for another kind of wood.</summary>
    public enum Site { Glade, Stony, Windy }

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
        public int day, years = 5, sugar = 14, seed, made, rolls;
        public int site;
        public bool freeSapling, over;
        /// <summary>What was done yesterday, so that a book opened again still shows it.</summary>
        public Deed[] treeDeeds = new Deed[0], underDeeds = new Deed[0];
        public int madeToday, burntToday;
        /// <summary>Whether an autumn gale has already broken a limb from the greatest tree.</summary>
        public bool gale;
        /// <summary>Whether something has grown that did not bring any more sugar the next day, and what the wood made before it.</summary>
        public bool vain;
        public int before = -1;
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
        public const int BaseHold = 80, StonyHold = 45, RichHold = 8, Richest = 8, MostLiving = 24, MostRings = 5;
        /// <summary>Water that a trunk can carry up in a day, by its rings. Leaves beyond that wilt, however wet the soil is.</summary>
        static readonly int[] Pipes = { 9, 15, 23, 32, 42, 54 };
        static readonly int[] Gains = { 3, 4, 6, 8 };
        static readonly int[] SunBySeason = { 24, 32, 24, 10 };
        static readonly int[] Worth = { 0, 1, 3, 8 };

        public readonly WoodState S;
        /// <summary>Lasting help from the book: sugar from every plant at work, dew in every place, and cards to choose from.</summary>
        public int MoreSugar, MoreDew, Choices = 3;
        public bool CheapClearing;
        public Func<int, bool> Known = k => k == 0;
        /// <summary>What the player has found out how to do.</summary>
        public Func<Power, bool> Can = p => true;
        /// <summary>For a trial: the same sky every day, whatever the almanac says.</summary>
        public Sky? Always;
        /// <summary>A season that does not end, for the trial garden, whose days are more than a season has.</summary>
        public Season? Held;
        public Site Site => (Site)S.site;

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

        public static Wood Begin(int open, int seed, int places = Places)
        {
            var s = new WoodState { seed = seed };
            for (int i = 0; i < places; i++) s.places.Add(new Place());
            for (int i = 0; i < open; i++) s.places[places == Places ? Outward[i] : i].open = true;
            return new Wood(s);
        }

        // ---------- the calendar ----------

        public int Year => S.day / YearDays;
        public int DayOfYear => S.day % YearDays;
        public Season Season => Held ?? (Season)(DayOfYear / SeasonDays);
        public int DayOfSeason => DayOfYear % SeasonDays;
        /// <summary>Broad leaves are not yet open on the first two days of spring, or four when the frost stays late.</summary>
        public bool EarlySpring => Season == Season.Spring && DayOfSeason < (Omen == Omen.Late ? 4 : 2);
        public Sky Now => Always ?? SkyOn(S.day);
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
        /// <summary>Water the trunk can carry up to the leaves in a day.</summary>
        public int PipeOf(Plant p) => !p.Here ? 0 : Pipes[Math.Min(p.Rings, MostRings)];
        /// <summary>Water a stout trunk can put by for dry days.</summary>
        public int StoreOf(Plant p) => p.Has(Boon.StoutTrunk) ? Boon.Stores : 0;
        /// <summary>What one more growth would add. The older the tree, the more.</summary>
        public int GainOf(Plant p, Part part) => part == Part.Trunk ? Pipes[Math.Min(p.Rings + 1, MostRings)] - PipeOf(p) : Gains[p.age] + p.Kind.Adds[(int)part];
        public int HoldOf(Place p) => (Site == Site.Stony ? StonyHold : BaseHold) + RichHold * p.rich + (Friendly(Friend.Moss) ? Friend.MossHolds : 0);
        /// <summary>Sugar it burns each day to stay alive. A tree without leaves sleeps.</summary>
        public int BurnOf(Plant p)
        {
            if (!p.Here || p.Has(Boon.SlowHeart) || !InLeaf(p)) return 0;
            int burn = (LeavesOf(p) + BranchesOf(p) + RootsOf(p)) / (p.Kind.Frugal ? 18 : 9);
            return Math.Max(0, burn - (p.age > Kind.Sapling && Friendly(Friend.Woodpecker) ? 1 : 0));
        }
        int LetsOf(Plant p) => p.Kind.Lets + (p.Has(Boon.HighBranches) ? Boon.Lets : 0);
        /// <summary>The taller of two trees takes light from above the other.</summary>
        public int HeightOf(Plant p) => !p.Here ? 0 : 9 * p.Rings + p.Kind.Height + (p.Has(Boon.TallTrunk) ? 100 : 0);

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
            if (S.before >= 0) { S.vain |= MadeToday > 0 && MadeToday <= S.before; S.before = -1; }

            if (Season == Season.Autumn && DayOfSeason == 2 && (Site == Site.Windy ? Year >= 1 : Year >= GaleYear && !S.gale)) Gale();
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
            int need = waxed ? (caught + 1) / 2 : caught, draw = Math.Min(need, Math.Min(RootsOf(p), PipeOf(p)));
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
                : works < caught ? (draw < need && d.Drank >= draw ? PipeOf(p) < RootsOf(p) ? Short.Trunk : Short.Roots : Short.Water)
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
            int stored = Math.Min(p.water, Math.Min(need, PipeOf(p)) - got);
            p.water -= stored;
            got += stored;
            int fill = Math.Min(store - p.water, Math.Min(Math.Max(0, RootsOf(p) - draw), S.places[i].water - 20)); // only what the roots can still draw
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
            if (Site == Site.Windy) Break(S.places[at].tree);
            S.places[at].logs++;
            Enrich(at);
            Limb = at;
        }

        /// <summary>On windy ground the gale takes the branches with it.</summary>
        void Break(Plant p)
        {
            foreach (var part in new[] { Part.Branches, Part.Leaves })
                if (p.parts[(int)part] > 0) { p.size[(int)part] -= Loss(p, part, 1); p.parts[(int)part]--; }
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
                    if (pass == 1 && Can(Power.Beneath) && p.tree.Here && !p.under.Here) { p.under.Set(kind); return; }
                }
        }

        void NewYear()
        {
            if (Friendly(Friend.Bees)) S.freeSapling = true;
            if (Can(Power.Friends)) OfferFriend();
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
                p.tree.parts[(int)Part.Trunk] = 1;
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
        public bool CanOpen(int place) => !S.over && Can(Power.Company) && AtEdge(place) && S.sugar >= OpenCost;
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
            => !S.over && S.places[place].open && Known(kind) && !At(place, under).Here && (under ? Can(Power.Beneath) && S.places[place].tree.Here : !Kind.All[kind].UnderOnly) && S.sugar >= SowCost(kind);

        public bool Sow(int kind, int place, bool under)
        {
            if (!CanSow(kind, place, under)) return false;
            S.sugar -= SowCost(kind);
            S.freeSapling = false;
            At(place, under).Set(kind);
            return true;
        }

        /// <summary>Each growth of leaves, branches or roots costs more than the last, and each ring costs more than the ring before it.</summary>
        public int GrowCost(Plant p, Part part)
        {
            double cost = Base * p.Kind.Price * (part == Part.Trunk ? Ring * Math.Pow(Dearer, RingStep * p.Rings) : Math.Pow(Dearer, p.Living));
            if (p.age == Kind.Sapling && Friendly(Friend.Owl)) cost /= 2;
            return Math.Max(1, (int)Math.Round(cost) - (part == Part.Trunk ? p.laid : 0));
        }
        /// <summary>How much dearer each growth is than the last, the common measure of all prices, what the first ring costs beside a growth, and how many growths' worth dearer each ring is.</summary>
        public const double Dearer = 1.2, Base = 0.9, Ring = 7, RingStep = 4.5;

        /// <summary>Everything that sugar could buy today, each thing by a number of its own.</summary>
        public HashSet<int> Offers()
        {
            const int Under = 8, Seeds = 16, Ground = 99;
            var can = new HashSet<int>();
            for (int i = 0; i < S.places.Count; i++)
            {
                if (CanOpen(i)) can.Add(i * 100 + Ground);
                foreach (bool under in new[] { false, true })
                {
                    int own = i * 100 + (under ? Under : 0);
                    for (int part = 0; part < 4; part++) if (CanGrow(i, under, (Part)part)) can.Add(own + part);
                    for (int k = 0; k < Kind.All.Count; k++) if (CanSow(k, i, under)) can.Add(i * 100 + Seeds + 2 * k + (under ? 1 : 0));
                }
            }
            return can;
        }

        /// <summary>Under another tree there is room to wait, but not to grow up, unless the plant belongs there.</summary>
        public bool Waits(int place, bool under)
        {
            var p = At(place, under);
            return under && p.Here && p.Rings >= Kind.Young && !p.Kind.Frugal;
        }

        /// <summary>Whether the player has found out how to grow this part.</summary>
        public bool Found(Part part) => part == Part.Leaves || Can(part == Part.Roots ? Power.Roots : part == Part.Branches ? Power.Branches : Power.Rings);

        /// <summary>Whether the plant could still grow this part, at any price.</summary>
        public bool HasRoom(int place, bool under, Part part)
        {
            var p = At(place, under);
            return p.Here && (part == Part.Trunk ? p.Rings < MostRings && !Waits(place, under) : p.Living < MostLiving);
        }

        public bool CanGrow(int place, bool under, Part part)
            => !S.over && S.offer == 0 && Found(part) && HasRoom(place, under, part) && S.sugar >= GrowCost(At(place, under), part);

        /// <summary>Grows one part. A ring of wood brings the plant to its next age, and a boon may be chosen.</summary>
        public bool Grow(int place, bool under, Part part)
        {
            if (!CanGrow(place, under, part)) return false;
            var p = At(place, under);
            S.sugar -= GrowCost(p, part);
            S.before = MadeToday;
            if (part != Part.Trunk) p.size[(int)part] += GainOf(p, part);
            p.parts[(int)part]++;
            if (part != Part.Trunk) return true;
            p.laid = 0;
            p.age = Math.Min(p.Rings, Kind.Ancient);
            // Beneath a tree, only what grows up there has a boon to give. A standing tree gives one at each of its first four rings.
            if (under ? p.age < Kind.Mature || p.Rings > Kind.Ancient : p.Rings > LastGift) return true;
            var open = new List<int>();
            for (int b = 0; b < Boon.All.Count; b++) if (!p.boons.Contains(b) && Fits(b, p, under)) open.Add(b);
            Offer(1, open);
            S.offerPlace = place;
            S.offerUnder = under;
            return true;
        }
        public const int LastGift = 4;

        bool Fits(int boon, Plant p, bool under)
        {
            switch (boon)
            {
                case Boon.EarlyLeaves: return !p.Kind.Evergreen;
                case Boon.ShadeLeaves: return Can(Power.Beneath);
                case Boon.HighBranches: return Can(Power.Beneath) && !under;
                case Boon.WideBranches: return !under;
                case Boon.TallTrunk: return !under && Can(Power.Company);
                case Boon.WideRoots: case Boon.FarSeeds: return Can(Power.Company);
                default: return true;
            }
        }

        /// <summary>How much less the next ring costs once a part is cut back.</summary>
        public int PruneGain(Plant p, Part part)
        {
            double worth = 0;
            for (int k = 1; k <= PruneSize(p, part); k++) worth += Base * p.Kind.Price * Math.Pow(Dearer, p.Living - k);
            return Math.Min(GrowCost(p, Part.Trunk) - 1, (int)Math.Round(worth * CutGives));
        }
        /// <summary>A cut takes off this many growths of a part at once, if it has them, and this much of what they would cost now goes into the trunk.</summary>
        public const int CutTakes = 2;
        const double CutGives = 0.6;
        public int PruneSize(Plant p, Part part) => Math.Min(CutTakes, p.parts[(int)part]);
        int SeasonCount => S.day / SeasonDays + 1;
        /// <summary>Whether it was cut back in this season already. A tree has to heal before it can be cut again.</summary>
        public bool Heals(Plant p) => p.cut == SeasonCount;
        public bool CanPrune(int place, bool under, Part part)
        {
            var p = At(place, under);
            return !S.over && S.offer == 0 && part != Part.Trunk && Can(Power.Prune) && p.Here && p.parts[(int)part] > 0 && HasRoom(place, under, Part.Trunk) && !Heals(p) && PruneGain(p, part) > 0;
        }

        /// <summary>What one part loses when it is cut back once.</summary>
        public int PruneLoss(Plant p, Part part) => Loss(p, part, PruneSize(p, part));
        static int Loss(Plant p, Part part, int growths) => p.parts[(int)part] == 0 ? 0 : (p.size[(int)part] - p.Kind.First[(int)part]) * growths / p.parts[(int)part];

        /// <summary>Cuts back one growth. The tree burns less, its next growth costs less, and what it put into the growth goes into the trunk.</summary>
        public bool Prune(int place, bool under, Part part)
        {
            if (!CanPrune(place, under, part)) return false;
            var p = At(place, under);
            p.laid += PruneGain(p, part);
            p.size[(int)part] -= PruneLoss(p, part);
            p.parts[(int)part] -= PruneSize(p, part);
            p.cut = SeasonCount;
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
                return earth + logs * (Friendly(Friend.Beetles) ? 2 : 1) + S.friends.Count + S.made / 250;
            }
        }

        /// <summary>The kind of the greatest tree that stands, or -1.</summary>
        public int Greatest()
        {
            int kind = -1, most = -1;
            foreach (var p in S.places) if (p.tree.Here && p.tree.Growths > most) { most = p.tree.Growths; kind = p.tree.kind; }
            return kind;
        }
    }
}
