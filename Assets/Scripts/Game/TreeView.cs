using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// One plant as it stands in the glade: a painting for each age, which grows a little with every growth and shrinks when it is cut
    /// back, turns with the seasons, drops its leaves onto its own bare branches, and sways.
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
        readonly Material turn, frost;
        string shown = "";
        float height, wanted, fall, amount, pop, change = 1, sway, shine, snow;
        Color turned = Color.white;
        Image felled;
        float tipped = 2, tipTo, heir, aside, leant, leans;

        /// <summary>How tall the plant is drawn now.</summary>
        public float Height => height;
        public float Width => body.sizeDelta.x;
        public bool Here { get; private set; }
        /// <summary>Only just come up: a few needles or two leaves on a stem.</summary>
        public bool Seedling { get; private set; }

        public TreeView(Transform parent, float phase, bool mirror)
        {
            if (!leaves) leaves = Resources.Load<Shader>("Shaders/Leaves");
            Root = Quill.Box(parent, "Tree", 0, 0, 10, 10);
            Root.pivot = new Vector2(0.5f, 0);
            body = Quill.Box(Root, "Body", 0, 0, 10, 10);
            body.anchorMin = body.anchorMax = body.pivot = new Vector2(0.5f, 0);
            body.anchoredPosition = Vector2.zero;
            if (mirror) body.localScale = new Vector3(-1, 1, 1); // so that two of a kind do not look stamped
            halo = Quill.Picture(Root, "halo", 0, 0, 10, 10);
            halo.rectTransform.SetAsFirstSibling();
            halo.rectTransform.anchorMin = halo.rectTransform.anchorMax = new Vector2(0.5f, 0);
            old = Layer("Old");
            bare = Layer("Bare");
            green = Layer("Green");
            turn = new Material(leaves) { name = "Leaves" };
            turn.SetFloat("_Phase", phase);
            green.material = turn;
            frost = new Material(leaves) { name = "Bare" };
            frost.SetFloat("_Phase", phase);
            frost.SetFloat("_Crown", 0);
            bare.material = frost;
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
                case "juniper": return 0.56f;
                case "aspen": return 0.96f;
                case "lime": return 1.02f;
                case "maple": return 0.88f;
                case "spruce": return 1.08f;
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
                case "aspen": return new Color(0.92f, 0.72f, 0.16f);
                case "larch": return new Color(0.88f, 0.64f, 0.18f);
                case "lime": return new Color(0.88f, 0.76f, 0.24f);
                case "maple": return new Color(0.90f, 0.46f, 0.12f);
                default: return new Color(0.42f, 0.44f, 0.20f); // an alder lets its leaves fall while they are green
            }
        }

        static string PaintingOf(Plant p, Kind kind)
        {
            if (p.age == Kind.Sapling && p.Growths == 0) return kind.Evergreen ? "tree_sprout_needle" : "tree_sprout_leaf";
            return Portrait(p.kind, p.age);
        }

        public static string Portrait(int kind, int age)
        {
            string id = Kind.All[kind].Id;
            if (!Quill.Has("tree_" + id + "_mature")) id = id == "aspen" ? "birch" : "pine"; // until its own picture is painted
            return "tree_" + id + "_" + AgeIds[age];
        }

        /// <summary>Shows a plant of a wood, with all that hunger and frost have done to its leaves.</summary>
        public void Show(Wood w, int place, bool under, float season, float scale)
        {
            var p = w.At(place, under);
            bool shut = p.Here && !w.InLeaf(p);
            pale = p.Here && !under && w.Hungry ? Mathf.Clamp01(1 - w.FedAt(place) / (float)Mathf.Max(1, w.LeavesOf(p))) : 0;
            closed = !p.Here || !w.Cold || p.Kind.Evergreen ? 0 : shut ? 1 : 1 - w.OpenOf(p) / (float)Mathf.Max(1, w.LeavesOf(p));
            hangs = p.Here && w.Cold && !p.Kind.Evergreen && w.Season == Season.Autumn && !shut;
            black = p.Here && w.Cold && !p.Kind.Evergreen && w.Season == Season.Autumn && p.bare > w.S.day;
            Show(p, season, shut, scale);
        }
        /// <summary>The share of its leaves that hunger keeps pale, and that is still in the bud. Whether they hang on in autumn, and whether frost has killed them there.</summary>
        float pale, closed;
        bool hangs, black;

        /// <summary>Shows the plant as it is now. The season runs from 0, the first day of spring, to 4.</summary>
        public void Show(Plant p, float season, bool shut, float scale)
        {
            Here = p.Here;
            Seedling = p.Here && p.age == Kind.Sapling && p.Growths == 0;
            Root.gameObject.SetActive(p.Here);
            if (!p.Here) { shown = ""; height = heir = aside = 0; return; }
            var kind = p.Kind;
            string art = PaintingOf(p, kind);
            if (!Quill.Has(art)) art = Portrait(p.kind, Kind.Sapling);
            float from = Tall[p.age], to = p.age < Kind.Ancient ? Tall[p.age + 1] : from * 1.12f;
            leant = p.lean;
            wanted = (from + (to - from) * 0.42f * Mathf.Clamp01((p.Living - 4 * p.age) / (6f + 2 * p.age))) * TallOf(kind) * scale;
            if (Seedling) wanted = 58 * scale; // a seedling must show above the grass
            if (kind.UnderOnly && p.age < Kind.Mature) wanted *= 1.35f;
            if (art != shown)
            {
                if (shown == "") { height = Mathf.Max(heir, wanted * 0.25f); heir = 0; change = 1; old.enabled = false; green.color = bare.color = Color.white; }
                else // it has come of age: the old painting stays until the new one has come up over it
                {
                    bool leafless = bare.enabled && fall > 0.5f;
                    old.sprite = leafless ? bare.sprite : green.sprite;
                    old.material = leafless ? frost : turn;
                    old.enabled = true;
                    shine = 1; change = 0;
                }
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
            snow = Mathf.Clamp01((season - 2.9f) / 0.15f) * Mathf.Clamp01((3.98f - season) / 0.1f);
            if (kind.Evergreen)
            {
                fall = 0;
                amount = Seedling ? 0.6f : 0; // its first needles are painted as green as the grass, so they take the blue of the later ones
                turned = new Color(0.13f, 0.29f, 0.22f);
                Pale();
                return;
            }
            // Buds open over the first days of spring, or stay shut. Autumn colours come on, and the last leaves fall before winter.
            float open = shut ? 0 : Mathf.Clamp01((season - 0.05f) / 0.2f);
            if (season < 1)
            {
                turned = new Color(0.60f, 0.74f, 0.26f);
                amount = 0.75f * (1 - Mathf.Clamp01((season - 0.4f) / 0.6f));
                fall = 1 - open;
            }
            else if (season < 2) { amount = 0; fall = closed; }
            else
            {
                turned = AutumnOf(kind);
                amount = Mathf.Clamp01((season - 2.05f) / 0.45f);
                fall = Mathf.Clamp01((season - 2.45f) / 0.5f);
                if (hangs) fall = 0;
                else if (black) { turned = new Color(0.17f, 0.12f, 0.10f); amount = 1; fall = 0.35f; }
                else if (closed > 0) fall = 1;
            }
            if (season < 1 && closed > 0 && !shut) fall = Mathf.Max(fall, closed);
            if (season < 2) Pale();
            if (!hasBare) fall = 0; // a seedling is not drawn bare: it keeps its two leaves, withered, until spring
        }

        /// <summary>Leaves without food for their green stay the colour of straw.</summary>
        void Pale()
        {
            if (pale <= 0.05f || Seedling) return;
            turned = new Color(0.86f, 0.83f, 0.44f, 0.65f); // the alpha says how much lighter they are than the painting
            amount = pale;
        }

        /// <summary>
        /// The axe: the tree that stood here tips over beside whatever is shown next. heir is the height of the plant beneath
        /// it that takes its place, or 0, and aside is how far off that one stood.
        /// </summary>
        public void Topple(float side, float heir, float aside)
        {
            if (!Here) return;
            if (!felled)
            {
                felled = Quill.Box(Root.parent, "Felled", 0, 0, 10, 10).gameObject.AddComponent<Image>();
                felled.raycastTarget = false;
                felled.rectTransform.anchorMin = felled.rectTransform.anchorMax = Root.anchorMin;
                felled.rectTransform.pivot = new Vector2(0.5f, 0);
            }
            bool leafless = bare.enabled && fall > 0.5f;
            var rt = felled.rectTransform;
            rt.SetParent(Root.parent, false);
            rt.anchoredPosition = Root.anchoredPosition;
            rt.sizeDelta = body.sizeDelta;
            rt.localScale = body.localScale;
            felled.sprite = leafless ? bare.sprite : green.sprite;
            felled.material = new Material(leafless ? frost : turn);
            felled.enabled = true;
            tipped = 0;
            tipTo = side < 0 ? 86 : -86;
            this.heir = heir;
            this.aside = aside;
            shown = "";
        }

        void Tip(float dt)
        {
            if (tipped >= 2) return;
            tipped = Mathf.Min(2, tipped + dt * 1.1f);
            float down = Mathf.Clamp01(tipped);
            felled.rectTransform.localRotation = Quaternion.Euler(0, 0, tipTo * down * down * down); // slowly at first, like any tree
            felled.color = new Color(1, 1, 1, Mathf.Clamp01((1.7f - tipped) * 2));
            if (tipped >= 2) { felled.enabled = false; Object.Destroy(felled.material); }
        }

        /// <summary>Stands at its full height at once.</summary>
        public void Settle() => height = wanted;

        /// <summary>A small leap, when something in it has grown.</summary>
        public void Leap() => pop = 1;

        public void Frame(float dt, float wind)
        {
            Tip(dt);
            if (!Here) return;
            aside = Mathf.Abs(aside) < 0.5f ? 0 : aside * Mathf.Exp(-dt * 1.6f);
            body.anchoredPosition = new Vector2(aside, 0);
            leans += (leant - leans) * Mathf.Min(1, dt * 1.2f);
            body.localRotation = Quaternion.Euler(0, 0, -11 * leans);
            height += (wanted - height) * Mathf.Min(1, dt * (change < 1 ? 2.2f : 5));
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
                change = Mathf.Min(1, change + dt * 0.8f);
                old.color = new Color(1, 1, 1, Mathf.Clamp01(2 - 2 * change));
                green.color = bare.color = new Color(1, 1, 1, Mathf.Clamp01(2 * change));
                if (change >= 1) old.enabled = false;
            }
            float ease = Mathf.Min(1, dt * 2.5f);
            Slide("_Amount", amount, ease);
            Slide("_Fall", fall, ease);
            Slide("_Snow", snow, ease);
            frost.SetFloat("_Snow", turn.GetFloat("_Snow"));
            frost.SetFloat("_Sway", 0.5f * sway * wind * height / 300);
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
