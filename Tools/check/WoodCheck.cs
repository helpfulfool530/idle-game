using System;
using System.Collections.Generic;
using System.Linq;
using LiberSilvae;

/// <summary>Plays whole woods with simulated players, to see how long things take and whether choices matter.</summary>
static class WoodCheck
{
    /// <summary>What a wood starts with: the kinds that are known, and the lasting help bought so far.</summary>
    sealed class Start
    {
        public string Name, Kinds;
        public int Places = 1, Sugar = 12, Rich, MoreSugar, Dew, Choices = 3;
    }

    static readonly Start[] Starts =
    {
        new Start { Name = "first wood", Kinds = "pine" },
        new Start { Name = "second", Kinds = "pine birch", Sugar = 32, Rich = 1 },
        new Start { Name = "third", Kinds = "pine birch hazel alder", Sugar = 32, Rich = 1, MoreSugar = 1 },
        new Start { Name = "fourth", Kinds = "pine birch hazel alder oak", Sugar = 62, Rich = 1, MoreSugar = 1, Dew = 2 },
        new Start { Name = "sixth", Kinds = "pine birch hazel alder oak rowan willow", Places = 2, Sugar = 112, Rich = 2, MoreSugar = 2, Dew = 4, Choices = 4 },
        new Start { Name = "everything", Kinds = "pine birch hazel alder oak rowan willow beech yew", Places = 2, Sugar = 112, Rich = 3, MoreSugar = 3, Dew = 6, Choices = 4 },
    };

    public static void Run(string[] args)
    {
        if (args.Length > 2) { Wood.Dearer = double.Parse(args[1]); Wood.Base = double.Parse(args[2]); }
        System.Threading.Tasks.Parallel.ForEach(Starts, start =>
        {
            string s = $"\n{start.Name}: {start.Kinds}";
            foreach (bool wise in new[] { true, false }) s += $"\n  {(wise ? "looks ahead" : "at random  ")}  {Average(start, wise, wise ? 4 : 40)}";
            lock (Starts) Console.WriteLine(s);
        });
    }

    /// <summary>A whole game: wood after wood, spending black earth between them, until old growth is reached.</summary>
    public static void Whole(Action<bool, string> expect)
    {
        var c = new Codex();
        var line = new List<string>();
        double days = 0; int all = 0;
        while (!c.S.finished && c.S.woods < 15)
        {
            c.Begin(500 + c.S.woods);
            var w = c.Wood;
            Move goal = null;
            int[] made = new int[w.S.years], steps = new int[w.S.years]; int did = 0, taught = 0;
            while (!w.S.over && !(c.S.finished = w.OldGrowth))
            {
                int y = w.Year, now = y >= 6 && Known(c) >= 8 ? Finish(w, ref goal) : ActWisely(w, ref goal);
                did += now;
                steps[y] += now;
                w.Day();
                made[y] += w.MadeToday - w.BurntToday;
                c.Arrive();
                int met = c.Meet();
                if (met >= 0 && c.Read(met)) taught++;
            }
            all += did; days += w.S.day;
            string kinds = Known(c) + " kinds";
            string lacks = string.Join(", ", w.Marks().Where(m => m.have < m.want).Select(m => m.have + " " + m.words));
            int marks = w.MarksMet, places = w.OpenPlaces, earth = c.Fall();
            Spend(c);
            Console.WriteLine($"      wood {c.S.woods}: {kinds}, {places} places, {did} steps, {taught} lessons, {marks} marks{(lacks == "" ? "" : " (only " + lacks + ")")}, {earth} black earth, sugar a day by year {string.Join(" ", made.Select(m => m / 20))}, steps by year {string.Join(" ", steps)}");
        }
        double minutes = days * 2.5 / 60;
        Console.WriteLine($"      {c.S.woods} woods, about {minutes:0} minutes of days and {all} steps");
        expect(c.S.finished, "a careful player reaches old growth");
        expect(c.S.woods >= 4 && c.S.woods <= 9, "in four to nine woods");
        expect(c.S.lessons.All(x => x), "and meets every lesson");
    }

