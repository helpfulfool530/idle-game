using System;
using System.Collections.Generic;
using System.Linq;
using LiberSeminum;

/// <summary>One boss fight: who, how long it took, how low the First Pine was brought, and how many trees were lost.</summary>
/// <summary>A fight with a great beast. Stop: seconds at the tree it bites now; Longest: the most at one tree, but for the First Pine.</summary>
sealed class Fight { public int Page, Year, Season, TreesLost; public double Seconds, PineLow = 1, ByPen, Stop, Longest; public bool Won; public LiberSeminum.BeastKind Kind; }

sealed class YearPlayed { public double Minutes; public bool Won; public int Season, Rings, Opened, Carved, Page; public List<Fight> Fights = new(); public int[] Quiet = { -1, -1, -1, -1 }; public bool FellQuietly, Last, Wished; public int Wood, Deep; public string Wish; public double Spare, Cards;
    /// <summary>Seconds in which there was nothing to lay, open or buy: in all, by season, and the longest stretch.</summary>
    public double[] Idle = new double[4], Long = new double[4], Rest = new double[4];
    public int[] Packs = new int[4];
    public double[] Heap = { -1, -1, -1, -1 };     // sugar at the end of each season, in packets of the dearest kind
    public int[] Uses = new int[Ways.Length];
    public static readonly string[] Ways = { "new tree", "grows a tree", "adds a bough", "fells for another", "new helper", "one more of a helper", "another helper", "threads", "sky", "compost" };
}

/// <summary>A way of playing: how long each act takes, how often a card lands in a poor place, and how much of a boss fight the quill is held on the boss.</summary>
sealed class Style { public string Name; public double Act, Clumsy, Pen; public bool AnyPacket, AnyBoon, NoWish, Minds; }

/// <summary>Plays whole years as a person would, with the steward's judgement and a style.</summary>
static class Player
{
    public static readonly Style Steady = new() { Name = "steady", Act = 0.9, Clumsy = 0, Pen = 0 };
    /// <summary>The people the game is balanced for: a quick one, a common one and an easy-going one.</summary>
    public static readonly Style[] People =
    {
        new() { Name = "quick", Act = 1.2, Clumsy = 0.05, Pen = 0.6, Minds = true },
        new() { Name = "common", Act = 2.0, Clumsy = 0.15, Pen = 0.5 },
        new() { Name = "easy-going", Act = 3.2, Clumsy = 0.3, Pen = 0.3 },
    };

