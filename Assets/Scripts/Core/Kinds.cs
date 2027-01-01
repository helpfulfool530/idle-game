using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>What sets one kind of tree apart from another. Each is something the real tree is known for.</summary>
    public enum Nature { Evergreen, Litter, Nitrogen, Hospitable, RainLover, DeepShade, ShadeWorker, EarlyLeaf, Berries, Hardy, OneRoot, Golden, Spire, Broad, Nimble }

    /// <summary>The four parts of a plant that sugar can grow.</summary>
    public enum Part { Leaves, Branches, Roots, Trunk }

    /// <summary>A kind of tree: how each part of it grows, and what it does for its neighbours.</summary>
    public sealed class Kind
    {
        public static readonly string[] Ages = { "Sapling", "Young", "Mature", "Ancient" };
        public const int Sapling = 0, Young = 1, Mature = 2, Ancient = 3;

        public string Id, Name, Latin, Words;
        public Nature Nature;
        /// <summary>For leaves, branches and roots: what a sapling has, and what each growth adds beyond the common measure. Leaves catch rays, branches
        /// reach rays, and roots draw water, each so many in a day.</summary>
        public int[] First, Adds;
        /// <summary>Sugar for its first growth. Each one after costs more.</summary>
        public int Price;
        /// <summary>Rays that slip through its crown to whatever grows below.</summary>
        public int Lets;
        /// <summary>Of two trees with trunks alike, the taller kind stands over the other.</summary>
        public int Height;
        public bool Evergreen, UnderOnly;
        /// <summary>Sugar that an alder of this age gives to everything next door.</summary>
        public static int AlderGives(int age) => age < Young ? 0 : 1 + 2 * age;
        /// <summary>On hungry soil, leaves next door that an alder of this age feeds. And rays that a spruce catches from the side when the sun is low.</summary>
        public static int AlderFeeds(int age) => 4 * age;
        public const int LowSun = 6;
        /// <summary>At home in shade, where a plant must live on little.</summary>
        public bool Frugal => UnderOnly || Nature == Nature.ShadeWorker;

        public static readonly IReadOnlyList<Kind> All = new[]
        {
            new Kind { Id = "pine", Name = "Pine", Latin = "Pinus", Nature = Nature.Evergreen, Evergreen = true, Lets = 6, Height = 3,
                First = new[] { 3, 7, 3 }, Adds = new[] { 0, 0, 0 }, Price = 7,
                Words = "Keeps its needles, so it works in every season, even winter." },
            new Kind { Id = "birch", Name = "Birch", Latin = "Betula", Nature = Nature.Litter, Lets = 10, Height = 1,
                First = new[] { 3, 7, 3 }, Adds = new[] { 0, 0, 0 }, Price = 6,
                Words = "Quick and cheap. Lets much light through, and each autumn its leaves make the soil richer here and next door." },
            new Kind { Id = "hazel", Name = "Hazel", Latin = "Corylus", Nature = Nature.EarlyLeaf, UnderOnly = true, Height = -9,
                First = new[] { 2, 3, 2 }, Adds = new[] { 0, 0, 0 }, Price = 6,
                Words = "Lives beneath other trees and burns little. Opens its leaves in early spring, before they close the roof." },
            new Kind { Id = "alder", Name = "Alder", Latin = "Alnus", Nature = Nature.Nitrogen, Lets = 6, Height = 0,
                First = new[] { 2, 3, 4 }, Adds = new[] { 0, 0, 1 }, Price = 9,
                Words = $"Its roots feed the soil. Everything next door makes {AlderGives(Young)} more sugar when it is young, and {AlderGives(Ancient)} when it is ancient. On hungry soil it also feeds their leaves, and needs nothing itself." },
            new Kind { Id = "oak", Name = "Oak", Latin = "Quercus", Nature = Nature.Hospitable, Lets = 4, Height = 2,
                First = new[] { 2, 3, 3 }, Adds = new[] { 1, 1, 1 }, Price = 13,
                Words = "Slow and great. Once mature, it makes 1 more sugar for every friend in the wood, and once ancient, 2." },
            new Kind { Id = "rowan", Name = "Rowan", Latin = "Sorbus", Nature = Nature.Berries, Lets = 10, Height = -1,
                First = new[] { 2, 3, 3 }, Adds = new[] { 0, 0, 0 }, Price = 7,
                Words = "Once mature, birds eat its berries, and each autumn they plant a sapling in an empty place." },
            new Kind { Id = "willow", Name = "Willow", Latin = "Salix", Nature = Nature.RainLover, Lets = 6, Height = 0,
                First = new[] { 3, 3, 5 }, Adds = new[] { 1, 0, 2 }, Price = 10,
                Words = "Drinks deep. Cloud and rain do not dim it." },
            new Kind { Id = "beech", Name = "Beech", Latin = "Fagus", Nature = Nature.DeepShade, Lets = 0, Height = 4,
                First = new[] { 2, 4, 3 }, Adds = new[] { 1, 2, 0 }, Price = 13,
                Words = "Lets no ray slip by, and reaches further over its neighbours than any other. Little grows below it." },
            new Kind { Id = "yew", Name = "Yew", Latin = "Taxus", Nature = Nature.ShadeWorker, Evergreen = true, Lets = 2, Height = -3,
                First = new[] { 2, 2, 2 }, Adds = new[] { 0, 0, 0 }, Price = 10,
                Words = "Burns little. In the shade of another tree, one ray does the work of two." },
            new Kind { Id = "juniper", Name = "Juniper", Latin = "Juniperus", Nature = Nature.Hardy, Evergreen = true, Lets = 8, Height = -2,
                First = new[] { 2, 4, 3 }, Adds = new[] { 0, 0, 0 }, Price = 10,
                Words = "Slow and hardy. Each drink does the work of two, no water leaves through its skin, and it finds a little in soil that is dry to all others." },
            new Kind { Id = "aspen", Name = "Aspen", Latin = "Populus tremula", Nature = Nature.OneRoot, Lets = 8, Height = 2,
                First = new[] { 3, 6, 4 }, Adds = new[] { 0, 0, 0 }, Price = 8,
                Words = "All aspens are one tree. They drink from each other's places and live on the best soil among them. Each spring a grown one sends up a shoot in an empty place beside it." },
            new Kind { Id = "larch", Name = "Larch", Latin = "Larix", Nature = Nature.Golden, Lets = 8, Height = 4,
                First = new[] { 3, 5, 3 }, Adds = new[] { 1, 0, 0 }, Price = 10,
                Words = "A conifer that drops its needles. In spring all of them open again, whatever its store may hold." },
            new Kind { Id = "spruce", Name = "Spruce", Latin = "Picea", Nature = Nature.Spire, Evergreen = true, Lets = 2, Height = 5,
                First = new[] { 3, 5, 3 }, Adds = new[] { 0, 0, 0 }, Price = 10,
                Words = $"Narrow as a church spire. Snow slides off it, and when the sun stands low, in every season but summer, it catches {LowSun} more rays." },
            new Kind { Id = "lime", Name = "Lime", Latin = "Tilia", Nature = Nature.Broad, Lets = 2, Height = 3,
                First = new[] { 2, 4, 3 }, Adds = new[] { 1, 1, 0 }, Price = 12,
                Words = $"Broad thin leaves, that lie side by side like tiles. There is room in each for {Wood.Hands + Wood.BroadHands} hands, not {Wood.Hands}." },
            new Kind { Id = "maple", Name = "Maple", Latin = "Acer", Nature = Nature.Nimble, Lets = 4, Height = 2,
                First = new[] { 3, 5, 3 }, Adds = new[] { 0, 0, 0 }, Price = 11,
                Words = "Its leaves are never caught napping. Every day their hands change places by themselves, just as the light asks." },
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
            DeepRoots = 6, WideRoots = 7, StoutTrunk = 8, TallTrunk = 9, SlowHeart = 10, FarSeeds = 11, Thrift = 12, SweetSap = 13;
        /// <summary>What each gives. The rules and the words on the cards both read these.</summary>
        public const int Catches = 8, ShadeGives = 6, Reaches = 8, Lets = 6, BelowGives = 5, Draws = 8, Brings = 8, Stores = 50, Thrifts = 8, Spares = 2;

        public static readonly IReadOnlyList<Boon> All = new[]
        {
            new Boon("many_leaves", "Leaves", "Many Leaves", $"Catches {Catches} more rays."),
            new Boon("shade_leaves", "Leaves", "Shade Leaves", $"Makes {ShadeGives} more sugar on any day when half its leaves are in shade."),
            new Boon("waxed_leaves", "Leaves", "Waxed Leaves", "Drinks half as much."),
            new Boon("early_leaves", "Leaves", "Early Leaves", "Opens on the first day of spring, and keeps its leaves until winter."),
            new Boon("wide_branches", "Branches", "Wide Branches", $"Reaches {Reaches} more rays, and further over its lower neighbours."),
            new Boon("high_branches", "Branches", "High Branches", $"Lets {Lets} more rays through. What grows below makes {BelowGives} more sugar."),
            new Boon("deep_roots", "Roots", "Deep Roots", $"Draws {Draws} more water, and brings up {Brings} a day from deep below."),
            new Boon("wide_roots", "Roots", "Wide Roots", "Drinks from the soil next door as well."),
            new Boon("stout_trunk", "Trunk", "Stout Trunk", $"Stores {Stores} more water for dry days."),
            new Boon("tall_trunk", "Trunk", "Tall Trunk", "Stands above every tree beside it."),
            new Boon("slow_heart", "Trunk", "Slow Heart", $"Burns {Spares} less sugar a day."),
            new Boon("far_seeds", "Seeds", "Far Seeds", "Each autumn, one of its seeds sprouts in an empty place."),
            new Boon("thrifty_leaves", "Leaves", "Thrifty Leaves", $"On hungry soil, {Thrifts} more of its leaves are fed."),
            new Boon("sweet_sap", "Trunk", "Sweet Sap", "Frost never takes its leaves, in spring or in autumn."),
        };
    }

    /// <summary>Something that comes to live in the wood, one each spring.</summary>
    public sealed class Friend
    {
        public readonly string Id, Name, Words;
        Friend(string id, string name, string words) { Id = id; Name = name; Words = words; }

        public const int Bluebells = 0, Ferns = 1, Moss = 2, Fungus = 3, Worms = 4, Jay = 5, Bees = 6, Woodpecker = 7, Beetles = 8, Owl = 9;
        /// <summary>What some of them give or take. The rules and the words on the cards both read these.</summary>
        public const int BluebellsGive = 12, FernsGive = 5, MossHolds = 25, FungusTakes = 5;

        public static readonly IReadOnlyList<Friend> All = new[]
        {
            new Friend("bluebells", "Bluebells", $"In early spring they turn the light under bare trees into sugar, up to {BluebellsGive} in each place."),
            new Friend("ferns", "Ferns", $"Rays that reach the ground make sugar, up to {FernsGive} in each place."),
            new Friend("moss", "Moss", $"Every place holds {MossHolds} more water."),
            new Friend("fungus", "Fungus", $"Every tree can drink from any place, for {FungusTakes} sugar a day."),
            new Friend("worms", "Earthworms", "Each autumn they pull fallen leaves down, and the soil under each broadleaf grows richer."),
            new Friend("jay", "The Jay", "Each autumn it buries an acorn in an empty place."),
            new Friend("bees", "Wild Bees", "Each spring, one sapling costs nothing."),
            new Friend("woodpecker", "Woodpecker", "Picks out grubs, so every grown tree burns 1 less sugar."),
            new Friend("beetles", "Stag Beetles", "Fallen trees leave twice the black earth."),
            new Friend("owl", "The Owl", "Hunts the voles that gnaw saplings. Every sapling grows for half the sugar."),
        };
    }
}
