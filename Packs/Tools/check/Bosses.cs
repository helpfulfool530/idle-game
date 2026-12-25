using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiberSeminum;

/// <summary>Measures every boss fight over many games.</summary>
static class Bosses
{
    static readonly string[] Names = { "Great Snail", "Fire Drake", "Hare King", "Frost Wyrm" };

    public static int Run(string[] args)
    {
        int games = args.Length > 1 ? int.Parse(args[1]) : 300;
        if (args[0] == "cards") { Cards(games, args.Skip(2).ToArray()); return 0; }
        if (args[0] == "tune")
        {
            Tune(games, args.Length > 2 ? int.Parse(args[2]) : 20);
            if (args.Contains("write")) Write();
        }
        if (args[0] == "tune") return Long.Run(new[] { "long", "60" });
        for (int s = 0; s < 4; s++) if (Environment.GetEnvironmentVariable("FIRST")?.Split(',') is { Length: 4 } v) Field.FirstOfAll[s] = double.Parse(v[s], System.Globalization.CultureInfo.InvariantCulture);
        Report(Play(games, 0), args.Contains("-v"));
        return 0;
    }

    /// <summary>What must hold after any change to the rules: no great beast falls at once, and none is a wall.</summary>
    public static IEnumerable<(string what, bool so)> Fair(int games)
    {
        var fights = Play(games, 0).SelectMany(a => a.years).SelectMany(y => y.Fights).ToList();
        for (int page = 0; page < Pages; page++)
            for (int s = 0; s < 4; s++)
            {
                var f = fights.Where(a => a.Page == page && a.Season == s).ToList();
                if (f.Count < 20) continue;
                double mid = Mid(f.Select(a => a.Seconds)), won = 100.0 * f.Count(a => a.Won) / f.Count;
                int least = page == 1 ? 10 : 15;   // kinder to those who lost their first year
                yield return ($"{Names[s]}, page {page}: the middle fight lasts {least} to 60 seconds (it is {mid:0})", mid >= least && mid <= 60);
                yield return ($"{Names[s]}, page {page}: 60 of 100 fights or more are won (it is {won:0})", won >= 60);
            }
    }

    /// <summary>What each card is worth: whole games without it, and with three times as many of it.</summary>
    static void Cards(int games, string[] only)
    {
        (double won, double minutes, double fights) Worth()
        {
            var all = Play(games, 0);
            var years = all.SelectMany(a => a.years.Take(4)).ToList();   // the same years in every game, however long it lasts
            var fights = years.SelectMany(y => y.Fights).ToList();
            return (100.0 * years.Count(y => y.Won) / years.Count, all.Average(a => a.years.Sum(y => y.Minutes)), 100.0 * fights.Count(f => f.Won) / fights.Count);
        }
        var plain = Worth();
        Console.WriteLine($"as it is: {plain.won:0} of 100 years won, {plain.minutes:0} minutes to the end, {plain.fights:0.0} of 100 fights won");
        Console.WriteLine("card            without it: years  minutes  fights     three times as many: years  minutes  fights");
        foreach (var c in Card.All.Where(c => only.Length == 0 || only.Contains(c.Id)))
        {
            int weight = c.Weight;
            c.Weight = 0; var none = Worth();
            c.Weight = weight * 3; var many = Worth();
            c.Weight = weight;
            Console.WriteLine($"{c.Name,-16}          {none.won - plain.won,8:+0;-0;0} {none.minutes - plain.minutes,8:+0;-0;0} {none.fights - plain.fights,7:+0.0;-0.0;0}                    {many.won - plain.won,8:+0;-0;0} {many.minutes - plain.minutes,8:+0;-0;0} {many.fights - plain.fights,7:+0.0;-0.0;0}");
        }
    }

    // ---------- finding the numbers ----------

