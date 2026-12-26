using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum Sky { Clear, Cloud, Rain, Heat }
    /// <summary>What the almanac says of a year.</summary>
    public enum Omen { Fair, Dry, Wet, Mild, Late }
    /// <summary>What a plant was short of today.</summary>
    public enum Short { Nothing, Light, Water, Leaves, Branches, Roots, Trunk, Air, Shelter, Food, Store, Frost, Kitchen, Attic }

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
        /// <summary>What it has been taught: a root that goes straight down to the deep water, a coat of wax, and leaves made for shade.</summary>
        public bool tap, wax, shade;
        /// <summary>The side it leans to, -1 or 1, and how often its crown has been raised.</summary>
        public int lean, raised;
        /// <summary>Until this day it grows for half the sugar, because the tree above it has fallen.</summary>
        public int eager;
        /// <summary>On the high frost: how many of its leaves its store can open in spring, and the day until which it has none because the frost took them.</summary>
        public int store = SeedStore, bare;
        /// <summary>A seed brings a full store of its own.</summary>
        public const int SeedStore = 99;
        /// <summary>It stood here before the player came. And whether the steward grows it.</summary>
        public bool old, tended;

        public bool Here => kind >= 0;
        public Kind Kind => Kind.All[kind];
        public bool Has(int boon) => Here && boons.Contains(boon);
        public int Growths => parts[0] + parts[1] + parts[2] + parts[3];
        /// <summary>Growths of the parts that work: leaves, branches and roots.</summary>
        public int Living => parts[0] + parts[1] + parts[2];
        public int Rings => parts[(int)Part.Trunk];
        public void Clear() { Copy(new Plant()); }
        public void Set(int k) { Clear(); kind = k; for (int i = 0; i < 3; i++) size[i] = Kind.First[i]; }
        public void Take(Plant p) { Copy(p); p.Clear(); }
        /// <summary>Becomes like another plant in everything.</summary>
        public void Copy(Plant p)
        {
            kind = p.kind; age = p.age; water = p.water; laid = p.laid; cut = p.cut;
            tap = p.tap; wax = p.wax; shade = p.shade; lean = p.lean; raised = p.raised; eager = p.eager; store = p.store; bare = p.bare; old = p.old; tended = p.tended;
            parts = (int[])p.parts.Clone(); size = (int[])p.size.Clone(); boons = new List<int>(p.boons);
        }
    }

    /// <summary>One place in the wood: a tree, whatever grows beneath it, and the soil they share.</summary>
    [Serializable]
    public class Place
    {
        public Plant tree = new Plant(), under = new Plant();
        /// <summary>Whether it has been cleared for planting. Tall trees beside it may use its light either way.</summary>
        public bool open;
        public int water = 40, rich, logs;
        /// <summary>Days for which leaves and cut boughs still cover the ground.</summary>
        public int cover;
        /// <summary>Whether its roots are joined to the fungus threads, and food that is locked in old needles.</summary>
        public bool threads;
        public int needles;
    }

    /// <summary>What a piece of ground is like. Each asks for another kind of wood. There are three for each chapter.</summary>
    public enum Site { Glade, Stony, Windy, Slope, Rock, Drought, Roof, Cleft, Giant, Raked, Drift, Needles, Meadow, Saddle, Ridge, Mist, Wall, Court }

    /// <summary>What one plant did today, for the picture to show.</summary>
    [Serializable]
    public struct Deed
    {
        /// <summary>Rays above it that it could have had, rays its branches reached, leaves that were open, rays caught.</summary>
        public int Light, Reached, Leaves, Caught;
        public int Drank, Made, Burnt;
        public Short Short;
        /// <summary>Whether it kept its pores narrow, and the water that was lost through the skin of its leaves.</summary>
        public bool Narrow;
        public int Skin;
        /// <summary>On hungry soil: leaves that the soil can feed.</summary>
        public int Fed;
        /// <summary>In the garden: jars of light that the attic filled, jars that the kitchen could empty, and sugar that the glare burnt.</summary>
        public int Jars, Bakes, Scorched;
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
        /// <summary>Whether the pores of all leaves are kept narrow, and whether what is cut off goes on the ground.</summary>
        public bool narrow, toGround;
        /// <summary>Water that lies deep below the whole wood.</summary>
        public int deep = 120;
        /// <summary>What the almanac says of this wood: a portent, counted from one, or 0.</summary>
        public int portent;
        /// <summary>The season in which the rain barrel was last emptied, counted from one, and how often a hand of gifts has been sent back.</summary>
        public int barrel, redrawn;
        /// <summary>Barrows of leaf mould brought so far, and the year of the last one that cost nothing, counted from one.</summary>
        public int barrows, freeBarrow;
        /// <summary>The year in which the leaves were called in before the frost, and the year in which straw kept a frost away, counted from one. And how often frost, snow or a frozen winter has done harm.</summary>
        public int called, callDay, straw, frosted, snowed, browned;
        /// <summary>For each kind of tree: green and golden hands in a leaf, and the day on which they were last shared out, counted from one. And the most sugar that the wood has made in one day, in mist, and in glare.</summary>
        public int[] green = new int[0], gold = new int[0], sharedOn = new int[0];
        public int best, bestMist, bestGlare;
        /// <summary>A choice that waits: 0 none, 1 a boon for the plant at (offerPlace, offerUnder), 2 a friend, 3 a portent.</summary>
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
    public sealed partial class Wood
    {
        public const int SeasonDays = 5, YearDays = 4 * SeasonDays;
        /// <summary>Water that the soil of each ground can hold.</summary>
        static readonly int[] Holds = { BaseHold, 45, BaseHold, 50, 30, 60, 90, 80, 90, 55, 45, 60, 80, 80, 65, 90, 90, 90 };
        public const int BaseHold = 80, RichHold = 8, Richest = 8, MostLiving = 24, MostRings = 5;
        /// <summary>Water that a trunk can carry up in a day, by its rings. Leaves beyond that wilt, however wet the soil is.</summary>
        static readonly int[] Pipes = { 9, 15, 23, 32, 42, 54 };
        static readonly int[] Gains = { 3, 4, 6, 8 };
        static readonly int[] SunBySeason = { 24, 32, 24, 10 };
        static readonly int[] Worth = { 0, 1, 3, 8 };

        public readonly WoodState S;
        /// <summary>Lasting help from the book: sugar from every plant at work, dew in every place, and cards to choose from.</summary>
        public int MoreSugar, MoreDew, Choices = 3;
        public bool CheapClearing;
        /// <summary>More lasting help: leaves that mind their own pores, a barrel of rain for each season, a steward, a cart that sells felled trees, and hands of gifts that can be sent back in each wood.</summary>
        public bool Wary, Barrel, Steward, Cart, Barrow, Cellar, Straw;
        public int Redraws, Portents = 2;
        /// <summary>The way the player took where a riddle had two right answers, or -1: through a drought, pine's or juniper's, and into a gap, birch's or beech's.</summary>
        public int Siege = -1, Race = -1;
        /// <summary>The same for food on hungry soil, by fine roots or by well paid threads, and for opening in spring, early or late.</summary>
        public int Purse = -1, Buds = -1;
        public Func<int, bool> Known = k => k == 0;
        /// <summary>What the player has found out how to do.</summary>
        public Func<Power, bool> Can = p => true;
        /// <summary>For a trial: the same sky every day, whatever the almanac says.</summary>
        public Sky? Always;
        /// <summary>For a trial: the only night of frost.</summary>
        public int FrostNight = -1;
        /// <summary>A season that does not end, for the trial garden, whose days are more than a season has.</summary>
        public Season? Held;
        public Site Site => (Site)S.site;
        /// <summary>The thirsty hill: the sun dries bare ground, and on hot days leaves lose twice the water.</summary>
        public bool Dry => Site >= Site.Slope && Site <= Site.Drought;
        /// <summary>The dark valley: few rays come down, and the old trees on wild ground take light from the places beside them.</summary>
        public bool Dark => Site >= Site.Roof && Site <= Site.Giant;
        /// <summary>The poor sand: the soil can feed only so many leaves, and the others stay pale.</summary>
        public bool Hungry => Site >= Site.Raked && Site <= Site.Needles;
        /// <summary>The high frost: leaves hang until they are called in or the frost takes them, spring opens only what was stored, and in winter the ground is frozen.</summary>
        public bool Cold => Site >= Site.Meadow && Site <= Site.Ridge;
        bool Fated(int portent) => S.portent == portent + 1;

        public Deed[] TreeDeeds => S.treeDeeds;
        public Deed[] UnderDeeds => S.underDeeds;
        /// <summary>Rays that came down on each place, that neighbours took from it, and that reached the ground.</summary>
        public int[] Sun = new int[0], Overhung = new int[0], Ground = new int[0];
        public int MadeToday { get => S.madeToday; private set => S.madeToday = value; }
        public int BurntToday { get => S.burntToday; private set => S.burntToday = value; }
        /// <summary>The place where the gale threw down a limb today, or -1.</summary>
        public int Limb { get; private set; } = -1;
        /// <summary>The most water that the sun took from one place today, and that went out through the skin of one tree's leaves.</summary>
        public int Dried { get; private set; }
        public int Skin { get; private set; }
        /// <summary>Whether frost took leaves last night, or snow broke boughs.</summary>
        public bool Froze { get; private set; }
        public bool Snapped { get; private set; }
        /// <summary>Whether today the wind took soil from bare ground, needles dried out over the frozen ground, or straw kept a frost away.</summary>
        public bool Blown { get; private set; }
        public bool Browned { get; private set; }
        public bool Kept { get; private set; }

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
        public bool EarlySpring => Season == Season.Spring && (Held.HasValue ? S.day : DayOfSeason) < (Omen == Omen.Late ? 4 : 2);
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
            if (Cold && FrostOn(day)) return Sky.Clear; // the coldest nights are the clear ones
            var omen = OmenOf(day / YearDays);
            if (omen == Omen.Dry) roll = Math.Min(99, roll + 22);
            if (omen == Omen.Wet) roll = Math.Max(0, roll - 22);
            var season = (Season)(day % YearDays / SeasonDays);
            if (Dry && season == Season.Summer) return Site != Site.Drought && roll < 20 ? Sky.Rain : roll < 58 ? Sky.Heat : Sky.Clear;
            switch (season)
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
        public int HoldOf(Place p) => Holds[S.site] + RichHold * p.rich + (Friendly(Friend.Moss) ? Friend.MossHolds : 0);
        /// <summary>Sugar it burns each day to stay alive. A tree without leaves sleeps.</summary>
        public int BurnOf(Plant p)
        {
            if (!p.Here || !InLeaf(p) || Frozen) return 0;
            int burn = ((p.shade ? LeavesOf(p) / 2 : LeavesOf(p)) + BranchesOf(p) + RootsOf(p)) / (p.Kind.Frugal ? 18 : 9);
            if (Inner) burn += (Fated(Portent.TwoHelpers) ? HelpersBurn : 0) - (Make == 1 && p.Kind.Evergreen ? ToughSpares : 0);
            return Math.Max(0, burn - (p.Has(Boon.SlowHeart) ? Boon.Spares : 0) - (p.age > Kind.Sapling && Friendly(Friend.Woodpecker) ? 1 : 0));
        }
        public int LetsOf(Plant p) => p.Kind.Lets + (p.Has(Boon.HighBranches) ? Boon.Lets : 0);
        /// <summary>Rays that come in from the side, beneath a crown, for each time that it was raised, and how often it can be.</summary>
        public const int RaiseLets = 4, MostRaised = 3;
        /// <summary>The taller of two trees takes light from above the other.</summary>
        public int HeightOf(Plant p) => !p.Here ? 0 : 9 * p.Rings + p.Kind.Height + (p.Has(Boon.TallTrunk) ? 100 : 0);

        public bool InLeaf(Plant p)
        {
            if (p.bare > S.day) return false;
            if (p.Kind.Evergreen) return true;
            if (Season == Season.Winter) return false;
            if (Cold)
            {
                if (Season == Season.Autumn) return !Called || S.day == S.callDay;
                if (Buds == 0) return true;
            }
            if (p.Has(Boon.EarlyLeaves) || p.Kind.Nature == Nature.EarlyLeaf && Season == Season.Spring) return true;
            return !EarlySpring && !(Season == Season.Autumn && DayOfSeason >= 3);
        }

        /// <summary>Leaves that are open today. On the high frost, spring opens only those that the store can pay for, and a few more each day from what the open ones earn.</summary>
        public int OpenOf(Plant p) => !p.Here || !InLeaf(p) ? 0 : StoreBound(p) ? Math.Min(LeavesOf(p), p.store) : LeavesOf(p);
        bool StoreBound(Plant p) => Cold && Season < Season.Autumn && !p.Kind.Evergreen && p.Kind.Nature != Nature.Golden;

        /// <summary>The most a grown tree can take from above each lower neighbour.</summary>
        int OverhangOf(Plant p) => !p.Here || p.age < Kind.Mature || !InLeaf(p) ? 0
            : (p.age == Kind.Ancient ? 9 : 6) + (p.Kind.Nature == Nature.DeepShade ? 4 : 0) + (p.Has(Boon.WideBranches) ? 6 : 0);
        /// <summary>The same, once it leans to one side: all of it goes there, and it reaches further.</summary>
        int OverhangOf(Plant p, int side) => p.lean == 0 || !p.Here || !InLeaf(p) ? OverhangOf(p) : p.lean == side ? OverhangOf(p) + LeanReaches : 0;
        public const int LeanReaches = 8;

        // ---------- a day ----------

        public int Rays(Sky sky) => Math.Max(1, SunBySeason[(int)Season] + (!Cold ? 0 : Season != Season.Autumn ? ThinAir : ThinAir - DaysShorten * (Held.HasValue ? 0 : DayOfSeason)) + (Omen == Omen.Mild && Season == Season.Winter ? 8 : 0) + (sky == Sky.Cloud ? -6 : sky == Sky.Rain ? -8 : sky == Sky.Heat ? 4 : 0)
            + (Dark ? -6 : 0) - (Misty ? MistTakes : 0) - (Fated(Portent.SoftVeil) ? VeilTakes : 0) + (Fated(Portent.BrightYears) ? 4 : Fated(Portent.WetYears) ? -3 : 0));
        /// <summary>In the cleft, the shadow of the cliff lies on the places at the left.</summary>
        public int RaysAt(int place, Sky sky) => Math.Max(1, Rays(sky) - (Site == Site.Cleft && place < CliffPlaces ? CliffTakes : 0));
        /// <summary>High up the air is thin and clear, and lets more light through. But each day of autumn is shorter there than the last.</summary>
        public const int ThinAir = 10, DaysShorten = 5;
        public const int CliffTakes = 10, CliffPlaces = 3, WildTakes = 7;

        /// <summary>Water that each place gathers in a day without rain.</summary>
        public int Dew => 9 + MoreDew + (Inner ? WellBrings : 0) + (Fated(Portent.WetYears) ? 6 : Fated(Portent.BrightYears) || Fated(Portent.MushroomYear) ? -3 : 0);
        /// <summary>What the sun takes from bare ground at the end of a day, and what heat takes from any.</summary>
        public const int SunDries = 6, HeatDries = 8;
        int DriesFrom(Place p, Sky sky) => p.cover > 0 ? 0 : (Dry && Season != Season.Winter ? SunDries : 0) + (sky == Sky.Heat ? HeatDries : 0);
        /// <summary>The deep water: what lies there at most, and what a day of rain adds to it.</summary>
        public const int MostDeep = 240;
        int Seeps => Site == Site.Rock ? 30 : 15;
        /// <summary>Water that a deep root brings up on a day when the soil has too little.</summary>
        public static int TapDraws(Plant p) => 6 + 4 * p.Rings;
        /// <summary>On the hill, a sapling out in the open can do nothing on a hot day.</summary>
        public bool Scorches(int place, Sky sky)
        {
            if (!Dry || sky != Sky.Heat || S.places[place].tree.age != Kind.Sapling) return false;
            foreach (int j in Next(place)) if (S.places[j].tree.Here && S.places[j].tree.age > Kind.Sapling) return false;
            return true;
        }

        /// <summary>Lives one day: rain, light, water, sugar, and whatever the season brings at its end.</summary>
        public void Day()
        {
            if (S.over || S.offer != 0) return;
            int n = S.places.Count;
            if (Sun.Length != n) Fit();
            var sky = Now;
            MadeToday = BurntToday = Dried = Skin = 0;
            Limb = -1;
            Froze = Snapped = Blown = Browned = Kept = false;
            if (sky == Sky.Rain) S.deep = Math.Min(MostDeep, S.deep + Seeps);

            for (int i = 0; i < n; i++)
            {
                var p = S.places[i];
                p.water = Math.Min(HoldOf(p), p.water + Dew + (sky == Sky.Rain ? 50 : 0) + (p.tree.Has(Boon.DeepRoots) ? Boon.Brings : 0) + (p.under.Has(Boon.DeepRoots) ? Boon.Brings : 0));
                if (!Dry) p.water = Math.Max(0, p.water - DriesFrom(p, sky)); // on the hill the roots are quicker than the sun
                Sun[i] = RaysAt(i, sky);
                Overhung[i] = 0;
            }
            if (Dark) for (int i = 0; i < n; i++) if (!S.places[i].open) foreach (int j in Next(i)) if (S.places[j].open) Overhung[j] = Math.Min(Sun[j] - 1, Overhung[j] + WildTakes);
            // Tall trees with branches to spare take light from above their lower neighbours, the tallest first.
            var order = new List<int>();
            for (int i = 0; i < n; i++) if (OverhangOf(S.places[i].tree) > 0 || S.places[i].tree.lean != 0) order.Add(i);
            order.Sort((a, b) => HeightOf(S.places[b].tree) != HeightOf(S.places[a].tree) ? HeightOf(S.places[b].tree) - HeightOf(S.places[a].tree) : a - b);
            var above = new int[n];
            foreach (int i in order)
            {
                var big = S.places[i].tree;
                int spare = Math.Min(OpenOf(big), BranchesOf(big)) - Math.Max(0, Sun[i] - Overhung[i] - LetsOf(big));
                foreach (int j in Next(i))
                {
                    if (spare <= 0) break;
                    if (HeightOf(S.places[j].tree) >= HeightOf(big) || Dark && !S.places[j].open) continue;
                    int taken = Math.Min(spare, Math.Min(Sun[j] - Overhung[j], OverhangOf(big, j - i)));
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
                    int open = !Scorches(i, sky) ? OpenOf(p.tree) : 0, light = open > 0 ? Math.Max(0, left - LetsOf(p.tree)) : 0;
                    int side = open > 0 && p.tree.Kind.Nature == Nature.Spire && Season != Season.Summer ? Kind.LowSun : 0; // comes in low, and is taken from nobody
                    above[i] += side;
                    int reached = Math.Min(light + above[i], BranchesOf(p.tree)), caught = Math.Min(open, reached);
                    left -= Math.Max(0, Math.Min(light, caught - above[i]));
                    if (p.tree.Kind.Nature == Nature.RainLover && open > 0) { light += Math.Max(0, RaysAt(i, Sky.Clear) - Sun[i]); reached = Math.Min(light + above[i], BranchesOf(p.tree)); caught = Math.Min(open, reached); }
                    TreeDeeds[i] = Work(i, p.tree, light + above[i], reached, open, caught, Overhung[i] > 0);
                    if (open == 0 && Cold && Season != Season.Winter && p.tree.bare > S.day) TreeDeeds[i].Short = Short.Frost;
                    else if (open == 0 && InLeaf(p.tree)) TreeDeeds[i].Short = Cold ? Short.Store : Short.Shelter;
                }
                if (p.under.Here)
                {
                    left = Math.Min(Sun[i], left + RaiseLets * p.tree.raised);
                    int open = OpenOf(p.under), reached = Math.Min(left, BranchesOf(p.under)), caught = Math.Min(open, reached);
                    UnderDeeds[i] = Work(i, p.under, left, reached, open, caught, p.tree.Here);
                    left -= caught;
                }
                Ground[i] = left;
                if (Dry)
                {
                    int dries = Math.Min(p.water, DriesFrom(p, sky));
                    p.water -= dries;
                    Dried = Math.Max(Dried, dries);
                }
                if (p.cover > 0 && --p.cover % YearDays == 0) Enrich(i); // what lay there has rotted
                if (Friendly(Friend.Ferns) && Season != Season.Winter && left > 0) { int m = Math.Min(Friend.FernsGive, left); MadeToday += m; left -= m; }
                if (Friendly(Friend.Bluebells) && EarlySpring && p.tree.Here && !p.tree.Kind.Evergreen) MadeToday += Math.Min(Friend.BluebellsGive, left);
            }
            if (Friendly(Friend.Fungus)) BurntToday += Friend.FungusTakes;
            if (S.sugar < 20) BurntToday = Math.Min(BurntToday, MadeToday / 2); // when the store is low, all live on less
            S.made += MadeToday;
            Record();
            S.sugar = Math.Max(0, S.sugar + MadeToday - BurntToday);
            if (S.before >= 0) { S.vain |= MadeToday > 0 && MadeToday <= S.before; S.before = -1; }

            if (Steward) Tend();
            if (Season == Season.Autumn && DayOfSeason == 2 && (Windy ? Year >= 1 : Year >= GaleYear && !S.gale)) Gale();
            if (Season == Season.Autumn && DayOfSeason == SeasonDays - 1) LeafFall();
            if (Site == Site.Drift && Season == Season.Spring && DayOfSeason == SeasonDays - 1) Drift();
            if (Season == Season.Winter && DayOfSeason == SnowDay && (Site == Site.Saddle || Fated(Portent.DeepSnow))) Snow();
            if (Site == Site.Ridge && Season == Season.Winter && DayOfSeason == SeasonDays - 1) Brown();
            if (Cold && FrostOn(S.day)) Frost();
            foreach (var p in S.places) { Unfold(p.tree); Unfold(p.under); }
            S.day++;
            if (Year >= S.years) { S.over = true; return; }
            if (DayOfYear == 0) NewYear();
        }

        /// <summary>
        /// The steward saves. As soon as there is sugar enough for the next ring of the wood, he pays for it, if the tree is in his care and has fewer than four.
        /// What a tree lacks most he grows only from what is left over once the next ring and the next piece of ground could both be paid for.
        /// </summary>
        void Tend()
        {
            for (int i = 0; i < S.places.Count; i++)
                foreach (bool under in new[] { false, true })
                {
                    if (S.offer != 0) return; // a ring has brought a gift, and nothing goes on before it is chosen
                    var p = At(i, under);
                    if (!p.Here || !p.tended || p.old) continue;
                    int next = NextRing(LastGift);
                    if (next == i && !under && Grow(i, false, Part.Trunk)) continue;
                    var what = (under ? UnderDeeds[i] : TreeDeeds[i]).Short;
                    if (what == Short.Kitchen) what = Short.Leaves; // more leaves have more kitchens
                    if (what != Short.Leaves && what != Short.Branches && what != Short.Roots) continue;
                    var part = what == Short.Leaves ? Part.Leaves : what == Short.Branches ? Part.Branches : Part.Roots;
                    int keeps = (next < 0 ? 0 : GrowCost(At(next, false), Part.Trunk)) + (OpenPlaces < Places ? OpenCost : 0);
                    if (S.sugar >= keeps + GrowCost(p, part)) Grow(i, under, part);
                }
        }

        /// <summary>The place of the tree whose next ring costs least, among those the player has grown that have fewer rings than this, or -1.</summary>
        public int NextRing(int most)
        {
            int best = -1;
            for (int i = 0; i < S.places.Count; i++)
            {
                var p = S.places[i].tree;
                if (p.Here && !p.old && p.Rings < most && (best < 0 || GrowCost(p, Part.Trunk) < GrowCost(S.places[best].tree, Part.Trunk))) best = i;
            }
            return best;
        }

        /// <summary>Days until so much sugar has come together, at yesterday's pace and with nothing else bought: 0 when it is there, -1 when it would never be.</summary>
        public int DaysTo(int cost)
        {
            int left = cost - S.sugar, a_day = MadeToday - BurntToday;
            return left <= 0 ? 0 : a_day <= 0 ? -1 : (left + a_day - 1) / a_day;
        }

        /// <summary>Sugar a day for each other kind that stands beside, above or beneath a plant. Mixed woods grow better.</summary>
        public const int Company = 2;
        public int CompanyGives => Fated(Portent.Fellowship) ? 2 * Company : Company;
        public int CompanyOf(int place, Plant p)
        {
            var here = S.places[place];
            Plant a = place > 0 ? S.places[place - 1].tree : null, b = place < S.places.Count - 1 ? S.places[place + 1].tree : null, c = ReferenceEquals(p, here.tree) ? here.under : here.tree;
            int A = a != null && a.kind != p.kind ? a.kind : -1, B = b != null && b.kind != p.kind ? b.kind : -1, C = c.kind != p.kind ? c.kind : -1;
            return (A >= 0 ? 1 : 0) + (B >= 0 && B != A ? 1 : 0) + (C >= 0 && C != A && C != B ? 1 : 0);
        }

        Deed Work(int i, Plant p, int light, int reached, int open, int caught, bool shaded)
        {
            if (p.shade) caught = Math.Min(caught, ShadeMost);
            int fed = !Hungry ? int.MaxValue : ReferenceEquals(p, S.places[i].tree) ? FedAt(i) : Math.Max(LeastFed, FedAt(i) - (S.places[i].tree.Here ? LeavesOf(S.places[i].tree) : 0));
            bool pale = fed < caught; // a leaf without food for its green cannot use the light it has
            caught = Math.Min(caught, fed);
            int rays = caught;
            var leaf = default(Yield);
            if (Inner && open > 0)
            {
                bool glare = GlareUnder(Now);
                leaf = Work(Nimble(p.Kind) ? Best(p.Kind, rays, open, glare) : ShareOf(p.kind), rays, open, glare);
                caught = leaf.Sugar;
            }
            var d = new Deed { Light = light, Reached = reached, Leaves = open, Caught = rays, Burnt = open == 0 ? 0 : BurnOf(p) + leaf.Scorched, Fed = Hungry ? fed : 0, Jars = leaf.Jars, Bakes = leaf.Bakes, Scorched = leaf.Scorched };
            // Wide pores let a leaf use every ray, for one water each. Narrow ones use half the rays, for a quarter of the water.
            int wide = Costs(p, false), needWide = Need(caught, wide);
            d.Narrow = Wary ? S.places[i].water < Math.Min(needWide, Math.Min(RootsOf(p), PipeOf(p))) : S.narrow;
            int each = Costs(p, d.Narrow), most = d.Narrow ? (caught + 1) / 2 : caught;
            int need = Need(most, each), draw = Math.Min(need, Math.Min(RootsOf(p), PipeOf(p)));
            d.Drank = Drink(i, p, draw, need);
            int works = Math.Min(most, 4 * d.Drank / each);
            int made = works;
            if (works > 0)
            {
                if (p.Kind.Nature == Nature.ShadeWorker && shaded) made += works;
                if (p.Has(Boon.ShadeLeaves) && rays * 2 <= open) made += Boon.ShadeGives;
                if (p.shade) made += Math.Min(works, ShadeBest) / 2;
                made += MoreSugar + (Fated(Portent.Fellowship) ? 0 : (S.places[i].rich + 1) / 2);
                if (p.Kind.Nature == Nature.Hospitable && p.age >= Kind.Mature) made += p.age == Kind.Ancient ? 2 * S.friends.Count : S.friends.Count;
                made += CompanyGives * CompanyOf(i, p);
                foreach (int j in Next(i))
                {
                    var q = S.places[j].tree;
                    if (q.Here && q.Kind.Nature == Nature.Nitrogen && q.age >= Kind.Young) made += Kind.AlderGives(q.age);
                }
                if (ReferenceEquals(p, S.places[i].under) && S.places[i].tree.Has(Boon.HighBranches)) made += Boon.BelowGives;
            }
            d.Made = made;
            if (Hungry && Threaded(i) && open > 0 && Purse != 1 && ReferenceEquals(p, S.places[i].tree)) d.Burnt += ThreadsTake;
            d.Short = open == 0 ? Short.Nothing
                : Frozen ? Short.Frost
                : works < most ? (draw < need && d.Drank >= draw ? PipeOf(p) < RootsOf(p) ? Short.Trunk : Short.Roots : Short.Water)
                : d.Narrow && caught > most ? S.places[i].water >= needWide ? Short.Air : Short.Water
                : pale ? Short.Food
                : Inner && Amiss(p, leaf, rays, open) is Short amiss && amiss != Short.Nothing ? amiss
                : light <= Math.Min(open, BranchesOf(p)) ? Short.Light
                : open < LeavesOf(p) && open <= BranchesOf(p) ? Short.Store
                : open <= BranchesOf(p) ? Short.Leaves : Short.Branches;
            MadeToday += made;
            if (Siege == 0 && d.Narrow && p.kind == 0 || Race == 1 && Waits(i, ReferenceEquals(p, S.places[i].under))) d.Burnt = 0;
            BurntToday += d.Burnt;
            d.Skin = open == 0 ? 0 : Math.Min(S.places[i].water, SkinOf(p));
            S.places[i].water -= d.Skin;
            Skin = Math.Max(Skin, d.Skin);
            return d;
        }

        /// <summary>Quarters of a cup of water that one sugar costs a plant today.</summary>
        int Costs(Plant p, bool narrow)
        {
            int each = Dry && Now == Sky.Heat ? 8 : 4;
            if (Inner) each /= 2; // no wind blows behind the wall, and moist air takes less out of a leaf
            if (narrow) each /= 2;
            if (p.Has(Boon.WaxedLeaves)) each /= 2;
            if (p.Kind.Nature == Nature.Hardy) each /= 2;
            return Math.Max(1, each);
        }
        static int Need(int sugar, int each) => (sugar * each + 3) / 4;

        /// <summary>On the hill, water that goes out through the skin of the leaves whatever the pores do.</summary>
        public int SkinOf(Plant p) => !Dry || p.wax || p.Kind.Nature == Nature.Hardy ? 0 : LeavesOf(p) / SkinLeaves * (Now == Sky.Heat ? 2 : 1);
        const int SkinLeaves = 5;
        /// <summary>Leaves made for shade: rays that are worth half as much again, and the most they can use at all.</summary>
        public const int ShadeBest = 10, ShadeMost = 14;
        /// <summary>Water that a hardy tree still finds in soil that is dry to every other.</summary>
        public const int HardyFinds = 6;

        int Drink(int i, Plant p, int draw, int need)
        {
            if (Frozen) return 0;
            int got = Sip(S.places[i], draw);
            if (got < draw && p.Kind.Nature == Nature.OneRoot) for (int j = 0; j < S.places.Count && got < draw; j++) if (S.places[j].tree.kind == p.kind) got += Sip(S.places[j], draw - got);
            if (got < draw && Threaded(i)) for (int j = 0; j < S.places.Count && got < draw; j++) if (Threaded(j)) got += Sip(S.places[j], draw - got);
            if (got < draw && p.Has(Boon.WideRoots)) foreach (int j in Next(i)) got += Sip(S.places[j], draw - got);
            if (got < draw && Friendly(Friend.Fungus))
                for (int j = 0; j < S.places.Count && got < draw; j++) got += Sip(S.places[j], draw - got);
            if (got < draw && p.Kind.Nature == Nature.Hardy) got += Math.Min(HardyFinds, draw - got);
            if (got < draw && p.tap)
            {
                int up = Math.Min(S.deep, Math.Min(TapDraws(p), draw - got));
                S.deep -= up;
                got += up;
            }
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

        /// <summary>Whether what falls in autumn stays where it falls. On the heath it is raked up and carried off, and from the open sand the wind blows it away.</summary>
        public bool LitterStays => Site != Site.Raked && Site != Site.Drift;

        void LeafFall()
        {
            for (int i = 0; i < S.places.Count && LitterStays; i++)
            {
                var t = S.places[i].tree;
                if (!t.Here) continue;
                if (t.Kind.Nature == Nature.Litter && t.age >= Kind.Young)
                {
                    Enrich(i);
                    foreach (int j in Next(i)) Enrich(j);
                }
                if (Friendly(Friend.Worms) && !t.Kind.Evergreen && t.age >= Kind.Young) Enrich(i);
                if (Can(Power.Cover) && !t.Kind.Evergreen && t.age >= Kind.Young) S.places[i].cover = Math.Max(S.places[i].cover, LitterDays);
            }
            if (Can(Power.Mull) && LitterStays) Mull();
            for (int i = 0; i < S.places.Count; i++)
                foreach (var p in new[] { S.places[i].tree, S.places[i].under })
                {
                    if (Cold && p.Here && !p.Kind.Evergreen && p.bare <= S.day) p.store = Math.Max(p.store, Saves(p)); // no frost came in time
                    if (p.Has(Boon.FarSeeds)) Sprout(p.kind);
                    if (p.Here && p.age >= Kind.Mature && p.Kind.Nature == Nature.Berries) Sprout(-1);
                }
            if (Friendly(Friend.Jay)) Sprout(Kind.Find("oak"));
        }

        const int GaleYear = 3;
        /// <summary>Whether a gale breaks the greatest tree every autumn.</summary>
        public bool Windy => Site == Site.Windy || Fated(Portent.ThinBark);
        /// <summary>Days for which fallen leaves cover the ground, and what each growth that is cut off adds to that, up to the most.</summary>
        public const int LitterDays = 15, CoverDays = 10, MostCover = 2 * YearDays;

        /// <summary>Once in a wood, an autumn gale breaks a great limb. The tree lives on, and the limb feeds the soil.</summary>
        void Gale()
        {
            int at = -1;
            for (int i = 0; i < S.places.Count; i++)
                if (S.places[i].tree.Here && S.places[i].tree.age >= Kind.Mature && (at < 0 || S.places[i].tree.Growths > S.places[at].tree.Growths)) at = i;
            if (at < 0) return;
            S.gale = true;
            if (Windy) Break(S.places[at].tree);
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
            for (int i = 0; i < S.places.Count; i++)
                if (S.places[i].tree.Here && S.places[i].tree.Kind.Nature == Nature.OneRoot && S.places[i].tree.age >= Kind.Young) Shoot(i);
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
        public void Plant(int kind, List<int> gifts = null)
        {
            foreach (int i in Outward)
            {
                var p = S.places[i];
                if (!p.open || p.tree.Here) continue;
                p.tree.Set(kind);
                MakeYoung(p.tree);
                if (gifts != null) p.tree.boons.AddRange(gifts);
                return;
            }
        }

        void MakeYoung(Plant p)
        {
            foreach (var part in new[] { Part.Leaves, Part.Branches, Part.Roots }) { p.size[(int)part] += GainOf(p, part); p.parts[(int)part]++; }
            p.parts[(int)Part.Trunk] = 1;
            p.age = Kind.Young;
        }

        /// <summary>What stands on the ground before anything is sown. In the hollow, that is one very old beech.</summary>
        public void Settle()
        {
            if (Site != Site.Giant) return;
            var p = S.places[Places / 2].tree;
            p.Set(Kind.Find("beech"));
            p.old = true;
            p.age = Kind.Ancient;
            p.parts = new[] { 8, 8, 8, 5 };
            p.size = new[] { 42, 42, 42, 0 };
            if (OpenPlaces < 2) S.places[Places / 2 - 1].open = true; // there must be room for a first seed
        }

        void Offer(int what, List<int> from)
        {
            S.choices.Clear();
            int hand = what == 3 ? Portents : Math.Max(1, Choices - (Fated(Portent.LateBell) ? 1 : 0));
            for (int c = 0; c < hand && from.Count > 0; c++)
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
        public int OpenCost => Clearing[Math.Min(OpenPlaces, Places - 1)] / (CheapClearing ? 2 : 1) * (Fated(Portent.OldClearing) ? 2 : 1);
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
        public int SowCost(int kind) => S.freeSapling || Count == 0 || Fated(Portent.Hares) ? 0 : (int)(Base * (Kind.All[kind].Price + 6 * Count)) * (Site == Site.Drift ? SandBuries : 1);
        /// <summary>On the drifting sand, only one seed in three is not buried or blown away.</summary>
        public const int SandBuries = 3;

        public bool CanSow(int kind, int place, bool under)
            => !S.over && S.places[place].open && Known(kind) && !At(place, under).Here && (under ? Can(Power.Beneath) && S.places[place].tree.Here : !Kind.All[kind].UnderOnly) && S.sugar >= SowCost(kind);

        public bool Sow(int kind, int place, bool under)
        {
            if (!CanSow(kind, place, under)) return false;
            bool first = Count == 0;
            S.sugar -= SowCost(kind);
            S.freeSapling = false;
            At(place, under).Set(kind);
            if (first && Fated(Portent.OldStock) || !under && (Siege == 1 && kind == Kind.Find("juniper") || Race == 0 && kind == Kind.Find("birch"))) MakeYoung(At(place, under));
            return true;
        }

        /// <summary>Each growth of leaves, branches or roots costs more than the last, and each ring costs more than the ring before it.</summary>
        public int GrowCost(Plant p, Part part)
        {
            double cost = Base * p.Kind.Price * (part == Part.Trunk ? Ring * Math.Pow(Dearer, RingStep * p.Rings) : Math.Pow(Dearer, p.Living));
            if (Eager(p)) cost /= 2;
            if (part == Part.Trunk) cost = Fated(Portent.ThinBark) ? cost * 5 / 6 : Fated(Portent.OldStock) ? cost + 12 : cost;
            if (part == Part.Leaves && Fated(Portent.Hares)) cost = cost * 4 / 3;
            return Math.Max(1, (int)Math.Round(cost) - (part == Part.Trunk ? p.laid : 0));
        }
        /// <summary>Whether it grows for half the sugar: a sapling that is looked after, or a tree that has waited long for the light it has now.</summary>
        public bool Eager(Plant p) => p.eager > S.day || p.age == Kind.Sapling && (Friendly(Friend.Owl) || Can(Power.Nurse) && Nursed(p));
        /// <summary>Whether a grown tree stands beside it, and shelters it.</summary>
        bool Nursed(Plant p)
        {
            for (int i = 0; i < S.places.Count; i++)
                if (ReferenceEquals(S.places[i].tree, p)) foreach (int j in Next(i)) if (S.places[j].tree.Here && S.places[j].tree.age > Kind.Sapling) return true;
            return false;
        }

        // ---------- what a tree can be taught ----------

        /// <summary>Sugar for a root that goes straight down. Each one in the wood makes the next dearer.</summary>
        public int TapCost(Plant p)
        {
            int taps = 0;
            foreach (var q in S.places) taps += q.tree.tap ? 1 : 0;
            return (int)(Base * p.Kind.Price * (6 + 2 * taps));
        }
        public bool CanTap(int place, bool under) => Free(place, under, Power.Deep) && !under && !At(place, under).tap && S.sugar >= TapCost(At(place, under));
        public bool Tap(int place, bool under)
        {
            if (!CanTap(place, under)) return false;
            S.sugar -= TapCost(At(place, under));
            return At(place, under).tap = true;
        }

        /// <summary>Sugar for a coat of wax: a little for every leaf.</summary>
        public int WaxCost(Plant p) => 2 * LeavesOf(p);
        public bool CanWax(int place, bool under) => Free(place, under, Power.Wax) && !At(place, under).wax && S.sugar >= WaxCost(At(place, under));
        public bool Wax(int place, bool under)
        {
            if (!CanWax(place, under)) return false;
            S.sugar -= WaxCost(At(place, under));
            return At(place, under).wax = true;
        }

        /// <summary>Sugar for a new set of leaves, made for shade or for the sun.</summary>
        public int TurnCost(Plant p) => GrowCost(p, Part.Leaves) / 2;
        public bool CanTurn(int place, bool under) => !Inner && Free(place, under, Power.Shade) && S.sugar >= TurnCost(At(place, under));
        public bool Turn(int place, bool under)
        {
            if (!CanTurn(place, under)) return false;
            var p = At(place, under);
            S.sugar -= TurnCost(p);
            p.shade = !p.shade;
            return true;
        }

        /// <summary>Lets a tree lean to one side, or stand upright again.</summary>
        public bool CanLean(int place, bool under) => Free(place, under, Power.Lean) && !under;
        public bool Lean(int place, bool under, int side)
        {
            if (!CanLean(place, under)) return false;
            At(place, under).lean = Math.Sign(side);
            return true;
        }

        public bool Tend(int place, bool under)
        {
            if (!Steward || !At(place, under).Here || At(place, under).old) return false;
            At(place, under).tended = !At(place, under).tended;
            return true;
        }

        // ---------- hungry soil ----------

        /// <summary>Leaves that the soil feeds by itself, and for each rich part, and what the threads add and take for it. What grows beneath a tree is always fed a little.</summary>
        public const int SoilFeeds = 8, RichFeeds = 3, ThreadsFeed = 8, ThreadsTake = 2, LeastFed = 4;
        public int ThreadsGive => ThreadsFeed + (Purse == 1 ? WagesFeed : 0);
        public const int WagesFeed = 4, RootsForOne = 4;
        bool Threaded(int i) => S.places[i].threads && S.places[i].tree.Here;

        /// <summary>Leaves that the soil of a place can feed without the help of others.</summary>
        int SoilAt(int i) => SoilFeeds + RichFeeds * S.places[i].rich + (Fated(Portent.KindReeve) ? ReeveFeeds : 0);
        public const int ReeveFeeds = 8;

        /// <summary>The same with all that the tree and its neighbours do for it, but before joined trees share.</summary>
        int OwnFed(int i)
        {
            var t = S.places[i].tree;
            int fed = SoilAt(i);
            if (t.Here && t.Kind.Nature == Nature.OneRoot) for (int j = 0; j < S.places.Count; j++) if (S.places[j].tree.kind == t.kind) fed = Math.Max(fed, SoilAt(j));
            foreach (int j in Next(i)) if (S.places[j].tree.Here && S.places[j].tree.Kind.Nature == Nature.Nitrogen) fed += Kind.AlderFeeds(S.places[j].tree.age);
            if (Threaded(i)) fed += ThreadsGive;
            if (t.Has(Boon.Thrift)) fed += Boon.Thrifts;
            if (Purse == 0) fed += RootsOf(t) / RootsForOne;
            return fed;
        }

        /// <summary>Leaves of the tree here that are fed today. An alder feeds itself, and joined trees pass on what they do not need.</summary>
        public int FedAt(int place)
        {
            var t = S.places[place].tree;
            int fed = OwnFed(place);
            if (t.Here && t.Kind.Nature == Nature.Nitrogen) return Math.Max(fed, LeavesOf(t));
            if (!Threaded(place)) return fed;
            int spare = 0;
            for (int i = 0; i < S.places.Count; i++)
                if (Threaded(i)) spare += Math.Max(0, OwnFed(i) - (S.places[i].tree.Kind.Nature == Nature.Nitrogen ? 0 : LeavesOf(S.places[i].tree)));
            for (int i = 0; i <= place; i++)
            {
                if (!Threaded(i) || S.places[i].tree.Kind.Nature == Nature.Nitrogen) continue;
                int lacks = Math.Min(spare, Math.Max(0, LeavesOf(S.places[i].tree) - OwnFed(i)));
                if (i == place) return fed + lacks;
                spare -= lacks;
            }
            return fed;
        }

        /// <summary>Sugar for a barrow of leaf mould, which makes the soil of one place two parts richer. Each barrow costs more than the last.</summary>
        public int BarrowCost => Barrow && S.freeBarrow != Year + 1 ? 0 : (int)(Base * (BarrowFirst + BarrowMore * S.barrows)) * (Fated(Portent.KindReeve) ? 2 : 1);
        public const int BarrowFirst = 20, BarrowMore = 20, BarrowHolds = 2;
        public bool CanFeed(int place) => !S.over && S.offer == 0 && Can(Power.Food) && S.places[place].open && S.places[place].rich < Richest && S.sugar >= BarrowCost;
        public bool Feed(int place)
        {
            if (!CanFeed(place)) return false;
            S.sugar -= BarrowCost;
            if (Barrow && S.freeBarrow != Year + 1) S.freeBarrow = Year + 1; else S.barrows++;
            for (int k = 0; k < BarrowHolds; k++) Enrich(place);
            return true;
        }

        /// <summary>Sugar with which the bargain with the threads is sealed.</summary>
        public int JoinCost { get { int n = 0; foreach (var p in S.places) n += p.threads ? 1 : 0; return (int)(Base * (20 + 10 * n)); } }
        public bool CanJoin(int place, bool under) => Free(place, under, Power.Threads) && !under && !S.places[place].threads && S.sugar >= JoinCost;
        public bool Join(int place, bool under)
        {
            if (!CanJoin(place, under)) return false;
            S.sugar -= JoinCost;
            return S.places[place].threads = true;
        }

        /// <summary>Before summer the wind takes a rich part of soil from every place that nothing covers.</summary>
        void Drift()
        {
            foreach (var p in S.places)
            {
                if (p.cover > 0 || p.under.Here || p.rich == 0) continue;
                p.rich--;
                Blown |= p.tree.Here;
            }
        }

        /// <summary>Broad leaves among the needles bring the worms and the mushrooms back, which unlock the food in both.</summary>
        void Mull()
        {
            for (int i = 0; i < S.places.Count; i++)
            {
                var t = S.places[i].tree;
                if (!t.Here || t.age < Kind.Young) continue;
                bool mixed = S.places[i].under.Here && S.places[i].under.Kind.Evergreen != t.Kind.Evergreen;
                foreach (int j in Next(i))
                {
                    var q = S.places[j].tree;
                    mixed |= q.Here && q.age >= Kind.Young && q.Kind.Evergreen != t.Kind.Evergreen;
                    if (!t.Kind.Evergreen) Unlock(j, 1);
                }
                if (!t.Kind.Evergreen) Unlock(i, 1);
                if (mixed) Enrich(i);
            }
        }
        void Unlock(int i, int parts)
        {
            for (var p = S.places[i]; parts > 0 && p.needles > 0; parts--) { p.needles--; Enrich(i); }
        }
        public const int NeedlesLock = 6;

        /// <summary>A grown aspen sends up a shoot from its root, beside it, where nothing stands.</summary>
        void Shoot(int from)
        {
            foreach (int j in Next(from))
            {
                var p = S.places[j];
                if (!p.open || p.tree.Here) continue;
                p.tree.Set(S.places[from].tree.kind);
                p.tree.eager = S.day + 1 + YearDays;
                return;
            }
        }

        // ---------- the high frost ----------

        /// <summary>In winter the ground is hard as stone up here, and no root can drink.</summary>
        public bool Frozen => Cold && Season == Season.Winter && !Fated(Portent.DeepSnow);
        /// <summary>In how many years out of a hundred there is frost on each night of spring and of autumn.</summary>
        static readonly int[] SpringFrost = { 40, 30, 20, 10, 0 }, AutumnFrost = { 5, 15, 35, 60, 100 };
        const int SnowDay = 1;

        /// <summary>Whether there is frost in the night after this day. It is settled long before, and those who can read the signs see it coming.</summary>
        public bool FrostOn(int day)
        {
            if (Always.HasValue) return day == FrostNight;
            if (!Cold) return false;
            var season = (Season)(day % YearDays / SeasonDays);
            int at = day % SeasonDays;
            int chance = FrostChance(season, at);
            return chance > 0 && Roll(day, 31, 100) < chance;
        }
        /// <summary>The same as a chance in a hundred, for whoever cannot read the signs yet.</summary>
        public int FrostChance(Season season, int at) => !Cold ? 0
            : season == Season.Spring ? Math.Min(90, SpringFrost[at] * (Fated(Portent.LongAutumn) ? 2 : 1))
            : season == Season.Autumn ? Fated(Portent.LongAutumn) && at < SeasonDays - 1 ? 0 : AutumnFrost[at] : 0;
        public int FrostChanceTonight => FrostChance(Season, DayOfSeason);
        /// <summary>For how many nights ahead the signs can be read.</summary>
        public const int SignsShow = 3;

        /// <summary>Whether frost could take the leaves of this plant tonight.</summary>
        public bool Tender(Plant p) => p.Here && !p.Kind.Evergreen && InLeaf(p) && !(Called && Season == Season.Autumn) && !p.Has(Boon.SweetSap) && !(Season == Season.Spring && Buds == 1);

        /// <summary>Growths of leaves that a tree loses for good when the frost catches it in autumn.</summary>
        public const int FrostTakes = 1;

        void Frost()
        {
            bool any = false;
            foreach (var place in S.places) any |= Tender(place.tree) || Tender(place.under);
            if (!any) return;
            if (Straw && S.straw != Year + 1) { S.straw = Year + 1; Kept = true; return; }
            foreach (var place in S.places)
                foreach (var p in new[] { place.tree, place.under })
                {
                    if (!Tender(p)) continue;
                    if (Season == Season.Autumn)
                    {
                        // Nothing could be taken back, and what hung there is lost with all that was in it.
                        p.bare = S.day + YearDays - DayOfYear;
                        p.store = Cellar ? LeavesOf(p) / 3 : 0;
                        int lost = Math.Min(FrostTakes, p.parts[0]);
                        p.size[0] -= Loss(p, Part.Leaves, lost);
                        p.parts[0] -= lost;
                    }
                    else if (Buds == 0) p.bare = S.day + 3;
                    else
                    {
                        // The second set opens in summer, from what is left.
                        p.bare = S.day - DayOfYear + SeasonDays + 1;
                        p.store = LeavesOf(p) / 2;
                    }
                }
            Froze = true;
            S.frosted++;
        }

        /// <summary>Of its leaves, how many a tree can open next spring from what it takes back out of them when it is called in time.</summary>
        int Saves(Plant p) => Cellar ? LeavesOf(p) : LeavesOf(p) * 2 / 3;

        /// <summary>Lets all leaves fall now, before the frost, once the trees have taken back what is worth keeping.</summary>
        public bool CanCall
        {
            get
            {
                if (S.over || S.offer != 0 || !Cold || !Can(Power.Fall) || Season != Season.Autumn || Called) return false;
                foreach (var p in S.places) if (Falls(p.tree) || Falls(p.under)) return true;
                return false;
            }
        }
        bool Falls(Plant p) => p.Here && !p.Kind.Evergreen && InLeaf(p);
        public bool Call()
        {
            if (!CanCall) return false;
            foreach (var place in S.places)
                foreach (var p in new[] { place.tree, place.under })
                    if (Falls(p)) p.store = Math.Max(p.store, Saves(p));
            S.called = Year + 1;
            S.callDay = S.day;
            return true;
        }
        /// <summary>Whether the leaves were called in this autumn. They fall in the evening, and work until then.</summary>
        public bool Called => S.called == Year + 1;

        /// <summary>A tree that is in leaf opens a few more leaves each day, until all are open. By autumn its store is used up.</summary>
        void Unfold(Plant p)
        {
            if (!p.Here || !StoreBound(p)) return;
            if (InLeaf(p)) p.store = Math.Min(Math.Max(p.store, LeavesOf(p)), p.store + Unfolds);
            if (Season == Season.Summer && DayOfSeason == SeasonDays - 1 && !Held.HasValue) p.store = 0;
        }
        public const int Unfolds = 1;

        /// <summary>Whether a tree sleeps or wakes with less in its store than its leaves need, so that filling it would help.</summary>
        public bool NeedsStore(Plant p) => p.Here && Cold && Can(Power.Store) && !p.Kind.Evergreen && p.Kind.Nature != Nature.Golden && !(Season == Season.Autumn && InLeaf(p)) && p.store < LeavesOf(p);

        /// <summary>Sugar that fills the store of a tree, so that all of its leaves can open next spring: one for every leaf.</summary>
        public int StoreCost(Plant p) => Math.Max(0, LeavesOf(p) - p.store);
        public bool CanStore(int place, bool under) => Free(place, under, Power.Store) && NeedsStore(At(place, under)) && S.sugar >= StoreCost(At(place, under));
        public bool Store(int place, bool under)
        {
            if (!CanStore(place, under)) return false;
            var p = At(place, under);
            S.sugar -= StoreCost(p);
            p.store = LeavesOf(p);
            return true;
        }

        /// <summary>Wet snow breaks the boughs of trees that keep their needles. The spruce lets it slide.</summary>
        void Snow()
        {
            foreach (var place in S.places)
            {
                var t = place.tree;
                if (!t.Here || t.age < Kind.Young || t.Kind.Nature == Nature.Spire || !t.Kind.Evergreen && !Fated(Portent.DeepSnow) || t.parts[1] == 0) continue;
                t.size[1] -= Loss(t, Part.Branches, 1);
                t.parts[1]--;
                Snapped = true;
                S.snowed++;
            }
        }

        /// <summary>On the bare ridge the sun and the wind draw water from needles all winter, and none comes up from the frozen ground.</summary>
        void Brown()
        {
            foreach (var place in S.places)
                foreach (var p in new[] { place.tree, place.under })
                {
                    if (!p.Here || !p.Kind.Evergreen || p.wax || p.Kind.Nature == Nature.Hardy || p.parts[0] == 0) continue;
                    p.size[0] -= Loss(p, Part.Leaves, 1);
                    p.parts[0]--;
                    S.browned++;
                    Browned = true;
                }
        }

        bool Free(int place, bool under, Power power) => !S.over && S.offer == 0 && Can(power) && At(place, under).Here;

        /// <summary>Water that the rain barrel holds, once for every season.</summary>
        public const int BarrelHolds = 60;
        public bool CanPour => Barrel && !S.over && S.barrel != SeasonCount;
        public bool Pour(int place)
        {
            if (!CanPour) return false;
            var p = S.places[place];
            p.water = Math.Min(HoldOf(p), p.water + BarrelHolds);
            S.barrel = SeasonCount;
            return true;
        }

        /// <summary>How much dearer each growth is than the last, the common measure of all prices, what the first ring costs beside a growth, and how many growths' worth dearer each ring is.</summary>
        public const double Dearer = 1.2, Base = 0.9, Ring = 7, RingStep = 4.5;

        /// <summary>Everything that sugar could buy today, each thing by a number of its own.</summary>
        public HashSet<int> Offers()
        {
            const int Under = 8, Seeds = 16, Ground = 99; // so there is room for forty kinds
            var can = new HashSet<int>();
            for (int i = 0; i < S.places.Count; i++)
            {
                if (CanOpen(i)) can.Add(i * 100 + Ground);
                if (Hungry && CanFeed(i)) can.Add(i * 100 + Ground - 1);
                foreach (bool under in new[] { false, true })
                {
                    int own = i * 100 + (under ? Under : 0);
                    for (int part = 0; part < 4; part++) if (CanGrow(i, under, (Part)part)) can.Add(own + part);
                    if (CanTap(i, under)) can.Add(own + 4);
                    if ((Dry || Site == Site.Ridge) && CanWax(i, under)) can.Add(own + 5);
                    if (CanStore(i, under)) can.Add(own + 6);
                    if (Hungry && CanJoin(i, under)) can.Add(own + 7);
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
            if (part == Part.Leaves && p.store < LiberSilvae.Plant.SeedStore) p.store += GainOf(p, part); // new leaves are paid for
            if (part != Part.Trunk) p.size[(int)part] += GainOf(p, part);
            p.parts[(int)part]++;
            if (part != Part.Trunk) return true;
            p.laid = 0;
            p.age = Math.Min(p.Rings, Kind.Ancient);
            // Beneath a tree, only what grows up there has a boon to give. A standing tree gives one at each of its first four rings.
            if (under ? p.age < Kind.Mature || p.Rings > Kind.Ancient : p.Rings > LastGift) return true;
            if (Fated(Portent.TwoGifts) && p.Rings == 2 && !under) return true;
            S.offerPlace = place;
            S.offerUnder = under;
            OfferBoons();
            return true;
        }

        void OfferBoons()
        {
            var p = At(S.offerPlace, S.offerUnder);
            var open = new List<int>();
            for (int b = 0; b < Boon.All.Count; b++) if (!p.boons.Contains(b) && Fits(b, p, S.offerUnder)) open.Add(b);
            Offer(1, open);
        }

        /// <summary>Sends back a hand of gifts, and draws another.</summary>
        public bool CanRedraw => S.offer == 1 && S.redrawn < Redraws;
        public bool Redraw()
        {
            if (!CanRedraw) return false;
            S.redrawn++;
            OfferBoons();
            return true;
        }

        /// <summary>The almanac lies open at a few portents, and one of them will rule this wood.</summary>
        public void OfferPortents()
        {
            var all = new List<int>();
            for (int i = 0; i < Portent.All.Count; i++) if (Can(Portent.All[i].Needs) && Portent.All[i].Fits(this)) all.Add(i);
            Offer(3, all);
        }

        void Rule(int portent)
        {
            S.portent = portent + 1;
            switch (portent)
            {
                case Portent.HermitsPurse: S.sugar += 120; S.years--; break;
                case Portent.LateBell: S.years += 2; break;
                case Portent.OldClearing: int more = 2; foreach (int i in Outward) if (more > 0 && !S.places[i].open) { S.places[i].open = true; more--; } break;
                case Portent.BlackSoil: S.sugar = 0; foreach (var p in S.places) p.rich = Math.Min(Richest, p.rich + 3); break;
                case Portent.MushroomYear: foreach (var p in S.places) p.threads = true; break;
            }
        }
        public const int LastGift = 4;

        bool Fits(int boon, Plant p, bool under)
        {
            switch (boon)
            {
                case Boon.EarlyLeaves: return !p.Kind.Evergreen;
                case Boon.WaxedLeaves: return p.Kind.Nature != Nature.Hardy;
                case Boon.ShadeLeaves: return Can(Power.Beneath);
                case Boon.HighBranches: return Can(Power.Beneath) && !under;
                case Boon.WideBranches: return !under;
                case Boon.TallTrunk: return !under && Can(Power.Company);
                case Boon.WideRoots: case Boon.FarSeeds: return Can(Power.Company);
                case Boon.Thrift: return Hungry && p.Kind.Nature != Nature.Nitrogen;
                case Boon.SweetSap: return Cold && !p.Kind.Evergreen;
                default: return true;
            }
        }

        /// <summary>How much less the next ring costs once a part is cut back.</summary>
        public int PruneGain(Plant p, Part part)
        {
            if (Lays) return 0;
            double worth = 0;
            for (int k = 1; k <= PruneSize(p, part); k++) worth += Base * p.Kind.Price * Math.Pow(Dearer, p.Living - k);
            return Math.Min(GrowCost(p, Part.Trunk) - 1, (int)Math.Round(worth * CutGives));
        }
        /// <summary>A cut takes off this many growths of a part at once, if it has them, and this much of what they would cost now goes into the trunk.</summary>
        public const int CutTakes = 2;
        const double CutGives = 0.6;
        /// <summary>Whether what is cut off is laid on the ground now, and not into the trunk.</summary>
        public bool Lays => S.toGround && Can(Power.Cover);
        public int PruneSize(Plant p, Part part) => Math.Min(CutTakes, p.parts[(int)part]);
        int SeasonCount => S.day / SeasonDays + 1;
        /// <summary>Whether it was cut back in this season already. A tree has to heal before it can be cut again.</summary>
        public bool Heals(Plant p) => p.cut == SeasonCount;
        public bool CanPrune(int place, bool under, Part part)
        {
            var p = At(place, under);
            return !S.over && S.offer == 0 && part != Part.Trunk && Can(Power.Prune) && p.Here && p.parts[(int)part] > 0 && !Heals(p)
                && (Lays ? S.places[place].cover < MostCover : HasRoom(place, under, Part.Trunk) && PruneGain(p, part) > 0 || Raises(p, part));
        }

        /// <summary>Whether a cut would lift the crown, so that more light slips through beneath it.</summary>
        public bool Raises(Plant p, Part part) => part == Part.Branches && Can(Power.Raise) && p.raised < MostRaised;

        /// <summary>What one part loses when it is cut back once.</summary>
        public int PruneLoss(Plant p, Part part) => Loss(p, part, PruneSize(p, part));
        static int Loss(Plant p, Part part, int growths) => p.parts[(int)part] == 0 ? 0 : (p.size[(int)part] - p.Kind.First[(int)part]) * growths / p.parts[(int)part];

        /// <summary>Cuts back one growth. The tree burns less, its next growth costs less, and what it put into the growth goes into the trunk.</summary>
        public bool Prune(int place, bool under, Part part)
        {
            if (!CanPrune(place, under, part)) return false;
            var p = At(place, under);
            if (Lays) S.places[place].cover = Math.Min(MostCover, S.places[place].cover + CoverDays * PruneSize(p, part));
            else if (p.Rings < MostRings) p.laid += PruneGain(p, part);
            if (Raises(p, part)) p.raised++;
            p.size[(int)part] -= PruneLoss(p, part);
            p.parts[(int)part] -= PruneSize(p, part);
            p.cut = SeasonCount;
            return true;
        }

        public bool Choose(int index)
        {
            if (S.offer == 0 || index < 0 || index >= S.choices.Count) return false;
            int what = S.offer, choice = S.choices[index];
            S.offer = 0;
            S.choices.Clear();
            if (what == 3) { Rule(choice); return true; }
            if (what == 2) { S.friends.Add(choice); if (choice == Friend.Bees) S.freeSapling = true; return true; }
            var p = At(S.offerPlace, S.offerUnder);
            p.boons.Add(choice);
            if (Fated(Portent.TwoGifts) && p.Rings == 1 && p.boons.Count == 1) OfferBoons();
            return true;
        }

        public const int CartPays = 40;

        /// <summary>Lets a plant fall. It feeds the soil, and what waited beneath a tree has the light.</summary>
        public bool Fell(int place, bool under)
        {
            var p = S.places[place];
            var q = At(place, under);
            if (S.over || S.offer != 0 || !q.Here) return false;
            p.logs += q.age;
            for (int k = 0; k < q.age; k++) Enrich(place);
            if (Cart) S.sugar += CartPays * q.Rings;
            q.Clear();
            if (!under && p.under.Here && !p.under.Kind.UnderOnly)
            {
                p.tree.Take(p.under);
                if (Can(Power.Gap)) p.tree.eager = S.day + YearDays;
            }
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

        /// <summary>The greatest tree that the player has grown, or null.</summary>
        public Plant Greatest()
        {
            Plant best = null;
            foreach (var p in S.places) if (p.tree.Here && !p.tree.old && (best == null || p.tree.Growths > best.Growths)) best = p.tree;
            return best;
        }
    }
}
