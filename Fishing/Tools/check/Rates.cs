using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>What an hour of each way of fishing brings, at both waters and with three grades of tackle. It is what prices and the values of fish are weighed with.</summary>
static partial class Program
{
    /// <summary>One way to spend a quarter of an hour.</summary>
    sealed class Plan
    {
        public string Name, Leader, Hook = "hook_12", Float = "float_quill", Lure, Needs; public Way Way; public Bait Bait; public float Reach = 12, Up; public bool Feeds, Tarn, Snags, Lilies, Boat, River;
        /// <summary>For the river: where along it, how far across, and how far above the bed the bait goes.</summary>
        public float[] Xs = { 0 }; public float N, Over = 0.3f; public string Sinker;
        public int Water => River ? 2 : Tarn ? 1 : 0;
        public Plan Clone() => (Plan)MemberwiseClone();
    }

    static readonly Plan[] Plans =
    {
        new Plan { Name = "worm by the dock", Leader = "line_12", Hook = "hook_12", Bait = Bait.RedWorm },
        new Plan { Name = "maggot, half deep", Leader = "line_12", Hook = "hook_16", Bait = Bait.Maggot, Up = 1.2f, Float = "float_reed" },
        new Plan { Name = "cricket near the top", Leader = "line_12", Bait = Bait.Cricket, Up = 0.7f },
        new Plan { Name = "corn on the bottom", Leader = "line_18", Hook = "hook_8", Bait = Bait.Corn, Feeds = true },
        new Plan { Name = "crawler by a tree", Leader = "line_18", Hook = "hook_8", Bait = Bait.Nightcrawler, Snags = true },
        new Plan { Name = "salmon egg, deep", Leader = "line_14", Hook = "hook_10", Bait = Bait.SalmonEgg, Up = 4, Reach = 17, Float = "float_waggler" },
        new Plan { Name = "bread, half deep", Leader = "line_16", Hook = "hook_10", Bait = Bait.Bread, Up = 1 },
        new Plan { Name = "corn in Lily Bay", Leader = "strong", Hook = "hook_6", Bait = Bait.Corn, Feeds = true, Lilies = true, Float = "float_cork", Needs = "rod_kodiak" },
        new Plan { Name = "midge jig", Way = Way.Spin, Lure = "lure_midge" }, new Plan { Name = "spinner", Way = Way.Spin, Lure = "lure_spinner" }, new Plan { Name = "jig", Way = Way.Spin, Lure = "lure_jig" },
        new Plan { Name = "spoon", Way = Way.Spin, Lure = "lure_spoon" }, new Plan { Name = "plug", Way = Way.Spin, Lure = "lure_plug" }, new Plan { Name = "popper", Way = Way.Spin, Lure = "lure_popper" },
        new Plan { Name = "feeder with worms", Way = Way.Bottom, Leader = "line_16", Hook = "hook_10", Bait = Bait.RedWorm, Reach = 26, Feeds = true }, new Plan { Name = "feeder with crawlers", Way = Way.Bottom, Leader = "line_20", Hook = "hook_6", Bait = Bait.Nightcrawler, Reach = 26, Feeds = true },
        new Plan { Name = "feeder with boilies", Way = Way.Bottom, Leader = "strong", Hook = "hook_6", Bait = Bait.Boilie, Reach = 16, Feeds = true },
        new Plan { Name = "tarn, cricket", Leader = "line_10", Bait = Bait.Cricket, Up = 0.7f, Tarn = true }, new Plan { Name = "tarn, maggot, deep", Leader = "line_12", Hook = "hook_16", Bait = Bait.Maggot, Tarn = true, Float = "float_reed" }, new Plan { Name = "tarn, worm", Leader = "line_12", Bait = Bait.RedWorm, Up = 1.4f, Tarn = true },
        new Plan { Name = "tarn, salmon egg", Leader = "line_12", Hook = "hook_12", Bait = Bait.SalmonEgg, Up = 3, Tarn = true }, new Plan { Name = "tarn, spinner", Way = Way.Spin, Lure = "lure_spinner", Tarn = true }, new Plan { Name = "tarn, midge jig", Way = Way.Spin, Lure = "lure_midge", Tarn = true }, new Plan { Name = "tarn, spoon", Way = Way.Spin, Lure = "lure_spoon", Tarn = true },
        new Plan { Name = "tarn, feeder, worms", Way = Way.Bottom, Leader = "line_14", Hook = "hook_12", Bait = Bait.RedWorm, Reach = 16, Feeds = true, Tarn = true }, new Plan { Name = "tarn, feeder, eggs", Way = Way.Bottom, Leader = "line_14", Hook = "hook_12", Bait = Bait.SalmonEgg, Reach = 20, Feeds = true, Tarn = true },
        // The two flies out of the tying box, behind a clear bubble.
        new Plan { Name = "tarn, nymph", Way = Way.Spin, Lure = "lure_nymph", Tarn = true }, new Plan { Name = "tarn, sedge", Way = Way.Spin, Lure = "lure_sedge", Tarn = true }, new Plan { Name = "nymph", Way = Way.Spin, Lure = "lure_nymph" }, new Plan { Name = "sedge", Way = Way.Spin, Lure = "lure_sedge" },
        // From the boat: out over the deep, and wherever it is best. A fifth of the time goes to rowing.
        new Plan { Name = "salmon egg from the boat", Leader = "line_16", Hook = "hook_10", Bait = Bait.SalmonEgg, Up = 4.2f, Boat = true, Float = "float_waggler" }, new Plan { Name = "feeder from the boat", Way = Way.Bottom, Leader = "line_22", Hook = "hook_8", Bait = Bait.Nightcrawler, Feeds = true, Boat = true },
        new Plan { Name = "plug from the boat", Way = Way.Spin, Lure = "lure_plug", Boat = true },
        // Down at the river: with the current, across it, and on the floor of the pools.
        new Plan { Name = "river, worm along the bank", Leader = "line_12", Hook = "hook_12", Bait = Bait.RedWorm, Float = "float_reed", River = true, Xs = new[] { 88f, -112, 60, 2 }, N = -5, Over = 0.15f },
        new Plan { Name = "river, maggot in the slack", Leader = "line_12", Hook = "hook_16", Bait = Bait.Maggot, River = true, Xs = new[] { -64f, 128 }, N = -7, Over = 0.08f },
        new Plan { Name = "river, roe through the run", Leader = "line_18", Hook = "hook_6", Bait = Bait.Roe, Float = "float_drift", River = true, Xs = new[] { -112f, -100, 92, 80 }, N = 1 },
        new Plan { Name = "river, roe at the tail-out", Leader = "line_18", Hook = "hook_6", Bait = Bait.Roe, Float = "float_drift", River = true, Xs = new[] { -6f, 2, 168 }, N = 1, Over = 0.25f },
        new Plan { Name = "river, roe in the pool", Leader = "line_20", Hook = "hook_4", Bait = Bait.Roe, Float = "float_steel", River = true, Xs = new[] { -72f, -50, 120 }, N = 1, Over = 0.5f },
        new Plan { Name = "river, shrimp, long drift", Leader = "line_25", Hook = "hook_2", Bait = Bait.Shrimp, Float = "float_steel", Needs = "rod_meander", River = true, Xs = new[] { -112f, -78, 92, 118 }, N = 2 },
        new Plan { Name = "river, roe on split shot", Way = Way.Bottom, Leader = "line_18", Hook = "hook_6", Bait = Bait.Roe, Sinker = "sink_12", River = true, Xs = new[] { -112f, -90, 84, 100, -4 }, N = 1 },
        new Plan { Name = "river, crawler in the pool", Way = Way.Bottom, Leader = "line_22", Hook = "hook_4", Bait = Bait.Nightcrawler, Sinker = "sink_30", River = true, Xs = new[] { -46f, 146 }, N = 1 },
        new Plan { Name = "river, smelt for sturgeon", Way = Way.Bottom, Leader = "strong", Hook = "hook_7_0", Bait = Bait.Smelt, Sinker = "sink_180", Needs = "rod_anvil", River = true, Xs = new[] { -48f, -40, 146 }, N = 3 },
        new Plan { Name = "river, swinging spinner", Way = Way.Spin, Lure = "lure_swing", River = true, Xs = new[] { -112f, 0, 92 } }, new Plan { Name = "river, swinging spoon", Way = Way.Spin, Lure = "lure_flutter", River = true, Xs = new[] { -108f, -76, 92, 116 } },
        new Plan { Name = "river, jig among the rocks", Way = Way.Spin, Lure = "lure_jig", River = true, Xs = new[] { 92f, -46, 140 } }, new Plan { Name = "river, plug for salmon", Way = Way.Spin, Lure = "lure_kingplug", Needs = "rod_tidewater", River = true, Xs = new[] { -56f, 0, 120, 146 } },
    };

