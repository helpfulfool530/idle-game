using System;
using System.Collections.Generic;
using LiberSilvae;

/// <summary>Plays whole woods with simple players, to see how long things take and whether choices matter.</summary>
static class WoodCheck
{
    public static void Run()
    {
        foreach (var (name, places, known) in new[] {
            ("first wood, pine only", 5, new[] { "pine" }),
            ("pine and birch", 5, new[] { "pine", "birch" }),
            ("four kinds, 6 places", 6, new[] { "pine", "birch", "hazel", "alder" }),
            ("six kinds, 7 places", 7, new[] { "pine", "birch", "hazel", "alder", "oak", "rowan" }),
            ("all nine, 9 places", 9, new[] { "pine", "birch", "hazel", "alder", "oak", "rowan", "willow", "beech", "yew" }) })
        {
            Console.WriteLine("\n" + name);
            for (int style = 0; style < 3; style++) Console.WriteLine("  " + new[] { "thrifty ", "at random", "one kind " }[style] + "  " + Average(places, known, style));
        }
    }

    static string Average(int places, string[] known, int style)
    {
        const int runs = 40;
        var perYear = new double[12]; var rate = new double[12];
        double earth = 0, acts = 0, old = 0; int maxGap = 0;
        for (int r = 0; r < runs; r++)
        {
            var w = Wood.Begin(places, 1000 + r);
            var set = new HashSet<int>(); foreach (var k in known) set.Add(Kind.Find(k));
            w.Known = set.Contains;
            var rng = new Random(r);
            int gap = 0;
            while (!w.S.over)
            {
                int did = Act(w, set, style, rng);
                acts += did; gap = did > 0 ? 0 : gap + 1; maxGap = Math.Max(maxGap, gap);
                int y = w.Year; w.Day();
                if (w.S.offer == 0 || true) { perYear[y] += w.MadeToday; if (w.DayOfYear == 9) rate[y] += w.MadeToday - w.BurntToday; }
            }
            earth += w.BlackEarth; old += w.OldGrowth ? 1 : 0;
        }
        string s = $"earth {earth / runs,5:0.0}  acts {acts / runs,4:0}  longest wait {maxGap,3} days  old growth {100 * old / runs:0}%   summer net a day:";
        for (int y = 0; y < 12; y++) s += $" {rate[y] / runs:0}";
        return s;
    }

    static int Act(Wood w, HashSet<int> known, int style, Random rng)
    {
        int did = 0;
        for (int guard = 0; guard < 60; guard++)
        {
            if (w.S.offer != 0) { w.Choose(rng.Next(w.S.choices.Count)); did++; continue; }
            // Every step on offer, whether or not it can be paid for yet.
            var steps = new List<(double worth, int cost, Action go)>();
            for (int i = 0; i < w.S.places.Count; i++)
                for (int u = 0; u < 2; u++)
                {
                    int place = i; bool under = u == 1; var p = w.At(i, under);
                    if (p.Here)
                    {
                        if (p.age == Kind.Ancient || w.Waits(i, under)) continue;
                        double gain = p.Kind.Leaves[p.age + 1] - p.Kind.Leaves[p.age] - 1.5;
                        if (under) gain *= 0.35;
                        steps.Add((gain / w.GrowCost(p), w.GrowCost(p), () => w.Grow(place, under)));
                    }
                    else foreach (int k in known)
                    {
                        var kind = Kind.All[k];
                        if (under ? !w.S.places[i].tree.Here || w.S.places[i].tree.age < 2 : kind.UnderOnly) continue;
                        if (style == 2 && k != 0) continue;
                        double gain = kind.Leaves[1] * (under ? kind.UnderOnly || kind.Nature == Nature.ShadeWorker ? 0.6 : 0.1 : 1.0), cost = w.SowCost(k) + kind.Cost[1];
                        int kk = k; steps.Add((gain * (0.8 + 0.4 * rng.NextDouble()) / cost, w.SowCost(k), () => w.Sow(kk, place, under)));
                    }
                }
            if (steps.Count == 0) return did;
            if (style == 1) { var s = steps[rng.Next(steps.Count)]; if (s.cost > w.S.sugar) return did; s.go(); did++; continue; }
            steps.Sort((a, b) => b.worth.CompareTo(a.worth));
            if (steps[0].cost > w.S.sugar) return did;
            steps[0].go(); did++;
        }
        return did;
    }
}
