using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Fishing.Core;

/// <summary>
/// Five anglers who play for up to 120 hours: they try what they can, come back to what pays, buy the next thing when the money is there, fish for what the kitchen
/// orders, and go for an old fish when they know enough about it. Everything they use up is bought and paid. It shows when progress drags or runs dry, which ways
/// of fishing nobody would choose, and whether the targets for the rewards hold (see <see cref="Targets"/>).
/// </summary>
static partial class Program
{
    /// <summary>A kind of player. The waters they go to, how often they do what has paid best, how soon they mend, and from which hour on they know how to turn a fish.</summary>
    sealed class Player
    {
        public string Name; public bool Lake = true, Tarn = true; public float Wise = 0.6f, Mends = 0.5f, Learns = 8, React = 0.55f, Shuts; public bool Hunts = true, Wastes;
    }

    static readonly Player[] Players =
    {
        new Player { Name = "careful", Wise = 0.75f, Mends = 0.35f, Learns = 3, React = 0.5f }, new Player { Name = "careless", Wise = 0.2f, Mends = 0.8f, Learns = 999, React = 0.8f, Shuts = 0.3f, Wastes = true },
        new Player { Name = "lake only", Tarn = false }, new Player { Name = "tarn only", Lake = false }, new Player { Name = "both waters" },
    };

    /// <summary>One thing that happened: an item bought, a kind caught for the first time, an old fish met, a step at the lodge, a record.</summary>
    public sealed class Event { public double At; public string What, Id; public float Value; }

    /// <summary>What a career leaves behind. Money and costs are by the hour of play.</summary>
    public sealed class Life
    {
        public string Who; public int Seed; public float[] Earned, Costs, Orders, Olds; public List<Event> Events = new List<Event>(); public Dictionary<string, float[]> By = new Dictionary<string, float[]>(); public Dictionary<string, float> Spent = new Dictionary<string, float>();
        public float Left, Lowest = 999, FirstWorth = -1; public int Lost, Spooled, RodBroke, ReelBroke, Hunts, Met, Stuck, Wormless; public double DearLoss;
        public IEnumerable<Event> Bought => Events.Where(e => e.What == "item");
    }

    /// <summary>Things that need new rules in the game. For now they exist only here, as a price with a plain effect on the catch: so many more fish of the same kinds and sizes.</summary>
    sealed class Planned { public string Id; public int Water; public float Price, More; public Func<Plan, bool> For; }
    static readonly Planned[] Coming = new Planned[0];

    /// <summary>What is on the common shelf of a water, and what is in its case. Bait, hooks, leaders and line are bought as they are needed and are not counted.</summary>
    static IEnumerable<Ware> Durables => Shop.Rods.Cast<Ware>().Concat(Shop.Reels).Concat(Shop.Floats).Concat(Shop.Lures).Concat(Shop.Sinkers);
    static bool InCase(Ware w) => w.Rank > 0 && w.Id != "rod_tamarack" && w.Id != "reel_osprey";
    static bool SoldAt(Ware w, int water) => true;

    /// <summary>Runs in a place of its own (see <see cref="Alone"/>), because the water one is at is the same for a whole program.</summary>
    public static string LiveJson(int seed, int who, int hours, bool planned) { Prices.On = Locks.On = true; return JsonSerializer.Serialize(Live(seed, Players[who], hours, planned), Fields); }
    static readonly JsonSerializerOptions Fields = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

    static Life Alone(int seed, int who, int hours, bool planned)
    {
        var place = new AssemblyLoadContext($"{who} {seed}", true); try { return JsonSerializer.Deserialize<Life>((string)place.LoadFromAssemblyPath(typeof(Program).Assembly.Location).GetType("Program").GetMethod(nameof(LiveJson), BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { seed, who, hours, planned }), Fields); } finally { place.Unload(); }
    }

