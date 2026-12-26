using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiberSilvae;

/// <summary>Plays the chapter with simulated players, to see how long things take and whether choices matter.</summary>
static class WoodCheck
{
    // ---------- an everyday player, through the whole chapter ----------

    sealed class Game
    {
        public List<(double minute, string what)> Log = new List<(double, string)>();
        public List<double> Woods = new List<double>();
        public double Minutes;
        public int Presses, Days, Idle, Cuts;
        /// <summary>For each wood: the goal it grew for, days with nothing to press, days in all, and how far it came.</summary>
        public List<(int goal, int idle, int days, int have, int best, int mist, int glare, int great)> Each = new List<(int, int, int, int, int, int, int, int)>();
        public bool Done;
    }

    /// <summary>Someone who presses twice a day at most, follows the sign beneath the tree once it is found, sometimes misjudges a trial, and never looks ahead.</summary>
    static Game Everyday(int seed, int cuts = 1, bool skips = false, int chapter = 0, int hands = 1)
    {
        var rng = new Random(seed);
        var c = chapter == 0 ? new Codex() : Opened(chapter, rng);
        var g = new Game();
        double t = 0;
        int most = c.S.woods + 200 - 28 * chapter;
        while (c.S.standing < Goal.All.Count && c.S.woods < most)
        {
            c.Begin(9000 + 100 * seed + c.S.woods);
            var w = c.Wood;
            double from = t;
            int idle = g.Idle;
            Skip skip = null;
            while (!w.S.over)
            {
                int pressed = g.Presses;
                for (int press = 0; press < 2; press++)
                {
                    if (w.S.offer != 0) { w.Choose(rng.Next(w.S.choices.Count)); t += 5 / 60.0; continue; }
                    if (press == 0 && c.S.standing > 2) t += Crafts(c, rng, hands) / 60.0;
                    if (cuts > 0 && CutBack(c, cuts, rng)) { g.Presses++; g.Cuts++; }
                    else if (Press(c, rng)) g.Presses++;
                    else if (press == 0)
                    {
                        g.Idle++;
                        if (skips && skip == null && w.Count > 0) { skip = new Skip(w); t += 0.7 / 60; } // finds the button
                    }
                }
                if (g.Presses > pressed) skip = null;
                w.Day();
                g.Days++;
                t += 2.4 / 60 / (skip != null ? Skip.Pace : 1);
                if (skip != null && skip.Ends(w)) skip = null;
                c.Meet();
                if (c.Riddle != null) skip = null;
                if (c.Riddle != null && w.S.offer == 0)
                {
                    var trial = new Trial(c.Riddle, rng.Next());
                    var left = new List<int> { 0, 1, 2 };
                    t += 14 / 60.0; // reads the riddle and looks at the beds
                    for (bool done = false; !done;)
                    {
                        int pick = rng.NextDouble() < 0.6 ? 0 : left[rng.Next(left.Count)];
                        left.Remove(pick);
                        trial.Again(); trial.Try(pick);
                        while (!trial.Over) trial.Pass();
                        t += 14 / 60.0;
                        done = trial.Found;
                        if (c.Judge(trial)) g.Log.Add((t, "power " + ((Power)c.S.found - 1)));
                    }
                }
            }
            g.Woods.Add(t - from);
            int stood = c.S.standing;
            string name = c.Goal.Name;
            g.Each.Add((stood, g.Idle - idle, w.S.day, c.Progress.have, w.S.best, w.S.bestMist, w.S.bestGlare, w.S.places.Count(p => p.tree.Here && p.tree.Rings >= 4)));
            c.Fall();
            if (c.S.standing > stood) g.Log.Add((t, "stands " + name));
            t += 20 / 60.0;
            foreach (int l in Spend(c, rng)) g.Log.Add((t, "help " + Leaf.All[l].Name));
        }
        g.Minutes = t;
        g.Done = c.S.standing == Goal.All.Count;
        return g;
    }

