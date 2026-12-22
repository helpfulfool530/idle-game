using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>What sets one kind of tree apart from another. Each is something the real tree is known for.</summary>
    public enum Nature { Evergreen, Litter, Nitrogen, Hospitable, RainLover, DeepShade, ShadeWorker, EarlyLeaf, Berries }

    /// <summary>A kind of tree: how it grows through its four ages, and what it does for its neighbours.</summary>
    public sealed class Kind
    {
        public static readonly string[] Ages = { "Sapling", "Young", "Mature", "Ancient" };
        public const int Sapling = 0, Young = 1, Mature = 2, Ancient = 3;

        public string Id, Name, Latin, Words;
        public Nature Nature;
        /// <summary>At each age: leaves that can catch a ray, water its roots can draw in a day, and sugar to reach the age.</summary>
        public int[] Leaves, Roots, Cost;
        /// <summary>Rays that slip through its crown to whatever grows below.</summary>
        public int Lets;
        /// <summary>Of two trees of one age, the taller kind stands over the other.</summary>
        public int Height;
        public bool Evergreen, UnderOnly, StandsStorms;
        /// <summary>Black earth to write it into the book.</summary>
        public int Page;

        public static readonly IReadOnlyList<Kind> All = new[]
        {
            new Kind { Id = "pine", Name = "Pine", Latin = "Pinus", Nature = Nature.Evergreen, Evergreen = true, Lets = 3, Height = 5,
                Leaves = new[] { 2, 5, 8, 12 }, Roots = new[] { 3, 5, 8, 11 }, Cost = new[] { 5, 12, 50, 190 }, Page = 0,
                Words = "Keeps its needles, so it works in every season, even winter." },
            new Kind { Id = "birch", Name = "Birch", Latin = "Betula", Nature = Nature.Litter, Lets = 4, Height = 3,
                Leaves = new[] { 3, 6, 9, 11 }, Roots = new[] { 3, 6, 9, 10 }, Cost = new[] { 4, 9, 38, 160 }, Page = 6,
                Words = "Quick and cheap. Lets much light through, and its fallen leaves enrich the soil here and next door." },
            new Kind { Id = "hazel", Name = "Hazel", Latin = "Corylus", Nature = Nature.EarlyLeaf, UnderOnly = true, Height = 0,
                Leaves = new[] { 2, 4, 6, 8 }, Roots = new[] { 2, 4, 6, 8 }, Cost = new[] { 5, 10, 34, 110 }, Page = 10,
                Words = "Grows beneath other trees. Opens its leaves in early spring, before they close the roof." },
            new Kind { Id = "alder", Name = "Alder", Latin = "Alnus", Nature = Nature.Nitrogen, Lets = 3, Height = 2,
                Leaves = new[] { 2, 5, 8, 10 }, Roots = new[] { 4, 7, 10, 12 }, Cost = new[] { 6, 14, 52, 180 }, Page = 16,
                Words = "Its roots feed the soil. Every tree next door makes more sugar." },
            new Kind { Id = "oak", Name = "Oak", Latin = "Quercus", Nature = Nature.Hospitable, Lets = 2, Height = 4,
                Leaves = new[] { 2, 5, 11, 18 }, Roots = new[] { 3, 6, 11, 17 }, Cost = new[] { 8, 20, 75, 260 }, Page = 24,
                Words = "Slow and great. Makes more sugar for every friend that lives in the wood." },
            new Kind { Id = "rowan", Name = "Rowan", Latin = "Sorbus", Nature = Nature.Berries, Lets = 4, Height = 1,
                Leaves = new[] { 2, 5, 7, 9 }, Roots = new[] { 3, 5, 7, 9 }, Cost = new[] { 6, 13, 45, 150 }, Page = 32,
                Words = "Birds eat its berries, and each autumn they plant a sapling in an empty place." },
            new Kind { Id = "willow", Name = "Willow", Latin = "Salix", Nature = Nature.RainLover, Lets = 3, Height = 2,
                Leaves = new[] { 3, 7, 12, 16 }, Roots = new[] { 5, 10, 15, 20 }, Cost = new[] { 7, 18, 66, 220 }, Page = 42,
                Words = "Drinks deep. Cloud and rain do not dim it." },
            new Kind { Id = "beech", Name = "Beech", Latin = "Fagus", Nature = Nature.DeepShade, Lets = 0, Height = 6,
                Leaves = new[] { 2, 6, 13, 21 }, Roots = new[] { 3, 6, 12, 19 }, Cost = new[] { 9, 22, 85, 290 }, Page = 54,
                Words = "Catches every ray, and spreads far over its neighbours. Little grows below it." },
            new Kind { Id = "yew", Name = "Yew", Latin = "Taxus", Nature = Nature.ShadeWorker, Evergreen = true, StandsStorms = true, Lets = 1, Height = 0,
                Leaves = new[] { 2, 4, 7, 12 }, Roots = new[] { 2, 4, 7, 11 }, Cost = new[] { 9, 24, 80, 250 }, Page = 70,
                Words = "In the shade of another tree, one ray does the work of two. Storms do not fell it." },
        };

        public static int Find(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
            return -1;
        }
    }

    /// <summary>A choice made each time a tree reaches a new age.</summary>
    public sealed class Boon
    {
        public readonly string Id, Part, Name, Words;
        Boon(string id, string part, string name, string words) { Id = id; Part = part; Name = name; Words = words; }

        public const int ManyLeaves = 0, ShadeLeaves = 1, WaxedLeaves = 2, EarlyLeaves = 3, WideBranches = 4, HighBranches = 5,
            DeepRoots = 6, WideRoots = 7, StoutTrunk = 8, TallTrunk = 9, SlowHeart = 10, FarSeeds = 11;

        public static readonly IReadOnlyList<Boon> All = new[]
        {
            new Boon("many_leaves", "Leaves", "Many Leaves", "Catches 4 more rays."),
            new Boon("shade_leaves", "Leaves", "Shade Leaves", "Makes 4 more sugar on any day when half its leaves are in shade."),
            new Boon("waxed_leaves", "Leaves", "Waxed Leaves", "Drinks half as much."),
            new Boon("early_leaves", "Leaves", "Early Leaves", "Opens on the first day of spring, and keeps its leaves until winter."),
            new Boon("wide_branches", "Branches", "Wide Branches", "Takes 2 more rays from above each lower neighbour."),
            new Boon("high_branches", "Branches", "High Branches", "Lets 3 more rays through. What grows below makes 3 more sugar."),
            new Boon("deep_roots", "Roots", "Deep Roots", "Draws 5 more water, and brings up 4 a day from deep below."),
            new Boon("wide_roots", "Roots", "Wide Roots", "Drinks from the soil next door as well."),
            new Boon("stout_trunk", "Trunk", "Stout Trunk", "Stores 30 water for dry days."),
            new Boon("tall_trunk", "Trunk", "Tall Trunk", "Stands above every tree of its own age."),
            new Boon("slow_heart", "Trunk", "Slow Heart", "Burns no sugar to stay alive."),
            new Boon("far_seeds", "Seeds", "Far Seeds", "Each autumn, one of its seeds sprouts in an empty place."),
        };
    }

    /// <summary>Something that comes to live in the wood, one each spring.</summary>
    public sealed class Friend
    {
        public readonly string Id, Name, Words;
        Friend(string id, string name, string words) { Id = id; Name = name; Words = words; }

        public const int Bluebells = 0, Ferns = 1, Moss = 2, Fungus = 3, Worms = 4, Jay = 5, Bees = 6, Woodpecker = 7, Beetles = 8, Owl = 9;

        public static readonly IReadOnlyList<Friend> All = new[]
        {
            new Friend("bluebells", "Bluebells", "In early spring they turn the light under bare trees into sugar, up to 6 in each place."),
            new Friend("ferns", "Ferns", "Rays that reach the ground make sugar, up to 3 in each place."),
            new Friend("moss", "Moss", "Every place holds 12 more water."),
            new Friend("fungus", "Fungus", "Threads join all the roots, so every tree can drink from any place. Costs 3 sugar a day."),
            new Friend("worms", "Earthworms", "Each autumn they pull fallen leaves down, and the soil under each broadleaf grows richer."),
            new Friend("jay", "The Jay", "Each autumn it buries an acorn in an empty place."),
            new Friend("bees", "Wild Bees", "Each spring, one sapling costs nothing."),
            new Friend("woodpecker", "The Woodpecker", "Picks out grubs, so every tree burns 1 less sugar."),
            new Friend("beetles", "Stag Beetles", "Fallen trees leave twice the black earth."),
            new Friend("owl", "The Owl", "Hunts the voles that gnaw saplings. Saplings grow up for 6 less sugar."),
        };
    }
}
