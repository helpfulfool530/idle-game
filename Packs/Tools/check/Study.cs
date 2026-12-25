using System;
using System.Collections.Generic;
using System.Linq;
using LiberSeminum;

/// <summary>
/// Looks for weak spots in play. check study [books] [what ...]
///     time    how long there is nothing to do, what the cards do, and how sugar heaps up
///     first   the first five years of the book
///     skill   how much it matters what the player decides
///     cards   whole books without each card, and with twice as many of it
///     boons   whole books without each boon, and with it from the start of every wood
///     wishes  how often each wish is kept
///     short   one line for each kind of player, for comparing one set of rules with another
/// A name after a colon, as in :birch, looks at that card or boon alone.
/// </summary>
static class Study
{
    static int books = 40;
    static List<string> only = new();
    static double Mid(IEnumerable<double> v, double at = 0.5) { var o = v.OrderBy(a => a).ToList(); return o.Count == 0 ? 0 : o[(int)((o.Count - 1) * at)]; }

    public static int Run(string[] args)
    {
        if (args.Length > 1 && int.TryParse(args[1], out int n)) books = n;
        var what = args.Skip(1).Where(a => !int.TryParse(a, out _)).ToList();
        only = what.Where(a => a.StartsWith(":")).Select(a => a[1..]).ToList(); what.RemoveAll(a => a.StartsWith(":"));
        bool All(string w) => what.Count == 0 || what.Contains(w);
        if (All("time")) Time();
        if (All("first")) First();
        if (All("skill")) Skill();
        if (All("cards")) Cards();
        if (All("boons")) Boons();
        if (All("wishes")) Wishes();
        if (All("short")) Short();
        return 0;
    }

    static string Line(IEnumerable<double> v, string form = "0") => string.Join(" ", v.Select(a => a.ToString(form).PadLeft(5)));

    static void Time()
    {
        var all = Long.Play(books, 0);
        Console.WriteLine("seconds with nothing to lay, open or buy, in a year: by season, then the longest stretch by season (middle, and one year in ten)");
        foreach (var who in Player.People)
            for (int w = 0; w < Wood.All.Count; w++)
            {
                var y = all.Where(b => b.Who == who).SelectMany(b => b.Years).Where(a => a.Wood == w).ToList();
                Console.WriteLine($"{who.Name,-11}{Wood.All[w].Id,-9} hours {y.Sum(a => a.Minutes + Long.Between) / 60 / books,5:0.00}  won {100.0 * y.Count(a => a.Won) / y.Count,3:0}   idle {Line(Enumerable.Range(0, 4).Select(s => Mid(y.Where(a => a.Season >= s).Select(a => a.Idle[s]))))}   longest {Line(Enumerable.Range(0, 4).Select(s => Mid(y.Where(a => a.Season >= s).Select(a => a.Long[s]))))}   {Line(Enumerable.Range(0, 4).Select(s => Mid(y.Where(a => a.Season >= s).Select(a => a.Long[s]), .9)))}   sugar left in packets {Line(Enumerable.Range(0, 4).Select(s => Mid(y.Where(a => a.Heap[s] >= 0).Select(a => a.Heap[s]))), "0.0")}");
            }
        Console.WriteLine("cards laid in a year seen through, by what they did:");
        Console.WriteLine("                         all  packets  " + string.Join("  ", YearPlayed.Ways));
        foreach (var who in Player.People)
            foreach (var (name, may) in new (string, Func<YearPlayed, bool>)[] { ("clearing", y => y.Wood == 0), ("woods 2 to 5", y => y.Wood is > 0 and < 5), ("woods 6 to 9", y => y.Wood >= 5) })
            {
                var y = all.Where(b => b.Who == who).SelectMany(b => b.Years).Where(a => a.Won && may(a)).ToList();
                Console.WriteLine($"{who.Name,-11}{name,-13} {y.Average(a => a.Uses.Sum()),4:0}   {y.Average(a => a.Opened),4:0}     " + string.Join("  ", YearPlayed.Ways.Select((n, i) => y.Average(a => a.Uses[i]).ToString("0.0").PadLeft(n.Length))));
            }
    }