    /// <summary>A book as it is when a chapter opens: every riddle before it answered, and nearly all help written that can be had by then.</summary>
    static Codex Opened(int chapter, Random rng)
    {
        var s = new CodexState { found = Discovery.First(chapter), standing = chapter * Goal.PerChapter, told = chapter, woods = 6 * chapter, earth = 60,
            siege = rng.Next(2) + 1, race = rng.Next(2) + 1, purse = rng.Next(2) + 1, buds = rng.Next(2) + 1, make = chapter > 5 ? rng.Next(2) + 1 : 0 };
        s.leaves = Leaf.All.Select(l => l.Needs >= s.standing - 2 || l.Prices.Length == 3 && rng.Next(3) == 0 ? 0 : l.Prices.Length).ToArray();
        return new Codex(s);
    }

    /// <summary>As many trees as each goal seems to ask for, and one to spare.</summary>
    static readonly int[] Aims = { 2, 3, 3, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4 }, Wants = { 2, 3, 5, 5, 5, 5, 3, 4, 4, 5, 5, 7, 4, 5, 5, 6, 6, 7 };

    static bool Press(Codex c, Random rng)
    {
        var w = c.Wood;
        int want = Wants[c.S.standing];
        if (w.Count == 0) return w.Sow(0, 3, false);
        bool help = c.Can(Power.Lack);
        // The tree that is worth feeding: the oldest that is not yet ancient, or else the one that costs least.
        var trees = Enumerable.Range(0, w.S.places.Count).Where(i => w.S.places[i].tree.Here).ToList();
        int Own(int i) => w.S.places[i].tree.old ? 0 : 1;
        if (c.Can(Power.Company) && trees.Sum(Own) < want && trees.All(i => w.S.places[i].tree.age >= Kind.Young))
        {
            var kinds = Enumerable.Range(0, Kind.All.Count).Where(k => c.Knows(k) && !Kind.All[k].UnderOnly).ToList();
            if (c.S.standing < 3) kinds.Reverse();
            else kinds = kinds.OrderBy(k => trees.Count(i => w.S.places[i].tree.kind == k && !w.S.places[i].tree.old) + rng.NextDouble()).ToList();
            // Some grounds ask for certain kinds by name.
            int Stand(string kind) => trees.Count(i => w.S.places[i].tree.kind == Kind.Find(kind) && !w.S.places[i].tree.old);
            void First(string kind, int many) { int k = Kind.Find(kind); if (kinds.Remove(k) && Stand(kind) < many) kinds.Insert(0, k); }
            if (w.Site == Site.Saddle) First("spruce", 2);
            if (w.Site == Site.Ridge) { First("larch", 1); First("spruce", 1); }
            if (w.Site == Site.Wall) First("lime", 1);
            if (w.Site == Site.Meadow && trees.Count(i => w.S.places[i].tree.Kind.Evergreen) > 0) kinds.RemoveAll(k => Kind.All[k].Evergreen);
            for (int i = 0; i < w.S.places.Count; i++)
                foreach (int k in kinds)
                {
                    int beside = i > 0 && w.S.places[i - 1].tree.Here ? w.S.places[i - 1].tree.kind : i + 1 < w.S.places.Count && w.S.places[i + 1].tree.Here ? w.S.places[i + 1].tree.kind : -1;
                    if (k != beside && w.Sow(k, i, false)) return true;
                }
            foreach (int i in w.Site == Site.Cleft ? new[] { 2, 1, 4, 5, 6, 0 } : new[] { 0, 1, 2, 3, 4, 5, 6 }) if (w.Open(i)) return true;
            if (w.S.places.Exists(p => p.open && !p.tree.Here) || w.S.sugar * 2 > w.OpenCost) return false; // saves for it
        }
        if (c.Can(Power.Beneath))
            foreach (int i in trees)
                if (w.S.places[i].tree.age >= Kind.Young && !w.S.places[i].under.Here && w.Sow(rng.Next(5) > 0 ? Kind.Find("hazel") : 0, i, true)) return true;
        // By now the player knows what a ground asks for, and in most seasons saves for the next ring when it is not far off.
        if (c.S.standing > 2 && (w.S.day / Wood.SeasonDays * 7919 + w.S.seed) % 10 < 3 + w.S.seed / 100 % 5)
        {
            int Ring(int at) => at >= 100 ? w.GrowCost(w.At(at - 100, true), Part.Trunk) : w.GrowCost(w.At(at, false), Part.Trunk);
            var next = trees.Where(i => !w.S.places[i].tree.old && w.S.places[i].tree.Rings < Aims[c.S.standing])
                .Concat(trees.Where(i => c.S.standing == 6 && w.S.places[i].tree.Rings > 1 && w.S.places[i].under.kind == Kind.Find("hazel") && w.S.places[i].under.Rings < 2).Select(i => i + 100)).OrderBy(Ring).ToList();
            if (next.Count > 0 && Ring(next[0]) < w.S.sugar + 15 * Math.Max(1, w.MadeToday - w.BurntToday)) return w.Grow(next[0] % 100, next[0] >= 100, Part.Trunk);
        }
        (double cost, int place, bool under, Part part) best = (double.MaxValue, -1, false, Part.Leaves);
        foreach (int at in trees.SelectMany(i => new[] { i, i + 100 }))
        {
            bool under = at >= 100;
            int i = at % 100;
            var p = w.At(i, under);
            if (!p.Here || p.old || under && p.Living > 8 && rng.Next(3) > 0) continue;
            var lacks = (under ? w.UnderDeeds : w.TreeDeeds)[i].Short;
            var can = new[] { Part.Leaves, Part.Branches, Part.Roots, Part.Trunk }.Where(x => w.Found(x) && w.HasRoom(i, under, x)).ToList();
            if (can.Count == 0) continue;
            Part part = can[rng.Next(can.Count)];
            if (help)
            {
                part = lacks == Short.Branches ? Part.Branches : lacks == Short.Roots ? Part.Roots : lacks == Short.Trunk ? Part.Trunk : lacks == Short.Leaves ? Part.Leaves
                    : w.Found(Part.Trunk) && p.Rings < (under ? Kind.Mature : Aims[c.S.standing]) ? Part.Trunk : part;
                if (!can.Contains(part)) part = can[rng.Next(can.Count)];
            }
            double cost = w.GrowCost(p, part) * (0.8 + 0.4 * rng.NextDouble());
            if (cost < best.cost) best = (cost, i, under, part);
        }
        if (best.place >= 0 && w.Grow(best.place, best.under, best.part)) return true;
        if (rng.Next(3) > 0) return false; // saves for it, as a rule
        foreach (int i in trees)
            foreach (var part in new[] { Part.Leaves, Part.Roots, Part.Branches }.OrderBy(_ => rng.Next())) if (!w.S.places[i].tree.old && w.Grow(i, false, part)) return true;
        return false;
    }