    /// <summary>The fights we want, for all three kinds of player together: how many seconds, and how many of a hundred are won.</summary>
    static int Pages => Field.LifeTimes.GetLength(0);
    static double Seconds(int page, int s) => (page == 1 ? new double[] { 21, 24, 28, 33 } : new double[] { 26, 29, 34, 40 })[s];
    // Page 1 is met only by those who lost their first year in a wood, so it is kinder.
    static readonly double[,] Won = { { .97, .93, .88, .80 }, { .98, .95, .92, .86 }, { .97, .93, .88, .80 }, { .97, .93, .88, .80 }, { .97, .93, .88, .80 }, { .97, .93, .88, .80 } };
    /// <summary>Trees eaten in the quiet part of each season, before the great beast comes.</summary>
    static readonly double[] Eaten = { 0.7, 1.2, 1.8, 2.5 };

    static void Tune(int games, int rounds)
    {
        double[,] life = Field.BossLife, bite = Field.BossBite, waves = Field.LifeTimes;
        var sums = new double[3, Pages, 4];
        int kept = 0;
        for (int round = 1; round <= rounds; round++)
        {
            var years = Long.Play(games, round * 1000).SelectMany(a => a.Years).ToList();
            double strength = round <= rounds / 2 ? 0.6 : 0.3, off = 0;
            for (int ch = 0; ch < Pages; ch++)
                for (int s = 0; s < 4; s++)
                {
                    var f = years.SelectMany(y => y.Fights).Where(a => a.Season == s && a.Page == ch).ToList();
                    var quiet = years.Where(y => y.Quiet[s] >= 0 && y.Page == ch).ToList();
                    if (quiet.Count >= 20)
                    {
                        // Too many trees lost, or whole years, before the great beast even comes: weaker crowds.
                        double eaten = quiet.Average(y => (double)y.Quiet[s]) + 30.0 * quiet.Count(y => y.FellQuietly && y.Season == s) / quiet.Count;
                        // Never so weak that they fall at a touch: that is no crowd, and it helps nobody through the year.
                        waves[ch, s] = Math.Max(0.6, waves[ch, s] * Math.Pow((Eaten[s] + 1) / (eaten + 1), strength * 0.5));
                    }
                    if (f.Count < 20) continue;
                    // A lost fight counts as a long one, for the player was not getting through.
                    double mid = Mid(f.Select(a => a.Won ? a.Seconds : 120)), won = (double)f.Count(a => a.Won) / f.Count;
                    life[ch, s] *= Math.Clamp(Math.Pow(Seconds(ch, s) / mid, strength * 0.5) * Math.Exp(strength * 2 * (won - Won[ch, s])), 0.6, 1.7);
                    bite[ch, s] *= Math.Clamp(Math.Exp(strength * 2.5 * (won - Won[ch, s])), 0.6, 1.6);
                    // A bite that fells the First Pine at once is no fight either.
                    bite[ch, s] = Math.Clamp(bite[ch, s], 0.5, 6);
                    off += Math.Abs(Math.Log(mid / Seconds(ch, s))) + 2 * Math.Abs(won - Won[ch, s]);
                }
            Deepen(years, strength, ref off);
            // A later year is never easier than the one before, but for page 1: nobody who lost their first year should meet a harder one.
            for (int s = 0; s < 4; s++) { waves[1, s] = Math.Min(waves[1, s], waves[0, s]); life[1, s] = Math.Min(life[1, s], life[0, s]); }
            for (int ch = 2; ch < Pages; ch++) for (int s = 0; s < 4; s++) { int was = ch == 2 ? 0 : ch - 1; waves[ch, s] = Math.Max(waves[ch, s], waves[was, s]); life[ch, s] = Math.Max(life[ch, s], life[was, s]); }
            if (round > rounds * 2 / 3)
            {
                kept++;
                for (int d = 0; d < 9; d++) { deepSums[0, d] += Math.Log(Field.DeepLife[d]); deepSums[1, d] += Math.Log(Field.DeepBoss[d]); deepSums[2, d] += Math.Log(Field.DeepBite[d]); }
                for (int ch = 0; ch < Pages; ch++) for (int s = 0; s < 4; s++) { sums[0, ch, s] += Math.Log(waves[ch, s]); sums[1, ch, s] += Math.Log(life[ch, s]); sums[2, ch, s] += Math.Log(bite[ch, s]); }
            }
            Console.WriteLine($"round {round,2}: off by {off:0.00}");
        }
        // The middle of the last rounds, in numbers a person can read.
        var tables = new[] { waves, life, bite };
        for (int t = 0; t < 3; t++)
        {
            for (int ch = 0; ch < Pages; ch++) for (int s = 0; s < 4; s++) tables[t][ch, s] = Plain(Math.Exp(sums[t, ch, s] / kept));
            Console.WriteLine(new[] { "LifeTimes", "BossLife", "BossBite" }[t]);
            var deep = new[] { Field.DeepLife, Field.DeepBoss, Field.DeepBite }[t];
            for (int d = 0; d < 9; d++) deep[d] = Plain(Math.Exp(deepSums[t, d] / kept));
            Console.WriteLine("for each wood already grown: " + string.Join(", ", deep));
            for (int ch = 0; ch < Pages; ch++) Console.WriteLine("            { " + string.Join(", ", Enumerable.Range(0, 4).Select(s => tables[t][ch, s].ToString())) + " },");
        }
    }

