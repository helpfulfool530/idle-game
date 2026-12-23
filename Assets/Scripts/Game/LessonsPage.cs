using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What the player has learned about photosynthesis and woods. Time waits while this page is open.</summary>
    public sealed class LessonsPage : Page
    {
        /// <summary>The column of writing, and the picture inside its frame, in page units.</summary>
        const float X = 850, W = 634, ArtX = 114, ArtY = 76, ArtW = 612, ArtH = 668;

        readonly PlateButton[] list = new PlateButton[Lesson.All.Count];
        readonly Text title, text, inPlay, met, caption;
        readonly Image art;
        int open;
        bool cut;

        public LessonsPage(Book book) : base(book, "LessonsPage", "book")
        {
            art = Quill.Fill(Leaf, Color.white, ArtX, ArtY, ArtW, ArtH);
            Quill.Touch(Leaf, ArtX, ArtY, ArtW, ArtH, () => { cut = !cut; Refresh(); });
            caption = Quill.Write(Leaf, Quill.Italic, 22, Quill.Ink, TextAnchor.MiddleCenter, ArtX, 778, ArtW, 40);

            Quill.Write(Leaf, Quill.Uncial, 38, Quill.Rubric, TextAnchor.MiddleLeft, X, 42, 340, 50, "The Lessons");
            met = Quill.Write(Leaf, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleRight, X + 250, 46, W - 262, 44);
            for (int i = 0; i < list.Length; i++)
            {
                int n = i;
                list[i] = Quill.Button(Leaf, X + (i % 2) * 320, 100 + i / 2 * 33, 314, 31, 18, () => Read(n));
            }
            var plate = Quill.Picture(Leaf, "plate", X, 408, W, 396, 8).transform;
            title = Quill.Write(plate, Quill.Uncial, 29, Quill.Rubric, TextAnchor.MiddleLeft, 20, 10, W - 110, 44);
            Quill.Picture(plate, "margin_owl", W - 76, 4, 58, 58);
            text = Quill.Write(plate, Quill.Roman, 22, Quill.Ink, TextAnchor.UpperLeft, 20, 60, W - 40, 240);
            text.lineSpacing = 1;
            Quill.Fill(plate, new Color(0.3f, 0.18f, 0.08f, 0.35f), 20, 310, W - 40, 1.5f);
            inPlay = Quill.Write(plate, Quill.Italic, 21, Quill.FadedInk, TextAnchor.MiddleLeft, 20, 316, W - 40, 72);
        }

        public void Read(int lesson)
        {
            open = lesson;
            cut = false;
            if (Codex.Read(lesson)) Book.Game.Save();
            Refresh();
        }

        public override void Refresh()
        {
            int known = 0;
            foreach (bool m in Codex.S.lessons) if (m) known++;
            met.text = known + " of " + list.Length + ". Each one read is worth " + Lesson.Reward + " black earth";
            for (int i = 0; i < list.Length; i++)
            {
                bool seen = Codex.S.lessons[i];
                list[i].Choose(seen ? Lesson.All[i].Title + (Codex.S.read[i] ? "" : "  " + Red("new")) : "not yet met", i == open && seen);
                list[i].Label.color = seen ? Quill.Ink : Quill.FadedInk;
                list[i].Button.interactable = seen;
            }
            bool any = Codex.S.lessons[open];
            title.text = any ? Lesson.All[open].Title : "";
            text.text = any ? Lesson.All[open].Text : "Lessons open here as your wood meets the things they tell of.";
            inPlay.text = any ? Lesson.All[open].InPlay : "";
            string own = "lesson_" + Lesson.All[open].Id, show = cut || !any || !Quill.Has(own) ? "sky_lessons" : own;
            if (!art.sprite || art.sprite.texture.name != show)
            {
                string before = art.sprite ? art.sprite.texture.name : null;
                art.sprite = Quill.Art(show);
                if (before != null) Quill.Forget(before);
            }
            caption.text = show == "sky_lessons" ? "A leaf cut through, and seen from the side" : "Press the picture to see a leaf cut through";
        }
    }
}