    /// <summary>What the second and third chapters have taught, used now and then and never looked up. Returns the seconds it took.</summary>
    static double Crafts(Codex c, Random rng, int hands)
    {
        var w = c.Wood;
        double took = 0;
        bool Now(double chance) { if (rng.NextDouble() >= chance) return false; took += 1.5; return true; }
        bool Any(Short what) => w.S.places.Select((p, i) => p.tree.Here && !p.tree.old && w.TreeDeeds[i].Short == what).Any(x => x);
        if (c.Can(Power.Pores) && !w.Wary && (w.S.narrow ? Any(Short.Air) && !Any(Short.Water) : Any(Short.Water)) && Now(0.4)) w.S.narrow = !w.S.narrow;
        for (int i = 0; i < w.S.places.Count; i++)
        {
            var place = w.S.places[i];
            var p = place.tree;
            if (!p.Here) continue;
            bool dry = w.TreeDeeds[i].Short == Short.Water;
            if (dry && w.CanPour && Now(0.5)) w.Pour(i);
            if (w.CanTap(i, false) && (dry || w.Site == Site.Rock) && Now(0.3)) w.Tap(i, false);
            if (w.CanWax(i, false) && w.SkinOf(p) >= 4 && Now(0.2)) w.Wax(i, false);
            if ((w.Dry || w.Site == Site.Drift && place.rich > 0 && !place.under.Here && w.Season != Season.Summer) && c.Can(Power.Cover) && c.Can(Power.Prune))
            {
                if (!w.S.toGround && place.cover == 0 && Now(0.5)) w.S.toGround = true;
                var most = new[] { Part.Leaves, Part.Branches, Part.Roots }.OrderByDescending(x => p.size[(int)x]).First();
                if (w.S.toGround && place.cover == 0 && p.Living > 5 && w.CanPrune(i, false, most) && Now(0.3)) w.Prune(i, false, most);
            }
            if (place.under.Here && !place.under.shade && w.UnderDeeds[i].Short == Short.Light && w.UnderDeeds[i].Light <= 12 && w.CanTurn(i, true) && Now(0.2)) w.Turn(i, true);
            if (w.TreeDeeds[i].Short == Short.Light && p.lean == 0 && w.CanLean(i, false) && Now(0.1))
                foreach (int side in new[] { 1, -1 }) if (i + side >= 0 && i + side < 7 && w.S.places[i + side].open && w.HeightOf(w.S.places[i + side].tree) < w.HeightOf(p)) w.Lean(i, false, side);
            if (place.under.Here && w.Raises(p, Part.Branches) && w.UnderDeeds[i].Light < 10 && w.CanPrune(i, false, Part.Branches) && Now(0.1)) w.Prune(i, false, Part.Branches);
            if (p.old && w.Year >= 3 && w.DayOfSeason == 0 && Now(0.15)) w.Fell(i, false);
            if (w.Steward && !p.tended && Now(0.3)) w.Tend(i, false);
            if (w.Hungry && w.TreeDeeds[i].Short == Short.Food)
            {
                if (w.CanJoin(i, false) && Now(0.3)) w.Join(i, false);
                else if (w.CanFeed(i) && Now(0.4)) w.Feed(i);
            }
            // The goals of the poor sand ask for rich soil, and for threads.
            if (w.Site == Site.Raked && p.Rings > 2 && !p.old && place.rich < Goal.RichEnough && w.CanFeed(i) && Now(0.3)) w.Feed(i);
            if (w.Site == Site.Drift && p.Rings > 1 && !p.old && place.rich < 3 && w.CanFeed(i) && Now(0.3)) w.Feed(i);
            if (w.Site == Site.Needles && p.Rings > 2 && !p.old && w.CanJoin(i, false) && Now(0.4)) w.Join(i, false);
            if (w.CanStore(i, false) && (w.Season == Season.Winter || w.TreeDeeds[i].Short == Short.Store) && Now(0.5)) w.Store(i, false);
            if (w.Site == Site.Ridge && w.Season == Season.Winter && p.Kind.Evergreen && w.CanWax(i, false) && Now(0.5)) w.Wax(i, false);
        }
        if (w.Inner && hands > 0) took += Share(w, rng);
        // Calls the leaves in when frost is near: by the signs, or by a feeling.
        if (w.CanCall && Now(c.Can(Power.Signs) ? w.FrostOn(w.S.day) ? 0.9 : 0 : w.DayOfSeason >= 2 ? 0.5 : 0.1)) w.Call();
        return took;
    }

