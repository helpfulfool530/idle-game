using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What the player has found out, one page for each answered riddle. Time waits while this page is open.</summary>
    public sealed class DiscoveriesPage : Page
    {
        /// <summary>The column of writing, and the picture inside its frame, in page units.</summary>
        const float X = 850, W = 634, ArtX = 114, ArtY = 76, ArtW = 612, ArtH = 668;

        /// <summary>The most riddles that one chapter has. The list shows those of one chapter at a time.</summary>
        const int Most = 7;
        readonly PlateButton[] list = new PlateButton[Most];
        readonly PlateButton[] chapters = new PlateButton[Chapter.Written];
        int chapter;
        int First => Discovery.First(chapter);
        int Count => Discovery.First(chapter + 1) - First;
        Text title, text, opens, met, caption;
        Image art;
        int open;
        bool cut;

        // On an upright page the list and the page that is read each have the page to themselves.
        GameObject listBox, readBox;
        RectTransform roll, line;
        /// <summary>The discovery that is being read, or -1 while the list is shown.</summary>
        public int Reading { get; private set; } = -1;

        public DiscoveriesPage(Book book) : base(book, "DiscoveriesPage", "book")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
        {
            art = Quill.Fill(Leaf, Color.white, ArtX, ArtY, ArtW, ArtH);
            Quill.Touch(Leaf, ArtX, ArtY, ArtW, ArtH, () => { cut = !cut; Refresh(); });
            caption = Quill.Write(Leaf, Quill.Italic, 22, Quill.Ink, TextAnchor.MiddleCenter, ArtX, 778, ArtW, 40);

            Quill.Write(Leaf, Quill.Uncial, 38, Quill.Rubric, TextAnchor.MiddleLeft, X, 42, 340, 50, "Discoveries");
            met = Quill.Write(Leaf, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleRight, X + 250, 46, W - 262, 44);
            for (int i = 0; i < chapters.Length; i++) chapters[i] = BindChapter(Leaf, i, X + i * (W + 4) / chapters.Length, 94, (W + 4) / chapters.Length - 4, 36, 16);
            for (int i = 0; i < list.Length; i++)
            {
                int n = i;
                list[i] = Quill.Button(Leaf, X + i % 2 * 320, 138 + i / 2 * 48, 314, 43, 20, () => Press(First + n));
            }
            const float top = 138 + 4 * 48 + 10;
            var plate = Quill.Picture(Leaf, "plate", X, top, W, 804 - top, 8).transform;
            title = Quill.Write(plate, Quill.Uncial, 31, Quill.Rubric, TextAnchor.MiddleLeft, 22, 14, W - 120, 48);
            Quill.Picture(plate, "margin_owl", W - 82, 8, 62, 62);
            text = Quill.Write(plate, Quill.Roman, 24, Quill.Ink, TextAnchor.UpperLeft, 22, 76, W - 44, 300);
            text.lineSpacing = 1.02f;
            text.resizeTextForBestFit = true; // the longest pages are written a little smaller
            text.resizeTextMinSize = 18;
            text.resizeTextMaxSize = 24;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            Quill.Place(text.rectTransform, 22, 70, W - 44, 804 - top - 92 - 78);
            Quill.Fill(plate, new Color(0.3f, 0.18f, 0.08f, 0.35f), 22, 804 - top - 92, W - 44, 1.5f);
            opens = Quill.Write(plate, Quill.Italic, 23, Quill.FadedInk, TextAnchor.MiddleLeft, 22, 804 - top - 86, W - 44, 76);
        }

        void BindTall()
        {
            float foot = Book.TabsY - 10;
            listBox = Quill.Box(Leaf, "List", 0, 0, Sheet.W, Sheet.H).gameObject;
            Quill.Write(listBox.transform, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, 26, 16, 400, 54, "Discoveries");
            met = Quill.Write(listBox.transform, Quill.Italic, 25, Quill.FadedInk, TextAnchor.MiddleLeft, 28, 70, 664, 34);
            for (int i = 0; i < chapters.Length; i++) chapters[i] = BindChapter(listBox.transform, i, 20 + i * 684f / chapters.Length, 112, 684f / chapters.Length - 4, 62, 21);
            var on = Quill.Scroll(listBox.transform, 20, 184, 676, foot - 184, list.Length * 92);
            for (int i = 0; i < list.Length; i++)
            {
                int n = i;
                list[i] = Quill.Button(on, 0, i * 92, 672, 84, 29, () => Press(First + n));
            }

            readBox = Quill.Box(Leaf, "Read", 0, 0, Sheet.W, Sheet.H).gameObject;
            roll = Quill.Scroll(readBox.transform, 20, 18, 676, foot - 18 - 86, 1000);
            art = Quill.Fill(roll, Color.white, 82, 4, 512, 512 * ArtH / ArtW, true);
            art.gameObject.AddComponent<Button>().onClick.AddListener(() => { cut = !cut; Refresh(); });
            caption = Quill.Write(roll, Quill.Italic, 23, Quill.FadedInk, TextAnchor.MiddleCenter, 0, 566, 676, 32);
            title = Quill.Write(roll, Quill.Uncial, 34, Quill.Rubric, TextAnchor.UpperLeft, 10, 612, 656, 44);
            text = Quill.Write(roll, Quill.Roman, 29, Quill.Ink, TextAnchor.UpperLeft, 10, 0, 652, 10);
            text.lineSpacing = 1;
            line = Quill.Fill(roll, new Color(0.3f, 0.18f, 0.08f, 0.35f), 10, 0, 652, 1.5f).rectTransform;
            opens = Quill.Write(roll, Quill.Italic, 27, Quill.FadedInk, TextAnchor.UpperLeft, 10, 0, 652, 10);
            var back = Quill.Button(readBox.transform, 20, foot - 78, 680, 72, 28, Shut);
            back.Label.text = "Back to the discoveries";
            Shut();
        }

        PlateButton BindChapter(Transform on, int i, float x, float y, float w, float h, int size) => Quill.Button(on, x, y, w, h, size, () =>
        {
            chapter = i;
            if (!Sheet.Tall && First < Codex.S.found) open = First;
            Refresh();
        });

        /// <summary>Goes back to the list, where there is one. It opens at the chapter that is being played.</summary>
        public void Shut()
        {
            Reading = -1;
            if (!listBox) return;
            if (Book.Codex != null) chapter = Discovery.ChapterOf(Codex.S.found);
            listBox.SetActive(true);
            readBox.SetActive(false);
        }

        /// <summary>Sets what is read down the page, each part below the one before.</summary>
        void Lay()
        {
            float y = 612;
            void Down(Text t, float x, float gap) { Quill.Place(t.rectTransform, x, y, 652, 10); float h = t.preferredHeight; Quill.Place(t.rectTransform, x, y, 652, h); y += h + gap; }
            Down(title, 10, 14);
            Down(text, 10, 22);
            Quill.Place(line, 10, y, 652, 1.5f);
            y += 18;
            Down(opens, 10, 24);
            Quill.Unroll(roll, y);
        }

        void Press(int discovery)
        {
            if (discovery >= Codex.S.found) { if (Codex.Riddle != null) Book.Turn(Book.Ribbon.Garden); return; }
            Read(discovery);
        }

        public void Read(int discovery)
        {
            open = Reading = discovery;
            chapter = Discovery.ChapterOf(discovery);
            cut = false;
            if (listBox)
            {
                listBox.SetActive(false);
                readBox.SetActive(true);
            }
            Refresh();
            if (listBox) Lay();
        }

        public override void Refresh()
        {
            int found = Codex.S.found;
            met.text = found + " of " + Discovery.All.Count + " riddles answered";
            int reached = Mathf.Max(Codex.Chapter, Discovery.ChapterOf(found));
            for (int i = 0; i < chapters.Length; i++)
            {
                chapters[i].Choose("", i == chapter);
                string named = Chapter.All[i].Name.Replace("The ", "");
                Quill.Snug(chapters[i].Label, i > reached ? "not yet" : Sheet.Tall ? named.Replace(" the ", "\nthe ").Replace("Thirsty ", "Thirsty\n").Replace("Dark ", "Dark\n").Replace("Poor ", "Poor\n").Replace("High ", "High\n") : named, chapters[i].Size);
                chapters[i].Button.interactable = i <= reached;
                chapters[i].Label.color = i <= reached ? Quill.Ink : Quill.FadedInk;
            }
            for (int i = 0; i < list.Length; i++)
            {
                int n = First + i;
                list[i].gameObject.SetActive(i < Count);
                if (i >= Count) continue;
                bool known = n < found, waits = n == found && Codex.Riddle != null;
                list[i].Choose(known ? Discovery.All[n].Title : waits ? Red("A riddle waits in the garden") : "not yet met", waits || known && n == open && !Sheet.Tall);
                list[i].Label.color = known ? Quill.Ink : Quill.FadedInk;
                list[i].Button.interactable = known || waits;
            }
            if (open >= found) open = 0;
            var d = Discovery.All[open];
            bool any = open < found;
            title.text = any ? d.Title : "";
            text.text = any ? d.Text : "Each riddle that the wood sets, and that thou hast answered in the trial garden, is written here with its whole story.";
            opens.text = any ? d.Opens : "";
            string own = "lesson_" + d.Art, show = cut || !any || !Quill.Has(own) ? "sky_lessons" : own;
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
