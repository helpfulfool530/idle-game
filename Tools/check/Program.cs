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
        if (args.Length > 0 && args[0] == "worth") { WoodCheck.Worth(args.Length > 1 ? int.Parse(args[1]) : 12); return 0; }
        if (args.Length > 0 && args[0] == "cut") { WoodCheck.Cutting(args.Length > 1 ? int.Parse(args[1]) : 200); return 0; }
        if (args.Length > 0 && args[0] == "chapter") { WoodCheck.Chapter(args.Length > 1 ? int.Parse(args[1]) : 60, Expect); return 0; }
        if (args.Length > 0 && args[0] == "from") { WoodCheck.From(int.Parse(args[1]) - 1, args.Length > 2 ? int.Parse(args[2]) : 60); return 0; }
        if (args.Length > 0 && args[0] == "goals") { Goals(); return failures; }
        if (args.Length > 0 && args[0] == "trials") { Trials(); return failures; }
        Rules();
        Garden();
        Goals();
        Trials();
        WoodCheck.Skipping(Expect);
        WoodCheck.Chapter(60, Expect);
        Console.WriteLine(failures == 0 ? "all checks passed" : failures + " checks failed");
        return failures == 0 ? 0 : 1;
    }

    static void Pass(Wood w, int days) { for (int d = 0; d < days; d++) { if (w.S.offer != 0) w.Choose(0); w.Day(); } }

    /// <summary>The plain lines of a goal must be done exactly when the rings that it counts are full, in any wood whatever.</summary>
    static void Goals()
    {
        var chance = new Random(7);
        foreach (var goal in Goal.All)
        {
            int stood = 0, fell = 0, wrong = 0;
            string[] asked = { "beech", "larch", "spruce", "birch", "pine", "rowan", "hazel", "lime" };
            for (int n = 0; n < 10000; n++)
            {
                var w = Wood.Begin(7, 1);
                int odds = chance.Next(goal.Tasks[0].Want > 1 ? 60 : 0, 100); // from thin woods to nearly full ones
                bool Lucky() => chance.Next(100) < odds;
                foreach (var p in w.S.places)
                {
                    p.tree = Tree(Kind.Find(asked[chance.Next(asked.Length)]), Lucky() ? chance.Next(goal.Need, 6) : chance.Next(0, goal.Need), Lucky());
                    p.under = Tree(Kind.Find(Lucky() ? "hazel" : "pine"), Lucky() ? 2 : 1, false);
                    p.tree.old = chance.Next(20) == 0;
                    if (chance.Next(20) == 0) p.tree.kind = -1;
                    p.rich = Lucky() ? chance.Next(5, 9) : chance.Next(0, 5);
                    p.threads = Lucky() || chance.Next(3) > 0;
                }
                if (goal.AsksSugar) { w.S.best = chance.Next(60, 700); w.S.bestMist = chance.Next(60, 700); w.S.bestGlare = chance.Next(60, 700); }
                var (have, want) = goal.Count(w);
                bool stands = have >= want;
                if (stands) stood++; else fell++;
                if (stands != goal.Tasks.All(t => t.Done(w))) wrong++;
                if (goal.Tasks.Any(t => t.Have(w) < 0) || stands && w.S.places.Count(goal.Ready) < goal.Tasks.Max(t => t.Sugar ? 0 : t.Want)) wrong++;
            }
            Expect(wrong == 0 && stood > 100 && fell > 100, $"{goal.Name}: its lines say the same as its rings, in {stood} woods that stand and {fell} that do not" + (wrong > 0 ? $", but not in {wrong}" : ""));
        }
        static Plant Tree(int kind, int rings, bool tap)
        {
            var p = new Plant { kind = kind, tap = tap, age = Math.Min(rings, Kind.Ancient) };
            p.parts[(int)Part.Trunk] = rings;
            return p;
        }
    }

    /// <summary>In every trial the answer must do better than leaving the bed alone, and nothing else may.</summary>
    static void Trials()
    {
        foreach (var d in Discovery.All)
        {
            var got = new int[3]; int left = 0;
            for (int r = 0; r < 3; r++)
            {
                var t = new Trial(d, r);
                t.Try(r);
                while (!t.Over) t.Pass();
                got[r] = t.ChangedSugar; left = t.LeftSugar;
            }
            Expect(Enumerable.Range(0, 3).All(r => r < d.Right ? got[r] >= left + 6 : got[r] <= left), $"{d.Power}: left alone {left}, " + string.Join(", ", d.Remedies.Select((x, i) => x.Name.ToLowerInvariant() + " " + got[i])));
            Clues(d);
        }
    }

    /// <summary>Whoever reads the clues must be able to tell the answer from the other two.</summary>
    static void Clues(Discovery d)
    {
        var t = new Trial(d, 0);
        var signs = d.Clues.Select(c => c.Sign).ToArray();
        // The story and the question speak of the same numbers as the bed.
        string[] words = { "", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen" };
        string In(int n) => n < 20 ? words[n] : new Dictionary<int, string> { [20] = "twenty", [29] = "twenty-nine", [52] = "fifty-two", [24] = "twenty-four", [27] = "twenty-seven", [30] = "thirty", [120] = "a hundred and twenty" }.TryGetValue(n, out var w) ? w : n.ToString();
        var told = d.Power == Power.Prune ? new[] { Sign.Light, Sign.Leaves, Sign.Burnt } : signs.Contains(Sign.Kind) || signs.Contains(Sign.Rich) || d.Power == Power.Nurse || d.Power == Power.Beneath ? new Sign[0]
            : signs.Contains(Sign.Dries) ? new[] { Sign.Dries } : signs.Contains(Sign.Deep) ? new[] { Sign.Soil, Sign.Leaves, Sign.Deep } : signs.Contains(Sign.Skin) ? new[] { Sign.Skin, Sign.Leaves }
            : signs.Contains(Sign.Air) || signs.Contains(Sign.Sand) ? new Sign[0] : signs.Contains(Sign.Fed) ? new[] { Sign.Leaves, Sign.Fed } : signs.Contains(Sign.Store) ? new[] { Sign.Leaves, Sign.Store }
            : signs.Contains(Sign.Kitchen) ? d.Power == Power.Make ? new[] { Sign.Kitchen } : signs.Contains(Sign.Jars) ? new[] { Sign.Attic, Sign.Kitchen, Sign.Jars } : signs.Contains(Sign.Glare) ? new[] { Sign.Glare, Sign.Attic, Sign.Kitchen } : new[] { Sign.Attic, Sign.Kitchen }
            : signs.Contains(Sign.Snow) ? new[] { Sign.Branches } : signs.Contains(Sign.Night) || signs.Contains(Sign.Frozen) ? new[] { Sign.Leaves }
            : new[] { Sign.Leaves, signs.OrderBy(s => t.Count(s)).First() };
        Expect(told.All(s => (d.Story + d.Ask).ToLowerInvariant().Contains(In(t.Count(s)))), $"{d.Scene}: its story counts as the bed does");
        string seen = $"{d.Power}, its clues: " + string.Join(", ", signs.Select(s => s + " " + t.Count(s)));
        Wood With(int remedy) { var x = new Trial(d, 0); x.Try(remedy); return x.Changed; }
        if (d.Power > Power.Soil) Console.WriteLine("      " + seen);
        else if (signs.Contains(Sign.Kind))
            Expect(Enumerable.Range(0, 3).All(r => (With(r).S.places[1].tree.Here && With(r).S.places[1].tree.kind != With(r).S.places[0].tree.kind) == (r == 0)), seen + ". Only the answer brings another kind");
        else if (signs.Contains(Sign.Burnt))
            Expect(t.Count(Sign.Leaves) > t.Count(Sign.Light) && Enumerable.Range(0, 3).All(r => (t.Count(Sign.Burnt, With(r)) < t.Count(Sign.Burnt)) == (r == 0)), seen + ". Only the answer burns less");
        else
        {
            var least = signs.OrderBy(s => t.Count(s)).ToArray();
            Expect(t.Count(least[0]) < t.Count(least[1]) && Enumerable.Range(0, 3).All(r => (t.Count(least[0], With(r)) > t.Count(least[0])) == (r == 0)), seen + $". Only the answer adds to the least, {least[0]}");
        }
    }

    /// <summary>The leaves of the walled garden: what their hands make of a ray, and when they can be shared out anew.</summary>
    static void Garden()
    {
        int pine = Kind.Find("pine"), lime = Kind.Find("lime"), maple = Kind.Find("maple");
        var w = Wood.Begin(5, 9);
        w.S.site = (int)Site.Wall;
        w.S.day = Wood.SeasonDays;
        w.Can = _ => true;
        w.S.places[3].tree.Set(pine); w.S.places[4].tree.Set(maple);
        Share Of(int green, int gold, int white) => new Share { Green = green, Gold = gold, White = white };
        Expect(w.ShareOf(pine).All == Wood.Hands && w.ShareOf(lime).All == Wood.Hands + Wood.BroadHands, "ten hands work in a leaf, and twelve in a lime's");
        var plain = w.Work(Of(5, 0, 5), 20, 20, false);
        Expect(plain.Jars == 20 && plain.Bakes == 20 && plain.Sugar == 20 && plain.Spilt == 0, "five hands in the attic and five in the kitchen make one sugar of every ray and leaf");
        Expect(w.Work(Of(8, 0, 2), 20, 20, false).Sugar == 8 && w.Work(Of(2, 0, 8), 20, 20, false).Sugar == 8, "the workshop with fewer hands decides what a leaf makes");
        Expect(w.Work(Of(4, 2, 4), 20, 20, false).Jars == w.Work(Of(8, 0, 2), 20, 20, false).Jars, "beside a golden hand, two green ones fill twice as many jars");
        Yield bare = w.Work(Of(5, 0, 5), 20, 40, true), shielded = w.Work(Of(4, 2, 4), 20, 40, true);
        Expect(bare.Jars == 40 && bare.Scorched == 10 && shielded.Scorched == 0, "in glare every ray counts twice and bare green hands burn sugar, but not behind a golden shield");
        Expect(w.GlareUnder(Sky.Clear) && !w.GlareUnder(Sky.Cloud) && !w.Misty, "the white wall blinds on bright days only");
        int day = w.S.day;
        bool moved = w.CanShare(pine) && w.Move(pine, 0, 2) && w.Move(pine, 0, 2);
        w.S.day = day + 1;
        Expect(moved && w.ShareOf(pine).White == 7 && !w.CanShare(pine) && !w.Move(pine, 2, 0), "hands can change their trade on one day of a season, and keep it after that");
        w.S.day = day + Wood.SeasonDays;
        Expect(w.CanShare(pine), "in the next season they can change it again");
        Expect(!w.CanShare(maple) && w.Best(Kind.All[pine], 10, 40, false).Green > w.Best(Kind.All[pine], 40, 10, false).Green, "a maple needs nobody to share out its hands, and little light asks for more of them in the attic");
        w.S.site = (int)Site.Court;
        w.S.day = 0;
        bool spring = w.Misty && !w.GlareUnder(Sky.Clear);
        w.S.day = Wood.SeasonDays;
        Expect(spring && !w.Misty && w.GlareUnder(Sky.Clear), "the court is misty in spring, and glares in summer");
    }

    static void Rules()
    {
        int pine = Kind.Find("pine"), birch = Kind.Find("birch"), hazel = Kind.Find("hazel"), alder = Kind.Find("alder"), beech = Kind.Find("beech");

        // A new book: one pine, and only leaves to grow.
        var c = new Codex();
        Expect(c.Knows(pine) && !c.Knows(birch) && c.Wood == null && c.Goal == Goal.All[0], "a new book knows only the pine, and begins with the old field");
        c.Begin(1);
        var w = c.Wood;
        Expect(w.OpenPlaces == 1 && w.S.places[3].open, "a first wood has one clear place, in the middle");
        Expect(w.SowCost(pine) == 0 && !w.CanSow(birch, 3, false) && !w.CanSow(pine, 0, false) && w.Sow(pine, 3, false), "the first seed is free, and only known kinds can be sown in clear places");
        int start = w.S.sugar;
        Pass(w, 1);
        Expect(w.MadeToday == Math.Min(w.LeavesOf(w.At(3, false)), 24) && w.S.sugar == start + w.MadeToday - w.BurntToday, "a leaf with a ray and a drink makes one sugar");
        w.S.sugar = 1000;
        Expect(!w.CanGrow(3, false, Part.Roots) && !w.CanGrow(3, false, Part.Branches) && !w.CanGrow(3, false, Part.Trunk) && !w.CanPrune(3, false, Part.Leaves) && !w.CanOpen(2), "nothing but leaves can be grown before it has been found out");
        int leaves = w.LeavesOf(w.At(3, false)), cost = w.GrowCost(w.At(3, false), Part.Leaves), gain = w.GainOf(w.At(3, false), Part.Leaves);
        Expect(w.Grow(3, false, Part.Leaves) && w.S.sugar == 1000 - cost && w.LeavesOf(w.At(3, false)) == leaves + gain && w.GrowCost(w.At(3, false), Part.Leaves) > cost, "a growth costs what it says, adds what it says, and the next costs more");

        // Riddles, trials and powers.
        Expect(c.Riddle == null && !c.Judge(new Trial(Discovery.All[0], 0)), "no riddle comes before the wood has shown it");
        w.Grow(3, false, Part.Leaves);
        Pass(w, 1);
        Expect(w.TreeDeeds[3].Short == Short.Roots && c.Meet() && c.Riddle.Power == Power.Roots && !c.Meet(), "too many leaves for the roots bring the first riddle, once");
        var bad = new Trial(c.Riddle, 4);
        bad.Try(1); bad.Try(0);
        for (int i = 0; i < 20; i++) bad.Pass();
        Expect(bad.Tried == 1 && bad.Day == Trial.Days && !c.Judge(bad) && c.S.wrong == 1 && !c.Can(Power.Roots) && c.Riddle != null, "one thing can be tried at a time, and a wrong one opens nothing");
        bad.Again(); bad.Try(0);
        while (!bad.Over) bad.Pass();
        Expect(c.Judge(bad) && c.Can(Power.Roots) && !c.Can(Power.Lack) && c.Riddle == null && w.CanGrow(3, false, Part.Roots), "the right one opens the power");
        w.Day(); w.Grow(3, false, Part.Leaves); w.Day();
        Expect(w.S.vain, "the wood remembers a growth that brought no more sugar");

        // Rings.
        c.S.found = (int)Power.Pores;
        Expect(c.Knows(birch) && !c.Can(Power.Pores) && !c.Can(Power.Friends), "with every riddle of the first chapter answered the birch has come, and nothing of later chapters");
        var tree = w.At(3, false);
        w.S.sugar = 5000;
        int pipe = w.PipeOf(tree);
        gain = w.GainOf(tree, Part.Trunk);
        Expect(w.Grow(3, false, Part.Trunk) && tree.age == Kind.Young && w.PipeOf(tree) == pipe + gain && w.S.offer == 1 && w.S.choices.Distinct().Count() == 3, "a ring makes a sapling young, carries more water, and offers three different gifts");
        int day = w.S.day;
        w.Day();
        Expect(w.S.day == day && !w.Grow(3, false, Part.Leaves), "time waits for the choice");
        w.Choose(1);
        Expect(tree.boons.Count == 1 && w.S.offer == 0, "one gift is kept");
        for (int r = 0; r < 9; r++) { w.S.sugar = 5000; w.Grow(3, false, Part.Trunk); w.Choose(0); }
        Expect(tree.Rings == Wood.MostRings && tree.age == Kind.Ancient && tree.boons.Count == Wood.LastGift, "a trunk ends at five rings, and four of them bring a gift");
        for (int r = 0; r < 40; r++) { w.S.sugar = 5000; w.Grow(3, false, (Part)(r % 3)); }
        Expect(tree.Living == Wood.MostLiving, "a tree can only grow so far");
        var thin = Wood.Begin(1, 3);
        thin.S.places[3].tree.Set(pine); thin.S.places[3].water = 80; thin.S.day = Wood.SeasonDays;
        thin.At(3, false).size = new[] { 20, 20, 20, 0 };
        thin.Always = Sky.Clear;
        thin.Day();
        Expect(thin.TreeDeeds[3].Drank == 9 && thin.TreeDeeds[3].Short == Short.Trunk, "a thin trunk carries only so much water, however long the roots");

        // Cutting back.
        var cut = Wood.Begin(1, 1);
        cut.S.sugar = 0;
        cut.S.years = 99;
        cut.At(3, false).Set(pine);
        var crown = cut.At(3, false);
        crown.age = 1; crown.parts = new[] { 5, 3, 4, 1 }; crown.size = new[] { 26, 18, 20, 0 };
        int next = cut.GrowCost(crown, Part.Leaves), ring = cut.GrowCost(crown, Part.Trunk), pays = cut.PruneGain(crown, Part.Leaves);
        Expect(pays > next / 2 && cut.Prune(3, false, Part.Leaves) && cut.S.sugar == 0 && crown.size[0] < 20 && crown.parts[0] == 5 - Wood.CutTakes && cut.GrowCost(crown, Part.Leaves) < next && cut.GrowCost(crown, Part.Trunk) == ring - pays,
            $"what is cut off pays for the next ring ({ring} becomes {ring - pays}), and makes the next growth cheaper");
        Expect(!cut.CanPrune(3, false, Part.Roots) && !cut.CanPrune(3, false, Part.Trunk), "a tree is cut once in a season, and never in the trunk");
        Pass(cut, Wood.SeasonDays);
        Expect(cut.CanPrune(3, false, Part.Roots), "in the next season it can be cut again");
        for (int i = 0; i < 12; i++) { cut.Prune(3, false, (Part)(i % 3)); Pass(cut, Wood.SeasonDays); }
        Expect(cut.GrowCost(crown, Part.Trunk) >= 1 && Enumerable.Range(0, 3).All(i => crown.parts[i] >= 0 && crown.size[i] >= crown.Kind.First[i]), "a cut never pays for more than one ring, nor takes more than has grown");
        cut.S.sugar = 5000;
        Expect(cut.Grow(3, false, Part.Trunk) && crown.laid == 0 && cut.GrowCost(crown, Part.Trunk) > ring, "the ring uses up what was laid in for it");

        // Clearing.
        w.S.sugar = w.OpenCost;
        Expect(!w.CanOpen(1) && w.CanOpen(4), "a wood spreads from its edge");
        Expect(w.Open(2) && w.S.sugar == 0 && !w.CanOpen(4), "clearing a place costs sugar");
        w.S.sugar = 1000;
        Expect(w.CanSow(birch, 2, false) && !w.CanSow(birch, 3, true), "a birch can stand beside the pine, and nothing grows beneath a tree yet");

        // Shade: the taller tree takes light from the lower, and none is made or lost.
        var s = Wood.Begin(3, 5);
        s.Known = k => true;
        s.S.places[3].tree.Set(beech); s.S.places[2].tree.Set(birch); s.S.places[4].tree.Set(birch);
        var big = s.At(3, false);
        big.age = Kind.Ancient; big.parts[3] = 5; big.size = new[] { 50, 50, 50, 0 };
        while (s.Season != Season.Summer) { s.S.places[3].water = 80; Pass(s, 1); }
        s.S.places[3].water = 80; Pass(s, 1);
        Expect(s.Overhung[2] > 0 && s.Overhung[2] == s.Overhung[4] && s.TreeDeeds[3].Caught == s.Sun[3] + s.Overhung[2] + s.Overhung[4], "a great beech reaches over both neighbours, and catches every ray it takes from them");
        Expect(s.Sun[2] - s.Overhung[2] - s.TreeDeeds[2].Caught == s.Ground[2], "every ray is caught or reaches the ground");

        // Neighbours and soil.
        int With(Action<Wood> change)
        {
            var x = Wood.Begin(3, 7);
            x.Always = Sky.Clear;
            x.S.places[3].tree.Set(pine); x.S.places[3].water = 80;
            x.At(3, false).size = new[] { 9, 9, 9, 0 };
            change(x);
            x.Day();
            return x.TreeDeeds[3].Made;
        }
        int plain = With(x => { });
        Expect(With(x => { x.S.places[2].tree.Set(alder); x.S.places[2].tree.age = Kind.Ancient; }) == plain + 7 + Wood.Company, "an ancient alder next door gives 7 sugar more, and 2 for the company of another kind");
        Expect(With(x => x.S.places[2].tree.Set(birch)) == plain + Wood.Company && With(x => x.S.places[2].tree.Set(pine)) == plain, "a birch is company for a pine, and another pine is not");
        Expect(With(x => x.S.places[3].rich = 4) == plain + 2, "every two steps of richer soil give 1 sugar more");
        Expect(With(x => { x.S.places[3].water = 0; x.Always = Sky.Heat; }) < plain, "a dry place makes less");

        // Beneath a tree (later chapters).
        var f = Wood.Begin(1, 9);
        f.Known = k => true;
        f.S.sugar = 9999;
        f.Sow(pine, 3, false);
        for (int r = 0; r < 2; r++) { f.Grow(3, false, Part.Trunk); f.Choose(0); }
        Expect(!f.CanSow(hazel, 2, false) && f.CanSow(hazel, 3, true) && !f.CanSow(pine, 2, true), "hazel grows beneath a tree, and not in the open");
        f.Sow(birch, 3, true);
        for (int g = 0; g < 3; g++) { f.Grow(3, true, Part.Trunk); f.Choose(0); }
        Expect(f.At(3, true).age == Kind.Young && f.Waits(3, true), "beneath a tree a sapling waits, and cannot grow up");
        Expect(f.Fell(3, false) && f.At(3, false).kind == birch && !f.At(3, true).Here && f.S.places[3].logs == 2 && f.S.places[3].rich == 2, "when the tree is felled, what waited takes its place on richer soil");

        // The gale.
        Wood Autumns(Site site)
        {
            var x = Wood.Begin(1, 5);
            x.S.site = (int)site; x.S.years = 5; x.Can = p => p < Power.Pores;
            x.S.places[3].tree.Set(pine);
            var t = x.At(3, false);
            t.age = 2; t.parts = new[] { 5, 5, 5, 2 }; t.size = new[] { 18, 22, 18, 0 };
            Pass(x, 1000);
            return x;
        }
        var calm = Autumns(Site.Glade).S.places[3];
        var windy = Autumns(Site.Windy).S.places[3];
        Expect(calm.logs == 1 && calm.tree.parts[1] == 5 && calm.tree.Here, "one autumn gale leaves fallen wood, and the tree lives on");
        Expect(windy.logs == 4 && windy.tree.parts[1] == 1 && windy.tree.parts[0] == 1 && windy.tree.size[1] < 22 && windy.tree.Here, "in the windy corner a gale breaks branches every autumn but the first");
        Expect(Autumns(Site.Stony).HoldOf(calm) < Autumns(Site.Glade).HoldOf(calm), "stony ground holds less water");

        // A steward who saves, and advice about what is worth saving for.
        Wood Kept(int sugar, bool two)
        {
            var x = Wood.Begin(1, 5);
            x.S.years = 5; x.Can = p => p < Power.Pores; x.Steward = true; x.S.sugar = sugar;
            foreach (int i in two ? new[] { 3, 2 } : new[] { 3 })
            {
                x.S.places[i].open = true;
                x.S.places[i].tree.Set(pine);
                var t = x.At(i, false);
                t.age = 2; t.parts = new[] { 5, 5, 3, i == 3 ? 2 : 1 }; t.size = new[] { 18, 22, 9, 0 };
            }
            x.Tend(3, false);
            return x;
        }
        int third = Kept(0, false).GrowCost(Kept(0, false).At(3, false), Part.Trunk), first = Kept(0, true).GrowCost(Kept(0, true).At(2, false), Part.Trunk);
        var saves = Kept(third - 40, false);
        Pass(saves, 1);
        Expect(saves.At(3, false).Growths == 15 && saves.S.sugar > third - 40, "the steward buys nothing while he saves for a ring");
        var bought = Kept(third, false);
        bought.Day();
        Expect(bought.At(3, false).Rings == 3 && bought.At(3, false).Living == 13 && bought.S.offer == 1, "and pays for the ring as soon as he can");
        var waits = Kept(third, true);
        Expect(first < third && waits.NextRing(4) == 2, "the next ring is the one that costs least");
        waits.Day();
        Expect(waits.At(3, false).Growths == 15 && waits.At(2, false).Rings == 1, "he leaves enough for it, even where the tree is not in his care");
        var slow = Kept(0, false);
        int burns = slow.BurnOf(slow.At(3, false));
        slow.At(3, false).boons.Add(Boon.SlowHeart);
        Expect(burns > Boon.Spares && slow.BurnOf(slow.At(3, false)) == burns - Boon.Spares, $"a slow heart burns {Boon.Spares} less");
        slow.S.portent = Portent.ThinBark + 1;
        Expect(slow.GrowCost(slow.At(3, false), Part.Trunk) is var barked && Math.Abs(barked - third * 5 / 6.0) <= 1, "a thin bark costs a sixth less");

        // The storm, woods that stand, and the book.
        Pass(w, 1000);
        Expect(w.S.over && w.S.day == w.S.years * Wood.YearDays && w.S.years == Codex.FirstYears, "the first storm comes after three years");
        int earth = w.BlackEarth;
        Expect(c.WillStand && c.Fall() == earth && c.S.earth == earth && c.Wood == null && c.S.woods == 1 && c.S.standing == 1 && c.Goal == Goal.All[1], "a wood that has what its ground asks for stands for good, and the next ground lies open");
        c.S.earth = 500;
        Expect(c.WriteLeaf(Leaf.Seedbag) && c.S.earth == 500 - Leaf.All[Leaf.Seedbag].Prices[0] && !c.WriteLeaf(Leaf.Glade), "help is written at its price, and some only once enough woods stand");
        c.Begin(2);
        Expect(c.Wood.Site == Site.Stony && c.Wood.S.years == Codex.FirstYears + 1 && !c.WriteLeaf(Leaf.Dew), "the second wood lies on the stony bank, and nothing can be written while it grows");
        c.Wood.Sow(pine, c.Wood.S.places.FindIndex(p => p.open), false);
        Pass(c.Wood, 3);
        int ring1 = c.Wood.GrowCost(c.Wood.At(c.Wood.NextRing(3), false), Part.Trunk), daily = c.Wood.MadeToday - c.Wood.BurntToday;
        c.Wood.S.sugar = ring1 - 2 * daily;
        Expect(daily > 0 && c.WorthSaving() is var near && near.cost == ring1 && near.days == 2 && c.Wood.DaysTo(ring1) == 2, "a ring that is two days away is worth saving for");
        c.Wood.S.sugar = ring1;
        Expect(c.WorthSaving().place < 0, "and one that can be paid for needs no advice");
        foreach (var p in c.Wood.S.places) p.tree.Clear();
        c.Wood.S.made = 0;
        Pass(c.Wood, 1000);
        Expect(!c.WillStand && c.Fall() == Codex.StandingGives && c.S.standing == 1, "a wood without what is asked falls, and the ones that stand still send black earth");
        c.S.standing = Goal.All.Count;
        for (int l = 0; l < Leaf.All.Count; l++) while (c.WriteLeaf(l)) c.S.earth = 500;
        Expect(Leaf.All.Select((l, i) => c.S.leaves[i] == l.Prices.Length).All(x => x), "every kind of help can be written, as often as it has prices");
        c.S.survivor = pine;
        c.S.tries = 0;
        c.Begin(3);
        Expect(c.Wood.S.places.TrueForAll(p => p.rich == Codex.RichFrom), "once the last riddle is answered, a new wood begins on richer soil");
        Expect(c.Goal == null && !c.WillStand && c.Wood.OpenPlaces == 2 && c.Wood.At(3, false).age == Kind.Young && c.Wood.S.offer == 0 && c.Wood.S.sugar > 80, "when all stand the player can go on, with all of that help");
        Expect(new Codex(new CodexState { leaves = null, wood = null, growing = true }).S.leaves.Length == Leaf.All.Count, "a damaged save still opens");
        var again = new Codex(c.S);
        Expect(again.Wood != null && again.Wood.S.sugar == c.Wood.S.sugar && again.Wood.Choices == 4, "a saved wood goes on where it was");

        // Never stuck: whatever is grown, sugar still comes in over a year.
        var poor = Wood.Begin(1, 11);
        poor.Sow(pine, 3, false);
        poor.At(3, false).size = new[] { 2, 60, 60, 0 };
        poor.S.sugar = 0;
        Pass(poor, 20);
        Expect(poor.S.sugar > 0, "even a badly grown tree makes some sugar in a year");
    }
}