    static Life Live(int seed, Player me, int hours, bool planned)
    {
        var life = new Life { Who = me.Name, Seed = seed, Earned = new float[hours], Costs = new float[hours], Orders = new float[hours], Olds = new float[hours] }; var r = new Rand((ulong)(seed * 7919 + Array.IndexOf(Players, me) * 104729)); var save = Save.New(seed); save.Hours = 5.5; var world = save.Wake();
        double played = 0; int outing = 0, rank = 0; float income = 0; var have = new HashSet<string> { "rod_alder", "reel_pebble", "float_quill", "float_reed" }; var taste = new Dictionary<string, float>(); var paid = new Dictionary<string, (float Rate, float Hours)>(); var bring = new Dictionary<(string, string), float>(); var best = new Dictionary<string, float>();
        int Hour() => Math.Min(hours - 1, (int)played); void New(string what, string id, double at, float value = 0) => life.Events.Add(new Event { At = at, What = what, Id = id, Value = value });
        // Paying for what is used up. Whoever cannot pay goes without.
        bool Spend(float price, string what) { if (save.Money + 0.001f < price) return false; save.Money -= price; life.Costs[Hour()] += price; life.Spent[what] = life.Spent.GetValueOrDefault(what) + price; life.Lowest = Math.Min(life.Lowest, save.Money); return true; }
        bool Stock(string id, int least, int pieces, float price, string what) { while (save.Has(id) < least) { if (!Spend(price, what)) return save.Has(id) > 0; save.Add(id, pieces); } return true; }
        bool MayRow() => save.OwnBoat || Standing.Of(save) >= Standing.ForBoat && save.Money > Save.Hire * 3;

        // What is still missing and of use: a lure needs a spinning rod, a weight a bottom rod, a sounder a boat.
        List<(string Id, float Price, bool Case)> Wishes()
        {
            int now = Standing.Of(save); bool Way_(Way w) => save.Rods.Exists(o => o.Kind.Way == w); bool At(Ware w) => me.Lake && SoldAt(w, 0) || me.Tarn && save.Pass && SoldAt(w, 1) || !me.Lake && !save.Pass && SoldAt(w, 0) && !InCase(w);
            var list = Durables.Where(w => w.Price > 0 && w.Rank <= now && !have.Contains(w.Id) && At(w) && (!(w is Lure) || Way_(Way.Spin)) && (!(w is Sinker s) || Way_(Way.Bottom) && (s.Grams < 80 || save.Rods.Exists(o => o.Kind.CastMax > 100)))).Select(w => (w.Id, w.Price, InCase(w))).ToList();
            if (!save.Pass && now >= Standing.ForTrail && me.Tarn) list.Add(("pass", Save.PassCosts, false)); if (me.Lake) { if (!save.OwnBoat && now >= Standing.ForBoat) list.Add(("own boat", Save.BoatCosts, true)); if (!save.Sounder && now >= Standing.ForSounder) list.Add(("sounder", Save.SounderCosts, true)); }
            if (planned) foreach (var p in Coming) if (!have.Contains(p.Id) && (p.Water == 0 ? me.Lake && Way_(Way.Bottom) : me.Tarn && save.Pass)) list.Add((p.Id, p.Price, true)); return list;
        }
        float Wish(string id, float price) { if (!taste.TryGetValue(id, out float t)) taste[id] = t = r.Range(0.75f, 1.35f); return price * t; }
        void Buy()
        {
            var w = Wishes().OrderBy(x => Wish(x.Id, x.Price)).FirstOrDefault(); float keep = Math.Min(20, 8 + (float)played * 2); if (w.Id == null || save.Money < w.Price + keep) return; save.Money -= w.Price; have.Add(w.Id); New("item", w.Id, played, w.Price); if (w.Case) life.Events[^1].What = "item"; string id = w.Id;
            if (id == "pass") { save.Pass = true; life.Costs[Hour()] += w.Price; life.Spent["travel"] = w.Price; } else if (id == "own boat") save.OwnBoat = true; else if (id == "sounder") save.Sounder = true; else if (id.StartsWith("rod_")) { save.Own(Shop.Find(Shop.Rods, id)); if (Shop.Find(Shop.Rods, id).Way == Way.Spin) { have.Add("lure_spinner"); have.Add("lure_midge"); } if (Shop.Find(Shop.Rods, id).Way == Way.Bottom) have.Add("sink_30"); } else if (id.StartsWith("reel_")) save.Reels.Add(NewReel(id)); else if (!Coming.Any(p => p.Id == id)) save.Add(id, 1);
        }

        while (played < hours)
        {
            // The morning: what the kitchen wants, and the talk.
            save.DayBegins(Sky.Day(world.Hours)); foreach (var h in world.Shoals.Talk(world.Hours, false, Standing.Of(save) >= Standing.Known ? 4 : 3)) save.Learn(world, h.Fish, h.Clue);
            foreach (var q in save.Reels) { if (q.LineWear > me.Mends || q.LineLeft < q.Full * 0.6f) { if (Spend(q.Line.Price, "line")) q.FillLine(q.Line); } if ((q.Broken || q.Gears + q.Brake > 1.6f * me.Mends || q.Bearings > 1.2f * me.Mends) && Spend(q.MendPrice, "repairs")) { q.Gears = q.Bearings = q.Brake = q.Grease = 0; q.Broken = false; } }
            foreach (var q in save.Rods) { if (q.Broken && Spend(Splice(q), "repairs")) { q.Broken = false; q.Blank = Math.Min(0.95f, q.Blank + 0.15f); } if (q.Guides > me.Mends && Spend(q.MendPrice, "repairs")) q.Guides = 0; } Buy();

            // An old fish, when its place is known for these days, and its hour.
            var tale = !me.Hunts ? null : save.Tales.Where(t => t.Lake == world.Seed && !t.Kept && t.Moon == Shoals.MoonOf(world.Hours) && t.Hour >= 0 && (MayRow() || !Lake.FarOut(world.Shoals.All.Find(o => o.Old && o.Number == t.Number).Home)) && Fit(save, t) != null).OrderByDescending(t => (t.Bait >= 0 ? 2 : 1) * Species.Find(t.Kind).Trophy * Species.Find(t.Kind).Price).FirstOrDefault(); bool hunt = tale != null && r.Next() < 0.7f;
            bool Can(Plan p) => save.Rods.Exists(o => o.Kind.Way == p.Way && !o.Broken) && (p.Needs == null || save.Rods.Exists(o => o.Id == p.Needs)) && (p.Tarn ? me.Tarn && save.Pass : me.Lake || !save.Pass) && (!p.Boat || MayRow()) && (p.Way == Way.Spin ? have.Contains(p.Lure) : p.Way == Way.Bottom || have.Contains(p.Float));
            var can = Plans.Where(Can).ToList(); var fresh = can.Where(p => !paid.ContainsKey(p.Name)).ToList(); Plan plan = fresh.Count > 0 && r.Next() < 0.45f ? fresh[r.Pick(fresh.Count)] : r.Next() < me.Wise && paid.Count > 0 ? can.OrderByDescending(p => paid.TryGetValue(p.Name, out var b) ? b.Rate : 0).First() : can[r.Pick(can.Count)];
            var rise = world.Shoals.Now(world.Hours + 0.5); if (rise != null && r.Next() < 0.5f) { var fit = can.Where(p => p.Tarn == (world.Water == 1) && Array.IndexOf(rise.Like, p.Lure != null ? Shop.Find(Shop.Lures, p.Lure).Kind : p.Bait) >= 0).ToList(); if (fit.Count > 0) plan = fit[r.Pick(fit.Count)]; }
            var ask = save.Orders.Where(o => o.Done < o.Count && can.Exists(p => bring.ContainsKey((p.Name, o.Kind)))).OrderByDescending(o => o.Pays * (o.Count - o.Done) * can.Max(p => bring.GetValueOrDefault((p.Name, o.Kind)))).FirstOrDefault(); if (ask != null && r.Next() < 0.35f) plan = can.OrderByDescending(p => bring.GetValueOrDefault((p.Name, ask.Kind))).First();
            Shoal goal = null; if (hunt) { goal = world.Shoals.All.Find(s => s.Old && s.Number == tale.Number); plan = Fit(save, tale); plan.Tarn = world.Water == 1; plan.Boat = world.Water == 0 && Lake.FarOut(goal.Home); world.Pass(((tale.Hour - 0.3 - world.Hours % 24) % 24 + 24) % 24); if (goal.Fish.Count == 0) { hunt = false; goal = null; plan = can[r.Pick(can.Count)]; } }
            int water = plan.Tarn ? 1 : 0; if (world.Water != water) world = save.Travel(world, water); if (!hunt && Sky.HourOfDay(world.Hours) is > 22 or < 4.5 && !(me.Wastes && r.Next() < 0.3f)) world.Pass(((5 - world.Hours % 24) % 24 + 24) % 24);

            // Bait, hooks, leaders. Whoever has nothing left takes the worms that the hut gives.
            float seconds = played < 1 ? 300 : 900; var rod = save.Rods.Where(o => o.Kind.Way == plan.Way && !o.Broken).OrderByDescending(o => plan.Lure != null && Shop.Find(Shop.Lures, plan.Lure).Grams < 8 || plan.Tarn && !hunt ? -o.Kind.Load : o.Kind.Load).First(); bool strong = rod.Kind.Load > 5; var reel = strong ? save.Reels.Where(o => !o.Broken).OrderByDescending(o => o.Kind.Brake).FirstOrDefault() : save.Reels.Where(o => !o.Broken).OrderBy(o => Math.Abs(o.Kind.Brake - rod.Kind.Load * 1.35f)).FirstOrDefault(); if (reel == null) { life.Stuck++; reel = save.Reels[0]; reel.Broken = false; }
            string leader = Tied(plan.Leader, rod, reel); bool ready = Stock(leader, 2, 1, Shop.Find(Shop.Lines, leader).LeaderPrice, "hooks and leaders"); if (plan.Lure == null) { ready &= Stock(plan.Hook, 2, 5, Shop.Find(Shop.Hooks, plan.Hook).Price * 5, "hooks and leaders"); var tin = Shop.Baits.First(b => b.Bait == plan.Bait); ready &= Stock(tin.Id, (int)(seconds / 40), tin.Pieces, tin.Price, "bait"); if (plan.Feeds) Stock("feed", me.Wastes ? 6 : 3, Shop.FeedBalls, Shop.FeedPrice, "bait"); }
            if (plan.Lure != null) ready &= Stock(plan.Lure, 1, 1, Shop.Find(Shop.Lures, plan.Lure).Price, "lures and floats"); else if (plan.Way == Way.Float) ready &= Stock(plan.Float, 1, 1, Shop.Find(Shop.Floats, plan.Float).Price, "lures and floats"); else ready &= Stock(rod.Kind.CastMax > 100 && have.Contains("sink_60") ? "sink_60" : "sink_30", 1, 1, 3.5f, "lures and floats");
            if (!ready) { life.Wormless++; hunt = false; goal = null; if (world.Water == 1) world = save.Travel(world, 0); plan = Plans[0].Clone(); rod = save.Rods.Where(o => o.Kind.Way == Way.Float && !o.Broken).DefaultIfEmpty(save.Rods[0]).First(); if (rod.Broken) { life.Stuck++; rod.Broken = false; } if (Stock("bait_RedWorm", 5, 25, 3, "bait") == false || save.Has("bait_RedWorm") < 5) save.Add("bait_RedWorm", 10); if (save.Has(plan.Hook) < 1) save.Add(plan.Hook, 1); if (save.Has("line_12") < 1) save.Add("line_12", 1); }
            if (plan.Boat && !save.OwnBoat && !save.MayRow(world.Hours)) { if (Spend(Save.Hire, "travel")) save.BoatDay = Sky.Day(world.Hours); else { plan = can.First(p => !p.Boat); goal = null; } }

            // The outing itself. What comes into the net is judged at once, and sold on the way back.
            var manner = new Manner { React = me.React, Share = played < me.Learns ? 0.70f : 0.76f, Shut = r.Next() < me.Shuts, Hand = played < me.Learns ? Hand.Beginner : Hand.Practised }; float money = 0, sum = 0; double began = played; float tin0 = save.Money; Trip mine = null; var fish = new List<Catch>();
            float Sells(Catch c, Shoal from, World w)
            {
                float got = save.Landed(c, w, from); bool first = !save.Journal.Exists(j => j.Kind == c.Kind && j.Caught > 0); if (first) New("kind", c.Kind, played); float before = best.GetValueOrDefault(c.Kind); if (!first && c.Weight > before * 1.02f) New("record", c.Kind, played, c.Weight); best[c.Kind] = Math.Max(before, c.Weight); save.Note(c);
                if (c.Called != null) { if (c.Was <= 0) New("old fish", c.Called, played, c.Weight); life.Met++; got += save.Release(c, w, from); life.Olds[Hour()] += got; return got; }
                var o = save.Orders.Find(x => x.Kind == c.Kind && x.Done < x.Count && c.Weight >= x.AtLeast); float market = c.Price; save.Keep(c, w, from); float sold = save.Sell(c); if (o != null) life.Orders[Hour()] += sold; return got + sold;
            }
            var did = Fish(plan, world, rod, reel, manner, seconds, seed * 1000 + outing++, r, save.Sounder, goal, (t, at) => { mine = t; played = began + at / 3600; float got = Sells(t.InHand, t.From, world); money += got; life.Earned[Hour()] += got; fish.Add(t.InHand); var dear = Wishes().Where(x => x.Id.StartsWith("rod") || x.Id.StartsWith("reel")).Select(x => x.Price).DefaultIfEmpty(999).Min(); if (life.FirstWorth < 0 && save.Money >= dear) life.FirstWorth = (float)played; }); played = began + did.Seconds / 3600;
            // The planned things: so many more fish like those that were caught, for so much more bait.
            if (planned) foreach (var p in Coming) if (have.Contains(p.Id) && p.For(plan)) foreach (var c in fish.Where(c => c.Called == null && c.Was <= 0 && r.Next() < p.More).ToList()) { float got = Sells(new Catch { Kind = c.Kind, Weight = c.Weight * r.Range(0.9f, 1.1f), Hours = c.Hours }, null, world); money += got; life.Earned[Hour()] += got; did.Baits++; }

            // What was used up and lost.
            float dearest = 0; if (plan.Lure == null) save.Add("bait_" + plan.Bait, -Math.Min(did.Baits, save.Has("bait_" + plan.Bait))); if (did.Balls > 0) save.Add("feed", -Math.Min(did.Balls, save.Has("feed"))); if (did.Leaders > 0) save.Add(leader, -Math.Min(did.Leaders, save.Has(leader))); if (did.Hooks > 0) save.Add(plan.Hook, -Math.Min(did.Hooks, save.Has(plan.Hook))); if (did.Lures > 0) save.Add(plan.Lure, -Math.Min(did.Lures, save.Has(plan.Lure))); if (did.Floats > 0) save.Add(plan.Float, -Math.Min(did.Floats, save.Has(plan.Float))); if (did.Weights > 0) save.Add("sink_30", -Math.Min(did.Weights, save.Has("sink_30")));
            if (did.Lost > 0) dearest = did.Metres > 40 ? reel.Line.Price : 0; if (did.Rod) { life.RodBroke++; dearest += Splice(rod); } if (did.Reel) { life.ReelBroke++; dearest += reel.MendPrice; } if (did.Floats > 0) dearest += Shop.Find(Shop.Floats, plan.Float).Price; life.DearLoss = Math.Max(life.DearLoss, dearest); life.Lost += did.Lost; life.Spooled += did.Spooled; if (hunt) life.Hunts++;
            float h1 = did.Seconds / 3600; if (goal == null) { paid.TryGetValue(plan.Name, out var was); float w0 = Math.Min(was.Hours, 1); paid[plan.Name] = ((was.Rate * w0 + money) / (w0 + h1), was.Hours + h1); foreach (var g in fish.GroupBy(f => f.Kind)) bring[(plan.Name, g.Key)] = 0.6f * bring.GetValueOrDefault((plan.Name, g.Key)) + 0.4f * g.Count() / h1; }
            string name = hunt ? "old fish" : plan.Name; if (!life.By.TryGetValue(name, out var by)) life.By[name] = by = new float[3]; by[0] += money; by[1] += h1; by[2] += fish.Count; played += 90 / 3600.0;
            int now2 = Standing.Of(save); while (rank < now2) New("standing", Standing.All[++rank].Name, played);
        }
        life.Left = save.Money; return life;
    }

