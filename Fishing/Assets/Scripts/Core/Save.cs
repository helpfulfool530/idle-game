using System;
using System.Collections.Generic;

namespace Fishing.Core
{
    [Serializable] public sealed class Stock { public string Id; public int Count; }
    [Serializable] public sealed class Order { public string Kind; public float AtLeast, Pays; public int Count, Done; public bool Large; /* the water at whose shop it is asked for */ public int At; /* the hotel in the valley asks, and the mule carries it there */ public bool Valley; }
    [Serializable] public sealed class Best { public string Kind; public int Caught; public float Heaviest; }

    /// <summary>Everything that lasts between trips: money, tackle, the keepnet, the journal and the orders.</summary>
    [Serializable]
    public sealed class Save
    {
        public int Seed = 1;
        public double Hours = 5.5;
        public float Money = 20;
        public List<OwnRod> Rods = new List<OwnRod>();
        public List<OwnReel> Reels = new List<OwnReel>();
        public int Rod, Reel;
        public Rig Rig = new Rig();
        /// <summary>Hooks, floats, leaders, bait and balls of feed, by their shop names.</summary>
        public List<Stock> Box = new List<Stock>();
        public List<Catch> Net = new List<Catch>();
        public List<Order> Orders = new List<Order>();
        public int OrderDay = -1;
        public List<Best> Journal = new List<Best>();
        public float Brake = 0.45f;
        /// <summary>
        /// The brake: at which share of what the weakest part of the tackle bears it gives line. So a step of the wheel (see <see cref="Wheel"/>) is felt with any reel and any
        /// leader. A save from before has none: then it is worked out from "Brake", the share of the reel's own force that was set there.
        /// </summary>
        public float Drag;
        /// <summary>Kilograms that the weakest part of the tackle in use bears, and which part that is.</summary>
        public float Bears => Shop.Bears(Rods[Rod], Reels[Reel], Rig.Leader, Rig.Barb(Rods[Rod].Kind.Way)); public Part Weakest => Shop.Weakest(Rods[Rod], Reels[Reel], Rig.Leader, Rig.Barb(Rods[Rod].Kind.Way));
        /// <summary>How many times that the reel holds when it is locked, or the arms, where they are weaker than the tackle.</summary>
        float Most => Bears > Fight.Arms ? Math.Min(Reels[Reel].MaxBrake, Fight.Arms) / Bears : Reels[Reel].MaxBrake / Bears;
        /// <summary>The share at which it gives line now, and the step of the wheel, 1 to 30.</summary>
        public float Tight { get { if (Drag <= 0) Drag = Math.Clamp(Brake * Most, 0.04f, 1.3f); return Math.Min(Drag, Most); } } public int Step { get { _ = Tight; return Wheel.Step(Drag, Most); } }
        /// <summary>Kilograms at which the brake gives line.</summary>
        public float Slips => Tight * Bears;
        /// <summary>Turns the wheel by some steps.</summary>
        public void Turn(int steps) { Drag = Wheel.Share(Math.Clamp(Step + steps, 1, Wheel.Steps), Most); Brake = Slips / Reels[Reel].MaxBrake; }
        /// <summary>The old fish that were caught, see <see cref="Shoals.Elders"/>, and how older versions of the game wrote that down.</summary>
        public List<Elder> Elders = new List<Elder>(); public List<int> Gone = new List<int>();
        /// <summary>What this angler knows of old fish, and the fish that were marked and let go.</summary>
        public List<Tale> Tales = new List<Tale>(); public List<Tag> Tags = new List<Tag>();
        /// <summary>How fast the days go by at this lake, and whether the first lesson is over.</summary>
        public float Pace = 1; public bool Taught;
        /// <summary>How fast a lure is wound in, from 0.1 to 1, and how many fillings are left of the last ball of groundbait.</summary>
        public float Winding = 0.5f; public int Packed;
        /// <summary>The water one is at, see <see cref="Lake.Names"/>, and whether the pass for the trail to the tarn is paid.</summary>
        public int Water; public bool Pass;
        /// <summary>The licence for the river, which is bought once at the hut.</summary>
        public bool River;
        /// <summary>The day on which the licence was bought, or -1.</summary>
        public int RiverDay = -1;
        /// <summary>How many fish the kitchen got that it had asked for, and the standing that was last told to the player: see <see cref="Fishing.Core.Standing"/>.</summary>
        public int Delivered, Rank;

