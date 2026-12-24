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
        }

        /// <summary>Where each sign is found in the picture of a bed, across and down.</summary>
        static readonly Vector2[] Spots =
        {
            new Vector2(0.80f, 0.17f), new Vector2(0.58f, 0.45f), new Vector2(0.62f, 0.54f), new Vector2(0.51f, 0.67f), new Vector2(0.57f, 0.77f),
            new Vector2(0.80f, 0.90f), new Vector2(0.54f, 0.60f), new Vector2(0.74f, 0.71f), new Vector2(0.75f, 0.56f),
        };
        static readonly string[] ClueNames = { "Light", "Leaves", "Branches", "Trunk", "Roots", "Water", "Burnt", "Soil", "Kind" };
        static readonly string[] ClueIcons = { "weather_clear", "icon_leaf", "icon_branch", "icon_trunk", "icon_root", "drop", "mote", "thing_worms", "tree_pine_young" };
        static readonly string[] ClueMarks = { "mote", "icon_leaf", "icon_leaf", "drop", "drop", "drop", "mote", "pip_full", null };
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
            bool told = show && (d == Discovery.All[0] || Book.Failed.Count > 0);
            float foot = told ? 2.4f * clueSize : 0, tall = Mathf.Min((clueBox.height - foot) / d.Clues.Length, 5.6f * clueSize), y = clueBox.y;
            for (int i = 0; i < MostClues; i++)
            {
                var c = clues[i];
                bool here = show && i < d.Clues.Length;
                c.All.SetActive(here);
                if (!here) continue;
                ShowClue(c, d.Clues[i], y);
                y += tall;
            }
            hint.gameObject.SetActive(told);
            hint.text = d.Hint;
            Quill.Place(hint.rectTransform, clueBox.x, y + 2, clueBox.width, 2.2f * clueSize);
        }

        void ShowClue(ClueRow c, Clue clue, float y)
        {
            int sign = (int)clue.Sign, count = Trial.Count(clue.Sign);
            float x = clueBox.x, icon = clueSize * 1.7f, left = x + icon + 8, w = clueBox.width - icon - 8, name = clueSize * 1.35f;
            c.Icon.sprite = Quill.Art(ClueIcons[sign]);
            c.Icon.color = clue.Sign == Sign.Burnt ? Ember : Color.white;
            Quill.Place(c.Icon.rectTransform, x, y, icon, icon);
            c.Name.text = ClueNames[sign];
            Quill.Place(c.Name.rectTransform, left, y - 2, w, name);
            c.Words.text = string.Format(clue.Words, count);
            Quill.Place(c.Words.rectTransform, left, y + name - 2, w, clueSize * 2);

            // Counted out in a row. A row that runs on beyond the page fades.
            string mark = ClueMarks[sign];
            float step = clueBox.width / MostMarks, size = step + 1.5f, down = y + name + 1 + c.Words.preferredHeight;
            int marks = mark == null ? 0 : clue.Sign == Sign.Rich ? 8 : Mathf.Min(count, MostMarks);
            for (int k = 0; k < MostMarks; k++)
            {
                var m = c.Marks[k];
                m.enabled = k < marks;
                if (k >= marks) continue;
                m.sprite = Quill.Art(clue.Sign == Sign.Rich && k >= count ? "pip_empty" : mark);
                var colour = clue.Sign == Sign.Burnt ? Ember : Color.white;
                colour.a = count > MostMarks ? Mathf.Clamp01((MostMarks - k) / 5f) : 1;
                m.color = colour;
                Quill.Place(m.rectTransform, x + k * step, down, size, size);
            }

            // The thread, from the sign to where it is in the picture.
            var bed = beds[0];
            var from = new Vector2(x - 4, y + icon / 2);
            var to = new Vector2(bed.X + bed.W * Spots[sign].x, bed.Y + bed.H * Spots[sign].y);
            var way = to - from;
            var rt = c.Thread.rectTransform;
            Quill.Place(rt, (from.x + to.x - way.magnitude) / 2, (from.y + to.y) / 2 - 1.5f, way.magnitude, 3);
            rt.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            Quill.Place((RectTransform)rt.GetChild(0), 0, 0.75f, way.magnitude, 1.5f);
            Quill.Place(c.Knot.rectTransform, to.x - 8, to.y - 8, 16, 16);
        }
    }
}
