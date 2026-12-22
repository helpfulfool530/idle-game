using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What the player has learned about photosynthesis. Time waits while this page is open.</summary>
    public sealed class LessonsPage : Page
    {
        readonly PlateButton[] list = new PlateButton[Lesson.All.Count];
        readonly Text title, text, inPlay;
        int open;
        bool cut;

        /// <summary>The picture on the left: this lesson's own, or a leaf cut through with its parts named.</summary>
        public string Art => cut || !Grove.S.lessons[open] ? "sky_lessons" : "lesson_" + Lesson.All[open].Id;
        public string Caption => cut || !Grove.S.lessons[open] ? "A leaf cut through, and seen from the side" : "Press the picture to see a leaf cut through";
        public void TurnPicture() { cut = !cut; }

        public LessonsPage(Book book) : base(book, "LessonsPage")
        {
            for (int i = 0; i < list.Length; i++)
            {
                int n = i;
                list[i] = Quill.Button(Leaf, X + (i % 2) * 320, 137 + i / 2 * 33, 314, 31, 18, () => Read(n));
            }
            var plate = Quill.Picture(Leaf, "plate", X, 406, W, 396, 8).transform;
            title = Quill.Write(plate, Quill.Uncial, 30, Quill.Rubric, TextAnchor.MiddleLeft, 20, 10, W - 120, 44);
            Quill.Picture(plate, "margin_owl", W - 76, 4, 58, 58);
            text = Quill.Write(plate, Quill.Roman, 23, Quill.Ink, TextAnchor.UpperLeft, 20, 60, W - 40, 236);
            text.lineSpacing = 1;
            Quill.Fill(plate, new Color(0.3f, 0.18f, 0.08f, 0.35f), 20, 306, W - 40, 1.5f);
            inPlay = Quill.Write(plate, Quill.Italic, 22, Quill.FadedInk, TextAnchor.MiddleLeft, 20, 312, W - 40, 74);
        }

        public void Read(int lesson)
        {
            open = lesson;
            cut = false;
            Book.HaveRead(lesson);
            Refresh();
        }

        public override void Opened()
        {
            if (Grove.S.lessons[open]) Book.HaveRead(open);
        }

        public override void Refresh()
        {
            int met = 0;
            foreach (bool m in Grove.S.lessons) if (m) met++;
            Book.Head("The Lessons", "How a leaf maketh sugar from light", met + " of " + list.Length, Grove.Growing ? "met. The year waiteth" : "met so far");
            for (int i = 0; i < list.Length; i++)
            {
                bool known = Grove.S.lessons[i];
                list[i].Choose(known ? Lesson.All[i].Title + (Book.Unread(i) ? "  " + Red("new") : "") : "not yet met", i == open && known);
                list[i].Label.color = known ? Quill.Ink : Quill.FadedInk;
                list[i].Button.interactable = known;
            }
            bool any = Grove.S.lessons[open];
            title.text = any ? Lesson.All[open].Title : "";
            text.text = any ? Lesson.All[open].Text : "Lessons are written here as thy tree meeteth each thing for the first time.";
            inPlay.text = any ? "In play: " + Lesson.All[open].InPlay : "";
        }
    }
}
