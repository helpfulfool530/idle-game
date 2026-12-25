using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What lasts, on an upright page: two shelves, one shown at a time, and the great button always at the foot.</summary>
    public sealed partial class PagesPage
    {
        static readonly string[] Shelves = { "Woods that stand", "Lasting help" };
        readonly PlateButton[] shelfTabs = new PlateButton[2];
        readonly GameObject[] shelves = new GameObject[2];
        RectTransform helpBox;

        void BindTall()
        {
            Quill.Write(Leaf, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, 26, 16, 300, 54, "The Book");
            earth = Quill.Write(Leaf, Quill.Roman, 36, Quill.Ink, TextAnchor.MiddleRight, 300, 12, 394, 42);
            note = Quill.Write(Leaf, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleRight, 300, 54, 394, 28);
            float top = 172, foot = Book.TabsY - 102, tall = foot - top;
            for (int i = 0; i < 2; i++)
            {
                int n = i;
                shelfTabs[i] = Quill.Button(Leaf, 20 + i * 343, 94, 337, 64, 27, () => { Book.Shelf = n; sureAnew = sure = false; Refresh(); });
                shelves[i] = Quill.Box(Leaf, Shelves[i], 0, 0, Sheet.W, Sheet.H).gameObject;
            }

            const float GroundH = 264, HelpH = 112;
            const float MapH = 384, From = MapH + 62;
            var on = Quill.Scroll(shelves[0].transform, 20, top, 676, tall, From + grounds.Length * (GroundH + 12) + 150);
            map.Bind(on, 0, 0, 672, MapH);
            heading = Quill.Write(on, Quill.Uncial, 27, Quill.Rubric, TextAnchor.MiddleLeft, 6, MapH + 10, 660, 44);
            for (int i = 0; i < grounds.Length; i++) grounds[i] = BindGround(on, i, 0, From + i * (GroundH + 12), 672, GroundH, 200, 40, 28, 25);
            float below = From + grounds.Length * (GroundH + 12);
            tally = Quill.Write(on, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleLeft, 6, below, 660, 62);
            sound = Quill.Button(on, 41, below + 70, 240, 64, 25, Book.Hush);
            anew = Quill.Button(on, 291, below + 70, 340, 64, 25, Anew);

            for (int i = 0; i < helpTabs.Length; i++)
            {
                int n = i;
                helpTabs[i] = Quill.Button(shelves[1].transform, 20 + i * 228, top, 224, 54, 22, () => { helps = n; Refresh(); });
            }
            var help = helpBox = Quill.Scroll(shelves[1].transform, 20, top + 64, 676, tall - 64, Shelved * HelpH);
            for (int i = 0; i < leaves.Length; i++)
            {
                int l = i;
                float y = i % Shelved * HelpH;
                var r = leaves[i] = new Row();
                on = Quill.Box(help, LiberSilvae.Leaf.All[i].Name, 0, 0, 676, Shelved * HelpH);
                r.All = on.gameObject;
                r.Name = Quill.Write(on, Quill.Roman, 30, Quill.Ink, TextAnchor.MiddleLeft, 6, y + 6, 330, 38);
                r.Words = Quill.Write(on, Quill.Italic, 24, Quill.FadedInk, TextAnchor.UpperLeft, 6, y + 46, 512, 60);
                int times = LiberSilvae.Leaf.All[i].Prices.Length;
                r.Pips = new Image[times];
                for (int p = 0; p < times; p++) r.Pips[p] = Quill.Picture(on, "pip_empty", 518 - (times - p) * 30, y + 12, 28, 28);
                r.Buy = Quill.Button(on, 534, y + 20, 140, 70, 25, () => { if (Codex.WriteLeaf(l)) Wrote(); });
                Quill.Fill(on, Line, 0, y + HelpH - 2, 672, 1.4f);
            }
            go = Quill.Button(Leaf, 20, Book.TabsY - 94, 680, 84, 30, Go);
        }

        void RefreshTall()
        {
            for (int i = 0; i < 2; i++)
            {
                shelfTabs[i].Choose(Shelves[i], i == Book.Shelf);
                shelves[i].SetActive(i == Book.Shelf);
            }
        }
    }
}
