using System;
using System.Collections.Generic;
using System.Linq;
using LiberSilvae;

// Checks the rules, then plays whole woods with simulated players to report pacing.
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
        if (args.Length > 0 && args[0] == "wood") { WoodCheck.Run(args); return 0; }
        Rules();
        WoodCheck.Whole(Expect);
        WoodCheck.Everyday();
        Console.WriteLine(failures == 0 ? "all checks passed" : failures + " checks failed");
        return failures == 0 ? 0 : 1;
    }

    static void Pass(Wood w, int days) { for (int d = 0; d < days; d++) { if (w.S.offer != 0) w.Choose(0); w.Day(); } }

    static void Rules()
    {
        int pine = Kind.Find("pine"), birch = Kind.Find("birch"), hazel = Kind.Find("hazel"), alder = Kind.Find("alder"), beech = Kind.Find("beech"), oak = Kind.Find("oak");
        var c = new Codex();
        Expect(c.S.kinds[pine] && !c.S.kinds[birch] && c.Wood == null, "a new book knows only the pine");
        c.Begin(1);
        var w = c.Wood;
        Expect(w.OpenPlaces == 1 && w.S.places[3].open, "a first wood has one clear place, in the middle");
        Expect(w.SowCost(pine) == 0 && !w.CanSow(birch, 3, false) && !w.CanSow(pine, 0, false) && w.Sow(pine, 3, false), "the first seed is free, and only known kinds can be sown in clear places");
        int start = w.S.sugar;
        Pass(w, 1);
        Expect(w.MadeToday == Math.Min(w.LeavesOf(w.At(3, false)), 24) && w.S.sugar == start + w.MadeToday - w.BurntToday, "a leaf with a ray and a drink makes one sugar");
        w.S.sugar = 1000;
        int leaves = w.LeavesOf(w.At(3, false)), cost = w.GrowCost(w.At(3, false), Part.Leaves), gain = w.GainOf(w.At(3, false), Part.Leaves);
        Expect(w.Grow(3, false, Part.Leaves) && w.S.sugar == 1000 - cost && w.LeavesOf(w.At(3, false)) == leaves + gain && w.GrowCost(w.At(3, false), Part.Leaves) > cost, "a growth costs what it says, adds what it says, and the next costs more");
        w.Grow(3, false, Part.Roots);
        Expect(w.At(3, false).age == Kind.Young && w.S.offer == 1 && w.S.choices.Count == 3 && w.S.choices.Distinct().Count() == 3, "two growths make a sapling young, and three different boons are offered");
        int day = w.S.day;
        w.Day();
        Expect(w.S.day == day && !w.Grow(3, false, Part.Leaves), "time waits for the choice");
        w.Choose(1);
        Expect(w.At(3, false).boons.Count == 1 && w.S.offer == 0, "one boon is kept");
        w.S.sugar = w.OpenCost;
        Expect(!w.CanOpen(1) && w.CanOpen(4), "a wood spreads from its edge");
        Expect(w.Open(2) && w.S.sugar == 0 && !w.CanOpen(4), "clearing a place costs sugar");
        w.Known = k => true;
        Expect(!w.CanSow(hazel, 2, false), "hazel does not grow in the open");
        w.S.sugar = 1000;
        Expect(w.CanSow(hazel, 3, true) && !w.CanSow(pine, 2, true), "something can grow beneath a tree, but not beneath nothing");

        // Shade: the taller tree takes light from the lower, and none is made or lost.
        var s = Wood.Begin(3, 5);
        s.Known = k => true;
        s.S.places[3].tree.Set(beech); s.S.places[2].tree.Set(birch); s.S.places[4].tree.Set(birch);
        var big = s.At(3, false);
        big.age = Kind.Ancient; big.size = new[] { 50, 50, 50, 0 };
        while (s.Season != Season.Summer) { s.S.places[3].water = 80; Pass(s, 1); }
        s.S.places[3].water = 80; Pass(s, 1);
        Expect(s.Overhung[2] > 0 && s.Overhung[2] == s.Overhung[4] && s.TreeDeeds[3].Caught == s.Sun[3] + s.Overhung[2] + s.Overhung[4], "a great beech reaches over both neighbours, and catches every ray it takes from them");
        Expect(s.Sun[2] - s.Overhung[2] - s.TreeDeeds[2].Caught == s.Ground[2], "every ray is caught or reaches the ground");

        // Friends and neighbours.
        int With(Action<Wood> change)
        {
            var x = Wood.Begin(3, 7);
            while (x.Now != Sky.Clear) x.S.seed++;
            x.S.places[3].tree.Set(pine); x.S.places[3].water = 80;
            x.At(3, false).size = new[] { 12, 12, 12, 0 };
            change(x);
            x.Day();
            return x.TreeDeeds[3].Made;
        }
        int plain = With(x => { });
        Expect(With(x => { x.S.places[2].tree.Set(alder); x.S.places[2].tree.age = Kind.Ancient; }) == plain + 7 + Wood.Company, "an ancient alder next door gives 7 sugar more, and 2 for the company of another kind");
        Expect(With(x => x.S.places[3].rich = 4) == plain + 2, "every two steps of richer soil give 1 sugar more");
        Expect(With(x => x.S.places[3].water = 0) < plain, "a dry place makes less");

        // Falling and rising.
        var f = Wood.Begin(1, 9);
        f.Known = k => true;
        f.S.sugar = 9999;
        f.Sow(pine, 3, false);
        foreach (var part in new[] { Part.Leaves, Part.Branches, Part.Roots, Part.Trunk, Part.Leaves }) { f.Grow(3, false, part); f.Choose(0); }
        Expect(f.At(3, false).age == Kind.Mature, "five growths make a tree mature");
        f.Sow(birch, 3, true);
        for (int g = 0; g < 6; g++) { f.Grow(3, true, Part.Leaves); f.Choose(0); }
        Expect(f.At(3, true).age == Kind.Young && f.Waits(3, true), "beneath a tree a sapling waits, and cannot grow up");
        Expect(f.Fell(3, false) && f.At(3, false).kind == birch && !f.At(3, true).Here && f.S.places[3].logs == 2 && f.S.places[3].rich == 2, "when the tree is felled, what waited takes its place on richer soil");

        // The storm, and the book.
        Pass(w, 1000);
        Expect(w.S.over && w.S.day == w.S.years * Wood.YearDays, "the storm comes after eight years");
        int earth = w.BlackEarth;
        Expect(c.Fall() == earth && c.S.earth == earth && c.Wood == null && c.S.woods == 1, "the wood falls to black earth");
        c.S.earth = 500;
        Expect(c.WriteKind(oak) && c.S.earth == 500 - Kind.All[oak].Page && !c.WriteKind(oak), "a kind is written once, at its price");
        for (int l = 0; l < Leaf.All.Count; l++) while (c.WriteLeaf(l)) c.S.earth = 500;
        Expect(Leaf.All.Select((l, i) => c.S.leaves[i] == l.Prices.Length).All(x => x), "every page can be written, as often as it has prices");
        c.S.survivor = pine;
        c.Begin(3);
        Expect(c.Wood.OpenPlaces == 3 && c.Wood.At(3, false).age == Kind.Young && c.Wood.S.offer == 2 && c.Wood.S.choices.Count == 4 && c.Wood.S.sugar > 100, "the next wood starts with all of that help");
        Expect(new Codex(new CodexState { kinds = null, leaves = null, lessons = null, read = null, wood = null, growing = true }).S.kinds.Length == Kind.All.Count, "a damaged save still opens");
        var again = new Codex(c.S);
        Expect(again.Wood != null && again.Wood.S.sugar == c.Wood.S.sugar && again.Wood.Choices == 4, "a saved wood goes on where it was");

        // What comes by itself.
        var d = new Codex();
        d.Begin(5);
        d.Wood.Sow(pine, 3, false);
        Pass(d.Wood, Kind.All[birch].Arrives - 1);
        bool early = d.Arrive() >= 0;
        Pass(d.Wood, 1);
        Expect(!early && d.Arrive() == birch && d.S.kinds[birch] && d.Arrive() < 0 && !d.WriteKind(hazel), "birch comes on the wind in the first autumn, once, and hazel is not for sale");
        d.Wood.At(3, false).age = Kind.Mature;
        int limbs = 0, rich = 0;
        for (int i = 0; i < 160; i++) { Pass(d.Wood, 1); if (d.Wood.Limb == 3) { limbs++; rich = d.Wood.S.places[3].rich; } }
        Expect(limbs == 1 && d.Wood.S.places[3].logs == 1 && rich == 1 && d.Wood.At(3, false).Here, "one autumn gale leaves fallen wood, and the tree lives on");

        // Never stuck: whatever is grown, sugar still comes in over a year.
        var bad = Wood.Begin(1, 11);
        bad.Sow(pine, 3, false);
        bad.At(3, false).size = new[] { 2, 60, 60, 0 };
        bad.S.sugar = 0;
        Pass(bad, 20);
        Expect(bad.S.sugar > 0, "even a badly grown tree makes some sugar in a year");
    }
}