    /// <summary>The strongest leader that is still weaker than all that costs more, so that a lost fish takes nothing else along.</summary>
    static string Strongest(OwnRod rod, OwnReel reel) { float most = Math.Min(Math.Min(rod.Load, reel.Load), reel.LineLoad) * 0.97f; return (Shop.Lines.LastOrDefault(l => l.Strength * 0.92f <= most) ?? Shop.Lines[0]).Id; }
    static string Tied(string wish, OwnRod rod, OwnReel reel) { string most = Strongest(rod, reel); return wish == null || wish == "strong" || Shop.Find(Shop.Lines, wish).Strength > Shop.Find(Shop.Lines, most).Strength ? most : wish; }

    /// <summary>Fishes one plan for some time, from the bank or from the boat, wherever that leads. The world has to be at the right water already.</summary>
    static Outing Fish(Plan plan, World world, OwnRod rod, OwnReel reel, Manner m, float seconds, int luck, Rand r, bool sounder, Shoal goal = null, Action<Trip, float> net = null)
    {
        var trip = new Trip(world, luck) { Rod = rod, Reel = reel, Rig = new Rig { Bait = (int)plan.Bait, HookId = plan.Hook, LeaderId = Tied(plan.Leader, rod, reel), FloatId = plan.Float, SinkerId = plan.Sinker != null ? plan.Sinker : rod.Kind.CastMax > 100 ? "sink_60" : "sink_30", LureId = plan.Lure ?? "lure_spinner" } };
        float DeepAt(Vector2 at) { float bed = Lake.Depth(at); return Math.Clamp(goal != null ? Math.Min(goal.Depth, bed - 0.06f) : plan.Up > 0 ? Math.Min(plan.Up, bed - 0.06f) : bed - 0.06f, 0.3f, 6); }
        if (plan.River)
        {
            float x = plan.Xs[r.Pick(plan.Xs.Length)] + r.Range(-4, 4); var there = goal != null ? goal.Home : River.At(x, plan.N + r.Range(-1, 1)); m.Mends = m.Hand == Hand.Practised ? 0.5f : 1.2f;
            trip.Rig.Depth = Math.Clamp(Lake.Depth(there) - plan.Over, 0.3f, 6); if (goal != null && goal.Kind.Layer != Layer.Bottom) trip.Rig.Depth = Math.Clamp(Math.Min(goal.Depth, trip.Rig.Depth), 0.3f, 6); return Angle(trip, null, there, goal, plan.Way == Way.Spin ? Right : null, (x - 10, x + 10), seconds, m, r, false, net);
        }
        if (plan.Boat)
        {
            Vector2 At(Vector2 near) { Vector2 at; int tries = 0; do at = near + Vector2.Normalize(new Vector2(r.Normal(), r.Normal())) * r.Range(7, 10); while (tries++ < 100 && (Lake.Depth(at) < 0.5f || Stuck(Out(world, at)) != null)); return at; }
            Vector2 spot; if (goal != null) spot = goal.Home; else { do { var s = Lake.ShorePoint(r.Range(0, 6.28f)); spot = s * Math.Max(0.05f, 1 - r.Range(10, 50) / s.Length()); } while (Lake.Depth(spot) < 1.5f); if (sounder) { var near = world.Shoals.All.Where(s => !s.Old && s.Kind.Usual > 0.25f && s.Fish.Count > 0 && Lake.Depth(s.At) > 2).OrderBy(s => Vector2.Distance(s.At, spot)).FirstOrDefault(); if (near != null && Vector2.Distance(near.At, spot) < 25) spot = near.At; } }
            world.Step(120); trip.Rig.Depth = DeepAt(spot); if (plan.Way != Way.Spin) { var sat = Angle(trip, Out(world, At(spot)), spot, goal, null, default, seconds - 180, m, r, plan.Feeds, net); sat.Seconds += 120; return sat; }
            var all = new Outing(); for (int leg = 0; leg < 3; leg++) { all.Add(Angle(trip, Out(world, At(spot)), spot, goal, Right, default, (seconds - 180) / 3, m, r, false, net)); if (goal == null) { var next = spot + Vector2.Normalize(new Vector2(r.Normal(), r.Normal())) * 25; if (Lake.Depth(next) > 1.5f) spot = next; } } all.Seconds += 120; return all;
        }
        if (plan.Way == Way.Spin) { float a = goal != null ? MathF.Atan2(goal.Home.Y, goal.Home.X) : r.Range(0, 6.28f); return Angle(trip, null, default, goal, Right, (a - 0.35f, a + 0.35f), seconds, m, r, false, net); }
        Vector2 where; if (goal != null) where = goal.Home; else if (plan.Lilies) { float a = r.Range(2.7f, 3.6f); var p = Lake.ShorePoint(a); where = p * (1 - r.Range(9, 17) / p.Length()); } else if (plan.Snags) { var s = Lake.Snags.OrderBy(_ => r.Next()).First(s => Lake.FromShore(s.X, s.Z) > -18); where = new Vector2(s.X, s.Z) * 0.98f; } else if (r.Next() < (plan.Tarn ? 0.6f : 0.4f)) where = Lake.DockStart + Lake.DockDir * (Lake.DockLength + r.Range(4, 8)); else { var p = Lake.ShorePoint(r.Range(0, 6.28f)); where = p * (1 - Math.Min(plan.Reach, plan.Tarn ? 16 : 40) / p.Length()); }
        trip.Rig.Depth = DeepAt(where); return Angle(trip, null, where, goal, null, default, seconds, m, r, plan.Feeds, net);
    }

