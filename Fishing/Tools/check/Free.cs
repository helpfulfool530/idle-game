using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Fishing.Core;

/// <summary>The time without prices and locks: nothing at the hut may be refused, for lack of money or of standing, nothing is paid, and no word names an amount.</summary>
static partial class Program
{
    static void Free()
    {
        // Somebody who has only just come: the whole shop, the tarn, the boats and the sounder.
        Prices.On = Locks.On = false; { var n = Save.New(5); n.Money = 0; var all = Shop.Baits.Cast<Ware>().Concat(Shop.Hooks).Concat(Shop.Lines).Concat(Shop.Floats).Concat(Shop.Lures).Concat(Shop.Sinkers).Concat(Shop.Rods).Concat(Shop.Reels).ToList(); int had = all.Count(k => n.Open(k.Rank) && n.Pay(k.Price, k.Id)); n.DayBegins(3); bool boat = n.HireBoat(30), own = n.BuyBoat(), sounder = n.BuySounder(), pass = n.Open(Standing.ForTrail) && n.Pay(Save.PassCosts, "pass"); var up = n.Travel(new World(5, 30), 1); bool river = n.BuyRiver(); var down = n.Travel(up, 2); Lake.Go(0);
            Check(had == all.Count && boat && own && sounder && pass && Lake.Names.Length == 3 && World.WaterOf(up.Seed) == 1 && river && World.WaterOf(down.Seed) == 2 && n.Orders.Exists(o => o.Large) && Standing.Of(n) == 0, $"a newcomer, who stays one, takes all {had} things of the shop, walks to the tarn, goes down to the river, gets a boat for the day, one to keep and the echo sounder, and is asked for a large fish"); }
        Prices.On = false; Locks.On = true; var json = new JsonSerializerOptions { IncludeFields = true }; int refused = 0, taken = 0;
        foreach (float tin in new[] { 0f, -3, 123.45f })
        {
            var s = Save.New(3); s.Money = tin; void Take(string id, float price, int n = 1) { taken++; if (!s.Affords(price) || !s.Pay(price, id, n)) refused++; }
            foreach (var k in Shop.Baits) Take(k.Id, k.Price, k.Pieces); Take("feed", Shop.FeedPrice, Shop.FeedBalls); foreach (var k in Shop.Hooks) Take(k.Id, k.Price * 5, 5); foreach (var k in Shop.Lines) { Take(k.Id, k.LeaderPrice); Take(k.Id, k.Price); }
            foreach (var k in Shop.Floats) Take(k.Id, k.Price); foreach (var k in Shop.Lures) Take(k.Id, k.Price); foreach (var k in Shop.Sinkers) Take(k.Id, k.Price); foreach (var k in Shop.Rods) Take(k.Id, k.Price); foreach (var k in Shop.Reels) Take(k.Id, k.Price); foreach (var k in Shop.Gear) Take(k.Id, k.Price);
            foreach (var o in s.Rods) Take("repair", o.MendPrice); foreach (var o in s.Reels) Take("repair", o.MendPrice); Take("pass", Save.PassCosts);
            Check(!s.HireBoat(30) && !s.BuyBoat() && !s.BuySounder(), "the lodge still lends no boat to a newcomer");
            foreach (var k in Species.All) { var p = s.Page(k.Id); p.Caught = 3; p.Heaviest = k.Largest; } s.Delivered = 50; for (int i = 0; i < 20; i++) s.Tales.Add(new Tale { Number = i, Met = 1, Kind = "carp", Name = "x" }); taken += 3; if (!s.HireBoat(30)) refused++; if (!s.BuySounder()) refused++; if (!s.BuyBoat()) refused++;
            // Fish: the deeds count as before, and nothing is paid for them.
            s.DayBegins(4); var w = s.Wake(); int asked = s.Delivered; float brought = 0; foreach (var o in s.Asked) { var c = new Catch { Kind = o.Kind, Weight = o.AtLeast * 1.01f }; s.Net.Add(c); brought += s.Sell(c); } var good = new Catch { Kind = "perch", Weight = Species.Find("perch").Usual }; brought += s.Release(good, w, null); var again = new Catch { Kind = "perch", Weight = good.Weight, Was = good.Weight }; brought += s.Landed(again, w, null);
            Check(brought == 0 && s.Money == tin && s.Delivered == asked + s.Asked.Count && s.Tags.Count == 1 && s.Net.Count == 0, $"with {tin:0.00} in the tin: fish handed in count for the kitchen, one let go is marked, nothing is paid and the tin stays at {s.Money:0.00}");
            string text = JsonSerializer.Serialize(s, json); var back = JsonSerializer.Deserialize<Save>(text, json); Check(back.Free.Count == s.Free.Count && back.Free.Find(x => x.Id == "bait_Corn").Count == Shop.Baits.First(b => b.Bait == Bait.Corn).Pieces && back.Free.Exists(x => x.Id == "boat_own") && back.Free.Exists(x => x.Id == "pass"), $"the save knows {back.Free.Count} kinds of goods that were taken for nothing");
        }
        Check(refused == 0, $"{taken} things taken, {refused} refused");

        // With friends: the order is filled and the day has its heaviest fish, without a word of money.
        var world = new World(4, 30); using (var host = Party.Host(world, "Dana")) using (var a = Party.Join(Party.Pack(System.Net.IPAddress.Loopback, host.Port, host.Key), "Ann"))
        {
            void Run(float seconds) { for (float t = 0; t < seconds; t += 0.02f) { world.Step(0.02f); host.Step(0.02f, new Stance { Feet = new Vector3(0, 0.5f, -60), Kind = 255 }); a.Step(0.02f, new Stance { Feet = new Vector3(3, 0.5f, -60), Kind = 255 }); a.World?.Step(0.02f); System.Threading.Thread.Sleep(5); } }
            Run(1.5f); var fish = Species.All.First(k => host.Board.Takes(k.Id)); for (int i = 0; i < 400 && !host.Board.Full; i++) { if (i % 2 == 0) host.Give(fish, fish.Usual); else a.Give(fish, fish.Usual); Run(0.04f); } Run(0.6f); a.Caught(Species.Find("carp"), 3.4f); Run(0.6f); world.Pass(24); Run(0.8f);
            var said = host.News.Concat(a.News).ToList(); Check(host.Due.Count == 0 && a.Due.Count == 0 && said.Count(n => n.Contains("order is filled")) == 2 && said.Count(n => n.Contains("heaviest fish of the day")) == 2 && !said.Any(n => n.Contains('$')), "friends hear of the order and the heaviest fish, not of money: " + string.Join(" | ", a.News.Where(n => n.Contains("order") || n.Contains("heaviest"))));
        }

        // The pages are drawn by Unity, so here only: whoever writes an amount asks first whether there are any. The step "amounts" of Tour reads the pages themselves.
        string at = AppContext.BaseDirectory; while (at != null && !Directory.Exists(Path.Combine(at, "Assets", "Scripts"))) at = Path.GetDirectoryName(at); if (at == null) { Prices.On = Locks.On = true; return; }
        var bold = new List<string>(); int amounts = 0; foreach (string f in Directory.GetFiles(Path.Combine(at, "Assets", "Scripts"), "*.cs", SearchOption.AllDirectories)) { int n = 0; foreach (string line in File.ReadLines(f)) { n++; string rest = line; int from = 0; while ((from = line.IndexOf("Units.Money(", from, StringComparison.Ordinal)) >= 0) { amounts++; string before = line.Substring(Math.Max(0, from - 260), Math.Min(260, from)); if (!before.Contains("Prices.On")) bold.Add(Path.GetFileName(f) + ":" + n); from += 5; } } }
        Check(amounts > 15 && bold.Count == 0, $"{amounts} places that write an amount, each only when there are prices {string.Join(" ", bold)}"); Prices.On = Locks.On = true;
    }
}
