using System;
using LiberSilvae;

// Checks the rules, then plays the whole game with a simple greedy player to report pacing.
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
        Rules();
        Pacing(tapsPerSecond: 3, "attentive");
        Pacing(tapsPerSecond: 0.3, "relaxed");
        Console.WriteLine(failures == 0 ? "all checks passed" : failures + " checks failed");
        return failures == 0 ? 0 : 1;
    }

    static void Rules()
    {
        var f = new Forest();
        Expect(f.S.trees[0].sown && f.SownCount == 1, "a new book starts with one pine seed");
        Expect(f.LightPerSecond == 0, "a seed makes no light by itself");
        f.S.light = 1e6;
        Expect(!f.BuyPart(0, Part.Leaves), "leaves need a branch first");
        Expect(!f.BuyPart(0, Part.Branches), "branches need a trunk first");
        Expect(f.PartCost(0, Part.Trunk) == 12 && f.PartCost(0, Part.Branches) == 30 && f.PartCost(0, Part.Leaves) == 10, "first prices are round numbers");
        double cost = f.PartCost(0, Part.Trunk, 4), before = f.S.light;
        Expect(f.BuyPart(0, Part.Trunk, 4) && f.S.light == before - cost, "buying takes exactly the shown price");
        Expect(f.BuyPart(0, Part.Branches, 3) && f.BuyPart(0, Part.Leaves, 6), "trunk, then branches, then leaves");
        Expect(f.LightPerSecond > 0, "leaves make light");
        Expect(!f.Sow(1), "birch waits for a pine sapling");
        double lps = f.LightPerSecond;
        Expect(f.Age(0) && f.Age(0) && !f.Age(0) && f.S.trees[0].stage == 2, "pine ages to sapling and no further");
        Expect(Math.Abs(f.LightPerSecond / lps - 2) < 1e-9, "becoming a sapling doubles its light");
        Expect(f.Sow(1) && f.VarietyBonus == 1.25, "birch can be sown, and variety helps the forest");
        Expect(f.BuyGift(0, 0) && !f.BuyGift(0, 1), "gifts open with age");
        f.S.light = 5000;
        int n = f.Affordable(0, Part.Leaves);
        Expect(f.PartCost(0, Part.Leaves, n) <= 5000 && f.PartCost(0, Part.Leaves, n + 1) > 5000, "max buys as many as possible");
        f.S.light = 0;
        Expect(f.Affordable(0, Part.Leaves) == 1 && !f.BuyPart(0, Part.Leaves), "nothing is free");
        double away = f.ReturnAfter(100 * 3600);
        Expect(Math.Abs(away - f.LightPerSecond * Forest.MaxAwaySeconds * 0.5) < 1e-6 * away, "time away is capped at 8 hours, at half light");
        var restored = new Forest(new ForestState { trees = new[] { new TreeState { trunk = 3, gifts = null } } });
        Expect(restored.S.trees.Length == Species.All.Count && restored.S.trees[0].trunk == 3, "older saves with fewer trees still open");
        Expect(Scribe.Roman(1994) == "MCMXCIV" && Scribe.Number(1234567) == "1.23m" && Scribe.Number(999999) == "999k" && Scribe.Number(0.5) == "0.5" && Scribe.Number(0.03) == "0.03" && Scribe.Number(0) == "0", "numbers are written properly");
    }

    static string T(double s) => $"{(int)(s / 3600)}h{(int)(s / 60) % 60:00}m{(int)s % 60:00}s";

    static void Pacing(double tapsPerSecond, string label)
    {
        var f = new Forest();
        Console.WriteLine($"\n{label} player, {tapsPerSecond} gathers a second, always buying the best value:");
        double t = 0, creature = f.CreatureInterval, wait = 0, longest = 0, longestAt = 0;
        const double dt = 0.5;
        while (t < 24 * 3600 && f.OldGrowth < 1)
        {
            t += dt; wait += dt;
            f.Tick(dt);
            for (double k = 0; k < tapsPerSecond * dt; k += 0.15) f.S.light += f.LightPerGather * 0.15 * Math.Min(1, tapsPerSecond * dt / 0.15);
            if (tapsPerSecond > 1 && (creature -= dt) <= 0) { f.CatchCreature(); creature = f.CreatureInterval; }
            while (Step(f, t)) { if (wait > longest) { longest = wait; longestAt = t - wait; } wait = 0; }
        }
        Console.WriteLine($"  {T(t)}  old growth {f.OldGrowth:P0}, {Scribe.Number(f.LightPerSecond)}/s; longest wait for a purchase {T(longest)} at {T(longestAt)}");
        Expect(f.OldGrowth >= 1, label + " player finishes the forest");
    }

    // Buys the best affordable thing; saves up if something much better is near.
    static bool Step(Forest f, double t)
    {
        for (int i = 0; i < f.S.trees.Length; i++)
        {
            if (f.Age(i)) { Console.WriteLine($"  {T(t)}  {Species.All[i].Name} becomes: {Forest.StageNames[f.S.trees[i].stage]}   {Scribe.Number(f.LightPerSecond)}/s"); return true; }
            if (f.Sow(i)) { Console.WriteLine($"  {T(t)}  {Species.All[i].Name} sown"); return true; }
        }
        // Bring on young trees with small change, as people do, rather than only ever chasing the best rate.
        for (int i = 0; i < f.S.trees.Length; i++)
        {
            var s = f.S.trees[i];
            if (!s.sown || s.stage >= Forest.Ancient) continue;
            foreach (Part p in Enum.GetValues(typeof(Part)))
                if (s.Level(p) < Forest.StageNeed(s.stage + 1, p) && f.PartCost(i, p) < 15 * f.LightPerSecond && f.BuyPart(i, p)) return true;
        }
        double now = f.LightPerSecond + 0.3 * f.LightPerGather, best = 0; Action buy = null; double bestCost = 0;
        void Consider(double cost, Action apply, Action undo, Action act, double push)
        {
            apply(); double gain = (f.LightPerSecond + 0.3 * f.LightPerGather - now + push) / cost; undo();
            if (gain > best) { best = gain; buy = act; bestCost = cost; }
        }
        for (int i = 0; i < f.S.trees.Length; i++)
        {
            int ii = i; var s = f.S.trees[i];
            if (!s.sown) continue;
            foreach (Part p in Enum.GetValues(typeof(Part)))
            {
                if (!f.PartUnlocked(i, p)) continue;
                // A part still needed for the next age is worth its share of that age's doubling.
                double push = s.stage < Forest.Ancient && s.Level(p) < Forest.StageNeed(s.stage + 1, p) ? (f.TreeLight(i) + 0.2) * 0.04 : 0;
                Consider(f.PartCost(i, p), () => s.Add(p, 1), () => s.Add(p, -1), () => f.BuyPart(ii, p), push);
            }
            for (int g = 0; g < 3; g++)
            {
                int gg = g;
                if (f.GiftUnlocked(i, g) && s.gifts[g] < Species.All[i].Gifts[g].Max)
                    Consider(f.GiftCost(i, g), () => s.gifts[gg]++, () => s.gifts[gg]--, () => f.BuyGift(ii, gg), 0);
            }
        }
        if (buy == null || bestCost > f.S.light) return false;
        buy();
        return true;
    }
}