    /// <summary>What it costs to mend a broken rod.</summary>
    static float Splice(OwnRod o) => 4 + o.Kind.Price * 0.35f;

    /// <summary>How somebody goes for an old fish with what they own, or nothing where the tackle is much too weak for it or a rod is missing.</summary>
    static Plan Fit(Save save, Tale t)
    {
        var k = Species.Find(t.Kind); var bait = t.Bait >= 0 ? (Bait)t.Bait : k.Id is "bluegill" or "grayling" or "whitefish" ? Bait.RedWorm : Bait.Nightcrawler; bool lure = (int)bait >= Shop.Naturals; var way = lure ? Way.Spin : bait == Bait.Boilie ? Way.Bottom : Way.Float;
        var rod = save.Rods.Where(o => o.Kind.Way == way && !o.Broken).OrderByDescending(o => o.Kind.Load).FirstOrDefault(); var reel = save.Reels.Where(o => !o.Broken).OrderByDescending(o => o.Kind.Brake).FirstOrDefault(); if (rod == null || reel == null) return null; string leader = k.Trophy > 2.5f ? "strong" : k.Trophy > 1.3f ? "line_18" : "line_14", hook = k.Id == "carp" ? "hook_6" : k.Trophy > 1.3f ? "hook_4" : k.Mouth > 0.08f ? "hook_8" : "hook_12";
        if (2.2f * Shop.Holds(rod, reel, Shop.Find(Shop.Lines, Tied(leader, rod, reel)), Shop.Find(Shop.Hooks, hook)) < k.Trophy) return null; return new Plan { Name = "old fish", Way = way, Bait = bait, Lure = lure ? Shop.Lures.First(l => l.Kind == bait).Id : null, Leader = leader, Hook = hook, Feeds = !lure };
    }

