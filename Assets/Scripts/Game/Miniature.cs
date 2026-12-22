using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// The painted picture on the left page: the living tree through its days, weather and seasons,
    /// with water rising and sugar falling; or the whole forest; or a leaf cut open.
    /// </summary>
    public sealed class Miniature
    {
        /// <summary>The picture inside its painted frame, in page units.</summary>
        public const float X = 114, Y = 76, W = 612, H = 668;
        const float Soil = 136;

        enum Kind { Water, Sugar, AirIn, AirOut }

        /// <summary>Something passing through the tree along a curve.</summary>
        sealed class Mote
        {
            public RectTransform Rect;
            public Graphic Look;
            public Kind Kind;
            public Vector2 A, B, C, D;
            public float T = 1, Span;
        }

        readonly Book book;
        readonly Image sky;
        readonly RectTransform picture, sun, sunRays, sunGlow, moon, tree, forest, rain, snow, wind;
        readonly InkGraphic ground, roots, trunk;
        readonly InkGraphic[] standing = new InkGraphic[5];
        readonly RectTransform[] clouds = new RectTransform[4];
        readonly CanvasGroup cloudLayer, rainLayer, snowLayer, windLayer;
        readonly Image night, chill, glow;
        readonly List<Mote> motes = new List<Mote>();
        readonly float[] owed = new float[4];
        double peak = 1;
        Book.Ribbon shown;
        int drawn;
        float height, drift, heat;

        public Miniature(Book book)
        {
            this.book = book;
            sky = Quill.Picture(book.Spread, "sky_pine", X, Y, W, H);
            picture = sky.rectTransform;
            picture.gameObject.AddComponent<RectMask2D>();

            sun = Quill.Box(picture, "Sun", 0, 0, 126, 126);
            glow = Quill.Picture(sun, "glow", -187, -187, 500, 500);
            sunGlow = glow.rectTransform;
            sunRays = Quill.Picture(sun, "sun_rays", 0, 0, 126, 126).rectTransform;
            Quill.Picture(sun, "sun_face", 0, 0, 126, 126);
            moon = Quill.Picture(picture, "moon", 0, 0, 126, 126).rectTransform;

            var veil = Quill.Box(picture, "Clouds", 0, 0, W, H);
            cloudLayer = veil.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < clouds.Length; i++)
            {
                float size = 1.25f - 0.18f * i;
                clouds[i] = Quill.Picture(veil, "cloud", 0, 24 + i * 47 % 110, 190 * size, 92 * size).rectTransform;
            }

            // Weather falls behind the tree, so none of it lands in the soil.
            rain = Falling("Rain", m =>
            {
                for (int i = 0; i < 130; i++)
                {
                    var at = Scatter(i);
                    m.Line(at, at + new Pt(-7, -26), 1.8f, new LiberSilvae.Ink(0xCFE2F5, 0.8f));
                }
            });
            rainLayer = rain.parent.GetComponent<CanvasGroup>();
            snow = Falling("Snow", m =>
            {
                for (int i = 0; i < 150; i++) m.Dot(Scatter(i), 1.6f + 2.2f * (i * 0.37f % 1), new LiberSilvae.Ink(0xFFFFFF, 0.9f), false, 8);
            });
            snowLayer = snow.parent.GetComponent<CanvasGroup>();
            wind = Falling("Wind", m =>
            {
                for (int i = 0; i < 26; i++) // long strokes that curl over at the end, as the painters drew it
                {
                    var at = Scatter(i);
                    float l = 70 + 60 * (i * 0.37f % 1);
                    var end = at + new Pt(l, 6);
                    var stroke = InkMesh.Curve(at, at + new Pt(l * 0.4f, 12), at + new Pt(l * 0.7f, -8), end, 10);
                    m.Stroke(stroke, s => 1.6f * Mathf.Sin(Mathf.PI * (0.08f + 0.84f * s)), new LiberSilvae.Ink(0xF2F4F0, 0.75f));
                    m.Stroke(InkMesh.Curve(end, end + new Pt(16, 6), end + new Pt(16, 20), end + new Pt(4, 16), 8), s => 1.3f * (1 - 0.6f * s), new LiberSilvae.Ink(0xF2F4F0, 0.75f));
                }
            }, true);
            windLayer = wind.parent.GetComponent<CanvasGroup>();

            // The trees have their own canvas, so moving something else never rebuilds them.
            tree = Holder("Tree");
            ground = InkOn(tree, W / 2, Soil);
            roots = InkOn(tree, W / 2, Soil);
            trunk = InkOn(tree, W / 2, Soil);

            forest = Holder("Forest");
            InkOn(forest, 0, 0).Paint(PaintHills);
            // Back to front.
            Vector2[] spots = { new Vector2(410, 232), new Vector2(82, 220), new Vector2(236, 194), new Vector2(468, 98), new Vector2(306, 62) };
            for (int i = 0; i < 5; i++) standing[i] = InkOn(forest, spots[i].x, spots[i].y);

            night = Quill.Fill(picture, new Color(0.03f, 0.05f, 0.2f, 0), 0, 0, W, H);
            chill = Quill.Fill(picture, new Color(0.8f, 0.92f, 1, 0), 0, 0, W, H);

            var flow = Quill.Box(picture, "Flow", 0, 0, W, H);
            flow.gameObject.AddComponent<Canvas>();
            for (int i = 0; i < 44; i++) motes.Add(NewMote(flow, i));
        }

        static Pt Scatter(int i) => new Pt(W * (i * 0.618034f % 1), H * (i * 0.754878f % 1));

        // ---------- making it ----------

        RectTransform Holder(string name)
        {
            var rt = Quill.Box(picture, name, 0, 0, W, H);
            rt.gameObject.AddComponent<Canvas>();
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(W / 2, -H);
            return rt;
        }

        static InkGraphic InkOn(RectTransform parent, float x, float y)
        {
            var rt = new GameObject("Ink", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(W * 2, H * 2); // generous, so masking never drops a tree early
            rt.anchoredPosition = new Vector2(x, y);
            var g = rt.gameObject.AddComponent<InkGraphic>();
            g.raycastTarget = false;
            return g;
        }

        /// <summary>Two copies of a drawing, one above or beside the other, that pass without end.</summary>
        RectTransform Falling(string name, Action<InkMesh> paint, bool across = false)
        {
            var layer = Holder(name);
            layer.gameObject.AddComponent<CanvasGroup>();
            var moving = Quill.Box(layer, "Moving", 0, 0, W, H);
            moving.pivot = new Vector2(0.5f, 0);
            for (int i = 0; i < 2; i++) InkOn(moving, across ? -i * W : 0, across ? 0 : i * H).Paint(paint);
            return moving;
        }

        static Mote NewMote(Transform flow, int i)
        {
            var m = new Mote { Kind = i < 16 ? Kind.Water : i < 32 ? Kind.Sugar : i < 38 ? Kind.AirIn : Kind.AirOut };
            if (i < 32)
            {
                bool water = m.Kind == Kind.Water;
                var img = Quill.Picture(flow, water ? "drop" : "mote", 0, 0, water ? 15 : 20, water ? 15 : 20);
                m.Look = img;
            }
            else
            {
                var t = Quill.Write(flow, Quill.Roman, 23, m.Kind == Kind.AirIn ? new Color32(0xD3, 0xE4, 0xF5, 255) : new Color32(0xFF, 0xF3, 0xB8, 255), TextAnchor.MiddleCenter, 0, 0, 60, 30,
                    m.Kind == Kind.AirIn ? "CO₂" : "O₂");
                var edge = t.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(0.12f, 0.07f, 0.05f, 0.95f);
                m.Look = t;
            }
            m.Rect = m.Look.rectTransform;
            m.Rect.anchorMin = m.Rect.anchorMax = Vector2.zero;
            m.Look.gameObject.SetActive(false);
            return m;
        }

        static void PaintHills(InkMesh m)
        {
            (float height, float swell, float phase, int colour)[] hills =
            {
                (238, 20, 0.6f, 0x86A25A), (182, 24, 2.4f, 0x72934A), (112, 18, 4.4f, 0x5F8440),
            };
            foreach (var h in hills)
            {
                var p = new List<Pt>();
                for (int i = 0; i <= 30; i++)
                {
                    float x = -6 + (W + 12) * i / 30f;
                    p.Add(new Pt(x, h.height + h.swell * Mathf.Sin(x * 0.011f + h.phase)));
                }
                p.Add(new Pt(W + 6, -6));
                p.Add(new Pt(-6, -6));
                m.Outlined(p, new Pt(W / 2, 10), new LiberSilvae.Ink(h.colour), 2);
                for (int i = 0; i < 40; i++)
                {
                    float x = (i * 0.618034f % 1f) * W, y = h.height + h.swell * Mathf.Sin(x * 0.011f + h.phase) - 10 - (i * 37 % 46);
                    m.Line(new Pt(x, y), new Pt(x + 2, y + 7), 1.3f, new LiberSilvae.Ink(0x3F6328));
                }
            }
        }

        // ---------- showing it ----------

        GroveState S => book.Grove.S;
        bool ShowsTree => shown == Book.Ribbon.Tree;
        bool Alive => ShowsTree && book.Grove.Growing;

        public void Turned(Book.Ribbon to)
        {
            shown = to;
            drawn = 0;
            peak = 1;
            foreach (var m in motes) { m.T = 1; m.Look.gameObject.SetActive(false); }
            tree.gameObject.SetActive(ShowsTree);
            forest.gameObject.SetActive(to == Book.Ribbon.Forest);
            sky.sprite = Quill.Art(to == Book.Ribbon.Forest ? "sky_forest" : to == Book.Ribbon.Lessons ? "sky_lessons" : "sky_" + Species.All[S.year.species].Id);
            var now = Weather();
            cloudLayer.alpha = now.cloud; rainLayer.alpha = now.rain; snowLayer.alpha = now.snow; windLayer.alpha = now.wind;
        }

        (float cloud, float rain, float snow, float heat, float frost, float wind) Weather()
        {
            if (Alive)
            {
                var w = book.Grove.Year.Now;
                return (w == LiberSilvae.Weather.Rain || w == LiberSilvae.Weather.Cloud ? 1 : 0, w == LiberSilvae.Weather.Rain ? 1 : 0, 0, w == LiberSilvae.Weather.Heat ? 1 : 0, w == LiberSilvae.Weather.Frost ? 1 : 0, w == LiberSilvae.Weather.Wind ? 1 : 0);
            }
            return (0, 0, ShowsTree && S.years > 0 ? 1 : 0, 0, 0, 0);
        }

        public void Refresh()
        {
            if (shown == Book.Ribbon.Lessons) return;
            if (shown == Book.Ribbon.Forest)
            {
                if (drawn == 1) return;
                drawn = 1;
                float[] scale = { 0.72f, 0.70f, 0.78f, 0.64f, 0.64f };
                int[] turf = { 0x86A25A, 0x86A25A, 0x86A25A, 0x5F8440, 0x5F8440 };
                for (int i = 0; i < 5; i++)
                {
                    int n = i;
                    var k = S.kinds[n];
                    var best = new TreePainter.Shape(k.shape, 0, 0);
                    standing[i].Paint(m =>
                    {
                        if (k.years == 0) return;
                        m.Scale = scale[n];
                        TreePainter.Tree(m, n, best);
                        // Turf over the foot of the trunk.
                        float foot = 6 + TreePainter.FootOf(n, best);
                        m.Fill(InkMesh.Ellipse(new Pt(0, -7), foot * 1.15f, 9, 18), new Pt(0, -7), new LiberSilvae.Ink(turf[n]));
                        for (int b = 0; b < 16; b++)
                        {
                            float x = foot * (-1.1f + 2.2f * b / 15);
                            m.Line(new Pt(x, -5 + b * 7 % 4), new Pt(x + b % 3 - 1, 4 + b * 5 % 7), 1.6f, new LiberSilvae.Ink(0x3F6328));
                        }
                    });
                }
                return;
            }

            bool seed = S.years == 0 && !book.Grove.Growing;
            var state = S.year;
            var y = book.Grove.Year;
            // Leaves turn as the light fades, and are down by winter.
            double autumn = y == null ? 1 : (y.Year - 0.66) / 0.33;
            var cover = y == null && !seed ? Cover.Snow : y != null && y.Now == LiberSilvae.Weather.Frost ? Cover.Frost : Cover.Grass;
            var shape = new TreePainter.Shape(state.size, y == null ? 0 : y.Seeds - y.Stage, autumn);
            int stage = seed ? 0 : y != null ? y.Stage : S.kinds[state.species].bestStage;
            int fungus = S.gifts[3];
            int key;
            unchecked
            {
                key = 17;
                foreach (int v in new[] { state.species, shape.Trunk, shape.Branches, shape.Leaves, shape.Roots, shape.Fruit, shape.Autumn, stage, fungus, seed ? 1 : 0, (int)cover })
                    key = key * 486187739 + v;
            }
            if (key == drawn) return;
            drawn = key;
            int species = state.species;
            height = seed ? 0 : TreePainter.HeightOf(species, shape);
            ground.Paint(m => TreePainter.Ground(m, stage, seed, W / 2 + 4, Soil + 4, cover));
            roots.Paint(m => { if (!seed) TreePainter.Roots(m, shape.Roots, fungus, species); });
            trunk.Paint(m => { if (!seed) TreePainter.Tree(m, species, shape); });
        }

        // ---------- each frame ----------

        public void Frame(float dt)
        {
            if (!Alive || book.Game.Pace > 0) drift += dt; // when time stands still, so does the sky
            sunRays.localRotation = Quaternion.Euler(0, 0, -drift * 6);
            if (shown == Book.Ribbon.Lessons)
            {
                sun.gameObject.SetActive(false);
                moon.gameObject.SetActive(false);
                night.color = chill.color = Color.clear;
                return;
            }

            float dark = 0;
            if (Alive)
            {
                double moment = Math.Min(TreeYear.Length, book.Game.Moment), part = moment % TreeYear.Day / TreeYear.Day;
                bool up = part > TreeYear.Dawn && part < TreeYear.Dusk;
                float across = (float)(up ? (part - TreeYear.Dawn) / (TreeYear.Dusk - TreeYear.Dawn)
                    : ((part < TreeYear.Dawn ? part + 1 : part) - TreeYear.Dusk) / (1 - TreeYear.Dusk + TreeYear.Dawn));
                sun.gameObject.SetActive(up);
                moon.gameObject.SetActive(!up);
                var body = up ? sun : moon;
                body.anchoredPosition = new Vector2(W * (0.04f + 0.92f * across), -300 + 215 * Mathf.Sin(Mathf.PI * across));
                float light = (float)TreeYear.SunAt(moment);
                dark = 0.5f * (1 - Mathf.Clamp01(light / 0.3f));
            }
            else
            {
                bool starry = shown == Book.Ribbon.Forest; // that sky has stars in it
                sun.gameObject.SetActive(!starry);
                moon.gameObject.SetActive(starry);
                (starry ? moon : sun).anchoredPosition = new Vector2(starry ? W * 0.5f : W - 77, -77); // clear of the trees
            }

            var now = Weather();
            float ease = Mathf.Min(1, dt * 1.5f);
            cloudLayer.alpha += (now.cloud - cloudLayer.alpha) * ease;
            rainLayer.alpha += (now.rain - rainLayer.alpha) * ease;
            snowLayer.alpha += (now.snow - snowLayer.alpha) * ease;
            windLayer.alpha += (now.wind - windLayer.alpha) * ease;
            night.color = new Color(0.03f, 0.05f, 0.2f, dark + 0.12f * cloudLayer.alpha + 0.1f * now.snow);
            chill.color = new Color(0.8f, 0.92f, 1, chill.color.a + (0.2f * now.frost - chill.color.a) * ease);
            heat += (now.heat - heat) * ease;
            glow.color = new Color(1, 1, 1, heat);
            sunGlow.localScale = Vector3.one * (1 + 0.05f * Mathf.Sin(drift * 2.4f));

            sun.localScale = Vector3.one * (1 + 0.25f * heat);

            float t = drift;
            for (int i = 0; i < clouds.Length; i++)
            {
                float x = Mathf.Repeat(t * (9 + 3 * i) + i * 230, W + 280) - 140;
                clouds[i].anchoredPosition = new Vector2(x, clouds[i].anchoredPosition.y);
            }
            rain.anchoredPosition = new Vector2(W / 2, -H - Mathf.Repeat(t * 620, H));
            wind.anchoredPosition = new Vector2(W / 2 + Mathf.Repeat(t * 430, W), -H);
            snow.anchoredPosition = new Vector2(W / 2 + 14 * Mathf.Sin(t * 0.6f), -H - Mathf.Repeat(t * 42, H));

            Flow(dt);
        }

        void Flow(float dt)
        {
            float pace = Alive ? book.Game.Pace : 0;
            if (pace > 0)
            {
                var y = book.Grove.Year;
                peak = Math.Max(peak * (1 - 0.02 * dt), Math.Max(y.SugarRate, 0.3));
                float sugar = (float)(y.SugarRate / peak);
                Send(Kind.Water, dt * 3.2f * (float)Math.Min(1, y.WaterOut / Math.Max(0.1, y.WaterIn) + 0.15));
                Send(Kind.Sugar, dt * 3.4f * sugar);
                Send(Kind.AirIn, dt * 0.8f * (float)(y.AirRate > 0 ? Math.Min(1, y.AirRate / peak) : 0));
                Send(Kind.AirOut, dt * 0.8f * sugar);
            }
            foreach (var m in motes)
            {
                if (m.T >= 1) continue;
                m.T += dt * (Alive ? pace : 1.5f) / m.Span; // what is on its way when winter comes still arrives
                if (m.T >= 1) { m.Look.gameObject.SetActive(false); continue; }
                float a = m.T, b = 1 - a;
                m.Rect.anchoredPosition = b * b * b * m.A + 3 * b * b * a * m.B + 3 * b * a * a * m.C + a * a * a * m.D;
                var c = m.Look.color;
                c.a = Mathf.Clamp01(4 * a) * Mathf.Clamp01(4 * b);
                m.Look.color = c;
            }
        }

        void Send(Kind kind, float amount)
        {
            if ((owed[(int)kind] += amount) < 1) return;
            owed[(int)kind] = 0;
            foreach (var m in motes)
            {
                if (m.Kind != kind || m.T < 1) continue;
                float R(float a, float b) => UnityEngine.Random.Range(a, b);
                var foot = new Vector2(W / 2, Soil);
                float wide = 14 + height * 0.42f;
                var crown = foot + new Vector2(R(-wide, wide), height * R(0.55f, 1.0f) + 6);
                float reach = 20 + height * 0.45f;
                var root = foot + new Vector2(R(-reach, reach), -R(45, 100));
                Vector2 low = foot + new Vector2(0, -6), mid = foot + new Vector2(0, height * 0.5f);
                var away = crown + new Vector2((crown.x < W / 2 ? -1 : 1) * R(90, 170), R(30, 110));
                switch (kind)
                {
                    case Kind.Water: m.A = root; m.B = low; m.C = mid; m.D = crown; m.Span = R(2.4f, 3.2f); break;
                    case Kind.Sugar: m.A = crown; m.B = mid; m.C = low; m.D = R(0, 1) < 0.6f ? root : foot + new Vector2(0, height * R(0.1f, 0.4f)); m.Span = R(2.6f, 3.4f); break;
                    case Kind.AirIn: m.A = away; m.B = Vector2.Lerp(away, crown, 0.3f); m.C = Vector2.Lerp(away, crown, 0.7f); m.D = crown; m.Span = R(3.4f, 4.4f); break;
                    default: m.A = crown; m.B = Vector2.Lerp(crown, away, 0.3f); m.C = Vector2.Lerp(crown, away, 0.7f); m.D = away; m.Span = R(3.4f, 4.4f); break;
                }
                m.T = 0;
                m.Rect.anchoredPosition = m.A;
                m.Look.gameObject.SetActive(true);
                return;
            }
        }
    }
}
