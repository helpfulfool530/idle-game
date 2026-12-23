using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>Three cards or four, turned over one by one. Time waits until one is chosen.</summary>
    public sealed class Cards
    {
        const float CardW = 250, CardH = 430;

        sealed class Card
        {
            public RectTransform Rect;
            public GameObject Face, Back;
            public Image Picture;
            public Text Name, Words, Part;
            public float Turn; // below 0 it waits, from 0 to 1 it turns
            public bool Over;
        }

        readonly Book book;
        readonly GameObject box;
        readonly Text title, under;
        readonly Card[] cards = new Card[4];

        public bool Shown => box.activeSelf;

        public Cards(Book book)
        {
            this.book = book;
            var shade = Quill.Fill(book.Spread, new Color(0.07f, 0.04f, 0.02f, 0.66f), -2000, -2000, 5600, 4900, true);
            box = shade.gameObject;
            title = Quill.Edged(Quill.Write(shade.transform, Quill.Uncial, 42, Quill.Gold, TextAnchor.MiddleCenter, 2000 + 200, 2000 + 120, 1200, 60));
            under = Quill.Edged(Quill.Write(shade.transform, Quill.Italic, 26, Quill.Cream, TextAnchor.MiddleCenter, 2000 + 200, 2000 + 178, 1200, 40));
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                var c = cards[i] = new Card();
                c.Rect = Quill.Box(shade.transform, "Card", 0, 0, CardW, CardH);
                var back = Quill.Picture(c.Rect, "card_back", 0, 0, CardW, CardH);
                c.Back = back.gameObject;
                var face = Quill.Picture(c.Rect, "card", 0, 0, CardW, CardH, 14, true);
                c.Face = face.gameObject;
                c.Picture = Quill.Fill(face.transform, Color.white, 13, 13, CardW - 26, (CardW - 26) * 590 / 480f - 12);
                c.Part = Quill.Edged(Quill.Write(face.transform, Quill.Italic, 19, Quill.Cream, TextAnchor.MiddleLeft, 22, 246, 200, 28));
                c.Name = Quill.Write(face.transform, Quill.Uncial, 24, Quill.Rubric, TextAnchor.MiddleCenter, 10, 281, CardW - 20, 34);
                c.Words = Quill.Write(face.transform, Quill.Roman, 19, Quill.Ink, TextAnchor.UpperCenter, 18, 315, CardW - 36, 86);
                c.Words.lineSpacing = 0.96f;
                var b = face.gameObject.AddComponent<Button>();
                b.targetGraphic = face;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => Choose(n));
                face.gameObject.AddComponent<Hover>().Over = over => c.Over = over;
            }
            box.SetActive(false);
        }

        /// <summary>Opens when the wood has something to offer.</summary>
        public void Look()
        {
            var w = book.Codex.Wood;
            if (w == null || w.S.offer == 0) { if (Shown) box.SetActive(false); return; }
            if (Shown) return;
            box.SetActive(true);
            if (w.S.offer == 1)
            {
                var p = w.At(w.S.offerPlace, w.S.offerUnder);
                bool aged = p.Growths == Wood.AgeAt[p.age];
                title.text = aged ? "The " + p.Kind.Name + " Is Now " + Kind.Ages[p.age] : "The Ancient " + p.Kind.Name;
                under.text = aged ? "Choose what it becomes good at." : "Its long years have taught it one thing more.";
            }
            else
            {
                title.text = w.S.day == 0 ? "An Old Friend Returns" : "Spring Comes Again";
                string says = new[] { "", "The almanac tells of a dry year. ", "The almanac tells of a wet year. ", "The almanac tells of a mild winter. ", "The almanac tells of a late frost. " }[(int)w.Omen];
                under.text = says + "Choose who comes to live in the wood.";
            }
            int count = w.S.choices.Count;
            float gap = CardW + 34, from = 2000 + 800 - (count - 1) * gap / 2;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                c.Rect.gameObject.SetActive(i < count);
                if (i >= count) continue;
                c.Rect.anchoredPosition = new Vector2(from + i * gap, -(2000 + 450));
                c.Turn = -0.35f - i * 0.16f;
                c.Over = false;
                c.Face.SetActive(false);
                c.Back.SetActive(true);
                int choice = w.S.choices[i];
                string id = w.S.offer == 1 ? Boon.All[choice].Id : Friend.All[choice].Id;
                c.Picture.sprite = Quill.Has("card_" + id) ? Quill.Art("card_" + id) : null;
                c.Picture.color = c.Picture.sprite != null ? Color.white : new Color(0.16f, 0.20f, 0.36f); // plain blue until it is painted
                c.Part.text = w.S.offer == 1 ? Boon.All[choice].Part : "";
                c.Name.text = w.S.offer == 1 ? Boon.All[choice].Name : Friend.All[choice].Name;
                c.Words.text = w.S.offer == 1 ? Boon.All[choice].Words : Friend.All[choice].Words;
            }
        }

        void Choose(int n)
        {
            var w = book.Codex.Wood;
            if (w == null || cards[n].Turn < 1) return;
            bool boon = w.S.offer == 1;
            int place = w.S.offerPlace;
            bool beneath = w.S.offerUnder;
            if (!w.Choose(n)) return;
            box.SetActive(false);
            book.Game.Save();
            book.Took(boon, place, beneath);
        }

        public void Frame(float dt)
        {
            if (!Shown) return;
            foreach (var c in cards)
            {
                if (!c.Rect.gameObject.activeSelf) continue;
                c.Turn = Mathf.Min(1, c.Turn + dt * 2.6f);
                float t = Mathf.Clamp01(c.Turn);
                bool face = t > 0.5f;
                if (c.Face.activeSelf != face) { c.Face.SetActive(face); c.Back.SetActive(!face); }
                float turn = Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(t * Mathf.PI)));
                float rise = c.Turn >= 1 && c.Over ? 1.05f : 1, now = Mathf.Lerp(c.Rect.localScale.y, rise, Mathf.Min(1, dt * 12));
                c.Rect.localScale = new Vector3(turn * now, now, 1);
            }
        }
    }
}
