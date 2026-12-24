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
        Spear,  // the first creature in the row
        Drive,  // every creature in the row, and pushes them back
        Honey,  // no creature: brings sugar at every breath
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
        /// <summary>Seconds between the seeds that a full grown tree lets fall, or 0 if none of them come up.</summary>
        public double Sows;

        /// <summary>The wood that must be grown old before this card is in any packet, or null if it is there from the start.</summary>
        public string From;

        // The notes in the margin: using a card teaches two more things about it, and each makes the card better for ever.
        public string Deed;          // what is counted, as in "12 creatures driven off"
        public int[] Asks;           // how many for the second note, and for the third
        public string Second, Third; // what is then written
        public string Gives;         // what each of those notes gives
        public int NoteLeaves, NotePower;


        public bool IsTree => Sort == Sort.Tree;

        /// <summary>Follows from what the card does, so that a badge never says anything the rules do not.</summary>
        public Role Role =>
            Strike == Strike.Bitten ? Role.Defense
            : Strike == Strike.Heal || Strike == Strike.Sow || Feeds != null || Sort == Sort.Root || Id == "rain" || Id == "holly" || Id == "wind" || Id == "greenman" ? Role.Support
            : Strike == Strike.None || Strike == Strike.Honey ? Role.Sugar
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
                Gloss = "A pine keeps its needles for years. Their thick wax holds water in, so they can go on making sugar on mild winter days.",
                Deed = "creatures driven off",
                Second = "Resin is made out of the tree's own sugar. It seals a wound in the bark, and traps the beetles that try to bore in.",
                Third = "A pine cone closes when the air is damp and opens when it is dry, for then the winged seeds will fly farther." },
            new Card { Id = "birch", Name = "Birch", Latin = "Betula", Sort = Sort.Tree, Packet = 0, Weight = 6, Lends = new[] { 0, 1, 2, 4 },
                Leaves = new[] { 3, 6, 11, 17 }, Health = new[] { 6, 12, 24, 45 }, Power = new[] { 0, 0, 0, 0 }, Seconds = new[] { 40, 90, 200 },
                Does = "Many leaves, soon grown. Lends sugar by the root, so fighters beside it strike harder. Wants full sun.",
                Gloss = "Birch is among the first trees on open ground. Its small thin leaves need bright light, and it dies out when taller trees shade it.",
                Deed = "grown to Ancient",
                Second = "White bark throws back the low sun of winter, so the trunk is not warmed by day only to split in the frost at night.",
                Third = "One birch can shed a million seeds in a year, each so light that the wind carries it like dust." },
            new Card { Id = "hazel", Name = "Hazel", Latin = "Corylus", Sort = Sort.Tree, Packet = 0, Weight = 5, LovesShade = true,
                Leaves = new[] { 1, 2, 3, 5 }, Health = new[] { 8, 16, 30, 55 }, Power = new[] { 1, 2, 3, 5 }, Seconds = new[] { 50, 120, 240 },
                Strike = Strike.Drop, Every = 0.8, Reach = 1.6,
                Does = "Throws nuts quickly at what comes close. Does best in shade.",
                Gloss = "Hazel lives under taller trees. It opens its leaves in early spring and makes sugar before the canopy closes above it.",
                Deed = "creatures driven off",
                Second = "Hazel hangs out its catkins in late winter, before any leaf is open to stop the pollen on the wind.",
                Third = "Cut to the ground, a hazel sends up new rods from the sugar kept in its roots. Hazels cut again and again have lived for centuries." },
            new Card { Id = "tit", Name = "Titmouse", Latin = "Parus", Sort = Sort.Helper, Packet = 0, Weight = 3,
                Power = new[] { 2 }, Strike = Strike.Far, Every = 0.9,
                Does = "Nests in a tree, and pecks at creatures anywhere on the page.",
                Gloss = "A pair of tits can carry several hundred caterpillars a day to one nest. Every caterpillar gone is a leaf left to catch light.",
                Deed = "creatures driven off",
                Second = "Tits time their eggs so that the young are hungriest in the weeks when there are most caterpillars.",
                Third = "Chewed leaves give off a scent. In trials, great tits found their way by it to the trees with caterpillars." },
            new Card { Id = "longday", Name = "The Long Day", Latin = "Solstitium", Sort = Sort.Sky, Packet = 0, Weight = 3,
                Does = "The sun stands still: five breaths of sugar at once.",
                Gloss = "Leaves count daylight. Around midsummer a tree has twice as many hours to make sugar as it has at midwinter.",
                Deed = "times used",
                Second = "More light makes more sugar only up to a point. At noon in full sun most leaves already work as fast as they can.",
                Third = "Many trees tell the season by the length of the night, and stop growing when the nights draw out." },

            // ---------- the packet of the stream ----------
            new Card { Id = "alder", Name = "Alder", Latin = "Alnus", Sort = Sort.Tree, Packet = 1, Weight = 5, Feeds = new[] { 1, 2, 3, 5 }, Lends = new[] { 0, 1, 3, 6 },
                Leaves = new[] { 1, 2, 4, 6 }, Health = new[] { 10, 20, 38, 70 }, Power = new[] { 0, 0, 0, 0 }, Seconds = new[] { 50, 120, 240 },
                Does = "Feeds the soil: each tree beside it has more leaves and strikes harder, the more as the alder grows.",
                Gloss = "Bacteria in the alder's root knots turn nitrogen from the air into plant food. Leaves need nitrogen to build the green that catches light.",
                Deed = "grown to Ancient",
                Second = "Alder drops its leaves still green. It has nitrogen to spare, and need not draw it back in as other trees do.",
                Third = "Alder wood that is kept under water lasts for centuries, so it was used for piles and sluice gates." },
            new Card { Id = "willow", Name = "Willow", Latin = "Salix", Sort = Sort.Tree, Packet = 1, Weight = 5,
                Leaves = new[] { 2, 3, 6, 10 }, Health = new[] { 14, 32, 65, 130 }, Power = new[] { 1, 3, 6, 11 }, Seconds = new[] { 40, 110, 220 },
                Strike = Strike.Bitten,
                Does = "Bitter bark: whatever bites it is hurt.",
                Gloss = "Willow bark holds bitter salicin, which keeps many creatures from eating it. The tree builds it out of sugar from its leaves.",
                Deed = "creatures driven off",
                Second = "A willow twig pushed into wet earth will take root and become a tree.",
                Third = "Willow roots weave a mesh along the stream, and hold the bank together when the water is high." },
            new Card { Id = "hedgehog", Name = "Hedgehog", Latin = "Erinaceus", Sort = Sort.Helper, Packet = 1, Weight = 3,
                Power = new[] { 3 }, Strike = Strike.Row, Every = 3,
                Does = "Lives under a tree, and rolls along its row through everything there.",
                Gloss = "Hedgehogs eat slugs, beetles and caterpillars through the night, and shelter by day in the fallen leaves of the wood.",
                Deed = "creatures driven off",
                Second = "In its winter sleep a hedgehog's heart slows from almost two hundred beats a minute to about twenty.",
                Third = "A hedgehog has some five thousand spines. Each is a hollow hair, made of the same stuff as your nails." },
            new Card { Id = "rain", Name = "Soft Rain", Latin = "Pluvia", Sort = Sort.Sky, Packet = 1, Weight = 3,
                Does = "Mends every tree, and each grows as if a while had passed.",
                Gloss = "A leaf splits water to make sugar, and the oxygen we breathe is what is left over. All of it comes from the water.",
                Deed = "times used",
                Second = "Leaves take in air through tiny mouths, and lose water by the same door. In drought they shut them, and sugar-making stops.",
                Third = "Nearly all the water a tree drinks goes out again through its leaves. That pull is what lifts the rest from the roots." },

            // ---------- the packet of the deep wood ----------
            new Card { Id = "oak", Name = "Oak", Latin = "Quercus", Sort = Sort.Tree, Packet = 2, Weight = 5,
                Leaves = new[] { 1, 4, 10, 20 }, Health = new[] { 14, 40, 100, 220 }, Power = new[] { 2, 5, 12, 24 }, Seconds = new[] { 90, 220, 420 },
                Strike = Strike.Burst, Every = 2.8, Reach = 2.2,
                Does = "Slow to grow, then mighty. Its acorns strike everything where they fall.",
                Gloss = "A big oak opens hundreds of thousands of leaves each spring. Some years it puts much of its sugar into one great crop of acorns.",
                Deed = "creatures driven off",
                Second = "Caterpillars often eat an oak's first leaves. It keeps sugar back, and opens a second set around midsummer.",
                Third = "More than two thousand kinds of animal, fungus and lichen have been found living with the oaks of Britain." },
            new Card { Id = "yew", Name = "Yew", Latin = "Taxus", Sort = Sort.Tree, Packet = 2, Weight = 4, Evergreen = true, LovesShade = true,
                Leaves = new[] { 1, 2, 5, 9 }, Health = new[] { 16, 45, 110, 240 }, Power = new[] { 4, 9, 20, 40 }, Seconds = new[] { 100, 230, 440 },
                Strike = Strike.Bitten,
                Does = "Poison to whatever bites it. Does best in shade, and is green in winter.",
                Gloss = "Yew needles work in light so dim that most trees would starve. When the leaves above have fallen, winter is one of its good seasons.",
                Deed = "creatures driven off",
                Second = "Every part of a yew is poison but the red flesh around the seed, which birds eat.",
                Third = "Old yews go hollow and live on. Some in churchyards are thought to be well over a thousand years old." },
            new Card { Id = "threads", Name = "Golden Threads", Latin = "Cantharellus", Sort = Sort.Root, Packet = 2, Weight = 3,
                Does = "Laid at a tree's roots: it and the trees beside it mend with every breath and do not thirst.",
                Gloss = "Fungus threads wrap the tree's roots and bring it water and minerals. The tree pays them in sugar, for a fungus cannot make its own.",
                Deed = "times laid",
                Second = "Fungus threads are far thinner than roots, so they reach the water in cracks that no root can enter.",
                Third = "One web of threads can join many trees. Sugar has been measured passing between them, though how much it matters is still argued." },
            new Card { Id = "owl", Name = "Owl", Latin = "Strix", Sort = Sort.Helper, Packet = 2, Weight = 3,
                Power = new[] { 14 }, Strike = Strike.Strongest, Every = 3.5,
                Does = "Roosts in a tree, and strikes the strongest creature on the page.",
                Gloss = "Tawny owls nest in the hollows of old trees. By eating voles they save the bark and seedlings that voles would gnaw.",
                Deed = "creatures driven off",
                Second = "The edges of an owl's feathers are soft and combed. They break up the rush of air, and it flies almost without a sound.",
                Third = "Many owls have one ear higher than the other, and can tell by sound alone just where a mouse is." },

            // ---------- the packet of the high wood ----------
            new Card { Id = "rowan", Name = "Rowan", Latin = "Sorbus", Sort = Sort.Tree, Packet = 3, Weight = 5,
                Leaves = new[] { 2, 4, 7, 12 }, Health = new[] { 12, 26, 55, 110 }, Power = new[] { 2, 5, 11, 22 }, Seconds = new[] { 50, 120, 260 },
                Strike = Strike.Far, Every = 2.2,
                Does = "Its berries call thrushes, which strike anywhere on the page.",
                Gloss = "Rowan fills its red berries with sugar as pay for birds. They eat the fruit and drop the seeds far from the parent tree.",
                Deed = "creatures driven off",
                Second = "Rowan grows higher on the mountains than almost any other tree of these lands.",
                Third = "A rowan seed seldom sprouts inside its berry. The flesh must be gone first, and a bird sees to that." },
            new Card { Id = "beech", Name = "Beech", Latin = "Fagus", Sort = Sort.Tree, Packet = 3, Weight = 4, LovesShade = true, Lends = new[] { 1, 4, 9, 18 },
                Leaves = new[] { 3, 8, 20, 38 }, Health = new[] { 12, 32, 80, 170 }, Power = new[] { 0, 0, 0, 0 }, Seconds = new[] { 80, 190, 370 }, Sows = 45,
                Does = "The most leaves of all, and fighters beside it strike much harder. Once grown it shades them, and drops nuts that sprout.",
                Gloss = "A beech carries leaves of two makes: thick ones at the sunny top, thin wide ones below that live on the light which slips through.",
                Deed = "grown to Ancient",
                Second = "Beech shade is so deep that little grows below it but flowers that bloom before its leaves are open.",
                Third = "In some years beeches drop more nuts than all the mice and birds can eat, and then some are left to sprout." },
            new Card { Id = "woodpecker", Name = "Woodpecker", Latin = "Dendrocopos", Sort = Sort.Helper, Packet = 3, Weight = 3,
                Power = new[] { 6 }, Strike = Strike.Heal, Every = 2,
                Does = "Picks grubs from the bark: mends its tree and the trees beside it.",
                Gloss = "Just under the bark run the pipes that carry sugar down from the leaves. Grubs feed there, and woodpeckers dig them out.",
                Deed = "trees mended",
                Second = "A woodpecker's tongue is so long that it wraps around the back of the skull when it is drawn in.",
                Third = "Its old nest holes become homes for tits, bats and bees, which cannot dig their own." },
            new Card { Id = "squirrel", Name = "Squirrel", Latin = "Sciurus", Sort = Sort.Helper, Packet = 3, Weight = 2,
                Power = new[] { 1 }, Strike = Strike.Sow, Every = 30,
                Does = "Hides seeds: now and then a new seedling comes up, or a tree with fewer than three boughs grows.",
                Gloss = "Squirrels bury nuts for winter and forget some of them. A buried nut starts life on sugar and fat its parent tree packed inside.",
                Deed = "seeds hidden",
                Second = "A red squirrel strips a cone scale by scale for the seeds, and leaves the core like an eaten apple.",
                Third = "Heavy seeds fall straight down. Without squirrels and jays to carry them off, oak and hazel would hardly travel at all." },
            new Card { Id = "knight", Name = "The Snail Knight", Latin = "Miles Limacis", Sort = Sort.Helper, Packet = 3, Weight = 1,
                Power = new[] { 40 }, Strike = Strike.Row, Every = 5,
                Does = "Rides his snail down the row and spares no one.",
                Gloss = "Scribes around 1300 drew knights fighting snails in the margins of many books. Nobody is sure why.",
                Deed = "creatures driven off",
                Second = "In many of these old pictures the knight is losing, or has dropped his sword.",
                Third = "The ink of such books was often made from oak galls, the swellings that an oak grows around the grub of a wasp." },

            // ---------- found by growing the woods of the valley, one from each ----------
            new Card { Id = "bees", Name = "Honey Bees", Latin = "Apis", Sort = Sort.Helper, Packet = 0, Weight = 3, From = "clearing",
                Power = new[] { 3 }, Strike = Strike.Honey, Every = 4,
                Does = "Live in a tree, and bring 3 sugar every breath for it and for each other kind beside it. They sleep in winter.",
                Gloss = "Flowers pay bees in nectar, which is sugar and water. A pound of honey takes the nectar of some two million flowers.",
                Deed = "times they brought honey",
                Second = "Bees fan the nectar with their wings until most of the water is gone and it is too thick to spoil. That is honey.",
                Third = "A bee tells the hive where the flowers are by dancing. The angle gives the way, and the length of the run how far." },
            new Card { Id = "heron", Name = "Heron", Latin = "Ardea", Sort = Sort.Helper, Packet = 1, Weight = 3, From = "stream",
                Power = new[] { 11 }, Strike = Strike.Spear, Every = 2.4,
                Does = "Stands by a tree, and spears the creature in its row that is nearest the First Pine.",
                Gloss = "Herons stand still in the shallows and wait for fish, frogs and voles. They often nest many together, high in old trees.",
                Deed = "creatures driven off",
                Second = "What herons drop beneath their nests carries food from the river to the roots of the trees.",
                Third = "A heron's neck folds like a spring, and the bill darts out faster than most fish can turn." },
            new Card { Id = "juniper", Name = "Juniper", Latin = "Juniperus", Sort = Sort.Tree, Packet = 0, Weight = 4, From = "hill", Evergreen = true,
                Leaves = new[] { 1, 3, 5, 8 }, Health = new[] { 10, 20, 36, 64 }, Power = new[] { 2, 4, 9, 18 }, Seconds = new[] { 35, 70, 140 },
                Strike = Strike.Far, Every = 2.2,
                Does = "Fieldfares come for its berries, and strike anywhere on the page. Green in winter, and grows by itself on any soil.",
                Gloss = "Juniper lives on thin, poor soil where little else will grow. But it needs full light, and dies when taller trees close over it.",
                Deed = "creatures driven off",
                Second = "A juniper berry is really a small cone. Its scales grow fleshy and close up, and take two or three years to ripen.",
                Third = "When the ice melted from the north, juniper was among the first woody plants to come back." },
            new Card { Id = "fox", Name = "Fox", Latin = "Vulpes", Sort = Sort.Helper, Packet = 2, Weight = 3, From = "heath",
                Power = new[] { 5 }, Strike = Strike.Drop, Every = 0.8, Reach = 2.4,
                Does = "Dens under a tree, and snaps quickly at what comes close. Hares fear it: they take twice the harm.",
                Gloss = "A fox hunts voles by ear. It leaps high, and comes down on them through grass or snow.",
                Deed = "creatures driven off",
                Second = "Foxes eat fruit too, and carry the seeds of brambles and cherries to new places.",
                Third = "Voles and rabbits gnaw young trees. A fox that keeps them few does the seedlings a service." },
            new Card { Id = "holly", Name = "Holly", Latin = "Ilex", Sort = Sort.Tree, Packet = 2, Weight = 4, From = "dell", Evergreen = true, LovesShade = true,
                Leaves = new[] { 1, 3, 6, 11 }, Health = new[] { 12, 30, 70, 140 }, Power = new[] { 0, 0, 0, 0 }, Seconds = new[] { 70, 160, 320 },
                Does = "Its berries feed the helpers: once it is a full tree, those in it and beside it strike twice as often. Likes shade, and is green in winter.",
                Gloss = "Holly keeps its thick waxed leaves all year, and makes sugar in the winter wood while the trees above it stand bare.",
                Deed = "grown to Ancient",
                Second = "Holly puts more prickles on the low branches that deer have browsed than on the high ones out of reach.",
                Third = "Not every holly bears berries. Each tree is either male or female, and berries need both." },
            new Card { Id = "wind", Name = "The Sleeping Wind", Latin = "Ventus", Sort = Sort.Sky, Packet = 1, Weight = 2, From = "cliff",
                Does = "Ends the bad weather, and every creature stands still for 8 seconds.",
                Gloss = "Trees that sway in the wind grow thicker trunks and roots. A tree kept from all wind grows tall and weak.",
                Deed = "times used",
                Second = "Oak, birch, hazel, beech and pine all send their pollen on the wind, and have no need of bright flowers.",
                Third = "On a still day a leaf sits in a thin coat of its own damp air. A breeze strips that away and lets fresh air in." },
            new Card { Id = "hart", Name = "The White Hart", Latin = "Cervus", Sort = Sort.Helper, Packet = 3, Weight = 2, From = "park",
                Power = new[] { 22 }, Strike = Strike.Drive, Every = 5,
                Does = "Charges along its row, and drives every creature there back by one place.",
                Gloss = "A stag sheds his antlers and grows new ones every year. No other bone in any animal grows so fast.",
                Deed = "creatures driven off",
                Second = "Deer eat young trees. Where there are too many of them, a wood may never renew itself.",
                Third = "White deer are common red or fallow deer born without the colour in their coats. In old tales they lead hunters astray." },
            new Card { Id = "greenman", Name = "The Green Man", Latin = "Vir Viridis", Sort = Sort.Sky, Packet = 3, Weight = 1, From = "pass",
                Does = "Every tree on the page grows by one stage, or by one bough.",
                Gloss = "Masons carved faces made of leaves in churches all over Europe. The name Green Man was only given to them in 1939.",
                Deed = "times used",
                Second = "The wood of a tree was once air. Its leaves took in the carbon, made it into sugar, and the tree built itself out of that.",
                Third = "A leaf looks green because it takes in red and blue light for its work, and turns more of the green away." },
        };

        /// <summary>How much is asked for the second and third note of each card. Found by Tools/check long: about a seventh and a half of what a whole book brings.</summary>
        static readonly Dictionary<string, int[]> asks = new Dictionary<string, int[]>
        {
            ["pine"] = new[] { 100, 350 }, ["birch"] = new[] { 13, 45 }, ["hazel"] = new[] { 50, 180 }, ["tit"] = new[] { 80, 290 },
            ["longday"] = new[] { 25, 90 }, ["alder"] = new[] { 16, 60 }, ["willow"] = new[] { 45, 150 }, ["hedgehog"] = new[] { 70, 240 },
            ["rain"] = new[] { 30, 110 }, ["oak"] = new[] { 550, 1950 }, ["yew"] = new[] { 65, 230 }, ["threads"] = new[] { 45, 160 },
            ["owl"] = new[] { 230, 800 }, ["rowan"] = new[] { 1100, 3900 }, ["beech"] = new[] { 35, 130 }, ["woodpecker"] = new[] { 310, 1100 },
            ["squirrel"] = new[] { 360, 1250 }, ["knight"] = new[] { 330, 1150 }, ["bees"] = new[] { 500, 1750 }, ["heron"] = new[] { 80, 290 },
            ["juniper"] = new[] { 120, 450 }, ["fox"] = new[] { 25, 85 }, ["holly"] = new[] { 7, 25 }, ["wind"] = new[] { 7, 25 },
            ["hart"] = new[] { 130, 450 }, ["greenman"] = new[] { 8, 25 },
        };

        static Card()
        {
            foreach (var c in All)
            {
                c.Asks = asks.TryGetValue(c.Id, out var n) ? n : new[] { 100, 400 };
                // Whole numbers that a player can count, a tenth or so of what the card does at its best.
                if (c.IsTree && c.Strike == Strike.None) { c.NoteLeaves = System.Math.Max(1, c.Leaves[3] / 12); c.Gives = Scribe.Count(c.NoteLeaves, "more leaf", "more leaves") + " at every stage"; }
                else if (c.IsTree) { c.NotePower = System.Math.Max(1, c.Power[3] / 10); c.Gives = (c.Strike == Strike.Bitten ? "Hurts biters by " : "Strikes ") + c.NotePower + (c.Strike == Strike.Bitten ? " more" : " harder"); }
                else if (c.Sort == Sort.Helper) { c.NotePower = System.Math.Max(1, c.Power[0] / 4); c.Gives = c.Strike == Strike.Heal ? "Mends " + c.NotePower * 2 + " more" : c.Strike == Strike.Sow ? "One more lies in each sheaf" : c.Strike == Strike.Honey ? c.NotePower + " more sugar for each kind" : "Strikes " + c.NotePower + " harder"; if (c.Strike == Strike.Sow) c.NotePower = 0; }
                else c.Gives = c.Id == "longday" ? "One more breath of sugar" : c.Id == "rain" ? "Trees grow for 10 seconds more" : c.Id == "threads" ? "Mend 2 more every breath" : c.Id == "wind" ? "3 seconds more" : "One more lies in each sheaf";
            }
        }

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
