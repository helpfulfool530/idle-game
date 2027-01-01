using System;
using System.Collections.Generic;
using System.Linq;
using Fishing.Core;

/// <summary>
/// What the rewards are to feel like, in numbers, and whether the careers of the simulated anglers keep to it. Dave's wish behind them: one can play for a very long time
/// and still earn something that means something, there is always something to buy that keeps it interesting, and the special things have to be played for.
/// </summary>
static partial class Program
{
    static readonly int[] Marks = { 1, 3, 6, 10, 15, 20, 30, 40, 60, 80, 100, 120 };
    static float Mean(float[] a, int from, int to) => a.Skip(from).Take(Math.Min(to, a.Length) - from).DefaultIfEmpty(0).Average();

    /// <summary>The ids of what a water has to offer, on its shelf or in its case.</summary>
    static HashSet<string> Offers(int water, bool inCase) { var ids = Durables.Where(w => w.Price > 0 && SoldAt(w, water) && InCase(w) == inCase && w.Id != "float_reed" && w.Id != "float_quill" && w.Id != "lure_spinner" && w.Id != "lure_midge" && w.Id != "sink_30" && w.Id != "sink_90").Select(w => w.Id).ToHashSet(); ids.UnionWith(Shop.Gear.Where(g => g.SoldAt(water) && g.Case == inCase).Select(g => g.Id)); if (inCase) { if (water == 0) ids.UnionWith(new[] { "own boat", "sounder" }); } return ids; }
    static bool Goes(Life l, int water) => water == 0 ? l.Who != "tarn only" : water == 1 ? l.Who != "lake only" : l.Who is "careful" or "careless" or "all waters";
    /// <summary>When the last of some things was bought, or nothing.</summary>
    static double All(Life l, IEnumerable<string> ids) { double last = 0; foreach (string id in ids) { var e = l.Events.Find(x => x.What == "item" && x.Id == id); if (e == null) return double.NaN; last = Math.Max(last, e.At); } return last; }
    static IEnumerable<string> Wanted(Life l) => Enumerable.Range(0, 3).Where(w => Goes(l, w)).SelectMany(w => Offers(w, false).Concat(Offers(w, true))).Distinct();
    /// <summary>The longest time without anything new between two hours, and where it began.</summary>
    static (double Long, double At) Dull(Life l, double from, double to, Func<Event, bool> counts = null) { double last = from, longest = 0, at = from; foreach (var e in l.Events.Where(e => e.At >= from && e.At < to && (counts == null || counts(e))).OrderBy(e => e.At).Select(e => e.At).Append(to)) { if (e - last > longest) { longest = e - last; at = last; } last = e; } return (longest, at); }
    static string Hours(IEnumerable<double> l) { var a = l.ToList(); var had = a.Where(x => !double.IsNaN(x)).ToList(); return had.Count == 0 ? "never" : $"{had.Min():0.0}-{had.Max():0.0} h" + (had.Count < a.Count ? $" ({a.Count - had.Count} of {a.Count} not)" : ""); }

