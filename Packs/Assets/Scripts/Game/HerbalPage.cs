using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>The book of every card found, with one true thing about each, and the creatures of the margins.</summary>
    public sealed class HerbalPage : Leaf
    {
        readonly CardView[] cards = new CardView[Card.All.Count];
        readonly Image[] creatures = new Image[BeastKind.All.Length];
        Text count, title, latin, does, gloss, table, found;
        Image art, badge;
        int card, beast = -1;

        // On an upright page the cards have the page to themselves, and one that is pressed opens over them.
        const float Large = 1.14f;
        GameObject shelf, sheet;
        RectTransform roll;

        public HerbalPage(Folio folio) : base(folio, "Herbal")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
        {
            Quill.Write(Root, Quill.Roman, 44, Quill.Rubric, TextAnchor.MiddleLeft, 48, 20, 400, 54, "The Herbal");
            count = Quill.Write(Root, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleRight, 460, 24, 460, 46);
            for (int i = 0; i < cards.Length; i++)
            {
                int k = i;
                cards[i] = CardView.Make(Root, 48 + i % 7 * 125, 82 + i / 7 * 172);
                cards[i].Pressed = c => { card = k; beast = -1; Folio.Lute.Pluck(k % 9 + 2); Refresh(); };
            }
            // What the four badges mean, in the free end of the last row.
            for (int r = 0; r < Card.RoleNames.Length; r++)
            {
                Quill.Picture(Root, "role_" + Card.RoleNames[r].ToLowerInvariant(), 572, 432 + r * 38, 34, 34);
                Quill.Write(Root, Quill.Roman, 21, Quill.Ink, TextAnchor.MiddleLeft, 616, 432 + r * 38, 310, 34, Quill.Tint(Card.RoleNames[r], (Role)r) + ": " + Card.RoleNotes[r]);
            }
            Quill.Write(Root, Quill.Uncial, 28, Quill.Rubric, TextAnchor.MiddleLeft, 48, 600, 600, 40, "Out of the Margins");
            for (int i = 0; i < creatures.Length; i++)
            {
                int k = i;
                Quill.Picture(Root, "plate", 48 + i % 5 * 174, 642 + i / 5 * 112, 168, 106, 6, true).gameObject.AddComponent<Button>().onClick.AddListener(() => { beast = k; Folio.Lute.Pluck(1); Refresh(); });
                creatures[i] = Quill.Picture(Root, (BeastKind.All[i].Boss ? "boss_" : "beast_") + BeastKind.All[i].Id, 60 + i % 5 * 174, 646 + i / 5 * 112, 144, 98);
            }

            const float X = 960, W = 592;
            Quill.Picture(Root, "leaf_page", X, 30, W, 740, 22);
            art = Quill.Fill(Root, Color.white, X + 176, 60, 240, 240);
            badge = Quill.Picture(Root, "role_attack", X + 40, 54, 64, 64);
            art.preserveAspect = true;
            title = Quill.Write(Root, Quill.Roman, 40, Quill.Rubric, TextAnchor.MiddleCenter, X + 40, 306, W - 80, 52);
            latin = Quill.Write(Root, Quill.Italic, 23, Quill.FadedInk, TextAnchor.MiddleCenter, X + 40, 352, W - 80, 32);
            does = Quill.Write(Root, Quill.Roman, 25, Quill.Ink, TextAnchor.UpperCenter, X + 46, 394, W - 92, 80);
            gloss = Quill.Write(Root, Quill.Roman, 24, Quill.Ink, TextAnchor.UpperLeft, X + 50, 502, W - 100, 130);
            gloss.lineSpacing = 1;
            table = Quill.Write(Root, Quill.Italic, 21, Quill.FadedInk, TextAnchor.UpperLeft, X + 50, 640, W - 100, 100);
            found = Quill.Write(Root, Quill.Italic, 21, Quill.FadedInk, TextAnchor.MiddleLeft, X, 790, 330, 60);
            Quill.Button(Root, X + 352, 788, 240, 64, 28, Close).Label.text = "Close the book";
        }

        void Close() { Folio.Lute.Pluck(4); Folio.BackFromHerbal(); }

        void BindTall()
        {
            float foot = Sheet.H - 14 - 80;
            shelf = Quill.Box(Root, "Shelf", 0, 0, Sheet.W, Sheet.H).gameObject;
            Quill.Write(shelf.transform, Quill.Uncial, 38, Quill.Rubric, TextAnchor.MiddleLeft, 24, 14, 300, 56, "The Herbal");
            count = Quill.Write(shelf.transform, Quill.Italic, 27, Quill.Ink, TextAnchor.MiddleRight, 330, 16, 370, 54);
            const float Across = 139, Down = 190;
            float w = CardView.W * Large, h = CardView.H * Large, roles = (cards.Length + 4) / 5 * Down + 10, margins = roles + Card.RoleNames.Length * 46 + 14;
            var on = Quill.Scroll(shelf.transform, 12, 78, 692, foot - 10 - 78, margins + 56 + 2 * 122);
            for (int i = 0; i < cards.Length; i++)
            {
                int k = i;
                cards[i] = CardView.Make(on, 0, 0);
                cards[i].Rt.anchoredPosition = new Vector2(i % 5 * Across + w / 2 + 2, -(i / 5 * Down + h / 2 + 4));
                cards[i].PassDrags = true;
                cards[i].Pressed = c => { card = k; beast = -1; Folio.Lute.Pluck(k % 9 + 2); OpenSheet(); };
            }
            for (int r = 0; r < Card.RoleNames.Length; r++)
            {
                Quill.Picture(on, "role_" + Card.RoleNames[r].ToLowerInvariant(), 8, roles + r * 46, 40, 40);
                Quill.Write(on, Quill.Roman, 26, Quill.Ink, TextAnchor.MiddleLeft, 60, roles + r * 46, 620, 40, Quill.Tint(Card.RoleNames[r], (Role)r) + ": " + Card.RoleNotes[r]);
            }
            Quill.Write(on, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, 8, margins, 600, 44, "Out of the Margins");
            for (int i = 0; i < creatures.Length; i++)
            {
                int k = i;
                float x = i % 5 * Across, y = margins + 54 + i / 5 * 122;
                Quill.Picture(on, "plate", x, y, 133, 116, 6, true).gameObject.AddComponent<Button>().onClick.AddListener(() => { beast = k; Folio.Lute.Pluck(1); OpenSheet(); });
                creatures[i] = Quill.Picture(on, (BeastKind.All[i].Boss ? "boss_" : "beast_") + BeastKind.All[i].Id, x + 8, y + 6, 117, 104);
            }
            Quill.Button(shelf.transform, 14, foot, 692, 80, 32, Close).Label.text = "Close the book";

            sheet = Quill.Box(Root, "Sheet", 0, 0, Sheet.W, Sheet.H).gameObject;
            Quill.Picture(sheet.transform, "leaf_page", 14, 14, 692, foot - 24, 22);
            roll = Quill.Scroll(sheet.transform, 44, 44, 624, foot - 24 - 60, 100);
            art = Quill.Fill(roll, Color.white, 152, 0, 320, 320);
            art.preserveAspect = true;
            badge = Quill.Picture(roll, "role_attack", 6, 4, 74, 74);
            title = Quill.Write(roll, Quill.Roman, 46, Quill.Rubric, TextAnchor.MiddleCenter, 0, 0, 624, 10);
            latin = Quill.Write(roll, Quill.Italic, 28, Quill.FadedInk, TextAnchor.MiddleCenter, 0, 0, 624, 10);
            does = Quill.Write(roll, Quill.Roman, 30, Quill.Ink, TextAnchor.UpperCenter, 0, 0, 624, 10);
            gloss = Quill.Write(roll, Quill.Roman, 28, Quill.Ink, TextAnchor.UpperLeft, 0, 0, 624, 10);
            gloss.lineSpacing = 1;
            table = Quill.Write(roll, Quill.Italic, 26, Quill.FadedInk, TextAnchor.UpperLeft, 0, 0, 624, 10);
            found = Quill.Write(roll, Quill.Italic, 26, Quill.FadedInk, TextAnchor.UpperLeft, 0, 0, 624, 10);
            Quill.Button(sheet.transform, 14, foot, 692, 80, 32, () => { Folio.Lute.Pluck(1); ShutSheet(); }).Label.text = "Back to the cards";
            sheet.SetActive(false);
        }

        void OpenSheet()
        {
            shelf.SetActive(false);
            sheet.SetActive(true);
            Refresh();
            float y = 334;
            foreach (var t in new[] { title, latin, does, gloss, table, found })
            {
                if (t.text == "") { t.enabled = false; continue; }
                t.enabled = true;
                float tall = Mathf.Max(30, t.preferredHeight);
                Quill.Place(t.rectTransform, 0, y, 624, tall);
                y += tall + (t == title ? 4 : t == latin ? 18 : 24);
            }
            Quill.Unroll(roll, y);
        }

        void ShutSheet() { sheet.SetActive(false); shelf.SetActive(true); Refresh(); }

        public void GoOnFrom(HerbalPage last)
        {
            card = last.card;
            beast = last.beast;
            if (!Root.gameObject.activeSelf) return;
            if (sheet && last.sheet && last.sheet.activeSelf) OpenSheet();
            else Refresh();
        }

        public override void Opened()
        {
            if (sheet) { sheet.SetActive(false); shelf.SetActive(true); }
            if (!Chronicle.S.seen[card]) for (int i = 0; i < cards.Length; i++) if (Chronicle.S.seen[i]) { card = i; break; }
            Refresh();
        }

        void Refresh()
        {
            int n = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                bool seen = Chronicle.S.seen[i];
                if (seen) n++;
                cards[i].Show(i, false, seen);
                cards[i].Rt.localScale = Vector3.one * (Sheet.Tall ? Large : beast < 0 && i == card ? 1.06f : 1);
            }
            count.text = n + " of " + cards.Length + " cards found";
            for (int i = 0; i < creatures.Length; i++) creatures[i].color = !Chronicle.S.met[i] ? Unknown : beast == i && !Sheet.Tall ? new Color(1, 0.95f, 0.75f) : Color.white;
            if (beast >= 0) { ShowBeast(BeastKind.All[beast]); return; }
            var c = Card.All[card];
            bool known = Chronicle.S.seen[card];
            art.sprite = Quill.Art(c.IsTree ? CardView.TreeArt(card, 3, 1) : CardView.Picture(card));
            art.color = known ? Color.white : Unknown;
            title.text = known ? c.Name : "Not yet found";
            latin.text = known ? c.Latin : "";
            badge.enabled = known;
            badge.sprite = Quill.Art(CardView.Badge(c));
            does.text = known ? Quill.Tint(Card.RoleNames[(int)c.Role], c.Role) + ". " + c.Does : "Look for it in the packet of " + Lower(Packet.All[c.Packet].Name) + ".";
            gloss.text = known ? c.Gloss : "";
            table.text = known && c.IsTree
                ? "Leaves " + Row(c.Leaves) + "\nLife " + Row(c.Health) + (c.Strike == Strike.None ? "" : "\n" + (c.Strike == Strike.Bitten ? "Hurts biters by " : "Strikes for ") + Row(c.Power))
                : "";
            found.text = known ? "From the packet of " + Lower(Packet.All[c.Packet].Name) : "";
        }

        static readonly Color Unknown = new Color(0.16f, 0.1f, 0.06f, 0.35f);
        static string Lower(string the) => "t" + the.Substring(1);
        static string Row(int[] v) => v[0] + ", then " + v[1] + ", " + v[2] + " and " + v[3];

        void ShowBeast(BeastKind b)
        {
            art.sprite = Quill.Art((b.Boss ? "boss_" : "beast_") + b.Id);
            badge.enabled = false;
            bool met = Chronicle.S.met[beast];
            art.color = met ? Color.white : Unknown;
            title.text = met ? b.Name : "Not yet met";
            latin.text = b.Boss ? "It comes at the end of " + Field.SeasonNames[b.From].ToLowerInvariant() : "From " + Field.SeasonNames[b.From].ToLowerInvariant() + (b.Until < 4 ? " until " + Field.SeasonNames[b.Until].ToLowerInvariant() : " to the end of the year");
            does.text = met ? b.Note : "";
            gloss.text = met && b.Armour > 0 ? "Every blow against it does " + b.Armour + " less, though never less than 1. Many small blows are wasted on it." : "";
            table.text = "";
            found.text = b.Boss ? Chronicle.S.beaten[beast] ? "You have driven it off" : "Not yet driven off" : "";
        }
    }
}
