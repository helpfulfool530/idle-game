using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiberSeminum;

/// <summary>Plays the whole book, all nine woods, and tells how long each takes. check long [books] [tune rounds]</summary>
static class Long
{
    /// <summary>Minutes a person spends on the pages between two years, and between two woods: an estimate, for the simulated player does not read.</summary>
    public const double Between = 1.25, OnTheMap = 3;

    public sealed class Book { public Style Who; public List<YearPlayed> Years = new(); public Chronicle C; public double Minutes => Years.Sum(y => y.Minutes) + Years.Count * Between + C.S.grown.Count * OnTheMap; }

    public static int Run(string[] args)
    {
        int books = args.Length > 1 ? int.Parse(args[1]) : 40;
        Report(Play(books, 0));
        return 0;
    }

    public static List<Book> Play(int books, int salt, Style[] people = null)
    {
        people ??= Player.People;
        var all = new Book[books * people.Length];
        Parallel.For(0, all.Length, i =>
        {
            int g = i / people.Length + salt;
            var b = new Book { Who = people[i % people.Length], C = new Chronicle() };
            var c = b.C;
            c.S.dice = (uint)(g * 48271 + 11);
            while (!c.S.ended && b.Years.Count < 160)
            {
                if (c.S.wood < 0)
                {
                    // Takes along the dearest boon, and goes to the first wood that is open.
                    int keep = Enumerable.Range(0, Boon.All.Count).Where(c.MayKeep).OrderByDescending(k => Boon.All[k].Price).DefaultIfEmpty(-1).First();
                    if (keep >= 0) c.Keep(keep); else c.S.mayKeep = false;
                    c.Go(Enumerable.Range(0, Wood.All.Count).First(c.MayGo));
                }
                b.Years.Add(Player.PlayYear(c, (uint)(g * 7919 + b.Years.Count * 104729 + 1), b.Who));
            }
            all[i] = b;
        });
        return all.ToList();
    }

    /// <summary>What the long book promises: ten to fifteen hours, no wood a wall, and none a walk.</summary>
    public static IEnumerable<(string what, bool so)> Fair(int books)
    {
        var all = Play(books, 500);
        foreach (var who in Player.People)
        {
            var b = all.Where(a => a.Who == who).ToList();
            double h = Mid(b.Select(a => a.Minutes / 60));
            yield return ($"every {who.Name} player finishes the book", b.All(a => a.C.S.ended));
            yield return ($"the book takes a {who.Name} player 9 to 15.5 hours (it is {h:0.0})", h >= 9 && h <= 15.5);
        }
        for (int w = 0; w < Wood.All.Count; w++)
        {
            var y = all.SelectMany(a => a.Years).Where(a => a.Wood == w).ToList();
            double won = 100.0 * y.Count(a => a.Won) / y.Count, hours = y.Sum(a => a.Minutes + Between) / 60 / all.Count;
            yield return ($"{Wood.All[w].Name}: 45 to 92 of 100 years are won (it is {won:0})", won >= 45 && won <= 92);
            yield return ($"{Wood.All[w].Name}: it takes 0.6 to 2.2 hours (it is {hours:0.0})", hours >= 0.6 && hours <= 2.2);
        }
    }

    static double Mid(IEnumerable<double> v, double at = 0.5) { var o = v.OrderBy(a => a).ToList(); return o.Count == 0 ? 0 : o[(int)((o.Count - 1) * at)]; }

    static void Report(List<Book> all)
    {
        Console.WriteLine("wood       years  hours  won%  last year won%  boons at end   fights won%, seconds (snail drake hare wyrm)");
        for (int w = 0; w < Wood.All.Count; w++)
        {
            var y = all.SelectMany(b => b.Years).Where(a => a.Wood == w).ToList();
            if (y.Count == 0) continue;
            var per = all.Select(b => b.Years.Where(a => a.Wood == w).ToList()).Where(l => l.Count > 0).ToList();
            var last = y.Where(a => a.Last).ToList();
            var f = y.SelectMany(a => a.Fights).ToList();
            Console.WriteLine($"{Wood.All[w].Id,-9} {per.Average(l => l.Count),6:0.0} {per.Average(l => l.Sum(a => a.Minutes + Between) + OnTheMap) / 60,6:0.00} {100.0 * y.Count(a => a.Won) / y.Count,5:0} {100.0 * last.Count(a => a.Won) / Math.Max(1, last.Count),12:0} {per.Average(l => l[^1].Carved),14:0.0}      "
                + string.Join("  ", Enumerable.Range(0, 4).Select(s => { var x = f.Where(a => a.Season == s).ToList(); return $"{100.0 * x.Count(a => a.Won) / Math.Max(1, x.Count),3:0} {Mid(x.Select(a => a.Seconds)),3:0}s"; })));
        }
        foreach (var who in Player.People)
        {
            var b = all.Where(a => a.Who == who).ToList();
            var h = b.Where(a => a.C.S.ended).Select(a => a.Minutes / 60).ToList();
            Console.WriteLine($"{who.Name,-11} finished {100 * h.Count / b.Count}%, hours {Mid(h, .1):0.0} / {Mid(h):0.0} / {Mid(h, .9):0.0} (tenth, middle, nine tenths), years {Mid(b.Select(a => (double)a.Years.Count)):0}, wishes kept {100.0 * b.Sum(a => a.Years.Count(y => y.Wished)) / b.Sum(a => a.Years.Count):0}%, notes {b.Average(a => Enumerable.Range(0, Card.All.Count).Sum(c => a.C.Notes(c))):0} of {2 * Card.All.Count}");
        }
        if (deeds)
        {
            Console.WriteLine("deeds in a whole book (middle):");
            for (int c = 0; c < Card.All.Count; c++) Console.WriteLine($"  {Card.All[c].Id,-11} {Mid(all.Select(a => (double)a.C.S.deeds[c])):0}  asks {string.Join(", ", Card.All[c].Asks)}");
            Console.WriteLine("wishes kept of a hundred:");
            foreach (var w in Wish.All) { var y = all.SelectMany(a => a.Years).Where(a => a.Wish == w.Id).ToList(); if (y.Count > 0) Console.WriteLine($"  {w.Id,-11} {100.0 * y.Count(a => a.Wished) / y.Count,3:0} of {y.Count}"); }
        }
    }
    public static bool deeds = Environment.GetEnvironmentVariable("DEEDS") == "1";
}
