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
        Text title, text, inPlay, met, caption;
        Image art;
        int open;
        bool cut;

        // On an upright page the list and the lesson each have the page to themselves.
        GameObject listBox, lessonBox;
        RectTransform roll, line;
        /// <summary>The lesson that is being read, or -1 while the list is shown.</summary>
        public int Reading { get; private set; } = -1;

        public LessonsPage(Book book) : base(book, "LessonsPage", "book")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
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

        void BindTall()
        {
            float foot = Book.TabsY - 10;
            listBox = Quill.Box(Leaf, "List", 0, 0, Sheet.W, Sheet.H).gameObject;
            Quill.Write(listBox.transform, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, 26, 16, 400, 54, "The Lessons");
            met = Quill.Write(listBox.transform, Quill.Italic, 25, Quill.FadedInk, TextAnchor.MiddleLeft, 28, 70, 664, 34);
            var on = Quill.Scroll(listBox.transform, 20, 116, 676, foot - 116, list.Length * 72);
            for (int i = 0; i < list.Length; i++)
            {
                int n = i;
                list[i] = Quill.Button(on, 0, i * 72, 672, 66, 28, () => Read(n));
            }

            lessonBox = Quill.Box(Leaf, "Lesson", 0, 0, Sheet.W, Sheet.H).gameObject;
            roll = Quill.Scroll(lessonBox.transform, 20, 18, 676, foot - 18 - 86, 1000);
            art = Quill.Fill(roll, Color.white, 82, 4, 512, 512 * ArtH / ArtW, true);
            art.gameObject.AddComponent<Button>().onClick.AddListener(() => { cut = !cut; Refresh(); });
            caption = Quill.Write(roll, Quill.Italic, 23, Quill.FadedInk, TextAnchor.MiddleCenter, 0, 566, 676, 32);
            title = Quill.Write(roll, Quill.Uncial, 34, Quill.Rubric, TextAnchor.UpperLeft, 10, 612, 656, 44);
            text = Quill.Write(roll, Quill.Roman, 29, Quill.Ink, TextAnchor.UpperLeft, 10, 0, 652, 10);
            text.lineSpacing = 1;
            line = Quill.Fill(roll, new Color(0.3f, 0.18f, 0.08f, 0.35f), 10, 0, 652, 1.5f).rectTransform;
            inPlay = Quill.Write(roll, Quill.Italic, 27, Quill.FadedInk, TextAnchor.UpperLeft, 10, 0, 652, 10);
            var back = Quill.Button(lessonBox.transform, 20, foot - 78, 680, 72, 28, Shut);
            back.Label.text = "Back to the lessons";
            Shut();
        }

        /// <summary>Goes back to the list, where there is one.</summary>
        public void Shut()
        {
            Reading = -1;
            if (!listBox) return;
            listBox.SetActive(true);
            lessonBox.SetActive(false);
        }

        /// <summary>Sets the lesson down the page, each part below the one before.</summary>
        void Lay()
        {
            float y = 612;
            void Down(Text t, float x, float gap) { Quill.Place(t.rectTransform, x, y, 652, 10); float h = t.preferredHeight; Quill.Place(t.rectTransform, x, y, 652, h); y += h + gap; }
            Down(title, 10, 14);
            Down(text, 10, 22);
            Quill.Place(line, 10, y, 652, 1.5f);
            y += 18;
            Down(inPlay, 10, 24);
            Quill.Unroll(roll, y);
        }

        public void Read(int lesson)
        {
            open = Reading = lesson;
            cut = false;
            if (listBox)
            {
                listBox.SetActive(false);
                lessonBox.SetActive(true);
            }
            if (Codex.Read(lesson)) Book.Game.Save();
            Refresh();
            if (listBox) Lay();
        }

        public override void Refresh()
        {
            int known = 0;
            foreach (bool m in Codex.S.lessons) if (m) known++;
            met.text = known + " of " + list.Length + ". Each one read is worth " + Lesson.Reward + " black earth";
            for (int i = 0; i < list.Length; i++)
            {
                bool seen = Codex.S.lessons[i];
                list[i].Choose(seen ? Lesson.All[i].Title + (Codex.S.read[i] ? "" : "  " + Red("new")) : "not yet met", i == open && seen && !Sheet.Tall);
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