    /// <summary>Opens the leaf now and then, and shares out the hands as the numbers beside them say, though not always to the last hand.</summary>
    static double Share(Wood w, Random rng)
    {
        double took = 0;
        for (int k = 0; k < Kind.All.Count; k++)
        {
            if (!w.CanShare(k) || !w.S.places.Exists(p => p.tree.kind == k) || w.S.sharedOn[k] > 0 && (w.S.sharedOn[k] - 1) / Wood.SeasonDays == w.S.day / Wood.SeasonDays) continue;
            var now = w.ShareOf(k);
            var (_, rays, leaves, y) = w.Forecast(k, now, Sky.Clear);
            if (leaves < 6 || y.Scorched < 4 && y.Spilt * 6 < y.Bakes && (y.Bakes - y.Jars) * 4 < y.Bakes || rng.NextDouble() > 0.12) continue;
            var best = w.Best(Kind.All[k], rays, leaves, w.GlareUnder(Sky.Clear));
            if (rng.Next(3) == 0 && best.White > 1) best = best.Moved(2, 0); // a hand wrong
            took += 8;
            for (int guard = 0; guard < 24 && !w.ShareOf(k).Equals(best); guard++)
            {
                var has = w.ShareOf(k);
                int least = 0, to = 0;
                for (int t = 0; t < 3; t++) { if (has[t] > best[t]) least = t; if (has[t] < best[t]) to = t; }
                if (least == to || !w.Move(k, least, to)) break;
            }
        }
        return took;
    }

