using System;
using Fishing.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>Small helpers to put text, panels and buttons on the screen. Positions are in a picture of 1920 by 1080, from the anchor.</summary>
    public static class Ui
    {
        public static readonly Color Paper = new Color(0.93f, 0.92f, 0.87f), Quiet = new Color(0.93f, 0.92f, 0.87f, 0.62f), Dark = new Color(0.055f, 0.075f, 0.08f, 0.93f), Veil = new Color(0.03f, 0.045f, 0.05f, 0.55f), Row = new Color(1, 1, 1, 0.055f), Float = new Color(0.95f, 0.47f, 0.18f), Good = new Color(0.55f, 0.78f, 0.48f), Bad = new Color(0.90f, 0.32f, 0.22f), Gold = new Color(0.94f, 0.76f, 0.36f);
        /// <summary>One word at the lake, another at the tarn, and another at the river.</summary>
        public static string At(string lake, string tarn, string river) => Lake.Runs ? river : Lake.High ? tarn : lake;

        static Font plain, bold, slant; static Sprite round;

        public static Font Plain => plain != null ? plain : plain = Load("Barlow-Regular"); public static Font Bold => bold != null ? bold : bold = Load("Barlow-SemiBold"); public static Font Slant => slant != null ? slant : slant = Load("Barlow-Italic");
        static Font Load(string n) => Resources.Load<Font>("Fonts/" + n) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Sprite Round()
        {
            if (round != null) return round; const int n = 32; const float r = 7; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(0, Mathf.Max(r - x - 0.5f, x + 0.5f - n + r)), dy = Mathf.Max(0, Mathf.Max(r - y - 0.5f, y + 0.5f - n + r)); px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)); }
            t.SetPixels(px); t.Apply(); return round = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(9, 9, 9, 9));
        }

        public static RectTransform Screen(string name, int order)
        {
            var g = new GameObject(name); var c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1; g.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null) { var e = new GameObject("events"); e.AddComponent<EventSystem>(); e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions(); }
            return (RectTransform)g.transform;
        }

        /// <param name="a">Anchor and pivot at once: (0, 1) is the upper left.</param>
        public static RectTransform Place(GameObject g, Transform parent, Vector2 a, float x, float y, float w, float h)
        {
            var r = g.GetComponent<RectTransform>(); if (r == null) r = g.AddComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = a; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r;
        }

        public static Image Panel(Transform parent, Vector2 a, float x, float y, float w, float h, Color c, bool rounded = true)
        {
            var g = new GameObject("panel"); Place(g, parent, a, x, y, w, h); var i = g.AddComponent<Image>(); i.color = c; i.raycastTarget = false; if (rounded) { i.sprite = Round(); i.type = Image.Type.Sliced; } return i;
        }

        public static Text Label(Transform parent, Vector2 a, float x, float y, float w, float h, string text, int size, Color c, TextAnchor align = TextAnchor.UpperLeft, Font font = null)
        {
            var g = new GameObject("text"); Place(g, parent, a, x, y, w, h); var t = g.AddComponent<Text>(); t.font = font ?? Plain; t.fontSize = size; t.color = c; t.alignment = align; t.text = text; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.02f; return t;
        }

        public static Text Shadowed(Text t) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.75f); s.effectDistance = new Vector2(1.2f, -1.4f); return t; }

        public static Button Press(Transform parent, Vector2 a, float x, float y, float w, float h, string text, Action act, bool strong = false, bool can = true, int size = 20)
        {
            var i = Panel(parent, a, x, y, w, h, Color.white); i.raycastTarget = true; var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i; var c = b.colors; var back = strong ? new Color(0.78f, 0.36f, 0.12f, 1) : new Color(0.20f, 0.26f, 0.27f, 1);
            c.normalColor = back; c.highlightedColor = back * 1.22f; c.pressedColor = back * 0.85f; c.selectedColor = back; c.disabledColor = new Color(0.14f, 0.17f, 0.18f, 0.7f); c.fadeDuration = 0.06f; b.colors = c; b.interactable = can; b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => act()); Label(i.transform, new Vector2(0.5f, 0.5f), 0, 0, w - 12, h, text, size, can ? Paper : Quiet * new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, Bold); return b;
        }

        public static void Slide(Transform parent, float x, float y, float w, string name, float value, float lo, float hi, Action<float> act, Func<float, string> say)
        {
            var tl = new Vector2(0, 1); Label(parent, tl, x, y, 200, 28, name, 20, Paper); var shown = Label(parent, tl, x + w - 90, y, 90, 28, say(value), 20, Quiet, TextAnchor.UpperRight);
            var g = new GameObject("slide"); Place(g, parent, tl, x + 200, y - 2, w - 310, 26); var s = g.AddComponent<Slider>(); var hit = g.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var back = Panel(g.transform, new Vector2(0.5f, 0.5f), 0, 0, w - 310, 6, new Color(1, 1, 1, 0.16f)); var area = Place(new GameObject("area"), g.transform, new Vector2(0.5f, 0.5f), 0, 0, w - 330, 26); var knob = Panel(area, new Vector2(0.5f, 0.5f), 0, 0, 16, 26, Paper); knob.raycastTarget = true; knob.rectTransform.sizeDelta = new Vector2(16, 0);
            s.targetGraphic = knob; s.handleRect = knob.rectTransform; s.minValue = lo; s.maxValue = hi; s.value = value; s.navigation = new Navigation { mode = Navigation.Mode.None }; s.onValueChanged.AddListener(v => { act(v); shown.text = say(v); });
        }

        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var g = t.GetChild(i).gameObject; g.SetActive(false); UnityEngine.Object.Destroy(g); } }
    }

    /// <summary>Says weights and lengths in pounds and feet, or in kilograms and metres.</summary>
    public static class Units
    {
        /// <summary>A walk or a drive in words: "One and a half hours".</summary>
        public static string Hours(float h) { string[] n = { "No", "One", "Two", "Three", "Four", "Five" }; int whole = (int)(h + 0.01f); bool half = h - whole > 0.3f; return whole == 0 ? "Half an hour" : whole == 1 && !half ? "One hour" : $"{n[Mathf.Min(5, whole)]}{(half ? " and a half" : "")} hours"; }

        public static bool Metric;
        /// <summary>A number and its unit stay on one line.</summary>
        static string One(string s) => s.Replace(' ', '\u00A0');

        public static string Weight(float kg)
        {
            if (Metric) return One(kg < 1 ? $"{kg * 1000:0} g" : $"{kg:0.00} kg"); float oz = kg * 35.274f; if (oz < 0.05f) return One("under 0.1 oz"); if (oz < 15.95f) return One($"{oz:0.0} oz"); int lb = (int)(oz / 16); int left = (int)Math.Round(oz - lb * 16); if (left == 16) { lb++; left = 0; } return One(left == 0 ? $"{lb} lb" : $"{lb} lb {left} oz");
        }

        public static string Pull(float kg) => One(Metric ? $"{kg:0.0} kg" : $"{kg * 2.2046f:0.0} lb");
        public static string Size(float cm) => One(Metric ? $"{cm:0.0} cm" : $"{cm / 2.54f:0.0} in");
        public static string Far(float m) => One(Metric ? $"{m:0} m" : $"{m * 3.2808f:0} ft");
        public static string Deep(float m) { if (Metric) return One($"{m:0.00} m"); int i = Mathf.RoundToInt(m * 39.37f); return One(i < 12 ? $"{i} in" : i % 12 == 0 ? $"{i / 12} ft" : $"{i / 12} ft {i % 12} in"); }
        public static string Heat(float c) => Metric ? $"{c:0}°C" : $"{c * 1.8f + 32:0}°F";
        public static string Money(float d) => $"${d:0.00}";
    }
}
