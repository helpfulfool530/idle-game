using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The growing year: what the leaves are doing, the pores, and who gets the sugar.</summary>
    public sealed class TreePage : Page
    {
        static readonly string[] Seasons = { "Spring", "Summer", "Autumn", "Winter's edge" };
        static readonly string[] Skies = { "clear skies", "cloud", "rain", "great heat", "frost", "great wind" };
        static readonly Color Gold = new Color32(0xE2, 0xAE, 0x3A, 255), Sky = new Color32(0x9F, 0xB4, 0xC8, 255), Water = new Color32(0x4A, 0x7E, 0xC0, 255);

        sealed class Row
        {
            public Image Icon;
            public Text Name, Effect, Share;
            public readonly Image[] Pips = new Image[5];
        }

        readonly RectTransform snail;
        readonly Text day, left, made, burnt, spare, lightNote, airNote, waterNote, verdict, sharing;
        readonly Gauge light, air, water;
        readonly RectTransform mark;
        readonly Slide pores;
        readonly PlateButton self;
        readonly Row[] rows = new Row[5];
        readonly PlateButton[] paces = new PlateButton[3];
        readonly PlateButton toSeeds, close;
        float sureFor;
        readonly Image seedIcon;
        readonly int[] growing = { 2, 1, 1, 3, 0 };
        double peak = 1;
        float verdictAt;
        Limit said;
        string advice;

        public TreePage(Book book) : base(book, "TreePage")
        {
            // The year, with a snail to walk along it.
            Quill.Fill(Leaf, Quill.Ink, X, 146, W, 16);
            float[] ends = { 0, 0.3f, 0.65f, 0.95f, 1 };
            Color[] colours = { new Color32(0x7F, 0xA6, 0x4C, 255), new Color32(0xE0, 0xB5, 0x44, 255), new Color32(0xB5, 0x65, 0x2B, 255), new Color32(0xC9, 0xD6, 0xE6, 255) };
            for (int i = 0; i < 4; i++)
                Quill.Fill(Leaf, colours[i], X + 2 + (W - 4) * ends[i], 148, (W - 4) * (ends[i + 1] - ends[i]), 12);
            snail = Quill.Picture(Leaf, "snail", X, 128, 36, 24).rectTransform;
            day = Quill.Write(Leaf, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleLeft, X, 163, 480, 28);
            left = Quill.Write(Leaf, Quill.Italic, 21, Quill.FadedInk, TextAnchor.MiddleRight, X + 434, 163, 200, 28);

            var plate = Quill.Picture(Leaf, "plate", X, 194, W, 184, 8).transform;
            string[] names = { "Light", "Air", "Water" };
            for (int i = 0; i < 3; i++) Quill.Write(plate, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleLeft, 16, 9 + i * 34, 70, 30, names[i]);
            light = new Gauge(plate, Gold, 84, 13, 250, 22);
            air = new Gauge(plate, Sky, 84, 47, 250, 22);
            water = new Gauge(plate, Water, 84, 81, 250, 22);
            mark = Quill.Fill(plate, Quill.Rubric, 84, 9, 3, 64).rectTransform;
            lightNote = Note(plate, 9); airNote = Note(plate, 43); waterNote = Note(plate, 77);
            Quill.Fill(plate, new Color(0.3f, 0.18f, 0.08f, 0.35f), 440, 12, 1.5f, 94);
            made = Sum(plate, 9); burnt = Sum(plate, 43); spare = Sum(plate, 77);
            verdict = Quill.Write(plate, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleLeft, 16, 114, W - 32, 62);

            Quill.Write(Leaf, Quill.Uncial, 26, Quill.Rubric, TextAnchor.MiddleLeft, X, 384, 90, 44, "Pores");
            Quill.Write(Leaf, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleRight, X + 84, 384, 92, 44, "save water");
            pores = Slide.Make(Leaf, X + 178, 384, 270, v =>
            {
                if (!Grove.Growing) return;
                Grove.S.year.selfPores = false;
                Grove.S.year.pores = v;
                Refresh();
            });
            Quill.Write(Leaf, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleLeft, X + 450, 384, 80, 44, "take air");
            self = Quill.Button(Leaf, X + W - 104, 387, 104, 38, 19, () =>
            {
                Grove.S.year.selfPores = !Grove.S.year.selfPores;
                Refresh();
            });

            Quill.Write(Leaf, Quill.Uncial, 26, Quill.Rubric, TextAnchor.MiddleLeft, X, 430, 260, 36, "Share the Sugar");
            sharing = Quill.Write(Leaf, Quill.Italic, 21, Quill.FadedInk, TextAnchor.MiddleRight, X + 250, 430, W - 254, 36);
            string[] icons = { "icon_root", "icon_trunk", "icon_branch", "icon_leaf", "seed_pine" };
            for (int i = 0; i < 5; i++) rows[i] = Bind(i, 468 + i * 57, icons[i]);
            seedIcon = rows[4].Icon;

            string[] speeds = { "Pause", "I", "II" };
            for (int i = 0; i < 3; i++)
            {
                int pace = i;
                paces[i] = Quill.Button(Leaf, X + (i == 0 ? 0 : 38 + i * 72), 760, i == 0 ? 102 : 64, 44, 22, () => { Book.Game.Pace = pace; Book.Game.Save(); Refresh(); });
                paces[i].Label.text = speeds[i];
            }
            toSeeds = Quill.Button(Leaf, X + W - 374, 760, 182, 44, 20, () =>
            {
                var ask = Grove.S.year.ask;
                if (OnlySeeds(ask)) Array.Copy(growing, ask, 5);
                else
                {
                    Array.Copy(ask, growing, 5);
                    Array.Copy(new[] { 0, 0, 0, 0, 5 }, ask, 5);
                }
                Refresh();
            });
            close = Quill.Button(Leaf, X + W - 184, 760, 184, 44, 20, () =>
            {
                if (sureFor > 0) { sureFor = 0; Grove.Year.Close(); return; }
                sureFor = 4;
                Refresh();
            });
        }

        static Text Note(Transform plate, float y) => Quill.Write(plate, Quill.Italic, 19, Quill.FadedInk, TextAnchor.MiddleLeft, 342, y, 100, 30);
        static Text Sum(Transform plate, float y) => Quill.Write(plate, Quill.Roman, 21, Quill.Ink, TextAnchor.MiddleLeft, 452, y, 176, 30);

        Row Bind(int organ, float y, string icon)
        {
            var plate = Quill.Picture(Leaf, "plate", X, y, W, 53, 8).transform;
            var row = new Row
            {
                Icon = Quill.Picture(plate, icon, 10, 6, 41, 41),
                Name = Quill.Write(plate, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleLeft, 62, 2, 300, 28),
                Effect = Quill.Write(plate, Quill.Italic, 18, Quill.FadedInk, TextAnchor.MiddleLeft, 62, 27, 310, 22),
                Share = Quill.Write(plate, Quill.Roman, 22, Quill.Ink, TextAnchor.MiddleRight, 548, 2, 72, 49),
            };
            for (int i = 0; i < 5; i++)
            {
                int n = i + 1;
                // The touch area is larger than the pip.
                var touch = Quill.Fill(plate, Color.clear, 374 + i * 35, 2, 35, 49, true);
                touch.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    var ask = Grove.S.year.ask;
                    ask[organ] = ask[organ] == n ? n - 1 : n;
                    Refresh();
                });
                row.Pips[i] = Quill.Picture(touch.transform, "pip_empty", 3.5f, 10.5f, 28, 28);
            }
            return row;
        }

        static bool OnlySeeds(int[] ask) => ask[4] > 0 && ask[0] + ask[1] + ask[2] + ask[3] == 0;

        public override void Opened()
        {
            verdictAt = sureFor = 0;
            peak = 1;
            if (Grove.Growing) seedIcon.sprite = Quill.Art("seed_" + Species.All[Grove.S.year.species].Id);
        }

        static string Rate(double v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        public override void Refresh()
        {
            var y = Grove.Year;
            if (y == null) return;
            var kind = Species.All[y.S.species];
            int next = Math.Min(TreeYear.Ancient, y.Stage + 1);
            Book.Head("The " + kind.Name, kind.Latin + ", " + (y.Stage == TreeYear.Ancient ? "Ancient" : An(TreeYear.StageNames[y.Stage])),
                "Size " + Math.Floor(y.Total), y.Stage == TreeYear.Ancient ? "as great as it may be" : TreeYear.StageNames[next] + " at " + TreeYear.StageSize(next));

            snail.anchoredPosition = new Vector2(X + 18 + (W - 36) * (float)y.Year, -144);
            day.text = $"{Seasons[y.Season]}, day {Scribe.Roman(y.DayNumber + 1)}: {Skies[(int)y.Now]}, "
                       + (y.DayNumber + 1 >= TreeYear.Days ? "then winter" : (y.WeatherOn(y.DayNumber + 1) == y.Now ? "and the same" : "then " + Skies[(int)y.WeatherOn(y.DayNumber + 1)]) + " tomorrow");
            double wait = (TreeYear.Length - y.S.time) * TreeYear.Wait / TreeYear.Length / Math.Max(1, Book.Game.Pace);
            left.text = Book.Game.Pace == 0 ? "time standeth still" : wait >= 60 ? "winter in " + Math.Ceiling(wait / 60) + " min" : "winter in " + Math.Ceiling(wait) + " s";

            // Light and air are drawn to one scale, because the shorter one rules.
            peak = Math.Max(Math.Max(peak * 0.997, 0.5), Math.Max(y.LightRate, y.AirRate));
            double scale = peak * 1.06, least = Math.Min(y.LightRate, y.AirRate);
            light.Show(y.LightRate / scale);
            air.Show(y.AirRate / scale);
            water.Show(y.S.water / y.Tank);
            mark.gameObject.SetActive(y.SunHeight > 0);
            mark.anchoredPosition = new Vector2(light.At(least / scale), mark.anchoredPosition.y);
            lightNote.text = y.SunHeight <= 0 ? "night" : Rate(y.LightRate) + (y.Holding == Limit.Light ? Red("  least") : "");
            airNote.text = y.SunHeight <= 0 ? "pores shut" : Rate(y.AirRate) + (y.Holding == Limit.Air ? Red("  least") : "");
            double flow = y.WaterIn - y.WaterOut;
            waterNote.text = y.Holding == Limit.Water ? Red("dry") : y.S.water >= y.Tank && flow >= 0 ? "full" : Math.Abs(flow) < 0.05 ? "steady" : flow > 0 ? "+" + Rate(flow) : Red("\u2013" + Rate(-flow));
            made.text = "Sugar made  " + Rate(y.SugarRate);
            burnt.text = "Burnt to live  " + Rate(y.BurnRate);
            double over = y.SugarRate - y.BurnRate;
            spare.text = over > 0 ? "<color=#2E6B34>To share  " + Rate(over) + "</color>" : Red("None to share");

            verdictAt -= 0.1f;
            if (verdictAt <= 0 || y.Holding != said) // at once for a change of what is scarce, slower for the finer advice
            {
                said = y.Holding;
                string words = Verdict(y);
                if (advice != words) { advice = words; Quill.Balance(verdict, words); verdictAt = 1.5f; }
            }

            pores.Show((float)y.S.pores);
            self.gameObject.SetActive(Grove.S.wisePores);
            self.Choose(y.S.selfPores ? "Wise" : "By hand", y.S.selfPores);

            int asked = 0;
            foreach (int a in y.S.ask) asked += a;
            sharing.text = asked == 0 ? Red("no part is asking for sugar") : "press the circles to ask for more or less";
            string[] names = { "Roots", "Trunk", "Branches", kind.LeafWord, kind.SeedWord };
            for (int i = 0; i < 5; i++)
            {
                rows[i].Name.text = names[i] + "  " + Red(i < 4 ? Scribe.Number(y.S.size[i]) : y.Seeds.ToString());
                rows[i].Effect.text = Effect(y, (Organ)i);
                rows[i].Share.text = asked == 0 ? "\u2013" : Math.Round(100.0 * y.S.ask[i] / asked) + "%";
                for (int p = 0; p < 5; p++) rows[i].Pips[p].sprite = Quill.Art(p < y.S.ask[i] ? "pip_full" : "pip_empty");
            }
            toSeeds.Choose(OnlySeeds(y.S.ask) ? "Back to growing" : "All to seeds", OnlySeeds(y.S.ask));
            sureFor = Mathf.Max(0, sureFor - 0.1f);
            close.Set(sureFor > 0 ? "End the year now?" : kind.CloseWord, y.CanClose);
            for (int i = 0; i < 3; i++) paces[i].Choose(paces[i].Label.text, Book.Game.Pace == i);
        }

        static string Effect(TreeYear y, Organ o)
        {
            switch (o)
            {
                case Organ.Roots: return "drawing " + Rate(y.WaterIn) + " water a second";
                case Organ.Trunk: return y.TrunkNarrow ? Red("too narrow for what the roots find") : "carries water, and stores " + Math.Round(y.Tank);
                case Organ.Branches: return "room for " + Math.Round(y.Spread) + " leaves in the light";
                case Organ.Leaves:
                    string shade = Math.Round(y.Shade * 100) + "% lost to each other's shade";
                    return y.Shade > 0.45 ? Red(shade) : shade;
                default:
                    if (!y.CanClose) return "seeds, if winter came now";
                    int seeds = y.SeedsIfClosed;
                    return seeds + " " + Species.All[y.S.species].IfClosed;
            }
        }

        /// <summary>What is holding the tree back, and what might be done. Only ever advice that would help.</summary>
        static string Verdict(TreeYear y)
        {
            string narrow = y.TrunkNarrow ? "the trunk" : "the roots";
            bool autumn = y.Season >= 2, wise = y.S.selfPores, falling = y.WaterOut > y.WaterIn;
            var kind = Species.All[y.S.species];
            // Feeding a part only helps while there is time left for it to pay.
            string orFeed = autumn ? "." : ", or feed " + narrow + ".", feed = autumn ? "" : " Feed " + narrow + ".";

            if (y.Holding == Limit.Night) return "Night. Without light no sugar is made, but every living part still burns some.";
            if (y.Holding == Limit.Water)
                return y.Now == Weather.Frost ? "The soil is frozen and the tree is dry. Close the pores until it thaweth."
                    : "The tree is dry, and its leaves wilt and fall. Close the pores" + orFeed;

            if (y.CanClose)
            {
                var next = y.DayNumber + 1 < TreeYear.Days ? y.WeatherOn(y.DayNumber + 1) : y.Now;
                if (y.Broadleaf)
                {
                    if (y.Now == Weather.Frost) return "Frost is killing the leaves. Call home what is left of them.";
                    if (y.Now == Weather.Wind) return "The wind is stripping the leaves. Call home what is left of them.";
                    if (next == Weather.Frost) return "Frost cometh tomorrow and will take most of the leaves. It is a good day to call them home.";
                    if (next == Weather.Wind) return "A great wind cometh tomorrow and will strip the leaves. It is a good day to call them home.";
                }
                else
                {
                    if (y.Now == Weather.Wind) return "Seeds go furthest in a great wind. " + kind.CloseWord + " today, or wait and ripen more?";
                    if (next == Weather.Wind) return "A great wind cometh tomorrow, when seeds go furthest.";
                }
            }
            if (autumn && y.Broadleaf && y.Size(Organ.Leaves) < 0.15 * y.S.prime[(int)Organ.Leaves])
                return "Most of the leaves are gone, and little more sugar will be made. The year may as well be closed.";
            if (y.WaterShort)
                return y.Now == Weather.Frost
                    ? wise ? "Frost locketh the water in the soil, and the tree draweth its pores in." : "Frost locketh the water in the soil. Narrow the pores until it thaweth."
                    : wise ? "Water is running low, and the tree draweth its pores in." + feed : "The water will not last the day. Narrow the pores to save it" + orFeed;
            if (y.Holding == Limit.Air)
            {
                if (wise) return "Air is the scarcest. The tree openeth its pores as far as its water alloweth." + feed;
                if (falling && y.DryIn < y.Daylight * 1.5) return "Air is the scarcest, but there is no water to spare for wider pores." + feed;
                if (y.S.pores < 0.93) return "Air is the scarcest, so light goeth to waste. Open the pores to let more in.";
                return "Air is the scarcest, though the pores stand wide." + (autumn ? "" : " More leaves would bring more pores.");
            }
            if (!wise && falling && y.S.pores > y.BestPores + 0.25) return "Light is the scarcest. The pores are wider than they need be, and water escapeth.";
            if (autumn)
            {
                if (y.S.ask[4] < y.S.ask[0] + y.S.ask[1] + y.S.ask[2] + y.S.ask[3]) return "The light is failing. Sugar is better spent on seeds now than on growing.";
                if (!y.Broadleaf && y.Now == Weather.Rain) return "Rain is no weather for seeds. Let them ripen, and wait for a dry day.";
                return "The light is failing with the year, and what sugar is made goeth to the seeds.";
            }
            if (OnlySeeds(y.S.ask)) return "Light is the scarcest. All the sugar goeth to seeds, so the tree groweth no more.";
            return y.Shade > 0.4
                ? "Light is the scarcest. The leaves shade each other: feed the branches to spread them."
                : "Light is the scarcest. More leaves would catch more of it.";
        }
    }
}
