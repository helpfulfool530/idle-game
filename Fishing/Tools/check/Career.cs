using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>
/// New anglers who play for many hours: they try what they can, come back to what pays, buy the next thing when the money is there, and go for an old fish when
/// they know enough about it. It shows when progress drags, when it runs dry, and which ways of fishing nobody would choose. Three to five minutes for twenty hours.
/// </summary>
static partial class Program
{
    /// <summary>One way to spend a quarter of an hour.</summary>
    sealed class Plan
    {
        public string Name, Leader, Hook = "hook_12", Float = "float_quill", Sinker = "sink_30", Lure; public Way Way; public Bait Bait; public float Reach = 12, Off = 0.06f, Up; public bool Feeds, Tarn, Snags, Boat; public string Needs;
    }

    static readonly Plan[] Plans =
    {
        new Plan { Name = "worm by the dock", Leader = "line_12", Hook = "hook_14", Bait = Bait.RedWorm },
        new Plan { Name = "maggot, half deep", Leader = "line_12", Hook = "hook_16", Bait = Bait.Maggot, Up = 1.2f },
        new Plan { Name = "cricket near the top", Leader = "line_12", Bait = Bait.Cricket, Up = 0.7f },
        new Plan { Name = "corn on the bottom", Leader = "line_18", Hook = "hook_8", Bait = Bait.Corn, Feeds = true },
        new Plan { Name = "crawler by a tree", Leader = "line_18", Hook = "hook_8", Bait = Bait.Nightcrawler, Snags = true },
        new Plan { Name = "salmon egg, deep", Leader = "line_14", Hook = "hook_10", Bait = Bait.SalmonEgg, Up = 4, Reach = 17 },
        new Plan { Name = "bread, half deep", Leader = "line_16", Hook = "hook_10", Bait = Bait.Bread, Up = 1 },
        new Plan { Name = "midge jig", Way = Way.Spin, Lure = "lure_midge" }, new Plan { Name = "spinner", Way = Way.Spin, Lure = "lure_spinner" }, new Plan { Name = "jig", Way = Way.Spin, Lure = "lure_jig" },
        new Plan { Name = "spoon", Way = Way.Spin, Lure = "lure_spoon", Needs = "rod_cutbank" }, new Plan { Name = "plug", Way = Way.Spin, Lure = "lure_plug" }, new Plan { Name = "popper", Way = Way.Spin, Lure = "lure_popper" },
        new Plan { Name = "feeder with worms", Way = Way.Bottom, Leader = "line_16", Hook = "hook_10", Bait = Bait.RedWorm, Reach = 26, Feeds = true }, new Plan { Name = "feeder with crawlers", Way = Way.Bottom, Leader = "line_20", Hook = "hook_6", Bait = Bait.Nightcrawler, Reach = 26, Feeds = true },
        new Plan { Name = "feeder with boilies", Way = Way.Bottom, Leader = "line_22", Hook = "hook_6", Bait = Bait.Boilie, Reach = 16, Feeds = true },
        new Plan { Name = "tarn, cricket", Leader = "line_10", Bait = Bait.Cricket, Up = 0.7f, Tarn = true }, new Plan { Name = "tarn, maggot, deep", Leader = "line_12", Hook = "hook_16", Bait = Bait.Maggot, Tarn = true }, new Plan { Name = "tarn, spinner", Way = Way.Spin, Lure = "lure_spinner", Tarn = true },
        // From the boat: out over the deep, and wherever it is best. A fifth of the time goes to rowing.
        new Plan { Name = "salmon egg from the boat", Leader = "line_16", Hook = "hook_10", Bait = Bait.SalmonEgg, Up = 4.2f, Boat = true, Needs = "rod_tamarack" }, new Plan { Name = "feeder from the boat", Way = Way.Bottom, Leader = "line_22", Hook = "hook_8", Bait = Bait.Nightcrawler, Feeds = true, Boat = true },
        new Plan { Name = "plug from the boat", Way = Way.Spin, Lure = "lure_plug", Boat = true, Needs = "rod_cutbank" },
    };

