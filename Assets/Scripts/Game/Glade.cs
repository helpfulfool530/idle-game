using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// The wide picture of the whole wood: seven places side by side under one sky, with the earth cut away so that
    /// water and roots can be seen. Light comes down, and sugar rises from every crown that catches it.
    /// </summary>
    public sealed class Glade
    {
        /// <summary>The picture inside its frame, in page units.</summary>
        public const float X = 86, Y = 116, W = 1428, H = 502;
        /// <summary>How far down the picture the ground lies.</summary>
        const float Turf = 372, Deep = H - Turf;
        const float Step = W / Wood.Places;
        static readonly string[] Seasons = { "spring", "summer", "autumn", "winter" };

        /// <summary>Something that rises, or flies to the count of sugar.</summary>
        sealed class Mote
        {
            public RectTransform Rect;
            public Graphic Look;
            public Text Words;
            public Vector2 A, B, C;
            public float T = 1, Span = 1, Wait;
        }

        /// <summary>Everything that is drawn at one of the seven places.</summary>
        sealed class Spot
        {
            public TreeView Tree, Under;
            public RectTransform Roots, UnderRoots;
            public Image RootsLook, UnderRootsLook, Humus, Beam, Shade, Log, Mark, Tap, Cover, Needles, Wild;
            public Text Name, UnderName;
            public PlateButton Clear;
            public Image Need, NeedLook, UnderNeed, UnderNeedLook;
            public float Level, Drawn, Light, Lies, Wilds;
        }

        readonly Book book;
        readonly RectTransform picture, sunRays, rain, snow;
        readonly Image land, coming, earth, frozen, dusk, glow;
        readonly RectTransform[] clouds = new RectTransform[5];
        readonly CanvasGroup cloudLayer, rainLayer, snowLayer;
        readonly RectTransform sun, seedlings;
        readonly RectTransform[] homes = new RectTransform[Wood.Places];
        readonly RectTransform beneath;
        readonly Material frost;
        readonly Spot[] spots = new Spot[Wood.Places];
        readonly Image[] backBeams = new Image[Wood.Places];
        readonly List<Mote> motes = new List<Mote>();
        readonly Dictionary<int, List<Image>> friends = new Dictionary<int, List<Image>>();
        readonly InkGraphic threads, water;
        readonly HashSet<string> held = new HashSet<string>();
        static readonly float[] Across = Enumerable.Range(0, 113).Select(i => W * i / 112).ToArray();
        float drift, heat, sunLift, mist, glare;

        // On an upright page the picture is wider than its window, and moves along behind it.
        readonly Reel reel;
        readonly float scale = 1, seen = W, big = 1; // big is how much larger the writing is
        float aim = float.NaN;
        /// <summary>How much of the picture lies to the left of the window, in the picture's own units.</summary>
        float Left => reel ? W / 2 - picture.anchoredPosition.x / scale : 0;
        // On a wide page the picture is looked at from nearer by while the wood is small, and the view widens as it grows.
        float zoom = 1;
        /// <summary>How much smaller the writing and the sky are made, so that they stay as they are when the picture comes nearer.</summary>
        float Small => 1 / zoom;
        /// <summary>The first and the last row of the picture that can be seen. Nearer by, a little less of the sky shows, and less of the deep soil.</summary>
        float Top => Turf - (Turf - 0.1f * H * (zoom - 1)) * Small;
        float Foot => Top + H * Small;
        Vector2 SunAt => reel ? new Vector2(Left + seen - 150, 30) : new Vector2(W / 2 + (W / 2 - 150) * Small, -Top);

        static float Middle(int place) => Step * (place + 0.5f);
        static bool Back(int place) => place % 2 == 0;
        static float FootY(int place) => Turf + (Back(place) ? 2 : 10);
        /// <summary>What grows beneath a tree stands a little nearer, and to one side.</summary>
        static float UnderX(int place) => Middle(place) + (place < Wood.Places / 2 + (Back(place) ? 1 : 0) ? 62 : -62);

        /// <summary>The whole picture in its frame, or as much of it as fits into a window that is given.</summary>
        public Glade(Book book, Transform parent, float x = X, float y = Y, float w = W, float h = H)
        {
            this.book = book;
            var window = Quill.Box(parent, "Glade", x, y, w, h);
            window.gameObject.AddComponent<RectMask2D>();
            picture = Quill.Box(window, "Picture", 0, 0, W, H);
            if (w != W)
            {
                scale = h / H;
                seen = w / scale;
                big = Mathf.Clamp(1.25f / scale, 1, 1.5f);
                var frame = Quill.Fill(parent, Quill.Ink, x - 5, y - 5, w + 10, h + 10);
                Quill.Fill(frame.transform, new Color32(0xD9, 0xA8, 0x3A, 255), 1, 1, w + 8, h + 8);
                frame.transform.SetSiblingIndex(window.GetSiblingIndex());
                picture.localScale = new Vector3(scale, scale, 1);
                picture.anchoredPosition = new Vector2(W * scale / 2, -h / 2);
                window.gameObject.AddComponent<Image>().color = Color.clear; // so that a finger can take hold of it
                reel = window.gameObject.AddComponent<Reel>();
                reel.viewport = window;
                reel.content = picture;
                reel.vertical = false;
                reel.scrollSensitivity = 60;
                reel.movementType = ScrollRect.MovementType.Clamped;
            }
            float landTall = W * 640 / 1536;
            land = Quill.Fill(picture, Color.white, 0, -26, W, landTall);
            coming = Quill.Fill(picture, Color.clear, 0, -26, W, landTall);

            sun = Quill.Box(picture, "Sun", W - 150, 18, 118, 118);
            glow = Quill.Picture(sun, "glow", -150, -150, 418, 418);
            sunRays = Quill.Picture(sun, "sun_rays", 0, 0, 118, 118).rectTransform;
            Quill.Picture(sun, "sun_face", 0, 0, 118, 118);
            var veil = Holder("Clouds");
            cloudLayer = veil.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < clouds.Length; i++)
            {
                float size = 1.2f - 0.13f * i;
                clouds[i] = Quill.Picture(veil, "cloud", 0, 14 + i * 41 % 96, 190 * size, 92 * size).rectTransform;
            }
            rain = Falling("Rain", m =>
            {
                for (int i = 0; i < 240; i++) { var at = Scatter(i); m.Line(at, at + new Pt(-7, -24), 1.7f, new Ink(0xCFE2F5, 0.75f)); }
            });
            rainLayer = rain.parent.GetComponent<CanvasGroup>();
            snow = Falling("Snow", m =>
            {
                for (int i = 0; i < 260; i++) m.Dot(Scatter(i), 1.5f + 2f * (i * 0.37f % 1), new Ink(0xFFFFFF, 0.9f), false, 8);
            });
            snowLayer = snow.parent.GetComponent<CanvasGroup>();

            // The land lies in a pale haze, so that the trees stand out before it, and the light falls behind them.
            var air = Quill.Fill(picture, new Color(0.97f, 0.95f, 0.86f, 0.3f), 0, 226, W, Turf - 226 + 30);
            air.sprite = Haze();
            var back = Holder("Light");
            for (int i = 0; i < spots.Length; i++) backBeams[i] = Beam(back, i);
            var old = Holder("Old trees");

            // Trees at the back stand a little higher and are painted first.
            var far = Holder("Far trees");
            var near = Holder("Near trees");
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i] = new Spot();
                s.Tree = new TreeView(Back(i) ? far : near, i * 1.7f, i % 2 == 1);
                homes[i] = Back(i) ? far : near;
                string giant = "tree_" + new[] { "oak", "beech", "yew" }[i % 3] + "_ancient";
                s.Wild = Quill.Picture(old, giant, Middle(i) - 150, Turf - 296, 300, 300);
                s.Wild.preserveAspect = true;
                s.Wild.color = Color.clear;
            }
            beneath = Holder("Trees beneath"); // nearer still, but the same grass hides their feet
            for (int i = 0; i < spots.Length; i++)
            {
                spots[i].Under = new TreeView(beneath, i * 2.3f + 5, i % 4 < 2);
            }

            frost = new Material(Resources.Load<Shader>("Shaders/Leaves")) { name = "Snow on logs" };
            frost.SetFloat("_Crown", 0);
            var cut = Holder("Earth");
            float earthTall = W * 456 / 1536 * 0.62f; // the soil begins 72 rows down, and the grass above it hides the feet of the trees
            earth = Quill.Fill(cut, Color.white, 0, Turf - 36, W, earthTall);
            frozen = Quill.Fill(cut, Color.clear, 0, Turf - 36, W, earthTall);
            for (int i = 0; i < spots.Length; i++) spots[i].Humus = Quill.Picture(cut, "humus", Step * i - 34, Turf + 12, Step + 68, 76);
            water = InkOn(Holder("Water"));
            water.Paint(Water);
            var ground = Holder("Roots");
            threads = InkOn(ground);
            threads.Paint(Threads);
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                s.UnderRootsLook = Quill.Fill(ground, Color.white, UnderX(i) - 30, FootY(i) + 12, 60, 40);
                s.UnderRoots = s.UnderRootsLook.rectTransform;
                s.RootsLook = Quill.Fill(ground, Color.white, Middle(i) - 50, FootY(i) + 2, 100, 60);
                s.Roots = s.RootsLook.rectTransform;
                s.Tap = Quill.Fill(ground, new Color(0.42f, 0.27f, 0.15f), Middle(i) - 3, FootY(i) + 10, 6, H - FootY(i) - 10);
                if (Quill.Has("thing_taproot"))
                {
                    s.Tap.sprite = Quill.Art("thing_taproot");
                    s.Tap.color = Color.white;
                    float tall = H - FootY(i) - 6, wide = tall * s.Tap.sprite.rect.width / s.Tap.sprite.rect.height;
                    Quill.Place(s.Tap.rectTransform, Middle(i) - wide / 2, FootY(i) + 6, wide, tall);
                }
                s.Cover = Quill.Fill(ground, new Color(0.34f, 0.28f, 0.12f, 0.9f), Step * i - 6, Turf - 10, Step + 12, 26);
                if (Quill.Has("thing_cover")) { s.Cover.sprite = Quill.Art("thing_cover"); s.Cover.color = Color.white; }
                s.Needles = Quill.Fill(ground, new Color(0.42f, 0.24f, 0.12f, 0.9f), Step * i - 6, Turf - 6, Step + 12, 26);
                if (Quill.Has("thing_needles")) { s.Needles.sprite = Quill.Art("thing_needles"); s.Needles.color = Color.white; }
                s.Shade = Quill.Picture(ground, "shade", Middle(i) - 60, FootY(i) - 9, 120, 20);
                s.Log = Quill.Picture(ground, "thing_log", Middle(i) - 90, Turf - 31, 108, 44);
                s.Log.material = frost;
            }

            seedlings = Holder("Seedlings");
            var low = Holder("Beneath");
            BindFriends(low, ground);

            var light = Holder("Light");
            for (int i = 0; i < spots.Length; i++) spots[i].Beam = Beam(light, i);
            dusk = Quill.Fill(light, Color.clear, 0, 0, W, H);

            var labels = Holder("Labels");
            labels.gameObject.AddComponent<GraphicRaycaster>(); // a canvas within a canvas hears no presses without its own
            for (int i = 0; i < spots.Length; i++) BindLabels(labels, i);
            var flow = Holder("Flow");
            for (int i = 0; i < 40; i++) motes.Add(NewMote(flow, i < 22));
        }

        static Image Beam(RectTransform on, int i)
        {
            var beam = Quill.Picture(on, "ray", Step * i - 14, -20, Step + 28, Turf + 26);
            beam.color = Color.clear;
            return beam;
        }

        /// <summary>White, clear at the top and full from a quarter of the way down.</summary>
        static Sprite Haze()
        {
            const int Tall = 64;
            var tex = new Texture2D(1, Tall, TextureFormat.RGBA32, false) { name = "haze", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Tall; y++) tex.SetPixel(0, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (Tall - y) / (Tall * 0.28f))));
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 1, Tall), new Vector2(0.5f, 0.5f));
        }

        static Pt Scatter(int i) => new Pt(W * (i * 0.618034f % 1), H * (i * 0.754878f % 1));

        // ---------- making it ----------

        /// <summary>Each layer has its own canvas, so that moving one never rebuilds the others.</summary>
        RectTransform Holder(string name)
        {
            var rt = Quill.Box(picture, name, 0, 0, W, H);
            var c = rt.gameObject.AddComponent<Canvas>();
            c.overrideSorting = false;
            return rt;
        }

        static InkGraphic InkOn(RectTransform parent)
        {
            var rt = new GameObject("Ink", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(W * 2, H * 2); // generous, so masking never drops it early
            rt.anchoredPosition = Vector2.zero;
            var g = rt.gameObject.AddComponent<InkGraphic>();
            g.raycastTarget = false;
            return g;
        }

        /// <summary>Two copies of a drawing, one above the other, that pass without end.</summary>
        RectTransform Falling(string name, Action<InkMesh> paint)
        {
            var layer = Holder(name);
            layer.gameObject.AddComponent<CanvasGroup>();
            var moving = Quill.Box(layer, "Moving", 0, 0, W, H);
            for (int i = 0; i < 2; i++)
            {
                var g = InkOn(moving);
                g.rectTransform.anchoredPosition = new Vector2(0, i * H);
                g.Paint(paint);
            }
            return moving;
        }

        /// <summary>One water table under the whole wood. It sinks where thirsty roots drink.</summary>
        void Water(InkMesh m)
        {
            Pt[] Surface(float down) => Array.ConvertAll(Across, x =>
            {
                float at = Mathf.Clamp(x / Step - 0.5f, 0, spots.Length - 1);
                int i = Mathf.Min((int)at, spots.Length - 2);
                float level = Mathf.Lerp(spots[i].Level, spots[i + 1].Level, Mathf.SmoothStep(0, 1, at - i));
                return new Pt(x, level * (1 - down) + 2.2f * Mathf.Sin(x * 0.045f + down * 9) + 1.2f * Mathf.Sin(x * 0.103f));
            });
            var top = Surface(0);
            m.Band(top, Array.ConvertAll(top, p => new Pt(p.X, -4)), new Ink(0x4F86B8, 0.62f), new Ink(0x1F3F73, 0.78f));
            var names = new List<Rect>();
            foreach (var s in spots)
                foreach (var t in new[] { s.Name, s.UnderName })
                    if (t.text.Length > 0)
                    {
                        var size = new Vector2(t.preferredWidth + 16, t.fontSize + 4) * Small;
                        names.Add(new Rect(t.rectTransform.anchoredPosition + new Vector2(0, H) - size / 2, size));
                    }
            Glint(m, top, 1.1f, new Ink(0xDCEBF7, 0.75f), names);
            Glint(m, Surface(0.3f), 0.6f, new Ink(0xDCEBF7, 0.28f), names);
            Glint(m, Surface(0.6f), 0.6f, new Ink(0xDCEBF7, 0.2f), names);
        }

        /// <summary>A bright line on the water. It stops short of the names, which it would otherwise strike through.</summary>
        static void Glint(InkMesh m, Pt[] path, float half, Ink ink, List<Rect> names)
        {
            var run = new List<Pt>();
            for (int i = 0; i <= path.Length; i++)
            {
                if (i < path.Length && !names.Exists(n => n.Contains(new Vector2(path[i].X, path[i].Y)))) { run.Add(path[i]); continue; }
                if (run.Count > 1) m.Stroke(run.ToArray(), _ => half, ink);
                run.Clear();
            }
        }

        /// <summary>Which places are joined to the threads. A friend of the wood joins them all.</summary>
        readonly bool[] joined = new bool[Wood.Places];

        void Join(Wood w)
        {
            bool all = w.S.friends.Contains(Friend.Fungus), any = false, changed = false;
            for (int i = 0; i < joined.Length; i++)
            {
                bool now = all || w.S.places[i].threads;
                changed |= now != joined[i];
                any |= joined[i] = now;
            }
            threads.enabled = any;
            if (changed) threads.SetVerticesDirty();
        }

        void Threads(InkMesh m)
        {
            // From the bottom left. Fine white threads that wander from root to root, wherever a tree is joined to them, and one or two in between.
            int first = Array.IndexOf(joined, true), last = Array.LastIndexOf(joined, true);
            if (first < 0) return;
            for (int k = 0; k < 5; k++)
            {
                var line = new List<Pt>();
                float y = Deep - 16 - k * 9f; // in the soil, above the water
                for (int i = 0; i <= 84; i++)
                {
                    float x = W * i / 84f;
                    line.Add(new Pt(x, y + 6 * Mathf.Sin(x * 0.021f + k * 1.9f) + 3 * Mathf.Sin(x * 0.057f + k * 4.1f)));
                }
                for (int p = first; p <= last; p++) // twelve steps to each place
                    if (joined[p] || k < 2) m.Stroke(line.GetRange(p * 12, 13).ToArray(), s => joined[p] ? 0.8f : 0.6f, new Ink(0xF6F0E0, joined[p] ? 0.5f : 0.3f));
                for (int i = 3 + k; i < 84; i += joined[i / 12] ? 4 : 7)
                {
                    if (!joined[i / 12]) continue;
                    var at = line[i];
                    m.Line(at, at + new Pt(7 + k % 3 * 4, i % 2 == 0 ? 7 : -7), 0.8f, new Ink(0xF6F0E0, 0.4f));
                }
            }
        }

        void BindLabels(Transform parent, int i)
        {
            var s = spots[i];
            float mid = Middle(i);
            s.Mark = Quill.Fill(parent, Quill.Gold, Step * i + 10, H - 7, Step - 20, 4);
            s.Name = Quill.Edged(Quill.Write(parent, Quill.Roman, Mathf.RoundToInt(21 * big), Quill.Cream, TextAnchor.MiddleCenter, Step * i, H - 8 - 26 * big, Step, 26 * big));
            s.UnderName = Quill.Edged(Quill.Write(parent, Quill.Italic, Mathf.RoundToInt(18 * big), Quill.Cream, TextAnchor.MiddleCenter, Step * i, H - 8 - 48 * big, Step, 24 * big));
            Quill.Touch(parent, Step * i, 0, Step, H, () => book.Choose(i, false));
            Quill.Touch(parent, UnderX(i) - 42, FootY(i) - 78, 84, 108, () => book.Choose(i, spots[i].Tree.Here && !(book.Chosen == i && book.ChosenUnder)));
            s.Clear = Quill.Button(parent, mid - 66 * big, Turf - 14 - 44 * big, 132 * big, 44 * big, Mathf.RoundToInt(20 * big), () => book.PressPlace(i));
            s.Need = Badge(parent, Step * i + 12, H - 52 - 26 * big, out s.NeedLook, () => book.Choose(i, false));
            s.UnderNeed = Badge(parent, Step * (i + 1) - 54, H - 52 - 26 * big, out s.UnderNeedLook, () => book.Choose(i, true));
        }

        static Image Badge(Transform parent, float x, float y, out Image look, UnityEngine.Events.UnityAction press)
        {
            var b = Quill.Picture(parent, "badge", x, y, 42, 42, 0, true);
            look = Quill.Picture(b.transform, "drop", 8, 8, 26, 26);
            look.preserveAspect = true;
            var touch = b.gameObject.AddComponent<Button>();
            touch.transition = Selectable.Transition.None;
            touch.onClick.AddListener(press);
            return b;
        }

        Mote NewMote(Transform flow, bool words)
        {
            var m = new Mote();
            if (words)
            {
                m.Words = Quill.Edged(Quill.Write(flow, Quill.Roman, Mathf.RoundToInt(27 * big), Quill.Gold, TextAnchor.MiddleCenter, 0, 0, 160, 34 * big));
                m.Look = m.Words;
            }
            else m.Look = Quill.Picture(flow, "mote", 0, 0, 24, 24);
            m.Rect = m.Look.rectTransform;
            m.Look.gameObject.SetActive(false);
            return m;
        }

        // ---------- the friends of the wood, each in its own corner ----------

        void BindFriends(Transform low, Transform ground)
        {
            void Put(int friend, Transform on, float x, float y, float tall, float turn = 0, bool mirror = false)
            {
                string art = "thing_" + Friend.All[friend].Id;
                if (!Quill.Has(art)) return;
                var sprite = Quill.Art(art);
                float wide = tall * sprite.rect.width / sprite.rect.height;
                var img = Quill.Picture(on, art, x - wide / 2, y - tall, wide, tall);
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, turn);
                if (mirror) img.rectTransform.localScale = new Vector3(-1, 1, 1);
                if (!friends.TryGetValue(friend, out var list)) friends[friend] = list = new List<Image>();
                list.Add(img);
                img.gameObject.SetActive(false);
            }
            for (int i = 0; i < 6; i++) Put(Friend.Bluebells, low, 96 + i * 236 + (i % 2) * 40, Turf + 9 + i % 3 * 2, 40, 0, i % 2 == 1);
            for (int i = 0; i < 6; i++) Put(Friend.Ferns, low, 24 + i * 268, Turf + 10 + i % 2 * 3, 50, 0, i % 2 == 0);
            for (int i = 0; i < 4; i++) Put(Friend.Moss, low, 190 + i * 352, Turf + 9, 24, 0, i % 2 == 1);
            for (int i = 0; i < 3; i++) Put(Friend.Fungus, low, 330 + i * 410, Turf + 24, 42);
            for (int i = 0; i < 4; i++) Put(Friend.Worms, ground, 150 + i * 372, Turf + 46 + i % 2 * 12, 17, i * 9 - 14, i % 2 == 1);
            Put(Friend.Jay, low, 548, Turf + 18, 50);
            Put(Friend.Bees, low, W - 50, Turf + 14, 78);
            Put(Friend.Woodpecker, low, 0, 0, 54);
            Put(Friend.Beetles, low, 960, Turf + 26, 30, 70);
            Put(Friend.Owl, low, 0, 0, 52);
        }

        void PlaceFriends(Wood w)
        {
            foreach (var pair in friends)
            {
                bool here = w.S.friends.Contains(pair.Key);
                if (pair.Key == Friend.Bluebells) here &= w.Season == Season.Spring;
                if (pair.Key == Friend.Ferns || pair.Key == Friend.Moss || pair.Key == Friend.Bees || pair.Key == Friend.Fungus) here &= w.Season != Season.Winter && frozen.color.a < 0.5f;
                foreach (var img in pair.Value) img.gameObject.SetActive(here);
                if (!here || pair.Key != Friend.Owl && pair.Key != Friend.Woodpecker) continue;
                // These two keep to the tallest trees.
                int first = -1, second = -1;
                for (int i = 0; i < spots.Length; i++)
                {
                    if (!spots[i].Tree.Here) continue;
                    if (first < 0 || spots[i].Tree.Height > spots[first].Tree.Height) { second = first; first = i; }
                    else if (second < 0 || spots[i].Tree.Height > spots[second].Tree.Height) second = i;
                }
                int at = pair.Key == Friend.Owl || second < 0 ? first : second;
                var bird = pair.Value[0];
                bird.gameObject.SetActive(at >= 0 && spots[at].Tree.Height > 100);
                if (at < 0) continue;
                float tall = spots[at].Tree.Height;
                bird.rectTransform.localScale = Vector3.one * Mathf.Clamp(tall / 300, 0.62f, 1); // a full-sized owl would bend a young tree
                bird.rectTransform.anchoredPosition = pair.Key == Friend.Owl
                    ? new Vector2(Middle(at) + Mathf.Min(46, tall * 0.16f), -FootY(at) + tall * 0.56f)
                    : new Vector2(Middle(at) + tall * 0.025f, -FootY(at) + tall * 0.36f);
            }
        }

        // ---------- showing the wood ----------

        void Hang(Image frame, string art)
        {
            if (Shows(frame, art)) return;
            frame.sprite = Quill.Art(art);
            held.Add(art); // these are large, so only the ones in use are kept
            held.RemoveWhere(old =>
            {
                if (Shows(land, old) || Shows(coming, old)) return false;
                Quill.Forget(old);
                return true;
            });
        }

        /// <summary>Each ground has its own land, once it is painted.</summary>
        public static string LandOf(Site site, Season season) => Own("glade_", site, Seasons[(int)season]);
        public static string EarthOf(Site site, bool winter) => Own("earth_", site, Seasons[winter ? 3 : 1]);

        static string Country(Site site) => site < Site.Slope ? site.ToString().ToLowerInvariant() : site < Site.Roof ? "hill" : site < Site.Raked ? "valley" : site < Site.Meadow ? "sand" : site < Site.Mist ? "frost" : "garden";

        /// <summary>The three grounds of a later chapter lie in one country, and share its pictures.</summary>
        static string Own(string kind, Site site, string season)
        {
            string land = site == Site.Glade ? null : Country(site);
            string own = kind + land + "_" + season;
            return land != null && Quill.Has(own) ? own : kind + season;
        }

        static bool Shows(Image frame, string art) => frame.sprite && frame.sprite.texture.name == art;

        /// <summary>From 0, the first morning of spring, to 4, the last night of winter.</summary>
        float SeasonNow(Wood w) => (w.DayOfYear + book.Game.Hour) / Wood.SeasonDays;

        void Backdrop(float season)
        {
            int now = Mathf.Min(3, (int)season);
            float part = season - now, next = Mathf.SmoothStep(0, 1, (part - 0.8f) / 0.2f);
            var site = book.Codex.Wood.Site;
            Hang(land, LandOf(site, (Season)now));
            coming.enabled = next > 0;
            if (next > 0) { Hang(coming, LandOf(site, (Season)((now + 1) % 4))); coming.color = new Color(1, 1, 1, next); }
            if (!Shows(earth, EarthOf(site, false))) { earth.sprite = Quill.Art(EarthOf(site, false)); frozen.sprite = Quill.Art(EarthOf(site, true)); }
            float snowy = now == 3 ? 1 - Mathf.SmoothStep(0, 1, (part - 0.8f) / 0.2f) : now == 2 ? next : 0;
            frozen.enabled = snowy > 0;
            frozen.color = new Color(1, 1, 1, snowy);
            frost.SetFloat("_Snow", snowy);
        }

        /// <summary>How many of the rings that the ground asks for a tree has, for the words below it.</summary>
        string RingsOf(Wood w, Place p)
        {
            var goal = p.tree.old ? null : book.Codex.Goal;
            if (goal == null || !w.Can(Power.Rings)) return p.tree.Rings > 0 ? ", " + Scribe.Count(p.tree.Rings, "ring") : "";
            return goal.Ready(p) ? ", ready" : p.tree.Rings < goal.Need ? ", " + p.tree.Rings + " of " + goal.Need + (Sheet.Tall ? "" : " rings") : ", " + p.tree.Rings + " rings";
        }

        static string NeedArt(Short what)
        {
            switch (what)
            {
                case Short.Light: return "weather_clear";
                case Short.Water: return "weather_rain";
                case Short.Leaves: return "icon_leaf";
                case Short.Branches: return "icon_branch";
                case Short.Roots: return "icon_root";
                case Short.Trunk: return "icon_trunk";
                case Short.Air: return Quill.Has("icon_air") ? "icon_air" : "cloud";
                case Short.Shelter: return Quill.Has("icon_shelter") ? "icon_shelter" : "weather_heat";
                case Short.Food: return Quill.Either("icon_food", "thing_worms");
                case Short.Store: return "mote";
                case Short.Frost: return Quill.Either("icon_frost", "cloud");
                case Short.Kitchen: return Quill.Either("thing_hand_white", "mote");
                case Short.Attic: return Quill.Either("thing_hand_green", "mote");
                default: return null;
            }
        }

        static bool PartOf(Short what, out Part part)
        {
            part = what == Short.Leaves ? Part.Leaves : what == Short.Branches ? Part.Branches : what == Short.Roots ? Part.Roots : Part.Trunk;
            return what == Short.Leaves || what == Short.Branches || what == Short.Roots || what == Short.Trunk;
        }

        /// <summary>A badge with the sign of what a plant lacks, once the player can read it. It is gilded when there is sugar enough to grow that.</summary>
        public static void ShowNeed(Wood w, Image badge, Image look, int place, bool under)
        {
            var p = w.At(place, under);
            var what = under ? w.UnderDeeds[place].Short : w.TreeDeeds[place].Short;
            if (w.NeedsStore(p)) what = Short.Store;
            string art = w.Can(Power.Lack) && p.Here && (w.InLeaf(p) || what == Short.Store || what == Short.Frost) && !(what == Short.Frost && w.Season == Season.Winter) && !w.Waits(place, under) ? NeedArt(what) : null;
            badge.gameObject.SetActive(art != null);
            badge.rectTransform.localScale = Vector3.one;
            if (art == null) return;
            look.sprite = Quill.Art(art);
            bool can = PartOf(what, out var part) ? w.CanGrow(place, under, part) : what == Short.Food ? w.CanFeed(place) || w.CanJoin(place, under) : what == Short.Kitchen || what == Short.Attic ? w.CanShare(p.kind) : what == Short.Store && w.CanStore(place, under);
            badge.sprite = Quill.Art(can ? "badge_gold" : "badge");
            badge.color = new Color(1, 1, 1, can ? 1 : 0.72f);
            badge.rectTransform.localScale = Vector3.one * (can ? 1.08f : 0.86f);
        }

        void ShowRoots(Image look, RectTransform at, Plant p, float x, float y, float scale)
        {
            look.enabled = p.Here;
            if (!p.Here) return;
            string art = "roots_" + new[] { "sapling", "young", "mature", "ancient" }[p.age];
            if (!Quill.Has("thing_" + art)) { look.enabled = false; return; }
            look.sprite = Quill.Art("thing_" + art);
            float wide = Mathf.Min(Step * 1.3f, 58 + p.size[(int)Part.Roots] * 5f) * scale, tall = Mathf.Min(Deep - 26, wide * look.sprite.rect.height / look.sprite.rect.width);
            Quill.Place(at, x - wide / 2, y, wide, tall);
        }

        public void Refresh()
        {
            var w = book.Codex.Wood;
            if (w == null) return;
            float season = SeasonNow(w);
            Backdrop(season);
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                var p = w.S.places[i];
                float scale = (Back(i) ? 0.95f : 1.02f) * (1 + 0.045f * Mathf.Sin(i * 2.1f));
                // The cards lie over the wood, so a tree that has come of age waits with its new shape until one is chosen.
                bool waits = w.S.offer == 1 && w.S.offerPlace == i;
                if (!(waits && !w.S.offerUnder && s.Tree.Here)) s.Tree.Show(w, i, false, season, scale);
                if (!(waits && w.S.offerUnder && s.Under.Here)) s.Under.Show(w, i, true, season, 0.8f);
                Stand(s.Tree, homes[i], Middle(i), FootY(i) + 3);
                Stand(s.Under, beneath, UnderX(i), Turf + 12);
                ShowRoots(s.RootsLook, s.Roots, p.tree, Middle(i), FootY(i) + 2, 1);
                ShowRoots(s.UnderRootsLook, s.UnderRoots, p.under, UnderX(i), Turf + 10, 0.7f);
                s.Shade.enabled = p.tree.Here;
                float foot = 34 + s.Tree.Height * 0.3f;
                Quill.Place(s.Shade.rectTransform, Middle(i) - foot, FootY(i) - 9, foot * 2, 22);
                s.Log.enabled = p.logs > 0;
                if (p.logs == 0) s.Lies = 0;
                s.Humus.color = new Color(1, 1, 1, 0.12f + 0.11f * p.rich);
                s.Tap.enabled = p.tree.tap;
                s.Cover.enabled = p.cover > 0;
                s.Needles.enabled = p.needles > 0;
                if (p.needles > 0) { var c = s.Needles.color; c.a = 0.35f + 0.65f * p.needles / Wood.NeedlesLock; s.Needles.color = c; }
                bool giant = w.Dark && !p.open && !p.tree.Here; // the trees that nobody planted
                if (giant)
                {
                    string look = s.Wild.name + (w.Season == Season.Winter && Quill.Has(s.Wild.name + "_bare") ? "_bare" : "");
                    if (!Shows(s.Wild, look)) s.Wild.sprite = Quill.Art(look);
                }
                s.Wilds = giant ? 1 : 0;
                s.Mark.enabled = book.Chosen == i;

                bool bare = !p.tree.Here;
                s.Clear.gameObject.SetActive(!p.open && w.Can(Power.Company) && w.AtEdge(i) && (book.Chosen == i || w.S.sugar >= w.OpenCost) || p.open && bare);
                if (!p.open) s.Clear.Set("Clear: " + w.OpenCost, w.CanOpen(i));
                else if (bare) s.Clear.Set("Sow here", true);
                string names = s.Name.text + s.UnderName.text;
                s.Name.text = p.tree.Here ? (p.tree.old ? "Old " + p.tree.Kind.Name.ToLowerInvariant() : p.tree.Kind.Name) + RingsOf(w, p) : p.open ? p.under.Here ? "Open" : "Open ground" : "Wild";
                s.Name.color = p.open ? Quill.Cream : new Color(0.93f, 0.86f, 0.7f, 0.6f);
                s.UnderName.text = p.under.Here ? "over " + p.under.Kind.Name.ToLowerInvariant() : "";
                if (s.Name.text + s.UnderName.text != names) water.SetVerticesDirty();
                ShowNeed(w, s.Need, s.NeedLook, i, false);
                ShowNeed(w, s.UnderNeed, s.UnderNeedLook, i, true);
                Keep(s.Name.rectTransform, Middle(i), 8 + 13 * big);
                Keep(s.UnderName.rectTransform, Middle(i), 8 + 36 * big);
                Keep(s.Need.rectTransform, Middle(i) - 69 * Small, 31 + 26 * big, s.Need.rectTransform.localScale.x);
                Keep(s.UnderNeed.rectTransform, Middle(i) + 69 * Small, 31 + 26 * big, s.UnderNeed.rectTransform.localScale.x);
                s.Clear.transform.localScale = Vector3.one * Small;
                s.Mark.rectTransform.localScale = new Vector3(1, Small, 1);
                s.Mark.rectTransform.anchoredPosition = new Vector2(Middle(i), -Foot + 5 * Small);
            }
            PlaceFriends(w);
            Join(w);
        }

        /// <summary>A tree stands behind the grass. A seedling would be lost in it, so it stands in front.</summary>
        void Stand(TreeView tree, RectTransform home, float x, float foot)
        {
            var on = tree.Seedling ? seedlings : home;
            if (tree.Root.parent != on) tree.Root.SetParent(on, false);
            tree.Root.anchoredPosition = new Vector2(x, tree.Seedling ? -Turf - 4 : -foot);
        }

        /// <summary>A plant has just grown.</summary>
        public void Grew(int place, bool under)
        {
            var view = under ? spots[place].Under : spots[place].Tree;
            view.Leap();
            float x = under ? UnderX(place) : Middle(place);
            for (int k = 0; k < 5; k++)
                Send(null, new Vector2(x, -FootY(place) + view.Height * 0.5f), new Vector2(x + UnityEngine.Random.Range(-70, 70), -FootY(place) + view.Height * UnityEngine.Random.Range(0.4f, 1.1f)), 0.7f, k * 0.03f);
        }

        /// <summary>A plant is about to be felled. It tips over, away from the middle, and the one beneath it moves into the light.</summary>
        public void Felling(int place, bool under)
        {
            var s = spots[place];
            var heir = book.Codex.Wood.S.places[place].under;
            bool takes = !under && heir.Here && !heir.Kind.UnderOnly;
            float side = under ? UnderX(place) - Middle(place) : takes ? Middle(place) - UnderX(place) : place - Wood.Places / 2 + 0.5f;
            (under ? s.Under : s.Tree).Topple(side, takes ? s.Under.Height : 0, takes ? UnderX(place) - Middle(place) : 0);
        }

        /// <summary>A day is over: what each plant made rises from its crown.</summary>
        public void DayDone(Wood w)
        {
            for (int i = 0; i < spots.Length; i++)
                for (int u = 0; u < 2; u++)
                {
                    int made = u == 0 ? w.TreeDeeds[i].Made : w.UnderDeeds[i].Made;
                    if (made <= 0) continue;
                    var view = u == 0 ? spots[i].Tree : spots[i].Under;
                    float x = u == 0 ? Middle(i) : UnderX(i), y = -FootY(i) + view.Height * (u == 0 ? 0.82f : 0.95f);
                    Send("+" + made, new Vector2(x, y), new Vector2(x, y + 44 * Small), 1.15f, i * 0.025f);
                    if (u == 0) Send(null, new Vector2(x, y), SunAt, 0.9f, 0.1f + i * 0.04f);
                }
        }

        void Send(string words, Vector2 from, Vector2 to, float span, float wait)
        {
            foreach (var m in motes)
            {
                if (m.T < 1 || m.Words != null != (words != null)) continue;
                if (words != null) m.Words.text = words;
                m.A = from; m.C = to;
                m.B = words != null ? Vector2.Lerp(from, to, 0.7f) : Vector2.Lerp(from, to, 0.4f) + new Vector2(0, 60);
                m.T = 0; m.Span = span / Mathf.Max(1, book.Game.Swift); m.Wait = wait;
                m.Rect.anchoredPosition = from;
                m.Rect.localScale = Vector3.one * Small;
                m.Look.gameObject.SetActive(true);
                var c = m.Look.color; c.a = 0; m.Look.color = c;
                return;
            }
        }

        // ---------- moving the picture along ----------

        /// <summary>Brings a place into the window, with some of what stands beside it. At once, it goes to the middle.</summary>
        public void LookAt(int place, bool atOnce = false)
        {
            if (!reel)
            {
                if (atOnce) { Refresh(); foreach (var s in spots) s.Tree.Settle(); Near(Nearness()); Refresh(); }
                return;
            }
            if (atOnce)
            {
                aim = float.NaN;
                Slide(Mathf.Clamp(Middle(place) - seen / 2, 0, W - seen));
                return;
            }
            float from = Middle(place) - Step, to = Middle(place) + Step, left = float.IsNaN(aim) ? Left : aim;
            if (to - from > seen) left = Middle(place) - seen / 2;
            else if (from < left) left = from;
            else if (to > left + seen) left = to - seen;
            else return;
            aim = Mathf.Clamp(left, 0, W - seen);
            reel.StopMovement();
        }

        /// <summary>How near the picture can come and still show every tree to its top, and the wild ground beside the wood.</summary>
        float Nearness()
        {
            var w = book.Codex.Wood;
            if (w == null) return 1;
            float tall = 40;
            int far = 0;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].Tree.Here) tall = Mathf.Max(tall, spots[i].Tree.Height);
                if (w.S.places[i].open) far = Mathf.Max(far, Mathf.Abs(i - Wood.Places / 2));
            }
            return Mathf.Clamp(Mathf.Min((Turf - 40) / tall, W / 2 / (Step * (far + 1.5f))), 1, 1.55f);
        }

        /// <summary>Brings the picture nearer around the middle tree. The clouds and the weather stay as large as they were.</summary>
        void Near(float to)
        {
            if (zoom != to) water.SetVerticesDirty();
            zoom = to;
            picture.localScale = new Vector3(zoom, zoom, 1);
            picture.anchoredPosition = new Vector2(W / 2, (Top - H / 2) * zoom);
            foreach (var layer in new[] { cloudLayer, rainLayer, snowLayer })
            {
                var rt = (RectTransform)layer.transform;
                rt.localScale = new Vector3(Small, Small, 1);
                rt.anchoredPosition = new Vector2(W / 2, -Top - H / 2 * Small);
            }
        }

        /// <summary>Keeps writing at its own size, and as far above the foot of the picture as it was.</summary>
        void Keep(RectTransform rt, float x, float above, float size = 1)
        {
            rt.localScale = Vector3.one * size * Small;
            rt.anchoredPosition = new Vector2(x, -Foot + above * Small);
        }

        void Follow(float dt)
        {
            if (!reel || float.IsNaN(aim)) return;
            float left = Mathf.Lerp(Left, aim, Mathf.Min(1, dt * 9));
            if (reel.Held || Mathf.Abs(left - aim) < 0.5f) aim = float.NaN; // a finger that takes the picture leads it
            if (!reel.Held) Slide(left);
        }

        void Slide(float left) => picture.anchoredPosition = new Vector2((W / 2 - left) * scale, picture.anchoredPosition.y);

        // ---------- each frame ----------

        float breath = 0.55f;

        public void Frame(float dt)
        {
            var w = book.Codex.Wood;
            if (w == null) return;
            Follow(dt);
            if (!reel) Near(Mathf.Abs(Nearness() - zoom) < 0.002f ? zoom : Mathf.Lerp(zoom, Nearness(), Mathf.Min(1, dt * 0.9f)));
            bool still = book.Game.Still;
            if (!still) drift += dt;
            var sky = w.Now;
            float ease = Mathf.Min(1, dt * 2.5f);
            bool wet = sky == Sky.Rain, snowing = wet && w.Season == Season.Winter;
            cloudLayer.alpha += ((sky == Sky.Cloud || wet ? 1 : 0.12f) - cloudLayer.alpha) * ease;
            rainLayer.alpha += ((wet && !snowing ? 1 : 0) - rainLayer.alpha) * ease;
            snowLayer.alpha += ((snowing ? 1 : 0) - snowLayer.alpha) * ease;
            bool blinds = w.GlareUnder(sky);
            mist += ((w.Misty ? 1 : 0) - mist) * ease;
            glare += ((blinds ? 1 : 0) - glare) * ease;
            heat += ((sky == Sky.Heat || blinds ? 1 : 0) - heat) * ease;
            glow.color = new Color(1, 1, 1, heat);
            sun.localScale = Vector3.one * (1 + 0.2f * heat) * Small;
            sunRays.localRotation = Quaternion.Euler(0, 0, -drift * 8);
            float lift = new[] { 0, 14, 0, -26 }[(int)w.Season];
            sunLift += (lift - sunLift) * ease;
            sun.anchoredPosition = new Vector2(SunAt.x + 59 * Small, -Top + (sunLift - 77) * Small);
            dusk.color = Color.Lerp(Color.Lerp(new Color(0.08f, 0.1f, 0.24f, 0.10f * cloudLayer.alpha + (w.Season == Season.Winter ? 0.08f : 0)),
                new Color(0.87f, 0.90f, 0.90f, 0.24f), mist), new Color(1, 0.96f, 0.80f, 0.13f), glare); // the garden lies in white mist, or in the glare of its wall

            // One slow breath of light for each day.
            breath = book.Game.Skips ? breath + (0.8f - breath) * ease : 0.55f + 0.45f * Mathf.Sin(Mathf.PI * book.Game.Hour); // days that hurry by must not flicker
            bool moved = false;
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                float rays = w.RaysAt(i, sky);
                float light = w.S.places[i].open || s.Tree.Here ? (rays - (i < w.Overhung.Length ? w.Overhung[i] : 0)) / 36f : rays / 60f;
                s.Light += (light * (blinds ? 1.6f : 1) - s.Light) * ease;
                float glow = Mathf.Clamp01(s.Light) * breath;
                backBeams[i].color = new Color(1, 1, 1, glow * 0.55f);
                s.Beam.color = new Color(1, 1, 1, glow * 0.14f);
                float level = 6 + (Deep - 72) * w.S.places[i].water / (float)Mathf.Max(1, w.HoldOf(w.S.places[i]));
                s.Level += (level - s.Level) * Mathf.Min(1, dt * 4);
                moved |= Mathf.Abs(s.Level - s.Drawn) > 0.4f;
                s.Lies = Mathf.Min(1, s.Lies + dt);
                var dim = new Color(0.40f, 0.47f, 0.42f, Mathf.MoveTowards(s.Wild.color.a, s.Wilds, dt * 0.8f));
                s.Wild.enabled = dim.a > 0;
                s.Wild.color = dim;
                s.Log.color = new Color(1, 1, 1, Mathf.Clamp01(s.Lies * 4 - 3)); // it lies there once the tree is down
                s.Tree.Frame(dt, wet ? 2 : 1);
                s.Under.Frame(dt, wet ? 1.6f : 0.8f);
            }
            if (moved)
            {
                foreach (var s in spots) s.Drawn = s.Level;
                water.SetVerticesDirty();
            }
            for (int i = 0; i < clouds.Length; i++)
                clouds[i].anchoredPosition = new Vector2(Mathf.Repeat(drift * (10 + 3 * i) + i * 390, W + 280) - 140, clouds[i].anchoredPosition.y);
            rain.anchoredPosition = new Vector2(W / 2, -H / 2 - Mathf.Repeat(drift * 560, H));
            snow.anchoredPosition = new Vector2(W / 2 + 14 * Mathf.Sin(drift * 0.6f), -H / 2 - Mathf.Repeat(drift * 60, H));

            foreach (var m in motes)
            {
                if (m.T >= 1) continue;
                if ((m.Wait -= dt) > 0) continue;
                m.T += dt / m.Span;
                if (m.T >= 1) { m.Look.gameObject.SetActive(false); continue; }
                float a = m.T, b = 1 - a;
                m.Rect.anchoredPosition = b * b * m.A + 2 * b * a * m.B + a * a * m.C;
                var c = m.Look.color;
                c.a = Mathf.Clamp01(6 * a) * Mathf.Clamp01(3 * b);
                m.Look.color = c;
            }
        }
    }
}