    /// <summary>Three grades: the first tackle, the best of the common shelf, and the best of the case.</summary>
    static readonly (string Name, string Float, string Spin, string Light, string Bottom, string Reel, string Small)[] Grades =
    {
        ("first tackle", "rod_alder", null, null, null, "reel_pebble", "reel_pebble"), ("common shelf", "rod_tamarack", "rod_kestrel", "rod_kestrel", "rod_dipper", "reel_osprey", "reel_creek"), ("the case", "rod_kodiak", "rod_talon", "rod_wisp", "rod_obsidian", "reel_glacier", "reel_firefly"),
    };

    static readonly string[,] RiverRod = { { "rod_alder", null, null }, { "rod_riffle", "rod_cutbank", "rod_dipper" }, { "rod_meander", "rod_tidewater", "rod_anvil" } }, RiverReel = { { "reel_pebble", null, null }, { "reel_osprey", "reel_osprey", "reel_osprey" }, { "reel_millwheel", "reel_breaker", "reel_windlass" } };
    static OwnReel NewReel(string id) { var o = new OwnReel { Id = id }; o.FillLine(Shop.Find(Shop.Lines, id == "reel_pebble" ? "line_16" : o.Kind.LineId)); return o; }

    /// <summary>Only the plans whose names fit this pattern are tried, if there is one: PLANS="nymph|sedge".</summary>
    static readonly string Named = Environment.GetEnvironmentVariable("PLANS");