    /// <summary>What happened, for people to read.</summary>
    static void Tell(List<Life> all, bool whole)
    {
        int hours = all[0].Earned.Length; var marks = Marks.Where(m => m <= hours).ToArray(); int From(int i) => i == 0 ? 0 : marks[i - 1]; Console.WriteLine($"\nearned an hour, up to hour  {string.Join("", marks.Select(m => $"{m,6}"))}   costs   left"); foreach (var g in all.GroupBy(l => l.Who)) Console.WriteLine($"{g.Key,-27} {string.Join("", marks.Select((m, i) => $"{g.Average(l => Mean(l.Earned, From(i), m)),6:0}"))}   {g.Sum(l => l.Costs.Sum()) / g.Sum(l => l.Earned.Sum()) * 100,4:0}% {g.Average(l => l.Left),6:0}");
        foreach (var (name, part) in new (string, Func<Life, float[]>)[] { ("  of it by orders", l => l.Orders), ("  of it by old fish", l => l.Olds), ("costs", l => l.Costs) }) Console.WriteLine($"{name,-27} {string.Join("", marks.Select((m, i) => $"{all.Average(l => Mean(part(l), From(i), m)),6:0}"))}");
        foreach (var g in all.GroupBy(l => l.Who)) { Console.WriteLine($"\n{g.Key,-12} first rod or reel {string.Join(" ", g.Select(l => $"{l.FirstWorth * 60:0}"))} min | shelf {Hours(g.Select(l => All(l, Offers(g.Key == "tarn only" ? 1 : 0, false))))} | first of the case {Hours(g.Select(FirstCase))} | everything {Hours(g.Select(l => All(l, Wanted(l))))} | dull {string.Join(" ", g.Select(l => { var a = Dull(l, 0, Math.Min(40, hours)); var b = Dull(l, 40, hours); return $"{a.Long:0.0}@{a.At:0}/{b.Long:0.0}@{b.At:0}"; }))}"); var one = g.First(); Console.WriteLine($"  lake {one.Seed}: " + string.Join(", ", one.Events.Where(e => e.What is "item" or "standing").OrderBy(e => e.At).Select(e => $"{e.At:0.0} {Short(e.Id)}")) + "\n  each spent " + string.Join(", ", g.SelectMany(x => x.Spent).GroupBy(p => p.Key).Select(p => $"{p.Key} ${p.Sum(x => x.Value) / g.Count():0}")) + $"; lost {g.Average(x => x.Lost):0}, line run out {g.Average(x => x.Spooled):0}, rods broken {g.Average(x => x.RodBroke):0.0}, reels {g.Average(x => x.ReelBroke):0.0}, stuck {g.Sum(x => x.Stuck)}, given worms {g.Average(x => x.Wormless):0.0}, hunts {g.Average(x => x.Hunts):0}, old fish {g.Average(x => x.Met):0}"); }
        if (!whole) return; Console.WriteLine("\nway of fishing              $ an hour  fish an hour   hours"); foreach (var g in all.SelectMany(l => l.By).GroupBy(p => p.Key).OrderByDescending(g => g.Sum(p => p.Value[0]) / g.Sum(p => p.Value[1]))) { float t = g.Sum(p => p.Value[1]); Console.WriteLine($"{g.Key,-26} {g.Sum(p => p.Value[0]) / t,8:0} {g.Sum(p => p.Value[2]) / t,12:0} {t / all.Count,9:0.0}"); }
    }
    static float CostOf(string id) => id == "river" ? Save.RiverCosts : id == "own boat" ? Save.BoatCosts : id == "sounder" ? Save.SounderCosts : Durables.Concat(Shop.Gear).FirstOrDefault(w => w.Id == id).Price;
    static string Short(string id) => (Durables.Concat(Shop.Gear).FirstOrDefault(w => w.Id == id)?.Name ?? id).Split(' ')[0];
    static double FirstCase(Life l) { var ids = Offers(0, true).Concat(Offers(1, true)).Concat(Offers(2, true)).ToHashSet(); return l.Bought.Where(e => ids.Contains(e.Id)).Select(e => e.At).DefaultIfEmpty(double.NaN).Min(); }

