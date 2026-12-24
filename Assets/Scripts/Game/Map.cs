using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// The map of the valley, drawn in bare ink. A chapter's piece of it takes on colour once it is reached, and can be pressed to see its grounds.
    /// </summary>
    public sealed class Map
    {
        static readonly string[] Numerals = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };

        readonly Action<int> pick;
        readonly PlateButton[] signs = new PlateButton[Chapter.All.Count];
        readonly Text[] names = new Text[Chapter.All.Count];
        Image picture;
        int coloured = -1;

        public Map(Action<int> pick) => this.pick = pick;

        public void Bind(Transform on, float x, float y, float w, float h)
        {
            Quill.Fill(on, Quill.Ink, x - 3, y - 3, w + 6, h + 6);
            Quill.Fill(on, new Color32(0xD9, 0xA8, 0x3A, 255), x - 2, y - 2, w + 4, h + 4);
            picture = Quill.Fill(on, new Color32(0xE9, 0xDB, 0xB4, 255), x, y, w, h);
            float size = Sheet.Tall ? 54 : 42;
            for (int i = 0; i < signs.Length; i++)
            {
                int n = i;
                var land = Chapter.All[i].Land;
                float left = x + land[0] * w, wide = (land[2] - land[0]) * w, mid = left + wide / 2, down = y + (land[1] + land[3]) / 2 * h;
                Quill.Touch(on, left, y + land[1] * h, wide, (land[3] - land[1]) * h, () => Press(n));
                signs[i] = Quill.Button(on, mid - size / 2, down - size / 2 - 8, size, size, Sheet.Tall ? 24 : 19, () => Press(n));
                names[i] = Quill.Edged(Quill.Write(on, Quill.Uncial, Sheet.Tall ? 24 : 19, Quill.Cream, TextAnchor.MiddleCenter, mid - 130, down + size / 2 - 8, 260, 30));
            }
        }

        int reached;

        void Press(int chapter) { if (chapter <= reached) pick(chapter); }

        /// <summary>Colours what has been reached, and gilds the chapter whose grounds are shown.</summary>
        public void Show(int now, int chosen, int standing)
        {
            reached = now;
            for (int i = 0; i < signs.Length; i++)
            {
                bool open = i <= now;
                signs[i].Choose(Numerals[i], i == chosen);
                signs[i].Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                signs[i].Button.interactable = open;
                signs[i].Plate.color = new Color(1, 1, 1, open ? 1 : 0.55f);
                signs[i].Label.color = open ? Quill.Ink : new Color(0.3f, 0.2f, 0.12f, 0.6f);
                names[i].text = open ? Chapter.All[i].Name : "";
            }
            if (coloured == now) return;
            coloured = now;
            if (!Quill.Has("map_wide_ink")) // until the map is painted, the valley shows through the page
            {
                picture.sprite = Quill.Art("stands");
                picture.color = new Color(1, 1, 1, 0.4f);
                return;
            }
            if (picture.sprite) { UnityEngine.Object.Destroy(picture.sprite.texture); UnityEngine.Object.Destroy(picture.sprite); }
            picture.sprite = Colour(now);
            picture.color = Color.white;
        }

        /// <summary>Lays the coloured map over the one in ink, wherever the player has been.</summary>
        static Sprite Colour(int now)
        {
            var ink = Load("map_wide_ink");
            var paint = Load("map_wide");
            int w = ink.width, h = ink.height;
            var a = ink.GetPixels32();
            var b = paint.GetPixels32();
            const float Soft = 0.045f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = 1 - (y + 0.5f) / h, part = 0;
                    for (int c = 0; c <= now; c++)
                    {
                        var land = Chapter.All[c].Land;
                        float dx = Mathf.Max(0, Mathf.Max(land[0] - u, u - land[2])), dy = Mathf.Max(0, Mathf.Max(land[1] - v, v - land[3]));
                        part = Mathf.Max(part, 1 - Mathf.Sqrt(dx * dx + dy * dy) / Soft);
                    }
                    part = Mathf.Max(part, 1 - Mathf.Max(0, Mathf.Abs(u - 0.48f) - 0.03f) / Soft); // the river belongs to no chapter
                    if (part <= 0) continue;
                    int at = y * w + x;
                    a[at] = Color32.Lerp(a[at], b[at], Mathf.SmoothStep(0, 1, part));
                }
            ink.SetPixels32(a);
            ink.Apply(true, true);
            UnityEngine.Object.Destroy(paint);
            return Sprite.Create(ink, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        static Texture2D Load(string name)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.LoadImage(Resources.Load<TextAsset>("Art/" + name).bytes, false);
            return tex;
        }
    }
}
