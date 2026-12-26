using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>Something the player can do only once they have found out why it matters, in the order in which it is found. The last belongs to a later chapter.</summary>
    public enum Power
    {
        Roots, Lack, Branches, Rings, Prune, Company, Soil,
        Pores, Cover, Deep, Juniper, Wax, Nurse,
        Beneath, Shade, Lean, Gap, Raise, Beech,
        Food, Alder, Threads, Aspen, Mull, Purse,
        Fall, Store, Spruce, Signs, Larch, Buds,
        Hands, Gold, Lime, Shield, Maple, Make,
        Friends
    }

    /// <summary>What can be seen of a bed in the trial garden before anything is tried.</summary>
    public enum Sign { Light, Leaves, Branches, Trunk, Roots, Soil, Burnt, Rich, Kind, Thirst, Dries, Deep, Skin, Floor, Beside, Fed, Air, Threads, Sand, Needles, Store, Night, Snow, Frozen, Attic, Golden, Kitchen, Jars, Glare }

    /// <summary>One line of what the bed shows. {0} stands for what is counted there.</summary>
    public sealed class Clue
    {
        public Sign Sign;
        public string Words;
    }

    /// <summary>One thing that can be tried on a plant in the trial garden.</summary>
    public sealed class Remedy
    {
        /// <summary>The painted card, without its card_.</summary>
        public string Art;
        /// <summary>Where a riddle has two right answers: what the player gains by taking this one.</summary>
        public string Way;
        public string Name, Words;
        /// <summary>What it does to the bed, and what is seen when the days have passed.</summary>
        public Action<Wood> Do;
        public string Seen;
    }

    /// <summary>
    /// A riddle that the wood itself sets, a trial that answers it, and the power the answer opens. The riddle comes when the player
    /// has run into the thing, so nothing has to be read beforehand, and the page in the book is there for whoever wants the whole story.
    /// The pages are written plainly, not in the book's old manner, because they are meant to teach. The scene before them is told in pictures of
    /// its own, but everything in it stands for one thing in the tree, and its numbers are those of the bed.
    /// </summary>
    public sealed partial class Discovery
    {
        public Power Power;
        /// <summary>What the wood does that is strange, in a line.</summary>
        public string Riddle;
        /// <summary>The riddle told as a small scene from the life of the time: its title, why the tree suffers, and the question. Its picture is scene_ and the name of the page's picture.</summary>
        public string Scene, Story, Ask;
        /// <summary>The same scene once the answer is found, and why it helped. Its picture ends in _after.</summary>
        public string Healed, Reason;
        /// <summary>Whether the wood has shown it today.</summary>
        public Func<Codex, bool> Met;
        /// <summary>Two beds alike, and the sky over them.</summary>
        public Action<Wood> Bed;
        public Sky Sky;
        /// <summary>All that is needed to work out the answer, from the sky down to the soil.</summary>
        public Clue[] Clues;
        /// <summary>How to read the clues. It is said at once in the first riddle, and in the others when a try has failed.</summary>
        public string Hint;
        /// <summary>What can be tried, the answer first. They are laid out in an order of their own each time.</summary>
        public Remedy[] Remedies;
        /// <summary>How many of the remedies are right. Where two are, both help, each at a price of its own, and the player takes one of them.</summary>
        public int Right = 1;
        /// <summary>What is weighed in the garden, when it is not the sugar of the whole bed.</summary>
        public Func<Wood, int> Weighs = w => w.MadeToday - w.BurntToday;
        /// <summary>What is counted at the end instead, when the riddle is not about sugar, and what to call it.</summary>
        public Func<Wood, int> Stands;
        public string Unit = "sugar";
        /// <summary>What is weighed, in words, and the plant that the beds are about: beneath the first tree, or the first tree itself.</summary>
        public string Of = "Each bed";
        public bool Small;
        /// <summary>What the player can do from now on.</summary>
        public string Opens;
        /// <summary>The page in the book. Its picture is lesson_ and this.</summary>
        public string Art, Title, Text;

        static bool Any(Codex c, Short what)
        {
            for (int i = 0; i < c.Wood.S.places.Count; i++) if (c.Wood.S.places[i].tree.Here && c.Wood.TreeDeeds[i].Short == what) return true;
            return false;
        }

        static void Plant(Wood w, int place, string kind, int rings, int leaves, int branches, int roots, int water)
        {
            var p = w.S.places[place].tree;
            p.Set(Kind.Find(kind));
            p.age = Math.Min(rings, Kind.Ancient);
            p.parts = new[] { 3, 3, 3, rings };
            p.size = new[] { leaves, branches, roots, 0 };
            w.S.places[place].water = water;
        }

        static Plant Tree(Wood w, int place = 0) => w.S.places[place].tree;

        static Clue See(Sign sign, string words) => new Clue { Sign = sign, Words = words };
        static readonly Clue Sun = See(Sign.Light, "{0} rays fall here each day."), Crown = See(Sign.Leaves, "They can catch {0} rays."),
            Below = See(Sign.Roots, "They can draw {0} water."), Damp = See(Sign.Soil, "The soil holds {0} water.");
        const string Shortest = "The shortest row holds back the rest.";
        static void Add(Wood w, Part part, int more) => Tree(w).size[(int)part] += more;

        static Remedy MoreLeaves(string words, string seen) => new Remedy { Art = "many_leaves", Name = "More Leaves", Words = words, Do = w => Add(w, Part.Leaves, Tree(w).size[0] / 2), Seen = seen };
        static Remedy MoreRoots(string words, string seen) => new Remedy { Art = "deep_roots", Name = "Longer Roots", Words = words, Do = w => Add(w, Part.Roots, Tree(w).size[2]), Seen = seen };
        static Remedy Water(string words, string seen) => new Remedy { Art = "try_water", Name = "More Water", Words = words, Do = w => { foreach (var p in w.S.places) p.water = Wood.BaseHold; }, Seen = seen };

        static Discovery[] Seed() => new[]
        {
            new Discovery
            {
                Power = Power.Roots, Sky = Sky.Clear,
                Riddle = "More leaves have grown, and the seedling makes no more sugar.",
                Scene = "The Thirsty Bakers",
                Story = "Every leaf is a baker. From one ray of sun and one cup of water it bakes one sugar.\n\nNew bakers have come to this kitchen, and the cellar below is full of water. But the roots, which carry every cup up the stair, are few and short. So three bakers work, and three stand idle with dry hands.",
                Ask = "Six bakers stand in the crown and the cellar is full, yet only three cups come up each day. What will set the others to work?",
                Healed = "Every Oven Lit",
                Reason = "Now there are bearers enough, and each baker has a cup of water for each ray of sun. A crown can only be as busy as its roots let it be.",
                Met = c => Any(c, Short.Roots),
                Bed = w => Plant(w, 0, "pine", 0, 6, 9, 3, 60),
                Clues = new[] { Sun, Crown, Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    MoreRoots("More bearers on the stair. Twice the water comes up.", "The new roots brought every baker a cup, and every oven was lit."),
                    Water("Fill the cellar to the brim.", "The cellar ran over, and still only three cups came up the stair."),
                    MoreLeaves("Call three more bakers into the kitchen.", "There were nine bakers now, and still only three cups of water."),
                },
                Opens = "Now thou canst grow roots.",
                Art = "water", Title = "Where the Water Goes",
                Text = "A leaf makes sugar from light, water and carbon dioxide from the air. The water has to come up from the roots.\n\nMore than nine tenths of the water a plant takes up passes straight through it and out of the leaves. This is called transpiration. As water leaves the top, it pulls more up from below, so a crown can only be as busy as its roots let it be.",
            },
            new Discovery
            {
                Power = Power.Lack, Sky = Sky.Clear,
                Riddle = "Something has grown again, and again it brought no more sugar.",
                Scene = "The Silent Mill",
                Story = "Here is a mill with nothing broken. The leaves stand ready to catch the light, and long roots reach down to the stream.\n\nBut no rain has fallen for many days, and the stream has shrunk to a trickle. The mill could grind fourteen sacks a day, and it grinds nine. No mill runs faster than the thing it has least of.",
                Ask = "Fourteen leaves and fourteen roots stand ready, but the stream is nearly dry. What will turn the mill again?",
                Healed = "The Wheel Turns",
                Reason = "Nothing was wrong with the mill. It lacked one thing, and with that one thing all the rest could work. Another day it will lack something else.",
                Met = c => c.Wood.S.vain,
                Bed = w => Plant(w, 0, "pine", 1, 14, 16, 14, 0),
                Clues = new[] { Sun, Crown, Below, See(Sign.Soil, "The soil is dry. Only {0} water comes each day.") },
                Hint = Shortest,
                Remedies = new[]
                {
                    Water("Rain on the hills, and the stream runs full.", "The stream rose, and all that had stood ready went to work."),
                    MoreRoots("Dig a longer channel to the same stream.", "The longer channel led to the same dry bed, and it had to be kept up as well."),
                    MoreLeaves("Set more millstones in the mill.", "More leaves shared the same trickle, and each of them had to be fed."),
                },
                Opens = "Now a small sign beneath each tree shows what it lacks most.",
                Art = "scarcest", Title = "The Scarcest Thing Rules",
                Text = "A plant can only work as fast as its scarcest supply allows. When water is short, more light changes nothing. When light is short, more water changes nothing. Scientists call this the law of limiting factors.\n\nThat is why the same help can do wonders one day and nothing at all the next. The trick is to find what is missing now.",
            },
            new Discovery
            {
                Power = Power.Branches, Sky = Sky.Clear,
                Riddle = "The leaves crowd each other, and the lowest hang in the dark.",
                Scene = "The Dark Writing Room",
                Story = "Fifteen scribes write in this crown, and each needs a place by the window, for nobody can write in the dark.\n\nBut the branches hold only seven places in the sun. The other eight sit behind their brothers' backs. They see no light and write nothing, and still they must be fed.",
                Ask = "Fifteen scribes share seven places by the window, and eight sit in the dark. How can all of them have light?",
                Healed = "A Window for Each",
                Reason = "The same fifteen leaves now make more than twice the sugar, because none of them sits in another's shade. That is what branches are for.",
                Met = c => Any(c, Short.Branches),
                Bed = w => Plant(w, 0, "pine", 1, 15, 7, 15, 80),
                Clues = new[] { Sun, See(Sign.Leaves, "There are {0}, crowded close together."), See(Sign.Branches, "They hold only {0} leaves out in the sun."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "wide_branches", Name = "Wider Branches", Words = "Build a longer hall, with a window for every scribe.", Do = w => Add(w, Part.Branches, 8), Seen = "Along the new boughs every leaf had a window of its own." },
                    MoreLeaves("Call seven more scribes into the room.", "The new leaves sat down in the dark, behind all the others."),
                    Water("Bring the scribes more to drink.", "Nobody was thirsty. It was light they wanted."),
                },
                Opens = "Now thou canst grow branches.",
                Art = "shade", Title = "Leaves in Each Other's Way",
                Text = "Leaves high in the crown shade the ones below. Past a certain point, extra leaves catch almost no new light but still cost sugar to keep.\n\nBranches spread the leaves apart so that more of them see the sky. The shape of a tree is its answer to one question: how to hold the most leaves up to the light without wasting any.",
            },
            new Discovery
            {
                Power = Power.Rings, Sky = Sky.Clear,
                Riddle = "The soil is wet and the roots are long, yet the topmost leaves wilt.",
                Scene = "The Narrow Stair",
                Story = "A trunk is a tower, and water climbs it by a stair of living wood. Eighteen bearers stand at the foot with full pails, and eighteen leaves wait in the high chamber.\n\nBut the stair is narrow, and only nine pails a day can pass. The rest stay below, and at the top the leaves wilt in full sun.",
                Ask = "Eighteen pails wait at the foot of the tower and eighteen leaves thirst at its top. The stair lets only nine go up. What will help?",
                Healed = "A Second Stair",
                Reason = "Each ring is one more stair around the old ones. The more leaves a tree carries, the more rings it needs beneath them, and the stronger it stands in a storm.",
                Met = c => Any(c, Short.Trunk),
                Bed = w => { Plant(w, 0, "pine", 0, 18, 18, 18, 80); Tree(w).age = Kind.Young; },
                Clues = new[] { Sun, Crown, See(Sign.Trunk, "It can carry {0} water up."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "try_ring", Name = "A Thicker Trunk", Words = "Build another stair around the first.", Do = w => { Tree(w).parts[3]++; Tree(w).age++; }, Seen = "The new ring opened a second stair, and water reached the top again." },
                    MoreRoots("Send more bearers to the foot of the tower.", "The crowd at the foot grew, and the stair was as narrow as before."),
                    Water("Fill the well at the foot of the tower.", "The well ran over, and the stair was as narrow as before."),
                },
                Opens = "Now the trunk can grow, ring by ring. Each ring carries more water, makes the tree older, and brings a gift.",
                Art = "wood", Title = "The Pipes in the Wood",
                Text = "Water climbs a tree through fine tubes in its living wood, called sapwood. Every year the tree lays a new ring of it around the old ones. The more leaves a crown carries, the more of this wood it needs below to keep them from wilting.\n\nThe oldest rings at the heart no longer carry water. They harden, and hold the tree up to the light.",
            },
            new Discovery
            {
                Power = Power.Prune, Sky = Sky.Rain,
                Riddle = "Every morning some of the sugar is gone, though no one has touched it.",
                Scene = "The Hungry House",
                Story = "Every part of a tree sits at its table and eats each day, whether it has worked or not. In bright weather the house can afford it.\n\nNow rain hides the sun, and nineteen rays come for twenty-seven leaves. Eight find no work, nor do the boughs and roots that serve them. Yet all of them eat, and every morning nine sugar are gone from the pantry.",
                Ask = "Nineteen rays come for twenty-seven leaves, and the house eats nine sugar a day. What will help in these dark days?",
                Healed = "Fewer at the Table",
                Reason = "What the idle boughs would have eaten can go into the trunk instead. Many trees drop their own shaded boughs for the same reason.",
                Met = c => c.Wood.BurntToday >= 5,
                Bed = w => { w.S.day = 2 * Wood.SeasonDays; Plant(w, 0, "pine", 3, 27, 27, 27, 80); },
                Clues = new[] { See(Sign.Light, "Only {0} rays come through the rain."), See(Sign.Leaves, "There are {0}, more than there are rays."), See(Sign.Burnt, "It burns {0} of its sugar each day to feed all its parts."), Below, Damp },
                Hint = "Idle leaves still have to be fed.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_prune", Name = "Cut It Back", Words = "Send the idle third away from the table.", Do = w => { for (int i = 0; i < 3; i++) Tree(w).size[i] -= 9; }, Seen = "The tree caught almost as much light, and far fewer sat down to eat." },
                    MoreLeaves("Send more leaves out to look for light.", "There was no more light to find, and the new leaves ate as well."),
                    Water("Carry up more water for the house.", "Nobody was thirsty. Water bakes no sugar in the dark."),
                },
                Opens = "Now thou canst cut a tree back, once in every season. It burns less, and what is cut off pays for a part of its next ring.",
                Art = "night", Title = "The Cost of Living",
                Text = "Light makes sugar, but living burns it. By day and by night every living cell uses sugar to stay alive, which is called respiration. In forests, plants use up about half of the sugar they make this way.\n\nA branch in deep shade can cost more than it brings in. Many trees let such branches die and fall. Foresters call it self-pruning.",
            },
            new Discovery
            {
                Power = Power.Company, Sky = Sky.Clear,
                Riddle = "The pine catches all the light on its place, and can make no more.",
                Scene = "Two of One Trade",
                Story = "Two pines have set up their stalls side by side, and they are brothers of one trade. Both open at the same hour, call for the same light, and draw from the same depth of one well.\n\nNeither does badly. But what one leaves over, the other has no use for either, and it goes to waste.",
                Ask = "Two brothers of one trade stand side by side, and neither can use what the other leaves over. Who should stand beside the first pine?",
                Healed = "Good Neighbours",
                Reason = "Pine and birch use light, water and soil in different ways, and at different times of the year. Side by side they draw more from one piece of ground than two of a kind.",
                Met = c => c.S.standing > 0 && (Any(c, Short.Light) || c.Wood.S.day >= Wood.SeasonDays && c.Wood.Count > 0),
                Bed = w => { Plant(w, 0, "pine", 1, 12, 12, 12, 80); Plant(w, 1, "pine", 1, 12, 12, 12, 80); },
                Clues = new[] { See(Sign.Leaves, "Each tree catches {0} rays, and there is light to spare."), See(Sign.Kind, "Both are pines. They want the same things at the same time."), See(Sign.Roots, "Each tree can draw {0} water."), See(Sign.Soil, "There is enough for both.") },
                Hint = "What would want other things than a pine does?",
                Remedies = new[]
                {
                    new Remedy { Art = "try_birch", Name = "A Birch", Words = "A neighbour of another trade, who keeps other hours.", Do = w => Plant(w, 1, "birch", 1, 12, 12, 12, 80), Seen = "Each could use what the other left over, and both grew better." },
                    new Remedy { Art = "try_pine", Name = "A Greater Pine", Words = "A bigger brother of the same trade.", Do = w => { Tree(w, 1).size[0] += 6; }, Seen = "It wanted just what the first pine wanted, and found no more of it." },
                    new Remedy { Art = "try_empty", Name = "Nothing at All", Words = "Close the second stall, and leave the ground bare.", Do = w => Tree(w, 1).Clear(), Seen = "The light that fell on the bare ground fed no one." },
                },
                Opens = "Now thou canst clear the ground beside a tree. Birch seeds have blown in on the wind.",
                Art = "storeys", Title = "Not All Alike",
                Text = "Trees of different kinds use light, water and soil in different ways and at different times of the year. Side by side they can draw more out of the same ground than trees of one kind.\n\nWhen researchers compared 126 cases from five continents, mixed forests grew about one seventh more than the average of forests with only one kind of tree.",
            },
            new Discovery
            {
                Power = Power.Soil, Sky = Sky.Clear,
                Riddle = "Where the gale threw down a limb, the soil has turned darker, and the tree above it does better.",
                Scene = "The Unpaid Debt",
                Story = "A tree borrows from the soil all its life, a little for every leaf and a little for every ring. When leaves and wood fall and rot, the loan is paid back, and the next roots can borrow again.\n\nBut this floor has been swept clean for years. Nothing was left to rot, nothing was paid back, and the soil has little left to lend.",
                Ask = "For years every fallen twig was carried away, and nothing was paid back to the soil. How can the debt be paid?",
                Healed = "Paid in Full",
                Reason = "What a tree once took from the soil goes back when its wood falls apart. A fallen trunk is no waste. It is the next tree's bread.",
                Met = c => c.S.standing > 1 && c.Wood.S.places.Exists(p => p.logs > 0),
                Bed = w => Plant(w, 0, "pine", 2, 18, 18, 18, 80),
                Clues = new[] { Sun, Crown, See(Sign.Rich, "None of its 8 parts is dark and rich. Nothing lies here to rot."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "beetles", Name = "Old Wood", Words = "Let a fallen trunk lie. Beetles will pay it back.", Do = w => { w.S.places[0].logs = 2; w.S.places[0].rich = 4; }, Seen = "The old trunk fell apart, crumb by crumb, and the roots could borrow again." },
                    new Remedy { Art = "try_empty", Name = "A Clean Floor", Words = "Sweep it once more, down to the bare earth.", Do = w => { }, Seen = "It looked neat, and there was still nothing to pay with." },
                    Water("Pour a full can on the thin soil.", "There was water enough already. The debt was not a debt of water."),
                },
                Opens = "From now on every new wood begins on richer soil, and gales and felled trees make it richer still.",
                Art = "deadwood", Title = "Life in Dead Wood",
                Text = "A tree builds itself mostly from air and water, but it also needs a little nitrogen, phosphorus and other minerals from the soil. When leaves and wood fall, fungi, beetles and countless smaller creatures take them apart, and the minerals go back to the roots.\n\nA fallen tree is not wasted. At least one in four of the species in a forest needs dead wood or old hollow trees at some time in its life.",
            },
        };
    }

    public sealed partial class Discovery
    {
        /// <summary>Every riddle, in the order in which the chapters set them.</summary>
        public static IReadOnlyList<Discovery> All => all ?? (all = Join(Seed(), Hill(), Valley(), Sand(), Frost(), Garden()));
        static Discovery[] all;
        static int[] firsts;

        static Discovery[] Join(params Discovery[][] chapters)
        {
            var all = new List<Discovery>();
            var from = new List<int>();
            foreach (var c in chapters) { from.Add(all.Count); all.AddRange(c); }
            from.Add(all.Count);
            firsts = from.ToArray();
            return all.ToArray();
        }

        /// <summary>The first riddle of a chapter, counted from none, or the number of all riddles after the last chapter.</summary>
        public static int First(int chapter) { int n = All.Count; return chapter < firsts.Length ? firsts[chapter] : n; }
        public static int ChapterOf(int discovery)
        {
            int c = 0;
            while (c + 1 < Chapter.Written && discovery >= First(c + 1)) c++;
            return c;
        }
    }

    /// <summary>Two beds alike in the trial garden. One thing is changed in the first, and nothing in the second.</summary>
    public sealed class Trial
    {
        public const int Days = 6;
        public readonly Discovery Of;
        /// <summary>The remedies in the order they are laid out, by their place in the discovery.</summary>
        public readonly int[] Order;
        public Wood Changed { get; private set; }
        public Wood Left { get; private set; }
        /// <summary>Sugar each bed has kept so far: what it made, less what it burnt.</summary>
        public int ChangedSugar { get; private set; }
        public int LeftSugar { get; private set; }
        /// <summary>Which remedy is being tried, by its place in the discovery, or -1.</summary>
        public int Tried { get; private set; } = -1;
        public int Day { get; private set; }
        public bool Over => Tried >= 0 && Day >= Days;
        public bool Found => Over && Tried < Of.Right;

        public Trial(Discovery of, int seed)
        {
            Of = of;
            int turn = (seed & 0x7FFFFFFF) % 6;
            Order = new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } }[turn];
            Again();
        }

        Wood Bed()
        {
            var w = Wood.Begin(2, 1, 2);
            w.S.day = Wood.SeasonDays; // the first day of summer, unless the bed says otherwise
            w.S.years = 99;
            w.S.sugar = 1000;
            w.Always = Of.Sky;
            w.Can = p => p < Power.Hands || p <= Of.Power || p > Power.Make; // a leaf can do only what has been found out about it
            Of.Bed(w);
            w.Held = w.Season;
            return w;
        }

        /// <summary>Clears the garden, so that something else can be tried.</summary>
        public void Again()
        {
            Changed = Bed(); Left = Bed();
            Day = 0;
            ChangedSugar = LeftSugar = Of.Stands?.Invoke(Left) ?? 0;
            Tried = -1;
            before = Bed();
            before.Day();
        }

        Wood before;
        /// <summary>What the plant that each bed is about did on the day before anything was tried.</summary>
        public Deed Yesterday => DeedOf(before);
        public Deed DeedOf(Wood bed) => Of.Small && bed.S.places[0].under.Here ? bed.UnderDeeds[0] : bed.TreeDeeds[0];
        public Plant PlantOf(Wood bed) => Of.Small && bed.S.places[0].under.Here ? bed.S.places[0].under : bed.S.places[0].tree;

        /// <summary>What a clue counts in the bed that is left alone.</summary>
        public int Count(Sign sign) => Count(sign, Left);

        public int Count(Sign sign, Wood bed)
        {
            var p = bed.S.places[0];
            var q = PlantOf(bed);
            switch (sign)
            {
                case Sign.Light: return Yesterday.Light > 0 ? Yesterday.Light : before.Sun[0] - before.Overhung[0];
                case Sign.Floor: return Of.Small ? Yesterday.Light : before.Ground[0];
                case Sign.Leaves: return bed.LeavesOf(q);
                case Sign.Branches: return bed.BranchesOf(q);
                case Sign.Trunk: return bed.PipeOf(q);
                case Sign.Roots: return bed.RootsOf(q);
                case Sign.Soil: return p.water > 0 ? p.water : bed.Dry ? bed.Dew : Yesterday.Drank; // dry soil has only what comes each day
                case Sign.Burnt: return bed.Inner ? Yesterday.Burnt : bed.BurnOf(q); // glare burns as well
                case Sign.Rich: return p.rich;
                case Sign.Thirst: return 2;
                case Sign.Dries: return p.cover > 0 ? 0 : before.Dried;
                case Sign.Deep: return bed.S.deep;
                case Sign.Skin: return bed.SkinOf(q);
                case Sign.Beside: return before.Ground[1];
                case Sign.Fed: return bed.FedAt(0);
                case Sign.Needles: return p.needles;
                case Sign.Store: return Math.Min(q.store, bed.LeavesOf(q));
                case Sign.Attic: return bed.ShareOf(q.kind).Green;
                case Sign.Golden: return bed.ShareOf(q.kind).Gold;
                case Sign.Kitchen: return bed.ShareOf(q.kind).White;
                case Sign.Jars: return Math.Max(0, Yesterday.Jars - Yesterday.Bakes);
                case Sign.Glare: return 2 * Yesterday.Caught;
                default: return 0;
            }
        }

        public void Try(int remedy)
        {
            if (Tried >= 0) return;
            Tried = remedy;
            Of.Remedies[remedy].Do(Changed);
            if (Of.Stands != null) ChangedSugar = Of.Stands(Changed);
        }

        public void Pass()
        {
            if (Tried < 0 || Over) return;
            Changed.Day();
            Left.Day();
            ChangedSugar = Of.Stands?.Invoke(Changed) ?? ChangedSugar + Of.Weighs(Changed);
            LeftSugar = Of.Stands?.Invoke(Left) ?? LeftSugar + Of.Weighs(Left);
            Day++;
        }
    }
}
