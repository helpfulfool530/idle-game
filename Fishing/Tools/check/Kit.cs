using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Fishing.Core;

/// <summary>The things of the special case that are bought once: what each of them changes, that an old save opens without them, and the word that starts the game with prices.</summary>
static partial class Program
{
    static void Kit()
    {
        Prices.On = Locks.On = false; Prices.Ask(new[] { "CedarHollow", "-screen-width", "1920" }); bool stays = !Prices.On && !Locks.On; Prices.Ask(new[] { "CedarHollow", Prices.Word }); Check(stays && Prices.On && Locks.On, "without the word nothing has a price; with it there are prices and locks");
        var goods = Shop.Rods.Cast<Ware>().Concat(Shop.Reels).Concat(Shop.Gear).ToList(); var case_ = goods.Where(k => k.Case).ToList();
        Check(case_.All(k => !string.IsNullOrEmpty(k.Opens) && k.Opens.Length <= 32 && !k.Opens.EndsWith(".")) && case_.Select(k => k.Opens).Distinct().Count() == case_.Count, $"each of the {case_.Count} things of the case says in a few words of its own what it opens");
        foreach (int at in new[] { 0, 1 }) { var shelf = Shop.Rods.Where(k => !k.Case && k.SoldAt(at)).ToList(); Check(shelf.Select(k => k.Way).Distinct().Count() == 3 && shelf.GroupBy(k => k.Way).All(w => w.Min(k => k.Price) < 80) && shelf.Max(k => k.Price) < goods.Where(k => k.Case && k.SoldAt(at)).Min(k => k.Price) && Shop.Reels.Any(k => !k.Case && k.SoldAt(at)) && goods.Count(k => k.Case && k.SoldAt(at)) >= 5, $"{(at == 0 ? "the hut" : "the packer")} has a rod for each way of fishing on the common shelf, and {goods.Count(k => k.Case && k.SoldAt(at))} rods, reels and other things in the case"); }

        // Bought once, for its price, and only by those who have it.
        var s = Save.New(3); s.Pass = true; s.Money = 100; var tent = Shop.Find(Shop.Gear, Shop.Camp); Check(!s.Buy(tent) && s.Money == 100 && !s.Owns(Shop.Camp), "who cannot pay for the camp does not get it");
        s.Water = 1; bool cold = !s.Sleeps; s.Money = 5000; Check(cold && s.Buy(tent) && s.Sleeps && s.Money == 5000 - tent.Price && !s.Buy(tent) && s.Money == 5000 - tent.Price, "at the tarn nobody sleeps without a tent of his own, and one is enough"); s.Water = 0; Check(s.Sleeps, "at the lake everybody sleeps in the hut");

        // The flies: six of each every morning, never more, and none in the shop.
        s.DayBegins(3); var tied = Shop.Lures.Where(l => l.Tied != null).ToList(); bool none = tied.All(l => s.Has(l.Id) == 0); s.Money = 5000; s.Buy(Shop.Find(Shop.Gear, Shop.Flies)); bool six = tied.All(l => s.Has(l.Id) == Shop.FliesReady); foreach (var l in tied) for (int i = 0; i < 4; i++) s.Use(l.Id); s.DayBegins(3); bool same = tied.All(l => s.Has(l.Id) == 2); s.DayBegins(4); bool again = tied.All(l => s.Has(l.Id) == Shop.FliesReady); s.DayBegins(5);
        Check(tied.Count == 2 && none && six && same && again && tied.All(l => s.Has(l.Id) == Shop.FliesReady), $"the tying box lays out {Shop.FliesReady} of each fly every morning, once a day");

        // The mule: half the way, the orders of both shops, and a hotel that asks at each water.
        s.Water = 0; int before = s.Asked.Count; float far = s.Trail; s.Money = 5000; s.Buy(Shop.Find(Shop.Gear, Shop.Mule)); var hotel = s.Orders.FindAll(o => o.Valley); Check(before == 3 && s.Asked.Count == 8 && s.Trail == far / 2 && hotel.Count == 2 && hotel.All(o => o.Large && o.Count == 1 && Species.Find(o.Kind).Water == o.At) && hotel.Select(o => o.At).Distinct().Count() == 2, $"with the mule the trail takes {s.Trail:0} hour, and {s.Asked.Count} orders can be filled at either shop instead of {before}");
        { var o = hotel.First(x => x.At == 1); var c = new Catch { Kind = o.Kind, Weight = o.AtLeast * 1.02f }; float tin = s.Money, plain = c.Price; s.Net.Add(c); s.Sell(c); Check(o.Done == 1 && s.Money - tin >= o.Pays, $"handed in at the hut, a fish for the hotel up at the tarn brings ${s.Money - tin:0} instead of ${plain:0}"); }
        bool every = true; for (int d = 6; d < 60; d++) { s.DayBegins(d); foreach (int at in new[] { 0, 1 }) every &= s.Orders.Count(o => o.At == at) == 4 && s.Orders.Where(o => o.At == at && o.Large).Select(o => o.Kind).Distinct().Count() == s.Orders.Count(o => o.At == at && o.Large); } Check(every, "that is so every day, and no two large orders at a water want the same kind");

        // Written and read again, and a save from before there was any of this.
        var json = new JsonSerializerOptions { IncludeFields = true }; string text = JsonSerializer.Serialize(s, json); var back = JsonSerializer.Deserialize<Save>(text, json); Check(back.Owns(Shop.Camp) && back.Owns(Shop.Flies) && back.Owns(Shop.Mule) && back.Asked.Count == s.Asked.Count, "a save keeps what was bought");
        var old = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(Save.New(4), json)).AsObject(); old.Remove("Gear"); foreach (var o in old["Orders"].AsArray()) o.AsObject().Remove("Valley"); var was = old.Deserialize<Save>(json); was.DayBegins(2); Check(was.Gear.Count == 0 && was.Trail == Save.Walk && was.Asked.Count == 3, "a save from before opens without them");
        Prices.On = Locks.On = false; var free = Save.New(5); free.Money = 0; free.Water = 1; Check(free.Sleeps && Shop.Gear.All(k => free.Buy(k)) && free.Money == 0, "without prices everybody sleeps at the tarn, and the case is open to all"); Prices.On = Locks.On = true;
    }
}
