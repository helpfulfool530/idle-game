using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>Something the player can do only once they have found out why it matters. The last two belong to later chapters.</summary>
    public enum Power { Roots, Lack, Branches, Rings, Prune, Company, Soil, Beneath, Friends }

    /// <summary>What can be seen of a bed in the trial garden before anything is tried.</summary>
    public enum Sign { Light, Leaves, Branches, Trunk, Roots, Soil, Burnt, Rich, Kind }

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
        public string Name, Words;
        /// <summary>What it does to the bed, and what is seen when the days have passed.</summary>
        public Action<Wood> Do;
        public string Seen;
    }

    /// <summary>
    /// A riddle that the wood itself sets, a trial that answers it, and the power the answer opens. The riddle comes when the player
    /// has run into the thing, so nothing has to be read beforehand, and the page in the book is there for whoever wants the whole story.
    /// The pages are written plainly, not in the book's old manner, because they are meant to teach.
    /// </summary>
    public sealed class Discovery
    {
        public Power Power;
        /// <summary>What the wood does that is strange, in a line, and what is asked in the trial garden.</summary>
        public string Riddle, Ask;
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

        static Remedy MoreLeaves(string seen) => new Remedy { Art = "many_leaves", Name = "More Leaves", Words = "Half as many leaves again.", Do = w => Add(w, Part.Leaves, Tree(w).size[0] / 2), Seen = seen };
        static Remedy MoreRoots(string seen) => new Remedy { Art = "deep_roots", Name = "Longer Roots", Words = "Roots that draw twice as much.", Do = w => Add(w, Part.Roots, Tree(w).size[2]), Seen = seen };
        static Remedy Water(string seen) => new Remedy { Art = "try_water", Name = "More Water", Words = "A full can, poured on the soil.", Do = w => { foreach (var p in w.S.places) p.water = Wood.BaseHold; }, Seen = seen };

        public static readonly IReadOnlyList<Discovery> All = new[]
        {
            new Discovery
            {
                Power = Power.Roots, Sky = Sky.Clear,
                Riddle = "More leaves have grown, and the seedling makes no more sugar.",
                Ask = "Two seedlings stand in full sun on damp soil. Their leaves are pale and dry. What will help?",
                Met = c => Any(c, Short.Roots),
                Bed = w => Plant(w, 0, "pine", 0, 6, 9, 3, 60),
                Clues = new[] { Sun, Crown, Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    MoreRoots("There was water enough in the soil, and too few roots to draw it."),
                    Water("The soil was damp already. The roots could not take up any more of it."),
                    MoreLeaves("The new leaves went as thirsty as the old ones."),
                },
                Opens = "Now thou canst grow roots.",
                Art = "water", Title = "Where the Water Goes",
                Text = "A leaf makes sugar from light, water and carbon dioxide from the air. The water has to come up from the roots.\n\nMore than nine tenths of the water a plant takes up passes straight through it and out of the leaves. This is called transpiration. As water leaves the top, it pulls more up from below, so a crown can only be as busy as its roots let it be.",
            },
            new Discovery
            {
                Power = Power.Lack, Sky = Sky.Clear,
                Riddle = "Something has grown again, and again it brought no more sugar.",
                Ask = "Two young pines with fine leaves and long roots, after days without rain. What will help?",
                Met = c => c.Wood.S.vain,
                Bed = w => Plant(w, 0, "pine", 1, 14, 16, 14, 0),
                Clues = new[] { Sun, Crown, Below, See(Sign.Soil, "The soil is dry. Only {0} water comes each day.") },
                Hint = Shortest,
                Remedies = new[]
                {
                    Water("Water was the one thing missing, and with it all the rest could work."),
                    MoreRoots("Longer roots found no more water, for there was none to find."),
                    MoreLeaves("More leaves only shared the same few drops."),
                },
                Opens = "Now a small sign beneath each tree shows what it lacks most.",
                Art = "scarcest", Title = "The Scarcest Thing Rules",
                Text = "A plant can only work as fast as its scarcest supply allows. When water is short, more light changes nothing. When light is short, more water changes nothing. Scientists call this the law of limiting factors.\n\nThat is why the same help can do wonders one day and nothing at all the next. The trick is to find what is missing now.",
            },
            new Discovery
            {
                Power = Power.Branches, Sky = Sky.Clear,
                Riddle = "The leaves crowd each other, and the lowest hang in the dark.",
                Ask = "Two young pines, thick with leaves. The sun is bright and the soil is wet. What will help?",
                Met = c => Any(c, Short.Branches),
                Bed = w => Plant(w, 0, "pine", 1, 15, 7, 15, 80),
                Clues = new[] { Sun, See(Sign.Leaves, "There are {0}, crowded close together."), See(Sign.Branches, "They hold only {0} leaves out in the sun."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "wide_branches", Name = "Wider Branches", Words = "The same leaves, spread apart.", Do = w => Add(w, Part.Branches, 8), Seen = "The leaves were enough. Spread apart, every one of them saw the sun." },
                    MoreLeaves("The new leaves only made the shade beneath them darker."),
                    Water("The tree had all the water it could use."),
                },
                Opens = "Now thou canst grow branches.",
                Art = "shade", Title = "Leaves in Each Other's Way",
                Text = "Leaves high in the crown shade the ones below. Past a certain point, extra leaves catch almost no new light but still cost sugar to keep.\n\nBranches spread the leaves apart so that more of them see the sky. The shape of a tree is its answer to one question: how to hold the most leaves up to the light without wasting any.",
            },
            new Discovery
            {
                Power = Power.Rings, Sky = Sky.Clear,
                Riddle = "The soil is wet and the roots are long, yet the topmost leaves wilt.",
                Ask = "Two tall pines with thin trunks. Light, water and roots are all there. What will help?",
                Met = c => Any(c, Short.Trunk),
                Bed = w => { Plant(w, 0, "pine", 0, 18, 18, 18, 80); Tree(w).age = Kind.Young; },
                Clues = new[] { Sun, Crown, See(Sign.Trunk, "It can carry {0} water up."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "try_ring", Name = "A Thicker Trunk", Words = "One more ring of living wood.", Do = w => { Tree(w).parts[3]++; Tree(w).age++; }, Seen = "Water climbs through the living wood. A thicker trunk carries more of it." },
                    MoreRoots("The roots drew plenty. It could not get up to the leaves."),
                    Water("Water stood at the foot of the tree, and the top stayed dry."),
                },
                Opens = "Now the trunk can grow, ring by ring. Each ring carries more water, makes the tree older, and brings a gift.",
                Art = "wood", Title = "The Pipes in the Wood",
                Text = "Water climbs a tree through fine tubes in its living wood, called sapwood. Every year the tree lays a new ring of it around the old ones. The more leaves a crown carries, the more of this wood it needs below to keep them from wilting.\n\nThe oldest rings at the heart no longer carry water. They harden, and hold the tree up to the light.",
            },
            new Discovery
            {
                Power = Power.Prune, Sky = Sky.Rain,
                Riddle = "Every morning some of the sugar is gone, though no one has touched it.",
                Ask = "Two great pines under dark skies. They catch little, and they burn much. What will help?",
                Met = c => c.Wood.BurntToday >= 5,
                Bed = w => { w.S.day = 2 * Wood.SeasonDays; Plant(w, 0, "pine", 3, 27, 27, 27, 80); },
                Clues = new[] { See(Sign.Light, "Only {0} rays come through the rain."), See(Sign.Leaves, "There are {0}, more than there are rays."), See(Sign.Burnt, "It burns {0} of its sugar each day to feed all its parts."), Below, Damp },
                Hint = "Leaves that catch nothing still have to be fed.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_prune", Name = "Cut It Back", Words = "A third of the crown and roots is taken off.", Do = w => { for (int i = 0; i < 3; i++) Tree(w).size[i] -= 9; }, Seen = "It caught as much as before, and burnt far less to stay alive." },
                    MoreLeaves("There was no more light to catch, and the new leaves had to be fed."),
                    Water("Water makes no sugar in the dark."),
                },
                Opens = "Now thou canst cut back leaves, branches or roots. The tree burns less, and half the sugar comes back.",
                Art = "night", Title = "The Cost of Living",
                Text = "Light makes sugar, but living burns it. By day and by night every living cell uses sugar to stay alive, which is called respiration. In forests, plants use up about half of the sugar they make this way.\n\nA branch in deep shade can cost more than it brings in. Many trees let such branches die and fall. Foresters call it self-pruning.",
            },
            new Discovery
            {
                Power = Power.Company, Sky = Sky.Clear,
                Riddle = "The pine catches all the light on its place, and can make no more.",
                Ask = "Two pines stand side by side in each bed. What could stand beside the first pine instead of the second?",
                Met = c => c.S.standing > 0 && (Any(c, Short.Light) || c.Wood.S.day >= Wood.SeasonDays && c.Wood.Count > 0),
                Bed = w => { Plant(w, 0, "pine", 1, 12, 12, 12, 80); Plant(w, 1, "pine", 1, 12, 12, 12, 80); },
                Clues = new[] { See(Sign.Leaves, "Each tree catches {0} rays, and there is light to spare."), See(Sign.Kind, "Both are pines. They want the same things at the same time."), See(Sign.Roots, "Each tree can draw {0} water."), See(Sign.Soil, "There is enough for both.") },
                Hint = "What would want other things than a pine does?",
                Remedies = new[]
                {
                    new Remedy { Art = "try_birch", Name = "A Birch", Words = "Another kind of tree.", Do = w => Plant(w, 1, "birch", 1, 12, 12, 12, 80), Seen = "Two kinds use the light, the water and the soil in two ways, and both grew better for it." },
                    new Remedy { Art = "try_pine", Name = "A Greater Pine", Words = "The same kind, with more leaves.", Do = w => { Tree(w, 1).size[0] += 6; }, Seen = "It wanted just what the first pine wanted, and burnt more." },
                    new Remedy { Art = "try_empty", Name = "Nothing at All", Words = "Bare ground, and more room.", Do = w => Tree(w, 1).Clear(), Seen = "The light that fell on the bare ground fed no one." },
                },
                Opens = "Now thou canst clear the ground beside a tree. Birch seeds have blown in on the wind.",
                Art = "storeys", Title = "Not All Alike",
                Text = "Trees of different kinds use light, water and soil in different ways and at different times of the year. Side by side they can draw more out of the same ground than trees of one kind.\n\nWhen researchers compared 126 cases from five continents, mixed forests grew about one seventh more than the average of forests with only one kind of tree.",
            },
            new Discovery
            {
                Power = Power.Soil, Sky = Sky.Clear,
                Riddle = "Where the gale threw down a limb, the soil has turned darker, and the tree above it does better.",
                Ask = "Two pines have light and water enough, but the soil beneath them is thin and pale. What will help?",
                Met = c => c.S.standing > 1 && c.Wood.S.places.Exists(p => p.logs > 0),
                Bed = w => Plant(w, 0, "pine", 2, 18, 18, 18, 80),
                Clues = new[] { Sun, Crown, See(Sign.Rich, "None of its 8 parts is dark and rich. Nothing lies here to rot."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "beetles", Name = "Old Wood", Words = "A fallen trunk, left to rot.", Do = w => { w.S.places[0].logs = 2; w.S.places[0].rich = 4; }, Seen = "It fell apart, and all that it once took from the soil went back to the roots around it." },
                    new Remedy { Art = "try_empty", Name = "A Clean Floor", Words = "Every twig and leaf raked away.", Do = w => { }, Seen = "It looked neat. What was carried away can feed no one." },
                    Water("The soil was wet already. It was not water that it lacked."),
                },
                Opens = "From now on every new wood begins on richer soil, and gales and felled trees make it richer still.",
                Art = "deadwood", Title = "Life in Dead Wood",
                Text = "A tree builds itself mostly from air and water, but it also needs a little nitrogen, phosphorus and other minerals from the soil. When leaves and wood fall, fungi, beetles and countless smaller creatures take them apart, and the minerals go back to the roots.\n\nA fallen tree is not wasted. At least one in four of the species in a forest needs dead wood or old hollow trees at some time in its life.",
            },
        };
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
        public bool Found => Over && Tried == 0;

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
            Of.Bed(w);
            w.Held = w.Season;
            return w;
        }

        /// <summary>Clears the garden, so that something else can be tried.</summary>
        public void Again()
        {
            Changed = Bed(); Left = Bed();
            ChangedSugar = LeftSugar = Day = 0;
            Tried = -1;
            var w = Bed();
            w.Day();
            Yesterday = w.TreeDeeds[0];
        }

        /// <summary>What the first tree of each bed did on the day before anything was tried.</summary>
        public Deed Yesterday { get; private set; }

        /// <summary>What a clue counts in the bed that is left alone.</summary>
        public int Count(Sign sign) => Count(sign, Left);

        public int Count(Sign sign, Wood bed)
        {
            var p = bed.S.places[0];
            switch (sign)
            {
                case Sign.Light: return Yesterday.Light;
                case Sign.Leaves: return bed.LeavesOf(p.tree);
                case Sign.Branches: return bed.BranchesOf(p.tree);
                case Sign.Trunk: return bed.PipeOf(p.tree);
                case Sign.Roots: return bed.RootsOf(p.tree);
                case Sign.Soil: return p.water > 0 ? p.water : Yesterday.Drank; // dry soil has only what comes each day
                case Sign.Burnt: return bed.BurnOf(p.tree);
                case Sign.Rich: return p.rich;
                default: return 0;
            }
        }

        public void Try(int remedy)
        {
            if (Tried >= 0) return;
            Tried = remedy;
            Of.Remedies[remedy].Do(Changed);
        }

        public void Pass()
        {
            if (Tried < 0 || Over) return;
            Changed.Day();
            Left.Day();
            ChangedSugar += Changed.MadeToday - Changed.BurntToday;
            LeftSugar += Left.MadeToday - Left.BurntToday;
            Day++;
        }
    }
}