    /// <summary>
    /// The targets, one line each. A line counts how many of the careers keep to it. It holds when four of five do and the middle one does: luck may spoil one evening, but not the plan.
    /// </summary>
    static void Targets(List<Life> all)
    {
        int hours = all[0].Earned.Length; Console.WriteLine($"\nTargets, {all.Count} careers of {hours} hours"); if (hours < 120) { Console.WriteLine("(They are judged from 120 hours on.)"); return; }
        void Each(string what, IEnumerable<Life> of, Func<Life, double> value, double least, double most, string unit = "h", double share = 0.8)
        {
            var v = of.Select(l => (Life: l, V: value(l))).ToList(); int good = v.Count(x => x.V >= least && x.V <= most); var had = v.Where(x => !double.IsNaN(x.V)).Select(x => x.V).OrderBy(x => x).ToList(); double mid = had.Count == 0 ? double.NaN : had[had.Count / 2];
            Check(good >= v.Count * share - 0.001 && mid >= least && mid <= most, $"{what}: {(had.Count == 0 ? "never" : $"{had[0]:0.0} to {had[^1]:0.0} {unit}, middle {mid:0.0}")}{(had.Count < v.Count ? $", {v.Count - had.Count} never" : "")}; wanted {least:0.#} to {most:0.#}; {good} of {v.Count} keep to it" + (good < v.Count ? "; not: " + string.Join(", ", v.Where(x => !(x.V >= least && x.V <= most)).GroupBy(x => x.Life.Who).Select(g => $"{g.Key} {string.Join("/", g.Select(x => double.IsNaN(x.V) ? "never" : $"{x.V:0.0}"))}")) : ""));
        }
        var both = all.Where(l => Goes(l, 0) && Goes(l, 1)).ToList(); var three = both.Where(l => Goes(l, 2)).ToList(); var two = both.Where(l => !Goes(l, 2)).ToList(); var wise = all.Where(l => l.Who == "careful").ToList();
        double First(Life l) => Math.Max(0, l.FirstWorth) * 60; int Home(Life l) => Goes(l, 0) ? 0 : 1; bool Cased(string id) => Offers(0, true).Contains(id) || Offers(1, true).Contains(id) || Offers(2, true).Contains(id);
        double Steps(Life l) { var at = l.Bought.Where(e => Cased(e.Id)).Select(e => e.At).OrderBy(x => x).ToList(); return at.Count < 2 ? double.NaN : (at[^1] - at[0]) / (at.Count - 1); }
        // How long one saves for something: its price by what is left of an hour around the time when it was bought.
        double Saves(Life l, string id) { var e = l.Events.Find(x => x.What == "item" && x.Id == id); if (e == null) return double.NaN; int to = Math.Min(hours, (int)e.At + 1), from = Math.Max(0, to - 20); return e.Value / Math.Max(1, Mean(l.Earned, from, to) - Mean(l.Costs, from, to)); }
        double Next(Life l) { var at = l.Bought.Where(e => e.At < 10 && e.Value > 5).Select(e => e.At).OrderBy(x => x).ToList(); return at.Count < 2 ? double.NaN : (at[^1] - at[0]) / (at.Count - 1) * 60; }
        double Around(IEnumerable<Life> of, int hour) => of.Average(l => Mean(l.Earned, hour - 10, Math.Min(hours, hour + 10))); double Poor(Life l) => Mean(l.Earned, 0, 3); double Rich(Life l) => Mean(l.Earned, hours - 60, hours);

        Each("money for the first rod or reel", all, First, 0, 60, "min"); double start = all.Average(First); Check(start is > 18 and < 36, $"on the average that takes {start:0} min; wanted 20 to 30"); Each("something useful to buy in the first ten hours, every", all, Next, 20, 60, "min");
        Each("common shelf complete", all, l => All(l, Offers(Home(l), false)), 6, 12); Each("first thing out of the case", all, FirstCase, 5, 9); Each("then another one every", both, Steps, 3, 8); { string dearest = Offers(0, true).OrderByDescending(CostOf).First(); Each($"the dearest, {Short(dearest)}, hours of saving for it", all.Where(l => Goes(l, 0)), l => Saves(l, dearest), 10, 26); } Each("a boat of one's own", all.Where(l => Goes(l, 0)), l => All(l, new[] { "own boat" }), 38, 68);
        if (two.Count > 0) Each("everything at both waters, for who does not know the river", two, l => All(l, Wanted(l)), 80, 120, "h", 0.9);
        if (three.Count > 0)
        {
            Each("the river is reached", three, l => All(l, new[] { "river" }), 10, 18); Each("the last new kind of fish", three, l => l.Events.Where(e => e.What == "kind").Max(e => e.At), 40, 999); if (hours >= 160) Each("everything at all three waters", three, l => All(l, Wanted(l)), 120, 160, "h", 0.9);
            Each("of the time after hour 40 so much is spent at the lake and the tarn", three, l => (l.Later[0] + l.Later[1]) / l.Later.Sum() * 100, 25, 75, "%"); Each("the river pays, against the other two", three, l => { float There(bool river) { var q = l.By.Where(p => p.Key != "old fish" && p.Key.StartsWith("river") == river).ToList(); return q.Sum(p => p.Value[0]) / Math.Max(0.1f, q.Sum(p => p.Value[1])); } return There(true) / There(false); }, 0.9, 1.7, "times");
        } Each("everything at the tarn, for who stays there", all.Where(l => !Goes(l, 0)), l => All(l, Wanted(l)), 40, 90); { double first = all.Sum(l => l.Costs[0]) / all.Sum(l => l.Earned[0]) * 100; Check(first <= 20, $"the first hour costs {first:0} % of what it brings; wanted at most 20"); } Each("share of the costs, the careful one", wise, l => l.Costs.Sum() / l.Earned.Sum() * 100, 0, 20, "%", 1); Each("earned an hour, the second half against the first three hours", all, l => Rich(l) / Poor(l), 3, 8, "times"); double grown = Around(all, 100) / Around(all, 20); Check(grown is > 1.2 and < 1.8, $"from hour 20 to hour 100 it grows {grown:0.00} times, from ${Around(all, 20):0} to ${Around(all, 100):0}; wanted a third to two thirds more, since a second rod really brings its half");
        // An old fish in the net counts each time: the second time it goes to the kitchen, and another one takes its place.
        Each("longest time without anything new, up to hour 40", all, l => Dull(l, 0, 40).Long, 0, 3, "h", 0.9); Each("and after that", all, l => Dull(l, 40, hours).Long, 0, 4); { bool FirstTime(Event e) => e.What != "old fish again"; Console.WriteLine($"      where only the first meeting with an old fish counts: {all.Average(l => Dull(l, 0, 40, FirstTime).Long):0.0} h up to hour 40 and {all.Average(l => Dull(l, 40, hours, FirstTime).Long):0.0} h after, on the average"); }
        Check(all.All(l => l.Stuck == 0), $"nobody was ever stuck without money ({all.Sum(l => l.Stuck)} times)"); Each("dearest loss beside hook and leader, without a broken rod or reel", all, l => l.DearLoss, 0, 0.5, "$", 1);
    }