    static void Short()
    {
        var all = Long.Play(books, 0);
        foreach (var who in Player.People)
        {
            var b = all.Where(a => a.Who == who).ToList();
            var y = b.SelectMany(a => a.Years).ToList();
            var w = y.Where(a => a.Won).ToList();
            var m = w.Where(a => a.Wood is > 0 and < 8).ToList();
            string S4(Func<YearPlayed, double[]> f, double at, string form = "0") => Line(Enumerable.Range(0, 4).Select(s => Mid(m.Select(a => f(a)[s]), at)), form);
            Console.WriteLine($"{who.Name,-11} hours {b.Average(a => a.Minutes / 60),4:0.0} won {100.0 * w.Count / y.Count,3:0} | first year {100.0 * b.Count(a => a.Years[0].Won) / b.Count,3:0} | cards {w.Average(a => a.Uses.Sum()),3:0} packets {w.Average(a => a.Opened),3:0} ({string.Join(" ", Enumerable.Range(0, 4).Select(s => m.Average(a => a.Packs[s]).ToString("0").PadLeft(2)))}) boughs {w.Average(a => a.Uses[2]),3:0} | idle {S4(a => a.Idle, .5)} longest {S4(a => a.Long, .5)} heap {S4(a => a.Heap, .5, "0.0")} spare% {100 * y.Average(a => a.Spare / 60 / a.Minutes),3:0}");
        }
    }

    static void First()
    {
        var all = Long.Play(books * 5, 0);
        foreach (var who in Player.People)
        {
            Console.WriteLine($"{who.Name}: the first five years of the book");
            for (int i = 0; i < 5; i++)
            {
                var y = all.Where(b => b.Who == who && b.Years.Count > i).Select(b => b.Years[i]).ToList();
                Console.WriteLine($"  year {i + 1}: won {100.0 * y.Count(a => a.Won) / y.Count,3:0}  lost in {Line(Enumerable.Range(0, 4).Select(s => 100.0 * y.Count(a => !a.Won && a.Season == s) / y.Count))}  of those quietly {100.0 * y.Count(a => a.FellQuietly) / Math.Max(1, y.Count(a => !a.Won)),3:0}  minutes {Mid(y.Select(a => a.Minutes)),4:0.0}  packets {y.Average(a => a.Opened),3:0}  idle {Line(Enumerable.Range(0, 4).Select(s => Mid(y.Where(a => a.Season >= s).Select(a => a.Idle[s]))))}  boons {y.Average(a => a.Carved):0.0}  fights won {Line(Enumerable.Range(0, 4).Select(s => { var f = y.SelectMany(a => a.Fights).Where(a => a.Season == s).ToList(); return 100.0 * f.Count(a => a.Won) / Math.Max(1, f.Count); }))}");
            }
        }
    }

    static (double hours, double won, double fights, double done, double years, double speed) Worth(Style[] people = null)
    {
        var all = Long.Play(books, 0, people);
        var y = all.SelectMany(b => b.Years).ToList();
        var f = y.SelectMany(a => a.Fights).ToList();
        return (all.Average(b => b.Minutes / 60), 100.0 * y.Count(a => a.Won) / y.Count, 100.0 * f.Count(a => a.Won) / f.Count, 100.0 * all.Count(b => b.C.S.ended) / all.Count, all.Average(b => (double)b.Years.Count), -100 * f.Average(a => Math.Log(a.Won ? Math.Max(5, a.Seconds) : 120)));
    }

