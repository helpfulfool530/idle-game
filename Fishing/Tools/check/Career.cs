using System;
using System.Collections.Generic;
using System.IO;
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
        public string Name; public bool Lake = true, Tarn = true, River; public float Wise = 0.6f, Mends = 0.5f, Learns = 8, React = 0.55f, Shuts; public bool Hunts = true, Wastes;
        /// <summary>At which meeting an old fish goes to the kitchen instead of back into the water. Another one with a name of its own then takes its place.</summary>
        public int Keeps = 2;
    }

    static readonly Player[] Players =
    {
        new Player { Name = "careful", River = true, Wise = 0.75f, Mends = 0.35f, Learns = 3, React = 0.5f }, new Player { Name = "careless", River = true, Wise = 0.2f, Mends = 0.8f, Learns = 999, React = 0.8f, Shuts = 0.3f, Wastes = true, Keeps = 1 },
        new Player { Name = "lake only", Tarn = false }, new Player { Name = "tarn only", Lake = false }, new Player { Name = "both waters" }, new Player { Name = "all waters", River = true },
    };

    /// <summary>One thing that happened: an item bought, a kind caught for the first time, an old fish met, a step at the lodge, a record.</summary>
    public sealed class Event { public double At; public string What, Id, Kind; public float Value, Paid; /* of the lake's days */ public float Day; }

    /// <summary>What a career leaves behind. Money and costs are by the hour of play.</summary>
    public sealed class Life
    {
        public string Who; public int Seed; public float[] Earned, Costs, Orders, Olds; public List<Event> Events = new List<Event>(); public Dictionary<string, float[]> By = new Dictionary<string, float[]>(); public Dictionary<string, float> Spent = new Dictionary<string, float>();
        /// <summary>Every ten hours: orders brought, old fish met, kinds with a trophy, kinds with a fine one, the heaviest fish, the standing.</summary>
        public List<float[]> Paths = new List<float[]>();
        /// <summary>Hours at each water, and those of them after the first forty.</summary>
        public float[] There = new float[3], Later = new float[3];
        public float Left, Untold, Lowest = 999, FirstWorth = -1; public int Lost, Spooled, RodBroke, ReelBroke, Hunts, Met, Stuck, Wormless; public double DearLoss;
        public IEnumerable<Event> Bought => Events.Where(e => e.What == "item");
    }

    /// <summary>What is on the common shelf of a water, and what is in its case. Bait, hooks, leaders and line are bought as they are needed and are not counted.</summary>
    static IEnumerable<Ware> Durables => Shop.Rods.Cast<Ware>().Concat(Shop.Reels).Concat(Shop.Floats).Concat(Shop.Lures).Concat(Shop.Sinkers);
    static bool InCase(Ware w) => w.Case;
    static bool SoldAt(Ware w, int water) => w.SoldAt(water);

    /// <summary>Runs in a place of its own (see <see cref="Alone"/>), because the water one is at is the same for a whole program.</summary>
    public static string LiveJson(int seed, int who, int hours) { Prices.On = Locks.On = true; return JsonSerializer.Serialize(Live(seed, Players[who], hours), Fields); }
    static readonly JsonSerializerOptions Fields = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

    static Life Alone(int seed, int who, int hours)
    {
        var place = new AssemblyLoadContext($"{who} {seed}", true); try { return JsonSerializer.Deserialize<Life>((string)place.LoadFromAssemblyPath(typeof(Program).Assembly.Location).GetType("Program").GetMethod(nameof(LiveJson), BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { seed, who, hours }), Fields); } finally { place.Unload(); }
    }

    static Life Live(int seed, Player me, int hours)
    {
        var life = new Life { Who = me.Name, Seed = seed, Earned = new float[hours], Costs = new float[hours], Orders = new float[hours], Olds = new float[hours] }; var r = new Rand((ulong)(seed * 7919 + Array.IndexOf(Players, me) * 104729)); var save = Save.New(seed); save.Hours = 5.5; var world = save.Wake();
        double played = 0; int outing = 0, rank = 0, told = 0, asked = 0, none = 0; var done = new HashSet<string>(); float income = 0; var have = new HashSet<string> { "rod_alder", "reel_pebble", "float_quill", "float_reed" }; var taste = new Dictionary<string, float>(); var paid = new Dictionary<string, (float Rate, float Hours)>(); var bring = new Dictionary<(string, string), float>(); var tries = new Dictionary<(int, int, int), int>();   // How often an old fish was tried in vain in these days: then another one has its turn.
       
        int Hour() => Math.Min(hours - 1, (int)played); void New(string what, string id, double at, float value = 0) => life.Events.Add(new Event { At = at, What = what, Id = id, Value = value, Day = (float)(world.Hours / 24) });
        // Paying for what is used up. Whoever cannot pay goes without.
        bool Spend(float price, string what) { if (save.Money + 0.001f < price) return false; save.Money -= price; life.Costs[Hour()] += price; life.Spent[what] = life.Spent.GetValueOrDefault(what) + price; life.Lowest = Math.Min(life.Lowest, save.Money); return true; }
        bool Stock(string id, int least, int pieces, float price, string what) { while (save.Has(id) < least) { if (!Spend(price, what)) return save.Has(id) > 0; save.Add(id, pieces); } return true; }
        bool MayRow() => save.OwnBoat || Standing.Of(save) >= Standing.ForBoat && save.Money > Save.Hire * 3;

        // What is still missing and of use: a lure needs a spinning rod, a weight a bottom rod, a sounder a boat.
        List<(string Id, float Price, bool Case)> Wishes()
        {
            int now = Standing.Of(save); bool Way_(Way w) => save.Rods.Exists(o => o.Kind.Way == w); bool At(Ware w) => me.Lake && SoldAt(w, 0) || me.Tarn && save.Pass && SoldAt(w, 1) || me.River && save.River && SoldAt(w, 2) || !me.Lake && !save.Pass && SoldAt(w, 0) && !InCase(w);
            var list = Durables.Where(w => w.Price > 0 && w.Rank <= now && !have.Contains(w.Id) && At(w) && (!(w is Lure) || Way_(Way.Spin)) && (!(w is Sinker s) || Way_(Way.Bottom) && (s.Grams < 80 || s.Grams > 120 && save.Rods.Exists(o => o.Kind.CastMax > 200) || s.Grams < 120 && save.Rods.Exists(o => o.Kind.CastMax > 100)))).Select(w => (w.Id, save.Asks(w), InCase(w))).ToList();
            if (!save.Pass && now >= Standing.ForTrail && me.Tarn) list.Add(("pass", Save.PassCosts, false)); if (!save.River && now >= Standing.ForRiver && me.River) list.Add(("river", Save.RiverCosts, false)); if (me.Lake) { if (!save.OwnBoat && now >= Standing.ForBoat) list.Add(("own boat", Save.BoatCosts, true)); if (!save.Sounder && now >= Standing.ForSounder) list.Add(("sounder", Save.SounderCosts, true)); }
            foreach (var g in Shop.Gear) if (!save.Owns(g.Id) && g.Rank <= now && At(g) && (g.Id == Shop.Alarms ? Way_(Way.Bottom) && save.Reels.Count > 1 : g.Id == Shop.Staff ? save.Owns(Shop.Waders) : me.Tarn && save.Pass) && (g.Id != Shop.Flies || Way_(Way.Spin))) list.Add((g.Id, save.Asks(g), g.Case));
            return list;
        }
        float Wish(string id, float price) { if (!taste.TryGetValue(id, out float t)) taste[id] = t = r.Range(0.75f, 1.35f); return price * t; }
        void Buy()
        {
            bool first = !me.Wastes && save.Rods.Count + save.Reels.Count < 3;   // The first money is saved for a rod or a reel, by whoever thinks about it.
            var w = Wishes().Where(x => !first || x.Id.StartsWith("rod") || x.Id.StartsWith("reel")).OrderBy(x => Wish(x.Id, x.Price)).FirstOrDefault(); float keep = Math.Min(20, 8 + (float)played * 2); if (w.Id == null || save.Money < w.Price + keep) return; save.Money -= w.Price; have.Add(w.Id); New("item", w.Id, played, w.Price); if (w.Case) life.Events[^1].What = "item"; string id = w.Id;
            if (id == "pass") save.Pass = true; else if (id == "river") save.River = true; else if (id == "own boat") save.OwnBoat = true; else if (id == "sounder") save.Sounder = true; else if (Array.Find(Shop.Gear, x => x.Id == id) is Gear gear) { save.Money += w.Price; save.Buy(gear); } else if (id.StartsWith("rod_")) { save.Own(Shop.Find(Shop.Rods, id)); if (Shop.Find(Shop.Rods, id).Way == Way.Spin) { have.Add("lure_spinner"); have.Add("lure_midge"); } if (Shop.Find(Shop.Rods, id).Way == Way.Bottom) have.Add("sink_30"); } else if (id.StartsWith("reel_")) save.Reels.Add(NewReel(id)); else save.Add(id, 1);
        }

        Order Fits(Catch c, int at) => save.Orders.Find(x => x.At == at && x.Kind == c.Kind && x.Done < x.Count && c.Weight >= x.AtLeast);
        float Deliver(Catch c) { var o = save.Best(c); float sold = save.Sell(c); if (o != null) life.Orders[Hour()] += sold; return sold; }
        bool Near(Shoal o) => world.Water != 2 || !River.InSide(o.Home.X, o.Home.Y) || save.Owns(Shop.Staff) && save.Owns(Shop.Waders);
        World Go(int water) { var w = save.Travel(world, water); save.DayBegins(Sky.Day(w.Hours)); foreach (var c in save.Net.ToList()) life.Earned[Hour()] += Deliver(c); return w; }

        while (played < hours)
        {
            // The morning: what the kitchen wants, and the talk.
            save.DayBegins(Sky.Day(world.Hours)); foreach (var h in world.Shoals.Talk(world.Hours, false, Standing.Of(save) >= Standing.Known ? 4 : 3, Standing.Of(save) >= Standing.ForEvenings)) save.Learn(world, h.Fish, h.Clue);
            foreach (var q in save.Reels) { if (q.LineWear > me.Mends || q.LineLeft < q.Full * 0.6f) { if (Spend(q.Line.Price, "line")) q.FillLine(q.Line); } if ((q.Broken || q.Gears + q.Brake > 1.6f * me.Mends || q.Bearings > 1.2f * me.Mends) && Spend(q.MendPrice, "repairs")) { q.Gears = q.Bearings = q.Brake = q.Grease = 0; q.Broken = false; } }
            foreach (var q in save.Rods) { if (q.Broken && Spend(Splice(q), "repairs")) { q.Broken = false; q.Blank = Math.Min(0.95f, q.Blank + 0.15f); } if (q.Guides > me.Mends && Spend(q.MendPrice, "repairs")) q.Guides = 0; } Buy();

            // An old fish, when its place is known for these days, and its hour.
            var tale = !me.Hunts ? null : save.Tales.Where(t => t.Lake == world.Seed && !t.Kept && t.Moon == Shoals.MoonOf(world.Hours) && t.Hour >= 0 && world.Shoals.All.Exists(o => o.Old && o.Number == t.Number && o.Fish.Count > 0 && Near(o)) && (world.Water != 1 || save.Sleeps || t.Hour is > 7 and < 22) && (MayRow() || !Lake.FarOut(world.Shoals.All.Find(o => o.Old && o.Number == t.Number).Home)) && Fit(save, t) != null).OrderByDescending(t => (t.Bait >= 0 ? 2 : 1) * (t.Met == 0 ? 2 : 1) * Species.Find(t.Kind).Trophy * Species.Find(t.Kind).Price * MathF.Pow(0.6f, tries.GetValueOrDefault((t.Lake, t.Number, t.Moon)))).FirstOrDefault(); double since = played - (life.Events.Count > 0 ? life.Events[^1].At : 0); bool hunt = tale != null && r.Next() < (since > 1 ? 1 : 0.7f); asked++; if (tale == null) none++;   // Whoever has seen nothing new for an hour goes for an old fish.
            bool Can(Plan p) => save.Rods.Exists(o => o.Kind.Way == p.Way && !o.Broken) && (p.Needs == null || save.Rods.Exists(o => o.Id == p.Needs)) && (p.River ? me.River && save.River && (p.Sinker == null || have.Contains(p.Sinker)) : p.Tarn ? me.Tarn && save.Pass : me.Lake || !save.Pass) && (!p.Boat || MayRow()) && (p.Way == Way.Spin ? have.Contains(p.Lure) || Shop.Find(Shop.Lures, p.Lure).Tied != null && save.Has(p.Lure) > 0 : p.Way == Way.Bottom || have.Contains(p.Float));
            // Whoever has little money uses up what is in the box before opening another tin. The careless one does not think of it.
            bool Box(Plan p) => p.Lure != null ? save.Has(p.Lure) > 0 : save.Has("bait_" + p.Bait) >= 8 && save.Has(p.Hook) > 0; bool poor = save.Money < 25 && !me.Wastes;
            var can = Plans.Where(Can).ToList(); if (poor && can.Exists(Box)) can.RemoveAll(p => !Box(p)); var fresh = can.Where(p => !paid.ContainsKey(p.Name)).ToList(); Plan plan = fresh.Count > 0 && r.Next() < 0.45f ? fresh[r.Pick(fresh.Count)] : r.Next() < me.Wise && paid.Count > 0 ? can.OrderByDescending(p => paid.TryGetValue(p.Name, out var b) ? b.Rate : 0).First() : can[r.Pick(can.Count)];
            var rise = world.Shoals.Now(world.Hours + 0.5); if (rise != null && r.Next() < 0.5f) { var fit = can.Where(p => p.Water == world.Water && Array.IndexOf(rise.Like, p.Lure != null ? Shop.Find(Shop.Lures, p.Lure).Kind : p.Bait) >= 0).ToList(); if (fit.Count > 0) plan = fit[r.Pick(fit.Count)]; }
            var ask = save.Orders.Where(o => o.Done < o.Count && can.Exists(p => bring.ContainsKey((p.Name, o.Kind)))).OrderByDescending(o => o.Pays * (o.Count - o.Done) * can.Max(p => bring.GetValueOrDefault((p.Name, o.Kind)))).FirstOrDefault(); if (ask != null && r.Next() < 0.35f) plan = can.OrderByDescending(p => bring.GetValueOrDefault((p.Name, ask.Kind))).First();
            Shoal goal = null; if (hunt) { var key = (tale.Lake, tale.Number, tale.Moon); tries[key] = tries.GetValueOrDefault(key) + 1; goal = world.Shoals.All.Find(s => s.Old && s.Number == tale.Number); plan = Fit(save, tale); plan.Tarn = world.Water == 1; plan.River = world.Water == 2; plan.Boat = world.Water == 0 && Lake.FarOut(goal.Home); { double wait = ((tale.Hour - 0.3 - world.Hours % 24) % 24 + 24) % 24; if (world.Water == 1 && !save.Sleeps && Sky.HourOfDay(world.Hours) + wait > 24) { world = Go(0); world.Pass(((5 - world.Hours % 24) % 24 + 24) % 24); world = Go(1); wait = ((tale.Hour - 0.3 - world.Hours % 24) % 24 + 24) % 24; goal = world.Shoals.All.Find(s => s.Old && s.Number == tale.Number); } world.Pass(wait); } if (goal.Fish.Count == 0) { hunt = false; goal = null; plan = can[r.Pick(can.Count)]; } }
            int water = plan.Water; if (world.Water != water) world = Go(water); if (!hunt && world.Water == 1 && !save.Sleeps && (Sky.HourOfDay(world.Hours) is > 21 or < 4.5)) { world = Go(0); world.Pass(((5 - world.Hours % 24) % 24 + 24) % 24); world = Go(1); } if (!hunt && Sky.HourOfDay(world.Hours) is > 22 or < 4.5 && !(me.Wastes && r.Next() < 0.3f)) world.Pass(((5 - world.Hours % 24) % 24 + 24) % 24);

            // Bait, hooks, leaders. Whoever has nothing left takes the worms that the hut gives.
            float seconds = played < 1 ? 300 : 900; bool Suits(OwnRod o) => o.Kind.Sold != 4 || plan.River; var rod = save.Rods.Where(o => o.Kind.Way == plan.Way && !o.Broken && Suits(o)).OrderByDescending(o => plan.Lure != null && Shop.Find(Shop.Lures, plan.Lure).Grams < 8 || plan.Tarn && !hunt || plan.River && plan.Way == Way.Bottom && plan.Sinker != null && Shop.Find(Shop.Sinkers, plan.Sinker).Grams < 100 ? -o.Kind.Load : o.Kind.Load).First(); bool strong = rod.Kind.Load > 5; bool Turns(OwnReel o) => o.Kind.Sold != 4 || plan.River && (o.Kind.Free ? plan.Way == Way.Float : plan.Way != Way.Float); var reel = strong ? save.Reels.Where(o => !o.Broken && Turns(o)).OrderByDescending(o => o.Kind.Free ? 99 : o.Kind.Brake).FirstOrDefault() : save.Reels.Where(o => !o.Broken && Turns(o)).OrderBy(o => Math.Abs(o.Kind.Brake - rod.Kind.Load * 1.35f)).FirstOrDefault(); if (reel == null) { life.Stuck++; reel = save.Reels[0]; reel.Broken = false; }
            string leader = Tied(plan.Leader, rod, reel); bool ready = Stock(leader, 2, 1, Shop.Find(Shop.Lines, leader).LeaderPrice, "hooks and leaders"); if (plan.Lure == null) { ready &= Stock(plan.Hook, 2, 5, Shop.Find(Shop.Hooks, plan.Hook).Price * 5, "hooks and leaders"); var tin = Shop.Baits.First(b => b.Bait == plan.Bait); ready &= Stock(tin.Id, (int)(seconds / 40), tin.Pieces, tin.Price, "bait"); if (plan.Feeds) Stock("feed", me.Wastes ? 6 : 3, Shop.FeedBalls, Shop.FeedPrice, "bait"); }
            if (plan.Lure != null && Shop.Find(Shop.Lures, plan.Lure).Tied == null) ready &= Stock(plan.Lure, 1, 1, Shop.Find(Shop.Lures, plan.Lure).Price, "lures and floats"); else if (plan.Lure != null) ready &= save.Has(plan.Lure) > 0; else if (plan.Way == Way.Float) ready &= Stock(plan.Float, 1, 1, Shop.Find(Shop.Floats, plan.Float).Price, "lures and floats"); else if (plan.Sinker != null) ready &= Stock(plan.Sinker, 1, 1, Shop.Find(Shop.Sinkers, plan.Sinker).Price, "lures and floats"); else ready &= Stock(rod.Kind.CastMax > 100 && have.Contains("sink_60") ? "sink_60" : "sink_30", 1, 1, 3.5f, "lures and floats");
            if (!ready)
            {
                // Nothing left to fish with: back to the lake, a few worms from the hut, in the morning if there were none today.
                life.Wormless++; hunt = false; goal = null; if (world.Water != 0) world = Go(0); plan = Plans[0].Clone(); rod = save.Rods.Where(o => o.Kind.Way == Way.Float && !o.Broken).DefaultIfEmpty(save.Rods[0]).First(); if (rod.Broken) { life.Stuck++; rod.Broken = false; }
                if (save.Has("bait_RedWorm") < 5 && !Stock("bait_RedWorm", 5, Shop.Baits[0].Pieces, Shop.Baits[0].Price, "bait") && !save.Handful()) world.Pass(((5 - world.Hours % 24) % 24 + 24) % 24); save.DayBegins(Sky.Day(world.Hours)); if (save.Has("bait_RedWorm") < 5) life.Stuck++;
                if (save.Has(plan.Hook) < 1) plan.Hook = Shop.Hooks.FirstOrDefault(h => h.Size > 8 && save.Has(h.Id) > 0)?.Id ?? plan.Hook; leader = Tied("line_12", rod, reel); if (save.Has(leader) < 1) leader = Shop.Lines.FirstOrDefault(l => save.Has(l.Id) > 0)?.Id ?? leader; plan.Leader = leader;
            }
            if (plan.Boat && !save.OwnBoat && !save.MayRow(world.Hours)) { if (Spend(Save.Hire, "travel")) save.BoatDay = Sky.Day(world.Hours); else { plan = can.First(p => !p.Boat); goal = null; } }

            // The outing itself. What comes into the net is judged at once, and sold on the way back.
            var manner = new Manner { React = me.React, Share = played < me.Learns ? 0.70f : 0.76f, Shut = r.Next() < me.Shuts, Hand = played < me.Learns ? Hand.Beginner : Hand.Practised }; float money = 0, sum = 0; double began = played; float tin0 = save.Money; Trip mine = null; var fish = new List<Catch>();
            float Sells(Catch c, Shoal from, World w)
            {
                float got = save.Landed(c, w, from); bool first = !save.Journal.Exists(j => j.Kind == c.Kind && j.Caught > 0); if (save.Note(c) && !first) New("record", c.Kind, played, c.Weight); if (first) New("kind", c.Kind, played);
                if (c.Called != null)
                {
                    int met = save.About(from, w.Seed).Met; New(met < 2 ? "old fish" : "old fish again", c.Called, played, c.Weight); life.Met++;
                    if (met < me.Keeps || c.Species.Back) got += save.Release(c, w, from); else { save.Keep(c, w, from); got += save.Sell(c); } life.Olds[Hour()] += got; life.Events[^1].Kind = c.Kind; life.Events[^1].Paid = got; return got;
                }
                if (c.Species.Back) return got + save.Release(c, w, from); save.Keep(c, w, from); return save.Best(c) == null && Enumerable.Range(0, 3).Any(a => a != save.Water && Fits(c, a) != null) ? got : got + Deliver(c);   // What the other shop asks for stays in the keepnet until one gets there.
            }
            if (save.Owns(Shop.Tube) && world.Water == 1 && plan.Way != Way.Bottom) { plan = plan.Clone(); plan.Boat = true; }   // And whoever has the float tube goes out in it.
            Stands = save.Owns(Shop.Waders) && plan.Way == Way.Float && !plan.Boat ? Lake.Waders : 0;   // Whoever has waders walks out in them.
            // With the alarms a bottom rod lies beside the other one: for the old fish that is looked for, if it feeds near the bottom, and else for whatever is large. In the hands is a float.
            Plan low = null; OwnRod lowRod = null; OwnReel lowReel = null; string lowTied = null; bool deep = goal != null && goal.Depth > Lake.Depth(goal.Home) - 0.7f;
            if (save.Owns(Shop.Alarms) && world.Water == 0 && !plan.Boat && ready && (plan.Way == Way.Float || plan.Way == Way.Bottom && deep))
            {
                lowRod = save.Rods.Where(o => o.Kind.Way == Way.Bottom && !o.Broken).OrderByDescending(o => o.Kind.Load).FirstOrDefault(); lowReel = save.Reels.Where(o => !o.Broken).OrderByDescending(o => o.Kind.Brake).FirstOrDefault(); var handRod = save.Rods.Where(o => o.Kind.Way == Way.Float && !o.Broken).OrderByDescending(o => o.Kind.Load).FirstOrDefault(); var handReel = save.Reels.Where(o => !o.Broken && o != lowReel).OrderBy(o => handRod == null ? 0 : Math.Abs(o.Kind.Brake - handRod.Kind.Load * 1.35f)).FirstOrDefault();
                if (lowRod != null && lowReel != null && handRod != null && handReel != null)
                {
                    low = hunt && deep && (int)plan.Bait < Shop.Naturals ? plan.Clone() : Plans.First(p => p.Name == "feeder with crawlers").Clone(); low.Way = Way.Bottom; lowTied = Tied(low.Leader, lowRod, lowReel);
                    if (plan.Way == Way.Bottom) { var other = can.Where(p => p.Way == Way.Float && !p.Tarn && !p.Boat && !p.Lilies).OrderByDescending(p => paid.TryGetValue(p.Name, out var b) ? b.Rate : 0).FirstOrDefault(); if (other == null) low = null; else { plan = other; hunt = false; life.Hunts++; } }
                    if (low != null) { rod = handRod; reel = handReel; leader = Tied(plan.Leader, rod, reel); var tin = Shop.Baits.First(b => b.Bait == low.Bait); Stock(tin.Id, 12, tin.Pieces, tin.Price, "bait"); Stock(lowTied, 2, 1, Shop.Find(Shop.Lines, lowTied).LeaderPrice, "hooks and leaders"); Two = Lay(low, world, lowRod, lowReel, manner, seed * 1000 + 500 + outing, r, null); if (goal != null && deep) Two.Spot = goal.Home; }
                }
            }
            Staffed = save.Owns(Shop.Staff); var second = Two; void Net(Trip t, float at) { mine = t; played = began + at / 3600; float got = Sells(t.InHand, t.From, world); money += got; life.Earned[Hour()] += got; fish.Add(t.InHand); var dear = Wishes().Where(x => x.Id.StartsWith("rod") || x.Id.StartsWith("reel")).Select(x => x.Price).DefaultIfEmpty(999).Min(); if (life.FirstWorth < 0 && save.Money >= dear) life.FirstWorth = (float)played; }
            if (Two != null) Two.Net = Net; var did = Fish(plan, world, rod, reel, manner, seconds, seed * 1000 + outing++, r, save.Sounder, goal, Net); Two = null; if (second != null) { var o = second.Got; save.Add("bait_" + low.Bait, -Math.Min(o.Baits, save.Has("bait_" + low.Bait))); if (o.Balls > 0) save.Add("feed", -Math.Min(o.Balls, save.Has("feed"))); if (o.Leaders > 0) save.Add(lowTied, -Math.Min(o.Leaders, save.Has(lowTied))); if (o.Weights > 0) save.Add("sink_30", -Math.Min(o.Weights, save.Has("sink_30"))); did.Lost += o.Lost; did.Spooled += o.Spooled; } played = began + did.Seconds / 3600;

            // What was used up and lost.
            float dearest = 0; if (plan.Lure == null) save.Add("bait_" + plan.Bait, -Math.Min(did.Baits, save.Has("bait_" + plan.Bait))); if (did.Balls > 0) save.Add("feed", -Math.Min(did.Balls, save.Has("feed"))); if (did.Leaders > 0) save.Add(leader, -Math.Min(did.Leaders, save.Has(leader))); if (did.Hooks > 0) save.Add(plan.Hook, -Math.Min(did.Hooks, save.Has(plan.Hook))); if (did.Lures > 0) save.Add(plan.Lure, -Math.Min(did.Lures, save.Has(plan.Lure))); if (did.Floats > 0) save.Add(plan.Float, -Math.Min(did.Floats, save.Has(plan.Float))); if (did.Weights > 0) save.Add(plan.Sinker ?? "sink_30", -Math.Min(did.Weights, save.Has(plan.Sinker ?? "sink_30")));
            if (did.Lost > 0) dearest = did.Metres > 40 ? reel.Line.Price : 0; if (did.Rod) { life.RodBroke++; dearest += Splice(rod); } if (did.Reel) { life.ReelBroke++; dearest += reel.MendPrice; } if (did.Floats > 0) dearest += Shop.Find(Shop.Floats, plan.Float).Price; life.DearLoss = Math.Max(life.DearLoss, dearest); life.Lost += did.Lost; life.Spooled += did.Spooled; if (hunt) life.Hunts++;
            float h1 = did.Seconds / 3600; life.There[world.Water] += h1; if (began > 40) life.Later[world.Water] += h1; if (goal == null) { paid.TryGetValue(plan.Name, out var was); float w0 = Math.Min(was.Hours, 1); paid[plan.Name] = ((was.Rate * w0 + money) / (w0 + h1), was.Hours + h1); foreach (var g in fish.GroupBy(f => f.Kind)) bring[(plan.Name, g.Key)] = 0.6f * bring.GetValueOrDefault((plan.Name, g.Key)) + 0.4f * g.Count() / h1; }
            string name = hunt ? "old fish" : plan.Name; if (!life.By.TryGetValue(name, out var by)) life.By[name] = by = new float[3]; by[0] += money; by[1] += h1; by[2] += fish.Count; played += 90 / 3600.0;
            int now2 = Standing.Of(save); while (rank < now2) New("standing", Standing.All[++rank].Name, played);
            foreach (var step in Standing.All) for (int i = 0; i < step.Asks.Length; i++) { var deed = step.Asks[i](save); if (deed.Done && done.Add(step.Name + i)) New("deed", string.Format(deed.Text, $"{deed.Need} kg"), played); }
            while (told < Math.Min(hours, (int)(played / 10) * 10)) { told += 10; life.Paths.Add(new[] { told, save.Delivered, save.Tales.Count(t => t.Met > 0), save.Journal.Count(j => Standing.Mark(j) == 3), save.Journal.Count(j => Standing.Mark(j) >= 2), save.Journal.Max(j => j.Heaviest), rank }); }
        }
        life.Left = save.Money; life.Untold = none / (float)Math.Max(1, asked); return life;
    }

    /// <summary>What it costs to mend a broken rod.</summary>
    static float Splice(OwnRod o) => o.SplicePrice;

    /// <summary>How somebody goes for an old fish with what they own, or nothing where the tackle is much too weak for it or a rod is missing.</summary>
    static Plan Fit(Save save, Tale t)
    {
        var k = Species.Find(t.Kind); var bait = t.Bait >= 0 ? (Bait)t.Bait : k.Water == 1 && save.Has("lure_nymph") > 0 && save.Rods.Exists(o => o.Kind.Way == Way.Spin && !o.Broken) ? Bait.Midge : k.Id is "bluegill" or "grayling" or "whitefish" ? Bait.RedWorm : Bait.Nightcrawler; bool lure = Shop.IsLure((int)bait); var way = lure ? Way.Spin : bait == Bait.Boilie ? Way.Bottom : Way.Float; if (k.Water == 2) return FitRiver(save, t, k);
        var rod = save.Rods.Where(o => o.Kind.Way == way && !o.Broken).OrderByDescending(o => o.Kind.Load).FirstOrDefault(); var reel = save.Reels.Where(o => !o.Broken).OrderByDescending(o => o.Kind.Brake).FirstOrDefault(); if (rod == null || reel == null) return null; string leader = k.Trophy > 2.5f ? "strong" : k.Trophy > 1.3f ? "line_18" : "line_14", hook = k.Id == "carp" ? "hook_6" : k.Trophy > 1.3f ? "hook_4" : k.Mouth > 0.08f ? "hook_8" : "hook_12";
        if (2.2f * Shop.Holds(rod, reel, Shop.Find(Shop.Lines, Tied(leader, rod, reel)), Shop.Find(Shop.Hooks, hook)) < k.Trophy) return null; return new Plan { Name = "old fish", Way = way, Bait = bait, Lure = lure ? (bait == Bait.Midge && save.Has("lure_nymph") > 0 ? "lure_nymph" : Shop.Lures.First(l => l.Kind == bait).Id) : null, Leader = leader, Hook = hook, Feeds = !lure };
    }

    static Plan FitRiver(Save save, Tale t, Species k)
    {
        bool Has(Way w, float load) => save.Rods.Exists(o => o.Kind.Way == w && !o.Broken && o.Kind.Load >= load); float needs = k.Id switch { "sturgeon" => 7, "chinook" => 5, "smallmouth" => 2, _ => 3.5f }; var bait = t.Bait >= 0 ? (Bait)t.Bait : k.Id is "sturgeon" ? Bait.Smelt : k.Id == "smallmouth" ? Bait.Nightcrawler : Bait.Roe;
        if (Shop.IsLure((int)bait)) return !Has(Way.Spin, needs) ? null : new Plan { Name = "old fish", River = true, Way = Way.Spin, Bait = bait, Lure = Shop.Lures.Where(l => l.Kind == bait).OrderByDescending(l => save.Has(l.Id) > 0 ? 1 : 0).ThenByDescending(l => l.Grams).First().Id, Leader = "strong" };
        if (k.Id == "sturgeon") return !Has(Way.Bottom, needs) ? null : new Plan { Name = "old fish", River = true, Way = Way.Bottom, Bait = bait, Leader = "strong", Hook = Has(Way.Bottom, 20) ? "hook_7_0" : "hook_2", Sinker = Has(Way.Bottom, 20) ? "sink_180" : "sink_60" };
        return !Has(Way.Float, needs) ? null : new Plan { Name = "old fish", River = true, Way = Way.Float, Bait = bait, Leader = "strong", Hook = k.Id == "smallmouth" ? "hook_8" : k.Id == "chinook" ? "hook_2" : "hook_4", Float = "float_steel" };
    }

    /// <summary>Only these anglers, if there are any: WHO="careless,all waters".</summary>
    static readonly string Only = Environment.GetEnvironmentVariable("WHO");
    static List<Life> Lives(int hours, IEnumerable<int> seeds, IEnumerable<int> who = null) => (who ?? Enumerable.Range(0, Players.Length).Where(w => Only == null || Only.Split(',').Contains(Players[w].Name))).SelectMany(w => seeds.Select(s => (w, s))).ToList().AsParallel().AsOrdered().WithMergeOptions(ParallelMergeOptions.NotBuffered).Select(x => Alone(x.s, x.w, hours)).ToList();

    static void Careers(int hours, int many, string path, int first = 1)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); var all = Lives(hours, Enumerable.Range(first, many)); if (path != null) File.WriteAllText(path, JsonSerializer.Serialize(all, Fields)); Console.WriteLine($"{many} lakes, {hours} hours each, {clock.Elapsed.TotalSeconds:0} s"); Tell(all, true); Targets(all);
    }
    /// <summary>Reads careers that were written down, and judges them again.</summary>
    static void Judge(string path, bool whole) { var all = JsonSerializer.Deserialize<List<Life>>(File.ReadAllText(path), Fields); Tell(all, whole); Targets(all); }
}
