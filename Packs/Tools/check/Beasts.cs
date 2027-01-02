using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using LiberSeminum;

/// <summary>How every great beast fares against whole books of players, and what life makes them alike. check beasts [books] [rounds] [write]</summary>
static class Beasts
{
    // What the fights of the first four beasts came to, over all woods but the first.
    static double Seconds(BeastKind b) => b.From == 1 ? 32 : 50;
    static double Won(BeastKind b) => b.From == 1 ? 0.95 : 0.87;

    static bool AtHome(YearPlayed y, Fight f) => f.Kind.Wood != null && Wood.All[y.Wood].Id == f.Kind.Wood && f.Season == f.Kind.From;

    public static int Run(string[] args)
    {
        int books = args.Length > 1 ? int.Parse(args[1]) : 30, rounds = args.Length > 2 && int.TryParse(args[2], out int r) ? r : 0;
        var own = BeastKind.All.Where(b => b.Wood != null).ToList();
        var sums = own.ToDictionary(b => b, b => 0.0);
        for (int round = 1; round <= rounds; round++)
        {
            var fights = Fights(books, round * 1000).Where(a => AtHome(a.y, a.f)).ToLookup(a => a.f.Kind, a => a.f);
            double strength = round <= rounds / 2 ? 0.8 : 0.4, off = 0;
            foreach (var b in own)
            {
                var f = fights[b].ToList();
                if (f.Count < 20) continue;
                double won = (double)f.Count(a => a.Won) / f.Count, mid = Mid(f.Select(a => a.Won ? a.Seconds : 120));
                b.Life *= Math.Clamp(Math.Exp(strength * 2.5 * (won - Won(b))) * Math.Pow(Seconds(b) / mid, strength * 0.3), 0.6, 1.6);
                off += Math.Abs(won - Won(b));
                if (round > rounds / 2) sums[b] += Math.Log(b.Life);
            }
            Console.WriteLine($"round {round,2}: off by {100 * off / own.Count:0.0} fights of a hundred");
        }
        if (rounds > 1) foreach (var b in own) b.Life = Math.Round(Math.Exp(sums[b] / (rounds - rounds / 2)) / 5) * 5;
        if (args.Contains("write")) Write(own);
        Report(Fights(books, 0));
        return 0;
    }

    static List<(YearPlayed y, Fight f)> Fights(int books, int salt) => Long.Play(books, salt).SelectMany(b => b.Years).SelectMany(y => y.Fights.Select(f => (y, f))).ToList();

    static void Report(List<(YearPlayed y, Fight f)> all)
    {
        Console.WriteLine("great beast               life   at home: n  won%  seconds 10/50/90  trees lost  pine lowest  longest stop 50/90/all     elsewhere: n  won%");
        foreach (var b in BeastKind.All.Where(b => b.Boss))
        {
            var home = all.Where(a => a.f.Kind == b && (b.Wood == null || AtHome(a.y, a.f))).Select(a => a.f).ToList();
            var away = all.Where(a => a.f.Kind == b && b.Wood != null && !AtHome(a.y, a.f)).Select(a => a.f).ToList();
            if (home.Count == 0) { Console.WriteLine($"{b.Name,-24} never came"); continue; }
            var s = home.Where(f => f.Won).Select(f => f.Seconds).ToList();
            Console.WriteLine($"{b.Name,-24} {b.Life,5:0}      {home.Count,5}  {100.0 * home.Count(f => f.Won) / home.Count,4:0}    {Mid(s, .1),4:0} {Mid(s),4:0} {Mid(s, .9),4:0}    {home.Average(f => f.TreesLost),6:0.0}       {Mid(home.Select(f => f.PineLow)),6:0.00}       {Mid(home.Select(f => f.Longest)),4:0.0} {Mid(home.Select(f => f.Longest), .9),4:0.0} {home.Max(f => f.Longest),4:0.0}         "
                + (away.Count == 0 ? "" : $"{away.Count,5}  {100.0 * away.Count(f => f.Won) / away.Count,4:0}"));
        }
    }

    /// <summary>What must hold: no beast of a wood is a wall there, and none falls at once.</summary>
    public static IEnumerable<(string what, bool so)> Fair(int books)
    {
        var all = Fights(books, 700);
        foreach (var b in BeastKind.All.Where(b => b.Wood != null))
        {
            var f = all.Where(a => a.f.Kind == b).Select(a => a.f).ToList();
            double won = 100.0 * f.Count(a => a.Won) / Math.Max(1, f.Count), mid = Mid(f.Where(a => a.Won).Select(a => a.Seconds));
            yield return ($"{b.Name}: 70 of 100 fights or more are won (it is {won:0}), the middle one in 15 to 80 seconds (it is {mid:0})", f.Count > 0 && won >= 70 && mid >= 15 && mid <= 80);
        }
    }

    /// <summary>Puts the life found into the game itself.</summary>
    static void Write(List<BeastKind> own)
    {
        const string file = "Assets/Scripts/Core/Beast.cs";
        string text = System.IO.File.ReadAllText(file);
        foreach (var b in own) text = Regex.Replace(text, "(\"" + b.Id + "\", \"[^\"]+\", )[0-9.]+", m => m.Groups[1].Value + b.Life.ToString(CultureInfo.InvariantCulture));
        System.IO.File.WriteAllText(file, text);
        Console.WriteLine("written into " + file);
    }

    static double Mid(IEnumerable<double> v, double at = 0.5) { var o = v.OrderBy(a => a).ToList(); return o.Count == 0 ? 0 : o[(int)((o.Count - 1) * at)]; }
}
