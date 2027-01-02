using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>
    /// The map of the valley with its nine woods. Woods that are grown stand on it with their own old trees. Here the next wood is chosen,
    /// and what has been brought along from the others can be seen.
    /// </summary>
    public sealed class ValleyPage : Leaf
    {
        const int Trees = 9;
        /// <summary>What stands for each wood until it has trees of its own: one of its great beasts.</summary>
        static readonly string[] Signs = { "greatsnail", "beaver", "cockatrice", "phoenix", "toadking", "griffin", "unicorn", "winterking", "sevenheads" };
        // Where its old trees stand around the middle of a wood, back to front.
        static readonly Vector2[] Places =
        {
            new Vector2(0, -26), new Vector2(-32, -20), new Vector2(32, -20), new Vector2(-54, -4), new Vector2(54, -4), new Vector2(-18, -4), new Vector2(18, -4), new Vector2(-36, 10), new Vector2(36, 10),
        };

        sealed class Mark { public RectTransform Rt; public Image Plate, Sign, Ring, Label; public Text Name; public readonly Image[] Old = new Image[Trees]; }

        readonly Mark[] marks = new Mark[Wood.All.Count];
        readonly Image[] kept = new Image[Wood.All.Count];
        readonly Button[] keptPress = new Button[Wood.All.Count];
        Text count, title, place, words, keptWords;
        Image gift;
        PlateButton go, back;
        int chosen, boon = -1;

        public ValleyPage(Folio folio) : base(folio, "Valley")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindMap(float x, float y, float w, float h, string art, float size)
        {
            var map = Quill.Fill(Root, Color.white, x, y, w, h);
            map.sprite = Quill.Art(art);
            for (int i = 0; i < marks.Length; i++)
            {
                int k = i;
                var wood = Wood.All[i];
                var at = new Vector2((float)(Sheet.Tall ? wood.TallX : wood.X) * w, (float)(Sheet.Tall ? wood.TallY : wood.Y) * h);
                var m = marks[i] = new Mark { Rt = Quill.Box(map.transform, wood.Id, at.x - 80, at.y - 60, 160, 120) };
                m.Rt.localScale = Vector3.one * size;
                m.Ring = Quill.Picture(m.Rt, "glow", 0, -20, 160, 160);
                for (int t = 0; t < Trees; t++)
                {
                    m.Old[t] = Quill.Picture(m.Rt, "shadow", 80 + Places[t].x - 31, 72 + Places[t].y - 48, 62, 62);
                }
                m.Plate = Quill.Picture(m.Rt, "knot", 42, 6, 76, 76);
                m.Sign = Quill.Picture(m.Plate.transform, "boss_" + Signs[i], 11, 9, 54, 54);
                m.Label = Quill.Picture(m.Rt, "plate", 8, 82, 144, 30, 6);
                m.Name = Quill.Write(m.Label.transform, Quill.Roman, 18, Quill.Ink, TextAnchor.MiddleCenter, 3, 0, 138, 28, wood.Name);
                m.Name.resizeTextForBestFit = true;
                m.Name.resizeTextMinSize = 12;
                m.Name.resizeTextMaxSize = 18;
                Quill.Fill(m.Rt, Color.clear, 0, 0, 160, 116, true).gameObject.AddComponent<Button>().onClick.AddListener(() => { chosen = k; boon = -1; Folio.Sounds.Play("touch"); Refresh(); });
            }
        }

        void BindWide()
        {
            Quill.Write(Root, Quill.Uncial, 38, Quill.Rubric, TextAnchor.MiddleLeft, 48, 16, 500, 50, "The Valley");
            count = Quill.Write(Root, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleRight, 560, 20, 636, 44);
            Quill.Picture(Root, "glade_frame", 30, 64, 1180, 632);
            BindMap(40, 74, 1160, 612, "valley", 1);

            const float X = 1222, W = 340;
            BindHearing(Root, X + W - 150, 16, 150, 40, 20);
            BindFeedback(Root, X + W - 308, 16, 150, 40, 20);
            Quill.Picture(Root, "plate", X, 64, W, 632, 6);
            title = Quill.Write(Root, Quill.Roman, 32, Quill.Rubric, TextAnchor.MiddleLeft, X + 16, 74, W - 32, 44);
            place = Quill.Write(Root, Quill.Italic, 20, Quill.FadedInk, TextAnchor.UpperLeft, X + 16, 118, W - 32, 50);
            words = Quill.Write(Root, Quill.Roman, 22, Quill.Ink, TextAnchor.UpperLeft, X + 16, 172, W - 32, 360);
            gift = Quill.Fill(Root, Color.white, X + W / 2 - 70, 544, 140, 140);

            keptWords = Quill.Write(Root, Quill.Roman, 22, Quill.Ink, TextAnchor.MiddleLeft, 52, 704, 1130, 60);
            for (int i = 0; i < kept.Length; i++) BindKept(i, 48 + i * 104, 768, 92);
            go = Quill.Button(Root, X, 716, W, 72, 29, Go);
            back = Quill.Button(Root, X, 800, W, 56, 24, Back);
            Fit();
        }

        void BindTall()
        {
            float foot = Sheet.H - 14 - 84, size = Mathf.Min(692, foot - 78 - 380);
            Quill.Write(Root, Quill.Uncial, 38, Quill.Rubric, TextAnchor.MiddleLeft, 24, 14, 300, 56, "The Valley");
            count = Quill.Write(Root, Quill.Italic, 27, Quill.Ink, TextAnchor.MiddleRight, 330, 16, 370, 54);
            Quill.Fill(Root, Quill.Ink, (Sheet.W - size) / 2 - 3, 75, size + 6, size + 6);
            BindMap((Sheet.W - size) / 2, 78, size, size, "valley_tall", 0.86f * size / 692 + 0.1f);
            BindHearing(Root, (Sheet.W - size) / 2 + 6, 84, 112, 46, 19);
            BindFeedback(Root, (Sheet.W + size) / 2 - 118, 84, 112, 46, 19);

            float y = 78 + size + 12, end = foot - 12 - 116;
            Quill.Picture(Root, "plate", 14, y, 692, end - y, 6);
            title = Quill.Write(Root, Quill.Roman, 34, Quill.Rubric, TextAnchor.MiddleLeft, 32, y + 8, 500, 44);
            place = Quill.Write(Root, Quill.Italic, 24, Quill.FadedInk, TextAnchor.UpperLeft, 32, y + 52, 510, 32);
            words = Quill.Write(Root, Quill.Roman, 30, Quill.Ink, TextAnchor.UpperLeft, 32, y + 88, 656, end - y - 96);
            gift = Quill.Fill(Root, Color.white, 590, y + 6, 104, 84);
            keptWords = Quill.Write(Root, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleLeft, 20, end + 4, 680, 44);
            for (int i = 0; i < kept.Length; i++) BindKept(i, 16 + i * 77, end + 48, 72);
            go = Quill.Button(Root, 14, foot, 440, 84, 32, Go);
            back = Quill.Button(Root, 464, foot, 242, 84, 28, Back);
            Fit();
        }

        void Fit()
        {
            gift.preserveAspect = true;
            foreach (var t in new[] { words, keptWords, place })
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 14;
                t.resizeTextMaxSize = t.fontSize;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        void BindKept(int i, float x, float y, float size)
        {
            var plate = Quill.Picture(Root, "knot", x, y, size, size, 0, true);
            kept[i] = Quill.Fill(plate.transform, Color.white, size * 0.18f, size * 0.15f, size * 0.64f, size * 0.64f);
            kept[i].preserveAspect = true;
            keptPress[i] = plate.gameObject.AddComponent<Button>();
            keptPress[i].onClick.AddListener(() => { var all = KeptBoons(); if (i < all.Count) boon = all[i]; Folio.Sounds.Play("touch"); Refresh(); });
        }

        List<int> KeptBoons() { var all = new List<int>(); for (int b = 0; b < Boon.All.Count; b++) if (Chronicle.S.kept[b]) all.Add(b); return all; }

        void Go()
        {
            if (!Chronicle.Go(chosen)) return;
            Folio.Sounds.Play("begin");
            Folio.Game.Save();
            Folio.ToRings();
        }

        void Back() { Folio.Sounds.Play("page"); if (Chronicle.S.wood < 0 && !Chronicle.S.mayKeep) Folio.ToHerbal(); else Folio.ToRings(); }

        public void GoOnFrom(ValleyPage last) { chosen = last.chosen; boon = last.boon; if (Root.gameObject.activeSelf) Refresh(); }

        public override void Opened()
        {
            chosen = Mathf.Max(0, Chronicle.S.wood);
            if (Chronicle.S.wood < 0) for (int w = 0; w < marks.Length; w++) if (Chronicle.MayGo(w) && !Chronicle.IsGrown(w)) { chosen = w; break; }
            boon = -1;
            Refresh();
        }

        Grown GrownOf(int wood) => Chronicle.S.grown.Find(g => g.wood == wood);

        void Refresh()
        {
            var s = Chronicle.S;
            ShowHearing();
            count.text = s.grown.Count + " of " + Wood.All.Count + " woods grown" + (s.years > 0 ? ", in " + Scribe.Count(s.years, "year") : "");
            for (int i = 0; i < marks.Length; i++)
            {
                var m = marks[i];
                var done = GrownOf(i);
                bool here = i == s.wood, may = Chronicle.MayGo(i) && done == null, shut = done == null && !here && !may;
                var old = here ? s.old : done?.trees;
                int n = old == null ? 0 : Mathf.Min(Trees, old.Count);
                for (int t = 0; t < Trees; t++)
                {
                    m.Old[t].enabled = t < n;
                    if (t < n) m.Old[t].sprite = Quill.Art(CardView.TreeArt(old[t].card, 3, 1));
                }
                m.Plate.gameObject.SetActive(n == 0);
                m.Plate.color = here ? new Color(1, 0.84f, 0.4f) : may ? Color.white : new Color(0.55f, 0.48f, 0.4f, 0.75f);
                m.Sign.color = shut ? new Color(0.62f, 0.54f, 0.45f, 0.9f) : Color.white;
                m.Label.color = i == chosen ? new Color(1, 0.86f, 0.5f) : shut ? new Color(0.86f, 0.8f, 0.68f, 1) : Color.white;
                m.Name.color = i == chosen ? Quill.Rubric : shut ? Quill.FadedInk : Quill.Ink;
            }
            var all = KeptBoons();
            for (int i = 0; i < kept.Length; i++)
            {
                bool on = i < all.Count;
                keptPress[i].gameObject.SetActive(on);
                if (on) kept[i].sprite = Quill.Art(RingsPage.IconOf(Boon.All[all[i]]));
            }
            keptWords.text = boon >= 0 ? Quill.Red(Boon.All[boon].Name) + ". " + Boon.All[boon].Does + " It is carved in every new trunk."
                : all.Count == 0 ? "For every wood that you finish, you keep one of its boons for all the woods after it. They will hang here." : "Kept from the woods you have finished. Press one to read it.";

            var wood = Wood.All[chosen];
            var grown = GrownOf(chosen);
            title.text = wood.Name;
            place.text = wood.Place;
            string tell = wood.Says + "\n\n";
            if (grown != null)
            {
                tell += Quill.Greened("An old growth forest, grown in " + Scribe.Count(grown.years, "year") + ".") + (grown.seed >= 0 ? " It gave you " + Quill.Red(Boon.All[grown.seed].Name) + "." : "") + "\n\n<i>";
                for (int i = 0; i < grown.trees.Count; i++) tell += (i > 0 ? ", " : "") + grown.trees[i].name;
                tell += "</i>";
            }
            else
            {
                tell += "<i>" + wood.Advice + "</i>\n\nIt asks for " + Quill.Red(wood.Old + " old trees") + " and one last year.";
                tell += Beasts(wood);
                if (wood.Finds != "") tell += " Its gift is a new card for the packets: " + Quill.Red(Card.All[Card.Find(wood.Finds)].Name) + ".";
                if (chosen != s.wood && !Chronicle.MayGo(chosen)) tell += "\n\n" + Quill.Faded(chosen == Wood.Heart ? "The way opens when all other woods are grown." : s.mayKeep ? "First choose what to take along." : s.wood >= 0 ? "Finish " + The(Chronicle.Wood.Name) + " first." : "The way there is not open yet.");
            }
            words.text = Sheet.Tall && Sheet.H < 1350 ? tell.Replace("\n\n", "\n") : tell;
            gift.enabled = wood.Finds != "";
            if (wood.Finds != "") gift.sprite = Quill.Art(CardView.Picture(Card.Find(wood.Finds)));
            bool goes = Chronicle.MayGo(chosen);
            go.Set(chosen == s.wood ? "You are here" : goes ? grown != null ? "Grow it once more" : "Go and grow this wood" : grown != null ? "It stands for ever" : "Not open yet", goes);
            back.Set(s.wood < 0 && !s.mayKeep ? "The Herbal" : "Back to the trunk", true);
        }

        /// <summary>The great beasts that come nowhere else.</summary>
        static string Beasts(Wood wood)
        {
            var own = BeastKind.Of(wood.Id);
            if (wood.Id == Wood.All[Wood.Heart].Id) return " Great beasts from two other woods come here, and at the end of winter " + Quill.Red(The(own[0].Name)) + ".";
            if (own.Count != 2) return "";
            return " In summer comes " + Quill.Red(The(own[0].Name)) + ", in winter " + Quill.Red(The(own[1].Name)) + ".";
        }

        public static string The(string name) => name.StartsWith("The ") ? "t" + name.Substring(1) : name;

        public override void Frame(float dt, float moved)
        {
            for (int i = 0; i < marks.Length; i++)
            {
                bool may = Chronicle.S.wood < 0 && Chronicle.MayGo(i) && !Chronicle.IsGrown(i);
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3 + i);
                marks[i].Ring.color = new Color(1, 0.85f, 0.35f, i == chosen ? 0.75f : may ? 0.2f + 0.35f * beat : 0);
            }
        }
    }
}
