using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What lasts from wood to wood: the grounds to be won on the left page, and lasting help on the right.</summary>
    public sealed partial class PagesPage : Page
    {
        static readonly string[] GroundArt = { "wood_field", "wood_bank", "wood_corner" };
        static readonly Color Line = new Color(0.3f, 0.18f, 0.08f, 0.22f), Unseen = new Color(0.35f, 0.28f, 0.2f, 0.45f);

        /// <summary>A piece of ground: what must grow there, and whether it stands.</summary>
        sealed class Ground
        {
            public Image Picture;
            public Text Name, Words, State;
            public Image[] Pips;
        }

        sealed class Row
        {
            public Text Name, Words;
            public PlateButton Buy;
            public Image[] Pips;
        }

        readonly Ground[] grounds = new Ground[Goal.All.Count];
        readonly Row[] leaves = new Row[LiberSilvae.Leaf.All.Count];
        Text earth, note, tally;
        PlateButton go, anew, sound;
        bool sure, sureAnew;

        public PagesPage(Book book) : base(book, "PagesPage", "book_plain")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
        {
            Quill.Write(Leaf, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 108, 50, 600, 46, "Woods That Stand for Good");
            for (int i = 0; i < grounds.Length; i++) grounds[i] = BindGround(Leaf, i, 104, 112 + i * 216, 636, 200, 256, 34, 24, 21);
            anew = Quill.Button(Leaf, 104, 768, 210, 42, 19, Anew);
            sound = Quill.Button(Leaf, 324, 768, 150, 42, 19, Book.Hush);

            Quill.Write(Leaf, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 856, 50, 400, 46, "Lasting Help");
            earth = Quill.Write(Leaf, Quill.Roman, 32, Quill.Ink, TextAnchor.MiddleRight, 1160, 46, 340, 42);
            note = Quill.Write(Leaf, Quill.Italic, 19, Quill.FadedInk, TextAnchor.MiddleRight, 1100, 82, 400, 24);
            for (int i = 0; i < leaves.Length; i++)
            {
                int l = i;
                float y = 112 + i * 66;
                var r = leaves[i] = new Row();
                r.Name = Quill.Write(Leaf, Quill.Roman, 24, Quill.Ink, TextAnchor.MiddleLeft, 858, y + 2, 300, 30);
                r.Words = Quill.Write(Leaf, Quill.Italic, 19, Quill.FadedInk, TextAnchor.UpperLeft, 858, y + 32, 516, 28);
                int times = LiberSilvae.Leaf.All[i].Prices.Length;
                r.Pips = new Image[times];
                for (int p = 0; p < times; p++) r.Pips[p] = Quill.Picture(Leaf, "pip_empty", 1356 - (times - p) * 24, y + 6, 22, 22);
                r.Buy = Quill.Button(Leaf, 1384, y + 9, 118, 44, 20, () => { if (Codex.WriteLeaf(l)) Wrote(); });
                Quill.Fill(Leaf, Line, 858, y + 63, 644, 1.2f);
            }
            tally = Quill.Write(Leaf, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleLeft, 858, 648, 644, 90);
            go = Quill.Button(Leaf, 970, 748, 418, 64, 24, Go);
        }

        Ground BindGround(Transform on, int i, float x, float y, float w, float h, float art, int name, int words, int state)
        {
            var g = new Ground();
            var plate = Quill.Picture(on, "plate", x, y, w, h, 8).transform;
            g.Picture = Quill.Fill(plate, Color.white, 12, 12, art, h - 24);
            g.Picture.preserveAspect = true;
            float left = art + 28, room = w - left - 14;
            g.Name = Quill.Write(plate, Quill.Uncial, name - 6, Quill.Rubric, TextAnchor.MiddleLeft, left, 8, room, name + 6);
            g.Words = Quill.Write(plate, Quill.Roman, words - 2, Quill.Ink, TextAnchor.UpperLeft, left, name + 13, room, h - name - 90);
            g.Words.lineSpacing = 1;
            g.State = Quill.Write(plate, Quill.Italic, state, Quill.FadedInk, TextAnchor.MiddleLeft, left, h - 71, room, 32);
            int want = Goal.All[i].Count(Wood.Begin(1, 1)).want;
            float size = Mathf.Min(28, room / want);
            g.Pips = new Image[want];
            for (int p = 0; p < want; p++) g.Pips[p] = Quill.Picture(plate, "pip_empty", left + p * size, h - 38, size - 2, size - 2);
            return g;
        }

        void Anew()
        {
            if (!sureAnew) { sureAnew = true; Refresh(); return; }
            Book.Game.BeginAnew();
            Book.Restart();
        }

        void Wrote()
        {
            sure = sureAnew = false;
            Book.Lute.Write();
            Book.Game.Save();
            Refresh();
        }

        void Go()
        {
            if (Wood == null) { Book.BeginWood(); return; }
            if (!sure && !Codex.WillStand) { sure = true; Refresh(); return; }
            sure = false;
            Book.StormComes();
        }

        public override void Opened() => sure = sureAnew = false;

        public override void Refresh()
        {
            var s = Codex.S;
            bool growing = Wood != null;
            if (Sheet.Tall) RefreshTall();
            earth.text = Scribe.Number(s.earth) + " black earth";
            note.text = growing ? "to be spent after the storm" : "Write, then sow a new wood";
            for (int i = 0; i < grounds.Length; i++)
            {
                var g = grounds[i];
                var goal = Goal.All[i];
                bool stands = i < s.standing, now = i == s.standing;
                var (have, want) = now && growing ? Codex.Progress : (stands ? g.Pips.Length : 0, g.Pips.Length);
                string art = Quill.Has(GroundArt[i]) ? GroundArt[i] : TreeView.Portrait(Kind.Find(i == 1 ? "birch" : "pine"), Kind.Ancient);
                g.Picture.sprite = Quill.Art(art);
                g.Picture.color = stands ? Color.white : now ? new Color(1, 1, 1, 0.75f) : Unseen;
                g.Name.text = stands || now ? goal.Name : "Ground Not Yet Seen";
                g.Words.text = stands || now ? goal.Land + " It asks for " + goal.Words + "." : "It opens when the wood before it stands.";
                g.State.text = stands ? Red("It stands for good") + ": " + Codex.StandingGives + " black earth each storm" : !now ? "" : have >= want ? Red("It will stand through the storm.")
                    : growing ? have + " of " + want + " rings have grown" : "Thy next wood grows here";
                for (int p = 0; p < g.Pips.Length; p++)
                {
                    g.Pips[p].enabled = stands || now;
                    g.Pips[p].sprite = Quill.Art(p < have ? "pip_full" : "pip_empty");
                }
            }
            for (int l = 0; l < leaves.Length; l++)
            {
                var leaf = LiberSilvae.Leaf.All[l];
                int cost = Codex.LeafCost(l);
                bool opened = Codex.LeafOpen(l);
                leaves[l].Name.text = opened ? leaf.Name : "A page still sealed";
                leaves[l].Name.color = opened ? Quill.Ink : Quill.FadedInk;
                leaves[l].Words.text = opened ? leaf.Words : "It opens when " + (leaf.Needs == 1 ? "a wood stands for good." : Numbers[leaf.Needs] + " woods stand for good.");
                for (int p = 0; p < leaves[l].Pips.Length; p++)
                {
                    leaves[l].Pips[p].enabled = opened;
                    leaves[l].Pips[p].sprite = Quill.Art(p < s.leaves[l] ? "pip_full" : "pip_empty");
                }
                leaves[l].Buy.gameObject.SetActive(opened);
                leaves[l].Buy.Set(cost < 0 ? "written" : cost + " earth", !growing && cost >= 0 && s.earth >= cost);
            }
            if (growing)
            {
                tally.text = "Trees leave black earth when the storm comes: the older, the more.";
                go.Set(Codex.WillStand ? "Let the storm come. It will stand" : sure ? "Truly? The wood will fall"
                    : (Sheet.Tall ? "Let the storm come now,\nfor " : "Let the storm come now, for ") + (Wood.BlackEarth + Codex.StandingGives * s.standing) + (Sheet.Tall ? " black earth" : " earth"), true);
            }
            else
            {
                tally.text = s.woods == 0 ? "" : Scribe.Count(s.woods, "wood") + " grown so far, in " + Scribe.Duration(s.played) + ". The best left " + s.bestEarth + " black earth.";
                go.Set("Sow a new wood", true);
            }
            anew.Set(sureAnew ? "Truly? All is lost" : "Begin the book anew", true);
            sound.Set(s.mute ? "Sound is off" : "Sound is on", true);
        }

        static readonly string[] Numbers = { "", "one", "two", "three" };
    }
}
