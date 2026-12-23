using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>Between years: the cut trunk, where rings are spent on boons that last, and the old trees so far.</summary>
    public sealed class RingsPage : Leaf
    {
        const float Trunk = 788;
        static readonly float[] Radius = { 73, 165, 254, 342 };
        static readonly string[] CircleNames = { "The heart", "The second circle", "The third circle", "The bark" };

        sealed class Knot { public Image Plate, Icon; public Text Price; public RectTransform Rt; }

        readonly Knot[] knots = new Knot[Boon.All.Count];
        Text rings, title, does, cost, forest, remark;
        PlateButton carve, begin;
        Image chosenArt;
        readonly Image[] oldArt = new Image[Chronicle.OldGrowth];
        readonly Text[] oldNames = new Text[Chronicle.OldGrowth];
        int chosen;
        float glow;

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
                var plate = Quill.Picture(trunk, "knot", x - 40, y - 40, 80, 80, 0, true);
                var knot = knots[i] = new Knot { Plate = plate, Rt = plate.rectTransform, Icon = Quill.Picture(plate.transform, IconOf(b), 15, 13, 50, 50) };
                knot.Price = Quill.Write(plate.transform, Quill.Roman, 21, Quill.Cream, TextAnchor.MiddleCenter, 0, 60, 80, 24);
                knot.Price.gameObject.AddComponent<Outline>().effectColor = Quill.Ink;
                plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (chosen == k && Chronicle.CanCarve(k)) Carve(); else { chosen = k; Folio.Lute.Pluck(3); } Refresh(); });
            }
        }

        void BindWide()
        {
            Quill.Write(Root, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, 48, 20, 600, 50, "The Rings of the Trunk");
            BindTrunk(Root, 462, 480, 1);
            const float X = 930, W = 622;
            Quill.Picture(Root, "trunk_icon", X, 24, 60, 60);
            rings = Quill.Write(Root, Quill.Roman, 46, Quill.Ink, TextAnchor.MiddleLeft, X + 72, 24, 420, 58);

            Quill.Picture(Root, "plate", X, 104, W, 196, 6);
            chosenArt = Quill.Fill(Root, Color.white, X + 16, 122, 110, 110);
            chosenArt.preserveAspect = true;
            title = Quill.Write(Root, Quill.Roman, 33, Quill.Rubric, TextAnchor.MiddleLeft, X + 144, 114, W - 160, 44);
            does = Quill.Write(Root, Quill.Roman, 25, Quill.Ink, TextAnchor.UpperLeft, X + 144, 162, W - 160, 70);
            cost = Quill.Write(Root, Quill.Italic, 21, Quill.FadedInk, TextAnchor.MiddleLeft, X + 144, 240, 230, 48);
            carve = Quill.Button(Root, X + W - 236, 238, 220, 50, 25, Carve);

            Quill.Write(Root, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, X, 312, W, 44, "Old Trees");
            forest = Quill.Write(Root, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleRight, X + 170, 314, W - 170, 44);
            for (int i = 0; i < oldArt.Length; i++)
            {
                float x = X + i % 5 * 125, y = 362 + i / 5 * 172;
                Quill.Picture(Root, "plate", x, y, 119, 164, 6);
                oldArt[i] = Quill.Fill(Root, Color.white, x + 8, y + 6, 103, 96);
                oldArt[i].preserveAspect = true;
                oldNames[i] = Quill.Write(Root, Quill.Italic, 17, Quill.Ink, TextAnchor.MiddleCenter, x + 2, y + 100, 115, 60);
            }
            Quill.Button(Root, X + 500, 534 + 4, 119, 74, 21, () => Folio.ToHerbal()).Label.text = "The\nHerbal";

            begin = Quill.Button(Root, X + 116, 730, 390, 76, 32, () => Folio.BeginYear());
            remark = Quill.Write(Root, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleCenter, X, 816, W, 40);
        }

        /// <summary>On an upright page the trunk fills the width, what is chosen is told of right below it, and the old trees come after.</summary>
        void BindTall()
        {
            const float Wide = 696;
            Quill.Write(Root, Quill.Uncial, 38, Quill.Rubric, TextAnchor.MiddleLeft, 24, 14, 300, 56, "The Rings");
            Quill.Picture(Root, "trunk_icon", 330, 14, 54, 54);
            rings = Quill.Write(Root, Quill.Roman, 40, Quill.Ink, TextAnchor.MiddleLeft, 396, 12, 310, 58);
            float foot = Sheet.H - 14 - 84;
            var on = Quill.Scroll(Root, 10, 78, Wide, foot - 10 - 78, 1318);
            BindTrunk(on, Wide / 2, 352, 0.885f);

            float y = 706;
            Quill.Picture(on, "plate", 4, y, Wide - 8, 176, 6);
            chosenArt = Quill.Fill(on, Color.white, 14, y + 12, 104, 104);
            chosenArt.preserveAspect = true;
            title = Quill.Write(on, Quill.Roman, 34, Quill.Rubric, TextAnchor.MiddleLeft, 132, y + 6, Wide - 150, 44);
            does = Quill.Write(on, Quill.Roman, 27, Quill.Ink, TextAnchor.UpperLeft, 132, y + 50, Wide - 150, 62);
            cost = Quill.Write(on, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleLeft, 18, y + 114, 380, 56);
            cost.lineSpacing = 0.86f;
            carve = Quill.Button(on, Wide - 282, y + 104, 268, 64, 28, Carve);

            y += 192;
            Quill.Write(on, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 14, y, 300, 44, "Old Trees");
            forest = Quill.Write(on, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleRight, 210, y, Wide - 220, 44);
            for (int i = 0; i < oldArt.Length; i++)
            {
                float x = 4 + i % 5 * 138, top = y + 52 + i / 5 * 184;
                Quill.Picture(on, "plate", x, top, 132, 176, 6);
                oldArt[i] = Quill.Fill(on, Color.white, x + 12, top + 6, 108, 104);
                oldArt[i].preserveAspect = true;
                oldNames[i] = Quill.Write(on, Quill.Italic, 20, Quill.Ink, TextAnchor.MiddleCenter, x + 2, top + 108, 128, 66);
            }
            remark = Quill.Write(on, Quill.Italic, 23, Quill.FadedInk, TextAnchor.MiddleCenter, 558, y + 236, 134, 176);
            remark.resizeTextForBestFit = true;
            remark.resizeTextMinSize = 14;
            remark.resizeTextMaxSize = 23;
            begin = Quill.Button(Root, 14, foot, 480, 84, 34, () => Folio.BeginYear());
            Quill.Button(Root, 504, foot, 202, 84, 27, () => Folio.ToHerbal()).Label.text = "The Herbal";
        }

        public void GoOnFrom(RingsPage last) { chosen = last.chosen; if (Root.gameObject.activeSelf) Refresh(); }

        static string IconOf(Boon b)
        {
            if (b.Icon == "packet") return "packet_0";
            if (b.Icon == "gold") return "mote";
            if (b.Icon == "autumn") return "leaf_fall";
            return CardView.Picture(Card.Find(b.Icon));
        }

        public override void Opened()
        {
            // Start on something that can be had.
            for (int i = 0; i < knots.Length; i++) if (Chronicle.CanCarve(i)) { chosen = i; break; }
            remark.text = "In the margin: \u201C" + Names.Remark(Chronicle.S.years * 7 + 3) + "\u201D";
            Refresh();
        }

        void Carve()
        {
            if (!Chronicle.Carve(chosen)) return;
            glow = 1;
            Folio.Lute.Gild();
            Folio.Game.Save();
            Refresh();
        }

        void Refresh()
        {
            var s = Chronicle.S;
            rings.text = Scribe.Count(s.rings, "ring") + " to carve";
            var b = Boon.All[chosen];
            chosenArt.sprite = Quill.Art(IconOf(b));
            title.text = b.Name;
            does.text = b.Does;
            bool done = s.boons[chosen], shut = !Chronicle.CircleOpen(b.Circle);
            cost.text = done ? "Carved for good" : shut ? CircleNames[b.Circle] + " opens after\n" + Scribe.Count(Boon.Opens[b.Circle], "carving") : CircleNames[b.Circle];
            carve.Set(done ? "Carved" : "Carve, " + Scribe.Count(b.Price, "ring"), Chronicle.CanCarve(chosen));
            for (int i = 0; i < knots.Length; i++)
            {
                var k = knots[i];
                bool have = s.boons[i], can = Chronicle.CanCarve(i), closed = !Chronicle.CircleOpen(Boon.All[i].Circle);
                k.Plate.color = have ? new Color(1, 0.84f, 0.4f) : can ? Color.white : closed ? new Color(0.5f, 0.42f, 0.34f, 0.8f) : new Color(0.78f, 0.7f, 0.6f);
                k.Icon.color = have || can ? Color.white : closed ? new Color(0.3f, 0.25f, 0.2f, 0.45f) : new Color(0.75f, 0.7f, 0.65f, 0.85f);
                k.Price.text = have ? "" : Boon.All[i].Price.ToString();
            }
            forest.text = s.old.Count >= Chronicle.OldGrowth ? "An old growth forest" : s.old.Count + " of " + Chronicle.OldGrowth + (Sheet.Tall ? ", no more than two of a kind" : ", and no more than two of a kind");
            for (int i = 0; i < oldArt.Length; i++)
            {
                bool any = i < s.old.Count;
                oldArt[i].enabled = any;
                if (any) oldArt[i].sprite = Quill.Art(CardView.TreeArt(s.old[i].card, 3, 1));
                oldNames[i].text = any ? s.old[i].name + "\n<size=" + (Sheet.Tall ? 18 : 15) + ">" + Card.All[s.old[i].card].Name.ToLowerInvariant() + ", year " + Scribe.Roman(s.old[i].year) + "</size>" : "";
            }
            begin.Set("Begin year " + Scribe.Roman(s.years + 1), true);
        }

        public override void Frame(float dt, float moved)
        {
            glow = Mathf.Max(0, glow - dt * 1.5f);
            for (int i = 0; i < knots.Length; i++)
            {
                float s = i == chosen ? 1.16f + 0.3f * glow : Chronicle.CanCarve(i) ? 1 + 0.03f * Mathf.Sin(Time.unscaledTime * 3 + i) : 1;
                knots[i].Rt.localScale = Vector3.one * s * (Sheet.Tall ? 1.12f : 1);
            }
        }
    }
}