        /// <summary>The day for which the lodge's rowing boat is hired, whether one has a boat of one's own, and the echo sounder that is clamped to either.</summary>
        public int BoatDay = -1; public bool OwnBoat, Sounder;
        /// <summary>What was bought from <see cref="Shop.Gear"/>, by its marks.</summary>
        public List<string> Gear = new List<string>(); public bool Owns(string id) => Gear.Contains(id);
        /// <summary>The rod that is not in the hands: the one that lies on the bank, or the last one that was fished with beside it.</summary>
        public Spare Spare = new Spare();
        /// <summary>Lays aside the rod in use, with its reel and what is tied on, and takes up the other one. Without one from before it is a light rod with the reel that suits it best. False if there is no second rod or reel that is whole.</summary>
        public bool Change()
        {
            bool Good(Spare s) => s != null && s.Rig != null && s.Rod >= 0 && s.Rod < Rods.Count && s.Rod != Rod && !Rods[s.Rod].Broken && s.Reel >= 0 && s.Reel < Reels.Count && s.Reel != Reel && !Reels[s.Reel].Broken; var other = Spare;
            if (!Good(other))
            {
                int rod = -1, reel = -1; float Late(int i) => (Rods[i].Kind.Way == Way.Float ? 0 : Rods[i].Kind.Way == Way.Spin ? 100 : 200) + Rods[i].Kind.Load; for (int i = 0; i < Rods.Count; i++) if (i != Rod && !Rods[i].Broken && (rod < 0 || Late(i) < Late(rod))) rod = i; if (rod < 0) return false;
                float Off(int i) => Math.Abs(Reels[i].Kind.Brake - Rods[rod].Kind.Load * 1.35f); for (int i = 0; i < Reels.Count; i++) if (i != Reel && !Reels[i].Broken && (reel < 0 || Off(i) < Off(reel))) reel = i; if (reel < 0) return false; other = new Spare { Rod = rod, Reel = reel, Rig = Rig.Copy() };
            }
            Spare = other; Swap(); return true;
        }
        /// <summary>What was laid aside is in the hands, and what was in the hands is laid aside.</summary>
        public void Swap() { var o = Spare; Spare = new Spare { Rod = Rod, Reel = Reel, Rig = Rig }; Rod = o.Rod; Reel = o.Reel; Rig = o.Rig; }
        /// <summary>How deep one stands in the water.</summary>
        public float Wades => Owns(Shop.Waders) ? Lake.Waders : Lake.Boots;
        public bool Buy(Gear k) { if (Owns(k.Id) || !Open(k.Rank) || !Pay(Asks(k), k.Id)) return false; Gear.Add(k.Id); Tie(); if (OrderDay >= 0) DayBegins(OrderDay); return true; }
        /// <summary>Whoever has the tying box replaces in the evening what the day has taken.</summary>
        void Tie() { foreach (var l in Shop.Lures) if (l.Tied != null && Owns(l.Tied) && Has(l.Id) < Shop.FliesReady) Add(l.Id, Shop.FliesReady - Has(l.Id)); }
        /// <summary>Whether one can spend the night at the water one is at. The packer has one cot, and that is his: up there it takes a tent of one's own.</summary>
        public bool Sleeps => Water != 1 || !Prices.On || Owns(Shop.Camp);
        /// <summary>What a day with the boat costs, a boat of one's own, and the sounder.</summary>
        public const float Hire = 40, BoatCosts = 2600, SounderCosts = 950;
        public bool MayRow(double hours) => OwnBoat || BoatDay == Sky.Day(hours);
        /// <summary>Hires the boat until midnight. False if there is not enough money.</summary>
        public bool HireBoat(double hours) { if (MayRow(hours)) return true; if (!Open(Standing.ForBoat) || !Pay(Hire, "boat")) return false; BoatDay = Sky.Day(hours); return true; }
        public bool BuyBoat() { if (OwnBoat || !Open(Standing.ForBoat) || !Pay(BoatCosts, "boat_own")) return false; return OwnBoat = true; }
        public bool BuySounder() { if (Sounder || !Open(Standing.ForSounder) || !Pay(SounderCosts, "sounder")) return false; return Sounder = true; }

