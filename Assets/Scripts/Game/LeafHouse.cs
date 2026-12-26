using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// The inside of a leaf, laid over the book: a house with an attic, where green and golden hands fill jars with light, and a kitchen, where bakers
    /// turn the jars into sugar. Hands are sent from one trade to another here, for all trees of a kind at once, and beside the house stands what
    /// that would bring on a bright day, on a grey one, and in the rain. Time waits while it is open.
    /// </summary>
    public sealed class LeafHouse
    {
        const float O = 2000; // the shade reaches this far beyond the page
        const int Green = 0, Gold = 1, White = 2, MostHands = 16, PerRow = 5;
        static readonly string[] Dress = { "thing_hand_green", "thing_hand_gold", "thing_hand_white" };
        static readonly Sky[] Skies = { Sky.Clear, Sky.Cloud, Sky.Rain };
        static readonly string[] SkyNames = { "A bright day", "A grey day", "A day of rain" }, SkyArt = { "weather_clear", "weather_cloud", "weather_rain" };
        /// <summary>From where to where each of the four buttons sends a hand.</summary>
        static readonly (int from, int to, string words)[] Ways =
        {
            (Green, White, "One to the kitchen"), (White, Green, "One to the attic"), (Green, Gold, "Dress one in gold"), (Gold, Green, "One back to green"),
        };
        static readonly Color More = new Color32(0x2F, 0x6B, 0x3C, 255);

        /// <summary>One worker in the house, who walks to a new place when the trade changes.</summary>
        sealed class Hand
        {
            public Image Look;
            public int Trade = -1;
            public Vector2 At, To;
            public float Leap;
        }

        sealed class Row
        {
            public RectTransform All;
            public Image Icon;
            public Text Name, Sugar, Was, Filled, Baked, FilledCount, BakedCount, Note;
            public RectTransform FilledBar, BakedBar, FilledBack, BakedBack;
            public float BarX, BarW;
        }

        sealed class Tab
        {
            public PlateButton Button;
            public Image Tree;
        }

        readonly Book book;
        readonly GameObject box;
        readonly Transform shade;
        readonly RectTransform leaf, frame, house;
        readonly Text title, under, attic, kitchen, rule, heading;
        readonly Hand[] hands = new Hand[MostHands];
        readonly PlateButton[] ways = new PlateButton[Ways.Length];
        readonly Row[] rows = new Row[Skies.Length];
        readonly Tab[] tabs = new Tab[Kind.All.Count];
        readonly PlateButton close;
        /// <summary>The kind whose leaf is open, and what its hands made on each kind of day when the leaf was opened.</summary>
        int kind = -1;
        readonly int[] before = new int[Skies.Length];
        float clock;
        Vector2 room; // the size of the house

        Wood Wood => book.Codex.Wood;
        public bool Shown => box.activeSelf;

        public LeafHouse(Book book)
        {
            this.book = book;
            int size = Sheet.Tall ? 23 : 20;
            shade = Quill.Fill(book.Spread, new Color(0.07f, 0.05f, 0.02f, Sheet.Tall ? 0.86f : 0.72f), -O, -O, 5600, 4900 + Sheet.H - 900, true).transform;
            box = shade.gameObject;
            leaf = Quill.Picture(shade, "leaf_page", 0, 0, 100, 100, 22).rectTransform;
            title = Quill.Write(shade, Quill.Uncial, Sheet.Tall ? 33 : 36, Quill.Rubric, TextAnchor.MiddleLeft, 0, 0, 10, 10);
            under = Quill.Write(shade, Quill.Italic, Sheet.Tall ? 24 : 22, Quill.Ink, TextAnchor.MiddleLeft, 0, 0, 10, 10);
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                var t = tabs[i] = new Tab { Button = Quill.Button(shade, 0, 0, 10, 10, Sheet.Tall ? 22 : 20, () => { Look(k); book.Lute.Leaf(); }) };
                t.Tree = Quill.Fill(t.Button.transform, Color.white, 0, 0, 10, 10);
                t.Tree.preserveAspect = true;
            }

            frame = Quill.Fill(shade, Quill.Ink, 0, 0, 10, 10).rectTransform;
            var edge = Quill.Fill(frame, new Color32(0xD9, 0xA8, 0x3A, 255), 0, 0, 10, 10).rectTransform;
            edge.anchorMin = Vector2.zero; edge.anchorMax = Vector2.one;
            edge.offsetMin = new Vector2(1, 1); edge.offsetMax = new Vector2(-1, -1);
            var picture = Quill.Picture(shade, Quill.Either("leafhouse", "wood_frost"), 0, 0, 10, 10);
            house = picture.rectTransform;
            for (int i = 0; i < hands.Length; i++)
            {
                int n = i;
                var h = hands[i] = new Hand { Look = Quill.Picture(house, "mote", 0, 0, 10, 10, 0, true) };
                h.Look.preserveAspect = true;
                var press = h.Look.gameObject.AddComponent<Button>();
                press.transition = Selectable.Transition.None;
                // A press on a hand sends it where most hands are sent: from the attic to the kitchen, and from there back to the attic.
                press.onClick.AddListener(() => { if (hands[n].Trade >= 0) Send(hands[n].Trade, hands[n].Trade == Green ? White : Green); });
            }
            attic = Quill.Edged(Quill.Write(house, Quill.Uncial, Sheet.Tall ? 23 : 21, Quill.Cream, TextAnchor.MiddleLeft, 0, 0, 10, 10));
            kitchen = Quill.Edged(Quill.Write(house, Quill.Uncial, Sheet.Tall ? 23 : 21, Quill.Cream, TextAnchor.MiddleLeft, 0, 0, 10, 10));
            for (int i = 0; i < ways.Length; i++)
            {
                var way = Ways[i];
                ways[i] = Quill.Button(shade, 0, 0, 10, 10, Sheet.Tall ? 26 : 20, () => Send(way.from, way.to));
            }
            rule = Quill.Write(shade, Quill.Italic, size, Quill.FadedInk, TextAnchor.UpperLeft, 0, 0, 10, 10);
            heading = Quill.Write(shade, Quill.Uncial, Sheet.Tall ? 25 : 24, Quill.Rubric, TextAnchor.MiddleLeft, 0, 0, 10, 10);
            for (int i = 0; i < rows.Length; i++) rows[i] = BindRow(i, size);
            close = Quill.Button(shade, 0, 0, 10, 10, Sheet.Tall ? 29 : 25, Close);
            close.Label.text = "Close the leaf";
            box.SetActive(false);
        }

        Row BindRow(int i, int size)
        {
            float w = Sheet.Tall ? 660 : 430, h = size * 1.3f, icon = 2.3f * size, label = size * 8.2f, count = size * 2.2f, y = icon + 2;
            var r = rows[i] = new Row { All = Quill.Box(shade, SkyNames[i], 0, 0, w, 10), BarX = label, BarW = w - label - count - 8 };
            var on = r.All;
            r.Icon = Quill.Picture(on, SkyArt[i], 0, 0, icon, icon);
            r.Icon.preserveAspect = true;
            r.Name = Quill.Write(on, Quill.Uncial, size + 1, Quill.Ink, TextAnchor.MiddleLeft, icon + 8, 0, w * 0.5f, icon);
            r.Sugar = Quill.Write(on, Quill.Roman, size + 8, Quill.Ink, TextAnchor.MiddleRight, w - 260, 0, 260, icon * 0.66f);
            r.Was = Quill.Write(on, Quill.Italic, size - 2, Quill.FadedInk, TextAnchor.MiddleRight, w - 260, icon * 0.58f, 260, icon * 0.42f);
            r.Filled = Quill.Write(on, Quill.Roman, size - 1, Quill.Ink, TextAnchor.MiddleLeft, 0, y, label, h, "The attic fills");
            r.Baked = Quill.Write(on, Quill.Roman, size - 1, Quill.Ink, TextAnchor.MiddleLeft, 0, y + h, label, h, "The kitchen can use");
            r.FilledBack = Quill.Fill(on, new Color(0.3f, 0.18f, 0.08f, 0.14f), r.BarX, y + 4, r.BarW, h - 8).rectTransform;
            r.BakedBack = Quill.Fill(on, new Color(0.3f, 0.18f, 0.08f, 0.14f), r.BarX, y + h + 4, r.BarW, h - 8).rectTransform;
            r.FilledBar = Quill.Fill(r.FilledBack, new Color32(0xE0, 0xA8, 0x2C, 255), 0, 0, 10, h - 8).rectTransform;
            r.BakedBar = Quill.Fill(r.BakedBack, new Color32(0xA8, 0x5C, 0x32, 255), 0, 0, 10, h - 8).rectTransform;
            r.FilledCount = Quill.Write(on, Quill.Roman, size, Quill.Ink, TextAnchor.MiddleRight, w - count, y, count, h);
            r.BakedCount = Quill.Write(on, Quill.Roman, size, Quill.Ink, TextAnchor.MiddleRight, w - count, y + h, count, h);
            r.Note = Quill.Write(on, Quill.Italic, size - 1, Quill.Rubric, TextAnchor.MiddleLeft, 0, y + 2 * h, w, h);
            return r;
        }

        /// <summary>How tall one kind of day is.</summary>
        static float RowH => Sheet.Tall ? 23 * 2.3f + 2 + 3 * 23 * 1.3f : 20 * 2.3f + 2 + 3 * 20 * 1.3f;

        // ---------- opening and closing ----------

        public static bool CanOpen(Wood w) => w != null && w.Inner && w.Can(Power.Hands) && !w.S.over;

        /// <summary>Kinds that grow in the wood now, beneath the trees as well.</summary>
        List<int> Kinds()
        {
            var all = new List<int>();
            for (int k = 0; k < Kind.All.Count; k++) if (Wood.S.places.Exists(p => p.tree.kind == k && p.tree.Here || p.under.kind == k && p.under.Here)) all.Add(k);
            return all;
        }

        public void Open(int which)
        {
            if (!CanOpen(Wood)) return;
            var kinds = Kinds();
            if (kinds.Count == 0) return;
            box.SetActive(true);
            Lay(kinds);
            Look(kinds.Contains(which) ? which : kinds[0]);
            book.Lute.Leaf();
        }

        void Close()
        {
            box.SetActive(false);
            book.Closed();
        }

        /// <summary>Turns to the leaf of another kind.</summary>
        void Look(int which)
        {
            bool other = kind != which;
            kind = which;
            for (int i = 0; i < Skies.Length; i++) before[i] = Net(Of(Skies[i]).yield);
            if (other) foreach (var h in hands) h.Trade = -1; // others live here
            Refresh();
            if (other) foreach (var h in hands) { h.At = h.To; h.Leap = 0; }
        }

        (int trees, int rays, int leaves, Yield yield) Of(Sky sky) => Wood.Forecast(kind, Wood.ShareOf(kind), sky);
        static int Net(Yield y) => y.Sugar - y.Scorched;

        void Send(int from, int to)
        {
            if (!Wood.Move(kind, from, to)) return;
            book.Lute.Pluck(to == Green ? 6 : to == Gold ? 9 : 3);
            book.Game.Save();
            Refresh();
        }

        // ---------- the layout ----------

        void Lay(List<int> kinds)
        {
            int n = kinds.Count, lines = Sheet.Tall ? (n + PerRow - 1) / PerRow : 1;
            for (int k = 0; k < tabs.Length; k++) tabs[k].Button.gameObject.SetActive(kinds.Contains(k));
            void PutTab(int k, float x, float y, float w, float h)
            {
                var t = tabs[k];
                Quill.Place((RectTransform)t.Button.transform, x, y, w, h);
                Quill.Place(t.Tree.rectTransform, 4, 4, h - 8, h - 8);
                t.Tree.sprite = Quill.Art(TreeView.Portrait(k, Kind.Mature));
                t.Button.Label.rectTransform.offsetMin = new Vector2(h - 6, 0);
            }
            if (!Sheet.Tall)
            {
                const float X = O + 172, Right = O + 1000, Wide = 1256;
                Quill.Place(leaf, O + 130, O + 34, 1340, 832);
                Quill.Place(title.rectTransform, X, O + 56, Wide, 48);
                Quill.Place(under.rectTransform, X, O + 102, Wide, 32);
                float step = Mathf.Min(176, (Wide + 6) / n);
                for (int i = 0; i < n; i++) PutTab(kinds[i], X + i * step, O + 142, step - 6, 48);
                room = new Vector2(800, 457);
                Quill.Place(house, X, O + 208, room.x, room.y);
                for (int i = 0; i < ways.Length; i++) Quill.Place((RectTransform)ways[i].transform, X + i * 202, O + 678, 194, 52);
                Quill.Place(rule.rectTransform, X, O + 742, 800, 90);
                Quill.Place(heading.rectTransform, Right, O + 204, 430, 32);
                for (int i = 0; i < rows.Length; i++) Quill.Place(rows[i].All, Right, O + 248 + i * 174, 430, RowH);
                Quill.Place((RectTransform)close.transform, Right, O + 774, 430, 58);
            }
            else
            {
                const float X = O + 30, Wide = 660;
                float y = O + 28, foot = O + Sheet.H - 24;
                Quill.Place(leaf, O + 6, O + 8, 708, Sheet.H - 16);
                Quill.Place(title.rectTransform, X, y, Wide, 44);
                Quill.Place(under.rectTransform, X, y + 46, Wide, 58);
                y += 112;
                for (int i = 0; i < n; i++) PutTab(kinds[i], X + i % PerRow * 133, y + i / PerRow * 60, 128, 55);
                y += lines * 60 + 8;
                float below = 8 + 2 * 68 + 40 + rows.Length * (RowH + 8) + 82, left = foot - y - below;
                int days = left < 200 ? 2 : 3; // a short page has no room for the day of rain
                if (days < 3) left += RowH + 8;
                float rules = left > 377 + 84 ? 84 : 0;
                room.y = Mathf.Clamp(left - rules, 200, 377);
                room.x = Mathf.Min(Wide, room.y * 1.75f);
                Quill.Place(house, X + (Wide - room.x) / 2, y, room.x, room.y);
                y += room.y + 10;
                for (int i = 0; i < ways.Length; i++) Quill.Place((RectTransform)ways[i].transform, X + i % 2 * 334, y + i / 2 * 68, 326, 62);
                y += 2 * 68;
                rule.enabled = rules > 0;
                Quill.Place(rule.rectTransform, X, y + 2, Wide, 80);
                y += rules;
                Quill.Place(heading.rectTransform, X, y, Wide, 36);
                y += 40;
                float gap = Mathf.Min(24, (foot - 82 - y) / days - RowH);
                for (int i = 0; i < rows.Length; i++)
                {
                    rows[i].All.gameObject.SetActive(i < days);
                    Quill.Place(rows[i].All, X, y + i * (RowH + gap), Wide, RowH);
                }
                Quill.Place((RectTransform)close.transform, X, foot - 76, Wide, 70);
            }
            Quill.Place(frame, house.anchoredPosition.x - room.x / 2 - 3, -house.anchoredPosition.y - room.y / 2 - 3, room.x + 6, room.y + 6);
            Quill.Place(attic.rectTransform, 14, 6, room.x - 28, 30);
            Quill.Place(kitchen.rectTransform, 14, room.y - 35, room.x - 28, 30); // on the beam below the bakers' feet, for their caps reach up to the ceiling
        }

        /// <summary>Where the floors of the two rooms are in the picture `leafhouse`, as parts of its height, and between which walls the hands stand, as parts of
        /// its width. The attic's walls lean inwards, and the kitchen ends at the oven.</summary>
        const float AtticFloor = 0.495f, KitchenFloor = 0.905f, AtticFrom = 0.16f, AtticTo = 0.84f, KitchenFrom = 0.13f, OvenAt = 0.735f;

        // ---------- what it shows ----------

        static string Red(string words) => "<color=#9C2620>" + words + "</color>";

        public void Refresh()
        {
            var w = Wood;
            if (!Shown) return;
            if (!CanOpen(w)) { box.SetActive(false); return; }
            var of = Kind.All[kind];
            string name = of.Name.ToLowerInvariant();
            var today = Of(w.Now);
            bool nimble = Wood.Nimble(of), can = w.CanShare(kind), gold = w.Can(Power.Gold);
            var share = nimble ? w.Best(of, today.rays, today.leaves, w.GlareUnder(w.Now)) : w.ShareOf(kind);
            title.text = "Inside the Leaf of the " + of.Name;
            under.text = nimble ? "Here every hand knows all the trades. They change places by themselves, each day as the light asks."
                : w.QuickHands ? "These hands learn quickly. They can change their trade on any day, for every " + name + " of this wood."
                : can ? "Today the hands can change their trade, for every " + name + " of this wood. Then they keep it until " + Next(w) + "."
                : "In this season they have learnt their trade already. They can change it again in " + Next(w) + ".";
            for (int k = 0; k < tabs.Length; k++) if (tabs[k].Button.gameObject.activeSelf) tabs[k].Button.Choose(Kind.All[k].Name, k == kind);
            attic.text = "The attic:  " + Scribe.Count(share.Green, "green hand") + (share.Gold > 0 ? ", " + share.Gold + " golden" : "");
            kitchen.text = "The kitchen:  " + Scribe.Count(share.White, "baker");
            for (int i = 0; i < ways.Length; i++)
            {
                bool golden = Ways[i].from == Gold || Ways[i].to == Gold;
                ways[i].gameObject.SetActive(!nimble && (gold || !golden));
                ways[i].Set(Ways[i].words, can && share[Ways[i].from] > 0);
            }
            rule.text = "A green hand fills 1 jar from every " + Wood.HandsForOne + " rays. A baker uses 1 jar for every " + Wood.HandsForOne + " leaves, and each jar used is 1 sugar."
                + (gold ? " Beside a golden hand, two green ones fill twice as many" + (w.Can(Power.Shield) ? ", and in glare it shields them both." : ".") : "");
            heading.text = today.trees == 1 ? "What this " + name + " makes in a day" : "What " + today.trees + " trees make in a day";
            for (int i = 0; i < rows.Length; i++) Show(rows[i], i);
            Seat(share);
        }

        static string Next(Wood w) => ((Season)(((int)w.Season + 1) % 4)).ToString().ToLowerInvariant();

        void Show(Row r, int i)
        {
            var w = Wood;
            var (_, rays, leaves, y) = Of(Skies[i]);
            bool open = leaves > 0, glare = w.GlareUnder(Skies[i]);
            r.Name.text = glare ? "A day of glare" : w.Misty && i == 0 ? "A bright mist" : SkyNames[i];
            r.Icon.sprite = Quill.Art(glare ? "weather_heat" : SkyArt[i]);
            r.Sugar.text = open ? Red(Net(y).ToString()) + " sugar" : "";
            int more = Net(y) - before[i];
            r.Was.text = !open || more == 0 ? "" : "it was " + before[i];
            r.Was.color = more > 0 ? More : Quill.Rubric;
            r.Filled.enabled = r.Baked.enabled = r.FilledCount.enabled = r.BakedCount.enabled = open;
            r.FilledBack.gameObject.SetActive(open);
            r.BakedBack.gameObject.SetActive(open);
            r.Note.color = open ? Quill.FadedInk : Quill.Ink;
            if (!open) { r.Note.text = i == 0 ? "Its leaves are not open in this season." : ""; return; }
            float most = Mathf.Max(1, Mathf.Max(y.Jars, y.Bakes));
            Quill.Place(r.FilledBar, 0, 0, r.BarW * y.Jars / most, r.FilledBack.sizeDelta.y);
            Quill.Place(r.BakedBar, 0, 0, r.BarW * y.Bakes / most, r.BakedBack.sizeDelta.y);
            r.FilledCount.text = y.Jars.ToString();
            r.BakedCount.text = y.Bakes.ToString();
            r.Note.text = (y.Spilt > 0 ? Scribe.Count(y.Spilt, "jar") + (y.Spilt == 1 ? " is" : " are") + " left over" : y.Bakes > y.Jars ? "The bakers wait for " + Scribe.Count(y.Bakes - y.Jars, "jar") : "Nothing is left over")
                + (y.Scorched > 0 ? ", and " + Red(y.Scorched + " sugar burn" + (y.Scorched == 1 ? "s" : "")) + " in the glare." : ".");
        }

        // ---------- the hands ----------

        /// <summary>Gives every hand its dress and its place. As few as possible change their trade, so that one sees who goes.</summary>
        void Seat(Share share)
        {
            int all = Mathf.Min(share.All, MostHands);
            var need = new[] { share.Green, share.Gold, share.White };
            for (int i = 0; i < hands.Length; i++)
            {
                var h = hands[i];
                if (i >= all) h.Trade = -1;
                else if (h.Trade >= 0 && need[h.Trade] > 0) need[h.Trade]--;
                else h.Trade = -2 - Mathf.Max(0, h.Trade); // wants a new one
            }
            var count = new int[3];
            for (int i = 0; i < hands.Length; i++)
            {
                var h = hands[i];
                if (h.Trade < -1)
                {
                    h.Trade = need[Green] > 0 ? Green : need[Gold] > 0 ? Gold : White;
                    need[h.Trade]--;
                    h.Leap = 1;
                    h.Look.sprite = Quill.Art(Quill.Either(Dress[h.Trade], "mote"));
                }
                h.Look.enabled = h.Trade >= 0;
                h.Look.raycastTarget = h.Trade >= 0;
            }
            // In the attic each golden hand stands between the two green ones that it helps.
            var order = new List<Hand>();
            var greens = new Queue<Hand>(System.Array.FindAll(hands, h => h.Trade == Green));
            foreach (var g in System.Array.FindAll(hands, h => h.Trade == Gold))
            {
                if (greens.Count > 0) order.Add(greens.Dequeue());
                order.Add(g);
                if (greens.Count > 0) order.Add(greens.Dequeue());
            }
            order.AddRange(greens);
            Stand(order, AtticFloor, AtticFrom, AtticTo);
            Stand(new List<Hand>(System.Array.FindAll(hands, h => h.Trade == White)), KitchenFloor, KitchenFrom, OvenAt);
        }

        void Stand(List<Hand> line, float floor, float left, float right)
        {
            float tall = room.y * 0.34f, wide = tall * 0.62f, from = room.x * left + wide / 2, span = room.x * (right - left) - wide;
            float step = line.Count < 2 ? 0 : Mathf.Min(wide * 1.05f, span / (line.Count - 1)), first = from + (span - step * (line.Count - 1)) / 2;
            for (int i = 0; i < line.Count; i++)
            {
                line[i].To = new Vector2(first + i * step, room.y * floor);
                line[i].Look.rectTransform.sizeDelta = new Vector2(wide, tall);
                line[i].Look.rectTransform.SetSiblingIndex(i);
            }
        }

        public void Frame(float dt)
        {
            if (!Shown) return;
            clock += dt;
            float ease = Mathf.Min(1, dt * 7);
            for (int i = 0; i < hands.Length; i++)
            {
                var h = hands[i];
                if (h.Trade < 0) continue;
                h.At = Vector2.Lerp(h.At, h.To, ease);
                h.Leap = Mathf.Max(0, h.Leap - dt * 1.8f);
                var rt = h.Look.rectTransform;
                float bob = Mathf.Abs(Mathf.Sin(clock * (h.Trade == White ? 1.7f : 2.1f) + i * 1.3f)) * room.y * 0.008f + Mathf.Sin(h.Leap * Mathf.PI) * room.y * 0.07f;
                rt.anchoredPosition = new Vector2(h.At.x, -h.At.y + rt.sizeDelta.y / 2 + bob);
            }
        }
    }
}
