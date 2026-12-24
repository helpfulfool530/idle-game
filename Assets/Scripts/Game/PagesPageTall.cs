using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What lasts, on an upright page: three shelves, one shown at a time, and the great button always at the foot.</summary>
    public sealed partial class PagesPage
    {
        static readonly string[] Shelves = { "The trees", "Lasting help", "Old growth" };
        static readonly Color Line = new Color(0.3f, 0.18f, 0.08f, 0.22f);
        const float KindH = 122;
        readonly PlateButton[] shelfTabs = new PlateButton[3];
        readonly GameObject[] shelves = new GameObject[3];
        Text marksTitle;

        void BindTall()
        {
            Quill.Write(Leaf, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, 26, 16, 300, 54, "The Book");
            earth = Quill.Write(Leaf, Quill.Roman, 36, Quill.Ink, TextAnchor.MiddleRight, 300, 12, 394, 42);
            note = Quill.Write(Leaf, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleRight, 300, 54, 394, 28);
            float top = 172, foot = Book.TabsY - 102, tall = foot - top;
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                shelfTabs[i] = Quill.Button(Leaf, 20 + i * 229, 94, 222, 64, 27, () => { Book.Shelf = n; sureAnew = sure = false; Refresh(); });
                shelves[i] = Quill.Box(Leaf, Shelves[i], 0, 0, Sheet.W, Sheet.H).gameObject;
            }

            const float HelpH = 112;
            var on = Quill.Scroll(shelves[0].transform, 20, top, 676, tall, kinds.Length * KindH);
            for (int i = 0; i < kinds.Length; i++)
            {
                int k = i;
                float y = i * KindH;
                var r = kinds[i] = new Row();
                r.Picture = Quill.Fill(on, Color.white, 0, y + 6, 104, 108);
                r.Picture.preserveAspect = true;
                r.Name = Quill.Write(on, Quill.Roman, 31, Quill.Ink, TextAnchor.MiddleLeft, 116, y + 4, 400, 38);
                r.Words = Quill.Write(on, Quill.Italic, 23, Quill.FadedInk, TextAnchor.UpperLeft, 116, y + 42, 410, 76);
                r.Buy = Quill.Button(on, 534, y + 26, 140, 70, 25, () => { if (Codex.WriteKind(k)) Wrote(); });
                Quill.Fill(on, Line, 0, y + KindH - 2, 672, 1.4f);
            }

            on = Quill.Scroll(shelves[1].transform, 20, top, 676, tall, leaves.Length * HelpH);
            for (int i = 0; i < leaves.Length; i++)
            {
                int l = i;
                float y = i * HelpH;
                var r = leaves[i] = new Row();
                r.Name = Quill.Write(on, Quill.Roman, 30, Quill.Ink, TextAnchor.MiddleLeft, 6, y + 6, 330, 38);
                r.Words = Quill.Write(on, Quill.Italic, 24, Quill.FadedInk, TextAnchor.UpperLeft, 6, y + 46, 512, 60);
                int times = LiberSilvae.Leaf.All[i].Prices.Length;
                r.Pips = new Image[times];
                for (int p = 0; p < times; p++) r.Pips[p] = Quill.Picture(on, "pip_empty", 518 - (times - p) * 30, y + 12, 28, 28);
                r.Buy = Quill.Button(on, 534, y + 20, 140, 70, 25, () => { if (Codex.WriteLeaf(l)) Wrote(); });
                Quill.Fill(on, Line, 0, y + HelpH - 2, 672, 1.4f);
            }

            var plate = Quill.Picture(shelves[2].transform, "plate", 20, top, 680, 420, 8).transform;
            marksTitle = Quill.Write(plate, Quill.Italic, 27, Quill.FadedInk, TextAnchor.MiddleLeft, 24, 16, 632, 44);
            marks = Quill.Write(plate, Quill.Roman, 30, Quill.Ink, TextAnchor.UpperLeft, 24, 72, 632, 330);
            marks.lineSpacing = 1.15f;
            anew = Quill.Button(shelves[2].transform, 190, foot - 72, 340, 64, 25, Anew);
            go = Quill.Button(Leaf, 20, Book.TabsY - 94, 680, 84, 30, Go);
        }

        void RefreshTall(bool growing)
        {
            for (int i = 0; i < 3; i++)
            {
                shelfTabs[i].Choose(Shelves[i], i == Book.Shelf);
                shelves[i].SetActive(i == Book.Shelf);
            }
            for (int k = 0; k < kinds.Length; k++)
            {
                float wide = Codex.S.kinds[k] || Kind.All[k].Arrives > 0 ? 550 : 410; // no price stands beside a kind that is known
                Quill.Place(kinds[k].Words.rectTransform, 116, k * KindH + 42, wide, 76);
            }
            marksTitle.text = growing ? "An old growth wood has:" : "What the woods have been";
        }
    }
}