    sealed class Life
    {
        public readonly List<(double At, string What)> Bought = new List<(double, string)>(); public readonly List<float> Earned = new List<float>(); public readonly List<int> Ranks = new List<int>(), Kinds = new List<int>(); public readonly List<(double At, string Who, float Kg)> Olds = new List<(double, string, float)>();
        public readonly Dictionary<string, (float Money, float Hours, int Fish)> By = new Dictionary<string, (float, float, int)>(); public int Hunts, Hooked, Rises, Rowed, Hired; public float Orders, Money, Left; public int Trophies, Broken; public double Worn;
    }

    /// <summary>What a player buys next: the cheapest thing that is still missing.</summary>
    static IEnumerable<(string Id, float Price)> Wishes(Save s, int rank) =>
        Shop.Rods.Where(r => r.Price > 0 && r.Rank <= rank && !s.Rods.Exists(o => o.Id == r.Id)).Select(r => (r.Id, r.Price)).Concat(Shop.Reels.Where(r => r.Price > 0 && r.Rank <= rank && !s.Reels.Exists(o => o.Id == r.Id)).Select(r => (r.Id, r.Price))).Concat(s.Pass || rank < Standing.ForTrail ? Enumerable.Empty<(string, float)>() : new[] { ("pass", Save.PassCosts) }).Concat(s.OwnBoat || rank < Standing.ForBoat ? Enumerable.Empty<(string, float)>() : new[] { ("own boat", Save.BoatCosts) }).Concat(s.Sounder || rank < Standing.ForSounder ? Enumerable.Empty<(string, float)>() : new[] { ("sounder", Save.SounderCosts) }).OrderBy(x => x.Item2);

