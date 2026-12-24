using System;
using System.Collections.Generic;

namespace Fishing.Core
{
    [Serializable] public sealed class Stock { public string Id; public int Count; }
    [Serializable] public sealed class Order { public string Kind; public float AtLeast, Pays; public int Count, Done; }
    [Serializable] public sealed class Best { public string Kind; public int Caught; public float Heaviest; }

    /// <summary>Everything that lasts between trips: money, tackle, the keepnet, the journal and the orders.</summary>
    [Serializable]
    public sealed class Save
    {
        public int Seed = 1;
        public double Hours = 5.5;
        public float Money = 25;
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
        /// <summary>The old fish that were caught, see <see cref="Shoals.Gone"/>.</summary>
        public List<int> Gone = new List<int>();

        public const int NetHolds = 60;

        public static Save New(int seed)
        {
            var s = new Save { Seed = seed };
            s.Rods.Add(new OwnRod { Id = "rod_alder", Blank = 0.08f, Guides = 0.15f });
            var reel = new OwnReel { Id = "reel_pebble", Gears = 0.1f, Bearings = 0.15f, Brake = 0.12f, Grease = 0.2f };
            reel.FillLine(Shop.Find(Shop.Lines, "line_16")); s.Reels.Add(reel);
            s.Add("hook_14", 5); s.Add("hook_12", 5); s.Add("hook_10", 3); s.Add("float_quill", 2); s.Add("float_reed", 1); s.Add("line_12", 6);
            s.Add("bait_RedWorm", 25); s.Add("bait_Maggot", 40); s.Add("bait_Corn", 20); s.Add("feed", 4);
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
        public bool Pay(float price) { if (Money + 0.001f < price) return false; Money -= price; return true; }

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

        /// <summary>The lodge kitchen asks for three things each day, and pays more than the market.</summary>
        public void DayBegins(int day)
        {
            if (day == OrderDay) return;
            OrderDay = day; Orders.Clear(); var r = new Rand((ulong)(Seed * 1000 + day));
            while (Orders.Count < 3)
            {
                var k = Species.All[r.Pick(Species.All.Length)];
                if (k.Id == "shiner" || Orders.Exists(o => o.Kind == k.Id)) continue;
                float at = (float)Math.Round(k.Usual * r.Range(0.6f, 1.5f), 2); int n = k.Usual < 0.25f ? 2 + r.Pick(3) : 1 + r.Pick(2);
                Orders.Add(new Order { Kind = k.Id, AtLeast = at, Count = n, Pays = (float)Math.Round(4 + k.Price * at * 2.4f) });
            }
        }

        /// <summary>Sells one fish, to an open order if it fits one, else to the market. Returns what it brought.</summary>
        public float Sell(Catch c)
        {
            var o = Orders.Find(x => x.Kind == c.Kind && x.Done < x.Count && c.Weight >= x.AtLeast);
            float price = c.Price;
            if (o != null) { o.Done++; price = Math.Max(price, o.Pays); }
            Net.Remove(c); Money += price; return price;
        }
    }
}