        public const int NetHolds = 60;

        /// <summary>Whether something is there that the lodge gives from this standing on. While nothing is locked, everything is.</summary>
        public bool Open(int rank) => !Locks.On || Standing.Of(this) >= rank;

        /// <summary>What was taken at the hut while nothing had a price or nothing was locked, see <see cref="Prices"/> and <see cref="Locks"/>, and whether this save has been used in that time. How it was before stays in a copy beside it.</summary>
        public List<Stock> Free = new List<Stock>(); public bool Unpriced;

        public static Save New(int seed)
        {
            var s = new Save { Seed = seed, Money = 12, Drag = 0.6f };
            s.Rods.Add(new OwnRod { Id = "rod_alder", Blank = 0.08f, Guides = 0.15f });
            var reel = new OwnReel { Id = "reel_pebble", Gears = 0.1f, Bearings = 0.15f, Brake = 0.12f, Grease = 0.2f };
            reel.FillLine(Shop.Find(Shop.Lines, "line_16")); s.Reels.Add(reel);
            // The box from the shed holds enough for the first hours: what they bring is meant for the first rod or reel.
            s.Add("hook_16", 4); s.Add("hook_14", 5); s.Add("hook_12", 8); s.Add("hook_10", 5); s.Add("hook_8", 3); s.Add("float_quill", 2); s.Add("float_reed", 2); s.Add("line_12", 10); s.Add("line_16", 3);
            s.Add("bait_RedWorm", 60); s.Add("bait_Maggot", 40); s.Add("bait_Corn", 25); s.Add("bait_Cricket", 45); s.Add("bait_Nightcrawler", 25); s.Add("feed", 4);
            return s;
        }

        public int Has(string id) { var s = Box.Find(x => x.Id == id); return s == null ? 0 : s.Count; }
        public void Add(string id, int n)
        {
            var s = Box.Find(x => x.Id == id);
            if (s == null) Box.Add(s = new Stock { Id = id });
            if ((s.Count += n) <= 0) Box.Remove(s);
        }
        public bool Use(string id) { if (Has(id) < 1) return false; Add(id, -1); return true; }
        /// <summary>Whether something can be had. While nothing has a price, everything can.</summary>
        public bool Affords(float price) => !Prices.On || Money + 0.001f >= price;
        /// <summary>Pays for something. While nothing has a price or nothing is locked it also writes down what was taken, and how many pieces.</summary>
        public bool Pay(float price, string what, int pieces = 1)
        {
            if (!Affords(price)) return false; if (Prices.On) Money -= price; if (Prices.On && Locks.On) return true;
            var s = Free.Find(x => x.Id == what); if (s == null) Free.Add(s = new Stock { Id = what }); s.Count += pieces; return true;
        }

        /// <summary>Fills the cage of a feeder. One ball of groundbait is enough for three casts.</summary>
        public bool Pack() { if (Packed <= 0) { if (!Use("feed")) return false; Packed = 3; } Packed--; return true; }

        /// <summary>A new rod. With the first one for another kind of fishing comes what a first day with it needs. Says what that is.</summary>
        public string Own(Rod k)
        {
            bool first = !Rods.Exists(r => r.Kind.Way == k.Way); Rods.Add(new OwnRod { Id = k.Id }); if (!first || k.Way == Way.Float) return "";
            if (k.Way == Way.Spin) { Add("lure_spinner", 1); Add("lure_midge", 2); Add("line_16", 2); return "Two spinners and two midge jigs come with it."; }
            Add("sink_30", 2); Add("bait_Boilie", 10); Add("feed", 4); return "Three feeders, boilies and groundbait come with it.";
        }

        public Best Page(string kind)
        {
            var p = Journal.Find(x => x.Kind == kind);
            if (p == null) Journal.Add(p = new Best { Kind = kind });
            return p;
        }

        /// <summary>Writes a catch into the journal. True if it is the heaviest of its kind so far.</summary>
        public bool Note(Catch c)
        {
            var p = Page(c.Kind); p.Caught++;
            if (c.Weight <= p.Heaviest) return false;
            p.Heaviest = c.Weight; return true;
        }

