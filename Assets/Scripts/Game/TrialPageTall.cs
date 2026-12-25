using UnityEngine;

namespace LiberSilvae
{
    /// <summary>The trial garden on an upright page: the beds above, and what can be tried below them, one above another.</summary>
    public sealed partial class TrialPage
    {
        const float OfferH = 112;

        void BindTall()
        {
            heading = Quill.Write(Leaf, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, 24, 12, 442, 50);
            heading.horizontalOverflow = HorizontalWrapMode.Overflow;
            days = Quill.Write(Leaf, Quill.Italic, 25, Quill.Ink, TextAnchor.MiddleRight, 470, 14, 166, 46);
            sky = Quill.Picture(Leaf, "weather_clear", 646, 12, 50, 50);
            ask = Quill.Write(Leaf, Quill.Roman, 28, Quill.Ink, TextAnchor.MiddleLeft, 26, 66, 668, 108);
            ask.lineSpacing = 0.95f;
            float below = 3 * (OfferH + 8), y = Book.TabsY - 10 - below, bed = Mathf.Min(560, y - 186 - 172);
            for (int i = 0; i < 2; i++) beds[i] = BindBed(24 + i * 342, 186, 330, bed, 25, 38);
            BindClues(374, 186, 322, bed + 160, 23);
            y = Mathf.Min(y, 186 + bed + 172);
            for (int i = 0; i < 3; i++)
            {
                var o = offers[i] = BindOffer(i, 20, y + i * (OfferH + 8), 680, OfferH);
                float tall = OfferH - 20, across = tall * 480 / 590;
                Quill.Place(o.Picture.rectTransform, 12, 10, across, tall);
                Quill.Place(o.Name.rectTransform, across + 30, 12, 360, 40);
                Quill.Place(o.Words.rectTransform, across + 30, 52, 556, 52);
                Quill.Place(o.Mark.rectTransform, 440, 12, 222, 40);
                o.Mark.color = Quill.Rubric;
                Object.Destroy(o.Mark.GetComponent<UnityEngine.UI.Outline>());
                o.Mark.alignment = TextAnchor.MiddleRight;
                o.Name.fontSize = 30; o.Words.fontSize = 24; o.Mark.fontSize = 25;
            }
            var plate = Quill.Picture(Leaf, "plate", 20, y, 680, below - 8, 8);
            verdictBox = plate.gameObject;
            verdict = Quill.Write(plate.transform, Quill.Roman, 28, Quill.Ink, TextAnchor.MiddleLeft, 22, 10, 636, below - 8 - 108);
            verdict.lineSpacing = 1;
            aside = Quill.Button(plate.transform, 20, below - 96, 290, 74, 25, Aside);
            on = Quill.Button(plate.transform, 322, below - 96, 338, 74, 28, On);
        }
    }
}
