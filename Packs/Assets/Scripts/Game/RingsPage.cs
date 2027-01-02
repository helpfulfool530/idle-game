using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>
    /// Between the years of a wood: the cut trunk, where rings are spent on boons, the old trees so far, and the abbot's wishes for the
    /// year to come. When the wood is grown, one boon is taken from the trunk to keep for every wood after it.
    /// </summary>
    public sealed class RingsPage : Leaf
    {
        const float Trunk = 788;
        const int Slots = 9;         // no wood asks for more old trees than this
        static readonly float[] Radius = { 58, 134, 208, 279, 348 };
        static readonly string[] CircleNames = { "The heart", "The second circle", "The third circle", "The fourth circle", "The bark" };

        sealed class Knot { public Image Plate, Icon; public Text Price; public RectTransform Rt; }
        sealed class WishRow { public Image Plate, Mark; public Text Words, Worth; }

        readonly Knot[] knots = new Knot[Boon.All.Count];
        readonly Image[] oldPlates = new Image[Slots], oldArt = new Image[Slots];
        readonly Text[] oldNames = new Text[Slots];
        readonly WishRow[] wishes = new WishRow[3];
        Text heading, wishHead, rings, title, does, cost, land, forest, asks, remark;
        PlateButton carve, begin;
        Image chosenArt;
        int chosen;
        float glow;

        bool Keeping => Chronicle.S.mayKeep;

        public RingsPage(Folio folio) : base(folio, "Rings")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        /// <summary>The cut trunk with its knots, around a middle, k times as large as on the wide page.</summary>
        void BindTrunk(Transform on, float cx, float cy, float k0)
        {
            var trunk = Quill.Picture(on, "trunk", cx - Trunk / 2, cy - Trunk / 2, Trunk, Trunk).rectTransform;
            trunk.localScale = Vector3.one * k0;
            var count = new int[Radius.Length];
            var at = new int[Radius.Length];
            foreach (var b in Boon.All) count[b.Circle]++;
            for (int i = 0; i < knots.Length; i++)
            {
                int k = i;
                var b = Boon.All[i];
                float turn = (at[b.Circle]++ + (b.Circle % 2) * 0.5f) / count[b.Circle] * Mathf.PI * 2 - Mathf.PI / 2;
                float x = Trunk / 2 + Mathf.Cos(turn) * Radius[b.Circle], y = Trunk / 2 + Mathf.Sin(turn) * Radius[b.Circle];
                var plate = Quill.Picture(trunk, "knot", x - 36, y - 36, 72, 72, 0, true);
                var knot = knots[i] = new Knot { Plate = plate, Rt = plate.rectTransform, Icon = Quill.Picture(plate.transform, IconOf(b), 13, 11, 46, 46) };
                knot.Price = Quill.Write(plate.transform, Quill.Roman, 20, Quill.Cream, TextAnchor.MiddleCenter, 0, 53, 72, 24);
                knot.Price.gameObject.AddComponent<Outline>().effectColor = Quill.Ink;
                plate.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    if (chosen == k && !Keeping && Chronicle.CanCarve(k)) Carve();
                    else { chosen = k; Folio.Sounds.Play("touch"); }
                    Refresh();
                });
            }
        }

        /// <summary>One of the three wishes: pressed to choose it, and again to let it go.</summary>
        void BindWish(Transform on, int i, float x, float y, float w, float h, int size)
        {
            var plate = Quill.Picture(on, "plate", x, y, w, h, 6, true);
            var row = wishes[i] = new WishRow { Plate = plate };
            float mark = Mathf.Min(h - 14, 40);
            row.Mark = Quill.Picture(plate.transform, "wax", 8, (h - mark) / 2, mark, mark);
            row.Words = Quill.Write(plate.transform, Quill.Roman, size, Quill.Ink, TextAnchor.MiddleLeft, mark + 18, 0, w - mark - 128, h);
            row.Worth = Quill.Write(plate.transform, Quill.Italic, size, Quill.FadedInk, TextAnchor.MiddleRight, w - 112, 0, 102, h);
            plate.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (i >= Chronicle.S.wishes.Length) return;
                Chronicle.Choose(Chronicle.S.wishes[i]);
                Folio.Sounds.Play("touch");
                Folio.Game.Save();
                Refresh();
            });
        }

        void BindWide()
        {
            heading = Quill.Write(Root, Quill.Roman, 46, Quill.Rubric, TextAnchor.MiddleLeft, 48, 20, 830, 54); // the uncial H of the heath would read as a D
            BindTrunk(Root, 462, 480, 1);
            BindHearing(Root, 30, 836, 150, 40, 20);
            BindFeedback(Root, 744, 836, 150, 40, 20);
            const float X = 930, W = 622;
            Quill.Picture(Root, "trunk_icon", X, 20, 54, 54);
            rings = Quill.Write(Root, Quill.Roman, 40, Quill.Ink, TextAnchor.MiddleLeft, X + 64, 18, 272, 58);
            Fits(rings, 24);
            Quill.Button(Root, X + 344, 22, 134, 50, 22, () => Folio.ToValley()).Label.text = "The Valley";
            Quill.Button(Root, X + 488, 22, 134, 50, 22, () => Folio.ToHerbal()).Label.text = "The Herbal";

            Quill.Picture(Root, "plate", X, 88, W, 158, 6);
            chosenArt = Quill.Fill(Root, Color.white, X + 14, 102, 92, 92);
            chosenArt.preserveAspect = true;
            title = Quill.Write(Root, Quill.Roman, 30, Quill.Rubric, TextAnchor.MiddleLeft, X + 122, 94, W - 136, 40);
            does = Quill.Write(Root, Quill.Roman, 23, Quill.Ink, TextAnchor.UpperLeft, X + 122, 135, W - 136, 56);
            cost = Quill.Write(Root, Quill.Italic, 19, Quill.FadedInk, TextAnchor.MiddleLeft, X + 122, 194, 240, 46);
            carve = Quill.Button(Root, X + W - 240, 192, 228, 46, 23, Carve);

            land = Quill.Write(Root, Quill.Roman, 20, Quill.Ink, TextAnchor.MiddleLeft, X + 4, 250, W - 8, 74);
            Fits(land, 14);

            Quill.Write(Root, Quill.Uncial, 27, Quill.Rubric, TextAnchor.MiddleLeft, X, 324, 200, 36, "Old Trees");
            forest = Quill.Write(Root, Quill.Italic, 19, Quill.Ink, TextAnchor.MiddleRight, X + 170, 326, W - 170, 34);
            for (int i = 0; i < Slots; i++)
            {
                float x = X + i % 5 * 125, y = 362 + i / 5 * 122;
                oldPlates[i] = Quill.Picture(Root, "plate", x, y, 121, 118, 6);
                oldArt[i] = Quill.Fill(Root, Color.white, x + 8, y + 4, 105, 70);
                oldArt[i].preserveAspect = true;
                oldNames[i] = Quill.Write(Root, Quill.Italic, 15, Quill.Ink, TextAnchor.MiddleCenter, x + 2, y + 74, 117, 42);
            }

            wishHead = Quill.Write(Root, Quill.Uncial, 27, Quill.Rubric, TextAnchor.MiddleLeft, X, 608, 300, 36, "The Abbot's Wishes");
            asks = Quill.Write(Root, Quill.Italic, 19, Quill.Ink, TextAnchor.MiddleRight, X + 290, 610, W - 290, 34);
            for (int i = 0; i < wishes.Length; i++) BindWish(Root, i, X, 646 + i * 46, W, 43, 20);

            begin = Quill.Button(Root, X + 106, 792, 410, 58, 29, Begin);
            remark = Quill.Write(Root, Quill.Italic, 18, Quill.FadedInk, TextAnchor.MiddleCenter, X, 850, W, 28);
        }

        /// <summary>On an upright page the trunk fills the width, what is chosen is told of right below it, then come the wishes and the old trees.</summary>
        void BindTall()
        {
            const float Wide = 696;
            heading = Quill.Write(Root, Quill.Roman, 40, Quill.Rubric, TextAnchor.MiddleLeft, 24, 14, 370, 56);
            Fits(heading, 22);
            Quill.Picture(Root, "trunk_icon", 404, 14, 54, 54);
            rings = Quill.Write(Root, Quill.Roman, 38, Quill.Ink, TextAnchor.MiddleLeft, 466, 12, 250, 58);
            float foot = Sheet.H - 14 - 84;
            var on = Quill.Scroll(Root, 10, 78, Wide, foot - 10 - 78, 1760);
            BindTrunk(on, Wide / 2, 352, 0.885f);
            BindHearing(on, 2, 8, 112, 46, 19);
            BindFeedback(on, Wide - 114, 8, 112, 46, 19);

            float y = 706;
            Quill.Picture(on, "plate", 4, y, Wide - 8, 176, 6);
            chosenArt = Quill.Fill(on, Color.white, 14, y + 12, 104, 104);
            chosenArt.preserveAspect = true;
            title = Quill.Write(on, Quill.Roman, 34, Quill.Rubric, TextAnchor.MiddleLeft, 132, y + 6, Wide - 150, 44);
            does = Quill.Write(on, Quill.Roman, 27, Quill.Ink, TextAnchor.UpperLeft, 132, y + 50, Wide - 150, 62);
            cost = Quill.Write(on, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleLeft, 18, y + 114, 380, 56);
            cost.lineSpacing = 0.86f;
            carve = Quill.Button(on, Wide - 302, y + 104, 288, 64, 28, Carve);

            y += 190;
            wishHead = Quill.Write(on, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, 14, y, 360, 44, "The Abbot's Wishes");
            asks = Quill.Write(on, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleRight, 360, y, Wide - 370, 44);
            for (int i = 0; i < wishes.Length; i++) BindWish(on, i, 4, y + 50 + i * 82, Wide - 8, 76, 26);

            y += 50 + 3 * 82 + 6;
            land = Quill.Write(on, Quill.Roman, 26, Quill.Ink, TextAnchor.MiddleLeft, 14, y, Wide - 28, 128);
            Fits(land, 18);
            y += 134;
            Quill.Write(on, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, 14, y, 300, 44, "Old Trees");
            forest = Quill.Write(on, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleRight, 210, y, Wide - 220, 44);
            for (int i = 0; i < Slots; i++)
            {
                float x = 4 + i % 5 * 138, top = y + 52 + i / 5 * 184;
                oldPlates[i] = Quill.Picture(on, "plate", x, top, 132, 176, 6);
                oldArt[i] = Quill.Fill(on, Color.white, x + 12, top + 6, 108, 104);
                oldArt[i].preserveAspect = true;
                oldNames[i] = Quill.Write(on, Quill.Italic, 20, Quill.Ink, TextAnchor.MiddleCenter, x + 2, top + 108, 128, 66);
            }
            remark = Quill.Write(on, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleCenter, 30, y + 52 + 2 * 184, Wide - 60, 60);
            begin = Quill.Button(Root, 14, foot, 416, 84, 32, Begin);
            Quill.Button(Root, 438, foot, 130, 84, 26, () => Folio.ToValley()).Label.text = "Valley";
            Quill.Button(Root, 576, foot, 130, 84, 26, () => Folio.ToHerbal()).Label.text = "Herbal";
        }

        /// <summary>Lets words shrink rather than run over what is below them.</summary>
        static void Fits(Text t, int least)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = least;
            t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        public void GoOnFrom(RingsPage last) { chosen = last.chosen; if (Root.gameObject.activeSelf) Refresh(); }

        public static string IconOf(Boon b)
        {
            if (b.Icon == "packet") return "packet_0";
            if (b.Icon == "gold") return "mote";
            if (b.Icon == "autumn") return "leaf_fall";
            return CardView.Picture(Card.Find(b.Icon));
        }

        public override void Opened()
        {
            // Start on something that can be had.
            for (int i = 0; i < knots.Length; i++) if (Keeping ? Chronicle.MayKeep(i) : Chronicle.CanCarve(i)) { chosen = i; break; }
            remark.text = "In the margin: “" + Names.Remark(Chronicle.S.years * 7 + 3) + "”";
            Refresh();
        }

        void Carve()
        {
            if (Keeping)
            {
                if (!Chronicle.Keep(chosen)) return;
                Folio.Sounds.Play("gild");
                Folio.Game.Save();
                Folio.ToValley();
                return;
            }
            if (!Chronicle.Carve(chosen)) return;
            glow = 1;
            Folio.Sounds.Play("gild");
            Folio.Game.Save();
            Refresh();
        }

        void Begin()
        {
            if (Chronicle.S.wood >= 0) Folio.BeginYear();
        }

        void Refresh()
        {
            var s = Chronicle.S;
            var wood = Chronicle.Wood;
            heading.text = Keeping ? "What will you take along?" : wood.Name;
            ShowHearing();
            rings.text = Keeping ? "One boon" : Scribe.Count(s.rings, "ring") + (Sheet.Tall ? "" : " to carve");
            var b = Boon.All[chosen];
            chosenArt.sprite = Quill.Art(IconOf(b));
            title.text = b.Name;
            does.text = b.Does;
            bool done = s.boons[chosen], shut = !Chronicle.CircleOpen(b.Circle);
            if (Keeping)
            {
                cost.text = s.kept[chosen] ? "Yours already" : done ? "It will be carved in\nevery trunk after this" : "Not carved in this trunk";
                carve.Set(s.kept[chosen] ? "Yours" : "Take this along", Chronicle.MayKeep(chosen));
            }
            else
            {
                cost.text = s.kept[chosen] ? "Brought from another wood" : done ? "Carved, for this wood" : shut ? CircleNames[b.Circle] + " opens after\n" + Scribe.Count(Boon.Opens[b.Circle], "carving") : CircleNames[b.Circle];
                carve.Set(done ? "Carved" : "Carve, " + Scribe.Count(b.Price, "ring"), Chronicle.CanCarve(chosen));
            }
            for (int i = 0; i < knots.Length; i++)
            {
                var k = knots[i];
                bool have = s.boons[i], can = Keeping ? Chronicle.MayKeep(i) : Chronicle.CanCarve(i), closed = !Chronicle.CircleOpen(Boon.All[i].Circle) || Keeping && !have;
                k.Plate.color = s.kept[i] ? new Color(0.55f, 0.85f, 0.5f) : have ? new Color(1, 0.84f, 0.4f) : can ? Color.white : closed ? new Color(0.5f, 0.42f, 0.34f, 0.8f) : new Color(0.78f, 0.7f, 0.6f);
                k.Icon.color = have || can ? Color.white : closed ? new Color(0.3f, 0.25f, 0.2f, 0.45f) : new Color(0.75f, 0.7f, 0.65f, 0.85f);
                k.Price.text = have || Keeping ? "" : Boon.All[i].Price.ToString();
            }

            var old = s.wood < 0 && s.grown.Count > 0 && s.old.Count == 0 ? s.grown[s.grown.Count - 1].trees : s.old;
            int slots = Mathf.Min(Slots, Mathf.Max(wood.Old, old.Count));
            if (Keeping)
            {
                land.text = "The wood stays on the map with its old trees. A new one begins with a new trunk, and with every boon that you have kept. " + Quill.Greened("Green knots are kept already.");
                forest.text = Scribe.Count(old.Count, "old tree");
                asks.text = "";
            }
            else
            {
                land.text = (Chronicle.LastYear ? Quill.Red("The old trees stand, so the coming year is the last here.") + " Its great beasts are a quarter stronger. Come through it, and the wood is done.\n" : "") + LandWords();
                forest.text = Chronicle.LastYear ? "All of them stand" : old.Count + " of " + wood.Old + (Sheet.Tall ? ", no more than two of a kind" : " to finish the wood, and no more than two of a kind");
                asks.text = Sheet.Tall ? "choose one" : "choose one, for more rings";
            }
            for (int i = 0; i < Slots; i++)
            {
                bool any = i < old.Count;
                oldPlates[i].enabled = i < slots;
                oldArt[i].enabled = any;
                if (any) oldArt[i].sprite = Quill.Art(CardView.TreeArt(old[i].card, 3, 1));
                oldNames[i].text = any ? old[i].name + "\n<size=" + (Sheet.Tall ? 18 : 13) + ">" + Card.All[old[i].card].Name.ToLowerInvariant() + ", year " + Scribe.Roman(old[i].year) + "</size>" : "";
            }
            wishHead.enabled = !Keeping;
            for (int i = 0; i < wishes.Length; i++)
            {
                var row = wishes[i];
                bool on = !Keeping && i < s.wishes.Length;
                row.Plate.gameObject.SetActive(on);
                if (!on) continue;
                bool picked = s.wish == s.wishes[i];
                row.Mark.color = picked ? Color.white : new Color(0.4f, 0.3f, 0.2f, 0.25f);
                row.Plate.color = picked ? new Color(1, 0.9f, 0.6f) : Color.white;
                row.Words.text = Wish.All[Wish.Find(s.wishes[i])].Text;
                row.Worth.text = "+" + Chronicle.WishWorth + " rings";
            }
            begin.Set(Keeping ? "Choose what to keep" : Chronicle.LastYear ? "Begin the last year" : "Begin year " + Scribe.Roman(s.woodYears + 1), !Keeping);
        }

        /// <summary>What this land does. The Old Heart is told anew every year.</summary>
        string LandWords()
        {
            var wood = Chronicle.Wood;
            int nature = Chronicle.NatureOf(Chronicle.S.wood, Chronicle.S.woodYears);
            if (Chronicle.S.wood != Wood.Heart) return wood.Says + " " + Quill.Faded("<i>" + wood.Advice + "</i>");
            string words = "This year:";
            foreach (var r in Wood.Natures) if ((nature & (int)r) != 0) words += " " + Wood.Of(r).Says;
            return words;
        }

        public override void Frame(float dt, float moved)
        {
            glow = Mathf.Max(0, glow - dt * 1.5f);
            for (int i = 0; i < knots.Length; i++)
            {
                bool can = Keeping ? Chronicle.MayKeep(i) : Chronicle.CanCarve(i);
                float s = i == chosen ? 1.16f + 0.3f * glow : can ? 1 + 0.03f * Mathf.Sin(Time.unscaledTime * 3 + i) : 1;
                knots[i].Rt.localScale = Vector3.one * s * (Sheet.Tall ? 1.12f : 1);
            }
        }
    }
}