        /// <summary>The lodge pays this share of a fish's price when it is marked and let go, and this one when a mark is read again.</summary>
        public const float ForMark = 0.4f, ForReading = 0.75f; public const int MostTags = 24;

        /// <summary>The page about an old fish. A new one is begun if there is none.</summary>
        public Tale About(Shoal s, int lake)
        {
            var t = Tales.Find(x => x.Lake == lake && x.Number == s.Number && x.Life == s.Life);
            if (t == null) Tales.Add(t = new Tale { Lake = lake, Number = s.Number, Life = s.Life, Name = s.Called, Kind = s.Kind.Id }); if (t.Bait >= 0) t.Bait = (int)s.Loves; return t;
        }

        /// <summary>Writes down one thing about an old fish. True if it was not known.</summary>
        public bool Learn(World w, Shoal s, Clue c)
        {
            var t = About(s, w.Seed); int moon = Shoals.MoonOf(w.Hours);
            switch (c)
            {
                case Clue.Place: if (t.Moon == moon && !string.IsNullOrEmpty(t.Place)) return false; t.Place = s.Where; t.Moon = moon; return true;
                case Clue.Hour: if (t.Hour >= 0) return false; t.Hour = s.Hour; return true;
                default: if (t.Bait >= 0) return false; t.Bait = (int)s.Loves; return true;
            }
        }

        /// <summary>An old fish was on the hook: now its place and its hour are known, and its bait if it was the right one.</summary>
        public void Felt(World w, Shoal s, int bait) { if (s == null || !s.Old) return; Learn(w, s, Clue.Place); Learn(w, s, Clue.Hour); if (bait == (int)s.Loves) Learn(w, s, Clue.Bait); About(s, w.Seed).Hooked++; }

        Tag TagOf(Catch c, World w) => w.Follows ? null : Tags.Find(t => t.Lake == w.Seed && t.Kind == c.Kind && t.Now == c.Weight);

        /// <summary>A fish is in the net. Knows old and marked ones again, and returns what the lodge pays for reading a mark.</summary>
        public float Landed(Catch c, World w, Shoal from)
        {
            c.Fame = Standing.Of(this); if (from != null && from.Old) { c.Called = from.Called; var t = About(from, w.Seed); if (t.Met++ == 0) t.First = c.Weight; else c.Was = t.Last; if (c.Was > 0) c.Since = t.When; t.Last = c.Weight; t.When = w.Hours; }
            else if (TagOf(c, w) is Tag g) { c.Was = g.Weight; c.Since = g.Free; }
            if (c.Was <= 0 || !Prices.On) return 0; float pay = c.Price * ForReading; Money += pay; return pay;
        }

        /// <summary>Whether the lodge marks a fish that is let go, and what it pays for that. The very small ones it does not mark.</summary>
        public static bool Marks(Catch c) => c.Class >= 1 && c.Weight >= 0.05f;
        /// <summary>For a sturgeon, which nobody may keep, the people who count them pay the whole price.</summary>
        public static float MarkPays(Catch c) => !Prices.On ? 0 : c.Species.Back ? c.Price : Marks(c) ? c.Price * ForMark : 0;

        /// <summary>Lets a fish go. Returns what it brought.</summary>
        public float Release(Catch c, World w, Shoal from)
        {
            float pay = MarkPays(c); Money += pay; if (from != null && from.Old) return pay; var t = TagOf(c, w);
            if (w.Follows || !Marks(c)) { if (from != null) w.Do(new Deed { What = Deed.Kind.Freed, Shoal = w.Shoals.All.IndexOf(from), A = c.Weight }); return pay; }
            if (t == null) { Tags.Add(t = new Tag { Kind = c.Kind, Lake = w.Seed, First = c.Weight, Begun = w.Hours }); if (Tags.Count > MostTags) { var least = t; foreach (var x in Tags) if (x != t && (least == t || Worth(x) < Worth(least))) least = x; Tags.Remove(least); } }
            t.Weight = c.Weight; t.Now = 0; t.Free = w.Hours; t.X = c.X; t.Z = c.Z; t.Times++; return pay;
        }

        static float Worth(Tag t) => t.Weight / Species.Find(t.Kind).Usual;