    static void Skill()
    {
        Console.WriteLine("the same quick hand, deciding differently         hours  years won  fights won  finished  years");
        Style S(string name, double clumsy = 0.05, double act = 1.2, double pen = 0.6, bool packet = false, bool boon = false, bool wish = false) => new() { Name = name, Act = act, Clumsy = clumsy, Pen = pen, AnyPacket = packet, AnyBoon = boon, NoWish = wish };
        foreach (var s in new[] { S("the quick player"), S("every card in the best place", 0), S("half the cards anywhere", 0.5), S("every card anywhere", 1), S("any packet that can be paid", packet: true), S("any boon that can be paid", boon: true), S("no wishes", wish: true), S("all of it by chance", 1, packet: true, boon: true), S("never the quill", pen: 0), S("always the quill", pen: 1), S("half as fast", act: 2.4), S("twice as fast", act: 0.6) })
        {
            var w = Worth(new[] { s });
            Console.WriteLine($"{s.Name,-46} {w.hours,6:0.0} {w.won,9:0} {w.fights,11:0.0} {w.done,9:0} {w.years,6:0}");
        }
    }

    static void Cards()
    {
        int few = books; books *= 4; var plain = Worth(); books = few;
        Console.WriteLine($"as it is: {plain.hours:0.0} hours, {plain.won:0.0} of 100 years won, {plain.fights:0.0} of 100 fights");
        Console.WriteLine("card               without it: years won  fights  speed     twice as many: years won  fights  speed");
        foreach (var c in Card.All)
        {
            if (only.Count > 0 && !only.Contains(c.Id)) continue;
            int weight = c.Weight;
            c.Weight = 0; var none = Worth();
            c.Weight = weight * 2; var many = Worth();
            c.Weight = weight;
            Console.WriteLine($"{c.Name,-20} {none.won - plain.won,17:+0;-0;0} {none.fights - plain.fights,8:+0.0;-0.0;0} {none.speed - plain.speed,6:+0;-0;0}       {many.won - plain.won,18:+0;-0;0} {many.fights - plain.fights,7:+0.0;-0.0;0} {many.speed - plain.speed,6:+0;-0;0}");
        }
    }

    /// <summary>Set while a study is made: a boon that nobody may carve, and one that every wood begins with.</summary>
    public static int Banned = -1, Given = -1;
    static void Boons()
    {
        int few = books; books *= 4; var plain = Worth(); books = few;
        Console.WriteLine($"as it is: {plain.hours:0.0} hours, {plain.won:0.0} of 100 years won, {plain.fights:0.0} of 100 fights");
        Console.WriteLine("boon                    price   never carved: years won  fights  speed     from the start: years won  fights  speed");
        for (int b = 0; b < Boon.All.Count; b++)
        {
            if (only.Count > 0 && !only.Contains(Boon.All[b].Id)) continue;
            Banned = b; var none = Worth(); Banned = -1;
            Given = b; var many = Worth(); Given = -1;
            Console.WriteLine($"{Boon.All[b].Name,-24} {Boon.All[b].Price,4} {none.won - plain.won,17:+0;-0;0} {none.fights - plain.fights,8:+0.0;-0.0;0} {none.speed - plain.speed,6:+0;-0;0}       {many.won - plain.won,18:+0;-0;0} {many.fights - plain.fights,7:+0.0;-0.0;0} {many.speed - plain.speed,6:+0;-0;0}");
        }
    }

    static void Wishes()
    {
        var all = Long.Play(books, 0);
        Console.WriteLine("wish          kept of a hundred: quick (who minds it), common, easy-going; in the Clearing, woods 2 to 5, 6 to 9     years won with it: quick, common, easy-going");
        double Of(IEnumerable<YearPlayed> y, Func<YearPlayed, bool> so) { var l = y.ToList(); return l.Count == 0 ? -1 : 100.0 * l.Count(so) / l.Count; }
        foreach (var w in Wish.All)
        {
            var by = Player.People.Select(who => all.Where(b => b.Who == who).SelectMany(b => b.Years).Where(x => x.Wish == w.Id).ToList()).ToList();
            var any = by.SelectMany(x => x).ToList();
            Console.WriteLine($"{w.Id,-12} {Line(by.Select(x => Of(x, y => y.Wished)))}      {Line(new[] { Of(any.Where(y => y.Wood == 0), y => y.Wished), Of(any.Where(y => y.Wood is > 0 and < 5), y => y.Wished), Of(any.Where(y => y.Wood >= 5), y => y.Wished) })}        {Line(by.Select(x => Of(x, y => y.Won)))}   of {any.Count}");
        }
    }
}