    static readonly double[,] deepSums = new double[3, 9];

    /// <summary>The same for each wood already grown, over all its seasons together.</summary>
    static void Deepen(List<YearPlayed> years, double strength, ref double off)
    {
        for (int d = 0; d < 9; d++)
        {
            var y = years.Where(a => a.Deep == d).ToList();
            var f = y.SelectMany(a => a.Fights).ToList();
            if (f.Count < 40) continue;
            double time = 0, won = 0, eaten = 0, meant = 0;
            for (int s = 0; s < 4; s++)
            {
                var x = f.Where(a => a.Season == s).ToList();
                if (x.Count < 10) continue;
                time += Math.Log(Mid(x.Select(a => a.Won ? a.Seconds : 120)) / Seconds(2, s)) / 4;
                won += ((double)x.Count(a => a.Won) / x.Count - Won[2, s] + (d == 0 ? 0.03 : 0)) / 4;
                var quiet = y.Where(a => a.Quiet[s] >= 0).ToList();
                eaten += quiet.Average(a => (double)a.Quiet[s]) + 30.0 * quiet.Count(a => a.FellQuietly && a.Season == s) / quiet.Count;
                meant += Eaten[s];
            }
            Field.DeepLife[d] *= Math.Pow((meant + 4) / (eaten + 4), strength * 0.7);
            Field.DeepBoss[d] *= Math.Clamp(Math.Exp(-strength * 0.5 * time + strength * 3 * won), 0.7, 1.5);
            Field.DeepBite[d] = Math.Clamp(Field.DeepBite[d] * Math.Clamp(Math.Exp(strength * 3 * won), 0.7, 1.5), 0.3, 6);
            off += Math.Abs(time) + 2 * Math.Abs(won);
        }
        foreach (var t in new[] { Field.DeepLife, Field.DeepBoss, Field.DeepBite }) for (int d = 1; d < 9; d++) t[d] = Math.Max(t[d], t[d - 1]);
    }

