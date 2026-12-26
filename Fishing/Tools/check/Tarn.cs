using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>The second water: its shape, its fish, the way there, and that nothing gets mixed up with the lake.</summary>
static partial class Program
{
    const int Up = 1 << 16;

    static void Tarn()
    {
        string Shape() => string.Join(" ", Enumerable.Range(0, 40).Select(i => Lake.Ground(-90 + i * 4.7f, 60 - i * 3.1f).ToString("0.000"))) + Lake.DockStart + Lake.DockLength + Lake.Snags.Length + Lake.Haunts.Length + Lake.Name;
        Lake.Go(0); string before = Shape(); Lake.Go(1);
        float deepest = 0, wide = 0, high = 0, step = 0; int wet = 0; for (float x = -60; x < 60; x += 0.5f) for (float z = -45; z < 45; z += 0.5f) { float d = Lake.Depth(x, z); if (d > 0) { wet++; deepest = Math.Max(deepest, d); wide = Math.Max(wide, Math.Abs(x)); high = Math.Max(high, Math.Abs(z)); step = Math.Max(step, Math.Abs(d - Lake.Depth(x + 0.5f, z))); } }
        if (Wide) for (float z = 48; z > -62; z -= 3) { string row = ""; for (float x = -62; x < 62; x += 1.5f) { float g = Lake.Ground(x, z); row += Lake.Snags.Any(s => Math.Abs(s.X - x) < 0.8f && Math.Abs(s.Z - z) < 1.5f) ? 'T' : g > 0 ? g < 0.8f ? '.' : g < 3 ? ':' : '^' : Lake.Weed(x, z) > 0.5f ? 'w' : (char)('0' + Math.Min(9, (int)-g)); } Console.WriteLine(row); }
        Check(wet * 0.25f > 2500 && wet * 0.25f < 5500 && deepest > 6 && deepest < 8.5f, $"the tarn: {wet * 0.25f:0} square metres, {wide * 2:0} by {high * 2:0} metres, {deepest:0.0} m deep");
        var end = Lake.DockStart + Lake.DockDir * (Lake.DockLength - 1); float floor = Lake.Ground(end.X, end.Y); var off = end + Lake.DockDir * 5; var side = new Vector2(Lake.DockDir.Y, -Lake.DockDir.X);
        Check(floor > 0.2f && floor < 1 && Lake.Depth(off) > 1.5f && Lake.Depth(end + side * 5) > 0.7f && Lake.Depth(end - side * 5) > 0.7f, $"at the end of the granite one stands {floor:0.0} m above the water, and 5 m ahead it is {Lake.Depth(off):0.0} m deep, beside it {Lake.Depth(end + side * 5):0.0} and {Lake.Depth(end - side * 5):0.0}");
        bool walk = true; for (float a = 0; a < Lake.DockLength - 0.5f; a += 0.25f) { var p = Lake.DockStart + Lake.DockDir * a; walk &= Lake.Ground(p.X, p.Y) > 0.15f && Lake.Ground(p.X, p.Y) < 1.6f; } Check(walk, "the way onto the granite is dry and not steep");

        var sky = new Sky(5, true); var low = new Sky(5); var noon = sky.At(36); Check(sky.Water(36, 6, 0.3f, noon) is > 10 and < 16 && sky.Water(36, 7, 6.5f, noon) < 6.5f && sky.Water(36, 6, 0.3f, noon) < low.Water(36, 6, 0.3f, low.At(36)) - 3, $"the tarn is cold: {sky.Water(36, 6, 0.3f, noon):0.0} degrees at the top at noon, {sky.Water(36, 7, 6.5f, noon):0.0} at the bottom; the lake {low.Water(36, 6, 0.3f, low.At(36)):0.0}");
        var w = new World(3 | Up, 30); Check(w.Shoals.All.All(s => s.Kind.Water == 1) && w.Shoals.All.Select(s => s.Kind).Distinct().Count() == 4, $"{w.Shoals.All.Count} shoals and old ones, all of the four kinds of the tarn"); for (int i = 0; i < 600 * 4; i++) w.Step(0.25f); Check(w.Shoals.All.All(s => Lake.Depth(s.At) > 0.2f), "after ten minutes they are all still in the water");
        var olds = w.Shoals.All.Where(s => s.Old).ToList(); foreach (var s in olds) Console.WriteLine($"      {s.Called}, a {s.Kind.Name.ToLowerInvariant()} of {(s.Fish.Count > 0 ? s.Fish[0] : 0):0.00} kg, {s.Where}, {Lore.When(s.Hour)}, {Lore.BaitWord((int)s.Loves)}"); Check(olds.Count == 6 && olds.All(s => s.Where != null && s.Number >= 1000) && olds.Select(s => s.Home).Distinct().Count() == 6, "six old fish, each with a place of its own");

        // Four kinds, four ways: somebody who knows how, from the granite and along the shore.
        List<Tally> With(string leader, string hook, Bait bait, float deep) => Enumerable.Range(1, 60).AsParallel().Select(seed => Go(Trip(seed | Up, 24 + new[] { 6.0, 10, 15, 19.5 }[seed % 4], "rod_alder", "reel_pebble", "line_16", leader, hook, "float_quill", bait, deep), off, 900, 0.45f, 0.6f, new Rand((ulong)seed))).ToList();
        void Tell(string what, List<Tally> l) { float hours = l.Sum(t => t.Seconds) / 3600; Console.WriteLine($"      {what,-34} an hour: {l.Sum(t => t.Bites) / hours:0} bites, {l.Sum(t => t.Landed) / hours:0.0} landed, ${l.Sum(t => t.Money) / hours:0}; {string.Join(", ", l.SelectMany(t => t.By).GroupBy(p => p.Key).OrderByDescending(g => g.Sum(p => p.Value)).Select(g => $"{g.Key} {g.Sum(p => p.Value)}"))}"); }
        var tries = new[] { ("red worm at 1.2 m, hook 12", With("line_12", "hook_12", Bait.RedWorm, 1.2f)), ("cricket at 0.7 m, hook 12, thin", With("line_10", "hook_12", Bait.Cricket, 0.7f)), ("maggot at the bottom, hook 16", With("line_12", "hook_16", Bait.Maggot, Lake.Depth(off) - 0.06f)), ("corn at 1 m, hook 8", With("line_16", "hook_8", Bait.Corn, 1)) };
        foreach (var (what, l) in tries) Tell(what, l); float Bites(List<Tally> l) => l.Sum(t => t.Bites) / (l.Sum(t => t.Seconds) / 3600); int Of(string kind) => tries.Sum(t => t.Item2.Sum(q => q.By.TryGetValue(kind, out int n) ? n : 0));
        Check(Bites(tries[0].Item2) is > 25 and < 110 && Bites(tries[3].Item2) < 0.6f * Bites(tries[0].Item2), "worms bring bites, and corn few"); Check(new[] { "brook", "golden", "grayling", "whitefish" }.All(k => Of(k) > 0), $"every kind can be caught from the granite: brook {Of("brook")}, golden {Of("golden")}, grayling {Of("grayling")}, whitefish {Of("whitefish")}");
        var lure = Enumerable.Range(1, 12).AsParallel().Select(seed => Spin(seed | Up, 24 + new[] { 6.0, 10, 15, 19.5 }[seed % 4], "lure_spinner", Right, -2.4f + seed * 0.4f, -1.8f + seed * 0.4f, 900)).ToList(); Tell("spinner along the shore", lure); Check(Bites(lure) is > 12 and < 110, "a spinner works here, too");

        Lake.Go(0); float Dollars(List<Tally> l) => l.Sum(t => t.Money) / (l.Sum(t => t.Seconds) / 3600); var lake = Enumerable.Range(1, 60).AsParallel().Select(seed => Go(Trip(seed, 24 + new[] { 6.0, 10, 15, 19.5 }[seed % 4], "rod_alder", "reel_pebble", "line_16", "line_12", "hook_12", "float_quill", Bait.RedWorm, Lake.Depth(ByDock) - 0.3f), ByDock, 900, 0.45f, 0.6f, new Rand((ulong)seed))).ToList(); Tell("the same at the lake, red worm", lake);
        float best = Dollars(tries[1].Item2); Check(Dollars(tries[0].Item2) > 0.8f * Dollars(lake) && best > Dollars(lake) && best < 2.2f * Dollars(lake), $"the tarn pays a little better than the lake: ${Dollars(tries[0].Item2):0} and ${best:0} against ${Dollars(lake):0}");

        // The way up and down again, with a fish in the net, a mark, and an old one that was kept.
        Lake.Go(0); var save = Save.New(3); save.Hours = 30; var world = save.Wake(); save.DayBegins(1); Check(save.Orders.All(o => Species.Find(o.Kind).Water == 0), "without the pass the lodge asks only for fish of the lake"); var carp = world.Shoals.All.Find(s => s.Old && s.Kind.Id == "carp");
        save.Learn(world, carp, Clue.Place); save.Pass = true; world.Hours = 40; var up = save.Travel(world, 1); Check(Lake.High && up.Water == 1 && up.Hours == 42 && Lake.Name == "Marten Tarn", "two hours later one is at Marten Tarn");
        save.DayBegins(2); Check(save.Orders.Count == 6 && save.Asked.Count == 3 && Enumerable.Range(2, 40).All(d => { save.DayBegins(d); return save.Orders.All(o => o.At is 0 or 1) && new[] { 0, 1 }.All(at => save.Orders.Count(o => o.At == at && Species.Find(o.Kind).Water == at) == 2 && save.Orders.Count(o => o.At == at) == 3); }), "with the pass each of the two shops asks for two fish of its own water and one of the other");
        { save.DayBegins(2); int there = save.Water; save.Water = 1 - there; var far = save.Asked[0]; save.Water = there; var c = new Catch { Kind = far.Kind, Weight = far.AtLeast * 1.01f }; bool here = save.Asked.Exists(o => o.Kind == c.Kind && c.Weight >= o.AtLeast); float tin = save.Money; save.Net.Add(c); save.Sell(c); Check(here || far.Done == 0, "an order counts only at the shop that asked"); save.Money = tin; } var old = up.Shoals.All.Find(s => s.Old); save.Learn(up, old, Clue.Hour); Check(save.Tales.Count == 2 && save.Tales[0].Lake != save.Tales[1].Lake, "the journal keeps the old fish of both waters apart");
        var back = save.Travel(up, 0); Check(!Lake.High && back.Water == 0 && back.Hours == 44 && back.Shoals.All.Find(s => s.Old && s.Kind.Id == "carp").Called == carp.Called, "and back at the lake the same old carp is there"); Check(Shape() == before, "the lake is as it was before");
        var board = Board.Of(3 | Up, 4, 2); Check(Species.All.Where(k => board.Takes(k.Id)).All(k => k.Water == 1) && Enumerable.Range(0, 40).All(d => Species.All.Where(k => Board.Of(3, d, 2).Takes(k.Id)).All(k => k.Water == 0)), $"friends at the tarn are asked for {board.Word}, and at the lake for its own fish"); Lake.Go(77); Check(Lake.Water == 0, "a water that does not exist is the lake");
    }

    static bool Wide;
}
