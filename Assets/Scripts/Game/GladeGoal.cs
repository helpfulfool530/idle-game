using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The goal of the ground, which stays in the sky above the wood: one row for each thing it asks for, and how far that has come.</summary>
    public sealed partial class GladePage
    {
        const int MostTasks = 3;
        RectTransform goalPlaque;
        readonly Text[] goalWords = new Text[MostTasks], goalCounts = new Text[MostTasks];
        int goalSize;

        void BindGoal(int size)
        {
            goalSize = size;
            float w = Sheet.Tall ? 652 : 770, row = Row, label = size * 3.1f, count = size * 5.2f;
            var plaque = Quill.Picture(Leaf, "plate", 0, 0, w, row + 12, 8, true);
            goalPlaque = plaque.rectTransform;
            Quill.Write(plaque.transform, Quill.Uncial, size, Quill.Rubric, TextAnchor.MiddleLeft, 16, 6, label, row, "Goal");
            for (int i = 0; i < MostTasks; i++)
            {
                goalWords[i] = Quill.Write(plaque.transform, Quill.Roman, size, Quill.Ink, TextAnchor.MiddleLeft, 16 + label, 6 + i * row, w - 32 - label - count - 6, row);
                goalCounts[i] = Quill.Write(plaque.transform, Quill.Roman, size, Quill.Rubric, TextAnchor.MiddleRight, w - 16 - count, 6 + i * row, count, row);
            }
            var press = plaque.gameObject.AddComponent<Button>();
            press.targetGraphic = plaque;
            press.onClick.AddListener(Book.ShowGoal);
        }

        float Row => goalSize * 1.4f;

        /// <summary>Shows how far the wood has come. Returns where there is room below.</summary>
        float ShowGoal(Wood w)
        {
            var aim = Codex.Goal;
            float top = Sheet.Tall ? PictureY + 12 : 122;
            goalPlaque.gameObject.SetActive(aim != null);
            if (aim == null) return top;
            for (int i = 0; i < MostTasks; i++)
            {
                goalWords[i].enabled = goalCounts[i].enabled = i < aim.Tasks.Count;
                if (i >= aim.Tasks.Count) continue;
                var task = aim.Tasks[i];
                bool closed = task.Needs is Power power && !w.Can(power), done = task.Done(w);
                Quill.Snug(goalWords[i], task.Words, goalSize);
                goalCounts[i].text = done ? "done" : closed ? "still a riddle" : task.Have(w) + " of " + task.Want;
                goalCounts[i].color = done ? Done : closed ? Quill.FadedInk : Quill.Rubric;
            }
            float tall = aim.Tasks.Count * Row + 12;
            Quill.Place(goalPlaque, Sheet.Tall ? 34 : 415, top, Sheet.Tall ? 652 : 770, tall);
            return top + tall + 6;
        }

        static readonly Color Done = new Color32(0x2F, 0x6B, 0x3C, 255);
    }
}