    /// <summary>Cuts back what is idle when the trunk is what a tree lacks, and, before the storm, whatever a last ring needs.</summary>
    static bool CutBack(Codex c, int cuts, Random rng)
    {
        var w = c.Wood;
        if (!w.Can(Power.Prune)) return false;
        w.S.toGround = false;
        int enough = Aims[c.S.standing], left = w.S.years * Wood.YearDays - w.S.day;
        for (int i = 0; i < w.S.places.Count; i++)
        {
            var p = w.At(i, false);
            if (!p.Here || p.old || p.Rings >= enough || w.CanGrow(i, false, Part.Trunk)) continue;
            var parts = new[] { Part.Leaves, Part.Branches, Part.Roots }.Where(x => w.CanPrune(i, false, x)).OrderByDescending(x => p.size[(int)x]).ToArray();
            if (parts.Length == 0) continue;
            var most = parts[0];
            int least = Math.Min(p.size[0], Math.Min(p.size[1], Math.Min(p.size[2], w.PipeOf(p))));
            if ((cuts & 1) != 0 && w.TreeDeeds[i].Short == Short.Trunk && p.size[(int)most] - w.PruneLoss(p, most) >= least) return w.Prune(i, false, most);
            if ((cuts & 2) != 0 && left <= 2 * Wood.SeasonDays) return w.Prune(i, false, most);
            if ((cuts & 4) != 0 && w.Season == Season.Winter) return w.Prune(i, false, most);
        }
        return false;
    }

    /// <summary>What someone who cuts back at the right time gains over someone who never does.</summary>
    public static void Cutting(int games)
    {
        foreach (int cuts in new[] { 0, 1, 2, 4, 7 })
        {
            var all = new Game[games];
            int how = cuts;
            Parallel.For(0, games, i => all[i] = Everyday(i, how));
            string By(int goal) => $"{all.Average(g => (double)g.Each.Count(e => e.goal == goal)):0.0}";
            Console.WriteLine($"      {new[] { "never cuts", "cuts what is idle", "cuts before the storm", "", "cuts every winter", "", "", "does all three" }[cuts]}: {Mid(all.Select(g => g.Minutes)):0} minutes, {all.Average(g => g.Woods.Count):0.0} woods ({By(0)}, {By(1)}, {By(2)}), {all.Average(g => g.Cuts / (double)g.Woods.Count):0.0} cuts in each");
        }
    }

    /// <summary>Days that hurry by stop as soon as there is something new to do, and never run on for good.</summary>
    public static void Skipping(Action<bool, string> expect)
    {
        var w = Wood.Begin(1, 5);
        w.Can = p => p != Power.Company;
        w.Sow(0, 3, false);
        w.S.sugar = 0;
        bool bare = w.Offers().Count == 0;
        var skip = new Skip(w);
        int days = 0;
        do { w.Day(); days++; } while (!skip.Ends(w) && days < 500);
        expect(bare && days > 1 && days < 60 && w.Offers().Count > 0, $"days hurry by until something can be bought ({days} of them)");

        w.S.sugar = w.GrowCost(w.At(3, false), Part.Leaves);
        skip = new Skip(w);
        int ring = w.GrowCost(w.At(3, false), Part.Trunk);
        do w.Day(); while (!skip.Ends(w));
        expect(w.DayOfSeason == 0 || w.S.sugar >= ring || w.Offers().Count > 1, "and no further than the next season while something waits to be bought");

        // A wood that never has any sugar to spend.
        w = Wood.Begin(1, 5);
        w.Can = p => false;
        w.Sow(0, 3, false);
        w.S.day = w.S.years * Wood.YearDays - 15;
        int Halt() { var s = new Skip(w); do { w.Day(); w.S.sugar = 0; } while (!s.Ends(w)); return w.S.years * Wood.YearDays - w.S.day; }
        expect(Halt() == Skip.BeforeStorm && !w.S.over && Halt() == 0 && w.S.over, "they halt once before the storm, and then run on to it");
    }

    static List<int> Spend(Codex c, Random rng)
    {
        var wrote = new List<int>();
        for (;;)
        {
            var can = Enumerable.Range(0, Leaf.All.Count).Where(l => c.LeafOpen(l) && c.LeafCost(l) >= 0 && c.LeafCost(l) <= c.S.earth).ToList();
            if (can.Count == 0) return wrote;
            int l = can[rng.Next(can.Count)];
            c.WriteLeaf(l);
            wrote.Add(l);
        }
    }

    static double Mid(IEnumerable<double> x) { var a = x.OrderBy(y => y).ToArray(); return a.Length == 0 ? -1 : a[a.Length / 2]; }

