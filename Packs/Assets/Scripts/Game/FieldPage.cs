using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>The year itself: the glade, the cards in hand, the packets for sale, and everything that moves.</summary>
    public sealed partial class FieldPage : Leaf
    {
        const float SideX = 1222, SideW = 340, DeskY = 372, DeskH = 170;
        static readonly float[] StageHeight = { 56, 104, 158, 204 };
        static readonly string[] Lands = { "spring", "summer", "autumn", "winter" };

        sealed class TreeView
        {
            public RectTransform Root;
            public Image Earth, Shade, Gold, Art, Nest, Threads, Ring, Badge;
            public Gauge Life;
            public Text Bough;
            public Outline BoughRim;
            public string Shown = "";
            public int Role = -1;
            public float Pop, Shake, Height = 44, Clear = 1, Swell;
        }

        sealed class BeastView { public RectTransform Rt; public Image Img; public Gauge Life; public float Hurt, LastHp, Step, Size, Low, Dark, From, Gnaw; public Vector2 At; public bool Seen; }
        sealed class HandCard { public CardView View; public Vector2 At; public float Wait; public bool Up; }

        Field F => Folio.Game.Field;
        YearState S => F.S;

        RectTransform glade, ground, sky;
        readonly RectTransform[] rows = new RectTransform[Field.Rows];
        Image land, landBefore, water, gloom;
        readonly TreeView[] trees = new TreeView[Field.Plots];
        readonly List<(int a, int b, Image line)> bonds = new List<(int, int, Image)>();
        readonly Dictionary<int, BeastView> beasts = new Dictionary<int, BeastView>();
        readonly Stack<BeastView> spareBeasts = new Stack<BeastView>();
        readonly Dictionary<Held, HandCard> hand = new Dictionary<Held, HandCard>();
        readonly Stack<CardView> spareCards = new Stack<CardView>();
        Flourish near, over;

        Text season, yearName, sugar, breath, deskCount, deskHint, handNote, aboutTitle, aboutText, compost, pineLife, bossName, wishText;
        RectTransform snail, desk, banner;
        GameObject bossPlate, wishPlate;
        readonly Image[] storms = new Image[8]; // on the track, up to two in each season
        readonly Queue<(string title, string words)> later = new Queue<(string, string)>();
        Text bannerTitle, bannerText;
        CanvasGroup bannerFade;
        Gauge pineGauge, bossGauge, breathGauge;
        Image deskPacket;
        readonly PlateButton[] buy = new PlateButton[Packet.All.Length], pace = new PlateButton[3];
        readonly Text[] packetNames = new Text[Packet.All.Length];
        readonly Image[] packetArt = new Image[Packet.All.Length];
        PlateButton novice, sound, stayButton;
        RectTransform handBox, stayBox;
        Image aboutBadge;
        Text stayWords;
        Image handMark;

        CardView held;               // being dragged
        CardView chosen;             // picked by a press, waiting for a plot
        CardView hovered;
        int over_ = -1;              // the plot under the pointer
        bool pointerIn;
        Vector2 pointer;             // in glade units
        float sweep, sinceOpen, scratchWait, noviceWait, bannerLeft, landFade, refresh, shownSugar;
        Vector2 sweptFrom;
        int newest = -1, fellAt = -1;
        float fellWhen;
        bool staying;
        readonly List<int> stay = new List<int>();
        List<int> mayStay = new List<int>();

        // ---------- laying out the page ----------

        public FieldPage(Folio folio) : base(folio, "Field")
        {
            if (Sheet.Tall) FrameTall();
            else Quill.Picture(Root, "glade_frame", BX - 10, BY - 10, BW + 20, BH + 20);
            glade = Quill.Box(Root, "Glade", BX, BY, BW, BH);
            glade.anchoredPosition = Flip(OnPage(new Vector2(BW / 2, BH / 2)));
            glade.localScale = new Vector3(K, K, 1);
            glade.gameObject.AddComponent<RectMask2D>();
            float wide = Mathf.Max(BW, BH * 1160 / 612); // a tall glade shows the middle of the land
            landBefore = Quill.Picture(glade, "glade_spring", (BW - wide) / 2, 0, wide, BH);
            land = Quill.Picture(glade, "glade_spring", (BW - wide) / 2, 0, wide, BH);
            landBefore.preserveAspect = land.preserveAspect = false;
            ground = Quill.Box(glade, "Ground", 0, 0, BW, BH);
            water = Quill.Picture(ground, "glow", -BW * 0.2f, NearRow - 78, BW * 1.4f, 180);
            water.color = new Color(0.25f, 0.5f, 0.85f, 0.75f);
            float dusk = (FarRow + NearRow) / 2 - 90;
            gloom = Quill.Picture(ground, "glow", -BW * 0.35f, dusk - 60, BW * 1.7f, (BH - dusk) * 2);
            gloom.color = new Color(0.03f, 0.05f, 0.12f, 0.8f);
            water.preserveAspect = gloom.preserveAspect = false;
            for (int p = 0; p < Field.Plots; p++)
                foreach (int q in Field.Beside(p))
                    if (q > p) bonds.Add((p, q, Bond(p, q)));
            for (int r = 0; r < Field.Rows; r++) rows[r] = Quill.Box(glade, "Row " + r, 0, 0, BW, BH);
            for (int p = 0; p < Field.Plots; p++) trees[p] = MakeTree(p);
            sky = Quill.Box(glade, "Sky", 0, 0, BW, BH);
            for (int p = 0; p < Field.Plots; p++)
            {
                // The badge and the count of boughs lie over everything, or the row in front would hide them.
                var foot = At(Field.Col(p), Field.Row(p));
                trees[p].Bough = Quill.Write(sky, Quill.Roman, Sheet.Tall ? 28 : 20, Quill.Gold, TextAnchor.MiddleCenter, foot.x - 50, foot.y - 6, 100, Sheet.Tall ? 32 : 24);
                float sign = Sheet.Tall ? 34 : 26;
                trees[p].Badge = Quill.Picture(sky, "role_attack", foot.x - 34 * Size(Field.Row(p)) - sign, foot.y - sign * 0.38f, sign, sign);
                trees[p].BoughRim = trees[p].Bough.gameObject.AddComponent<Outline>();
                trees[p].BoughRim.effectDistance = new Vector2(1.7f, 1.7f);
            }
            near = new Flourish(sky, BW, Sheet.Tall ? 1.35f : 1);
            var touch = Quill.Fill(glade, Color.clear, 0, 0, BW, BH, true).gameObject.AddComponent<Touch>();
            touch.Moved = at => { pointer = ToGlade(at); pointerIn = true; };
            touch.Left = () => { pointerIn = false; over_ = -1; };
            touch.Pressed = at => { pointer = ToGlade(at); PressPlot(PlotAt(pointer)); };
            if (Sheet.Tall) BindTall();
            else BindWide();
            stayBox.gameObject.SetActive(false);
        }

        void BindWide()
        {
            bossPlate = Quill.Fill(glade, new Color(0.12f, 0.07f, 0.04f, 0.62f), 314, 4, 532, 60).gameObject;
            bossName = Quill.Write(glade, Quill.Roman, 25, Quill.Cream, TextAnchor.MiddleCenter, 280, 8, 600, 30);
            bossName.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            bossGauge = new Gauge(glade, Quill.Rubric, 330, 40, 500, 16);

            // The banner that tells of seasons, weather and great beasts.
            banner = Quill.Picture(glade, "banner", 230, 90, 700, 118, 24).rectTransform;
            bannerFade = banner.gameObject.AddComponent<CanvasGroup>();
            bannerFade.blocksRaycasts = false;
            bannerTitle = Quill.Write(banner, Quill.Roman, 36, Quill.Rubric, TextAnchor.MiddleCenter, 20, 12, 660, 44);
            bannerText = Quill.Write(banner, Quill.Roman, 22, Quill.Ink, TextAnchor.MiddleCenter, 24, 54, 652, 50);
            bannerFade.alpha = 0;
            FitBanner();
            wishPlate = Quill.Fill(glade, new Color(0.12f, 0.07f, 0.04f, 0.55f), 4, 4, 300, 52).gameObject;
            wishText = Quill.Write(wishPlate.transform, Quill.Italic, 19, Quill.Cream, TextAnchor.MiddleLeft, 10, 0, 284, 52);

            // The year, above the glade.
            season = Quill.Write(Root, Quill.Roman, 36, Quill.Rubric, TextAnchor.MiddleLeft, 44, 20, 150, 44);
            yearName = Quill.Write(Root, Quill.Italic, 18, Quill.Ink, TextAnchor.MiddleLeft, 178, 20, 190, 44);
            BindTrack();
            pineLife = Quill.Write(Root, Quill.Roman, 19, Quill.Ink, TextAnchor.MiddleRight, 880, 18, 318, 24);
            pineGauge = new Gauge(Root, Quill.Green, 960, 44, 238, 14);

            // Sugar.
            Quill.Picture(Root, "drop_gold", SideX, 22, 48, 48);
            sugar = Quill.Write(Root, Quill.Roman, 44, Quill.Ink, TextAnchor.MiddleLeft, SideX + 56, 18, 200, 54);
            breath = Quill.Write(Root, Quill.Italic, 20, Quill.Ink, TextAnchor.MiddleRight, SideX + 150, 22, SideW - 150, 46);
            breathGauge = new Gauge(Root, new Color32(0xD9, 0xA8, 0x3A, 255), SideX, 74, SideW, 8);

            // The seedsman's packets.
            for (int i = 0; i < Packet.All.Length; i++)
            {
                int k = i;
                float y = 94 + i * 68;
                Quill.Picture(Root, "plate", SideX, y, SideW, 64, 6);
                packetArt[i] = Quill.Picture(Root, "packet_" + i, SideX + 4, y + 3, 50, 58);
                packetNames[i] = Quill.Write(Root, Quill.Roman, 21, Quill.Ink, TextAnchor.MiddleLeft, SideX + 58, y + 2, 176, 60);
                buy[i] = Quill.Button(Root, SideX + SideW - 104, y + 10, 98, 44, 23, () => Buy(k));
            }

            // The desk, where packets wait to be opened.
            desk = Quill.Picture(Root, "desk", SideX, DeskY, SideW, DeskH, 10).rectTransform;
            deskPacket = Quill.Picture(desk, "packet_0", 14, 10, 124, 150);
            deskHint = Quill.Write(desk, Quill.Italic, 22, Quill.Cream, TextAnchor.MiddleCenter, 146, 14, 180, 96);
            deskCount = Quill.Write(desk, Quill.Roman, 26, Quill.Gold, TextAnchor.MiddleCenter, 146, 112, 180, 40);
            var sweepTouch = Quill.Fill(desk, Color.clear, 0, 0, SideW, DeskH, true).gameObject.AddComponent<Touch>();
            sweepTouch.Moved = at =>
            {
                if (sweptFrom != Vector2.zero) sweep += (at - sweptFrom).magnitude / Folio.Page.lossyScale.x;
                sweptFrom = at;
                if (sweep > 90) Unseal();
            };
            sweepTouch.Left = () => { sweptFrom = Vector2.zero; sweep = 0; };
            sweepTouch.Pressed = at => OpenAll();

            // What the pointer rests on.
            Quill.Picture(Root, "plate", SideX, 552, SideW, 232, 6);
            aboutTitle = Quill.Write(Root, Quill.Roman, 28, Quill.Rubric, TextAnchor.MiddleLeft, SideX + 12, 558, SideW - 58, 32);
            aboutBadge = Quill.Picture(Root, "role_attack", SideX + SideW - 42, 557, 36, 36);
            aboutText = Quill.Write(Root, Quill.Roman, 20, Quill.Ink, TextAnchor.UpperLeft, SideX + 12, 592, SideW - 22, 188);
            // An old tree with neighbours and a guest has much to tell: the words shrink until they fit.
            foreach (var t in new[] { aboutTitle, aboutText })
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 14;
                t.resizeTextMaxSize = t.fontSize;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }

            for (int i = 0; i < 3; i++) { int k = i; pace[i] = Quill.Button(Root, SideX + i * 50, 794, 46, 40, 20, () => { Folio.Game.Pace = k; Refresh(); }); }
            novice = Quill.Button(Root, SideX + 154, 794, SideW - 154, 40, 18, NextNovice);
            Quill.Button(Root, SideX, 840, 116, 40, 18, ToHerbal).Label.text = "The Herbal";
            BindFeedback(Root, SideX + 240, 840, 100, 40, 18);
            sound = Quill.Button(Root, SideX + 122, 840, 112, 40, 18, () => { Folio.Mute(); Refresh(); });

            // The hand.
            handBox = Quill.Box(Root, "Hand", 0, 0, 1600, 900);
            handMark = Quill.Picture(handBox, "compost", 1094, HandY + 6, 104, 118, 0, true);
            handMark.gameObject.AddComponent<Touch>().Pressed = at => { if (chosen) { ToCompost(chosen); chosen = null; } };
            handNote = Quill.Write(handBox, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleCenter, 60, HandY + 40, 1000, 70);
            handNote.transform.SetAsFirstSibling();
            compost = Quill.Write(handBox, Quill.Italic, 18, Quill.Ink, TextAnchor.MiddleCenter, 1080, HandY + 122, 130, 40);
            over = new Flourish(Quill.Box(Root, "Over", 0, 0, 1600, 900), 1600);
            stayBox = Quill.Box(Root, "Stay", 0, 0, 1600, 900);
            Quill.Write(stayBox, Quill.Roman, 36, Quill.Rubric, TextAnchor.MiddleCenter, 60, 704, 1120, 46, "Which tree shall stand for ever?");
            stayWords = Quill.Write(stayBox, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleCenter, 60, 750, 1120, 34);
            stayButton = Quill.Button(stayBox, 420, 796, 400, 66, 28, StayDone);
        }

        void BindTrack()
        {
            Color[] shades = { new Color32(0x8C, 0xAE, 0x5A, 255), new Color32(0x3F, 0x80, 0x45, 255), new Color32(0xC9, 0x7A, 0x2C, 255), new Color32(0xD9, 0xE4, 0xEE, 255) };
            Quill.Fill(Root, Quill.Ink, TrackX - 2, TrackY - 2, TrackW + 4, 14);
            for (int i = 0; i < 4; i++)
            {
                Quill.Fill(Root, shades[i], TrackX + i * TrackW / 4, TrackY, TrackW / 4 - 2, 10);
                for (int k = 0; k < 2; k++) storms[i * 2 + k] = Quill.Fill(Root, new Color(0.16f, 0.1f, 0.06f, 0.5f), TrackX, TrackY, 10, 10);
            }
            snail = Quill.Picture(Root, "snail", TrackX, TrackY - 28, 42, 28).rectTransform;
        }

        /// <summary>What a land does may take three lines, where a season takes one.</summary>
        void FitBanner()
        {
            bannerText.resizeTextForBestFit = true;
            bannerText.resizeTextMinSize = 14;
            bannerText.resizeTextMaxSize = bannerText.fontSize;
            bannerText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>When bad weather will come, and on the heath the fire, for the land as it is this year.</summary>
        void MarkTrack()
        {
            float quarter = TrackW / 4;
            for (int i = 0; i < 4; i++)
            {
                var (first, second) = F.Storms(i);
                bool fire = i == 1 && F.Is(Rule.Fire);
                for (int k = 0; k < 2; k++)
                {
                    double at = fire ? F.Length(i) / 2 : k == 0 ? first : second;
                    var mark = storms[i * 2 + k];
                    mark.enabled = at > 0 && !(fire && k == 1);
                    mark.color = fire ? (Color)new Color32(0xD8, 0x3A, 0x1A, 255) : new Color(0.16f, 0.1f, 0.06f, 0.5f);
                    if (mark.enabled) Quill.Place(mark.rectTransform, TrackX + (i + (float)(at / F.Length(i))) * quarter, TrackY, fire ? 7 : (float)(Field.WeatherFor / F.Length(i)) * quarter, 10);
                }
            }
        }

        /// <summary>Every wood has a land of its own, painted in four seasons.</summary>
        string LandArt(int season)
        {
            string own = "glade_" + Wood.All[S.wood].Id + "_" + Lands[season];
            return Quill.Has(own) ? own : "glade_" + Lands[season];
        }

        /// <summary>What the novice does, by the number kept in the save: 0 rests, 1 plants, 2 plants and buys, 3 feeds only the trees that stand.</summary>
        static readonly (string button, string title, string words)[] Novices =
        {
            ("Let a novice help", "The Novice Rests", "Every card waits for you."),
            ("Novice plants cards", "The Novice Plants", "Every card goes where the novice thinks best. You buy and open the packets."),
            ("Novice does it all", "The Novice Does It All", "It buys, opens and plants, and you may watch."),
            ("Novice feeds trees", "The Novice Feeds Your Trees", "A card goes to a tree of its own kind, if one stands. New kinds wait for you."),
        };

        void NextNovice()
        {
            // From the least help to the most.
            int now = Chronicle.S.novice = new[] { 3, 2, 0, 1 }[Chronicle.S.novice];
            if (!staying) Banner(Novices[now].title, Novices[now].words);
            Refresh();
        }
        void ToHerbal() { Folio.Game.Save(); Folio.ToHerbal(); }

        /// <summary>Where a plot or creature stands, in glade units: the foot of it.</summary>
        static Vector2 At(double x, double y)
        {
            float t = (float)y / 2;
            return new Vector2(BW / 2 + (float)(x - 3) * Mathf.Lerp(FarGap, NearGap, t), Mathf.Lerp(FarRow, NearRow, t));
        }
        static float Size(double y) => Mathf.Lerp(0.84f, 1.08f, (float)y / 2);
        static Vector2 OnPage(Vector2 g) => g * K + new Vector2(BX, BY);
        static Vector2 Flip(Vector2 v) => new Vector2(v.x, -v.y);

        Vector2 ToGlade(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(glade, screen, null, out var p);
            return new Vector2(p.x + BW / 2, BH / 2 - p.y);
        }

        Vector2 ToPage(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var p);
            return new Vector2(p.x + Sheet.W / 2, Sheet.H / 2 - p.y);
        }

        static int PlotAt(Vector2 g)
        {
            int best = -1;
            float near = 84;
            for (int p = 0; p < Field.Plots; p++)
            {
                var d = g - (At(Field.Col(p), Field.Row(p)) - new Vector2(0, 38));
                // On an upright page the rows stand further apart than the trees in a row.
                float far = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y) * (Sheet.Tall ? NearGap / (NearRow - FarRow) * 2 : 1));
                if (far < near) { near = far; best = p; }
            }
            return best;
        }

        Image Bond(int p, int q)
        {
            Vector2 a = At(Field.Col(p), Field.Row(p)), b = At(Field.Col(q), Field.Row(q));
            var line = Quill.Fill(ground, Quill.Gold, 0, 0, (b - a).magnitude, 4);
            line.rectTransform.anchoredPosition = Flip((a + b) / 2);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            return line;
        }

        TreeView MakeTree(int p)
        {
            var at = At(Field.Col(p), Field.Row(p));
            var v = new TreeView { Root = Quill.Box(rows[Field.Row(p)], "Plot " + p, 0, 0, 10, 10) };
            v.Root.anchoredPosition = Flip(at);
            v.Root.localScale = Vector3.one * Size(Field.Row(p));
            v.Ring = Foot(v.Root, "plot_ring", 120, 44, 14);
            v.Earth = Foot(v.Root, "earth", 80, 27, 11);
            v.Earth.color = new Color(1, 1, 1, 0.78f);
            v.Shade = Foot(v.Root, "shadow", 96, 26, 10);
            v.Threads = Foot(v.Root, "threads", 96, 40, 14);
            v.Gold = Foot(v.Root, "glow", 190, 190, 40);
            v.Gold.color = new Color(1, 0.8f, 0.3f, 0.5f);
            v.Art = Foot(v.Root, "shadow", 100, 100, 0);
            v.Nest = Foot(v.Root, "shadow", 46, 46, 0);
            v.Life = new Gauge(v.Root, Quill.Green, -30, 14, 70, 9);
            return v;
        }

        /// <summary>A picture that stands on its foot, sunk below the ground line by a little.</summary>
        static Image Foot(Transform parent, string art, float w, float h, float sunk)
        {
            var img = Quill.Picture(parent, art, 0, 0, w, h);
            img.rectTransform.pivot = new Vector2(0.5f, 0);
            img.rectTransform.anchoredPosition = new Vector2(5, -5 - sunk);
            return img;
        }

        // ---------- opening ----------

        public override void Opened()
        {
            shownSugar = (float)S.sugar;
            land.sprite = landBefore.sprite = Quill.Art(LandArt(S.season));
            // The Old Heart is painted as itself, so what it is this year must be laid over it.
            water.enabled = F.Is(Rule.Wet) && !Quill.Has("glade_stream_spring") || F.Is(Rule.Wet) && S.wood == Wood.Heart;
            gloom.enabled = F.Is(Rule.Dark) && (S.wood == Wood.Heart || !Quill.Has("glade_dell_spring"));
            MarkTrack();
            if (S.time == 0) { later.Clear(); Banner(Wood.All[S.wood].Name, LandWords()); ForetellBeast(); }
            Refresh();
        }

        /// <summary>What the land does this year, in the words of the wood it is like.</summary>
        string LandWords()
        {
            if (S.wood != Wood.Heart) return Wood.All[S.wood].Says;
            string words = "";
            foreach (var r in Wood.Natures) if (F.Is(r)) words += (words == "" ? "This year it is like " : " and ") + Lower(Wood.Of(r).Name);
            return words + ".";
        }
        static string Lower(string the) => the.StartsWith("The ") ? "t" + the.Substring(1) : the;

        /// <summary>Clears away everything of the year before.</summary>
        public void Fresh()
        {
            near.Clear();
            over.Clear();
            foreach (var b in beasts.Values) Put(b);
            beasts.Clear();
            foreach (var c in hand.Values) Put(c.View);
            hand.Clear();
            held = chosen = hovered = null;
            newest = -1;
            staying = opening = false;
            stay.Clear();
            told = toldPacket = -1;
            stayBox.gameObject.SetActive(false);
            handBox.gameObject.SetActive(true);
            foreach (var t in trees) { t.Shown = ""; t.Pop = 0; }
        }

        void Put(BeastView b) { b.Rt.gameObject.SetActive(false); spareBeasts.Push(b); }
        void Put(CardView c) { c.gameObject.SetActive(false); spareCards.Push(c); }

        // ---------- each frame ----------

        public override void Frame(float dt, float moved)
        {
            if (S.plots[0] == null) return;
            Novice(moved);
            Tell();
            sinceOpen += dt;
            over_ = pointerIn && !held ? PlotAt(pointer) : held ? over_ : -1;
            if (pointerIn && !held && moved > 0 && (scratchWait -= dt) <= 0)
            {
                // The pointer is a pen: it scratches whatever it rests on.
                scratchWait = 0.3f;
                double y = Mathf.InverseLerp(FarRow, NearRow, pointer.y + 26) * 2, x = 3 + (pointer.x - BW / 2) / Mathf.Lerp(FarGap, NearGap, (float)y / 2);
                // On the picture of a great beast it finds the beast, which may still be a little behind.
                foreach (var b in S.beasts) if (b == bossThere && (bossAt - At(x, y)).magnitude < 0.59f * NearGap) { x = b.x; y = b.y; }
                if (F.Scratch(x, y)) { Folio.Sounds.Play("pen", 1, 0.1f); near.Puff("scratch", pointer, 0.25f, 34, 46, Quill.Ink); }
            }
            PlaceTrees(dt, moved);
            PlaceBeasts(dt, moved);
            PlaceHand(dt);
            near.Frame(dt);
            over.Frame(dt);

            landFade = Mathf.Max(0, landFade - dt / 1.5f);
            land.color = new Color(1, 1, 1, 1 - landFade);
            bannerLeft -= dt;
            if (bannerLeft <= 0 && later.Count > 0 && !staying) { var (t, w) = later.Dequeue(); Banner(t, w); }
            bannerFade.alpha = Mathf.Clamp01(Mathf.Min(bannerLeft * 2, 1));
            shownSugar = Mathf.Lerp(shownSugar, (float)S.sugar, 1 - Mathf.Exp(-9 * dt));
            sugar.text = Scribe.Number(Mathf.Abs(shownSugar - (float)S.sugar) < 1 ? S.sugar : shownSugar);
            breathGauge.Show(S.breath / Field.Breath);
            float along = (S.season + (S.bossOut ? 1 : (float)(S.seasonTime / F.Length(S.season)))) / 4;
            snail.anchoredPosition = new Vector2(TrackX + along * TrackW - 4, 13 - TrackY + (moved > 0 ? Mathf.Sin(Time.unscaledTime * 3) : 0));
            deskPacket.rectTransform.localScale = Vector3.one * (1 + (S.waiting.Count > 0 ? 0.03f * Mathf.Sin(Time.unscaledTime * 4) + 0.1f * sweep / 90 : 0));
            if (opening && sinceOpen > 0.45f && !Full) Unseal();
            if ((refresh -= dt) <= 0) Refresh();
            if (S.over && !staying && !Folio.Reading && Chronicle.S.inYear) YearOver();
        }

        void Novice(float moved)
        {
            if (Chronicle.S.novice == 0 || moved <= 0 || held || S.over || (noviceWait -= moved) > 0) return;
            noviceWait = 1.1f;
            if (Chronicle.S.novice == 3) { noviceWait = 0.7f; Feed(); return; }
            if (S.hand.Count > 0) { Steward.PlayOne(F); return; }
            if (Chronicle.S.novice < 2) return;
            if (S.waiting.Count > 0) { Unseal(); return; }
            int next = Steward.Packet(F);
            if (next >= 0) Buy(next);
        }

        /// <summary>Lays the first card in the hand that has a tree or a helper of its own kind to go to.</summary>
        void Feed()
        {
            var mine = chosen ? HeldOf(chosen) : null;
            for (int i = 0; i < S.hand.Count; i++)
            {
                if (S.hand[i] == mine || Card.All[S.hand[i].card].Sort == Sort.Sky) continue;
                int own = Own(S.hand[i]);
                if (own >= 0 && F.Play(i, own)) return;
            }
        }

        /// <summary>Where a card would make one of its own kind grow, best place first, or -1. A card of the sky may go anywhere.</summary>
        int Own(Held h)
        {
            if (h == null) return -1;
            if (Card.All[h.card].Sort == Sort.Sky) return Field.First;
            int best = -1;
            double most = 0;
            for (int p = 0; p < Field.Plots; p++)
            {
                if (F.Would(h, p) != Field.Use.Grow) continue;
                double good = Steward.Score(F, h, p);
                if (best < 0 || good > most) { most = good; best = p; }
            }
            return best;
        }

        void PlaceTrees(float dt, float moved)
        {
            float breathing = 1 + 0.012f * Mathf.Sin((float)(S.breath / Field.Breath) * Mathf.PI * 2);
            var card = held ? HeldOf(held) : chosen ? HeldOf(chosen) : null;
            bool weather = F.Weather, stony = S.bossOut && F.Closing.Trick == Trick.Stone;
            // A tree that stands before the one being looked at lets it show through.
            int look = Look, behind = look >= 0 && !staying ? look + Field.Cols : -1;
            bool snow = S.season == 3;
            int own = chosen && !held && over_ < 0 && Card.All[card.card].Sort != Sort.Sky ? Own(card) : -1; // where a second press sends it
            for (int p = 0; p < Field.Plots; p++)
            {
                var v = trees[p];
                var t = S.plots[p];
                bool may = card != null && Card.All[card.card].Sort != Sort.Sky && F.Would(card, p) != Field.Use.No;
                bool canStay = staying && stay.Contains(p);
                bool bright = staying && mayStay.Contains(p);
                v.Ring.enabled = bright || may || card == null && p == look && !staying;
                v.Ring.color = bright ? canStay ? new Color(1, 0.8f, 0.2f, 1) : new Color(1, 0.95f, 0.75f, 0.6f) : p == look ? (may && F.Would(card, p) == Field.Use.Replace ? new Color(1, 0.35f, 0.25f, 1) : new Color(1, 0.9f, 0.5f, 1)) : p == own ? new Color(1, 0.8f, 0.2f, 1) : new Color(1, 1, 0.85f, 0.45f);
                bool any = !t.Empty;
                if (v.Art.gameObject.activeSelf != any)
                {
                    v.Art.gameObject.SetActive(any); v.Shade.gameObject.SetActive(any); v.Earth.gameObject.SetActive(false);
                    v.Life.Root.SetActive(false); v.Bough.text = "";
                    v.Nest.gameObject.SetActive(false); v.Threads.gameObject.SetActive(false); v.Gold.gameObject.SetActive(false);
                }
                v.Badge.enabled = any;
                if (!any) { v.Shown = ""; continue; }

                var c = Card.All[t.card];
                if (v.Role != (int)c.Role) { v.Role = (int)c.Role; v.Badge.sprite = Quill.Art(CardView.Badge(c)); }
                string art = CardView.TreeArt(t.card, t.stage, S.season);
                if (v.Shown != art) { v.Art.sprite = Quill.Art(art); v.Shown = art; }
                float next = t.stage < 3 ? Mathf.Clamp01((float)(t.grown / c.Seconds[t.stage])) : 0;
                float tall = StageHeight[t.stage] * (1 + 0.3f * next) * (t.first ? 1.12f : 1) + Mathf.Min(24, t.rings * 1.5f);
                v.Height = Mathf.Lerp(v.Height, tall, 1 - Mathf.Exp(-5 * dt));
                v.Pop = Mathf.Max(0, v.Pop - dt * 2);
                v.Shake = Mathf.Max(0, v.Shake - dt * 3);
                float swell = 1 + 0.35f * v.Pop * Mathf.Sin(v.Pop * Mathf.PI * 2.5f);
                var rt = v.Art.rectTransform;
                rt.sizeDelta = new Vector2(v.Height * 1.1f, v.Height);
                rt.localScale = new Vector3(breathing * (2 - swell), swell, 1);
                bool caught = weather && !F.Sheltered(p);
                float lean = v.Shake * 4 * Mathf.Sin(Time.unscaledTime * 40) + (weather && S.season == 2 ? 5 * Mathf.Sin(Time.unscaledTime * 5 + p) * (caught ? 1.6f : 0.6f) : 0);
                rt.localRotation = Quaternion.Euler(0, 0, lean);
                v.Art.color = t.asleep > 0 && stony ? new Color(0.6f, 0.6f, 0.58f) : t.asleep > 60 ? new Color(0.5f, 0.68f, 1f) : t.asleep > 0 || caught && S.season != 2 ? new Color(0.66f, 0.76f, 1f) : staying && !bright ? new Color(0.4f, 0.36f, 0.33f, 0.55f) : Color.white;
                bool before = p == behind || behind >= 0 && t.stage > 1 && (p == behind - 1 && Field.Col(look) > 0 || p == behind + 1 && Field.Col(look) < Field.Cols - 1);
                v.Clear = Mathf.MoveTowards(v.Clear, !before ? 1 : p == behind ? 0.35f : 0.7f, dt * 4);
                if (v.Clear < 1) { var see = v.Art.color; see.a *= v.Clear; v.Art.color = see; }
                v.Earth.gameObject.SetActive(t.stage == 0);
                v.Shade.rectTransform.sizeDelta = new Vector2(v.Height * 0.7f, 22);
                v.Gold.gameObject.SetActive(t.gilt);
                if (t.gilt) v.Gold.rectTransform.sizeDelta = Vector2.one * v.Height * 1.25f;
                v.Threads.gameObject.SetActive(t.threads);
                v.Nest.gameObject.SetActive(t.helper >= 0);
                if (t.helper >= 0)
                {
                    v.Nest.sprite = Quill.Art("card_" + Card.All[t.helper].Id);
                    v.Nest.rectTransform.anchoredPosition = new Vector2(5 + v.Height * 0.3f, -5 + (OnGround(Card.All[t.helper]) ? -8 : v.Height * 0.42f) + 2 * Mathf.Sin(Time.unscaledTime * 2.2f + p));
                }
                int max = F.MaxHealth(p);
                bool hurt = t.hp < max - 0.5;
                v.Life.Root.SetActive(hurt);
                if (hurt) v.Life.Show(t.hp / max);
                string bough = (t.old ? "\u2022" : "") + (t.rings > 0 ? Scribe.Roman(t.rings) : "") + (t.old ? "\u2022" : "");
                if (v.Bough.text != bough) v.Bough.text = bough;
                if (bough != "")
                {
                    v.Swell = Mathf.Max(0, v.Swell - dt * 1.5f);
                    v.Bough.rectTransform.localScale = Vector3.one * (1 + 0.9f * v.Swell);
                    Ink(v.Bough, v.BoughRim, snow);
                }
            }
            foreach (var (a, b, line) in bonds)
            {
                var s = S.plots[a]; var o = S.plots[b];
                bool on = !s.Empty && !o.Empty && s.card != o.card && (s.stage > 1 || o.stage > 1);
                line.enabled = on;
                if (on) line.color = new Color(0.97f, 0.83f, 0.42f, 0.28f + 0.4f * Mathf.Exp(-(float)S.breath * 1.6f));
            }
        }

        /// <summary>Helpers that live at the foot of a tree and not among its branches.</summary>
        static bool OnGround(Card c) => c.Strike == Strike.Row || c.Strike == Strike.Drive || c.Strike == Strike.Spear || c.Id == "fox";

        static readonly Color DarkGold = new Color(0.42f, 0.16f, 0.04f), PaleRim = new Color(1, 0.97f, 0.88f);
        /// <summary>Gold with a dark edge everywhere but on snow, where it is dark with a pale edge.</summary>
        static void Ink(Text words, Outline rim, bool snow)
        {
            words.color = snow ? DarkGold : Quill.Gold;
            rim.effectColor = snow ? PaleRim : Flourish.DarkRim;
        }

        static readonly Dictionary<string, float> BeastSize = new Dictionary<string, float>
        {
            { "caterpillar", 46 }, { "snail", 58 }, { "hare", 66 }, { "beetle", 44 }, { "stag", 124 }, { "wolf", 98 },
            { "greatsnail", 190 }, { "drake", 220 }, { "hareking", 200 }, { "wyrm", 240 },
            { "pike", 210 }, { "beaver", 200 }, { "cockatrice", 200 }, { "giant", 250 }, { "salamander", 220 }, { "phoenix", 230 }, { "toadking", 190 }, { "nightmare", 230 },
            { "siren", 200 }, { "griffin", 230 }, { "boar", 200 }, { "unicorn", 230 }, { "ibex", 200 }, { "winterking", 240 }, { "sevenheads", 280 },
        };

        // The great beast that is or last was on the page, and where its picture stands.
        Beast bossThere;
        Vector2 bossAt;

        static double SeenAt(Beast b, BeastView v)
        {
            double gap = Mathf.Lerp(FarGap, NearGap, (float)b.y / 2);
            return b.Seen(v.From, 3 - BW / 2 / gap, v.Size * Size(b.y) * 0.47 / gap);
        }

        /// <summary>Where something that happened at a place is shown: what happens to a great beast, on its picture.</summary>
        Vector2 Shown(double x, double y) => bossThere != null && Math.Abs(x - bossThere.x) < 0.08 && Math.Abs(y - bossThere.y) < 0.08 ? bossAt : At(x, y);

        void PlaceBeasts(float dt, float moved)
        {
            foreach (var v in beasts.Values) v.Seen = false;
            Beast boss = null;
            // The creatures leave the page while an old tree is chosen.
            if (!staying) foreach (var b in S.beasts)
            {
                var kind = b.Kind;
                if (kind.Boss) boss = b;
                float lunge = 0;
                bool fresh = !beasts.TryGetValue(b.id, out var v);
                if (fresh)
                {
                    if (spareBeasts.Count > 0) v = spareBeasts.Pop();
                    else
                    {
                        v = new BeastView { Img = Quill.Picture(rows[0], "shadow", 0, 0, 10, 10) };
                        v.Rt = v.Img.rectTransform;
                        v.Rt.pivot = new Vector2(0.5f, 0);
                        v.Life = new Gauge(v.Rt, Quill.Rubric, 0, -8, 40, 7);
                    }
                    beasts[b.id] = v;
                    v.Size = BeastSize[kind.Id] * (!Sheet.Tall ? 1 : kind.Boss ? 1.1f : 1.3f);
                    v.Img.sprite = Quill.Art((kind.Boss ? "boss_" : "beast_") + kind.Id);
                    v.Rt.sizeDelta = new Vector2(v.Size, v.Size);
                    v.At = At(b.x, b.y);
                    v.LastHp = (float)b.hp;
                    v.Hurt = v.Low = v.Dark = v.Gnaw = 0;
                    v.From = Mathf.Min((float)b.In, -1.2f);
                    v.Rt.gameObject.SetActive(true);
                }
                v.Seen = true;
                int row = Mathf.Clamp(Mathf.RoundToInt((float)b.y), 0, 2);
                if (v.Rt.parent != rows[row]) v.Rt.SetParent(rows[row], false);
                float spread = kind.Boss ? 0 : 1;
                var to = At(b.x, b.y) + new Vector2((b.id * 37 % 23 - 11) * spread, (b.id * 53 % 19 - 5) * spread + 8);
                if (kind.Boss)
                {
                    double seen = SeenAt(b, v);
                    to.x = At(b.side < 0 ? seen : Field.Cols - 1 - seen, b.y).x;
                    if (fresh) v.At = to;
                    bossThere = b;
                    bossAt = v.At;
                    // What holds it up is seen: it lunges at the tree that it bites.
                    int bitten = F.Bites(b);
                    if (bitten >= 0)
                    {
                        lunge = -b.side * 18 * Mathf.Max(0, Mathf.Sin(v.Step));
                        if ((v.Gnaw -= moved) <= 0)
                        {
                            v.Gnaw = 0.5f;
                            trees[bitten].Shake = 1;
                            near.Puff("scratch", At(Field.Col(bitten), Field.Row(bitten)) - new Vector2(0, 45), 0.35f, 60, 120, Quill.Rubric);
                        }
                    }
                }
                float went = (to - v.At).magnitude;
                v.At = Vector2.Lerp(v.At, to, 1 - Mathf.Exp(-14 * dt));
                bool walking = went > 0.05f * v.Size * dt;
                v.Step += moved * (walking ? (float)kind.Speed * 26 + 3 : 9);
                float hop = Mathf.Abs(Mathf.Sin(v.Step)) * (kind.Boss ? 5 : 7);
                v.Rt.anchoredPosition = Flip(v.At + new Vector2(lunge, -hop));
                if (b.hp < v.LastHp - 0.01f && v.Hurt < 0.05f) v.Hurt = 1;
                v.LastHp = (float)b.hp;
                v.Hurt = Mathf.Max(0, v.Hurt - dt * 6);
                float s = Size(b.y) * (1 + 0.1f * v.Hurt);
                bool low = b.away > 0 && kind.Trick == Trick.Kneel, under = b.away > 0 && kind.Trick == Trick.Dive;
                v.Low = Mathf.MoveTowards(v.Low, low ? 0.32f : 0, dt * 2);
                v.Rt.localScale = new Vector3(b.side < 0 ? s : -s, s * (1 - v.Low), 1);
                v.Img.color = under ? new Color(0.45f, 0.7f, 1, 0.35f) : low ? new Color(0.72f, 0.72f, 0.72f) : b.slow > 0 ? new Color(1, 0.86f, 0.55f) : Color.Lerp(Color.white, new Color(1, 0.45f, 0.4f), v.Hurt);
                if (kind.Trick == Trick.Dark && (v.Dark -= moved) <= 0) { v.Dark = 0.35f; near.Puff("glow", to - new Vector2(0, 80), 1.6f, 380, 620, new Color(0.03f, 0.03f, 0.12f, 0.5f)); }
                bool show = b.hp < b.max && !kind.Boss;
                v.Life.Root.SetActive(show);
                if (show) v.Life.Show(b.hp / b.max);
            }
            List<int> gone = null;
            foreach (var kv in beasts) if (!kv.Value.Seen) { (gone ??= new List<int>()).Add(kv.Key); Put(kv.Value); }
            if (gone != null) foreach (int id in gone) beasts.Remove(id);
            bossGauge.Root.SetActive(boss != null);
            bossPlate.SetActive(boss != null);
            bossName.text = boss == null ? "" : boss.Kind.Name + (F.Rage > 1 ? ", raging" : "");
            if (boss != null) bossGauge.Show(boss.hp / boss.max);
        }

        Held HeldOf(CardView v) { foreach (var kv in hand) if (kv.Value.View == v) return kv.Key; return null; }

        void PlaceHand(float dt)
        {
            // Cards that were played by any means leave; new ones arrive from the desk.
            List<Held> gone = null;
            foreach (var kv in hand) if (!S.hand.Contains(kv.Key)) (gone ??= new List<Held>()).Add(kv.Key);
            if (gone != null) foreach (var h in gone)
            {
                var v = hand[h].View;
                if (held == v) held = null;
                if (chosen == v) chosen = null;
                if (hovered == v) hovered = null;
                Put(v);
                hand.Remove(h);
            }
            int n = S.hand.Count, fresh = 0, place = 3;
            float gap = n < 2 ? 0 : Mathf.Min(120 * CardS, (HandW - CardView.W * CardS) / (n - 1));
            for (int i = 0; i < n; i++)
            {
                var h = S.hand[i];
                if (!hand.TryGetValue(h, out var c))
                {
                    var view = spareCards.Count > 0 ? spareCards.Pop() : MakeHandCard();
                    view.gameObject.SetActive(true);
                    view.Show(h.card, h.gilt);
                    view.FaceUp(false);
                    c = hand[h] = new HandCard { View = view, At = DeskAt, Wait = 0.12f * fresh++ };
                    if (laidAgain) { c.Up = true; view.FaceUp(true); } // it was in the hand before
                }
                if (!c.Up)
                {
                    if ((c.Wait -= dt) > -0.22f) { if (c.Wait > 0) { c.View.Rt.anchoredPosition = Flip(c.At); c.View.Rt.localScale = Vector3.one * 0.9f * CardS; continue; } }
                    else
                    {
                        c.Up = true;
                        c.View.FaceUp(true);
                        Folio.Sounds.Play("card", 1, 0.1f);
                        if (h.gilt) { Folio.Sounds.Play("gild"); over.Puff("glow", c.At, 0.9f, 80, 330, new Color(1, 0.85f, 0.35f, 0.9f)); }
                    }
                }
                var to = new Vector2(HandX + CardView.W * CardS / 2 + i * gap, HandY + CardView.H * CardS / 2 - (c.View == hovered || c.View == chosen ? 16 : 0));
                if (c.View != held) c.At = Vector2.Lerp(c.At, to, 1 - Mathf.Exp(-13 * dt));
                c.View.Rt.anchoredPosition = Flip(c.At);
                float flip = c.Up ? 1 : Mathf.Abs(Mathf.Cos(Mathf.Clamp01(-c.Wait / 0.22f) * Mathf.PI / 2)) + 0.05f;
                float s = (c.View == held ? HeldS : 1) * CardS;
                c.View.Rt.localScale = new Vector3(s * flip, s, 1);
                if (c.View == held) continue; // a carried card stays above the others
                if (c.View.Rt.GetSiblingIndex() != place) c.View.Rt.SetSiblingIndex(place);
                place++;
            }
            laidAgain = false;
        }

        CardView MakeHandCard()
        {
            var v = CardView.Make(handBox, 0, 0);
            v.Entered = c => { hovered = c; Refresh(); };
            v.Left = c => { if (hovered == c) hovered = null; };
            v.Pressed = c =>
            {
                told = toldPacket = -1;
                // The second press sends a card to a tree of its own kind; where there is none it only lets the card go.
                int own = chosen == c ? Own(HeldOf(c)) : -1;
                chosen = chosen == c ? null : c;
                if (own >= 0) PlayOn(c, own);
                else { Folio.Sounds.Play("touch"); Refresh(); }
            };
            v.Lifted = c => { held = c; chosen = null; told = toldPacket = -1; c.Rt.SetAsLastSibling(); };
            v.Carried = (c, at) =>
            {
                if (held != c) return;
                var aim = Aim(at);
                foreach (var h in hand.Values) if (h.View == c) h.At = ToPage(aim) - new Vector2(0, aim == at ? 0 : 26 + CardView.H * CardS * HeldS / 2);
                var g = ToGlade(aim);
                over_ = g.x > 0 && g.y > 0 && g.x < BW && g.y < BH ? PlotAt(g) : -1;
                Heap(over_ < 0 && CompostBox.Contains(ToPage(at)));
                refresh = 0;
            };
            v.Dropped = (c, at) =>
            {
                if (held != c) return;
                held = null;
                Heap(false);
                var g = ToGlade(Aim(at));
                if (g.x > 0 && g.y > 0 && g.x < BW && g.y < BH) PlayOn(c, PlotAt(g));
                else if (CompostBox.Contains(ToPage(at))) ToCompost(c);
            };
            return v;
        }

        /// <summary>On an upright page the heap swells while a card is held over it.</summary>
        void Heap(bool on)
        {
            overHeap = on && Sheet.Tall;
            handMark.rectTransform.localScale = Vector3.one * (overHeap ? 1.18f : 1);
        }

        /// <summary>A finger hides what is under it, so a card that it carries goes where a point a little above the finger is.</summary>
        Vector2 Aim(Vector2 screen) => Input.touchCount > 0 ? screen + new Vector2(0, 78 * Folio.Page.lossyScale.y) : screen;

        // ---------- what the player does ----------

        void Buy(int packet)
        {
            if (!F.Buy(packet)) return;
            over.Fly("packet_" + packet, PacketAt(packet), DeskAt, 0.25f, 70, 20);
            Folio.Sounds.Play("buy");
            Refresh();
        }

        /// <summary>
        /// One press opens the packets one after another, until a card turns up that was never seen before. With a full hand they wait,
        /// and go on when there is room; another press then stops them.
        /// </summary>
        void OpenAll()
        {
            if (Full && opening) { opening = false; Refresh(); return; }
            opening = true;
            Unseal();
        }
        bool opening;
        bool Full => S.hand.Count + F.G.CardsInPacket > Field.HandSize;

        void Unseal()
        {
            if (sinceOpen < 0.18f) return;
            if (S.waiting.Count == 0) { sweep = 0; opening = false; return; }
            told = toldPacket = -1;
            int packet = S.waiting[0];
            var before = new bool[Card.All.Count];
            Chronicle.S.seen.CopyTo(before, 0);
            var drawn = F.Unseal();
            sweep = 0;
            if (drawn == null) { Refresh(); return; }
            sinceOpen = 0;
            foreach (var h in drawn) if (!before[h.card]) { newest = h.card; opening = false; }
            Folio.Sounds.Play("open");
            over.Toss("packet_top", DeskAt - new Vector2(0, 40), new Vector2(-90, -240), 0.8f, 110, 0.4f);
            over.Toss("packet_foot", DeskAt + new Vector2(0, 30), new Vector2(70, -90), 0.7f, 120, -0.2f);
            for (int i = 0; i < 7; i++) over.Toss("wax", DeskAt, new Vector2(UnityEngine.Random.Range(-220, 220), UnityEngine.Random.Range(-330, -90)), 0.7f, UnityEngine.Random.Range(10, 22), 1);
            over.Puff("packet_" + packet, DeskAt, 0.2f, 120, 160, new Color(1, 1, 1, 0.5f));
            Refresh();
        }

        void PlayOn(CardView v, int p)
        {
            var h = HeldOf(v);
            if (h == null) return;
            if (p >= 0 && Card.All[h.card].IsTree && F.Would(h, p) == Field.Use.Replace && S.plots[p].stage > 0 && (fellAt != p || Time.unscaledTime - fellWhen > 6))
            {
                fellAt = p;
                fellWhen = Time.unscaledTime;
                near.Say("Let go here again to fell it", At(Field.Col(p), Field.Row(p)) - new Vector2(0, 90), new Color(1, 0.75f, 0.6f), 24, 2.6f);
                trees[p].Shake = 1;
                Folio.Sounds.Play("no");
                return;
            }
            fellAt = -1;
            bool falls = p >= 0 && Card.All[h.card].IsTree && F.Would(h, p) == Field.Use.Replace && S.plots[p].stage > 0;
            if (!F.Play(S.hand.IndexOf(h), p)) { Folio.Sounds.Play("no"); return; }
            byHand = p; // what has come of it is heard when it is told of
            if (falls) Folio.Sounds.Play("fell");
            if (Card.All[h.card].Sort == Sort.Sky) Folio.Sounds.Play(Card.All[h.card].Id);
            if (Card.All[h.card].Sort == Sort.Sky) over.Puff("glow", OnPage(new Vector2(BW / 2, 160)), 1.2f, 200, 1500, h.card == Card.Find("rain") ? new Color(0.5f, 0.7f, 1, 0.7f) : new Color(1, 0.85f, 0.4f, 0.8f));
            Refresh();
        }
        int byHand = -1;

        void ToCompost(CardView v)
        {
            var h = HeldOf(v);
            if (h == null) return;
            int worth = F.CompostWorth(h.card);
            if (!F.Compost(S.hand.IndexOf(h))) return;
            over.Say("+" + worth, new Vector2(CompostBox.center.x, CompostBox.yMin + 20), Quill.Rubric);
            Folio.Sounds.Play("heap");
        }

        void PressPlot(int p)
        {
            if (staying)
            {
                if (p < 0) return;
                if (stay.Remove(p)) { }
                else if (mayStay.Contains(p))
                {
                    while (stay.Count >= Chronicle.MostStay) stay.RemoveAt(0);
                    // Two of one kind may not stay if that would make three.
                    if (Chronicle.OldOf(S.plots[p].card) + stay.FindAll(q => S.plots[q].card == S.plots[p].card).Count < Chronicle.OfAKind) stay.Add(p);
                }
                Folio.Sounds.Play("touch");
                Refresh();
                return;
            }
            if (!chosen)
            {
                // A finger rests on nothing, so what it has pressed is told of until something else is.
                if (Input.touchCount == 0) return;
                told = p >= 0 && !S.plots[p].Empty ? p : -1;
                toldPacket = -1;
                Refresh();
                return;
            }
            if (p < 0 && Card.All[HeldOf(chosen).card].Sort != Sort.Sky) return;
            var c = chosen;
            chosen = null;
            PlayOn(c, p);
        }

        // ---------- what has happened ----------

        void Tell()
        {
            foreach (var fx in F.Happened)
            {
                var at = Shown(fx.X, fx.Y);
                int p = Mathf.Clamp(Mathf.RoundToInt((float)fx.Y), 0, 2) * Field.Cols + Mathf.Clamp(Mathf.RoundToInt((float)fx.X), 0, Field.Cols - 1);
                var v = trees[p];
                var crown = at - new Vector2(0, v.Height * 0.6f * Size(fx.Y));
                var above = at - new Vector2(0, v.Height * Size(fx.Y) + 12);
                switch (fx.Kind)
                {
                    case FxKind.Sugar:
                        near.Say("+" + fx.Amount, above, S.season == 3 ? DarkGold : S.season == 2 ? Quill.Cream : Quill.Gold, fx.Amount > 40 ? 29 : 24, 1.3f, 34, S.season == 3 ? PaleRim : (Color?)null);
                        over.Fly("mote", OnPage(crown), SugarAt, 0.55f + 0.02f * p, 20, 40);
                        break;
                    case FxKind.Shot:
                    case FxKind.Burst: Shoot(fx, crown); break;
                    case FxKind.Row:
                        bool rolls = Card.All[fx.Card].Id == "hedgehog";
                        near.Fly("card_" + Card.All[fx.Card].Id, at - new Vector2(BW, 24), at + new Vector2(BW, -24), 1.1f, rolls ? 44 : 110, 0, rolls ? -4 : 0);
                        break;
                    case FxKind.Bite: v.Shake = 1; near.Puff("scratch", at - new Vector2(0, 20), 0.3f, 40, 70, Quill.Green); break;
                    case FxKind.Felled:
                        bool boss = BeastKind.All[fx.Card].Boss;
                        near.Puff("blot", at - new Vector2(0, 18), boss ? 1.4f : 0.6f, boss ? 90 : 26, boss ? 420 : 66, new Color(0.16f, 0.1f, 0.06f, 0.8f));
                        if (boss) { near.Say("+" + fx.Amount, at - new Vector2(0, 60), Quill.Gold, 40, 2); Folio.Sounds.Play("beaten"); }
                        break;
                    case FxKind.Planted: v.Pop = 1; v.Height = 20; Folio.Sounds.Laid(Card.All[fx.Card], S.plots[p].helperRank > (F.G.Pairs ? 1 : 0), p == byHand ? 1 : 0.4f); break;
                    case FxKind.Grew:
                        v.Pop = 1;
                        near.Puff("glow", crown, 0.7f, 40, 190, new Color(0.9f, 1, 0.5f, 0.7f));
                        near.Say(Card.StageNames[fx.Amount], above - new Vector2(0, 18), Quill.Cream, 20, 1.5f);
                        Folio.Sounds.Grew(fx.Amount, p == byHand ? 1 : 0.3f);
                        break;
                    case FxKind.Ring: v.Pop = v.Swell = 1; Folio.Sounds.Grew(3, p == byHand ? 1 : 0.3f); break;
                    case FxKind.Mended: near.Puff("glow", crown, 0.6f, 30, 110, new Color(0.5f, 0.8f, 1, 0.6f)); break;
                    case FxKind.Sown:
                        if (Card.All[fx.Card].IsTree) near.Toss("shot_nut", crown, new Vector2(UnityEngine.Random.Range(-140, 140), -120), 0.9f, 18, 1.5f);
                        else near.Fly("card_squirrel", at - new Vector2(60, 10), at + new Vector2(60, -10), 0.7f, 50, 30);
                        break;
                    case FxKind.Lost:
                        near.Say("The " + Card.All[fx.Card].Name.ToLowerInvariant() + " is eaten", at - new Vector2(0, 40), new Color(1, 0.6f, 0.5f), 22, 1.8f);
                        for (int i = 0; i < 6; i++) near.Toss("leaf_fall", at - new Vector2(0, 40), new Vector2(UnityEngine.Random.Range(-150, 150), UnityEngine.Random.Range(-260, -80)), 0.9f, 20, 1.5f, Quill.Green);
                        Folio.Sounds.Play("eaten");
                        break;
                    case FxKind.Leaves:
                        for (int i = 0; i < 5; i++) near.Toss("leaf_fall", crown, new Vector2(UnityEngine.Random.Range(-120, 120), UnityEngine.Random.Range(-200, 0)), 1.5f, 22, 1, new Color(0.95f, 0.6f, 0.2f));
                        near.Say(Scribe.Number(fx.Amount), crown, Quill.Gold, 26, 2.4f); // laid by, as the words of the season tell
                        break;
                    case FxKind.Scorch:
                        Folio.Sounds.Play("fire", 0.5f, 1);
                        for (int i = 1; i <= 3; i++) near.Puff("glow", at + new Vector2(fx.Amount * i * 130, -40), 0.5f + 0.15f * i, 60, 210, new Color(1, 0.45f, 0.1f, 0.95f));
                        break;
                    case FxKind.Horn: Folio.Sounds.Play(fx.Amount == 0 ? "horn" : "howl", 1, 1); near.Say(fx.Amount == 0 ? "He sounds his horn" : "It howls for the wolves", at - new Vector2(0, 190), Quill.Cream, 22, 1.6f); break;
                    case FxKind.Cold: near.Puff("glow", at - new Vector2(0, 40), 1, 100, 680, new Color(0.7f, 0.88f, 1, 0.8f)); break;
                    case FxKind.Dive:
                        Folio.Sounds.Play("dive");
                        for (int i = 0; i < 7; i++) near.Toss("drop_gold", at - new Vector2(0, 30), new Vector2(UnityEngine.Random.Range(-190, 190), UnityEngine.Random.Range(-330, -160)), 0.9f, 20, 0, new Color(0.45f, 0.75f, 1));
                        Did("It dives", at, new Color(0.4f, 0.7f, 1, 0.8f), 360);
                        break;
                    case FxKind.Gnaw:
                        v.Shake = 1;
                        near.Puff("scratch", at - new Vector2(0, 30), 0.5f, 60, 130, new Color(0.95f, 0.8f, 0.55f));
                        for (int i = 0; i < 6; i++) near.Toss("leaf_fall", at - new Vector2(0, 20), new Vector2(UnityEngine.Random.Range(-160, 160), UnityEngine.Random.Range(-240, -90)), 0.8f, 16, 2, new Color(0.85f, 0.62f, 0.35f));
                        near.Say("Gnawed half through", at - new Vector2(0, 70), new Color(1, 0.75f, 0.5f), 20, 1.4f);
                        Folio.Sounds.Play("gnaw", 1, 0.5f);
                        break;
                    case FxKind.Stone: near.Puff("glow", crown, 0.9f, 60, 240, new Color(0.85f, 0.85f, 0.8f, 0.9f)); near.Say("Turned to stone", above, Quill.Cream, 20, 1.6f); Folio.Sounds.Play("stone"); break;
                    case FxKind.Kneel: Did("Only a rock", at, new Color(0.7f, 0.7f, 0.66f, 0.7f), 420); Folio.Sounds.Play("stone", 0.7f); break;
                    case FxKind.Burn: Folio.Sounds.Play("fire", 0.4f, 1.5f); near.Puff("glow", at - new Vector2(0, 40), 0.9f, 120, 620, new Color(1, 0.42f, 0.08f, 0.9f)); break;
                    case FxKind.Rise:
                        for (int i = 0; i < 3; i++) near.Puff("glow", at - new Vector2(0, 60 + 40 * i), 1.1f + 0.4f * i, 80, 420, new Color(1, 0.6f, 0.15f, 0.9f));
                        Banner("Out of the Ashes", BeastKind.All[fx.Card].Name + " burns, and rises once more.");
                        Folio.Sounds.Play("fire");
                        break;
                    case FxKind.Hop: Did("Hop!", at, new Color(0.75f, 0.9f, 0.4f, 0.5f), 260); Folio.Sounds.Play("thump", 1, 0.12f); break;
                    case FxKind.Song:
                        Did("She sings", at, new Color(0.6f, 0.95f, 0.9f, 0.7f), 700);
                        Folio.Sounds.Play("song", 1, 2);
                        break;
                    case FxKind.Gale:
                        Folio.Sounds.Play("gale", 1, 1);
                        near.Puff("glow", at - new Vector2(0, 60), 0.9f, 200, 1300, new Color(0.85f, 0.95f, 1, 0.55f));
                        for (int i = 0; i < 8; i++) near.Toss("leaf_fall", at - new Vector2(0, 60), new Vector2(UnityEngine.Random.Range(-520, 520), UnityEngine.Random.Range(-260, 0)), 1.1f, 20, 2, new Color(0.75f, 0.8f, 0.6f));
                        break;
                    case FxKind.Charge: Did("It charges", at, new Color(1, 0.7f, 0.4f, 0.5f), 260); Folio.Sounds.Play("thump", 1, 0.12f); break;
                    case FxKind.Heal: near.Puff("glow", at - new Vector2(0, 90), 0.9f, 60, 260, new Color(0.75f, 1, 0.8f, 0.7f)); break;
                    case FxKind.Climb: Did("It leaps", at, new Color(0.9f, 0.95f, 1, 0.5f), 240); break;
                    case FxKind.Freeze: near.Puff("glow", crown, 0.9f, 60, 230, new Color(0.65f, 0.85f, 1, 0.9f)); near.Say("Frozen", above, new Color(0.8f, 0.92f, 1), 20, 1.4f); break;
                    case FxKind.Packet: over.Fly("packet_" + fx.Card, OnPage(at), DeskAt, 0.8f, 64, 90, 1); Folio.Sounds.Play("buy"); break;
                    case FxKind.Season:
                        landBefore.sprite = land.sprite;
                        land.sprite = Quill.Art(LandArt(fx.Amount));
                        landFade = 1;
                        Banner(Field.SeasonNames[fx.Amount], SeasonWords[fx.Amount]);
                        ForetellBeast();
                        for (int i = 0; i < Packet.All.Length; i++) if (F.Open(i)) over.Say("cheaper", PacketAt(i) + new Vector2(Sheet.Tall ? 0 : 60, 0), Quill.Green);
                        Folio.Sounds.Play("season", 1, 1, fx.Amount);
                        Folio.Game.Save();
                        break;
                    case FxKind.Boss: Banner(BeastKind.All[fx.Amount].Name, BeastKind.All[fx.Amount].Note); Folio.Sounds.Play("boss"); break;
                    case FxKind.Weather:
                        Banner(Field.WeatherNames[fx.Amount], "Trees with fewer than two others beside them " + Field.WeatherHarm[fx.Amount] + ".");
                        Folio.Sounds.Play("gale", 0.8f, 1);
                        break;
                    case FxKind.Fire:
                        for (int q = 0; q < Field.Plots; q++) near.Puff("glow", At(Field.Col(q), Field.Row(q)) - new Vector2(0, 50), 0.8f + 0.09f * Field.Col(q), 90, 330, new Color(1, 0.42f, 0.08f, 0.9f));
                        Banner("Fire on the Heath", "What is young is burned. What still stands grows out of the ash.");
                        Folio.Sounds.Play("fire");
                        break;
                    case FxKind.Honey:
                        near.Say("+" + fx.Amount, above + new Vector2(34, 22), new Color(1, 0.72f, 0.2f), 20, 1.2f);
                        break;
                    case FxKind.Calm:
                        near.Puff("glow", new Vector2(BW / 2, BH / 2), 1.4f, 200, 1900, new Color(0.75f, 0.9f, 1, 0.7f));
                        Banner("The Wind Sleeps", "The weather is fair, and every creature stands still.");
                        break;
                    case FxKind.Wish:
                        if (fx.Amount == 0) { later.Enqueue(("The Wish Is Lost", "Not this year. The abbot will wish for something else.")); break; }
                        later.Enqueue(("The Abbot's Wish Is Kept", "It gives " + Scribe.Count(Chronicle.WishRings(S.chapter), "more ring") + " when the year ends."));
                        Folio.Sounds.Play("gild");
                        break;
                    case FxKind.Note:
                        later.Enqueue(("A Note on " + (Card.All[fx.Card].Name.StartsWith("The ") ? Card.All[fx.Card].Name : "the " + Card.All[fx.Card].Name), Card.All[fx.Card].Gives + ", for ever. The Herbal has a new page to read."));
                        Folio.Sounds.Play("gild");
                        break;
                }
            }
            F.Happened.Clear();
            byHand = -1;
        }

        static readonly string[] SeasonWords =
        {
            "",
            "The sun is high: every leaf makes twice as much sugar. Packets are cheaper again.",
            "The light is going, and soon the leaves will fall. Packets are cheaper again.",
            "Bare trees live on what they have laid by. Only evergreens still make sugar. Packets are cheaper again.",
        };

        void Shoot(Fx fx, Vector2 from)
        {
            var to = Shown(fx.X2, fx.Y2) - new Vector2(0, 20);
            switch (Card.All[fx.Card].Id)
            {
                case "tit": near.Fly("card_tit", from, to, 0.5f, 34, 24, 0, null, null, true); break;
                case "owl": near.Fly("card_owl", from, to, 0.8f, 74, 40, 0, null, null, true); break;
                case "juniper":
                case "rowan": near.Fly("thrush", from, to, 0.7f, 42, 30, 0, null, null, true); break;
                case "oak": near.Fly("shot_acorn", from, to, 0.42f, 30, 90, 1.5f, null, () => { near.Puff("blot", to, 0.35f, 30, 120, new Color(0.45f, 0.28f, 0.1f, 0.7f)); Folio.Sounds.Play("acorn", 1, 0.1f); }); break;
                case "heron": near.Fly("card_heron", from + new Vector2(0, 30), to, 0.35f, 78, 6, 0, null, null, true); break;
                case "fox": near.Fly("card_fox", from + new Vector2(0, 30), to, 0.4f, 56, 46, 0, null, null, true); break;
                case "hazel": near.Fly("shot_nut", from, to, 0.22f, 18, 18, 1); break;
                default: near.Fly("shot_resin", from, to, 0.28f, 22, 26, 0.5f); break;
            }
        }

        /// <summary>What a great beast is doing, in words over its head and a glow around it.</summary>
        void Did(string words, Vector2 at, Color glow, float wide)
        {
            near.Puff("glow", at - new Vector2(0, 50), 0.8f, 80, wide, glow);
            near.Say(words, at - new Vector2(0, 190), Quill.Cream, 22, 1.6f);
        }

        /// <summary>Tells at the start of a season which great beast will close it, while there is still time to plant against it.</summary>
        void ForetellBeast()
        {
            var b = F.Closing;
            later.Enqueue(("At the End of " + Field.SeasonNames[S.season] + ", " + b.Name, (b.Note + " " + F.Against(b)).Trim()));
        }

        void Banner(string title, string words)
        {
            bannerTitle.text = title;
            bannerText.text = words;
            bannerLeft = 5;
        }

        // ---------- words and numbers ----------

        void Refresh()
        {
            refresh = 0.12f;
            season.text = Field.SeasonNames[S.season];
            yearName.text = "in year " + Scribe.Roman(Chronicle.S.woodYears + 1) + (S.last ? ", the last," : "") + " of\n" + Wood.All[S.wood].Name;
            int wish = Wish.Find(S.wish);
            wishPlate.SetActive(wish >= 0 && !staying && !(Sheet.Tall && S.bossOut)); // the great beast's name stands there
            if (wish >= 0) wishText.text = "The wish: " + Wish.All[wish].Short + (Sheet.Tall ? ", " : "\n") + (S.wishKept ? "kept" : S.wishLost ? "lost for this year" : Wish.All[wish].Shows(F));
            int laid = F.FromStore; // in winter the bare trees live on what they called home
            breath.text = "+" + Scribe.Number(F.SugarABreath + laid) + (laid > 0 ? Sheet.Tall ? ", " + Scribe.Number(laid) + " laid by" : " every breath,\n" + Scribe.Number(laid) + " of it laid by" : Sheet.Tall ? " every breath" : "\nevery breath");
            var first = S.plots[Field.First];
            pineLife.text = "The First Pine  " + Math.Max(0, Math.Ceiling(first.hp)) + " of " + F.MaxHealth(Field.First);
            double pine = first.hp / F.MaxHealth(Field.First);
            pineGauge.Show(pine);
            pineGauge.Tint(pine < 0.35 ? Quill.Rubric : Quill.Green);
            for (int i = 0; i < buy.Length; i++)
            {
                bool open = F.Open(i);
                packetArt[i].color = open ? Color.white : new Color(0.62f, 0.56f, 0.5f, 0.75f);
                packetNames[i].text = Sheet.Tall ? open ? "" : "after the\n" + OpensWith(i).Replace("The ", "") : open ? Packet.All[i].Name + "\n<size=16><i>" + Packet.All[i].From + "</i></size>" : "<size=17><i>" + HowOpens(i) + "</i></size>";
                buy[i].gameObject.SetActive(open);
                if (open) buy[i].Set(Scribe.Number(F.Price(i)), S.sugar >= F.Price(i) && !S.over);
            }
            bool any = S.waiting.Count > 0;
            deskPacket.enabled = any;
            if (any) deskPacket.sprite = Quill.Art("packet_" + S.waiting[0]);
            deskCount.text = S.waiting.Count > 1 ? S.waiting.Count + (Sheet.Tall ? "" : " waiting") : "";
            bool full = Full;
            if (Sheet.Tall) deskPacket.color = full ? new Color(0.5f, 0.45f, 0.4f) : Color.white; // so that the words on it can be read
            deskHint.text = !any ? Sheet.Tall ? "Bought\npackets\nwait here" : "Bought packets\nwait here" : full ? opening ? OpensLater : HandFull : !Sheet.Tall ? S.waiting.Count > 1 ? "Sweep to open one,\npress to open all" : "Sweep across it\nto break the seal" : S.opened < 3 ? "Press to open" : "";
            for (int i = 0; i < 3; i++) pace[i].Choose(pace[i].Label.text == "" ? new[] { "II", ">", ">>" }[i] : pace[i].Label.text, Folio.Game.Pace == i);
            novice.Choose(Novices[Chronicle.S.novice].button, Chronicle.S.novice > 0);
            sound.Choose(Folio.Hearing, !Chronicle.S.mute);
            handNote.text = S.hand.Count > 0 ? "" : S.opened == 0 && Chronicle.S.years == 0 ? Sheet.Tall ? "Buy your first packet below, then press it on the desk to open it." : "Buy your first packet on the right, then sweep across it to open it."
                : "In the margin: \u201C" + Names.Remark(S.opened * 5 + Chronicle.S.years * 11) + "\u201D";
            compost.text = "Compost";
            if (staying)
            {
                int most = Math.Min(Chronicle.MostStay, mayStay.Count);
                stayButton.Set(stay.Count == 0 ? "Choose a tree" : stay.Count < most ? "Keep only this one" : stay.Count == 1 ? "Let it stand for ever" : "Let them stand for ever", stay.Count > 0);
            }
            About();
        }

        /// <summary>The first beasts open the next packets; the last packet comes with the first wood grown.</summary>
        static string HowOpens(int packet) => packet == Packet.All.Length - 1 ? "Finish the Clearing to open this" : "Drive off " + Lower(BossOf(packet)) + " to open this";
        static string OpensWith(int packet) => packet == Packet.All.Length - 1 ? Wood.All[0].Name : BossOf(packet);
        static string BossOf(int packet)
        {
            foreach (var b in BeastKind.All) if (b.Boss && b.From == packet - 1) return b.Name;
            return "";
        }

        void About()
        {
            aboutBadge.enabled = false;
            var card = held ? HeldOf(held) : chosen ? HeldOf(chosen) : hovered ? HeldOf(hovered) : null;
            if (card != null)
            {
                var c = Card.All[card.card];
                aboutTitle.text = (card.gilt ? "Gilded " : "") + c.Name;
                string words = Purpose(c) + ". " + c.Does + (card.gilt ? " " + Quill.Red("Gilded: twice the leaves, strength and life.") : "");
                if (overHeap && held) words += "\n\n" + Quill.Greened("Let go to make compost of it, for " + F.CompostWorth(card.card) + " sugar.");
                else if (over_ >= 0 && (held || chosen)) words += "\n\n" + WouldDo(card, over_);
                else if (chosen && Own(card) is int own && own >= 0) words += "\n\n" + (c.Sort == Sort.Sky ? Quill.Greened("Press it again to use it.") : "Press it again: " + WouldDo(card, own));
                else words += "\n\n" + Quill.Faded("<i>" + c.Gloss + "</i>");
                aboutText.text = Closer(words);
                return;
            }
            if (Look >= 0 && !S.plots[Look].Empty) { AboutTree(Look); return; }
            if (toldPacket >= 0) { AboutPacket(toldPacket); return; }
            if (newest >= 0)
            {
                aboutTitle.text = "New: " + Card.All[newest].Name;
                aboutText.text = Closer(Purpose(Card.All[newest]) + ". " + Card.All[newest].Does + "\n\n" + Quill.Faded("<i>" + Card.All[newest].Gloss + "</i>"));
                return;
            }
            aboutTitle.text = Wood.All[S.wood].Name;
            string land = S.nature == 0 ? "Trees of different kinds side by side share their roots, and have more leaves for it." : LandWords() + (S.wood == Wood.Heart ? NatureWords() : " " + Wood.All[S.wood].Advice);
            var last = F.Closing;
            land += "\n" + Quill.Red((S.bossOut ? "Here now: " : "At the end of " + Field.SeasonNames[S.season].ToLowerInvariant() + ": ") + Lower(last.Name) + ".") + " " + F.Against(last);
            int asked = Wish.Find(S.wish);
            if (asked >= 0) land += "\n" + Quill.Greened("The wish: " + Wish.All[asked].Text);
            string how = Sheet.Tall ? "Press a tree or a card to read about it. " : "Rest the pointer on a tree or a card to read about it.\n\n";
            aboutText.text = (Chronicle.S.years == 0 ? how : "") + land;
        }

        string NatureWords()
        {
            string words = "";
            foreach (var r in Wood.Natures) if (F.Is(r)) words += " " + Wood.Of(r).Says;
            return words;
        }

        /// <summary>The wide and low plate of an upright page has no room for empty lines.</summary>
        static string Closer(string words) => Sheet.Tall ? words.Replace("\n\n", "\n") : words;

        void AboutPacket(int i)
        {
            aboutTitle.text = Packet.All[i].Name;
            aboutText.text = "A sealed packet. " + Packet.All[i].From + ".\n" + (!F.Open(i) ? HowOpens(i) + "."
                : S.sugar < F.Price(i) ? "It costs " + Scribe.Number(F.Price(i)) + " sugar. Each one bought makes the next dearer, until the season ends." : F.Promised(i) ? "The next one holds a card you have never found." : "Press it on the desk to open it.");
        }

        /// <summary>The role in words, and its badge in the corner.</summary>
        string Purpose(Card c)
        {
            aboutBadge.enabled = true;
            aboutBadge.sprite = Quill.Art(CardView.Badge(c));
            return Quill.Tint(Card.RoleNames[(int)c.Role], c.Role);
        }

        string WouldDo(Held h, int p)
        {
            var c = Card.All[h.card];
            var t = S.plots[p];
            if (c.Sort == Sort.Sky) return Quill.Greened("Let go anywhere on the wood to use it.");
            string old = t.Empty ? "" : Card.All[t.card].Name.ToLowerInvariant();
            int gain = F.Gain(h, p);
            string sugarToo = c.IsTree ? (Sheet.Tall ? " " : "\n") + (gain >= 0 ? Quill.Greened("+" + gain + " sugar every breath") : Quill.Red(gain + " sugar every breath")) : "";
            switch (F.Would(h, p))
            {
                case Field.Use.Plant: return "Plant it here." + sugarToo;
                case Field.Use.Grow: return (c.IsTree ? t.stage < 3 ? "This " + old + " grows into " + (t.stage == 2 ? "an " : "a ") + Card.StageNames[t.stage + 1].ToLowerInvariant() + (t.stage < 2 ? "." : " tree.") : "This " + old + " grows another bough." : "Another of its kind joins it.") + sugarToo;
                case Field.Use.Lay: return "It will live in this " + old + ".";
                case Field.Use.Replace: return c.IsTree ? Quill.Red("The " + old + " is felled to make room.") + sugarToo : Quill.Red("It takes the place of the " + Card.All[t.helper].Name.ToLowerInvariant() + ".");
                default: return Quill.Red(c.IsTree ? "This tree cannot be felled." : t.Empty ? "It needs a tree." : "There are threads here already.");
            }
        }

        void AboutTree(int p)
        {
            var t = S.plots[p];
            var c = Card.All[t.card];
            aboutTitle.text = t.first ? "The First Pine" : t.old && t.name != "" ? t.name : (t.gilt ? "Gilded " : "") + c.Name;
            string words = Purpose(c) + ". " + Card.StageNames[t.stage] + (t.old ? " " + c.Name.ToLowerInvariant() + ", here for ever" : "") + (t.rings > 0 ? ", " + Scribe.Count(t.rings, "extra bough") : "") + "\n";
            int leaves = F.Leaves(p), sun = F.Sun(p);
            words += Quill.Greened(Scribe.Count(leaves, "leaf", "leaves")) + (sun == 0 ? ", fallen for the winter" : ", making " + Scribe.Number(F.Sugar(p)) + " sugar") + "\n";
            if (F.Shaded(p)) words += c.LovesShade ? Quill.Greened("In shade, which it likes") + "\n" : Quill.Red("In shade: half its leaves idle") + "\n";
            if (F.Wet(p)) words += Field.LikesWet(c) ? Quill.Greened("On wet ground: twice the leaves") + "\n" : Quill.Red("On wet ground: half the leaves") + "\n";
            if (!F.Fed(p) && t.stage < 3) words += Quill.Red("On stone: does not grow by itself") + "\n";
            int kinds = F.Kinds(p);
            if (t.stage > 1 && kinds > 0) words += Scribe.Count(kinds, "other kind") + " beside it: +" + Scribe.Count(kinds * F.G.MixedWood, "leaf", "leaves") + "\n";
            if (!F.Sheltered(p)) words += Quill.Red("Stands open to the weather") + "\n";
            if (F.Power(p) > 0) words += (c.Strike == Strike.Bitten ? "Hurts biters by " : "Strikes for ") + F.Power(p) + (F.Lent(p) > 0 && t.stage > 0 ? ", helped by its neighbours" : "") + "\n";
            if (t.helper >= 0) words += Card.All[t.helper].Name + (t.helperRank > 0 ? " " + Scribe.Roman(t.helperRank + 1) : "") + (Card.All[t.helper].Strike == Strike.Heal ? ": mends " + F.HelperPower(p) * 2 : Card.All[t.helper].Strike == Strike.Sow ? " lives here" : Card.All[t.helper].Strike == Strike.Honey ? S.season == 3 ? " sleep until spring" : ": " + F.Honey(p) + " sugar" : ": strikes for " + F.HelperPower(p)) + "\n";
            words += "Life " + Math.Ceiling(t.hp) + " of " + F.MaxHealth(p);
            aboutText.text = Sheet.Tall ? words.Replace("\n", ".  ") + "." : words;
        }

        // ---------- the end of the year ----------

        public void YearOver()
        {
            var t = Chronicle.Count();
            Folio.Game.Save();
            Folio.Sounds.Play(S.won ? "beaten" : "sad");
            string words = (t.Grown ? "The old trees stand, and the wood has come through its last winter.\n\n" : S.won ? "The wood has come through winter.\n\n" : "The First Pine has fallen in " + Field.SeasonNames[S.season].ToLowerInvariant() + ". Its seed is still in the ground.\n" + F.WhyLost() + " The creatures will come a little weaker next year.\n\n")
                + Row(t.FromFelled, Scribe.Count(t.Felled, "creature") + " driven off")
                + Row(t.FromSeasons, Scribe.Count(t.Seasons, "season") + " seen through")
                + Row(t.FromCards, Scribe.Count(t.NewCards, "new card") + " for the herbal")
                + Row(t.FromWin, "a whole year")
                + Row(t.FromWish, "the abbot's wish")
                + Row(t.FromYear, "one more year of growth")
                + "\nThe trunk has grown " + Quill.Red(Scribe.Count(t.Rings, "ring")) + ".";
            mayStay = Chronicle.MayStay();
            bool can = mayStay.Count > 0;
            Folio.Say(S.won ? "The Year Is Done" : "The Year Ends Early", words, can ? "Choose an old tree" : t.Grown ? "Close the wood" : "To the rings", () =>
            {
                if (!can) { Close(); return; }
                stay.Clear();
                Folio.Game.Waiting = true;
                AskWhoStays();
            });
        }

        void AskWhoStays()
        {
            bool two = Math.Min(Chronicle.MostStay, mayStay.Count) > 1;
            staying = true;
            handBox.gameObject.SetActive(false);
            stayBox.gameObject.SetActive(true);
            stayWords.text = "Choose " + (two ? "two" : "one") + " of the bright ones. Every year after this begins with " + (two ? "them" : "it") + " full grown.";
            bannerLeft = 0;
            Refresh();
        }

        /// <summary>The page has been laid out anew in the middle of a year: this one goes on from where the last one was.</summary>
        public void GoOnFrom(FieldPage last)
        {
            laidAgain = true;
            newest = last.newest;
            if (!last.staying) return;
            mayStay = last.mayStay;
            stay.AddRange(last.stay);
            AskWhoStays();
        }

        static string Row(int rings, string what) => rings <= 0 ? "" : what + ": " + Quill.Red("+" + rings) + "\n";

        void StayDone()
        {
            if (stay.Count == 0) return;
            staying = false;
            Close();
        }

        void Close()
        {
            bool stood = Chronicle.LastYear;
            int wood = Chronicle.S.wood;
            var t = Chronicle.End(stay, () => Names.Next(Chronicle.EveryOld()));
            Fresh();
            Folio.Game.Save();
            if (t.Grown) { Folio.WoodGrown(wood); return; }
            Folio.ToRings();
            if (!stood && Chronicle.LastYear) Folio.TheLastYear();
        }
    }
}