    static Life Live(int seed, int hours)
    {
        var life = new Life(); var r = new Rand((ulong)seed * 71); var save = Save.New(seed); save.Hours = 5.5; const float outing = 900; double played = 0; float tin = 0; var world = save.Wake();
        while (played < hours)
        {
            save.DayBegins(Sky.Day(world.Hours)); foreach (var h in world.Shoals.Talk(world.Hours, false, Standing.Of(save) >= Standing.Known ? 4 : 3)) save.Learn(world, h.Fish, h.Clue);
            while (true) { var w = Wishes(save, Standing.Of(save)).FirstOrDefault(); if (w.Id == null || save.Money < w.Price + 15) break; save.Money -= w.Price; life.Bought.Add((played, w.Id)); if (w.Id == "pass") save.Pass = true; else if (w.Id == "own boat") save.OwnBoat = true; else if (w.Id == "sounder") save.Sounder = true; else if (w.Id.StartsWith("rod")) save.Own(Shop.Find(Shop.Rods, w.Id)); else { var o = new OwnReel { Id = w.Id }; o.FillLine(Shop.Find(Shop.Lines, o.Kind.LineId)); save.Reels.Add(o); } }
            foreach (var q in save.Reels) { if (q.LineWear > 0.5f || q.LineLeft < q.Full * 0.7f) { q.FillLine(q.Line); save.Money -= q.Line.Price; } if (q.Gears + q.Brake > 0.9f) { save.Money -= q.MendPrice; q.Gears = q.Bearings = q.Brake = q.Grease = 0; q.Broken = false; } } foreach (var q in save.Rods) if (q.Broken) { save.Money -= 4 + q.Kind.Price * 0.35f; q.Broken = false; }

            bool mayRow = save.OwnBoat || Standing.Of(save) >= Standing.ForBoat && save.Money > 60;
            // An old fish, when its place is known for these days, and at its hour if that is known.
            var tale = save.Tales.Where(t => t.Lake == world.Seed && !t.Kept && t.Moon == Shoals.MoonOf(world.Hours) && t.Hour >= 0 && (mayRow || !Lake.FarOut(world.Shoals.All.Find(o => o.Old && o.Number == t.Number).Home))).OrderByDescending(t => t.Bait >= 0).FirstOrDefault(); bool hunt = tale != null && r.Next() < 0.7f; Plan plan;
            var can = Plans.Where(p => save.Rods.Exists(o => o.Kind.Way == p.Way && !o.Broken) && (p.Needs == null || save.Rods.Exists(o => o.Id == p.Needs)) && (!p.Tarn || save.Pass) && (!p.Boat || mayRow)).ToList(); var fresh = can.Where(p => !life.By.ContainsKey(p.Name)).ToList();
            plan = fresh.Count > 0 && r.Next() < 0.6f ? fresh[r.Pick(fresh.Count)] : r.Next() < 0.6f && life.By.Count > 0 ? can.OrderByDescending(p => life.By.TryGetValue(p.Name, out var b) ? b.Money / b.Hours : 0).First() : can[r.Pick(can.Count)];
            var rise = world.Shoals.Now(world.Hours + 0.5); if (rise != null && r.Next() < 0.6f) { var fit = can.Where(p => !p.Tarn && Array.IndexOf(rise.Like, p.Lure != null ? Shop.Find(Shop.Lures, p.Lure).Kind : p.Bait) >= 0).ToList(); if (fit.Count > 0) { plan = fit[r.Pick(fit.Count)]; life.Rises++; } }
            Shoal goal = null; if (hunt)
            {
                goal = world.Shoals.All.Find(s => s.Old && s.Number == tale.Number); var bait = tale.Bait >= 0 ? (Bait)tale.Bait : Bait.Nightcrawler; bool lure = (int)bait >= Shop.Naturals; var way = lure ? Way.Spin : bait == Bait.Boilie ? Way.Bottom : Way.Float;
                if (save.Rods.Exists(o => o.Kind.Way == way)) { plan = new Plan { Name = "old fish", Way = way, Bait = bait, Lure = lure ? Shop.Lures.First(l => l.Kind == bait).Id : null, Leader = "strong", Hook = "hook_4", Tarn = world.Water == 1, Feeds = !lure, Boat = world.Water == 0 && Lake.FarOut(goal.Home) }; world.Pass(((tale.Hour - 0.3 - world.Hours % 24) % 24 + 24) % 24); } else { hunt = false; goal = null; }
            }
            int water = plan.Tarn ? 1 : 0; if (world.Water != water && !hunt) { world = save.Travel(world, water); }
            if (!hunt && Sky.HourOfDay(world.Hours) is > 22 or < 4.5) world.Pass(((5 - world.Hours % 24) % 24 + 24) % 24);

            var rod = save.Rods.Where(o => o.Kind.Way == plan.Way && !o.Broken).OrderByDescending(o => plan.Way == Way.Spin && plan.Lure != null && Shop.Find(Shop.Lures, plan.Lure).Grams < 8 ? -o.Kind.Load : o.Kind.Load).First(); var reel = save.Reels.OrderByDescending(o => o.Kind.Price).First(); if (plan.Way == Way.Spin && save.Reels.Exists(o => o.Id == "reel_creek")) reel = save.Reels.Find(o => o.Id == (hunt && save.Reels.Exists(q => q.Id == "reel_osprey") ? "reel_osprey" : "reel_creek"));
            string leader = plan.Leader; float most = Math.Min(rod.Kind.Load, reel.Line.Strength) * 0.95f; if (leader == null || leader == "strong" || Shop.Find(Shop.Lines, leader).Strength > most) leader = Shop.Lines.Where(l => l.Strength <= Math.Max(1.3f, most)).Last().Id;
            var trip = new Trip(world, seed * 100 + life.Earned.Count) { Rod = rod, Reel = reel, Rig = new Rig { Bait = (int)plan.Bait, HookId = plan.Hook, LeaderId = leader, FloatId = plan.Float, SinkerId = rod.Kind.Load > 5 ? "sink_60" : "sink_30", LureId = plan.Lure ?? "lure_spinner" } };
            float money = 0; int fish = 0; double began = world.Hours; Netted = t =>
            {
                var c = t.InHand; money += save.Landed(c, world, t.From); fish++; life.Trophies += c.Class == 3 ? 1 : 0; save.Note(c); if (c.Called != null) life.Olds.Add((played, c.Called, c.Weight));
                var o = save.Orders.Find(x => x.Kind == c.Kind && x.Done < x.Count && c.Weight >= x.AtLeast); if (c.Called != null) { money += save.Release(c, world, t.From); return; } float market = c.Price; save.Keep(c, world, t.From); float got = save.Sell(c); money += got; if (o != null) life.Orders += got - market;
            };
            Tally did; if (plan.Boat)
            {
                if (!save.OwnBoat) life.Hired += save.BoatDay == Sky.Day(world.Hours) ? 0 : 1; if (!save.HireBoat(world.Hours)) save.BoatDay = Sky.Day(world.Hours); life.Rowed++; Vector2 At(Vector2 near) { Vector2 at; int tries = 0; do at = near + Vector2.Normalize(new Vector2(r.Normal(), r.Normal())) * r.Range(7, 10); while (tries++ < 100 && (Lake.Depth(at) < 0.5f || Stuck(Out(world, at)) != null)); return at; }
                Vector2 spot; if (goal != null) spot = goal.Home; else { do { var s = Lake.ShorePoint(r.Range(0, 6.28f)); spot = s * Math.Max(0.05f, 1 - r.Range(10, 50) / s.Length()); } while (Lake.Depth(spot) < 1.5f); if (save.Sounder) { var near = world.Shoals.All.Where(s => !s.Old && s.Kind.Usual > 0.25f && s.Fish.Count > 0 && Lake.Depth(s.At) > 2).OrderBy(s => Vector2.Distance(s.At, spot)).First(); if (Vector2.Distance(near.At, spot) < 25) spot = near.At; } }
                world.Step(120); float bed = Lake.Depth(spot); trip.Rig.Depth = Math.Clamp(goal != null ? Math.Min(goal.Depth, bed - 0.06f) : plan.Up > 0 ? Math.Min(plan.Up, bed - 0.06f) : bed - plan.Off, 0.3f, 6); if (goal != null && plan.Way == Way.Float && goal.Depth > 6) trip.Rig.Depth = 6;
                if (plan.Way != Way.Spin) did = Sit(trip, Out(world, At(spot)), spot, outing - 180, r, plan.Feeds); else { did = new Tally(); for (int leg = 0; leg < 3; leg++) { var part = Sit(trip, Out(world, At(spot)), spot, (outing - 180) / 3, r, false, Right); trip.BackIn(); did.Broke += part.Broke; did.Landed += part.Landed; if (goal == null) { var next = spot + Vector2.Normalize(new Vector2(r.Normal(), r.Normal())) * 25; if (Lake.Depth(next) > 1.5f) spot = next; } } }
            }
            else if (plan.Way == Way.Spin) { float a = r.Range(0, 6.28f); if (goal != null) a = MathF.Atan2(goal.Home.Y, goal.Home.X); did = Spin(trip, Right, goal, a - 0.35f, a + 0.35f, outing, r); }
            else
            {
                Vector2 spot; if (goal != null) spot = goal.Home; else if (plan.Tarn) spot = Lake.DockStart + Lake.DockDir * (Lake.DockLength + r.Range(3, 9)); else if (plan.Snags) { var s = Lake.Snags.OrderBy(_ => r.Next()).First(s => Lake.FromShore(s.X, s.Z) > -18); spot = new Vector2(s.X, s.Z) * 0.98f; } else if (r.Next() < 0.4f) spot = ByDock; else { var p = Lake.ShorePoint(r.Range(0, 6.28f)); spot = p * (1 - plan.Reach / p.Length()); }
                float bed = Lake.Depth(spot); trip.Rig.Depth = Math.Clamp(goal != null ? Math.Min(goal.Depth, bed - 0.06f) : plan.Up > 0 ? Math.Min(plan.Up, bed - 0.06f) : bed - plan.Off, 0.3f, 6); did = Go(trip, spot, outing, 0.45f, 0.55f, r, plan.Feeds && plan.Way == Way.Float, plan.Feeds);
            }
            Netted = null; tin = 2.2f + did.Broke * 1.2f + (plan.Feeds ? 2 : 0) + (plan.Way == Way.Spin ? did.Broke * 5 : 0); save.Money -= tin; life.Broken += did.Broke; if (hunt) { life.Hunts++; }
            played += outing / 3600; life.By.TryGetValue(plan.Name, out var was); life.By[plan.Name] = (was.Money + money - tin, was.Hours + outing / 3600, was.Fish + fish); life.Money += money - tin; life.Earned.Add(money - tin); life.Ranks.Add(Standing.Of(save)); life.Kinds.Add(save.Journal.Count(j => j.Caught > 0));
        }
        life.Left = save.Money; life.Worn = save.Rods.Max(o => o.Blank); return life;
    }

