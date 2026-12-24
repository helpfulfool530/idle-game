using System;
using System.Collections.Generic;
using System.Linq;
using LiberSeminum;

/// <summary>One boss fight: who, how long it took, how low the First Pine was brought, and how many trees were lost.</summary>
sealed class Fight { public int Page, Year, Season, TreesLost; public double Seconds, PineLow = 1, ByPen; public bool Won; public LiberSeminum.BeastKind Kind; }

sealed class YearPlayed { public double Minutes; public bool Won; public int Season, Rings, Opened, Carved, Page; public List<Fight> Fights = new(); public int[] Quiet = { -1, -1, -1, -1 }; public bool FellQuietly, Last, Wished; public int Wood, Deep; public string Wish; public double Spare, Cards; }

/// <summary>A way of playing: how long each act takes, how often a card lands in a poor place, and how much of a boss fight the quill is held on the boss.</summary>
sealed class Style { public string Name; public double Act, Clumsy, Pen; }

/// <summary>Plays whole years as a person would, with the steward's judgement and a style.</summary>
static class Player
{
    public static readonly Style Steady = new() { Name = "steady", Act = 0.9, Clumsy = 0, Pen = 0 };
    /// <summary>The people the game is balanced for: a quick one, a common one and an easy-going one.</summary>
    public static readonly Style[] People =
    {
        new() { Name = "quick", Act = 1.2, Clumsy = 0.05, Pen = 0.6 },
        new() { Name = "common", Act = 2.0, Clumsy = 0.15, Pen = 0.5 },
        new() { Name = "easy-going", Act = 3.2, Clumsy = 0.3, Pen = 0.3 },
    };

    public static YearPlayed PlayYear(Chronicle c, uint seed, Style style, bool verbose = false)
    {
        var year = new YearPlayed { Carved = c.Carved };
        var chance = new Random((int)seed);
        if (c.S.wishes.Length > 0) c.Choose(c.S.wishes[chance.Next(c.S.wishes.Length)]);
        c.Begin(seed);
        var f = c.Field;
        double act = 1, note = 0, scratch = 0;
        Fight fight = null;
        while (!f.S.over && f.S.time < 3600)
        {
            f.Tick(0.1);
            if (year.Quiet[f.S.season] < 0) year.Quiet[f.S.season] = 0;
            if (fight == null) foreach (var fx in f.Happened) if (fx.Kind == FxKind.Lost) year.Quiet[f.S.season]++;
            if (fight != null)
            {
                fight.Seconds += 0.1;
                foreach (var fx in f.Happened) if (fx.Kind == FxKind.Lost) fight.TreesLost++;
                fight.PineLow = Math.Min(fight.PineLow, Math.Max(0, f.S.plots[Field.First].hp / f.MaxHealth(Field.First)));
                if (f.S.season != fight.Season || f.S.over) { fight.Won = f.S.season != fight.Season || f.S.won; year.Fights.Add(fight); fight = null; }
            }
            else if (f.S.bossOut) fight = new Fight { Page = f.Page, Year = c.S.years + 1, Season = f.S.season, Kind = f.Closing };
            f.Happened.Clear();
            int top = Packet.All.Length - 1; while (!f.Open(top)) top--;
            if (f.S.sugar > 2 * f.Price(top)) year.Spare += 0.1;
            if (f.S.over) { year.FellQuietly = !f.S.won && (year.Fights.Count == 0 || year.Fights[^1].Won || year.Fights[^1].Season != f.S.season); break; }
            if (fight != null && (scratch -= 0.1) <= 0)
            {
                scratch = 0.3;
                var boss = f.S.beasts.FirstOrDefault(b => b.Kind.Boss);
                if (boss != null && chance.NextDouble() < style.Pen)
                {
                    double before = boss.hp, most = boss.max;
                    f.Scratch(boss.x, boss.y);
                    fight.ByPen += (before - boss.hp) / most;
                }
            }
            if ((act -= 0.1) <= 0)
            {
                act = style.Act;
                if (f.S.hand.Count > 0)
                {
                    year.Cards++;
                    if (chance.NextDouble() < style.Clumsy) Fumble(f, chance);
                    else Steward.PlayOne(f);
                }
                else if (f.S.waiting.Count > 0) f.Unseal();
                else if (Steward.Packet(f) is var p && p >= 0) f.Buy(p);
            }
            if (verbose && (note -= 0.1) <= 0)
            {
                note = 30;
                Console.WriteLine($"  y{c.S.years + 1} ch{f.S.chapter} {f.S.time / 60,4:0.0}m {Field.SeasonNames[f.S.season]}{(f.S.bossOut ? "*" : " ")} sugar {f.S.sugar,6:0} +{f.SugarABreath,4} packs {f.S.opened,3} trees {f.S.plots.Count(q => !q.Empty),2} anc {f.S.plots.Count(q => !q.Empty && q.stage == 3),2} rings {f.S.plots.Sum(q => q.rings),2} beasts {f.S.beasts.Count,2} first {f.S.plots[Field.First].hp,4:0} felled {f.S.felled}");
            }
        }
        // The quill may have struck the last blow.
        if (fight != null) { fight.Won = f.S.won; year.Fights.Add(fight); }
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
        year.Wood = f.S.wood; year.Deep = f.S.deep; year.Last = f.S.last; year.Wished = f.S.wishKept; year.Wish = f.S.wish;
        year.Minutes = f.S.time / 60; year.Page = f.Page; year.Won = t.Won; year.Season = f.S.season; year.Rings = t.Rings; year.Opened = f.S.opened;
        return year;
    }

    /// <summary>Lets the first card go in any place that will take it without felling a tree.</summary>
    static void Fumble(Field f, Random chance)
    {
        var may = Enumerable.Range(0, Field.Plots).Where(p => f.Would(f.S.hand[0], p) is Field.Use.Plant or Field.Use.Grow or Field.Use.Lay or Field.Use.Cast).ToList();
        if (may.Count == 0 || !f.Play(0, may[chance.Next(may.Count)])) Steward.PlayOne(f);
    }
}