    /// <summary>Someone who presses twice a day at most, helps the cheapest plant with what it lacks, and never looks ahead.</summary>
    public static void Everyday()
    {
        var c = new Codex();
        var rng = new Random(3);
        while (!c.S.finished && c.S.woods < 9)
        {
            c.Begin(900 + c.S.woods);
            var w = c.Wood;
            int[] made = new int[w.S.years], steps = new int[w.S.years], idle = new int[w.S.years];
            int cards = 0, lessons = 0, most = 0;
            while (!w.S.over && !(c.S.finished = w.OldGrowth))
            {
                int y = w.Year;
                for (int press = 0; press < 2; press++)
                {
                    if (w.S.offer != 0) { w.Choose(rng.Next(w.S.choices.Count)); cards++; continue; }
                    var can = Moves(w).Where(m => m.Cost <= w.S.sugar).ToList();
                    most = Math.Max(most, can.Count(m => m.Words != "sow"));
                    if (can.Count == 0) idle[y]++;
                    else if (Press(w, can, rng)) steps[y]++;
                }
                w.Day();
                made[y] += w.MadeToday - w.BurntToday;
                c.Arrive();
                int met = c.Meet();
                if (met >= 0 && c.Read(met)) lessons++;
            }
            double minutes = (w.S.day * 2.4 + cards * 5 + lessons * 20) / 60;
            string kinds = Known(c) + " kinds", old = string.Join(" ", w.Marks().Select(m => m.have + "/" + m.want));
            int places = w.OpenPlaces, earth = c.Fall();
            Spend(c);
            Console.WriteLine($"      everyday wood {c.S.woods}: {minutes:0.0} minutes, {kinds}, {places} places, {cards} cards, {lessons} lessons, marks {old}, {earth} earth; sugar {string.Join(" ", made.Select(m => m / 20))}; steps {string.Join(" ", steps)}; waiting % {string.Join(" ", idle.Select(i => i * 100 / 40))}");
        }
    }

    static bool Press(Wood w, List<Move> can, Random rng)
    {
        for (int i = 0; i < w.S.places.Count; i++) if (w.Open(i)) return true;
        if (w.Year >= 5 && w.S.places.Count(p => p.logs > 0) < 2) // the book asks for fallen wood
            for (int i = 0; i < w.S.places.Count; i++)
                if (w.S.places[i].logs == 0 && w.S.places[i].tree.age == Kind.Mature && w.S.places[i].under.Here && w.Fell(i, false)) return true;
        var kinds = Enumerable.Range(0, Kind.All.Count).Where(k => w.Known(k)).OrderBy(_ => rng.Next()).ToList();
        for (int i = 0; i < w.S.places.Count; i++)
            for (int u = 0; u < 2; u++)
                foreach (int k in kinds)
                {
                    int below = w.S.places[i].tree.kind, left = i > 0 ? w.S.places[i - 1].tree.kind : -1;
                    if ((k != below && k != left || kinds.Count == 1 && u == 0) && w.Sow(k, i, u == 1)) return true;
                }
        (int cost, int place, bool under, Part part) best = (int.MaxValue, 0, false, Part.Leaves);
        for (int i = 0; i < w.S.places.Count; i++)
            for (int u = 0; u < 2; u++)
            {
                var p = w.At(i, u == 1);
                if (!p.Here) continue;
                var lacks = (u == 1 ? w.UnderDeeds : w.TreeDeeds)[i].Short;
                var part = lacks == Short.Branches ? Part.Branches : lacks == Short.Roots ? Part.Roots : lacks == Short.Water || lacks == Short.Light ? Part.Trunk : lacks == Short.Leaves ? Part.Leaves : (Part)rng.Next(3);
                if (w.CanGrow(i, u == 1, part) && w.GrowCost(p, part) < best.cost) best = (w.GrowCost(p, part), i, u == 1, part);
            }
        return best.cost < int.MaxValue && w.Grow(best.place, best.under, best.part);
    }

    static int Known(Codex c) => c.S.kinds.Count(k => k);

    static void Spend(Codex c)
    {
        for (;;)
        {
            var can = new List<(int cost, Func<bool> buy)>();
            for (int k = 0; k < Kind.All.Count; k++) { int kk = k; if (!c.S.kinds[k] && Kind.All[k].Arrives == 0) can.Add((Kind.All[k].Page, () => c.WriteKind(kk))); }
            for (int l = 0; l < Leaf.All.Count; l++) { int ll = l; if (c.LeafCost(l) >= 0) can.Add((c.LeafCost(l), () => c.WriteLeaf(ll))); }
            if (can.Count == 0) return;
            var next = can.OrderBy(x => x.cost).First();
            if (next.cost > c.S.earth) return;
            next.buy();
        }
    }

