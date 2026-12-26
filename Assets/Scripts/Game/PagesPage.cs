using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>What lasts from wood to wood: the map of the valley with the grounds to be won on the left page, and lasting help on the right.</summary>
    public sealed partial class PagesPage : Page
    {
        public static readonly string[] GroundArt = { "wood_field", "wood_bank", "wood_corner", "wood_slope", "wood_rock", "wood_summer", "wood_roof", "wood_cleft", "wood_hollow", "wood_raked", "wood_drift", "wood_needles", "wood_meadow", "wood_saddle", "wood_ridge", "wood_mist", "wood_wall", "wood_court" };
        const int MostRings = 32, Shelved = 8;
        static readonly Color Line = new Color(0.3f, 0.18f, 0.08f, 0.22f), Unseen = new Color(0.35f, 0.28f, 0.2f, 0.45f);

        /// <summary>A piece of ground: what must grow there, and whether it stands.</summary>
        sealed class Ground
        {
            public Image Picture;
            public Text Name, Words, State;
            public int Size; // of its name
            public float Left, Room, Down; // where its pips lie
            public readonly Image[] Pips = new Image[MostRings];
        }

        sealed class Row
        {
            public GameObject All;
            public Text Name, Words;
            public PlateButton Buy;
            public Image[] Pips;
        }

        /// <summary>The grounds of the chapter that is chosen on the map.</summary>
        readonly Ground[] grounds = new Ground[Goal.PerChapter];
        readonly PlateButton[] helpTabs = new PlateButton[3];
        readonly Map map;
        Text heading;
        int chapter, told = -1, helps;
        int First => chapter * Goal.PerChapter;
        readonly Row[] leaves = new Row[LiberSilvae.Leaf.All.Count];
        Text earth, note, tally;
        PlateButton go, anew, sound;
        bool sure, sureAnew;

        public PagesPage(Book book) : base(book, "PagesPage", "book_plain")
        {
            map = new Map(Pick);
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
        {
            Quill.Write(Leaf, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 108, 46, 600, 46, "The Valley");
            map.Bind(Leaf, 104, 98, 636, 363);
            heading = Quill.Write(Leaf, Quill.Uncial, 23, Quill.Rubric, TextAnchor.MiddleLeft, 108, 466, 632, 30);
            for (int i = 0; i < grounds.Length; i++) grounds[i] = BindRow(i, 104, 498 + i * 89, 636, 86);
            anew = Quill.Button(Leaf, 104, 768, 210, 42, 19, Anew);
            sound = Quill.Button(Leaf, 324, 768, 150, 42, 19, Book.Hush);

            Quill.Write(Leaf, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 856, 50, 400, 46, "Lasting Help");
            earth = Quill.Write(Leaf, Quill.Roman, 32, Quill.Ink, TextAnchor.MiddleRight, 1160, 46, 340, 42);
            note = Quill.Write(Leaf, Quill.Italic, 19, Quill.FadedInk, TextAnchor.MiddleRight, 1100, 82, 400, 24);
            for (int i = 0; i < leaves.Length; i++)
            {
                int l = i;
                float y = 112 + i % Shelved * 66;
                var on = Quill.Box(Leaf, LiberSilvae.Leaf.All[i].Name, 0, 0, Sheet.W, Sheet.H);
                var r = leaves[i] = new Row();
                r.All = on.gameObject;
                r.Name = Quill.Write(on, Quill.Roman, 24, Quill.Ink, TextAnchor.MiddleLeft, 858, y + 2, 300, 30);
                r.Words = Quill.Write(on, Quill.Italic, 19, Quill.FadedInk, TextAnchor.UpperLeft, 858, y + 32, 516, 28);
                int times = LiberSilvae.Leaf.All[i].Prices.Length;
                r.Pips = new Image[times];
                for (int p = 0; p < times; p++) r.Pips[p] = Quill.Picture(on, "pip_empty", 1356 - (times - p) * 24, y + 6, 22, 22);
                r.Buy = Quill.Button(on, 1384, y + 9, 118, 44, 20, () => { if (Codex.WriteLeaf(l)) Wrote(); });
                Quill.Fill(on, Line, 858, y + 63, 644, 1.2f);
            }
            for (int i = 0; i < helpTabs.Length; i++)
            {
                int n = i;
                helpTabs[i] = Quill.Button(Leaf, 858 + i * 216, 646, 212, 40, 18, () => { helps = n; Refresh(); });
            }
            tally = Quill.Write(Leaf, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleLeft, 858, 688, 644, 58);
            go = Quill.Button(Leaf, 970, 748, 418, 64, 24, Go);
        }

        Ground BindGround(Transform on, int i, float x, float y, float w, float h, float art, int name, int words, int state)
        {
            var g = new Ground { Size = name - 6 };
            var plate = Quill.Picture(on, "plate", x, y, w, h, 8).transform;
            g.Picture = Quill.Fill(plate, Color.white, 12, 12, art, h - 24);
            g.Picture.preserveAspect = true;
            float left = art + 28, room = w - left - 14;
            g.Name = Quill.Write(plate, Quill.Uncial, name - 6, Quill.Rubric, TextAnchor.MiddleLeft, left, 8, room, name + 6);
            g.Words = Quill.Write(plate, Quill.Roman, words - 2, Quill.Ink, TextAnchor.UpperLeft, left, name + 13, room, h - name - 88);
            g.Words.lineSpacing = 1;
            g.State = Quill.Write(plate, Quill.Italic, state, Quill.FadedInk, TextAnchor.MiddleLeft, left, h - 71, room, 32);
            g.Words.resizeTextForBestFit = true; // the stories are longer than the asking
            g.Words.resizeTextMinSize = 18;
            g.Words.resizeTextMaxSize = words - 2;
            g.Words.verticalOverflow = VerticalWrapMode.Truncate;
            g.Left = left;
            g.Room = room;
            g.Down = h - 38;
            for (int p = 0; p < MostRings; p++) g.Pips[p] = Quill.Picture(plate, "pip_empty", 0, 0, 10, 10);
            Quill.Touch(plate, 0, 0, w, h, () => Tell(i));
            return g;
        }

        /// <summary>The same in a low row, for the page with the map.</summary>
        Ground BindRow(int i, float x, float y, float w, float h)
        {
            var g = new Ground { Size = 21 };
            var plate = Quill.Picture(Leaf, "plate", x, y, w, h, 8).transform;
            g.Picture = Quill.Fill(plate, Color.white, 9, 9, 119, h - 18);
            g.Picture.preserveAspect = true;
            g.Name = Quill.Write(plate, Quill.Uncial, 21, Quill.Rubric, TextAnchor.MiddleLeft, 138, 4, 240, 28);
            g.State = Quill.Write(plate, Quill.Italic, 17, Quill.FadedInk, TextAnchor.MiddleRight, 330, 5, w - 342, 26);
            g.Words = Quill.Write(plate, Quill.Roman, 17, Quill.Ink, TextAnchor.UpperLeft, 138, 31, w - 150, 50);
            g.Words.lineSpacing = 0.95f;
            g.Words.resizeTextForBestFit = true; // some grounds ask for more words than others
            g.Words.resizeTextMinSize = 12;
            g.Words.resizeTextMaxSize = 17;
            g.Words.verticalOverflow = VerticalWrapMode.Truncate;
            g.Left = w - 12 - 16 * 17;
            g.Room = 16 * 17;
            for (int p = 0; p < MostRings; p++) g.Pips[p] = Quill.Picture(plate, "pip_empty", 0, 0, 10, 10);
            Quill.Touch(plate, 0, 0, w, h, () => Tell(i));
            return g;
        }

        /// <summary>A chapter is chosen on the map.</summary>
        void Pick(int which)
        {
            chapter = which;
            told = -1;
            Book.Lute.Leaf();
            Refresh();
        }

        /// <summary>A ground whose wood stands tells its story again, or goes back to what it asked for.</summary>
        void Tell(int row)
        {
            if (First + row >= Codex.S.standing) return;
            told = told == row ? -1 : row;
            Refresh();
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

        public override void Opened()
        {
            sure = sureAnew = false;
            chapter = Codex.Chapter;
            told = -1;
        }

        public override void Refresh()
        {
            var s = Codex.S;
            bool growing = Wood != null;
            if (Sheet.Tall) RefreshTall();
            earth.text = Scribe.Number(s.earth) + " black earth";
            note.text = growing ? "to be spent after the storm" : "Write, then sow a new wood";
            map.Show(Codex.Chapter, chapter, s.standing);
            var own = Chapter.All[chapter];
            heading.text = own.Heading + ": " + own.Name;
            int shelves = s.standing < Goal.PerChapter ? 1 : s.standing < 3 * Goal.PerChapter ? 2 : 3; // the later shelves belong to the later chapters
            helps = Mathf.Min(helps, shelves - 1);
            for (int i = 0; i < helpTabs.Length; i++)
            {
                helpTabs[i].gameObject.SetActive(shelves > 1 && i < shelves);
                helpTabs[i].Choose(HelpNames[i], i == helps);
            }
            for (int i = 0; i < grounds.Length; i++)
            {
                var g = grounds[i];
                if (!Sheet.Tall) g.State.enabled = !(First + i == s.standing && growing && Codex.Goal != null && !Codex.WillStand);
                int n = First + i;
                var goal = Goal.All[n];
                bool stands = n < s.standing, now = n == s.standing, grows = now && growing && Codex.Goal != null;
                int all = goal.Count(empty).want;
                var (have, want) = grows ? Codex.Progress : (stands ? all : 0, all);
                string art = Quill.Has(GroundArt[n]) ? GroundArt[n] : TreeView.Portrait(Kind.Find(n % 3 == 1 ? "birch" : "pine"), Kind.Ancient);
                g.Picture.sprite = Quill.Art(art);
                g.Picture.color = stands ? Color.white : now ? new Color(1, 1, 1, 0.75f) : Unseen;
                Quill.Snug(g.Name, stands || now ? goal.Name : "Ground Not Yet Seen", g.Size);
                g.Words.text = stands && told == i ? goal.Story : stands || now ? Red("Goal: ") + goal.Words + ". " + goal.Land : "It opens when the wood before it stands.";
                g.State.text = stands ? Sheet.Tall ? Red("It stands for good") + ": " + Codex.StandingGives + " black earth each storm" : Red(told == i ? "It stands for good" : "It stands. Press to read of it")
                    : !now ? "" : have >= want ? Red("It will stand through the storm.") : grows ? have + " of " + want + (goal.AsksSugar ? " steps are done" : " rings have grown") : "Thy next wood grows here";
                for (int p = 0; p < MostRings; p++)
                {
                    // In the low rows the pips have the place of the words that say how far it has come.
                    g.Pips[p].enabled = p < want && (Sheet.Tall ? stands || now : grows && have < want);
                    if (!g.Pips[p].enabled) continue;
                    g.Pips[p].sprite = Quill.Art(p < have ? "pip_full" : "pip_empty");
                    int row = Sheet.Tall || want <= 16 ? want : (want + 1) / 2;
                    float size = Mathf.Min(Sheet.Tall ? 28 : want > 16 ? 13 : 17, g.Room / row), from = Sheet.Tall ? g.Left : g.Left + g.Room - row * size;
                    Quill.Place(g.Pips[p].rectTransform, from + p % row * size, Sheet.Tall ? g.Down : (want > 16 ? 5 : 9) + p / row * size, size - 1, size - 1);
                }
            }
            for (int l = 0; l < leaves.Length; l++)
            {
                var leaf = LiberSilvae.Leaf.All[l];
                if (leaves[l].All) leaves[l].All.SetActive(l / Shelved == helps);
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
                tally.text = Wood.S.portent > 0 ? "This wood grows under " + Red(Portent.All[Wood.S.portent - 1].Name) + ". " + Portent.All[Wood.S.portent - 1].Words : "Trees leave black earth when the storm comes: the older, the more.";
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

        static readonly string[] Numbers = { "", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen", "twenty", "twenty-one", "twenty-two", "twenty-three", "twenty-four" }, HelpNames = { "More of everything", "New ways to help", "For later grounds" };
        static readonly Wood empty = Wood.Begin(1, 1);
    }
}