        /// <summary>Puts a fish into the keepnet.</summary>
        public void Keep(Catch c, World w, Shoal from)
        {
            if (TagOf(c, w) is Tag t) Tags.Remove(t); Net.Add(c);
            if (from != null && from.Old) { About(from, w.Seed).Kept = true; w.Do(new Deed { What = Deed.Kind.Kept, Shoal = w.Shoals.All.IndexOf(from) }); }
        }

        /// <summary>What has hung in the cases for a whole season after one got the licence is marked down, a little more each day, and at most by half. It reaches only those whom luck has left behind: the others have bought it by then.</summary>
        public const int SeasonIs = 300; public float Marked => River && RiverDay >= 0 && OrderDay > RiverDay + SeasonIs ? Math.Max(0.5f, 1 - 0.01f * (OrderDay - RiverDay - SeasonIs)) : 1;
        public float Asks(Ware w) => w.Case ? (float)Math.Round(w.Price * Marked / 5) * 5 : w.Price;

        /// <summary>What the pass for the trail costs, once, and the hours of walking up to the tarn or down again.</summary>
        public const float PassCosts = 30, Walk = 2; public float Trail => Owns(Shop.Mule) ? Walk / 2 : Walk;
        /// <summary>What the river licence costs, with a bunk at the landing, and the hours that the road down there takes. From the tarn one comes by the lake.</summary>
        public const float RiverCosts = 320, Road = 1.5f; public float Hike(int from, int to) => from == to ? 0 : (from == 1 || to == 1 ? Trail : 0) + (from == 2 || to == 2 ? Road : 0);
        public bool Goes(int water) => water == 0 || water == 1 && Pass || water == 2 && River;
        public bool BuyRiver() { if (River || !Open(Standing.ForRiver) || !Pay(RiverCosts, "river")) return false; River = true; if (OrderDay >= 0) DayBegins(OrderDay); return true; }

        /// <summary>Walks to another water, and gives back what waits there. Nothing happens to what is in the keepnet.</summary>
        public World Travel(World from, int to) { to = to is 1 or 2 ? to : 0; Hours = from.Hours + Hike(from.Water, to); Water = to; return Wake(); }

        /// <summary>Makes a lake as this save knows it: with the old ones that were caught and the marked ones that swim in it.</summary>
        public World Wake()
        {
            var w = new World(Seed & 0xFFFF | Water << 16, Hours) { Pace = Pace > 0 ? Pace : 1 }; int moon = Shoals.MoonOf(Hours);
            foreach (int g in Gone) if (g / 256 == moon && !Elders.Exists(e => e.Number == g % 256)) Elders.Add(new Elder { Number = g % 256, Life = 1, Since = moon + 1, Away = moon + 1 }); Gone.Clear();
            w.Shoals.Know(Elders, Hours); w.Shoals.Return(Tags, Hours);
            // What was told of a place in these days holds, although an older version of the game may have known fewer places.
            foreach (var t in Tales) if (t.Lake == w.Seed && t.Moon == moon && !string.IsNullOrEmpty(t.Place) && w.Shoals.All.Find(s => s.Old && s.Number == t.Number && s.Life == t.Life) is Shoal s && s.Where != null) t.Place = s.Where;
            return w;
        }

        /// <summary>
        /// Nobody goes home for want of money. Whoever has neither bait nor the price of a tin finds a few worms at the hut in the morning, and a hook and a leader if
        /// there are none left: with the first rod that is enough to earn the next tin. True if something was given.
        /// </summary>
        public bool Handful()
        {
            if (!Prices.On || Money >= Shop.Baits[0].Price || Has(Shop.Baits[0].Id) >= 10) return false; Add(Shop.Baits[0].Id, 10 - Has(Shop.Baits[0].Id));
            if (!Array.Exists(Shop.Hooks, h => Has(h.Id) > 0)) Add("hook_12", 2); if (!Array.Exists(Shop.Lines, l => l.Strength < 2 && Has(l.Id) > 0)) Add("line_12", 2); if (!Array.Exists(Shop.Floats, f => Has(f.Id) > 0)) Add("float_quill", 1); return true;
        }

        /// <summary>What the shop of the water one is at asks for today. The mule carries fish to the other one, too.</summary>
        public List<Order> Asked => Orders.FindAll(Reaches); bool Reaches(Order o) => o.At == Water || Owns(Shop.Mule);