    /// <summary>In the last years, sees to the marks of old growth: more kinds, trees beneath trees, and fallen wood.</summary>
    static int Finish(Wood w, ref Move goal)
    {
        if (w.S.offer != 0) w.Choose(BestCard(w));
        var here = new HashSet<int>();
        foreach (var p in w.S.places) foreach (var q in new[] { p.tree, p.under }) if (q.Here) here.Add(q.kind);
        if (w.S.places.Count(p => p.logs > 0) < 2)
        {
            int at = -1;
            for (int i = 0; i < w.S.places.Count; i++)
                if (w.S.places[i].tree.Here && w.S.places[i].logs == 0 && (at < 0 || w.S.places[i].tree.Growths < w.S.places[at].tree.Growths)) at = i;
            if (at >= 0) { w.Fell(at, false); goal = null; }
        }
        if (here.Count < 8) // make room for another kind beneath a tree whose own kind stands elsewhere too
            for (int i = 0; i < w.S.places.Count; i++)
                if (w.S.places[i].under.Here && !Enumerable.Range(0, w.S.places.Count).Any(j => !w.S.places[j].tree.Here && w.S.places[j].open) && w.S.sugar > 300
                    && w.S.places.Sum(p => (p.tree.kind == w.S.places[i].under.kind ? 1 : 0) + (p.under.kind == w.S.places[i].under.kind ? 1 : 0)) > 1
                    && Enumerable.Range(0, Kind.All.Count).Any(k => w.Known(k) && !here.Contains(k)))
                { w.Fell(i, true); goal = null; break; }
        for (int i = 0; i < w.S.places.Count; i++)
            for (int u = 0; u < 2; u++)
                for (int k = 0; k < Kind.All.Count; k++)
                    if (!here.Contains(k) && w.CanSow(k, i, u == 1)) { w.Sow(k, i, u == 1); goal = null; return 1; }
        return ActWisely(w, ref goal);
    }

    static Wood Begin(Start start, int seed)
    {
        var w = Wood.Begin(start.Places, seed);
        var known = new HashSet<int>(start.Kinds.Split(' ').Select(Kind.Find));
        w.Known = known.Contains;
        w.S.sugar = start.Sugar;
        w.MoreSugar = start.MoreSugar; w.MoreDew = start.Dew; w.Choices = start.Choices;
        foreach (var p in w.S.places) p.rich = start.Rich;
        return w;
    }

    static string Average(Start start, bool wise, int runs)
    {
        var made = new double[12];
        double open = 0, earth = 0, sown = 0, grown = 0, old = 0; int wait = 0;
        var ages = new double[4]; var waits = new List<int>();
        for (int r = 0; r < runs; r++)
        {
            var w = Begin(start, 1000 + r);
            var rng = new Random(r);
            int gap = 0;
            Move goal = null;
            while (!w.S.over)
            {
                int did = wise ? ActWisely(w, ref goal) : ActAtRandom(w, rng);
                grown += did;
                if (did > 0) { waits.Add(gap); gap = 0; } else gap++;
                wait = Math.Max(wait, gap);
                int y = w.Year;
                w.Day();
                made[y] += (w.MadeToday - w.BurntToday) / 20.0;
            }
            open += w.OpenPlaces; earth += w.BlackEarth; old += w.OldGrowth ? 1 : 0;
            foreach (var p in w.S.places) foreach (var q in new[] { p.tree, p.under }) if (q.Here) { ages[q.age]++; sown++; }
        }
        waits.Sort();
        return $"places {open / runs:0.0}  earth {earth / runs,5:0.0}  steps {grown / runs,4:0}  days between: half within {waits[waits.Count / 2]}, longest {wait,3}  ages {string.Join("/", ages.Select(a => (a / runs).ToString("0.0")))}"
               + $"  old growth {100 * old / runs:0}%  net a day by year: {string.Join(" ", made.Select(m => (m / runs).ToString("0")))}";
    }

    sealed class Move { public double Worth; public int Cost; public Func<Wood, bool> Go; public string Words; }

