using System;
using System.Collections.Generic;
using System.Linq;
using LiberSeminum;

/// <summary>
/// Plays whole games with the steward and reports how long they take, and checks the rules.
///     dotnet run -c Release --project Packs/Tools/check [games] [-v]
///     dotnet run -c Release --project Packs/Tools/check bosses [games]    how every boss fight goes
///     dotnet run -c Release --project Packs/Tools/check tune [games] [rounds]    finds boss numbers for the fights we want
///     dotnet run -c Release --project Packs/Tools/check cards [games] [birch oak ...]    what each card is worth
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] is "bosses" or "tune" or "cards") return Bosses.Run(args);
        int games = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 40;
        bool verbose = args.Contains("-v");
        var byYear = new List<List<YearPlayed>>();
        var totals = new List<(double min, int years)>();
        for (int g = 0; g < games; g++)
        {
            var c = new Chronicle();
            double minutes = 0;
            int years = 0;
            while (!c.IsOldGrowth && years < 40)
            {
                var y = Player.PlayYear(c, (uint)(g * 7919 + years * 104729 + 1), Player.Steady, verbose && g == 0);
                minutes += y.Minutes;
                while (byYear.Count <= years) byYear.Add(new());
                byYear[years].Add(y);
                years++;
            }
            totals.Add((minutes, years));
            if (verbose) Console.WriteLine($"game {g}: {minutes:0} min, {years} years, chapter {c.S.chapter}, old {string.Join(" ", c.S.old.Select(o => Card.All[o.card].Id))}");
        }
        Console.WriteLine("year  n   minutes(min/med/max)  won%  ended in (sp/su/au/wi)  rings  packets  boons before");
        for (int i = 0; i < byYear.Count; i++)
        {
            var y = byYear[i];
            var m = y.Select(a => a.Minutes).OrderBy(a => a).ToList();
            Console.WriteLine($"{i + 1,3} {y.Count,4}   {m[0],5:0.0} {m[m.Count / 2],5:0.0} {m[^1],5:0.0}   {100 * y.Count(a => a.Won) / y.Count,3}   {string.Join("/", Enumerable.Range(0, 4).Select(s => y.Count(a => !a.Won && a.Season == s)))}   {y.Average(a => a.Rings),5:0}  {y.Average(a => a.Opened),5:0}  {y.Average(a => a.Carved),5:0.0}");
        }
        var t = totals.Select(a => a.min).OrderBy(a => a).ToList();
        Console.WriteLine($"old growth after {t[0]:0} to {t[^1]:0} minutes, middle {t[t.Count / 2]:0}; years {totals.Min(a => a.years)} to {totals.Max(a => a.years)}, middle {totals.Select(a => a.years).OrderBy(a => a).ElementAt(totals.Count / 2)}");
        double first = byYear[0].Select(a => a.Minutes).OrderBy(a => a).ElementAt(games / 2), whole = t[t.Count / 2];
        Must("a first year lasts 5 to 13 minutes", first >= 5 && first <= 13);
        Must("the whole book takes 40 to 100 minutes", whole >= 40 && whole <= 100);
        Must("a first year is not lost for everyone", byYear[0].Count(a => a.Won) >= games / 10);
        foreach (var (what, so) in Bosses.Fair(30)) Must(what, so);
        Rules();
        return failed;
    }

    static int failed;
    static void Must(string what, bool so)
    {
        if (so) return;
        failed = 1;
        Console.WriteLine("NOT SO: " + what);
    }

    /// <summary>The rules a player is told, checked one by one on an empty page.</summary>
    static void Rules()
    {
        int birch = Card.Find("birch"), hazel = Card.Find("hazel"), pine = Card.Find("pine"), alder = Card.Find("alder"), tit = Card.Find("tit"), day = Card.Find("longday");
        Field Fresh() { var c = new Chronicle(); c.Begin(5); c.S.year.hand.Clear(); return c.Field; }
        void Set(Field f, int p, int card, int stage) => f.S.plots[p] = new Plot { card = card, stage = stage, hp = 50 };
        void Hold(Field f, int card, bool gilt = false) { f.S.hand.Clear(); f.S.hand.Add(new Held { card = card, gilt = gilt }); }

        var f = Fresh();
        Hold(f, birch); Must("a tree is planted on open ground", f.Play(0, 0) && f.S.plots[0].card == birch && f.S.plots[0].stage == 0);
        Hold(f, birch); Must("a second of its kind grows it", f.Play(0, 0) && f.S.plots[0].stage == 1);
        Hold(f, tit); Must("a helper needs a tree", !f.Play(0, 1) && f.Play(0, 0) && f.S.plots[0].helper == tit);
        Hold(f, birch); Must("the First Pine cannot be felled", !f.Play(0, Field.First));
        double had = f.S.sugar; Hold(f, day); Must("the Long Day gives five breaths of sugar", f.Play(0, 3) && Math.Abs(f.S.sugar - had - Field.LongDayBreaths * f.SugarABreath) < 0.01);

        f = Fresh(); Set(f, 0, birch, 0); int alone = f.Leaves(0); Set(f, 1, pine, 2);
        Must("a tall neighbour halves the leaves of a birch", f.Leaves(0) == Math.Max(1, alone / 2));
        f = Fresh(); Set(f, 0, hazel, 0); alone = f.Leaves(0); Set(f, 1, pine, 2);
        Must("shade helps a hazel", f.Leaves(0) > alone);
        f = Fresh(); Set(f, 0, birch, 2); alone = f.Leaves(0); Set(f, 1, hazel, 1);
        Must("a grown tree has one more leaf for a different kind beside it", f.Leaves(0) == alone + 1);
        f = Fresh(); Set(f, 0, birch, 1); alone = f.Leaves(0); Set(f, 1, alder, 1);
        Must("an alder feeds the tree beside it", f.Leaves(0) == alone + Card.All[alder].Feeds[1]);
        f = Fresh(); Set(f, 0, hazel, 2); alone = f.Power(0); Set(f, 1, birch, 2);
        Must("a birch lends strength to a hazel beside it", f.Power(0) > alone);
        f = Fresh(); Set(f, 0, birch, 2); Set(f, 1, birch, 2);
        Must("a tree that does not fight borrows no strength", f.Power(0) == 0);
        f = Fresh(); Set(f, 0, birch, 1); Set(f, 1, birch, 1);
        Must("one neighbour is no shelter", !f.Sheltered(0));
        Set(f, 7, birch, 1); Must("two neighbours are", f.Sheltered(0));
        f.S.season = 3; Must("a birch makes no sugar in winter, and the pine does", f.Sugar(0) == 0 && f.Sugar(Field.First) > 0);

        string roles = string.Join(" ", Card.All.Where(c => c.IsTree).Select(c => c.Id + ":" + c.Role));
        Must("the trees have the roles their badges show: " + roles, roles == "pine:Attack birch:Sugar hazel:Attack alder:Support willow:Defense oak:Attack yew:Defense rowan:Attack beech:Sugar");

        // A guess shown to the player must be what then happens.
        f = Fresh(); Set(f, 9, birch, 2); Set(f, 11, hazel, 2); Hold(f, alder); int before = f.SugarABreath, gain = f.Gain(f.S.hand[0], 2);
        f.Play(0, 2); Must("the sugar foretold is the sugar given", f.SugarABreath == before + gain);

        var c = new Chronicle(); c.Begin(5); f = c.Field;
        foreach (int p in new[] { 0, 1, 2 }) Set(f, p, birch, 3);
        f.S.over = f.S.won = true;
        c.End(new[] { 0, 1, 2 }, () => "Old"); Must("a whole year keeps two trees", c.S.old.Count == 2 && c.S.chapter == 2);
        c.Begin(6); Must("old trees are there, full grown, the year after", c.S.year.plots[0].old && c.S.year.plots[0].stage == 3 && c.S.year.plots[2].Empty);
        Set(c.Field, 5, birch, 3); Must("no third of a kind may stay", c.MayStay().Count == 0);
    }
}