    /// <summary>What does not need a career to be seen: the shelves, somebody who has nothing left, and that the game itself still has neither prices nor locks.</summary>
    static void Shelves()
    {
        Console.WriteLine("\nThe shelves"); foreach (int water in new[] { 0, 1, 2 }) foreach (bool inCase in new[] { false, true }) Console.WriteLine($"  {(water == 0 ? "the hut" : water == 1 ? "the packer" : "the landing")}, {(inCase ? "case " : "shelf")}: " + string.Join(", ", Durables.Where(w => w.Price > 0 && w.Case == inCase && w.SoldAt(water)).OrderBy(w => w.Price).Select(w => $"{w.Name} ${w.Price:0.##}")));
        Check(Durables.All(w => w.Rank == 0), "no tackle asks for a standing"); Check(Durables.Where(w => !w.Case).Sum(w => w.Price) < 620, $"all of the common shelf together costs ${Durables.Where(w => !w.Case).Sum(w => w.Price):0}, wanted less than $620");
        Check(Durables.Where(w => w.Case).Min(w => w.Price) >= Durables.Where(w => !w.Case).Max(w => w.Price), "nothing in the case is cheaper than what is on the shelf"); foreach (int water in new[] { 0, 1, 2 }) foreach (Way way in Enum.GetValues(typeof(Way))) Check(Shop.Rods.Any(o => o.Way == way && !o.Case && o.SoldAt(water)), $"the shelf {(water == 0 ? "at the lake" : water == 1 ? "at the tarn" : "at the river")} has a rod for {way}");

        // Somebody with worn first tackle, an empty box and no money, on five lakes.
        for (int seed = 1; seed <= 5; seed++)
        {
            Prices.On = Locks.On = true; var save = Save.New(seed); save.Money = 0; save.Box.Clear(); save.Rods[0].Guides = 0.9f; save.Reels[0].Gears = 0.8f; save.Hours = 5.5; var world = save.Wake(); var r = new Rand((ulong)seed); float got = 0; int landed = 0, day = 0;
            float goal = Shop.Reels.Where(q => q.Price > 0).Min(q => q.Price); void Need(string id, int n, float price) { if (save.Has(id) < 1 && save.Money >= price) { save.Money -= price; save.Add(id, n); } }
            for (; day < 12 && save.Money < goal; day++)
            {
                save.DayBegins(Sky.Day(world.Hours)); Need("bait_RedWorm", Shop.Baits[0].Pieces, Shop.Baits[0].Price); if (!Shop.Hooks.Any(h => save.Has(h.Id) > 0)) Need("hook_12", 5, 2); if (!Shop.Lines.Any(l => save.Has(l.Id) > 0)) Need("line_12", 1, Shop.Find(Shop.Lines, "line_12").LeaderPrice); if (!Shop.Lines.Any(l => save.Has(l.Id) > 0) || !Shop.Hooks.Any(h => save.Has(h.Id) > 0)) break; Need("float_quill", 1, 3.5f); if (save.Has("bait_RedWorm") < 1 || save.Has("float_quill") + save.Has("float_reed") < 1) break; var hook = Shop.Hooks.First(h => save.Has(h.Id) > 0).Id; var plan = Plans[0].Clone(); plan.Hook = hook; plan.Leader = Shop.Lines.First(l => save.Has(l.Id) > 0).Id;
                int left = save.Has("bait_RedWorm"); var did = Fish(plan, world, save.Rods[0], save.Reels[0], new Manner { React = 0.8f, Share = 0.7f, Hand = Hand.Beginner }, Math.Min(900, left * 35), seed * 100 + day, r, false, null, (t, at) => { landed++; got += save.Landed(t.InHand, world, t.From); save.Keep(t.InHand, world, t.From); got += save.Sell(t.InHand); });
                save.Add("bait_RedWorm", -Math.Min(left, did.Baits)); if (did.Hooks > 0) save.Add(hook, -Math.Min(did.Hooks, save.Has(hook))); if (did.Leaders > 0) save.Add(plan.Leader, -Math.Min(did.Leaders, save.Has(plan.Leader))); world.Pass(((5 - world.Hours % 24) % 24 + 24) % 24);
            }
            Check(save.Money >= goal, $"lake {seed}: with nothing but the first rod and no money, {landed} fish bring ${got:0} in {day} mornings, enough for the first new reel");
        }
        Check(OffAtFirst.Prices && OffAtFirst.Locks, "in the game itself prices and locks are still off");
    }
    /// <summary>Whether the two switches were off before the checks turned them on.</summary>
    static (bool Prices, bool Locks) OffAtFirst;
}
