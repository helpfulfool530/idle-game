using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// Builds interface pieces in code. Positions are in page units: a 1600 by 900 spread,
    /// measured from the top left of the parent, y downward.
    /// </summary>
    public static class Quill
    {
        public static readonly Color Ink = new Color32(0x2A, 0x1A, 0x10, 255);
        public static readonly Color FadedInk = new Color32(0x5E, 0x45, 0x30, 255);
        public static readonly Color Rubric = new Color32(0x9C, 0x26, 0x20, 255);
        public static readonly Color Cream = new Color32(0xFB, 0xF0, 0xD2, 255);
        public static readonly Color Gold = new Color32(0xF7, 0xDC, 0x8A, 255);

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly HashSet<string> known = new HashSet<string>();
        static Font uncial, roman, italic;

        public static Font Uncial => uncial ? uncial : uncial = Resources.Load<Font>("Fonts/UncialAntiqua");
        public static Font Roman => roman ? roman : roman = Resources.Load<Font>("Fonts/SilvaeRoman");
        public static Font Italic => italic ? italic : italic = Resources.Load<Font>("Fonts/SilvaeItalic");

        /// <summary>Ornaments are drawn by Tools/art, and pictures are painted by FLUX and picked in Tools/art/flux.</summary>
        public static Sprite Art(string name, float border = 0)
        {
            if (sprites.TryGetValue(name, out var s) && s) return s;
            var file = Resources.Load<TextAsset>("Art/" + name);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name }; // smaller copies as well: a seedling is drawn at a sixth of its size
            if (file) tex.LoadImage(file.bytes, true);
            else
            {
                Debug.LogWarning("There is no picture called " + name);
                tex.SetPixels32(new Color32[4]);
                tex.Apply(false, true);
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.mipMapBias = -0.5f;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 200, 0,
                SpriteMeshType.FullRect, Vector4.one * (border * 2));
            return sprites[name] = s;
        }

        /// <summary>Whether there is a picture of this name.</summary>
        public static bool Has(string name)
        {
            if (sprites.TryGetValue(name, out var s) && s || known.Contains(name)) return true;
            if (!Resources.Load<TextAsset>("Art/" + name)) return false;
            return known.Add(name);
        }

        /// <summary>Lets go of a large picture that is no longer shown.</summary>
        public static void Forget(string name)
        {
            if (!sprites.TryGetValue(name, out var s)) return;
            sprites.Remove(name);
            Object.Destroy(s.texture);
            Object.Destroy(s);
        }

        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Place(rt, x, y, w, h);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
        }

        public static Image Picture(Transform parent, string art, float x, float y, float w, float h, float border = 0, bool touch = false)
        {
            var img = Box(parent, art, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = Art(art, border);
            img.type = border > 0 ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = touch;
            return img;
        }

        public static Image Fill(Transform parent, Color colour, float x, float y, float w, float h, bool touch = false)
        {
            var img = Box(parent, "Fill", x, y, w, h).gameObject.AddComponent<Image>();
            img.color = colour;
            img.raycastTarget = touch;
            return img;
        }

        public static Text Write(Transform parent, Font font, int size, Color colour, TextAnchor anchor, float x, float y, float w, float h, string text = "")
        {
            var t = Box(parent, "Text", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = colour;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 0.92f;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        /// <summary>Gives writing a dark edge, so that it can be read over a painting.</summary>
        public static Text Edged(Text t, float strength = 0.9f)
        {
            var edge = t.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.1f, 0.06f, 0.04f, strength);
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        /// <summary>An unseen patch that can be pressed.</summary>
        public static Button Touch(Transform parent, float x, float y, float w, float h, UnityAction onClick)
        {
            var b = Fill(parent, Color.clear, x, y, w, h, true).gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(onClick);
            return b;
        }

        /// <summary>Writes one or two lines, broken near the middle so that no word is left alone on the second.</summary>
        public static void Balance(Text t, string words)
        {
            if (t.text.Replace('\n', ' ') == words) return;
            t.text = words;
            float wide = t.preferredWidth, room = t.rectTransform.sizeDelta.x;
            if (wide <= room || wide > room * 1.6f) return;
            int aim = Mathf.RoundToInt(words.Length * 0.56f), after = words.IndexOf(' ', aim), before = words.LastIndexOf(' ', aim);
            int at = after < 0 || aim - before < after - aim ? before : after;
            if (at > 0) t.text = words.Substring(0, at) + "\n" + words.Substring(at + 1);
        }

        public static PlateButton Button(Transform parent, float x, float y, float w, float h, int size, UnityAction onClick)
        {
            var img = Picture(parent, "btn_gold", x, y, w, h, 8, true);
            var b = img.gameObject.AddComponent<PlateButton>();
            b.Plate = img;
            b.Label = Write(img.transform, Roman, size, Ink, TextAnchor.MiddleCenter, 4, 0, w - 8, h);
            b.Button = img.gameObject.AddComponent<Button>();
            b.Button.targetGraphic = img;
            b.Button.navigation = new Navigation { mode = Navigation.Mode.None };
            var c = b.Button.colors;
            c.highlightedColor = new Color(1, 0.96f, 0.82f);
            c.pressedColor = new Color(0.82f, 0.74f, 0.6f);
            c.selectedColor = Color.white;
            c.disabledColor = Color.white;
            c.fadeDuration = 0.06f;
            b.Button.colors = c;
            b.Button.onClick.AddListener(onClick);
            return b;
        }
    }

    /// <summary>A bar that fills from the left.</summary>
    public sealed class Gauge
    {
        readonly RectTransform fill;
        readonly float x, y, w, h;

        public Gauge(Transform parent, Color colour, float x, float y, float w, float h)
        {
            Quill.Fill(parent, Quill.Ink, x, y, w, h);
            this.x = x + 2; this.y = y + 2; this.w = w - 4; this.h = h - 4;
            Quill.Fill(parent, new Color32(0xD8, 0xC2, 0x90, 255), this.x, this.y, this.w, this.h);
            fill = Quill.Fill(parent, colour, this.x, this.y, 0, this.h).rectTransform;
        }

        public float At(double v) => x + w * Mathf.Clamp01((float)v);
        public void Show(double v) => Quill.Place(fill, x, y, w * Mathf.Clamp01((float)v), h);
    }

    /// <summary>A button that is gilded when it can be used and plain when it cannot.</summary>
    public sealed class PlateButton : MonoBehaviour
    {
        public Image Plate;
        public Text Label;
        public Button Button;

        public void Set(string label, bool usable)
        {
            Label.text = label;
            if (Button.interactable == usable) return;
            Button.interactable = usable;
            Plate.sprite = Quill.Art(usable ? "btn_gold" : "btn_dim", 8);
            Label.color = usable ? Quill.Ink : Quill.FadedInk;
        }

        /// <summary>For one of a set: gilded when it is the chosen one, but always usable.</summary>
        public void Choose(string label, bool chosen)
        {
            Label.text = label;
            Plate.sprite = Quill.Art(chosen ? "btn_gold" : "btn_dim", 8);
        }
    }
}
