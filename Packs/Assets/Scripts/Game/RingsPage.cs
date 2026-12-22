using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>Between years: the cut trunk, where rings are spent on boons that last, and the old trees so far.</summary>
    public sealed class RingsPage : Leaf
    {
        const float CX = 470, CY = 462;
        static readonly float[] Radius = { 78, 176, 272, 366 };
        static readonly string[] CircleNames = { "The heart", "The second circle", "The third circle", "The bark" };

        sealed class Knot { public Image Plate, Icon; public Text Price; public RectTransform Rt; }

        readonly Knot[] knots = new Knot[Boon.All.Count];
        readonly Text rings, title, does, cost, forest, remark;
        readonly PlateButton carve, begin;
        readonly Image chosenArt;
        readonly Image[] oldArt = new Image[Chronicle.OldGrowth];
        readonly Text[] oldNames = new Text[Chronicle.OldGrowth];
        int chosen;
        float glow;

        public RingsPage(Folio folio) : base(folio, "Rings")
        {
            Quill.Write(Root, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, 48, 20, 600, 50, "The Rings of the Trunk");
            Quill.Picture(Root, "trunk", CX - 422, CY - 422, 844, 844);
            var count = new int[Radius.Length];
            var at = new int[Radius.Length];
            foreach (var b in Boon.All) count[b.Circle]++;
            for (int i = 0; i < knots.Length; i++)
            {
                int k = i;
                var b = Boon.All[i];
                float turn = (at[b.Circle]++ + (b.Circle % 2) * 0.5f) / count[b.Circle] * Mathf.PI * 2 - Mathf.PI / 2;
                float x = CX + Mathf.Cos(turn) * Radius[b.Circle], y = CY + Mathf.Sin(turn) * Radius[b.Circle];
                var plate = Quill.Picture(Root, "knot", x - 40, y - 40, 80, 80, 0, true);
                var knot = knots[i] = new Knot { Plate = plate, Rt = plate.rectTransform, Icon = Quill.Picture(plate.transform, IconOf(b), 15, 13, 50, 50) };
                knot.Price = Quill.Write(plate.transform, Quill.Uncial, 19, Quill.Cream, TextAnchor.MiddleCenter, 0, 60, 80, 24);
                knot.Price.gameObject.AddComponent<Outline>().effectColor = Quill.Ink;
                plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (chosen == k && Chronicle.CanCarve(k)) Carve(); else { chosen = k; Folio.Lute.Pluck(3); } Refresh(); });
            }

            const float X = 930, W = 622;
            Quill.Picture(Root, "trunk_icon", X, 24, 60, 60);
            rings = Quill.Write(Root, Quill.Roman, 46, Quill.Ink, TextAnchor.MiddleLeft, X + 72, 24, 420, 58);

            Quill.Picture(Root, "plate", X, 104, W, 196, 6);
            chosenArt = Quill.Fill(Root, Color.white, X + 16, 122, 110, 110);
            chosenArt.preserveAspect = true;
            title = Quill.Write(Root, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, X + 144, 114, W - 160, 44);
            does = Quill.Write(Root, Quill.Roman, 25, Quill.Ink, TextAnchor.UpperLeft, X + 144, 162, W - 160, 70);
            cost = Quill.Write(Root, Quill.Italic, 21, Quill.FadedInk, TextAnchor.MiddleLeft, X + 144, 240, 230, 48);
            carve = Quill.Button(Root, X + W - 236, 238, 220, 50, 25, Carve);

            Quill.Write(Root, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, X, 312, W, 44, "Old Trees");
            forest = Quill.Write(Root, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleRight, X + 170, 314, W - 170, 44);
            for (int i = 0; i < oldArt.Length; i++)
            {
                float x = X + i % 5 * 125, y = 362 + i / 5 * 172;
                Quill.Picture(Root, "plate", x, y, 119, 164, 6);
                oldArt[i] = Quill.Fill(Root, Color.white, x + 8, y + 8, 103, 104);
                oldArt[i].preserveAspect = true;
                oldNames[i] = Quill.Write(Root, Quill.Italic, 18, Quill.Ink, TextAnchor.MiddleCenter, x + 2, y + 114, 115, 48);
            }
            Quill.Button(Root, X + 500, 534 + 4, 119, 74, 21, () => Folio.ToHerbal()).Label.text = "The\nHerbal";

            begin = Quill.Button(Root, X + 116, 730, 390, 76, 32, () => Folio.BeginYear());
            remark = Quill.Write(Root, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleCenter, X, 816, W, 40);
        }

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
            rings.text = Scribe.Count(s.rings, "ring") + (s.rings == 1 ? " to carve" : " to carve");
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
            forest.text = s.old.Count >= Chronicle.OldGrowth ? "An old growth forest" : s.old.Count + " of " + Chronicle.OldGrowth + ", and no more than two of a kind";
            for (int i = 0; i < oldArt.Length; i++)
            {
                bool any = i < s.old.Count;
                oldArt[i].enabled = any;
                if (any) oldArt[i].sprite = Quill.Art(CardView.TreeArt(s.old[i].card, 3, 1));
                oldNames[i].text = any ? s.old[i].name + "\n<size=15>" + Card.All[s.old[i].card].Name.ToLowerInvariant() + ", year " + Scribe.Roman(s.old[i].year) + "</size>" : "";
            }
            begin.Set("Begin year " + Scribe.Roman(s.years + 1), true);
        }

        public override void Frame(float dt, float moved)
        {
            glow = Mathf.Max(0, glow - dt * 1.5f);
            for (int i = 0; i < knots.Length; i++)
            {
                float s = i == chosen ? 1.16f + 0.3f * glow : Chronicle.CanCarve(i) ? 1 + 0.03f * Mathf.Sin(Time.unscaledTime * 3 + i) : 1;
                knots[i].Rt.localScale = Vector3.one * s;
            }
        }
    }
}