    /// <summary>All outings of one grade at one water. Each plan is tried on so many lakes, at four hours of the day.</summary>
    static List<(string Plan, Way Way, int Seed, Outing Did)> Try(int grade, int water, int many, Manner m)
    {
        var g = Grades[grade]; Lake.Go(water); var jobs = Plans.Where(p => p.Water == water && (Named == null || System.Text.RegularExpressions.Regex.IsMatch(p.Name, Named)) && (p.Needs == null || grade > 1) && !(water == 2 && grade == 2 && p.Way == Way.Bottom && p.Needs == null) && (p.Way == Way.Float || grade > 0) && !(p.Boat && grade < 2)).SelectMany(p => Enumerable.Range(1, many).Select(i => (p, i))).ToList();
        return jobs.AsParallel().AsOrdered().Select(j =>
        {
            var p = j.p; bool light = p.Way == Way.Spin && Shop.Find(Shop.Lures, p.Lure).Grams < 8; var rod = new OwnRod { Id = p.Way == Way.Float ? water == 1 && grade == 2 ? "rod_tamarack" : g.Float : p.Way == Way.Bottom ? water == 1 ? "rod_dipper" : g.Bottom : light ? g.Light : g.Spin }; if (water == 2) rod.Id = RiverRod[grade, (int)p.Way]; var reel = NewReel(water == 2 ? RiverReel[grade, (int)p.Way] : light ? g.Small : water == 1 ? grade > 0 ? "reel_osprey" : g.Small : g.Reel);
            var world = new World(j.i | water << 16, 24 * (1 + j.i % 4) + new[] { 6.0, 10, 15, 19.5 }[(j.i + j.i / 4) % 4]); return (p.Name, p.Way, j.i, Fish(p, world, rod, reel, m, 900, j.i, new Rand((ulong)(j.i * 31 + 7)), grade == 2));
        }).ToList();
    }

