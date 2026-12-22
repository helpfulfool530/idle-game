using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// One plant as it stands in the glade: a painting for each age, which grows a little with every growth, turns with the
    /// seasons, drops its leaves onto its own bare branches, and sways.
    /// </summary>
    public sealed class TreeView
    {
        static readonly float[] Tall = { 60, 138, 232, 318 };
        static readonly string[] AgeIds = { "sapling", "young", "mature", "ancient" };
        static Shader leaves;

        /// <summary>The foot of the trunk, in the picture's own space.</summary>
        public readonly RectTransform Root;
        readonly RectTransform body;
        readonly Image bare, green, old, halo;
        readonly Material turn;
        string shown = "";
        float height, wanted, fall, amount, pop, change = 1, sway, shine;
        Color turned = Color.white;

        /// <summary>How tall the plant is drawn now.</summary>
        public float Height => height;
        public float Width => body.sizeDelta.x;
        public bool Here { get; private set; }

        public TreeView(Transform parent, float phase)
        {
            if (!leaves) leaves = Resources.Load<Shader>("Shaders/Leaves");
            Root = Quill.Box(parent, "Tree", 0, 0, 10, 10);
            Root.pivot = new Vector2(0.5f, 0);
            body = Quill.Box(Root, "Body", 0, 0, 10, 10);
            body.anchorMin = body.anchorMax = body.pivot = new Vector2(0.5f, 0);
            body.anchoredPosition = Vector2.zero;
            halo = Quill.Picture(Root, "halo", 0, 0, 10, 10);
            halo.rectTransform.SetAsFirstSibling();
            halo.rectTransform.anchorMin = halo.rectTransform.anchorMax = new Vector2(0.5f, 0);
            old = Layer("Old");
            bare = Layer("Bare");
            green = Layer("Green");
            turn = new Material(leaves) { name = "Leaves" };
            turn.SetFloat("_Phase", phase);
            green.material = turn;
            Root.gameObject.SetActive(false);
        }

        Image Layer(string name)
        {
            var img = Quill.Box(body, name, 0, 0, 10, 10).gameObject.AddComponent<Image>();
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        static float TallOf(Kind kind)
        {
            switch (kind.Id)
            {
                case "pine": return 1.03f;
                case "birch": return 0.94f;
                case "hazel": return 0.44f;
                case "alder": return 0.86f;
                case "oak": return 0.92f;
                case "rowan": return 0.72f;
                case "willow": return 0.80f;
                case "yew": return 0.60f;
                default: return 1;
            }
        }

        static Color AutumnOf(Kind kind)
        {
            switch (kind.Id)
            {
                case "birch": return new Color(0.88f, 0.70f, 0.16f);
                case "hazel": return new Color(0.82f, 0.68f, 0.24f);
                case "oak": return new Color(0.70f, 0.44f, 0.16f);
                case "rowan": return new Color(0.78f, 0.27f, 0.14f);
                case "willow": return new Color(0.82f, 0.74f, 0.34f);
                case "beech": return new Color(0.76f, 0.40f, 0.14f);
                default: return new Color(0.42f, 0.44f, 0.20f); // an alder lets its leaves fall while they are green
            }
        }

        static string PaintingOf(Plant p, Kind kind)
        {
            if (p.age == Kind.Sapling && p.Growths == 0) return kind.Id == "pine" || kind.Id == "yew" ? "tree_sprout_needle" : "tree_sprout_leaf";
            return "tree_" + kind.Id + "_" + AgeIds[p.age];
        }

        public static string Portrait(int kind, int age) => "tree_" + Kind.All[kind].Id + "_" + AgeIds[age];

        /// <summary>Shows the plant as it is now. The season runs from 0, the first day of spring, to 4.</summary>
        public void Show(Plant p, float season, bool shut, float scale)
        {
            Here = p.Here;
            Root.gameObject.SetActive(p.Here);
            if (!p.Here) { shown = ""; height = 0; return; }
            var kind = p.Kind;
            string art = PaintingOf(p, kind);
            if (!Quill.Has(art)) art = "tree_" + kind.Id + "_sapling";
            float from = Tall[p.age], to = p.age < Kind.Ancient ? Tall[p.age + 1] : from * 1.12f;
            int first = Wood.AgeAt[p.age], next = p.age < Kind.Ancient ? Wood.AgeAt[p.age + 1] : Wood.MostGrowths;
            wanted = (from + (to - from) * 0.42f * (p.Growths - first) / Mathf.Max(1, next - first)) * TallOf(kind) * scale;
            if (p.age == Kind.Sapling && p.Growths == 0) wanted = 58 * scale; // a seedling must show above the grass
            if (kind.UnderOnly && p.age < Kind.Mature) wanted *= 1.35f;
            if (art != shown)
            {
                if (shown == "") height = wanted * 0.25f;
                else { shine = 1; old.sprite = green.sprite; old.enabled = true; change = 0; } // it has come of age
                shown = art;
                green.sprite = Quill.Art(art);
                green.enabled = true;
                string winter = art + "_bare";
                bool has = !kind.Evergreen && Quill.Has(winter);
                bare.enabled = has;
                if (has) bare.sprite = Quill.Art(winter);
                pop = 1;
            }
            Turning(kind, season, shut, bare.enabled);
        }

        void Turning(Kind kind, float season, bool shut, bool hasBare)
        {
            sway = kind.Evergreen ? 1.2f : 1.8f;
            if (kind.Evergreen) { fall = amount = 0; return; }
            // Buds open over the first days of spring, or stay shut. Autumn colours come on, and the last leaves fall before winter.
            float open = shut ? 0 : Mathf.Clamp01((season - 0.05f) / 0.2f);
            if (season < 1)
            {
                turned = new Color(0.60f, 0.74f, 0.26f);
                amount = 0.75f * (1 - Mathf.Clamp01((season - 0.4f) / 0.6f));
                fall = 1 - open;
            }
            else if (season < 2) { amount = 0; fall = 0; }
            else
            {
                turned = AutumnOf(kind);
                amount = Mathf.Clamp01((season - 2.05f) / 0.45f);
                fall = Mathf.Clamp01((season - 2.45f) / 0.5f);
            }
            if (!hasBare) fall *= 0.55f; // a seedling is not drawn bare, so it keeps a few
        }

        /// <summary>A small leap, when something in it has grown.</summary>
        public void Leap() => pop = 1;

        public void Frame(float dt, float wind)
        {
            if (!Here) return;
            height += (wanted - height) * Mathf.Min(1, dt * 5);
            pop = Mathf.Max(0, pop - dt * 2.2f);
            var sprite = green.sprite;
            float wide = sprite ? height * sprite.rect.width / sprite.rect.height : height;
            float leap = 1 + 0.09f * Mathf.Sin(pop * Mathf.PI);
            body.sizeDelta = new Vector2(wide * (2 - leap), height * leap);
            shine = Mathf.Max(0, shine - dt * 0.8f);
            halo.enabled = shine > 0;
            halo.color = new Color(1, 1, 1, Mathf.Sin(shine * Mathf.PI));
            halo.rectTransform.anchoredPosition = new Vector2(0, height * 0.55f);
            halo.rectTransform.sizeDelta = Vector2.one * height * 1.7f;
            if (change < 1)
            {
                change = Mathf.Min(1, change + dt * 1.6f);
                old.color = new Color(1, 1, 1, 1 - change);
                if (change >= 1) old.enabled = false;
            }
            float ease = Mathf.Min(1, dt * 2.5f);
            Slide("_Amount", amount, ease);
            Slide("_Fall", fall, ease);
            turn.SetColor("_Turn", Color.Lerp(turn.GetColor("_Turn"), turned, ease));
            turn.SetFloat("_Sway", sway * wind * height / 300);
        }

        void Slide(string name, float to, float ease)
        {
            float now = turn.GetFloat(name);
            turn.SetFloat(name, Mathf.Abs(to - now) < 0.002f ? to : now + (to - now) * ease);
        }
    }
}