    static void Careers(int hours, int many)
    {
        var all = new List<Life>(); foreach (var life in Enumerable.Range(1, many).AsParallel().Select(i => Live(i, hours))) all.Add(life);
        float Mean(Func<Life, float> f) => all.Average(f); Console.WriteLine($"{many} anglers, {hours} hours each.\n\nhour   earned an hour   kinds   old fish met   standing"); for (int h = 0; h < hours; h += h < 6 ? 1 : 2) { int step = h < 6 ? 1 : 2; Console.WriteLine($"{h + step,4}   ${Mean(l => l.Earned.Skip(h * 4).Take(step * 4).Sum() / step),12:0}   {Mean(l => l.Kinds[Math.Min(l.Kinds.Count, (h + step) * 4) - 1]),5:0.0}   {Mean(l => l.Olds.Count(o => o.At < h + step)),5:0.0}          {Mean(l => l.Ranks[Math.Min(l.Ranks.Count, (h + step) * 4) - 1]),4:0.0}"); }
        for (int k = 1; k < Standing.All.Length; k++) Console.WriteLine($"{Standing.All[k].Name,-22} after {string.Join(" ", all.Select(l => { int i = l.Ranks.FindIndex(q => q >= k); return i < 0 ? "    -" : $"{(i + 1) / 4f,5:0.0}"; }))} hours");
        Console.WriteLine("\nbought                 after hours, by angler"); foreach (var id in all.SelectMany(l => l.Bought.Select(b => b.What)).Distinct().ToList()) Console.WriteLine($"{id,-16} {string.Join(" ", all.Select(l => { var b = l.Bought.Find(q => q.What == id); return b.What == null ? "    -" : $"{b.At,5:0.0}"; }))}");
        Console.WriteLine("\nway of fishing          $ an hour   fish an hour   hours spent"); foreach (var g in all.SelectMany(l => l.By).GroupBy(p => p.Key).OrderByDescending(g => g.Sum(p => p.Value.Money) / g.Sum(p => p.Value.Hours))) { float t = g.Sum(p => p.Value.Hours); Console.WriteLine($"{g.Key,-22} {g.Sum(p => p.Value.Money) / t,9:0} {g.Sum(p => p.Value.Fish) / t,12:0} {t / many,12:0.0}"); }
        Console.WriteLine($"\norders brought ${Mean(l => l.Orders):0} more than the market, of ${Mean(l => l.Money):0}. Left over ${Mean(l => l.Left):0}. The day's food was used {Mean(l => l.Rises):0} times. Hunts for old fish {Mean(l => l.Hunts):0.0}, trophies {Mean(l => l.Trophies):0.0}, tackle broken {Mean(l => l.Broken):0} times, oldest rod worn {Mean(l => (float)l.Worn) * 100:0}%. In the boat {Mean(l => l.Rowed / 4f):0.0} hours, hired for {Mean(l => l.Hired):0.0} days."); foreach (var l in all) Console.WriteLine("  " + string.Join(", ", l.Olds.Select(o => $"{o.At:0}h {o.Who} {o.Kg:0.0}")));
    }
}
