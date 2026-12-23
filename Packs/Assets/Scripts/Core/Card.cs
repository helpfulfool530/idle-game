using System.Collections.Generic;

namespace LiberSeminum
{
    public enum Sort { Tree, Helper, Root, Sky }

    /// <summary>What a card is for, shown by a badge wherever the card or its tree is seen.</summary>
    public enum Role { Attack, Defense, Sugar, Support }

    /// <summary>What a tree or helper does to the creatures that come out of the margins.</summary>
    public enum Strike
    {
        None,
        Drop,   // one creature in reach
        Burst,  // every creature close to where it lands
        Far,    // one creature anywhere, the one nearest the First Pine
        Bitten, // whoever bites this tree
        Row,    // every creature in the row
        Strongest, // the one with most life left, anywhere
        Heal,   // no creature: mends the tree it lives in and the trees beside it
        Sow,    // no creature: hides a seed in an empty plot
    }

    /// <summary>One card of the herbal: what it does in the game, and one true thing about it.</summary>
    public sealed class Card
    {
        public string Id, Name, Latin, Does, Gloss;
        public Sort Sort;
        public int Packet;           // which packet it is found in
        public int Weight;           // how many of it lie in that packet's sheaf
        public bool Evergreen, LovesShade;

        // Trees, by stage: seedling, sapling, tree, ancient.
        public int[] Leaves, Health, Power;
        public int[] Seconds;        // to grow out of each stage
        public int[] Feeds;          // leaves given to each tree beside it
        public int[] Lends;          // sugar lent by the root: how much harder each fighting tree beside it strikes, for every second between its strikes

        public Strike Strike;
        public double Every = 2, Reach = 2;
        public bool Sticky;

        public bool IsTree => Sort == Sort.Tree;

        /// <summary>Follows from what the card does, so that a badge never says anything the rules do not.</summary>
        public Role Role =>
            Strike == Strike.Bitten ? Role.Defense
            : Strike == Strike.Heal || Strike == Strike.Sow || Feeds != null || Sort == Sort.Root || Id == "rain" ? Role.Support
            : Strike == Strike.None ? Role.Sugar
            : Role.Attack;
        public static readonly string[] RoleNames = { "Attack", "Defense", "Sugar", "Support" };
        public static readonly string[] RoleNotes = { "strikes creatures", "hurts what bites it", "makes the most sugar", "helps the other trees" };

        public const int Stages = 4;
        public static readonly string[] StageNames = { "Seedling", "Sapling", "Tree", "Ancient" };

