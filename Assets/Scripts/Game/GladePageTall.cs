using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// The wood on an upright page. A finger moves the picture along, a row of small places shows the whole wood at once,
    /// and below it the chosen place fills the width of the page.
    /// </summary>
    public sealed partial class GladePage
    {
        const float Edge = 20, Room = 680, PictureY = 156, Rows = 258; // the rows are the places, the tabs and the words

        /// <summary>What is left below the rows for the parts of a tree or the kinds to sow.</summary>
        static float BelowH => Mathf.Max(Mathf.Clamp(240 + (Sheet.H - 1226) * 0.4f, 240, 330), Book.TabsY - PictureY - Rows - 700);
        static float PictureH => Book.TabsY - PictureY - Rows - BelowH;

        /// <summary>One place in the row: what stands there, and what it lacks.</summary>
        sealed class Chip
        {
            public PlateButton Button;
            public Image Tree, Need, NeedLook, Ready;
            public GameObject Count;
            public Text Rings;
        }

        readonly Chip[] chips = new Chip[Wood.Places];
        PlateButton dayTab, sow;
        GameObject dayBox;
        Text kindWords;
        /// <summary>Whether the account of the day is shown rather than the parts of the tree.</summary>
        bool reading;
        float tabsY;

        void BindTall()
        {
            var box = Quill.Picture(Leaf, "initial_blue", 22, 20, 62, 62);
            initial = Quill.Write(box.transform, Quill.Uncial, 44, Quill.Gold, TextAnchor.MiddleCenter, 0, -1, 62, 62);
            year = Quill.Write(Leaf, Quill.Uncial, 33, Quill.Rubric, TextAnchor.MiddleLeft, 96, 14, 370, 40);
            season = Quill.Write(Leaf, Quill.Italic, 25, Quill.Ink, TextAnchor.MiddleLeft, 98, 52, 380, 32);
            Quill.Picture(Leaf, "mote", 484, 22, 52, 52);
            sugar = Quill.Write(Leaf, Quill.Roman, 50, Quill.Ink, TextAnchor.MiddleLeft, 544, 10, 160, 52);
            net = Quill.Write(Leaf, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleLeft, 546, 56, 166, 28);

            for (int i = 0; i < days.Length; i++) days[i] = Quill.Picture(Leaf, "weather_clear", i == 0 ? 20 : 30 + i * 42, i == 0 ? 92 : 97, i == 0 ? 50 : 40, i == 0 ? 50 : 40);
            BindFrosts();
            omen = Quill.Write(Leaf, Quill.Italic, 24, Quill.Rubric, TextAnchor.MiddleLeft, 248, 92, 150, 50);
            goal = Quill.Write(Leaf, Quill.Italic, 22, Quill.FadedInk, TextAnchor.MiddleCenter, 376, 90, 136, 56);
            goal.lineSpacing = 0.8f;
            for (int i = 0; i < 3; i++)
            {
                int p = i;
                // One button for both paces: fingers need the room.
                pace[i] = Quill.Button(Leaf, 516 + i * 62, 90, 58, 56, i == 2 ? 36 : 25, () => { if (p == 2) Hurry(); else Go(p == 0 ? 0 : Book.Game.Pace == 1 && !Book.Game.Skips ? 2 : 1); });
            }

            float y = PictureY + PictureH + 10;
            for (int i = 0; i < chips.Length; i++) chips[i] = BindChip(i, Edge + i * (Room + 4) / chips.Length, y);
            y += 110;
            tabsY = y;
            void Tab(bool under, bool read) { reading = read; crafting = false; Book.Choose(Book.Chosen, under); }
            treeTab = Quill.Button(Leaf, Edge, y, 500, 60, 24, () => Tab(false, false));
            underTab = Quill.Button(Leaf, Edge + 244, y, 256, 60, 24, () => Tab(true, false));
            dayTab = Quill.Button(Leaf, Edge + 504, y, 176, 60, 24, () => Tab(Book.ChosenUnder, true));
            y += 64;
            words = Quill.Write(Leaf, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleLeft, Edge + 6, y, 446, 60);
            title = Quill.Write(Leaf, Quill.Uncial, 24, Quill.Rubric, TextAnchor.MiddleLeft, 0, 0, 10, 10);
            title.enabled = false; // the tab says it already
            fell = Quill.Button(Leaf, Edge + 460, y + 2, 220, 56, 24, Fell);
            y += 64;

            partRow = Quill.Box(Leaf, "Parts", Edge, y, Room, BelowH).gameObject;
            for (int i = 0; i < 4; i++) parts[i] = BindPartTall(partRow.transform, i, (Room - 8) / 2, (BelowH - 8) / 2);
            kindRow = Quill.Box(Leaf, "Kinds", Edge, y, Room, BelowH).gameObject;
            for (int i = 0; i < kinds.Length; i++) kinds[i] = BindKindTall(kindRow.transform, i);
            kindWords = Quill.Write(kindRow.transform, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleLeft, 6, BelowH - 88, 446, 88);
            sow = Quill.Button(kindRow.transform, 460, BelowH - 84, 220, 80, 27, () => { if (picked >= 0) Sow(picked); });
            BindCraftsTall(y);
            clear = Quill.Button(Leaf, 130, y + BelowH / 2 - 46, 460, 92, 32, Clear);

            dayBox = Quill.Picture(Leaf, "plate", Edge, y, Room, BelowH, 8).gameObject;
            var on = dayBox.transform;
            account = Quill.Write(on, Quill.Roman, 25, Quill.Ink, TextAnchor.UpperLeft, 16, 12, Room - 32, 120);
            account.lineSpacing = 1;
            boons = Quill.Write(on, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleLeft, 16, 126, Room - 32, BelowH - 126 - 52);
            Fit(boons, 16);
            soil = Quill.Write(on, Quill.Roman, 24, Quill.Ink, TextAnchor.MiddleLeft, 16, BelowH - 46, 330, 34);
            water = new Gauge(on, new Color32(0x4F, 0x86, 0xC8, 255), 356, BelowH - 42, 306, 26);
            covered = Quill.Edged(Quill.Write(on, Quill.Italic, 20, Quill.Cream, TextAnchor.MiddleCenter, 356, BelowH - 43, 306, 26), 0.7f);
            Quill.Touch(Leaf, 380, 88, 130, 60, Book.ShowGoal);
            BindGoal(24);
            BindNights(24);
            BindNotice(25);
        }

        Chip BindChip(int i, float x, float y)
        {
            var c = new Chip { Button = Quill.Button(Leaf, x, y, 94, 104, 22, () => Book.Choose(i, false)) };
            c.Tree = Quill.Fill(c.Button.transform, Color.white, 7, 6, 80, 92);
            c.Tree.preserveAspect = true;
            c.Need = Quill.Picture(c.Button.transform, "badge", 52, 62, 40, 40);
            c.NeedLook = Quill.Picture(c.Need.transform, "drop", 8, 8, 24, 24);
            c.NeedLook.preserveAspect = true;
            c.Count = Quill.Fill(c.Button.transform, new Color32(0xF3, 0xE6, 0xC4, 230), 5, 5, 38, 25).gameObject;
            c.Rings = Quill.Write(c.Count.transform, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleCenter, 0, 0, 38, 24);
            c.Ready = Quill.Picture(c.Button.transform, "pip_full", 4, 4, 30, 30);
            return c;
        }

        PartCard BindPartTall(Transform row, int i, float w, float h)
        {
            var plate = Quill.Picture(row, "plate", i % 2 * (w + 8), i / 2 * (h + 8), w, h, 8);
            var c = new PartCard { Box = plate.gameObject };
            var t = plate.transform;
            float mid = h / 2;
            c.Look = Quill.Picture(t, PartArt[i], 8, mid - 32, 64, 64);
            c.Name = Quill.Write(t, Quill.Uncial, 26, Quill.Ink, TextAnchor.MiddleLeft, 80, mid - 54, 150, 36, PartNames[i]);
            c.Have = Quill.Write(t, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleLeft, 82, mid - 20, 146, 30);
            c.Short = Quill.Write(t, Quill.Italic, 22, Quill.Rubric, TextAnchor.UpperLeft, 82, mid + 10, 148, 46);
            c.Short.lineSpacing = 0.8f;
            c.Riddle = Quill.Write(t, Quill.Italic, 25, Quill.FadedInk, TextAnchor.MiddleCenter, 30, 6, w - 60, h - 12, Hidden);
            Quill.Touch(t, 0, 0, w, h, () => { if (c.Grow.gameObject.activeSelf && c.Grow.Button.interactable) Grow(i); });
            c.Grow = Quill.Button(t, w - 108, 6, 102, h - 12, 27, () => Grow(i));
            c.Cut = Quill.Button(t, 80, h - 48, 142, 42, 23, () => Cut(i));
            return c;
        }

        /// <summary>Once a part can be cut back, its button takes the foot of the card, and the words move up.</summary>
        void PartTall(PartCard c, int i, bool cuts)
        {
            float h = (BelowH - 8) / 2, mid = h / 2, up = cuts ? Mathf.Min(0, 60 - mid) : 0;
            Quill.Place(c.Name.rectTransform, 80, mid - 54 + up, 150, 36);
            Quill.Place(c.Have.rectTransform, 82, mid - 20 + up, 146, 30);
            c.Short.enabled = !cuts || h > 150;
            Quill.Place(c.Short.rectTransform, 82, mid + 10 + up, 148, 46);
            bool lacks = c.Short.text != "";
            c.Have.color = cuts && lacks ? Quill.Rubric : Quill.Ink; // where there is no room for the words, their colour says it
        }

        KindCard BindKindTall(Transform row, int k)
        {
            var c = new KindCard { Sow = Quill.Button(row, 0, 0, 131, 76, 22, () => { picked = k; Refresh(); }) };
            c.Box = c.Sow.gameObject;
            c.Picture = Quill.Fill(c.Box.transform, Color.white, 4, 5, 60, 66);
            c.Picture.preserveAspect = true;
            c.Name = Quill.Write(c.Box.transform, Quill.Roman, 22, Quill.Ink, TextAnchor.MiddleLeft, 65, 8, 66, 30);
            c.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
            c.Cost = Quill.Write(c.Box.transform, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleLeft, 65, 38, 66, 28);
            return c;
        }

        void NoticeTall(float below)
        {
            float tall = Mathf.Max(56, noticeWords.preferredHeight + 28);
            Quill.Place((RectTransform)notice.transform, 34, below, 652, tall);
            PlaceTools(below + tall + 8);
            Quill.Place(noticeWords.rectTransform, 18, 0, 616, tall - 1);
            ShowNights(Wood, below + tall + 6);
        }

        void StripTall(Plant p, bool cleared)
        {
            bool read = reading && p.Here;
            dayTab.Choose("Its day", read);
            bool works = crafting && !read && p.Here && Crafty(Wood);
            craftTab.Choose("Crafts", works);
            if (read || works) { treeTab.Choose(treeTab.Label.text, false); underTab.Choose(underTab.Label.text, false); }
            // The tabs share the row: the two plants take what the crafts and the day leave.
            float crafty = p.Here && Crafty(Wood) ? 128 : 0, day = crafty > 0 ? 128 : 176, left = Room - day - 4 - (crafty > 0 ? crafty + 4 : 0);
            bool two = Wood.Can(Power.Beneath) && Wood.S.places[Book.Chosen].tree.Here;
            float each = two ? (left - 4) / 2 : left;
            Quill.Place((RectTransform)treeTab.transform, Edge, tabsY, each, 60);
            Quill.Place((RectTransform)underTab.transform, Edge + each + 4, tabsY, each, 60);
            if (two && Wood.S.places[Book.Chosen].under.Here) underTab.Label.text = Wood.S.places[Book.Chosen].under.Kind.Name + " below";
            else if (two) underTab.Label.text = "Beneath";
            Quill.Place((RectTransform)craftTab.transform, Edge + left + 4, tabsY, crafty, 60);
            Quill.Place((RectTransform)dayTab.transform, Edge + Room - day, tabsY, day, 60);
            dayTab.gameObject.SetActive(p.Here);
            dayBox.SetActive(read);
            bool axe = fell.gameObject.activeSelf;
            words.rectTransform.sizeDelta = new Vector2(axe ? 446 : 668, 60);
            words.rectTransform.anchoredPosition = new Vector2(Edge + 6 + words.rectTransform.sizeDelta.x / 2, words.rectTransform.anchoredPosition.y);
            for (int i = 0; i < chips.Length; i++)
            {
                var c = chips[i];
                var place = Wood.S.places[i];
                bool here = place.tree.Here;
                c.Button.Choose(here ? "" : !place.open ? "Wild" : "Sow", i == Book.Chosen);
                c.Button.Label.color = place.open ? Quill.Ink : Quill.FadedInk;
                c.Tree.enabled = here;
                if (here) c.Tree.sprite = Quill.Art(TreeView.Portrait(place.tree.kind, place.tree.age));
                bool counts = here && !place.tree.old && Codex.Goal != null && Wood.Can(Power.Rings);
                c.Ready.enabled = counts && Codex.Goal.Ready(place);
                c.Count.SetActive(counts && !c.Ready.enabled);
                if (counts) c.Rings.text = place.tree.Rings + "/" + Codex.Goal.Need;
                Glade.ShowNeed(Wood, c.Need, c.NeedLook, i, false);
                if (!c.Need.gameObject.activeSelf) Glade.ShowNeed(Wood, c.Need, c.NeedLook, i, true);
            }
        }

        /// <summary>A touch on a kind tells of it. The great button sows it.</summary>
        void SowingTall(Wood w, bool under)
        {
            int n = 0, first = -1;
            for (int k = 0; k < kinds.Length; k++)
            {
                bool fits = Codex.Knows(k) && (under || !Kind.All[k].UnderOnly);
                kinds[k].Box.SetActive(fits);
                if (!fits) continue;
                n++;
                if (first < 0 || !w.CanSow(first, Book.Chosen, under) && w.CanSow(k, Book.Chosen, under)) first = k;
            }
            if (picked < 0 || !kinds[picked].Box.activeSelf) picked = first;
            int per = n > 10 ? 6 : 5, rows = (n + per - 1) / per; // the more kinds, the closer they stand
            float step = (Room + 6.25f) / per, wide = step - 6.25f, look = n > 10 ? 44 : 58;
            float tall = rows > 1 ? (BelowH - 88 - 6 * rows) / rows : Mathf.Min(BelowH - 94, 112), y = rows > 1 ? 0 : (BelowH - 94 - tall) / 2;
            float left = n < per ? (Room - n * step) / 2 : 0;
            for (int k = 0, i = 0; k < kinds.Length; k++)
            {
                if (!kinds[k].Box.activeSelf) continue;
                var c = kinds[k];
                Quill.Place((RectTransform)c.Box.transform, left + i % per * step, y + i / per * (tall + 6), wide, tall);
                Quill.Place(c.Picture.rectTransform, 2, 5, look, tall - 10);
                Quill.Place(c.Name.rectTransform, look + 3, tall / 2 - 30, wide - look - 5, 30);
                Quill.Place(c.Cost.rectTransform, look + 3, tall / 2, wide - look - 5, 28);
                i++;
                int cost = w.SowCost(k);
                c.Picture.sprite = Quill.Art(TreeView.Portrait(k, Kind.Mature));
                Quill.Snug(c.Name, Kind.All[k].Name, 22);
                c.Cost.text = cost == 0 ? "free" : cost.ToString();
                c.Cost.color = w.CanSow(k, Book.Chosen, under) ? Quill.Ink : Quill.Rubric;
                c.Sow.Choose("", k == picked);
            }
            words.text = SowingWords(n, under);
            sow.gameObject.SetActive(picked >= 0);
            kindWords.text = picked >= 0 ? Kind.All[picked].Words : "";
            if (picked < 0) return;
            int price = w.SowCost(picked);
            sow.Set("Sow " + Kind.All[picked].Name.ToLowerInvariant() + (price == 0 ? "" : "\nfor " + price), w.CanSow(picked, Book.Chosen, under));
        }
    }
}
