using System;
using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>The counter of the hut and of the packer. Each has a common shelf, on four pages, and a case with a few special things: all goods as pictures on the left, and the one that is looked at on the right, with what it can do.</summary>
    public sealed partial class Menu
    {
        /// <summary>One thing for sale. Line is sold in two ways, as a leader and as a full spool; everything else in one.</summary>
        sealed class Item
        {
            public string Id, Name, Maker = "", Note = "", Opens = "", Facts = "", Have = ""; public float Price; public int Need; public bool Once;
            /// <summary>The ways it is handed over: the word on the button, what it costs, whether it can be had now, how many pieces that are, and what happens.</summary>
            public readonly List<(string Word, float Price, bool Can, int Pieces, Action Buy)> Ways = new List<(string, float, bool, int, Action)>();
            public static Item Of(Ware w, string facts, string have) => new Item { Id = w.Id, Name = w.Name, Maker = w.Maker, Note = w.Note ?? "", Opens = w.Opens ?? "", Facts = facts, Have = have, Price = w.Price, Need = w.Rank };
            public Item Sold(string word, string free, float price, int pieces, Action buy, bool can = true) { Ways.Add((Prices.On ? $"{word}, {Units.Money(price)}" : free, price, can, pieces, buy)); return this; }
        }

        /// <summary>The mark of what is looked at. It stays while one goes from shelf to shelf, so that each opens on something of its own.</summary>
        public string Eyed = "";

        string Has(string id) => S.Has(id) == 0 ? "" : $"You have {S.Has(id)}";

        /// <summary>The page of the case, and the order in which the pages stand side by side: it comes after the shelf.</summary>
        public const int Case = 8; static readonly int[] pages = { 0, 1, 2, 3, 4, Case, 5, 6, 7 };
        static bool Here(Ware w) => w.SoldAt(Lake.Water);

        /// <summary>What hangs in a case may be marked down (Save.Marked), and then says from what.</summary>
        Item Cased(Ware w, string facts, string have) { float asks = S.Asks(w); var one = Item.Of(w, Prices.On && asks < w.Price ? $"{facts} Marked down from {Units.Money(w.Price)}." : facts, have); one.Price = asks; return one; }
        Item Of(Rod k) => Cased(k, $"{WayWord(k.Way).Substring(0, 1).ToUpperInvariant()}{WayWord(k.Way).Substring(1)}. {RodWords(k)}.", S.Rods.Exists(q => q.Id == k.Id) ? "You own one" : "").Sold("Buy", S.Rods.Exists(q => q.Id == k.Id) ? "Swap for a new one" : "Take it", S.Asks(k), 1, () => { if (!Prices.On && S.Rods.Find(q => q.Id == k.Id) is OwnRod old) { old.Blank = old.Guides = 0; old.Broken = false; note = $"A new {k.Name} for your old one."; return; } string more = S.Own(k); note = $"{k.Name} is yours. {(more == "" ? "" : more + " ")}Choose it in the tackle box (T)."; });
        Item Of(Reel k) => Cased(k, $"Brake {Units.Pull(k.Brake)}, winds {Units.Size(k.Turn)} a turn. Comes with {Shop.Find(Shop.Lines, k.LineId).Thick:0.00} mm line.", S.Reels.Exists(q => q.Id == k.Id) ? "You own one" : "").Sold("Buy", S.Reels.Exists(q => q.Id == k.Id) ? "Swap for a new one" : "Take it", S.Asks(k), 1, () => { if (!Prices.On && S.Reels.Find(q => q.Id == k.Id) is OwnReel old) { old.Gears = old.Bearings = old.Brake = old.Grease = 0; old.Broken = false; old.FillLine(old.Line); note = $"A new {k.Name} for your old one."; return; } var o = new OwnReel { Id = k.Id }; o.FillLine(Shop.Find(Shop.Lines, k.LineId)); S.Reels.Add(o); note = $"{k.Name} is yours. Choose it in the tackle box (T)."; });
        /// <summary>Something that is bought once and then simply there. It pays for itself in Save, so nothing is to be paid here.</summary>
        Item Of(string id, string name, string maker, string about, string opens, float price, int rank, bool mine, Func<bool> buy, string after) { var one = new Item { Id = id, Name = name, Maker = maker, Note = about, Opens = opens, Have = mine ? "It is yours" : "", Price = price, Need = rank, Once = true }; return one.Sold("Buy", "Take it", price, 1, () => { if (buy()) note = after; }, !mine); }

        /// <summary>What lies in the case of the shop one is at, the cheapest first.</summary>
        List<Item> InCase()
        {
            var a = Shop.Rods.Where(k => k.Case && Here(k)).Select(Of).Concat(Shop.Reels.Where(k => k.Case && Here(k)).Select(Of)).Concat(Shop.Gear.Where(k => k.Case && Here(k)).Select(k => Of(k.Id, k.Name, k.Maker, k.Note, k.Opens, S.Asks(k), k.Rank, S.Owns(k.Id), () => { if (!S.Buy(k)) return false; g.Settle(); return true; }, After(k.Id)))).ToList(); if (Lake.Water != 0) return a.OrderBy(k => k.Price).ToList();
            a.Add(Of("sounder", "Echo sounder", "", "A small screen at the bow of the boat. It shows how deep the water under you is, how hard the bed, and the arches of what swims there.", "Where fish stand in deep water", Save.SounderCosts, Standing.ForSounder, S.Sounder, () => S.BuySounder(), "It is fitted whenever you go out.")); a.Add(Of("boat_own", "A boat of your own", "", "Twelve feet of cedar, two oars and an anchor on ten metres of rope. It has its place at the dock, on every day of the summer.", "Deep water, whenever you like", Save.BoatCosts, Standing.ForBoat, S.OwnBoat, () => S.BuyBoat(), "It lies at the dock. Step in with E.")); return a.OrderBy(k => k.Price).ToList();
        }
        static string After(string id) => id == Shop.Flies ? "Six nymphs and six sedges lie in your tackle box (T), and again every morning." : id == Shop.Camp ? "Your tent stands by the water. Enter it with E, and rest there as long as you like." : id == Shop.Waders ? "You wear them from now on. Walk out until the water reaches your chest." : id == Shop.Alarms ? "Cast a bottom rod and put it on its rest with R. The alarm listens to it, and you fish on with your other rod." : id == Shop.Tube ? "It lies at the edge of the tarn, to the side of the granite. Go to it and press E." : "She stands beside the tent, and walks with you from now on.";

        List<List<Item>> Shelves()
        {
            if (tab == Case) return new List<List<Item>> { InCase() }; var a = new List<Item>(); var b = new List<Item>(); switch (tab)
            {
                case 1:
                    foreach (var k in Shop.Baits) a.Add(Item.Of(k, $"{k.Pieces} pieces.", Has(k.Id)).Sold("Buy", "Take it", k.Price, k.Pieces, () => S.Add(k.Id, k.Pieces)));
                    a.Add(new Item { Id = "feed", Name = "Groundbait", Note = "Crumb, crushed corn and worm. Thrown in, it brings fish and holds them for a while.", Facts = $"{Shop.FeedBalls} balls. One fills a feeder three times.", Have = Has("feed"), Price = Shop.FeedPrice }.Sold("Buy", "Take it", Shop.FeedPrice, Shop.FeedBalls, () => S.Add("feed", Shop.FeedBalls)));
                    foreach (var k in Shop.Hooks) b.Add(Item.Of(k, $"Gape {k.Gape:0.#} mm, bends at {Units.Pull(k.Strength)}. They come in fives.", Has(k.Id)).Sold("Buy five", "Take five", k.Price * 5, 5, () => S.Add(k.Id, 5))); foreach (var k in b) k.Price *= 5; break;
                case 2:
                    var reel = S.Reels[S.Reel]; bool free = g.Trip.Doing == Doing.Ready;
                    foreach (var k in Shop.Lines) a.Add(Item.Of(k, $"Breaks at {Units.Pull(k.Strength)}. A spool goes on the {reel.Kind.Name}, which now has {reel.Line.Thick:0.00} mm.", S.Has(k.Id) == 0 ? "" : $"{S.Has(k.Id)} leaders").Sold("Leader", "Take a leader", k.LeaderPrice, 1, () => S.Add(k.Id, 1)).Sold("Spool", "Take a spool", k.Price, 1, () => { reel.FillLine(k); note = $"{k.Name} is on the {reel.Kind.Name}, {Units.Far(reel.LineLeft)}."; }, free));
                    foreach (var k in Shop.Floats) if (Here(k)) b.Add(Item.Of(k, $"Carries {k.Shot:0.#} g of shot.", Has(k.Id)).Sold("Buy", "Take it", k.Price, 1, () => S.Add(k.Id, 1))); break;
                case 3:
                    foreach (var k in Shop.Lures) if (k.Tied == null && Here(k)) a.Add(Item.Of(k, S.Rods.Exists(q => q.Kind.Way == Way.Spin) ? $"Weighs {k.Grams:0} g." : $"Weighs {k.Grams:0} g. Lures need a spinning rod.", Has(k.Id)).Sold("Buy", "Take it", k.Price, 1, () => S.Add(k.Id, 1)));
                    foreach (var k in Shop.Sinkers) if (Here(k)) b.Add(Item.Of(k, S.Rods.Exists(q => q.Kind.Way == Way.Bottom) ? k.Feeds ? "It opens on the lake bed, right beside the hook." : "" : "Weights need a bottom rod.", Has(k.Id)).Sold("Buy", "Take it", k.Price, 1, () => S.Add(k.Id, 1))); break;
                default:
                    foreach (var k in Shop.Rods.Where(q => q.Price > 0 && !q.Case && Here(q)).OrderBy(q => q.Way).ThenBy(q => q.Price)) a.Add(Of(k)); foreach (var k in Shop.Reels.Where(q => q.Price > 0 && !q.Case && Here(q))) b.Add(Of(k)); break;
            }
            return new List<List<Item>> { a, b };
        }

        void Counter(int rank)
        {
            var shelves = Shelves(); var all = shelves.SelectMany(q => q).ToList(); var eyed = all.Find(q => q.Id == Eyed) ?? all[0];
            // The two parts of the shop say what they are.
            bool special = tab == Case; Ui.Label(box, tl, 42, -178, 840, 26, special ? Ui.At("The case. ", "The packer's case. ", "The outfitter's case. ") + "Each thing in it opens another way to fish here" + (Prices.On ? ", and has to be earned." : ".") : $"The common shelf. What the fish of {Ui.At("the lake", "the tarn", "the river")} are caught with on most days.", 18, Ui.Quiet);
            // Larger pictures, where three rows are enough for all.
            int rows = shelves.Sum(q => (q.Count + 3) / 4), across = rows <= 3 ? 4 : 5; const float room = 840, gap = 10; float w = (room - gap * (across - 1)) / across, below = special ? 72 : 53, tall = special ? rows < 3 ? 134 : 112 : across == 4 ? 130 : 88, h = tall + below, y = -208;
            foreach (var shelf in shelves)
            {
                for (int i = 0; i < shelf.Count; i++)
                {
                    var one = shelf[i]; bool shut = !S.Open(one.Need); var p = Ui.Panel(box, tl, 40 + i % across * (w + gap), y - i / across * (h + 8), w, h, one == eyed ? new Color(0.95f, 0.47f, 0.18f, 0.30f) : Ui.Row); p.raycastTarget = true;
                    var b = p.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => { Eyed = one.Id; note = ""; Draw(); g.Sound.Click(); });
                    Goods.Show(p.transform, tl, 4, -4, w - 8, tall, one.Id, shut ? 0.45f : 1); Fit(Ui.Label(p.transform, tl, 7, -tall - 5, w - 14, 24, one.Name, 18, shut ? Ui.Quiet : Ui.Paper, TextAnchor.MiddleLeft, Ui.Bold), 13);
                    if (Prices.On) Ui.Label(p.transform, tl, 7, -tall - 27, w - 14, 22, Units.Money(one.Price), 16, shut || !S.Affords(one.Price) ? Ui.Quiet : Ui.Paper, TextAnchor.MiddleLeft); Ui.Label(p.transform, tl, 7, -tall - 27, w - 14, 22, shut ? Standing.All[one.Need].Name : one.Have.Replace("You have ", "have ").Replace("You own one", "yours").Replace("It is yours", "yours"), 15, shut ? Ui.Gold : Ui.Good, Prices.On ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                    if (special) Fit(Ui.Label(p.transform, tl, 7, -tall - 47, w - 12, 21, one.Opens, 15, one == eyed ? Ui.Paper : new Color(0.97f, 0.70f, 0.50f), TextAnchor.MiddleLeft), 11);
                }
                y -= (shelf.Count + across - 1) / across * (h + 8);
            }
            // The one that is looked at.
            const float x = 904, wide = 416; Goods.Show(box, tl, x, -190, wide, wide / 1.5f, eyed.Id); float down = -190 - wide / 1.5f - 12; if (eyed.Maker != "") { Ui.Label(box, tl, x, down, wide, 22, eyed.Maker.ToUpperInvariant(), 16, Ui.Float, TextAnchor.UpperLeft, Ui.Bold); down -= 21; }
            Fit(Ui.Label(box, tl, x, down, wide, 36, eyed.Name, 28, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold), 19); down -= 40; if (eyed.Note != "") { var said = Ui.Label(box, tl, x, down, wide, 60, eyed.Note, 19, Ui.Paper); down -= said.preferredHeight + 6; }
            if (eyed.Opens != "") { var gives = Ui.Label(box, tl, x, down, wide, 50, $"Opens: {eyed.Opens.Substring(0, 1).ToLowerInvariant()}{eyed.Opens.Substring(1)}.", 18, Ui.Float); down -= gives.preferredHeight + 6; }
            var facts = Ui.Label(box, tl, x, down, wide, 60, $"{eyed.Facts}{(eyed.Have == "" ? "" : $" {eyed.Have}.")}".Trim(), 18, Ui.Quiet); down -= facts.preferredHeight + 10;
            if (!S.Open(eyed.Need))
            {
                var next = Standing.All[rank + 1]; var why = Ui.Label(box, tl, x, down, wide, 50, $"{(Prices.On ? "Sold to" : "Kept for")} {Standing.All[eyed.Need].Called}. " + (eyed.Need == rank + 1 ? "Two of these three make you one:" : $"First become {next.Called}, with two of these:"), 18, Ui.Gold); down -= why.preferredHeight + 6; Asks(box, next, x, down, wide, 17, 110); return;
            }
            float each = (wide - 10 * (eyed.Ways.Count - 1)) / eyed.Ways.Count; for (int i = 0; i < eyed.Ways.Count; i++)
            {
                var (word, price, can, pieces, buy) = eyed.Ways[i]; Ui.Press(box, tl, x + i * (each + 10), -734, each, 54, word, () => { if (!eyed.Once && !S.Pay(price, eyed.Id, pieces)) return; note = ""; buy(); g.Store(); Draw(); g.Sound.Coin(); }, true, can && S.Affords(price), 21);
            }
        }

        /// <summary>Makes a line of words smaller where its place is too short for it.</summary>
        static Text Fit(Text t, int least) { t.resizeTextForBestFit = true; t.resizeTextMaxSize = t.fontSize; t.resizeTextMinSize = least; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }
    }
}