    /// <summary>Puts the numbers found into the game itself, so that nobody has to copy them.</summary>
    static void Write()
    {
        const string file = "Assets/Scripts/Core/Field.cs";
        string text = System.IO.File.ReadAllText(file);
        foreach (var (name, table) in new[] { ("LifeTimes", Field.LifeTimes), ("BossLife", Field.BossLife), ("BossBite", Field.BossBite) })
        {
            int from = text.IndexOf("double[,] " + name + " ="), to = text.IndexOf("};\n", from);
            var rows = Enumerable.Range(0, Pages).Select(ch => "            { " + string.Join(", ", Enumerable.Range(0, 4).Select(s => table[ch, s].ToString(System.Globalization.CultureInfo.InvariantCulture))) + " },\n");
            text = text[..from] + "double[,] " + name + " =\n        {\n" + string.Concat(rows) + "        " + text[to..];
        }
        foreach (var (name, table) in new[] { ("DeepLife", Field.DeepLife), ("DeepBoss", Field.DeepBoss), ("DeepBite", Field.DeepBite) })
        {
            int from = text.IndexOf("double[] " + name + " ="), to = text.IndexOf("};", from);
            text = text[..from] + "double[] " + name + " = { " + string.Join(", ", table.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture))) + " " + text[to..];
        }
        System.IO.File.WriteAllText(file, text);
        Console.WriteLine("written into " + file);
    }

    /// <summary>Two figures are enough.</summary>
    static double Plain(double v) { double step = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); return Math.Round(Math.Round(v / step) * step, 2); }

    static List<(Style who, List<YearPlayed> years, bool done)> Play(int games, int salt)
    {
        var all = new (Style, List<YearPlayed>, bool)[games * Player.People.Length];
        Parallel.For(0, all.Length, i =>
        {
            var who = Player.People[i % Player.People.Length];
            int g = i / Player.People.Length;
            var c = new Chronicle();
            var years = new List<YearPlayed>();
            while (c.S.grown.Count == 0 && years.Count < 16) years.Add(Player.PlayYear(c, (uint)((g + salt) * 7919 + years.Count * 104729 + 1), who));
            all[i] = (who, years, c.S.grown.Count > 0);
        });
        return all.ToList();
    }

    static double Mid(IEnumerable<double> v, double at = 0.5) { var o = v.OrderBy(a => a).ToList(); return o.Count == 0 ? 0 : o[(int)((o.Count - 1) * at)]; }

    static void Report(List<(Style who, List<YearPlayed> years, bool done)> all, bool full)
    {
        Console.WriteLine("page boss          who          n  won%  seconds 10/50/90  pine lowest  trees lost  by quill%");
        var fights = all.SelectMany(a => a.years.SelectMany(y => y.Fights).Select(f => (a.who, f))).ToList();
        for (int ch = 0; ch < Pages; ch++)
            for (int s = 0; s < 4; s++)
                foreach (var who in full ? Player.People : new Style[] { null })
                {
                    var f = fights.Where(a => (who == null || a.who == who) && a.f.Season == s && a.f.Page == ch).Select(a => a.f).ToList();
                    if (f.Count < 5) continue;
                    var w = f.Where(a => a.Won).Select(a => a.Seconds).ToList();
                    Console.WriteLine($"{ch,3}  {Names[s],-12} {who?.Name ?? "everyone",-11} {f.Count,4}  {100.0 * w.Count / f.Count,4:0}   {Mid(w, .1),4:0} {Mid(w),4:0} {Mid(w, .9),4:0}      {Mid(f.Select(a => a.PineLow)),5:0.00}       {f.Average(a => a.TreesLost),5:0.0}       {100 * f.Average(a => a.ByPen),4:0}");
                }
        Console.WriteLine("page   lost before the boss came, of a hundred (sp/su/au/wi)    trees lost before it    years won%  minutes  packets  cards a minute  sugar to spare%");
        for (int ch = 0; ch < Pages; ch++)
        {
            var y = all.SelectMany(a => a.years).Where(a => a.Page == ch).ToList();
            if (y.Count < 5) continue;
            string By(Func<int, double> f) => string.Join(" ", Enumerable.Range(0, 4).Select(s => f(s).ToString("0.0").PadLeft(5)));
            Console.WriteLine($"{ch,3}    {By(s => 100.0 * y.Count(a => a.FellQuietly && a.Season == s) / Math.Max(1, y.Count(a => a.Quiet[s] >= 0)))}    {By(s => y.Where(a => a.Quiet[s] >= 0).Select(a => (double)a.Quiet[s]).DefaultIfEmpty().Average())}    {100.0 * y.Count(a => a.Won) / y.Count,5:0}   {Mid(y.Select(a => a.Minutes)),5:0.0}    {y.Average(a => a.Opened),5:0}       {y.Average(a => a.Cards / a.Minutes),5:0.0}        {100 * y.Average(a => a.Spare / 60 / a.Minutes),5:0}");
        }
        foreach (var who in Player.People)
        {
            var g = all.Where(a => a.who == who).ToList();
            Console.WriteLine($"{who.Name,-11} old growth in {100 * g.Count(a => a.done) / g.Count}% of games, after {Mid(g.Where(a => a.done).Select(a => a.years.Sum(y => y.Minutes))):0} minutes and {Mid(g.Where(a => a.done).Select(a => (double)a.years.Count)):0} years; years won: "
                + string.Join(" ", Enumerable.Range(0, 8).Select(i => g.Where(a => a.years.Count > i).Select(a => a.years[i].Won ? 1.0 : 0).DefaultIfEmpty().Average().ToString("0.00"))));
        }
    }
}