    static List<Life> Lives(int hours, IEnumerable<int> seeds, bool planned, IEnumerable<int> who = null) => (who ?? Enumerable.Range(0, Players.Length)).SelectMany(w => seeds.Select(s => (w, s))).ToList().AsParallel().AsOrdered().WithMergeOptions(ParallelMergeOptions.NotBuffered).Select(x => Alone(x.s, x.w, hours, planned)).ToList();

    static void Careers(int hours, int many, string path)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); var all = Lives(hours, Enumerable.Range(1, many), Coming.Length > 0); if (path != null) System.IO.File.WriteAllText(path, JsonSerializer.Serialize(all, Fields));
        int[] marks = new[] { 1, 3, 6, 10, 15, 20, 30, 40, 60, 80, 100, 120 }.Where(m => m <= hours).ToArray(); Console.WriteLine($"{many} lakes, {hours} hours each, {clock.Elapsed.TotalSeconds:0} s\n\nearned an hour up to hour   {string.Join("", marks.Select(m => $"{m,6}"))}   cost   left"); foreach (var g in all.GroupBy(l => l.Who)) Console.WriteLine($"{g.Key,-27} {string.Join("", marks.Select((m, i) => { int from = i == 0 ? 0 : marks[i - 1]; return $"{g.Average(l => l.Earned.Skip(from).Take(m - from).Average()),6:0}"; }))}   {g.Sum(l => l.Costs.Sum()) / g.Sum(l => l.Earned.Sum()) * 100,3:0}% {g.Average(l => l.Left),6:0}");
        foreach (var g in all.GroupBy(l => l.Who)) { var l = g.First(); Console.WriteLine($"\n{g.Key}, lake {l.Seed}: " + string.Join(", ", l.Events.Where(e => e.What != "record").OrderBy(e => e.At).Select(e => $"{e.At:0.0} {e.Id}"))); Console.WriteLine("  spent on " + string.Join(", ", g.SelectMany(x => x.Spent).GroupBy(p => p.Key).Select(p => $"{p.Key} ${p.Sum(x => x.Value) / g.Count():0}")) + $"; lost {g.Average(x => x.Lost):0}, spooled {g.Average(x => x.Spooled):0}, rods broken {g.Average(x => x.RodBroke):0.0}, reels {g.Average(x => x.ReelBroke):0.0}, stuck {g.Sum(x => x.Stuck)}, wormless {g.Average(x => x.Wormless):0.0}, hunts {g.Average(x => x.Hunts):0}, old fish {g.Average(x => x.Met):0}, dearest loss ${g.Max(x => x.DearLoss):0}"); }
        Console.WriteLine("\nway of fishing              $ an hour  fish an hour   hours"); foreach (var g in all.SelectMany(l => l.By).GroupBy(p => p.Key).OrderByDescending(g => g.Sum(p => p.Value[0]) / g.Sum(p => p.Value[1]))) { float t = g.Sum(p => p.Value[1]); Console.WriteLine($"{g.Key,-26} {g.Sum(p => p.Value[0]) / t,8:0} {g.Sum(p => p.Value[2]) / t,12:0} {t / all.Count,9:0.0}"); }
    }
}