        public static readonly IReadOnlyList<Card> All = new List<Card>
        {
            // ---------- the packet of the clearing ----------
            new Card { Id = "pine", Name = "Pine", Latin = "Pinus", Sort = Sort.Tree, Packet = 0, Weight = 5, Evergreen = true,
                Leaves = new[] { 1, 2, 4, 7 }, Health = new[] { 10, 22, 45, 90 }, Power = new[] { 1, 2, 4, 7 }, Seconds = new[] { 70, 160, 330 },
                Strike = Strike.Drop, Every = 1.5, Reach = 2.6, Sticky = true,
                Does = "Throws resin at what comes near, and slows it. Green in winter.",
                Gloss = "A pine keeps its needles for years. Their thick wax holds water in, so they can go on making sugar on mild winter days." },
            new Card { Id = "birch", Name = "Birch", Latin = "Betula", Sort = Sort.Tree, Packet = 0, Weight = 6, Lends = new[] { 0, 1, 2, 4 },
                Leaves = new[] { 3, 6, 11, 17 }, Health = new[] { 6, 12, 24, 45 }, Power = new[] { 0, 0, 0, 0 }, Seconds = new[] { 40, 90, 200 },
                Does = "Many leaves, soon grown. Lends sugar by the root, so fighters beside it strike harder. Wants full sun.",
                Gloss = "Birch is among the first trees on open ground. Its small thin leaves need bright light, and it dies out when taller trees shade it." },
            new Card { Id = "hazel", Name = "Hazel", Latin = "Corylus", Sort = Sort.Tree, Packet = 0, Weight = 5, LovesShade = true,
                Leaves = new[] { 1, 2, 3, 5 }, Health = new[] { 8, 16, 30, 55 }, Power = new[] { 1, 2, 3, 5 }, Seconds = new[] { 50, 120, 240 },
                Strike = Strike.Drop, Every = 0.8, Reach = 1.6,
                Does = "Throws nuts quickly at what comes close. Does best in shade.",
                Gloss = "Hazel lives under taller trees. It opens its leaves in early spring and makes sugar before the canopy closes above it." },
            new Card { Id = "tit", Name = "Titmouse", Latin = "Parus", Sort = Sort.Helper, Packet = 0, Weight = 3,
                Power = new[] { 1 }, Strike = Strike.Far, Every = 0.9,
                Does = "Nests in a tree, and pecks at creatures anywhere on the page.",
                Gloss = "A pair of tits can carry several hundred caterpillars a day to one nest. Every caterpillar gone is a leaf left to catch light." },
            new Card { Id = "longday", Name = "The Long Day", Latin = "Solstitium", Sort = Sort.Sky, Packet = 0, Weight = 3,
                Does = "The sun stands still: five breaths of sugar at once.",
                Gloss = "Leaves count daylight. Around midsummer a tree has twice as many hours to make sugar as it has at midwinter." },

            // ---------- the packet of the stream ----------
            new Card { Id = "alder", Name = "Alder", Latin = "Alnus", Sort = Sort.Tree, Packet = 1, Weight = 5, Feeds = new[] { 1, 2, 3, 5 }, Lends = new[] { 0, 1, 3, 6 },
                Leaves = new[] { 1, 2, 4, 6 }, Health = new[] { 10, 20, 38, 70 }, Power = new[] { 0, 0, 0, 0 }, Seconds = new[] { 50, 120, 240 },
                Does = "Feeds the soil: each tree beside it has more leaves and strikes harder, the more as the alder grows.",
                Gloss = "Bacteria in the alder's root knots turn nitrogen from the air into plant food. Leaves need nitrogen to build the green that catches light." },
            new Card { Id = "willow", Name = "Willow", Latin = "Salix", Sort = Sort.Tree, Packet = 1, Weight = 5,
                Leaves = new[] { 2, 3, 6, 10 }, Health = new[] { 14, 32, 65, 130 }, Power = new[] { 1, 3, 6, 11 }, Seconds = new[] { 40, 110, 220 },
                Strike = Strike.Bitten,
                Does = "Bitter bark: whatever bites it is hurt.",
                Gloss = "Willow bark holds bitter salicin, which keeps many creatures from eating it. The tree builds it out of sugar from its leaves." },
            new Card { Id = "hedgehog", Name = "Hedgehog", Latin = "Erinaceus", Sort = Sort.Helper, Packet = 1, Weight = 3,
                Power = new[] { 3 }, Strike = Strike.Row, Every = 3,
                Does = "Lives under a tree, and rolls along its row through everything there.",
                Gloss = "Hedgehogs eat slugs, beetles and caterpillars through the night, and shelter by day in the fallen leaves of the wood." },
            new Card { Id = "rain", Name = "Soft Rain", Latin = "Pluvia", Sort = Sort.Sky, Packet = 1, Weight = 3,
                Does = "Mends every tree, and each grows as if a while had passed.",
                Gloss = "A leaf splits water to make sugar, and the oxygen we breathe is what is left over. All of it comes from the water." },

            // ---------- the packet of the deep wood ----------
            new Card { Id = "oak", Name = "Oak", Latin = "Quercus", Sort = Sort.Tree, Packet = 2, Weight = 5,
                Leaves = new[] { 1, 4, 10, 20 }, Health = new[] { 14, 40, 100, 220 }, Power = new[] { 2, 5, 12, 24 }, Seconds = new[] { 90, 220, 420 },
                Strike = Strike.Burst, Every = 2.8, Reach = 2.2,
                Does = "Slow to grow, then mighty. Its acorns strike everything where they fall.",
                Gloss = "A big oak opens hundreds of thousands of leaves each spring. Some years it puts much of its sugar into one great crop of acorns." },
            new Card { Id = "yew", Name = "Yew", Latin = "Taxus", Sort = Sort.Tree, Packet = 2, Weight = 4, Evergreen = true, LovesShade = true,
                Leaves = new[] { 1, 2, 5, 9 }, Health = new[] { 16, 45, 110, 240 }, Power = new[] { 4, 9, 20, 40 }, Seconds = new[] { 100, 230, 440 },
                Strike = Strike.Bitten,
                Does = "Poison to whatever bites it. Does best in shade, and is green in winter.",
                Gloss = "Yew needles work in light so dim that most trees would starve. When the leaves above have fallen, winter is one of its good seasons." },
            new Card { Id = "threads", Name = "Golden Threads", Latin = "Cantharellus", Sort = Sort.Root, Packet = 2, Weight = 3,
                Does = "Laid at a tree's roots: it and the trees beside it mend with every breath and do not thirst.",
                Gloss = "Fungus threads wrap the tree's roots and bring it water and minerals. The tree pays them in sugar, for a fungus cannot make its own." },
            new Card { Id = "owl", Name = "Owl", Latin = "Strix", Sort = Sort.Helper, Packet = 2, Weight = 3,
                Power = new[] { 14 }, Strike = Strike.Strongest, Every = 3.5,
                Does = "Roosts in a tree, and strikes the strongest creature on the page.",
                Gloss = "Tawny owls nest in the hollows of old trees. By eating voles they save the bark and seedlings that voles would gnaw." },

            // ---------- the packet of the high wood ----------
            new Card { Id = "rowan", Name = "Rowan", Latin = "Sorbus", Sort = Sort.Tree, Packet = 3, Weight = 5,
                Leaves = new[] { 2, 4, 7, 12 }, Health = new[] { 12, 26, 55, 110 }, Power = new[] { 3, 7, 16, 32 }, Seconds = new[] { 50, 120, 260 },
                Strike = Strike.Far, Every = 2.2,
                Does = "Its berries call thrushes, which strike anywhere on the page.",
                Gloss = "Rowan fills its red berries with sugar as pay for birds. They eat the fruit and drop the seeds far from the parent tree." },
            new Card { Id = "beech", Name = "Beech", Latin = "Fagus", Sort = Sort.Tree, Packet = 3, Weight = 4, LovesShade = true, Lends = new[] { 1, 4, 9, 18 },
                Leaves = new[] { 3, 8, 20, 38 }, Health = new[] { 12, 32, 80, 170 }, Power = new[] { 0, 0, 0, 0 }, Seconds = new[] { 80, 190, 370 },
                Does = "The most leaves of all, and fighters beside it strike much harder. Once grown, it shades them.",
                Gloss = "A beech carries leaves of two makes: thick ones at the sunny top, thin wide ones below that live on the light which slips through." },
            new Card { Id = "woodpecker", Name = "Woodpecker", Latin = "Dendrocopos", Sort = Sort.Helper, Packet = 3, Weight = 3,
                Power = new[] { 6 }, Strike = Strike.Heal, Every = 2,
                Does = "Picks grubs from the bark: mends its tree and the trees beside it.",
                Gloss = "Just under the bark run the pipes that carry sugar down from the leaves. Grubs feed there, and woodpeckers dig them out." },
            new Card { Id = "squirrel", Name = "Squirrel", Latin = "Sciurus", Sort = Sort.Helper, Packet = 3, Weight = 2,
                Power = new[] { 1 }, Strike = Strike.Sow, Every = 30,
                Does = "Hides seeds: now and then a new seedling comes up, or a tree grows a ring.",
                Gloss = "Squirrels bury nuts for winter and forget some of them. A buried nut starts life on sugar and fat its parent tree packed inside." },
            new Card { Id = "knight", Name = "The Snail Knight", Latin = "Miles Limacis", Sort = Sort.Helper, Packet = 3, Weight = 1,
                Power = new[] { 40 }, Strike = Strike.Row, Every = 5,
                Does = "Rides his snail down the row and spares no one.",
                Gloss = "Scribes around 1300 drew knights fighting snails in the margins of many books. Nobody is sure why." },
        };

        public static int Find(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
            throw new KeyNotFoundException(id);
        }
    }

    /// <summary>A sealed packet, bought with sugar.</summary>
    public sealed class Packet
    {
        public string Name, From;
        public int Price;            // sugar for the first; every packet bought makes the next dearer

        public static readonly Packet[] All =
        {
            new Packet { Name = "The Clearing", From = "Open ground, first trees", Price = 20 },
            new Packet { Name = "The Stream", From = "Wet feet, rich soil", Price = 34 },
            new Packet { Name = "The Deep Wood", From = "Slow, dark and strong", Price = 56 },
            new Packet { Name = "The High Wood", From = "Berries, birds, a knight", Price = 84 },
        };
    }
}