    /// <summary>Plays from the opening of one chapter on, with players who share out the hands of their leaves and with some who never do.</summary>
    public static void From(int chapter, int games)
    {
        foreach (int hands in new[] { 1, 0 })
        {
            var all = new Game[games];
            Parallel.For(0, games, i => all[i] = Everyday(i, 1, false, chapter, hands));
            Console.WriteLine(hands > 0 ? "sharing out the hands" : "never sharing them");
            for (int goal = chapter * Goal.PerChapter; goal < Goal.All.Count; goal++)
            {
                var woods = all.SelectMany(g => g.Each.Zip(g.Woods, (e, m) => (e, m)).Where(x => x.e.goal == goal)).ToList();
                if (woods.Count == 0) continue;
                var tries = all.Select(g => (double)g.Each.Count(e => e.goal == goal)).OrderBy(x => x).ToArray();
                Console.WriteLine($"  {Goal.All[goal].Name}: {Mid(tries)} woods ({tries[games / 10]} to {tries[games - 1 - games / 10]}) of {Mid(woods.Select(x => x.m)):0.0} minutes; best days {Mid(woods.Select(x => (double)x.e.best)):0} mist {Mid(woods.Select(x => (double)x.e.mist)):0} glare {Mid(woods.Select(x => (double)x.e.glare)):0}; trees of four rings {woods.Average(x => x.e.great):0.0}");
            }
            foreach (var what in all.SelectMany(g => g.Log.Select(e => e.what)).Distinct().Select(x => (x, at: Mid(all.Select(g => g.Log.Where(e => e.what == x).Select(e => e.minute).DefaultIfEmpty(999).First())))).OrderBy(x => x.at)) Console.Write($"{what.at:0} {what.x}; ");
            Console.WriteLine($"\n  in all {Mid(all.Select(g => g.Minutes)):0} minutes, {all.Count(g => g.Done)} of {games} finished");
        }
    }

    public static void Chapter(int games, Action<bool, string> expect)
    {
        var all = new Game[games];
        Parallel.For(0, games, i => all[i] = Everyday(i));
        // The same player, who lets the days hurry by whenever there is nothing to press.
        var quick = new Game[games];
        Parallel.For(0, games, i => quick[i] = Everyday(i, 1, true));
        double Took(Game g, int chapter) => g.Each.Zip(g.Woods, (e, m) => (e.goal, m)).Where(x => x.goal / Goal.PerChapter == chapter).Sum(x => x.m + 1 / 3.0);
        for (int ch = 0; ch < LiberSilvae.Chapter.Written; ch++)
        {
            int chapter = ch;
            var minutes = all.Select(g => Took(g, chapter)).OrderBy(x => x).ToArray();
            var each = all.SelectMany(g => g.Each.Where(e => e.goal / Goal.PerChapter == chapter)).ToList();
            Console.WriteLine($"      {LiberSilvae.Chapter.All[ch].Name}: {Mid(minutes):0} minutes ({minutes[games / 10]:0} to {minutes[games - 1 - games / 10]:0}), with days that hurry by {Mid(quick.Select(g => Took(g, chapter))):0}; {Mid(all.Select(g => (double)g.Each.Count(e => e.goal / Goal.PerChapter == chapter)))} woods; days with nothing to press {100.0 * each.Sum(e => e.idle) / Math.Max(1, each.Sum(e => e.days)):0}%");
            for (int goal = ch * Goal.PerChapter; goal < (ch + 1) * Goal.PerChapter; goal++)
            {
                var woods = all.SelectMany(g => g.Each.Zip(g.Woods, (e, m) => (e, m)).Where(x => x.e.goal == goal)).ToList();
                if (woods.Count == 0) continue;
                var tries = all.Select(g => (double)g.Each.Count(e => e.goal == goal)).OrderBy(x => x).ToArray();
                Console.WriteLine($"         {Goal.All[goal].Name}: {Mid(tries)} woods ({tries[games / 10]} to {tries[games - 1 - games / 10]}) of {Mid(woods.Select(x => x.m)):0.0} minutes, came to {woods.Average(x => x.e.have):0.0} of {Goal.All[goal].Count(Wood.Begin(1, 1)).want}");
            }
        }
        foreach (var what in all.SelectMany(g => g.Log.Select(e => e.what)).Distinct().Select(x => (x, at: Mid(all.Select(g => g.Log.Where(e => e.what == x).Select(e => e.minute).DefaultIfEmpty(999).First())))).OrderBy(x => x.at))
            Console.Write($"{what.at:0} {what.x}; ");
        Console.WriteLine();
        Console.WriteLine($"      in all {Mid(all.Select(g => g.Minutes)):0} minutes, skipping {Mid(quick.Select(g => g.Minutes)):0}; longest wait for something new: {Mid(all.Select(g => g.Log.Select(e => e.minute).Zip(g.Log.Skip(1).Select(e => e.minute), (a, b) => b - a).Max())):0} minutes");
        expect(all.All(g => g.Done) && quick.All(g => g.Done), "an everyday player finishes every chapter");
        double first = Mid(all.Select(g => Took(g, 0)));
        expect(first > 50 && first < 90, "the first chapter takes an hour or so, with nothing read");
        expect(Mid(quick.Select(g => g.Minutes)) < Mid(all.Select(g => g.Minutes)) * 0.9, "skipping the empty days saves a tenth of the time, and loses nothing");
    }

