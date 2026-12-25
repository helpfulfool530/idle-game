using System;
using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>The counter of the hut: all goods of a shelf as pictures on the left, and the one that is looked at on the right, with what it can do.</summary>
    public sealed partial class Menu
    {
        /// <summary>One thing for sale. Line is sold in two ways, as a leader and as a full spool; everything else in one.</summary>
        sealed class Item
        {
            public string Id, Name, Maker = "", Note = "", Facts = "", Have = ""; public float Price; public int Need;
            public readonly List<(string Word, float Price, bool Can, Action Buy)> Ways = new List<(string, float, bool, Action)>();
            public static Item Of(Ware w, string facts, string have) => new Item { Id = w.Id, Name = w.Name, Maker = w.Maker, Note = w.Note ?? "", Facts = facts, Have = have, Price = w.Price, Need = w.Rank };
            public Item Sold(string word, float price, Action buy, bool can = true) { Ways.Add((word, price, can, buy)); return this; }
        }

        /// <summary>The mark of what is looked at. It stays while one goes from shelf to shelf, so that each opens on something of its own.</summary>
        public string Eyed = "";

        string Has(string id) => S.Has(id) == 0 ? "" : $"You have {S.Has(id)}";

        List<List<Item>> Shelves()
        {
            var a = new List<Item>(); var b = new List<Item>(); switch (tab)
            {
                case 1:
                    foreach (var k in Shop.Baits) a.Add(Item.Of(k, $"{k.Pieces} pieces.", Has(k.Id)).Sold("Buy", k.Price, () => S.Add(k.Id, k.Pieces)));
                    a.Add(new Item { Id = "feed", Name = "Groundbait", Note = "Crumb, crushed corn and worm. Thrown in, it brings fish and holds them for a while.", Facts = $"{Shop.FeedBalls} balls. One fills a feeder three times.", Have = Has("feed"), Price = Shop.FeedPrice }.Sold("Buy", Shop.FeedPrice, () => S.Add("feed", Shop.FeedBalls)));
                    foreach (var k in Shop.Hooks) b.Add(Item.Of(k, $"Gape {k.Gape:0.#} mm, bends at {Units.Pull(k.Strength)}. Sold in fives.", Has(k.Id)).Sold("Buy five", k.Price * 5, () => S.Add(k.Id, 5))); foreach (var k in b) k.Price *= 5; break;
                case 2:
                    var reel = S.Reels[S.Reel]; bool free = g.Trip.Doing == Doing.Ready;
                    foreach (var k in Shop.Lines) a.Add(Item.Of(k, $"Breaks at {Units.Pull(k.Strength)}. A spool goes on the {reel.Kind.Name}, which now has {reel.Line.Thick:0.00} mm.", S.Has(k.Id) == 0 ? "" : $"{S.Has(k.Id)} leaders").Sold("Leader", k.LeaderPrice, () => S.Add(k.Id, 1)).Sold("Spool", k.Price, () => { reel.FillLine(k); note = $"{k.Name} is on the {reel.Kind.Name}, {Units.Far(reel.LineLeft)}."; }, free));
                    foreach (var k in Shop.Floats) b.Add(Item.Of(k, $"Carries {k.Shot:0.#} g of shot.", Has(k.Id)).Sold("Buy", k.Price, () => S.Add(k.Id, 1))); break;
                case 3:
                    foreach (var k in Shop.Lures) a.Add(Item.Of(k, S.Rods.Exists(q => q.Kind.Way == Way.Spin) ? $"Weighs {k.Grams:0} g." : $"Weighs {k.Grams:0} g. Lures need a spinning rod.", Has(k.Id)).Sold("Buy", k.Price, () => S.Add(k.Id, 1)));
                    foreach (var k in Shop.Sinkers) b.Add(Item.Of(k, S.Rods.Exists(q => q.Kind.Way == Way.Bottom) ? k.Feeds ? "It opens on the lake bed, right beside the hook." : "" : "Weights need a bottom rod.", Has(k.Id)).Sold("Buy", k.Price, () => S.Add(k.Id, 1))); break;
                default:
                    foreach (var k in Shop.Rods.Where(q => q.Price > 0).OrderBy(q => q.Way).ThenBy(q => q.Price)) a.Add(Item.Of(k, $"{WayWord(k.Way).Substring(0, 1).ToUpperInvariant()}{WayWord(k.Way).Substring(1)}. {RodWords(k)}.", S.Rods.Exists(q => q.Id == k.Id) ? "You own one" : "").Sold("Buy", k.Price, () => { string more = S.Own(k); note = $"{k.Name} is yours. {(more == "" ? "" : more + " ")}Choose it in the tackle box (T)."; }));
                    foreach (var k in Shop.Reels.Where(q => q.Price > 0)) b.Add(Item.Of(k, $"Brake {Units.Pull(k.Brake)}, winds {Units.Size(k.Turn)} a turn. Comes with {Shop.Find(Shop.Lines, k.LineId).Thick:0.00} mm line.", S.Reels.Exists(q => q.Id == k.Id) ? "You own one" : "").Sold("Buy", k.Price, () => { var o = new OwnReel { Id = k.Id }; o.FillLine(Shop.Find(Shop.Lines, k.LineId)); S.Reels.Add(o); note = $"{k.Name} is yours. Choose it in the tackle box (T)."; })); break;
            }
            return new List<List<Item>> { a, b };
        }

        void Counter(int rank)
        {
            var shelves = Shelves(); var all = shelves.SelectMany(q => q).ToList(); var eyed = all.Find(q => q.Id == Eyed) ?? all[0];
            // Larger pictures, where three rows are enough for all.
            int across = shelves.Sum(q => (q.Count + 3) / 4) <= 3 ? 4 : 5; const float room = 840, gap = 10; float w = (room - gap * (across - 1)) / across, tall = across == 4 ? 134 : 92, h = tall + 53, y = -186;
            foreach (var shelf in shelves)
            {
                for (int i = 0; i < shelf.Count; i++)
                {
                    var one = shelf[i]; bool shut = one.Need > rank; var p = Ui.Panel(box, tl, 40 + i % across * (w + gap), y - i / across * (h + 8), w, h, one == eyed ? new Color(0.95f, 0.47f, 0.18f, 0.30f) : Ui.Row); p.raycastTarget = true;
                    var b = p.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => { Eyed = one.Id; note = ""; Draw(); g.Sound.Click(); });
                    Goods.Show(p.transform, tl, 4, -4, w - 8, tall, one.Id, shut ? 0.45f : 1); Fit(Ui.Label(p.transform, tl, 7, -tall - 5, w - 14, 24, one.Name, 18, shut ? Ui.Quiet : Ui.Paper, TextAnchor.MiddleLeft, Ui.Bold), 13);
                    Ui.Label(p.transform, tl, 7, -tall - 27, w - 14, 22, Units.Money(one.Price), 16, shut || S.Money + 0.001f < one.Price ? Ui.Quiet : Ui.Paper, TextAnchor.MiddleLeft); Ui.Label(p.transform, tl, 7, -tall - 27, w - 14, 22, shut ? Standing.All[one.Need].Name : one.Have.Replace("You have ", "have ").Replace("You own one", "yours"), 15, shut ? Ui.Gold : Ui.Good, TextAnchor.MiddleRight);
                }
                y -= (shelf.Count + across - 1) / across * (h + 8);
            }
            // The one that is looked at.
            const float x = 904, wide = 416; Goods.Show(box, tl, x, -190, wide, wide / 1.5f, eyed.Id); float down = -190 - wide / 1.5f - 12; if (eyed.Maker != "") { Ui.Label(box, tl, x, down, wide, 22, eyed.Maker.ToUpperInvariant(), 16, Ui.Float, TextAnchor.UpperLeft, Ui.Bold); down -= 21; }
            Fit(Ui.Label(box, tl, x, down, wide, 36, eyed.Name, 28, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold), 19); down -= 40; if (eyed.Note != "") { var said = Ui.Label(box, tl, x, down, wide, 60, eyed.Note, 19, Ui.Paper); down -= said.preferredHeight + 6; }
            var facts = Ui.Label(box, tl, x, down, wide, 60, eyed.Facts + (eyed.Have == "" ? "" : $" {eyed.Have}."), 18, Ui.Quiet); down -= facts.preferredHeight + 10;
            if (eyed.Need > rank)
            {
                var next = Standing.All[rank + 1]; var why = Ui.Label(box, tl, x, down, wide, 50, $"Sold to {Standing.All[eyed.Need].Called}. " + (eyed.Need == rank + 1 ? "Two of these three make you one:" : $"First become {next.Called}, with two of these:"), 18, Ui.Gold); down -= why.preferredHeight + 6; Asks(box, next, x, down, wide, 17, 110); return;
            }
            float each = (wide - 10 * (eyed.Ways.Count - 1)) / eyed.Ways.Count; for (int i = 0; i < eyed.Ways.Count; i++)
            {
                var (word, price, can, buy) = eyed.Ways[i]; Ui.Press(box, tl, x + i * (each + 10), -734, each, 54, $"{word}, {Units.Money(price)}", () => { if (!S.Pay(price)) return; note = ""; buy(); g.Store(); Draw(); g.Sound.Coin(); }, true, can && S.Money + 0.001f >= price, 21);
            }
        }

        /// <summary>Makes a line of words smaller where its place is too short for it.</summary>
        static Text Fit(Text t, int least) { t.resizeTextForBestFit = true; t.resizeTextMaxSize = t.fontSize; t.resizeTextMinSize = least; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }
    }
}
