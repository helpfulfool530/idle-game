using System;
using System.Collections.Generic;
using System.Linq;
using LiberSilvae;

// Checks the rules, then plays whole years and a whole game with simple simulated players to report pacing.
//   dotnet run --project Tools/check
static class Program
{
    static int failures;

    static void Expect(bool ok, string what)
    {
        if (!ok) failures++;
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + what);
    }

    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "paint") { Preview.Run(args[1]); return 0; }
        if (args.Length > 0 && args[0] == "wood") { WoodCheck.Run(); return 0; }
        Rules();
        Styles();
        Autumns();
        Whole("tends well", "mind");
        Whole("sets and forgets", "set");
        Console.WriteLine(failures == 0 ? "all checks passed" : failures + " checks failed");
        return failures == 0 ? 0 : 1;
    }

    static void Rules()
    {
        var g = new Grove();
        Expect(!g.Growing && g.S.kinds[0].known && !g.S.kinds[1].known, "a new book knows only the pine");
        g.Sow(0, 1);
        var y = g.Year;
        while (y.SunHeight > 0) y.Tick(0.1);
        y.Tick(0.1);
        Expect(y.SugarRate == 0 && y.BurnRate > 0 && y.Holding == Limit.Night, "no sugar at night, but the tree still burns some");
        while (y.SunHeight < 0.6) y.Tick(0.1);
        y.S.pores = 0; y.Tick(0.1);
        Expect(y.SugarRate == 0 && y.WaterOut == 0 && y.Holding == Limit.Air, "shut pores stop both sugar and water loss");
        y.S.pores = 1; y.S.water = 0; y.S.size[0] = 0.01; double leaves = y.S.size[3]; y.Tick(0.1);
        Expect(y.Holding == Limit.Water && y.S.size[3] < leaves, "a dry tree makes less and drops leaves");
        y.S.size[3] = 50; double shade = y.Shade; y.S.size[2] = 50;
        Expect(shade > y.Shade, "branches relieve shading");
        while (!y.Over) y.Tick(0.1);
        int seeds = g.Harvest();
        Expect(!g.Growing && g.S.seeds == seeds && seeds > 0 && g.S.kinds[0].bestStage > 0, "winter brings seeds, and the tree joins the forest");
        g.S.seeds = 1000;
        Expect(!g.Learn(2) && g.Learn(1) && g.S.seeds == 1000 - Species.All[1].SeedCost, "kinds are learned in order, at the shown price");
        int cost = g.CommonCost(0), had = g.S.seeds;
        Expect(g.BuyCommon(0) && g.S.seeds == had - cost && g.CommonCost(0) > cost, "gifts cost what they say, and then more");
        g.S.gifts[1] = Species.Common[1].Max;
        Expect(!g.BuyCommon(1), "a full gift cannot be bought");
        Expect(new Grove(new GroveState { gifts = null, kinds = null, lessons = null, year = null }).S.kinds.Length == 5, "a damaged save still opens");
        var slept = new Grove(g.S);
        Expect(!slept.Growing && slept.S.year.size[2] >= 50 && slept.S.year.time >= TreeYear.Length - 1, "last year's tree is still there when the book is reopened in winter");
        g.S.wisePores = g.S.year.selfPores = false;
        g.BuyWisePores(); g.Sow(0, 2);
        Expect(g.S.year.selfPores, "wise pores work from the next tree on");
        g.S.year.selfPores = false; while (!g.Year.Over) g.Year.Tick(0.1); g.Harvest(); g.Sow(0, 3);
        Expect(!g.S.year.selfPores, "a player who minds the pores by hand is left to it");
        Closing();
        Lessons();
        Expect(Lesson.All.All(l => l.Text.Length < 420), "lessons fit their page");
        Expect(Scribe.Roman(1994) == "MCMXCIV" && Scribe.Number(1234567) == "1.23m" && Scribe.Number(0.03) == "0.03", "numbers are written properly");
    }

    static void Closing()
    {
        var g = new Grove();
        g.S.kinds[1].known = true;
        g.Sow(1, 5);
        var y = g.Year;
        Expect(!y.CanClose, "a year cannot be closed before autumn");
        while (!y.CanClose) y.Tick(0.1);
        int now = y.Seeds, closed = y.SeedsIfClosed, stage = y.Stage;
        while (y.Now != Weather.Frost) y.Tick(0.1);
        double leaves = y.S.size[3];
        for (int i = 0; i < 150; i++) y.Tick(0.1);
        Expect(y.S.size[3] < 0.7 * leaves, "frost kills broad leaves");
        closed = y.SeedsIfClosed;
        y.Close();
        Expect(y.Over && y.Seeds == closed && closed >= now && y.Stage >= stage, "closing the year gives the seeds it promised, and the tree keeps its age");
        g.Harvest();
        Expect(g.S.kinds[1].shape[3] > 1, "the forest remembers the tree in full leaf");

        // Wise pores should bring every kind through the worst summers without running dry.
        double driest = 1;
        for (int kind = 0; kind < 5; kind++)
            for (int k = 0; k < 6; k++)
            {
                var w = new Grove();
                w.S.kinds[kind].known = true;
                w.S.seeds = 20; w.BuyWisePores();
                w.Sow(kind, 200 + k);
                Ask(w.Year, 3, 2, 3, 4, 0);
                while (!w.Year.Over) { w.Year.Tick(0.1); if (w.Year.S.time > 60) driest = Math.Min(driest, w.Year.S.water / w.Year.Tank); }
            }
        Expect(driest > 0.02, $"wise pores never let a tree run dry (lowest {driest:0%} of its water)");
    }

    static void Lessons()
    {
        var g = new Grove();
        var opened = new List<int>();
        int first = -1;
        double last = -1000, nearest = 1000;
        for (int year = 0; year < 3; year++)
        {
            g.S.kinds[1].known = true;
            g.Sow(year == 0 ? 0 : 1, year + 1);
            last = -1000;
            int met = 0;
            while (!g.Year.Over)
            {
                g.Year.Tick(0.1);
                int lesson = g.Meet();
                if (lesson < 0) continue;
                if (first < 0) first = lesson;
                nearest = Math.Min(nearest, g.S.year.time - last);
                last = g.S.year.time;
                met++;
            }
            opened.Add(met);
            g.Harvest();
        }
        Console.WriteLine("      lessons opened each year: " + string.Join(", ", opened));
        Expect(first == 0, "the first lesson is the recipe itself");
        Expect(nearest >= Grove.LessonGap - 0.01 && opened[0] >= 5 && opened[0] <= 9 && g.S.lessons.All(l => l), "lessons come one at a time, and all have opened by the third year");
    }

    static void Ask(TreeYear y, params int[] a) => Array.Copy(a, y.S.ask, 5);

    static readonly int[][] Asks = { new[] { 3, 2, 3, 4, 0 }, new[] { 5, 2, 2, 2, 0 }, new[] { 2, 5, 2, 2, 0 }, new[] { 2, 1, 5, 2, 0 }, new[] { 2, 1, 2, 5, 0 } };

    static TreeYear Imagine(TreeYear y, double[] traits)
    {
        var s = y.S;
        return new TreeYear(new YearState
        {
            alive = true, species = s.species, seed = s.seed, time = s.time, water = s.water, sugarMade = s.sugarMade,
            greatest = s.greatest, seedSugar = s.seedSugar, pores = s.pores, size = (double[])s.size.Clone(), ask = (int[])s.ask.Clone(),
        }, traits);
    }

    // Twice a day tries a few answers in its head and picks the one that turns out best, as someone who
    // has learned the game would.
    static void Mind(TreeYear y, double[] traits, double seedsFrom)
    {
        bool seeding = y.Year > seedsFrom;
        double best = -1, pores = y.S.pores;
        int[] ask = y.S.ask;
        foreach (var a in Asks)
            foreach (double p in new[] { 0.3, 0.45, 0.6, 0.75, 0.9 })
            {
                var z = Imagine(y, traits);
                z.S.pores = p;
                if (!seeding) Array.Copy(a, z.S.ask, 5);
                double until = z.S.time + 90;
                while (z.S.time < until && !z.Over) z.Tick(0.5);
                if (z.S.sugarMade > best) { best = z.S.sugarMade; pores = p; ask = a; }
            }
        y.S.pores = pores;
        if (seeding) Ask(y, 0, 0, 0, 0, 5); else Array.Copy(ask, y.S.ask, 5);
    }

    static string Calling = "well";
    static bool RestInAutumn;
    static double closedOn;

    // Thinks ahead to winter, and picks the best day to close the year.
    static int BestDayToClose(TreeYear y, double[] traits)
    {
        int best = 0, seeds = -1;
        for (int day = y.DayNumber; day < TreeYear.Days; day++)
        {
            var z = Imagine(y, traits);
            Ask(z, 0, 0, 0, 0, 5);
            while (z.DayNumber < day) z.Tick(0.5);
            if (z.SeedsIfClosed > seeds) { seeds = z.SeedsIfClosed; best = day; }
        }
        return best;
    }

    static void Play(Grove g, string how, double seedsFrom = 0.68)
    {
        var y = g.Year;
        var traits = g.TraitsOf(y.S.species);
        double next = 0, called = 0;
        while (!y.Over)
        {
            if (how == "mind" && RestInAutumn && y.Year > seedsFrom + 0.02) { y.Tick(0.1); continue; }
            if (how == "mind" && y.CanClose && y.S.time >= called)
            {
                called = y.S.time + 10;
                if (Calling != "never" && (Calling == "at once" || BestDayToClose(y, traits) <= y.DayNumber))
                {
                    closedOn = y.S.time / TreeYear.Day;
                    y.Close();
                    break;
                }
            }
            if (how == "mind") { if (y.S.time >= next) { Mind(y, traits, seedsFrom); next += 15; } }
            else if (y.Year > seedsFrom) Ask(y, 0, 0, 0, 0, 5);
            else if (how == "leaves") Ask(y, 1, 1, 0, 5, 0);
            else if (how == "branches") Ask(y, 1, 1, 5, 1, 0);
            else if (how == "roots") Ask(y, 5, 1, 1, 1, 0);
            else if (how == "set") Ask(y, 3, 2, 3, 4, 0);
            y.Tick(0.1);
        }
    }

    static (double sugar, double seeds, double size) Average(string how, double seedsFrom = 0.68)
    {
        double a = 0, b = 0, c = 0;
        for (int k = 0; k < 12; k++)
        {
            var g = new Grove(); g.Sow(0, k); Play(g, how, seedsFrom);
            a += g.Year.S.sugarMade / 12; b += g.Year.Seeds / 12.0; c += g.Year.Greatest / 12;
        }
        return (a, b, c);
    }

    static void Styles()
    {
        Console.WriteLine("\nfirst pine, twelve different years each:");
        foreach (var how in new[] { "leaves", "branches", "roots", "set", "mind" })
        {
            var (sugar, seeds, size) = Average(how);
            Console.WriteLine($"  {how,-9} sugar {sugar,6:0}   seeds {seeds,5:0.0}   size {size,5:0}");
        }
        Console.WriteLine("  tending well, turning to seeds at: " + string.Join("  ", new[] { 0.3, 0.5, 0.6, 0.7, 0.8, 0.9 }.Select(s => $"{s:0%} {Average("mind", s).seeds:0.0}")));
        double well = Average("mind").seeds;
        Expect(well > 1.25 * Average("set").seeds, "tending the tree beats leaving it alone");
        foreach (var one in new[] { "leaves", "branches", "roots" }) Expect(well > 1.7 * Average(one).seeds, "growing mostly " + one + " does poorly");
        Expect(Average("mind", 0.7).seeds > Average("mind", 0.3).seeds && Average("mind", 0.7).seeds > Average("mind", 0.92).seeds, "seeding too early or too late does poorly");
    }

    static void Autumns()
    {
        Console.WriteLine("\none year of a birch with six gifts, by when the year is closed:");
        var seeds = new Dictionary<string, double>();
        foreach (string when in new[] { "never", "at once", "well" })
        {
            Calling = when;
            double sum = 0, days = 0; closedOn = TreeYear.Days;
            for (int k = 0; k < 8; k++)
            {
                var g = new Grove();
                g.S.kinds[1].known = true;
                for (int i = 0; i < 6; i++) g.S.gifts[i] = 1;
                g.Sow(1, 40 + k);
                Play(g, "mind");
                sum += g.Year.Seeds / 8.0; days += closedOn / 8;
            }
            seeds[when] = sum;
            Console.WriteLine($"  {when,-8} {sum:0.0} seeds, on day {days + 1:0}");
        }
        Calling = "well";
        // How much a good day beats waiting for winter, and on which days it falls, for the first pine and for a birch.
        foreach (int kind in new[] { 0, 1 })
        {
            var gains = new List<double>(); var on = new List<int>();
            for (int k = 0; k < 16; k++)
            {
                double Year(string when)
                {
                    Calling = when; closedOn = TreeYear.Days;
                    var g = new Grove(); g.S.kinds[kind].known = true;
                    for (int i = 0; i < 6; i++) g.S.gifts[i] = kind;
                    g.Sow(kind, 300 + k); Play(g, "mind");
                    return g.Year.Seeds;
                }
                double never = Year("never"), well = Year("well");
                gains.Add(well / never - 1); on.Add((int)closedOn + 1);
            }
            on.Sort();
            Console.WriteLine($"  {Species.All[kind].Name}: a good day beats waiting by {gains.Min():0%} to {gains.Max():0%}, on days {string.Join(" ", on)}");
        }
        Calling = "well";
        double tended = Average("mind").seeds;
        RestInAutumn = true;
        Calling = "never";
        double rested = Average("mind").seeds;
        RestInAutumn = false;
        Calling = "well";
        Console.WriteLine($"  a first pine, tended through autumn: {tended:0.0} seeds, left alone in autumn: {rested:0.0}");
        Expect(tended > 1.1 * rested, "autumn is worth tending, even for an evergreen");
        Expect(seeds["well"] > 1.08 * seeds["never"] && seeds["well"] > 1.04 * seeds["at once"], "when to call the leaves home is worth thinking about");
    }

    static void Whole(string label, string how)
    {
        Console.WriteLine($"\na whole game, by someone who {label}:");
        var g = new Grove();
        int years = 0;
        while (g.OldGrowth < 1 && years < 60)
        {
            // Grow the kind furthest from Ancient, newest first.
            int kind = 0;
            for (int i = 0; i < 5; i++) if (g.S.kinds[i].known && g.S.kinds[i].bestStage < TreeYear.Ancient) kind = i;
            g.Sow(kind, 100 + years);
            Play(g, how);
            int stage = g.Year.Stage; double size = g.Year.Greatest;
            int seeds = g.Harvest();
            years++;
            for (int i = 1; i < 5; i++) g.Learn(i);
            int nextKind = Enumerable.Range(0, 5).FirstOrDefault(i => !g.S.kinds[i].known);
            int keep = 0;
            for (bool bought = true; bought;)
            {
                bought = false;
                int best = -1, price = int.MaxValue;
                for (int i = 0; i < Species.Common.Count; i++)
                    if (g.S.gifts[i] < Species.Common[i].Max && g.CommonCost(i) < price) { best = i; price = g.CommonCost(i); }
                if (nextKind > 0 && price > Species.All[nextKind].SeedCost / 3) keep = int.MaxValue; // save for the next kind
                if (best >= 0 && keep == 0) bought = g.BuyCommon(best);
            }
            Console.WriteLine($"  year {years,2}  {Species.All[kind].Name,-6} {TreeYear.StageNames[stage],-11} size {size,4:0}  +{seeds,3} seeds   old growth {g.OldGrowth:0%}");
        }
        Console.WriteLine($"  {years} years, about {years * TreeYear.Wait / 3600:0.0} hours");
        Expect(g.OldGrowth >= 1, "the forest can be finished");
    }
}