        /// <summary>Each shop asks for three things a day, and pays more than the market: the hut for the kitchen of the lodge, the packer for the camps on the trail. They want fish of their own water, and of somebody who has the pass one fish of the other.</summary>
        public void DayBegins(int day)
        {
            if (River && RiverDay < 0) RiverDay = day; if (day != OrderDay) { Handful(); Tie(); OrderDay = day; Orders.Clear(); } for (int at = 0; at < 3; at++) { if (!Goes(at)) continue; if (!Orders.Exists(o => o.At == at)) Ask(day, at); if (Owns(Shop.Mule) && !Orders.Exists(o => o.At == at && o.Valley)) Valley(day, at); }
        }

        /// <summary>What the landing can ask for: no sturgeon, which all go back, and of salmon only those that are coming up now.</summary>
        static bool InRiver(Species k, int day) => k.LivesAt(2) && !k.Back && (!k.Runs || Runs.Season(k, day) >= 0.35f);

        void Ask(int day, int at)
        {
            var r = new Rand((ulong)(Seed * 1000 + day + at * 7001)); int rank = Standing.Of(this), n = 0; while (n < 3)
            {
                int from = Pass && n == 2 && at < 2 ? 1 - at : at; var kinds = Array.FindAll(Species.All, q => from == 2 ? InRiver(q, day) : q.Water == from); var k = kinds[r.Pick(kinds.Length)];
                if (k.Id == "shiner" || Orders.Exists(o => o.At == at && o.Kind == k.Id)) continue;
                // Whom a shop knows, it trusts with something large, and a master with two such things.
                if (n == 0 && Open(Standing.ForLarge) || n == 1 && rank >= Standing.ForSecond) { if (k.Trophy < 0.5f) continue; float big = (float)Math.Round((k.Usual + k.Trophy) / 2 * r.Range(0.95f, 1.35f), 2); Orders.Add(new Order { At = at, Kind = k.Id, AtLeast = big, Count = 1, Large = true, Pays = (float)Math.Round((6 + k.Price * big * 9) * (1 + 0.35f * rank)) }); n++; continue; }
                float least = (float)Math.Round(k.Usual * r.Range(0.6f, 1.5f), 2); int count = k.Usual < 0.25f ? 2 + r.Pick(3) : 1 + r.Pick(2);
                Orders.Add(new Order { At = at, Kind = k.Id, AtLeast = least, Count = count, Pays = (float)Math.Round((1 + k.Price * least * 2.6f) * (1 + 0.4f * rank)) }); n++;
            }
        }

        /// <summary>The open order that pays most for a fish, or none.</summary>
        public Order Best(Catch c) { Order best = null; foreach (var x in Orders) if (Reaches(x) && x.Kind == c.Kind && x.Done < x.Count && c.Weight >= x.AtLeast && (best == null || x.Pays > best.Pays)) best = x; return best; }

        /// <summary>The hotel in the valley wants one large fish from each water, and pays more for it than the lodge.</summary>
        void Valley(int day, int at)
        {
            var r = new Rand((ulong)(Seed * 1000 + day + at * 7001 + 500009)); var kinds = Array.FindAll(Species.All, q => (at == 2 ? InRiver(q, day) : q.Water == at) && q.Trophy >= 0.5f && !Orders.Exists(o => o.At == at && o.Large && o.Kind == q.Id)); var k = kinds[r.Pick(kinds.Length)];
            float big = (float)Math.Round((k.Usual + k.Trophy) / 2 * r.Range(1, 1.3f), 2); Orders.Add(new Order { At = at, Kind = k.Id, AtLeast = big, Count = 1, Large = true, Valley = true, Pays = (float)Math.Round((8 + k.Price * big * 10) * (1 + 0.35f * Standing.Of(this))) });
        }

        /// <summary>Sells one fish, to an open order if it fits one, else to the market. Returns what it brought: nothing while nothing has a price.</summary>
        public float Sell(Catch c)
        {
            var o = Best(c);
            float price = Prices.On ? c.Price : 0;
            if (o != null) { o.Done++; Delivered++; if (Prices.On) price = Math.Max(price, o.Pays); }
            Net.Remove(c); Money += price; return price;
        }
    }
}
