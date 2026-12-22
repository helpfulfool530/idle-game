using System;
using System.Collections.Generic;
using System.Linq;
using LiberSeminum;

/// <summary>Plays whole games with the steward and reports how long they take. dotnet run --project Packs/Tools/check [games] [-v]</summary>
static class Program
{
    static int Main(string[] args)
    {
        int games = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 40;
        bool verbose = args.Contains("-v");
        var byYear = new List<List<(double min, bool won, int season, int rings, int opened, int carved)>>();
        var totals = new List<(double min, int years)>();
        for (int g = 0; g < games; g++)
        {
            var c = new Chronicle();
            double minutes = 0;
            int years = 0;
            while (!c.IsOldGrowth && years < 40)
            {
                var y = PlayYear(c, (uint)(g * 7919 + years * 104729 + 1), verbose && g == 0);
                minutes += y.min;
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
            var m = y.Select(a => a.min).OrderBy(a => a).ToList();
            Console.WriteLine($"{i + 1,3} {y.Count,4}   {m[0],5:0.0} {m[m.Count / 2],5:0.0} {m[^1],5:0.0}   {100 * y.Count(a => a.won) / y.Count,3}   {string.Join("/", Enumerable.Range(0, 4).Select(s => y.Count(a => !a.won && a.season == s)))}   {y.Average(a => a.rings),5:0}  {y.Average(a => a.opened),5:0}  {y.Average(a => a.carved),5:0.0}");
        }
        var t = totals.Select(a => a.min).OrderBy(a => a).ToList();
        Console.WriteLine($"old growth after {t[0]:0} to {t[^1]:0} minutes, middle {t[t.Count / 2]:0}; years {totals.Min(a => a.years)} to {totals.Max(a => a.years)}, middle {totals.Select(a => a.years).OrderBy(a => a).ElementAt(totals.Count / 2)}");
        double first = byYear[0].Select(a => a.min).OrderBy(a => a).ElementAt(games / 2), whole = t[t.Count / 2];
        Must("a first year lasts 5 to 13 minutes", first >= 5 && first <= 13);
        Must("the whole book takes 40 to 100 minutes", whole >= 40 && whole <= 100);
        Must("a first year is seldom seen through", byYear[0].Count(a => a.won) <= games / 5);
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
        Must("an alder feeds the tree beside it", f.Leaves(0) == alone + 1);
        f = Fresh(); Set(f, 0, birch, 1); Set(f, 1, birch, 1);
        Must("one neighbour is no shelter", !f.Sheltered(0));
        Set(f, 7, birch, 1); Must("two neighbours are", f.Sheltered(0));
        f.S.season = 3; Must("a birch makes no sugar in winter, and the pine does", f.Sugar(0) == 0 && f.Sugar(Field.First) > 0);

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

    static (double min, bool won, int season, int rings, int opened, int carved) PlayYear(Chronicle c, uint seed, bool verbose)
    {
        int carved = c.Carved;
        c.Begin(seed);
        var f = c.Field;
        double act = 1, note = 0;
        while (!f.S.over && f.S.time < 3600)
        {
            f.Tick(0.1);
            f.Happened.Clear();
            if ((act -= 0.1) <= 0)
            {
                // A person does about one thing a second.
                act = 0.9;
                if (f.S.hand.Count > 0) Steward.PlayOne(f);
                else if (f.S.waiting.Count > 0) f.Unseal();
                else for (int p = Packet.All.Length - 1; p >= 0; p--)
                    {
                        // The best packet it can have; it saves up for a better one if that is near.
                        if (!f.Open(p)) continue;
                        if (f.S.sugar >= f.Price(p)) { f.Buy(p); break; }
                        if (f.Price(p) < f.S.sugar + f.SugarABreath * 6) break;
                    }
            }
            if (verbose && (note -= 0.1) <= 0)
            {
                note = 30;
                Console.WriteLine($"  y{c.S.years + 1} ch{f.S.chapter} {f.S.time / 60,4:0.0}m {Field.SeasonNames[f.S.season]}{(f.S.bossOut ? "*" : " ")} sugar {f.S.sugar,6:0} +{f.SugarABreath,4} packs {f.S.opened,3} trees {f.S.plots.Count(q => !q.Empty),2} anc {f.S.plots.Count(q => !q.Empty && q.stage == 3),2} rings {f.S.plots.Sum(q => q.rings),2} beasts {f.S.beasts.Count,2} first {f.S.plots[Field.First].hp,4:0} felled {f.S.felled}");
            }
        }
        // Leave standing a kind the forest lacks, if there is one.
        var have = c.S.old.Select(o => o.card).ToHashSet();
        var stay = c.MayStay().OrderBy(p => have.Contains(f.S.plots[p].card) ? 1 : 0).ThenByDescending(p => Card.All[f.S.plots[p].card].Leaves[3]).ToList();
        var pick = new List<int>();
        foreach (int p in stay) if (pick.All(q => f.S.plots[q].card != f.S.plots[p].card)) pick.Add(p);
        var t = c.End(pick, () => "Old");
        for (bool more = true; more;)
        {
            more = false;
            foreach (int i in Enumerable.Range(0, Boon.All.Count).OrderBy(i => Boon.All[i].Price)) if (c.Carve(i)) { more = true; break; }
        }
        if (verbose) Console.WriteLine($"-- year {c.S.years}: {(t.Won ? "won" : "lost in " + Field.SeasonNames[f.S.season])} at {f.S.time / 60:0.0} min, {t.Rings} rings, old trees {c.S.old.Count}");
        return (f.S.time / 60, t.Won, f.S.season, t.Rings, f.S.opened, carved);
    }
}
