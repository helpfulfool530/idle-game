using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// What the bed shows before anything is tried: a line for each thing that matters, from the sky down to the soil, with a thread to
    /// where it is in the picture. What can be counted is counted out, so that the shortest row is seen at a glance.
    /// </summary>
    public sealed partial class TrialPage
    {
        const int MostClues = 5, MostMarks = 27;

        sealed class ClueRow
        {
            public GameObject All;
            public Image Icon, Thread, Knot;
            public Text Name, Words;
            public readonly Image[] Marks = new Image[MostMarks];
            public float Tall;
        }

        /// <summary>Where each sign is found in the picture of a bed, across and down.</summary>
        static readonly Vector2[] Spots =
        {
            new Vector2(0.80f, 0.17f), new Vector2(0.58f, 0.45f), new Vector2(0.62f, 0.54f), new Vector2(0.51f, 0.67f), new Vector2(0.57f, 0.77f),
            new Vector2(0.80f, 0.90f), new Vector2(0.54f, 0.60f), new Vector2(0.74f, 0.71f), new Vector2(0.75f, 0.56f),
            new Vector2(0.66f, 0.30f), new Vector2(0.86f, 0.70f), new Vector2(0.62f, 0.965f), new Vector2(0.62f, 0.38f), new Vector2(0.80f, 0.66f), new Vector2(0.93f, 0.52f),
            new Vector2(0.30f, 0.80f), new Vector2(0.20f, 0.24f), new Vector2(0.44f, 0.80f), new Vector2(0.34f, 0.735f), new Vector2(0.26f, 0.715f), new Vector2(0.49f, 0.72f), new Vector2(0.88f, 0.08f), new Vector2(0.62f, 0.30f), new Vector2(0.84f, 0.80f),
            new Vector2(0.55f, 0.34f), new Vector2(0.62f, 0.40f), new Vector2(0.52f, 0.50f), new Vector2(0.60f, 0.54f), new Vector2(0.80f, 0.17f),
        };
        static readonly string[] ClueNames = { "Light", "Leaves", "Branches", "Trunk", "Roots", "Water", "Burnt", "Soil", "Kind", "Heat", "Bare ground", "The deep", "Skin", "Below", "Next door", "Food", "The air", "White threads", "The sand", "Old needles", "The store", "The nights", "The snow", "The ground", "The attic", "Golden hands", "The kitchen", "Jars left over", "Glare" };
        static readonly string[] ClueIcons = { "weather_clear", "icon_leaf", "icon_branch", "icon_trunk", "icon_root", "drop", "mote", "thing_worms", "tree_pine_young", "weather_heat", "sun_face", "drop", "icon_leaf", "mote", "weather_clear", "icon_food", "cloud", "thing_fungus", "weather_heat", "thing_needles", "mote", "icon_frost", "icon_frost", "icon_frost", "thing_hand_green", "thing_hand_gold", "thing_hand_white", "thing_jar", "weather_heat" };
        static readonly string[] ClueMarks = { "mote", "icon_leaf", "icon_leaf", "drop", "drop", "drop", "mote", "pip_full", null, "drop", "drop", "drop", "drop", "mote", "mote", "icon_leaf", null, null, null, "pip_full", "icon_leaf", null, null, null, "thing_hand_green", "thing_hand_gold", "thing_hand_white", "thing_jar", "mote" };
        static readonly Color Ember = new Color(0.86f, 0.36f, 0.26f);

        readonly ClueRow[] clues = new ClueRow[MostClues];
        Text hint;
        Rect clueBox;
        int clueSize;

        void BindClues(float x, float y, float w, float h, int size)
        {
            clueBox = new Rect(x, y, w, h);
            clueSize = size;
            for (int i = 0; i < MostClues; i++)
            {
                var all = Quill.Box(Leaf, "Clue", 0, 0, Sheet.W, Sheet.H);
                var c = clues[i] = new ClueRow { All = all.gameObject };
                c.Thread = Quill.Fill(all, Quill.Ink, 0, 0, 10, 3);
                Quill.Fill(c.Thread.transform, Quill.Gold, 0, 0.75f, 10, 1.5f);
                c.Knot = Quill.Picture(all, "pip_full", 0, 0, 18, 18);
                c.Icon = Quill.Picture(all, "drop", 0, 0, 10, 10);
                c.Icon.preserveAspect = true;
                c.Name = Quill.Write(all, Quill.Uncial, size + 2, Quill.Rubric, TextAnchor.MiddleLeft, 0, 0, 10, 10);
                c.Words = Quill.Write(all, Quill.Roman, size, Quill.Ink, TextAnchor.UpperLeft, 0, 0, 10, 10);
                for (int k = 0; k < MostMarks; k++)
                {
                    c.Marks[k] = Quill.Picture(all, "drop", 0, 0, 10, 10);
                    c.Marks[k].preserveAspect = true;
                }
            }
            hint = Quill.Write(Leaf, Quill.Italic, size + 1, Quill.Rubric, TextAnchor.UpperLeft, 0, 0, 10, 10);
        }

        void ShowClues(bool show)
        {
            var d = Trial.Of;
            int n = d.Clues.Length;
            bool told = show && (d == Discovery.All[0] || Book.Failed.Count > 0);
            int people = 0;
            for (int i = 0; i < MostClues; i++)
            {
                clues[i].All.SetActive(show && i < n);
                if (!show || i >= n) continue;
                clues[i].Words.text = string.Format(d.Clues[i].Words, Trial.Count(d.Clues[i].Sign));
                if (Hands(d.Clues[i].Sign)) people++;
            }
            hint.text = d.Hint;
            // Each row is as tall as its words, and what is left of the page is shared out between them.
            // Where five signs fill a small page, first the hands are drawn smaller, down to the size of the other marks, and then the words.
            float used = 0, least = clueBox.width / MostMarks, air = n * 0.2f * clueSize;
            for (int less = 0; show && less < 5; less++)
            {
                hint.fontSize = clueSize + 1 - less;
                Quill.Place(hint.rectTransform, 0, 0, clueBox.width, 3 * clueSize);
                used = told ? hint.preferredHeight : 0;
                hand = clueSize * 1.45f;
                for (int i = 0; i < n; i++)
                {
                    clues[i].Words.fontSize = clueSize - less;
                    Quill.Place(clues[i].Words.rectTransform, 0, 0, clueBox.width - Icon - 8, 2 * clueSize);
                    used += clues[i].Tall = NameTall + clues[i].Words.preferredHeight + MarkTall(d.Clues[i].Sign) + 2;
                }
                float over = used + air - clueBox.height;
                if (over <= 0) break;
                float shrink = people == 0 ? 0 : Mathf.Min(over / people, hand - least);
                hand -= shrink;
                used -= shrink * people;
                for (int i = 0; i < n; i++) if (Hands(d.Clues[i].Sign)) clues[i].Tall -= shrink;
                if (used + air <= clueBox.height + 0.5f) break;
            }
            float gap = Mathf.Min((clueBox.height - used) / n, 1.5f * clueSize), y = clueBox.y;
            for (int i = 0; show && i < n; i++)
            {
                ShowClue(clues[i], d.Clues[i], y);
                y += clues[i].Tall + gap;
            }
            hint.gameObject.SetActive(told);
            Quill.Place(hint.rectTransform, clueBox.x, y, clueBox.width, 1.6f * clueSize);
        }

        float Icon => clueSize * 1.7f;
        float NameTall => clueSize * 1.35f;
        /// <summary>The hands of a leaf are people, and about ten in all, so they are counted out larger than drops and leaves.</summary>
        static bool Hands(Sign sign) => ClueMarks[(int)sign]?.StartsWith("thing_hand_") == true;
        float MarkTall(Sign sign) => Hands(sign) ? hand : clueBox.width / MostMarks;
        float hand;

        bool Asks(Sign sign) => System.Array.Exists(Trial.Of.Clues, c => c.Sign == sign);

        void ShowClue(ClueRow c, Clue clue, float y)
        {
            int sign = (int)clue.Sign, count = Trial.Count(clue.Sign);
            float x = clueBox.x, left = x + Icon + 8, w = clueBox.width - Icon - 8;
            c.Icon.sprite = Quill.Art(Quill.Either(ClueIcons[sign], sign == (int)Sign.Fed || sign == (int)Sign.Needles ? "thing_worms" : "cloud"));
            c.Icon.color = clue.Sign == Sign.Burnt ? Ember : Color.white;
            Quill.Place(c.Icon.rectTransform, x, y, Icon, Icon);
            c.Name.text = ClueNames[sign];
            Quill.Place(c.Name.rectTransform, left, y - 2, w, NameTall);
            Quill.Place(c.Words.rectTransform, left, y + NameTall - 2, w, clueSize * 2);

            // Counted out in a row. A row that runs on beyond the page fades. What is burnt is shown as a part of what was made.
            string mark = ClueMarks[sign];
            if (mark != null && !Quill.Has(mark)) mark = "mote"; // until it is painted
            float tall = MarkTall(clue.Sign), step = Hands(clue.Sign) ? tall * 0.62f : tall, size = Hands(clue.Sign) ? tall : tall + 1.5f, down = y + NameTall + 1 + c.Words.preferredHeight;
            int all = mark == null ? 0 : clue.Sign == Sign.Rich ? 8 : clue.Sign == Sign.Burnt ? Trial.Yesterday.Made : count;
            // Leaves that the soil cannot feed, or that the store cannot open, are pale in the row as well.
            int good = clue.Sign != Sign.Leaves ? all : Asks(Sign.Fed) ? Trial.Count(Sign.Fed) : Asks(Sign.Store) ? Trial.Count(Sign.Store) : all;
            for (int k = 0; k < MostMarks; k++)
            {
                var m = c.Marks[k];
                m.enabled = k < all;
                if (k >= all) continue;
                m.sprite = Quill.Art(clue.Sign == Sign.Rich && k >= count ? "pip_empty" : mark);
                var colour = clue.Sign == Sign.Burnt && k < count ? Ember : k >= good ? new Color(0.95f, 0.88f, 0.55f, 0.6f) : Color.white;
                if (all > MostMarks) colour.a *= Mathf.Clamp01((MostMarks - k) / 5f);
                m.color = colour;
                Quill.Place(m.rectTransform, x + k * step - (Hands(clue.Sign) ? tall * 0.2f : 0), down, size, size);
            }

            // The thread, from the sign to where it is in the picture.
            var bed = beds[0];
            var spot = Spots[sign];
            if (Trial.Left.S.places[1].tree.Here && (clue.Sign == Sign.Leaves || clue.Sign == Sign.Roots)) spot.x = 0.72f; // the nearer of two trees
            if (Small && Trial.PlantOf(Trial.Left).Here) // what grows beneath the tree stands to the right of it, and is small
                spot = clue.Sign == Sign.Leaves ? new Vector2(0.73f, 0.56f) : clue.Sign == Sign.Branches ? new Vector2(0.80f, 0.60f) : clue.Sign == Sign.Roots ? new Vector2(0.76f, 0.76f) : clue.Sign == Sign.Floor ? new Vector2(0.70f, 0.46f) : spot;
            var from = new Vector2(x - 4, y + Icon / 2);
            var to = new Vector2(bed.X + bed.W * spot.x, bed.Y + bed.H * spot.y);
            var way = to - from;
            var rt = c.Thread.rectTransform;
            Quill.Place(rt, (from.x + to.x - way.magnitude) / 2, (from.y + to.y) / 2 - 1.5f, way.magnitude, 3);
            rt.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            Quill.Place((RectTransform)rt.GetChild(0), 0, 0.75f, way.magnitude, 1.5f);
            Quill.Place(c.Knot.rectTransform, to.x - 8, to.y - 8, 16, 16);
        }
    }
}