    public static YearPlayed PlayYear(Chronicle c, uint seed, Style style, bool verbose = false)
    {
        var year = new YearPlayed { Carved = c.Carved };
        var chance = new Random((int)seed);
        if (c.S.wishes.Length > 0 && !style.NoWish) c.Choose(c.S.wishes[chance.Next(c.S.wishes.Length)]);
        if (Study.Given >= 0) c.S.boons[Study.Given] = true;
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
                var great = f.S.beasts.Find(b => b.Kind.Boss);
                int bitten = great == null ? -1 : f.Bites(great);
                fight.Longest = Math.Max(fight.Longest, fight.Stop = bitten >= 0 && bitten != Field.First ? fight.Stop + 0.1 : 0);
                foreach (var fx in f.Happened) if (fx.Kind == FxKind.Lost) fight.TreesLost++;
                fight.PineLow = Math.Min(fight.PineLow, Math.Max(0, f.S.plots[Field.First].hp / f.MaxHealth(Field.First)));
                if (f.S.season != fight.Season || f.S.over) { fight.Won = f.S.season != fight.Season || f.S.won; year.Fights.Add(fight); fight = null; }
            }
            else if (f.S.bossOut) fight = new Fight { Page = f.Page, Year = c.S.years + 1, Season = f.S.season, Kind = f.Closing };
            f.Happened.Clear();
            int top = Packet.All.Length - 1; while (!f.Open(top)) top--;
            if (f.S.sugar > 2 * f.Price(top)) year.Spare += 0.1;
            int now = f.S.season;
            if (!f.S.over) year.Heap[now] = f.S.sugar / f.Price(top);
            bool can = f.S.hand.Count > 0 || f.S.waiting.Count > 0;
            for (int p = 0; p <= top && !can; p++) can = f.S.sugar >= f.Price(p);
            if (can) year.Rest[now] = 0; else { year.Idle[now] += 0.1; year.Long[now] = Math.Max(year.Long[now], year.Rest[now] += 0.1); }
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
                    int place = chance.NextDouble() < style.Clumsy ? Anywhere(f, chance) : Steward.Place(f, f.S.hand[0]);
                    if (style.Minds && place >= 0 && f.S.season < 3 && (f.S.wish == "alone" && f.S.plots[place].helper < 0 && Card.All[f.S.hand[0].card].Sort == Sort.Helper && f.S.plots.Count(q => !q.Empty && q.helper >= 0) >= 3 || f.S.wish == "noaxe" && f.Would(f.S.hand[0], place) == Field.Use.Replace)) place = -1;
                    Lay(f, year, place);
                }
                else if (style.Minds && f.S.wish == "frugal" && f.S.season < 3 && f.S.opened >= Wish.Frugal) { }
                else if (f.S.waiting.Count > 0) { f.Unseal(); year.Packs[f.S.season]++; }
                else if ((style.AnyPacket ? AnyPacket(f, chance) : Steward.Packet(f)) is var p && p >= 0) f.Buy(p);
            }
            if (verbose && (note -= 0.1) <= 0)
            {
                note = 30;
                Console.WriteLine($"  y{c.S.years + 1} ch{f.S.chapter} {f.S.time / 60,4:0.0}m {Field.SeasonNames[f.S.season]}{(f.S.bossOut ? "*" : " ")} sugar {f.S.sugar,6:0} +{f.SugarABreath,4} price {f.Price(top),5} packs {f.S.opened,3} trees {f.S.plots.Count(q => !q.Empty),2} anc {f.S.plots.Count(q => !q.Empty && q.stage == 3),2} rings {f.S.plots.Sum(q => q.rings),2} beasts {f.S.beasts.Count,2} first {f.S.plots[Field.First].hp,4:0} felled {f.S.felled}");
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
            foreach (int i in Enumerable.Range(0, Boon.All.Count).OrderBy(i => style.AnyBoon ? chance.Next(1000) : Boon.All[i].Price)) if (i != Study.Banned && c.Carve(i)) { more = true; break; }
        }
        if (verbose) Console.WriteLine($"-- year {c.S.years}: {(t.Won ? "won" : "lost in " + Field.SeasonNames[f.S.season])} at {f.S.time / 60:0.0} min, {t.Rings} rings, old trees {c.S.old.Count}");
        year.Wood = f.S.wood; year.Deep = f.S.deep; year.Last = f.S.last; year.Wished = f.S.wishKept; year.Wish = f.S.wish;
        year.Minutes = f.S.time / 60; year.Page = f.Page; year.Won = t.Won; year.Season = f.S.season; year.Rings = t.Rings; year.Opened = f.S.opened;
        return year;
    }

    /// <summary>Any place that will take the first card without felling a tree, or the steward's if there is none.</summary>
    static int Anywhere(Field f, Random chance)
    {
        var may = Enumerable.Range(0, Field.Plots).Where(p => f.Would(f.S.hand[0], p) is Field.Use.Plant or Field.Use.Grow or Field.Use.Lay or Field.Use.Cast).ToList();
        return may.Count > 0 ? may[chance.Next(may.Count)] : Steward.Place(f, f.S.hand[0]);
    }

    static int AnyPacket(Field f, Random chance)
    {
        var may = Enumerable.Range(0, Packet.All.Length).Where(p => f.Open(p) && f.S.sugar >= f.Price(p)).ToList();
        return may.Count > 0 ? may[chance.Next(may.Count)] : -1;
    }

    /// <summary>Lets the first card go, and notes what it did.</summary>
    static void Lay(Field f, YearPlayed year, int p)
    {
        var h = f.S.hand[0];
        var use = p < 0 ? Field.Use.No : f.Would(h, p);
        var sort = Card.All[h.card].Sort;
        int stage = p < 0 ? 0 : f.S.plots[p].stage;
        int way = use switch
        {
            Field.Use.No => 9,
            Field.Use.Cast => 8,
            Field.Use.Lay => sort == Sort.Root ? 7 : 4,
            Field.Use.Plant => 0,
            Field.Use.Replace => sort == Sort.Helper ? 6 : 3,
            _ => sort == Sort.Helper ? 5 : stage < 3 ? 1 : 2,
        };
        year.Uses[way]++;
        if (p < 0 || !f.Play(0, p)) f.Compost(0);
    }
}
