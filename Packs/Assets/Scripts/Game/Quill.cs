using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>
    /// Builds interface pieces in code. Positions are in page units: a page of 1600 by 900,
    /// measured from the top left of the parent, y downward.
    /// </summary>
    public static class Quill
    {
        public static readonly Color Ink = new Color32(0x2A, 0x1A, 0x10, 255);
        public static readonly Color FadedInk = new Color32(0x5E, 0x45, 0x30, 255);
        public static readonly Color Rubric = new Color32(0x9C, 0x26, 0x20, 255);
        public static readonly Color Cream = new Color32(0xFB, 0xF0, 0xD2, 255);
        public static readonly Color Gold = new Color32(0xF7, 0xDC, 0x8A, 255);
        public static readonly Color Green = new Color32(0x3A, 0x7A, 0x48, 255);
        public static readonly Color Blue = new Color32(0x27, 0x44, 0x8C, 255);

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly HashSet<string> missing = new HashSet<string>();
        static Font uncial, roman, italic;

        public static Font Uncial => uncial ? uncial : uncial = Resources.Load<Font>("Fonts/UncialAntiqua");
        public static Font Roman => roman ? roman : roman = Resources.Load<Font>("Fonts/SilvaeRoman");
        public static Font Italic => italic ? italic : italic = Resources.Load<Font>("Fonts/SilvaeItalic");

        public static bool Has(string name)
        {
            if (sprites.ContainsKey(name)) return true;
            if (missing.Contains(name)) return false;
            if (Load(name, 0)) return true;
            missing.Add(name);
            return false;
        }

        public static Sprite Art(string name, float border = 0)
        {
            if (sprites.TryGetValue(name, out var s) && s) return s;
            s = Load(name, border);
            if (!s) Debug.LogWarning("No picture called " + name);
            return s;
        }

        static Sprite Load(string name, float border)
        {
            var file = Resources.Load<TextAsset>("Art/" + name);
            if (!file) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = name };
            tex.LoadImage(file.bytes, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Resources.UnloadAsset(file);
            return sprites[name] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 200, 0,
                SpriteMeshType.FullRect, Vector4.one * (border * 2));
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
            img.preserveAspect = border <= 0;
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

        public static string Red(string words) => "<color=#9C2620>" + words + "</color>";
        static readonly string[] roleInk = { "#9C2620", "#27448C", "#2F6A3C", "#6A3F82" };
        public static string Tint(string words, Role role) => "<color=" + roleInk[(int)role] + ">" + words + "</color>";
        public static string Faded(string words) => "<color=#5E4530>" + words + "</color>";
        public static string Greened(string words) => "<color=#2F6A3C>" + words + "</color>";
    }

    /// <summary>A bar that fills from the left.</summary>
    public sealed class Gauge
    {
        public readonly GameObject Root;
        readonly RectTransform fill;
        readonly Image ink;
        readonly float w, h;

        public Gauge(Transform parent, Color colour, float x, float y, float w, float h)
        {
            var back = Quill.Fill(parent, Quill.Ink, x, y, w, h);
            Root = back.gameObject;
            this.w = w - 4; this.h = h - 4;
            Quill.Fill(back.transform, new Color32(0xD8, 0xC2, 0x90, 255), 2, 2, this.w, this.h);
            ink = Quill.Fill(back.transform, colour, 2, 2, 0, this.h);
            fill = ink.rectTransform;
        }

        public void Tint(Color c) => ink.color = c;
        public void Show(double v) => Quill.Place(fill, 2, 2, w * Mathf.Clamp01((float)v), h);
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
