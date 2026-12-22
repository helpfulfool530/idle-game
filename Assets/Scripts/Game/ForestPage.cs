using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The forest that is left standing: the best tree of each kind, and how near it is to old growth.</summary>
    public sealed class ForestPage : Page
    {
        readonly Text growth, chronicle;
        readonly Gauge bar;
        readonly Text[] names = new Text[5], ages = new Text[5], years = new Text[5];
        readonly PlateButton anew;
        bool sure;

        public ForestPage(Book book) : base(book, "ForestPage")
        {
            var plate = Quill.Picture(Leaf, "plate", X, 150, W, 108, 8).transform;
            growth = Quill.Write(plate, Quill.Roman, 26, Quill.Ink, TextAnchor.MiddleLeft, 18, 6, W - 36, 42);
            bar = new Gauge(plate, new Color32(0x3F, 0x7A, 0x40, 255), 18, 58, W - 36, 32);

            Quill.Write(Leaf, Quill.Uncial, 27, Quill.Rubric, TextAnchor.MiddleLeft, X, 276, W, 36, "The Census of Trees");
            for (int i = 0; i < 5; i++)
            {
                float y = 318 + i * 45;
                names[i] = Quill.Write(Leaf, Quill.Roman, 25, Quill.Ink, TextAnchor.MiddleLeft, X + 10, y, 180, 40);
                ages[i] = Quill.Write(Leaf, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleLeft, X + 170, y, 260, 40);
                years[i] = Quill.Write(Leaf, Quill.Roman, 24, Quill.Ink, TextAnchor.MiddleRight, X + 400, y, W - 410, 40);
                Quill.Fill(Leaf, new Color(0.3f, 0.18f, 0.08f, 0.25f), X, y + 42, W, 1.2f);
            }
            chronicle = Quill.Write(Leaf, Quill.Italic, 24, Quill.Ink, TextAnchor.UpperLeft, X, 566, W, 170);
            Quill.Picture(Leaf, "margin_fox", X + W - 232, 712, 100, 100);
            Quill.Picture(Leaf, "margin_deer", X + W - 112, 712, 100, 100);
            anew = Quill.Button(Leaf, X, 752, 330, 50, 22, () =>
            {
                if (!sure) { sure = true; Refresh(); return; }
                Book.Game.BeginAnew();
                Book.Turn(Book.Ribbon.Tree);
            });
        }

        public override void Opened() => sure = false;

        public override void Refresh()
        {
            var s = Grove.S;
            Book.Head("The Forest", Grove.OldGrowth >= 1 ? "Silva, an old growth forest" : "Silva, a growing wood", "", "");
            growth.text = "Old growth:  " + Math.Floor(Grove.OldGrowth * 100 + 1e-9) + " parts in the hundred";
            bar.Show(Grove.OldGrowth);
            for (int i = 0; i < 5; i++)
            {
                var k = s.kinds[i];
                bool seen = k.known || Grove.CanLearn(i);
                names[i].text = seen ? Species.All[i].Name : "Unwritten";
                names[i].color = k.known ? Quill.Ink : Quill.FadedInk;
                ages[i].text = k.years > 0 ? TreeYear.StageNames[k.bestStage] + ", size " + Math.Floor(k.bestSize) : k.known ? "not yet sown" : "";
                years[i].text = k.years == 0 ? "" : Scribe.Count(k.years, "year");
            }
            chronicle.text =
                "The best tree of each kind standeth here for ever. When all five are Ancient, this is an old growth forest.\n"
                + $"Its shelter helpeth new trees grow {Math.Round((Grove.Shelter - 1) * 100)}% faster.\n"
                + $"Tended for {Scribe.Duration(s.played)} over {Scribe.Count(s.years, "year")}, with {Seeds(s.seedsEver)} gathered.";
            anew.Set(sure ? "Truly? Press again to lose all" : "Begin the book anew", true);
        }
    }
}