    // ---------- a player who tries each step in a copy of the wood ----------

    sealed class Move { public double Worth; public int Cost, Place, What = -1; public Func<Wood, bool> Go; public Action<Wood> Even; public bool Opens; }

    /// <summary>For measuring: a part that is never grown, and when rings are bought (1 only when nothing else can grow, 2 always first).</summary>
    [ThreadStatic] static int skip, habit;

    static IEnumerable<Move> Moves(Wood w)
    {
        for (int i = 0; i < w.S.places.Count; i++)
        {
            int at = i;
            if (w.AtEdge(i)) yield return new Move { Cost = w.OpenCost, Place = i, Go = x => x.Open(at), Opens = true };
            var p = w.At(i, false);
            if (p.Here)
            {
                bool ring = w.HasRoom(i, false, Part.Trunk);
                for (int g = 0; g < 4; g++)
                {
                    var part = (Part)g;
                    if (g == skip - 1 || !w.HasRoom(i, false, part)) continue;
                    if (habit == 1 && g == 3 && p.size.Take(3).Min() < w.PipeOf(p) || habit == 2 && g < 3 && ring && p.Living >= 2 * p.Rings + 2) continue;
                    yield return new Move { Cost = w.GrowCost(p, part), Place = i, What = g, Go = x => x.Grow(at, false, part) };
                }
                // Growing leaves, branches and roots alike, the least of them first.
                var least = new[] { 0, 1, 2 }.Where(g => g != skip - 1).OrderBy(g => p.size[g]).ToArray();
                if (w.HasRoom(i, false, Part.Leaves) && !(habit == 2 && ring && p.Living >= 2 * p.Rings + 2)) yield return new Move { Cost = w.GrowCost(p, Part.Leaves), Place = i, What = 4, Go = x => x.Grow(at, false, (Part)least[0]), Even = x => { foreach (int g in least.Skip(1)) x.Grow(at, false, (Part)g); } };
            }
            else if (w.S.places[i].open)
                for (int k = 0; k < Kind.All.Count; k++) { int kind = k; if (w.Known(k) && !Kind.All[k].UnderOnly) yield return new Move { Cost = w.SowCost(k), Place = i, Go = x => x.Sow(kind, at, false) }; }
        }
    }

    static Wood Copy(Wood w)
    {
        Plant P(Plant p) { var q = new Plant(); q.Copy(p); return q; }
        var s = w.S;
        var c = new WoodState
        {
            places = s.places.Select(p => new Place { tree = P(p.tree), under = P(p.under), open = p.open, water = p.water, rich = p.rich, logs = p.logs }).ToList(),
            friends = new List<int>(s.friends), choices = new List<int>(s.choices), day = s.day, years = s.years + 5, sugar = s.sugar, seed = s.seed, made = s.made, rolls = s.rolls,
            freeSapling = s.freeSapling, offer = s.offer, offerPlace = s.offerPlace, offerUnder = s.offerUnder, gale = s.gale, site = s.site,
        };
        return new Wood(c) { Known = w.Known, Can = w.Can, MoreSugar = w.MoreSugar, MoreDew = w.MoreDew, Choices = w.Choices };
    }