    /// <summary>The table of all plans; with a path also every fish, for weighing the values outside.</summary>
    static void Rates(int many, string path)
    {
        // GRADE=2 looks at one shelf only, with more anglers in the same time: the price of a few great fish makes small samples jump.
        bool one = int.TryParse(Environment.GetEnvironmentVariable("GRADE"), out int first); int last = one ? first + 1 : 3;
        var best = new Dictionary<(int Grade, int Water, Way Way), float>(); var lines = new List<string> { "grade,water,plan,way,seed,kind,kg,class,price" }; for (int grade = first; grade < last; grade++) for (int water = 0; water < 3; water++)
        {
            Console.WriteLine($"\n{Grades[grade].Name}, {Lake.Names[water]}\nplan                       $ an hour  fish an hour   kg   lost  baits"); foreach (var q in Try(grade, water, many, new Manner { React = 0.5f, Hand = grade > 0 ? Hand.Practised : Hand.Beginner }).GroupBy(x => x.Plan).OrderByDescending(q => q.Sum(x => x.Did.Fish.Sum(f => f.Price))))
            {
                float h = q.Sum(x => x.Did.Seconds) / 3600, pays = q.Sum(x => x.Did.Fish.Sum(f => f.Price)) / h; var key = (grade, water, q.First().Way); best[key] = Math.Max(best.GetValueOrDefault(key), pays); var fish = q.SelectMany(x => x.Did.Fish).ToList(); Console.WriteLine($"{q.Key,-26} {fish.Sum(f => f.Price) / h,8:0} {fish.Count / h,12:0} {fish.Sum(f => f.Weight) / h,8:0.0} {q.Sum(x => x.Did.Lost) / h,5:0.0} {q.Sum(x => x.Did.Baits) / h,6:0}   {string.Join(" ", fish.GroupBy(f => f.Kind).OrderByDescending(x => x.Sum(f => f.Price)).Take(4).Select(x => $"{x.Key} {x.Count() / h:0.0}"))}");
                foreach (var x in q) { foreach (var f in x.Did.Fish) lines.Add($"{grade},{water},{q.Key.Replace(',', ' ')},{x.Way},{x.Seed},{f.Kind},{f.Weight:0.####},{f.Class},{f.Price:0.##}"); lines.Add($"{grade},{water},{q.Key.Replace(',', ' ')},{x.Way},{x.Seed},,{x.Did.Seconds:0},,"); }
            }
        }
        if (path != null) File.WriteAllLines(path, lines); Lake.Go(0); if (many < 32) return;

        // With the same tackle no way of fishing, and neither water, is to bring more than one and a half times what another one does. Each way counts with the best that can be done with it.
        Console.WriteLine(); for (int grade = first; grade < last; grade++)
        {
            for (int water = 0; water < 3; water++) { var ways = best.Where(b => b.Key.Grade == grade && b.Key.Water == water).ToList(); if (ways.Count > 1) /* a sturgeon or a Chinook is worth a day; the drift float lives of smaller fish */ Check(ways.Max(b => b.Value) < (water == 2 ? 2 : 1.5f) * ways.Min(b => b.Value), $"{Grades[grade].Name}, {Lake.Names[water]}: {string.Join(", ", ways.Select(b => $"{b.Key.Way} ${b.Value:0}"))} an hour, {ways.Max(b => b.Value) / ways.Min(b => b.Value):0.00} times"); }
            float lake = best.Where(b => b.Key.Grade == grade && b.Key.Water == 0).Max(b => b.Value), tarn = best.Where(b => b.Key.Grade == grade && b.Key.Water == 1).Max(b => b.Value); Check(Math.Max(lake, tarn) < 1.5f * Math.Min(lake, tarn), $"{Grades[grade].Name}: ${lake:0} an hour at the lake, ${tarn:0} at the tarn, {Math.Max(lake, tarn) / Math.Min(lake, tarn):0.00} times");
            float river = best.Where(b => b.Key.Grade == grade && b.Key.Water == 2).Max(b => b.Value), other = Math.Max(lake, tarn); /* nobody comes to the river with the first tackle: the licence is for old hands */ Check(grade == 0 || river > other && river < 1.4f * other, $"{Grades[grade].Name}: ${river:0} an hour at the river, {river / other:0.00} times what the best of the other two brings");
        }
    }
}