    static IEnumerable<Move> Moves(Wood w)
    {
        for (int i = 0; i < w.S.places.Count; i++)
        {
            int at = i;
            if (w.AtEdge(i)) yield return new Move { Cost = w.OpenCost, Go = x => x.Open(at), Words = "open" };
        }
        for (int i = 0; i < w.S.places.Count; i++)
            for (int u = 0; u < 2; u++)
            {
                int place = i; bool under = u == 1; var p = w.At(i, under);
                if (p.Here)
                {
                    if (p.Growths < Wood.MostGrowths && !w.Waits(i, under))
                        for (int g = 0; g < 4; g++)
                        {
                            var part = (Part)g;
                            yield return new Move { Cost = w.GrowCost(p, part), Go = x => x.Grow(place, under, part), Words = "grow" };
                        }
                    continue;
                }
                for (int k = 0; k < Kind.All.Count; k++)
                {
                    int kind = k;
                    if (!w.S.places[i].open || !w.Known(k) || (under ? !w.S.places[i].tree.Here : Kind.All[k].UnderOnly)) continue;
                    yield return new Move { Cost = w.SowCost(k), Go = x => x.Sow(kind, place, under), Words = "sow" };
                }
            }
    }

    static int ActAtRandom(Wood w, Random rng)
    {
        int did = 0;
        for (;;)
        {
            if (w.S.offer != 0) { w.Choose(rng.Next(w.S.choices.Count)); continue; }
            var can = Moves(w).Where(m => m.Cost <= w.S.sugar).ToList();
            if (can.Count == 0) return did;
            can[rng.Next(can.Count)].Go(w);
            did++;
        }
    }

    // ---------- a player who tries each step in a copy of the wood ----------

    static Wood Copy(Wood w)
    {
        Plant P(Plant p) => new Plant { kind = p.kind, age = p.age, water = p.water, parts = (int[])p.parts.Clone(), size = (int[])p.size.Clone(), boons = new List<int>(p.boons) };
        var s = w.S;
        var c = new WoodState
        {
            places = s.places.Select(p => new Place { tree = P(p.tree), under = P(p.under), open = p.open, water = p.water, rich = p.rich, logs = p.logs }).ToList(),
            friends = new List<int>(s.friends), choices = new List<int>(s.choices), day = s.day, years = s.years + 5, sugar = s.sugar, seed = s.seed, made = s.made, rolls = s.rolls,
            freeSapling = s.freeSapling, offer = s.offer, offerPlace = s.offerPlace, offerUnder = s.offerUnder, gale = s.gale,
        };
        return new Wood(c) { Known = w.Known, MoreSugar = w.MoreSugar, MoreDew = w.MoreDew, Choices = w.Choices };
    }

    /// <summary>Net sugar over the coming year if nothing more is done.</summary>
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

    static int ActWisely(Wood w, ref Move goal)
    {
        int did = 0;
        for (;;)
        {
            if (w.S.offer != 0) { w.Choose(BestCard(w)); goal = null; continue; }
            if (goal == null || w.DayOfSeason == 0 && did == 0)
            {
                int now = YearAhead(Copy(w));
                double left = Math.Max(1, (w.S.years * Wood.YearDays - w.S.day) / (double)Wood.YearDays);
                goal = null;
                foreach (var m in Moves(w))
                {
                    var t = Copy(w);
                    t.S.sugar += 100000;
                    m.Go(t);
                    int cost = m.Cost;
                    if (m.Words == "open")
                    {
                        int i = Enumerable.Range(0, t.S.places.Count).First(x => t.S.places[x].open && !w.S.places[x].open), before = t.S.sugar;
                        t.Sow(0, i, false);
                        foreach (var part in new[] { Part.Leaves, Part.Branches, Part.Roots, Part.Leaves }) { if (t.S.offer != 0) t.Choose(0); t.Grow(i, false, part); }
                        cost += before - t.S.sugar;
                    }
                    if (t.S.offer != 0) t.Choose(BestCard(t));
                    m.Worth = (YearAhead(t) - now + 0.5) / Math.Max(1, cost);
                    if (goal == null || m.Worth > goal.Worth) goal = m;
                }
                if (goal != null && goal.Worth * left < 0.7) goal = null; // would not pay itself back
                if (goal == null) // near the end, sugar is best turned to age, which leaves black earth
                    goal = Moves(w).Where(m => m.Words == "grow").OrderBy(m => m.Cost).FirstOrDefault();
            }
            if (goal == null || goal.Cost > w.S.sugar) return did;
            if (!goal.Go(w)) { goal = null; return did; }
            goal = null;
            did++;
        }
    }
}