    static int YearAhead(Wood w)
    {
        int net = 0;
        w.S.sugar += 100000;
        for (int d = 0; d < Wood.YearDays; d++)
        {
            if (w.S.offer != 0) { w.S.offer = 0; w.S.choices.Clear(); }
            w.Day();
            net += w.MadeToday - w.BurntToday;
        }
        return net;
    }

    static int BestCard(Wood w)
    {
        int best = 0, most = int.MinValue;
        for (int c = 0; c < w.S.choices.Count; c++) { var t = Copy(w); t.Choose(c); int v = YearAhead(t); if (v > most) { most = v; best = c; } }
        return best;
    }

    static void ActWisely(Wood w, ref Move goal)
    {
        if (w.Count == 0) w.Sow(0, 3, false);
        for (;;)
        {
            if (w.S.offer != 0) { w.Choose(BestCard(w)); goal = null; continue; }
            if (goal == null || w.DayOfSeason == 0)
            {
                int now = YearAhead(Copy(w));
                goal = null;
                foreach (var m in Moves(w))
                {
                    var t = Copy(w);
                    t.S.sugar += 100000;
                    int purse = t.S.sugar;
                    m.Go(t);
                    if (t.S.offer != 0) t.Choose(BestCard(t));
                    m.Even?.Invoke(t);
                    // Bare ground is worth the tree that will stand on it, and a ring what it makes room for.
                    if (m.Opens) { t.Sow(t.Known(1) ? 1 : 0, m.Place, false); foreach (var part in new[] { Part.Leaves, Part.Roots, Part.Leaves }) t.Grow(m.Place, false, part); }
                    if (m.What == 3) foreach (var part in new[] { Part.Leaves, Part.Branches, Part.Roots }) if ((int)part != skip - 1) t.Grow(m.Place, false, part);
                    int cost = purse - t.S.sugar;
                    // Days until it can be paid for, and then until it has paid for itself: the fewer the better.
                    double gain = (YearAhead(t) - now) / (double)Wood.YearDays;
                    m.Worth = gain <= 0 ? -1e9 + gain - cost : -(Math.Max(0, m.Cost - w.S.sugar) / Math.Max(1, now / (double)Wood.YearDays) + cost / gain);
                    if (goal == null || m.Worth > goal.Worth) goal = m;
                }
            }
            if (goal == null || goal.Cost > w.S.sugar) return;
            goal.Go(w);
            goal = null;
        }
    }

    static (double net, double earth)[] Play(int seeds, int never, int when, int ground)
    {
        var all = new (double, double)[seeds];
        Parallel.For(0, seeds, s =>
        {
            skip = never; habit = when;
            var w = Wood.Begin(1, 3000 + s);
            w.Known = k => k < 2; w.Can = p => p < Power.Pores;
            w.S.years = 7; w.S.site = ground; w.S.sugar = 60; w.MoreSugar = 1;
            Move goal = null; double net = 0;
            while (!w.S.over) { ActWisely(w, ref goal); w.Day(); net += w.MadeToday - w.BurntToday; }
            all[s] = (net, w.BlackEarth);
            skip = habit = 0;
        });
        return all;
    }

    /// <summary>What it costs to do without each part, and whether it matters when the rings are bought.</summary>
    public static void Worth(int seeds)
    {
        for (int ground = 0; ground < 3; ground++)
        {
            var b = Play(seeds, 0, 0, ground);
            string Loss((double net, double earth)[] r) { var q = r.Select((x, i) => 100 - 100 * x.net / b[i].net).OrderBy(x => x).ToArray(); return $"{q.Average():0}% ({q[seeds / 10]:0}..{q[seeds - 1 - seeds / 10]:0})"; }
            Console.WriteLine($"{(Site)ground}: sugar {b.Average(x => x.net):0}, earth {b.Average(x => x.earth):0}. Lost without leaves {Loss(Play(seeds, 1, 0, ground))}, branches {Loss(Play(seeds, 2, 0, ground))}, roots {Loss(Play(seeds, 3, 0, ground))}, trunk {Loss(Play(seeds, 4, 0, ground))}; rings late {Loss(Play(seeds, 0, 1, ground))}, rings first {Loss(Play(seeds, 0, 2, ground))}");
        }
    }
}
