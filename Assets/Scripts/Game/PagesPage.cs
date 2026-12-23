using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What lasts from wood to wood: the kinds of tree on the left page, and lasting help on the right.</summary>
    public sealed partial class PagesPage : Page
    {
        sealed class Row
        {
            public Image Picture;
            public Text Name, Words;
            public PlateButton Buy;
            public Image[] Pips;
        }

        readonly Row[] kinds = new Row[Kind.All.Count], leaves = new Row[LiberSilvae.Leaf.All.Count];
        Text earth, note, marks;
        PlateButton go, anew;
        bool sure, sureAnew;

        public PagesPage(Book book) : base(book, "PagesPage", "book_plain")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
        {
            Quill.Write(Leaf, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 108, 50, 500, 46, "The Kinds of Tree");
            for (int i = 0; i < kinds.Length; i++)
            {
                int k = i;
                float y = 104 + i * 78;
                var r = kinds[i] = new Row();
                r.Picture = Quill.Fill(Leaf, Color.white, 104, y + 2, 78, 72);
                r.Picture.preserveAspect = true;
                r.Name = Quill.Write(Leaf, Quill.Roman, 24, Quill.Ink, TextAnchor.MiddleLeft, 192, y, 360, 30);
                r.Words = Quill.Write(Leaf, Quill.Italic, 18, Quill.FadedInk, TextAnchor.UpperLeft, 192, y + 29, 418, 46);
                r.Buy = Quill.Button(Leaf, 622, y + 16, 118, 42, 20, () => { if (Codex.WriteKind(k)) Wrote(); });
                Quill.Fill(Leaf, new Color(0.3f, 0.18f, 0.08f, 0.22f), 104, y + 76, 636, 1.2f);
            }

            Quill.Write(Leaf, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 856, 50, 400, 46, "Lasting Help");
            earth = Quill.Write(Leaf, Quill.Roman, 32, Quill.Ink, TextAnchor.MiddleRight, 1160, 46, 340, 42);
            note = Quill.Write(Leaf, Quill.Italic, 19, Quill.FadedInk, TextAnchor.MiddleRight, 1100, 82, 400, 24);
            for (int i = 0; i < leaves.Length; i++)
            {
                int l = i;
                float y = 112 + i * 59;
                var r = leaves[i] = new Row();
                r.Name = Quill.Write(Leaf, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleLeft, 858, y, 300, 28);
                r.Words = Quill.Write(Leaf, Quill.Italic, 18, Quill.FadedInk, TextAnchor.UpperLeft, 858, y + 27, 512, 26);
                int times = LiberSilvae.Leaf.All[i].Prices.Length;
                r.Pips = new Image[times];
                for (int p = 0; p < times; p++) r.Pips[p] = Quill.Picture(Leaf, "pip_empty", 1356 - (times - p) * 24, y + 3, 22, 22);
                r.Buy = Quill.Button(Leaf, 1384, y + 6, 118, 42, 20, () => { if (Codex.WriteLeaf(l)) Wrote(); });
                Quill.Fill(Leaf, new Color(0.3f, 0.18f, 0.08f, 0.22f), 858, y + 56, 644, 1.2f);
            }
            var plate = Quill.Picture(Leaf, "plate", 856, 650, 646, 92, 8).transform;
            marks = Quill.Write(plate, Quill.Roman, 19, Quill.Ink, TextAnchor.MiddleLeft, 16, 4, 616, 84);
            marks.lineSpacing = 1;
            go = Quill.Button(Leaf, 1084, 756, 418, 58, 26, Go);
            anew = Quill.Button(Leaf, 856, 764, 210, 42, 19, Anew);
        }

        void Anew()
        {
            if (!sureAnew) { sureAnew = true; Refresh(); return; }
            Book.Game.BeginAnew();
            Book.Restart();
        }

        void Wrote()
        {
            sure = sureAnew = false;
            Book.Game.Save();
            Refresh();
        }

        void Go()
        {
            if (Wood == null) { Book.BeginWood(); return; }
            if (!sure) { sure = true; Refresh(); return; }
            sure = false;
            Book.StormComes();
        }

        public override void Opened() => sure = sureAnew = false;

        public override void Refresh()
        {
            var s = Codex.S;
            bool growing = Wood != null;
            if (Sheet.Tall) RefreshTall(growing);
            earth.text = Scribe.Number(s.earth) + " black earth";
            note.text = growing ? "to be spent after the storm" : "Write, then sow a new wood";
            for (int k = 0; k < kinds.Length; k++)
            {
                var kind = Kind.All[k];
                bool known = s.kinds[k];
                kinds[k].Picture.sprite = Quill.Art(TreeView.Portrait(k, Kind.Mature));
                kinds[k].Picture.color = known ? Color.white : new Color(0.35f, 0.28f, 0.2f, 0.6f);
                kinds[k].Name.text = kind.Name + "  <i><size=" + (Sheet.Tall ? 24 : 19) + ">" + kind.Latin + "</size></i>";
                kinds[k].Words.text = kind.Words;
                kinds[k].Buy.gameObject.SetActive(!known && kind.Arrives == 0);
                kinds[k].Buy.Set(kind.Page + " earth", !growing && s.earth >= kind.Page);
            }
            for (int l = 0; l < leaves.Length; l++)
            {
                var leaf = LiberSilvae.Leaf.All[l];
                int cost = Codex.LeafCost(l);
                leaves[l].Name.text = leaf.Name;
                leaves[l].Words.text = leaf.Words;
                for (int p = 0; p < leaves[l].Pips.Length; p++) leaves[l].Pips[p].sprite = Quill.Art(p < s.leaves[l] ? "pip_full" : "pip_empty");
                leaves[l].Buy.Set(cost < 0 ? "written" : cost + " earth", !growing && cost >= 0 && s.earth >= cost);
            }
            if (growing)
            {
                var b = new StringBuilder("An old growth wood has:  ");
                string apart = Sheet.Tall ? "\n" : ",  ";
                if (Sheet.Tall) b.Clear();
                var all = Wood.Marks();
                for (int m = 0; m < all.Length; m++)
                {
                    bool met = all[m].have >= all[m].want;
                    string line = all[m].want + " " + all[m].words + (met ? "" : " (" + all[m].have + " now)");
                    b.Append(met ? line : Red(line)).Append(m < all.Length - 1 ? apart : Sheet.Tall ? "" : ".");
                }
                marks.text = b.ToString();
                go.Set(sure ? "Truly? The wood will fall" : (Sheet.Tall ? "Let the storm come now,\nfor " : "Let the storm come now, for ") + Wood.BlackEarth + (Sheet.Tall ? " black earth" : " earth"), true);
            }
            else
            {
                marks.text = s.woods == 0 && !Sheet.Tall ? "" : (s.woods == 0 ? "" : Scribe.Count(s.woods, "wood") + " grown so far. The best left " + s.bestEarth + " black earth and had " + s.bestMarks
                    + " of the 5 marks.\n") + "Old growth needs all five in one wood: 8 kinds of tree, 5 ancient trees, 4 trees beneath the trees, fallen wood in 2 places, and 7 friends.";
                go.Set("Sow a new wood", true);
            }
            anew.Set(sureAnew ? "Truly? All is lost" : "Begin the book anew", true);
        }
    }
}
