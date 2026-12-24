using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The page that everything is laid out on: a wide spread of 1600 by 900, or an upright page for a phone, 720 across and as tall as the window.</summary>
    public static class Sheet
    {
        const float Across = 720, Least = 1060, Most = 1640;

        public static bool Tall { get; private set; }
        public static float W { get; private set; } = 1600;
        public static float H { get; private set; } = 900;

        static bool TallNow => Screen.width < Screen.height * 0.9f;
        static float HNow => TallNow ? Mathf.Clamp(Mathf.Round(Across * Screen.height / Mathf.Max(1, Screen.width)), Least, Most) : 900;

        /// <summary>Whether the window has become so different that everything must be laid out again. A phone's address bar comes and goes, and such a small change only scales the page.</summary>
        public static bool Misfits => Screen.width > 0 && Screen.height > 0 && (TallNow != Tall || Mathf.Abs(HNow - H) >= 24);

        /// <summary>Fits the page to the window. Everything must be laid out right after it.</summary>
        public static void Fit()
        {
            Tall = TallNow;
            W = Tall ? Across : 1600;
            H = HNow;
        }

        /// <summary>How far a finger may slip, in pixels, before a press becomes a drag.</summary>
        public static int Slip => Mathf.Max(10, Mathf.RoundToInt(18 * Mathf.Min(Screen.width / W, Screen.height / H)));
    }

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

        /// <summary>What is shown until a picture is painted. An entry does nothing once its own picture is there.</summary>
        static readonly Dictionary<string, string> StandIns = new Dictionary<string, string>
        {
            { "card_purse", "card_worms" }, { "card_bell", "card_owl" }, { "card_clearing", "card_try_empty" }, { "card_bright", "card_waxed_leaves" },
            { "card_wet", "card_try_water" }, { "card_stock", "card_slow_heart" }, { "card_soil", "card_moss" }, { "card_gifts", "card_early_leaves" },
            { "card_bark", "card_stout_trunk" }, { "card_fellowship", "card_bluebells" }, { "card_hares", "card_ferns" },
            { "card_try_narrow", "card_waxed_leaves" }, { "card_try_cover", "card_moss" }, { "card_try_juniper", "card_try_pine" }, { "card_try_hazel", "card_ferns" },
            { "card_try_lean", "card_tall_trunk" }, { "card_try_fell", "card_beetles" }, { "card_try_raise", "card_high_branches" }, { "card_try_beech", "card_slow_heart" },
            { "tree_juniper_sapling", "tree_yew_sapling" }, { "tree_juniper_young", "tree_yew_young" }, { "tree_juniper_mature", "tree_yew_mature" }, { "tree_juniper_ancient", "tree_yew_ancient" },
        };

        /// <summary>Ornaments are drawn by Tools/art, and pictures are painted by FLUX and picked in Tools/art/flux.</summary>
        public static Sprite Art(string name, float border = 0)
        {
            if (sprites.TryGetValue(name, out var s) && s) return s;
            var file = Resources.Load<TextAsset>("Art/" + name);
            if (!file && StandIns.TryGetValue(name, out var other)) return Art(other);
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
            if (!Resources.Load<TextAsset>("Art/" + name)) return StandIns.TryGetValue(name, out var other) && Has(other);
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

        /// <summary>Writes one line that must fit: a long one is written smaller, and is never broken or cut off.</summary>
        public static void Snug(Text t, string words, int size)
        {
            if (t.text == words && t.fontSize <= size) return;
            t.text = words;
            t.fontSize = size;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float room = t.rectTransform.rect.width - 2;
            while (room > 0 && t.fontSize > 10 && t.preferredWidth > room) t.fontSize--;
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

        /// <summary>A window that a finger or a wheel can move over something taller than it. Returns what moves.</summary>
        public static RectTransform Scroll(Transform parent, float x, float y, float w, float h, float tall)
        {
            var window = Fill(parent, Color.clear, x, y, w, h, true).rectTransform;
            window.gameObject.AddComponent<RectMask2D>();
            var inner = Box(window, "Scroll", 0, 0, w, Mathf.Max(h, tall));
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = inner;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;
            var bar = Fill(parent, new Color(0.3f, 0.18f, 0.08f, 0.12f), x + w + 3, y, 6, h).gameObject.AddComponent<Scrollbar>();
            var thumb = Fill(bar.transform, new Color(0.3f, 0.18f, 0.08f, 0.5f), 0, 0, 6, h);
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None;
            bar.handleRect = thumb.rectTransform;
            thumb.rectTransform.offsetMin = thumb.rectTransform.offsetMax = Vector2.zero;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return inner;
        }

        /// <summary>Makes a scrolling page as tall as what is on it now, and goes back to its top.</summary>
        public static void Unroll(RectTransform inner, float tall)
        {
            var window = (RectTransform)inner.parent;
            Place(inner, 0, 0, window.sizeDelta.x, Mathf.Max(window.sizeDelta.y, tall));
            window.GetComponent<ScrollRect>().StopMovement();
        }

        public static PlateButton Button(Transform parent, float x, float y, float w, float h, int size, UnityAction onClick)
        {
            var img = Picture(parent, "btn_gold", x, y, w, h, 8, true);
            var b = img.gameObject.AddComponent<PlateButton>();
            b.Plate = img;
            b.Size = size;
            b.Label = Write(img.transform, Roman, size, Ink, TextAnchor.MiddleCenter, 4, 0, w - 8, h);
            var at = b.Label.rectTransform; // the words stay in the middle when the button changes its size
            at.anchorMin = Vector2.zero; at.anchorMax = Vector2.one;
            at.offsetMin = new Vector2(4, 0); at.offsetMax = new Vector2(-4, 0);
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
        public int Size;

        public void Set(string label, bool usable)
        {
            if (label.IndexOf('\n') < 0) { Label.text = label; Label.fontSize = Size; }
            else Quill.Snug(Label, label, Size); // lines that were broken on purpose are not broken again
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
