using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// The trial garden, where a riddle is answered by trying. Two beds are alike. One thing is changed in the first, both live
    /// through the same days, and the sugar they keep says whether it helped.
    /// </summary>
    public sealed partial class TrialPage : Page
    {
        /// <summary>Seconds for each day in the garden.</summary>
        const float DayLength = 0.8f;
        static readonly string[] Signs = { "icon_leaf", "icon_branch", "icon_root", "icon_trunk", "drop" };
        /// <summary>In the garden the hands are counted instead: green, golden and in the kitchen. Then the jars of the day before, and the leaves.</summary>
        static readonly string[] HandSigns = { "thing_hand_green", "thing_hand_gold", "thing_hand_white", "thing_jar", "icon_leaf" };
        /// <summary>A small tree is looked at from nearer by, according to its age.</summary>
        static readonly float[] Near = { 2.1f, 1.3f, 1.1f, 1 };
        static readonly string[] AgeIds = { "sapling", "young", "mature", "ancient" };

        /// <summary>One bed: a piece of the garden with its trees, and what is known of it below.</summary>
        sealed class Bed
        {
            public RectTransform Window;
            public readonly TreeView[] Trees = new TreeView[2];
            public readonly Image[] Roots = new Image[2];
            /// <summary>What grows beneath the first tree, and its roots.</summary>
            public TreeView Under;
            public Image UnderRoots, Tap, Cover, Deep;
            public Image Land, Earth, Humus, Water, Log, Dusk;
            public readonly Image[] Signs = new Image[5];
            public readonly Text[] Counts = new Text[5];
            public Text Name, Sugar, Day, Rising;
            public float X, Y, W, H, Level, Rise = 1;
            /// <summary>What was counted here yesterday, in a riddle that is not about sugar.</summary>
            public int Stood;
            public GameObject All;
        }

        sealed class Offer
        {
            public Image Plate, Picture;
            public Text Name, Words, Mark;
            public Button Press;
        }

        readonly Bed[] beds = new Bed[2];
        readonly Offer[] offers = new Offer[3];
        Text heading, days, ask, verdict;
        Image sky;
        GameObject verdictBox;
        PlateButton on, aside;
        float clock, drift;
        /// <summary>Which of the five counts were changed by what is being tried. They are written in red.</summary>
        readonly bool[] given = new bool[5];

        Trial Trial => Book.Trial;
        /// <summary>On the high frost each trial has its own season. All others are in summer.</summary>
        bool High => Trial != null && Trial.Left.Cold;

        public TrialPage(Book book) : base(book, "TrialPage", "book_plain")
        {
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
        {
            Quill.Write(Leaf, Quill.Uncial, 34, Quill.Rubric, TextAnchor.MiddleLeft, 104, 46, 420, 48, "The Trial Garden");
            days = Quill.Write(Leaf, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleRight, 480, 48, 206, 46);
            sky = Quill.Picture(Leaf, "weather_clear", 694, 48, 46, 46);
            for (int i = 0; i < 2; i++) beds[i] = BindBed(104 + i * 324, 106, 312, 470, 23, 34);
            BindClues(436, 106, 304, 590, 21);

            heading = Quill.Write(Leaf, Quill.Uncial, 32, Quill.Rubric, TextAnchor.MiddleLeft, 856, 50, 646, 56);
            ask = Quill.Write(Leaf, Quill.Roman, 25, Quill.Ink, TextAnchor.UpperLeft, 856, 120, 646, 104);
            ask.lineSpacing = 1;
            const float W = 208, H = 356, Tall = 184 * 590 / 480f;
            for (int i = 0; i < 3; i++)
            {
                var o = offers[i] = BindOffer(i, 856 + i * 219, 236, W, H);
                Quill.Place(o.Picture.rectTransform, 12, 12, 184, Tall);
                Quill.Place(o.Name.rectTransform, 6, 238, W - 12, 32);
                Quill.Place(o.Words.rectTransform, 14, 270, W - 28, 72);
                Quill.Place(o.Mark.rectTransform, 12, 12 + Tall - 40, 184, 36);
                o.Name.alignment = TextAnchor.MiddleCenter;
                o.Words.alignment = TextAnchor.UpperCenter;
                o.Name.fontSize = 20; o.Name.horizontalOverflow = HorizontalWrapMode.Overflow; o.Words.fontSize = o.Words.resizeTextMaxSize = 20;
            }
            var plate = Quill.Picture(Leaf, "plate", 856, 606, 646, 204, 8);
            verdictBox = plate.gameObject;
            verdict = Quill.Write(plate.transform, Quill.Roman, 22, Quill.Ink, TextAnchor.MiddleLeft, 20, 8, 606, 126);
            verdict.lineSpacing = 1;
            verdict.resizeTextForBestFit = true;
            verdict.resizeTextMinSize = 16;
            verdict.resizeTextMaxSize = 22;
            verdict.verticalOverflow = VerticalWrapMode.Truncate;
            aside = Quill.Button(plate.transform, 20, 142, 240, 50, 20, Aside);
            on = Quill.Button(plate.transform, 276, 142, 350, 50, 23, On);
        }

        Offer BindOffer(int i, float x, float y, float w, float h)
        {
            var o = new Offer { Plate = Quill.Picture(Leaf, "card", x, y, w, h, 14, true) };
            var t = o.Plate.transform;
            o.Picture = Quill.Fill(t, Color.white, 0, 0, 10, 10);
            o.Picture.preserveAspect = true;
            o.Name = Quill.Write(t, Quill.Uncial, 24, Quill.Rubric, TextAnchor.MiddleLeft, 0, 0, 10, 10);
            o.Words = Quill.Write(t, Quill.Roman, 24, Quill.Ink, TextAnchor.UpperLeft, 0, 0, 10, 10);
            // Long words are written smaller, so that they stay on their card.
            o.Words.resizeTextForBestFit = true;
            o.Words.resizeTextMinSize = 15;
            o.Words.resizeTextMaxSize = 24;
            o.Words.verticalOverflow = VerticalWrapMode.Truncate;
            o.Mark = Quill.Edged(Quill.Write(t, Quill.Italic, 22, Quill.Gold, TextAnchor.MiddleCenter, 0, 0, 10, 10));
            o.Press = o.Plate.gameObject.AddComponent<Button>();
            o.Press.targetGraphic = o.Plate;
            o.Press.navigation = new Navigation { mode = Navigation.Mode.None };
            o.Press.onClick.AddListener(() => Try(i));
            return o;
        }

        /// <summary>A bed w wide, with its picture as tall as is asked, and three lines of writing below it.</summary>
        Bed BindBed(float x, float y, float w, float h, int small, int large)
        {
            int index = beds[0] == null ? 0 : 1;
            var home = Quill.Box(Leaf, "Bed and words", 0, 0, Sheet.W, Sheet.H);
            var b = new Bed { X = x, Y = y, W = w, H = h, All = home.gameObject };
            var frame = Quill.Fill(home, Quill.Ink, x - 3, y - 3, w + 6, h + 6).transform;
            Quill.Fill(frame, new Color32(0xD9, 0xA8, 0x3A, 255), 1, 1, w + 4, h + 4);
            b.Window = Quill.Box(home, "Bed", x, y, w, h);
            b.Window.gameObject.AddComponent<RectMask2D>();
            // The two windows look into one garden, side by side.
            float turf = h * 0.7f, scale = (turf + 4) / 398, wide = Glade.W * scale, from = -Glade.W * scale * 0.24f - index * (w + 12);
            b.Land = Quill.Fill(b.Window, Color.white, from, turf - 398 * scale, wide, Glade.W * 640 / 1536 * scale);
            Quill.Fill(b.Window, new Color(0.97f, 0.95f, 0.86f, 0.24f), 0, 0, w, turf);
            for (int t = 0; t < 2; t++) b.Trees[t] = new TreeView(b.Window, index * 2.3f + t * 1.7f, t == 1);
            b.Under = new TreeView(b.Window, index * 1.3f + 0.8f, false);
            b.Earth = Quill.Fill(b.Window, Color.white, from, turf - 36 * scale, wide, Glade.W * 456 / 1536 * 0.62f * Mathf.Max(scale, (h - turf + 40) / 220));
            b.Humus = Quill.Picture(b.Window, "humus", -30, turf + 6, w + 60, (h - turf) * 0.7f);
            b.Water = Quill.Fill(b.Window, new Color(0.31f, 0.53f, 0.72f, 0.62f), 0, h, w, 0);
            b.Deep = Quill.Fill(b.Window, new Color(0.13f, 0.30f, 0.52f, 0.85f), 0, h, w, 0);
            b.Tap = Quill.Fill(b.Window, new Color(0.42f, 0.27f, 0.15f), 0, 0, 10, 10);
            for (int t = 0; t < 2; t++) b.Roots[t] = Quill.Fill(b.Window, Color.white, 0, 0, 10, 10);
            b.UnderRoots = Quill.Fill(b.Window, Color.white, 0, 0, 10, 10);
            b.Cover = Quill.Fill(b.Window, Color.white, -10, turf - 14, w + 20, 34);
            b.Log = Quill.Picture(b.Window, "thing_log", w * 0.5f - 136, turf - 40, 132, 54);
            b.Dusk = Quill.Fill(b.Window, Color.clear, 0, 0, w, h);
            b.Name = Quill.Edged(Quill.Write(b.Window, Quill.Italic, small, Quill.Cream, TextAnchor.MiddleCenter, 0, 6, w, small + 12));
            b.Rising = Quill.Edged(Quill.Write(b.Window, Quill.Roman, large, Quill.Gold, TextAnchor.MiddleCenter, 0, 0, w, large + 10));
            b.Rising.text = "";
            float line = y + h + 12, step = w / 5, icon = small + 7;
            for (int k = 0; k < 5; k++)
            {
                b.Signs[k] = Quill.Picture(home, Signs[k], x + k * step + 2, line, icon, icon);
                b.Signs[k].preserveAspect = true;
                b.Counts[k] = Quill.Write(home, Quill.Roman, small, Quill.Ink, TextAnchor.MiddleLeft, x + k * step + icon + 5, line, step - icon - 5, icon);
            }
            line += icon + 6;
            Quill.Picture(home, "mote", x, line, large + 8, large + 8);
            b.Sugar = Quill.Write(home, Quill.Roman, large, Quill.Ink, TextAnchor.MiddleLeft, x + large + 14, line, w - large - 14, large + 8);
            line += large + 10;
            b.Day = Quill.Write(home, Quill.Italic, small - 2, Quill.FadedInk, TextAnchor.UpperLeft, x + 2, line, w, (Sheet.Tall ? 2 : 3) * small + 8);
            b.Day.lineSpacing = 0.95f;
            b.Day.resizeTextForBestFit = true; // on a phone the plate begins right below
            b.Day.resizeTextMinSize = small - 7;
            b.Day.resizeTextMaxSize = small - 2;
            b.Day.verticalOverflow = VerticalWrapMode.Truncate;
            return b;
        }

        public override void Opened()
        {
            clock = 0;
            // Other pages may have let these go.
            bool dark = Trial != null && Trial.Of.Sky == Sky.Rain;
            var site = Trial != null ? Trial.Left.Site : Site.Glade;
            foreach (var b in beds)
            {
                b.Land.sprite = Quill.Art(Glade.LandOf(site, dark ? Season.Autumn : High ? Trial.Left.Season : Season.Summer));
                b.Earth.sprite = Quill.Art(Glade.EarthOf(site, High && Trial.Left.Season == Season.Winter));
                b.Dusk.color = dark ? new Color(0.08f, 0.1f, 0.24f, 0.34f) : site == Site.Cleft ? new Color(0.06f, 0.1f, 0.2f, 0.3f) : Color.clear;
                b.Level = 0;
            }
        }

        // ---------- what the player does ----------

        void Try(int place)
        {
            if (Trial == null || Trial.Tried >= 0 || Solved) return;
            int remedy = Trial.Order[place];
            if (Book.Failed.Contains(remedy)) return;
            var before = Counts(Trial.Changed);
            Trial.Try(remedy);
            Book.Lute.Pluck(4);
            var after = Counts(Trial.Changed);
            for (int k = 0; k < given.Length; k++) given[k] = after[k] != before[k];
            clock = 0;
            foreach (var t in beds[0].Trees) t.Leap();
            beds[0].Under.Leap();
            Refresh();
        }

        /// <summary>The great button: back to the wood with the answer, or another try.</summary>
        void On()
        {
            if (Trial == null) { Book.Turn(Book.Ribbon.Wood); return; }
            if (!Trial.Over) return;
            if (Trial.Found)
            {
                if (!Solved) Solve(); // where two ways are right, the player takes the one that was tried last
                Book.ShowHealed();
                return;
            }
            Trial.Again();
            Refresh();
        }

        /// <summary>The small button: the page about it, or back to the wood without an answer.</summary>
        void Aside()
        {
            if (Solved) { Book.LeaveGarden(true); return; }
            if (Trial == null || !Trial.Found) { Book.Turn(Book.Ribbon.Wood); return; }
            Trial.Again();
            Refresh();
        }

        /// <summary>Whether the riddle that is being tried has been answered.</summary>
        public bool Solved => Trial != null && Trial.Found && Codex.Riddle != Trial.Of;

        void Solve()
        {
            Codex.Judge(Trial);
            Book.Game.Save();
        }

        // ---------- showing it ----------

        public override void Refresh()
        {
            if (Trial == null) return;
            var d = Trial.Of;
            bool tried = Trial.Tried >= 0, over = Trial.Over;
            Quill.Snug(heading, d.Scene, 32);
            ask.text = d.Ask;
            days.text = !tried ? Scribe.Count(LiberSilvae.Trial.Days, "day") + " will pass" : over ? "After " + Trial.Day + " days" : "Day " + (Trial.Day + 1) + " of " + LiberSilvae.Trial.Days;
            sky.sprite = Quill.Art(d.Sky == Sky.Rain ? "weather_rain" : d.Sky == Sky.Heat ? "weather_heat" : "weather_clear");
            // Until something is tried the beds are alike, so one is enough, and what it shows stands beside it.
            beds[1].All.SetActive(tried);
            ShowClues(!tried);
            Show(beds[0], Trial.Changed, Trial.ChangedSugar, tried ? d.Remedies[Trial.Tried].Name : "Two beds stand like this");
            Show(beds[1], Trial.Left, Trial.LeftSugar, "This one is left alone");
            for (int i = 0; i < 3; i++)
            {
                int n = Trial.Order[i];
                var r = d.Remedies[n];
                var o = offers[i];
                bool failed = Book.Failed.Contains(n), helped = Book.Helped.Contains(n), chosen = Trial.Tried == n, can = !tried && !failed;
                string art = "card_" + r.Art;
                o.Picture.sprite = Quill.Has(art) ? Quill.Art(art) : null;
                o.Picture.color = !o.Picture.sprite ? new Color(0.16f, 0.20f, 0.36f) : can || chosen ? Color.white : new Color(0.62f, 0.58f, 0.52f);
                o.Plate.color = can || chosen ? Color.white : new Color(0.86f, 0.82f, 0.74f);
                Quill.Snug(o.Name, r.Name, Sheet.Tall ? 30 : 20);
                o.Words.text = r.Words;
                o.Mark.text = chosen ? over ? Trial.Found ? "It helped" : "No help" : "In the first bed" : failed ? "No help" : helped ? "It helped" : "";
                o.Press.interactable = can;
                if (Sheet.Tall) o.Plate.gameObject.SetActive(!over);
            }
            if (Sheet.Tall) verdictBox.SetActive(over); // before that, the ribbons at the foot lead back to the wood
            Speak(over, tried);
        }

        void Speak(bool over, bool tried)
        {
            var d = Trial.Of;
            aside.gameObject.SetActive(!tried || over);
            on.gameObject.SetActive(over);
            if (!over)
            {
                verdict.text = tried ? "Both beds have the same sky, and the same days." : Book.Helped.Count > 0
                    ? "The beds are as they were. Try what is left, or take again what helped." : Book.Failed.Count == 0
                    ? "Choose one thing to change in the first bed. The second is left alone. After six days, see which " + (d.Stands == null ? "has kept more sugar." : "has more " + d.Unit + ".") : "The beds are as they were. Choose something else to try.";
                aside.Label.text = "Back to the wood";
                return;
            }
            string kept = Trial.ChangedSugar == Trial.LeftSugar ? "Both beds " + Kept(Trial.LeftSugar) + ". "
                : d.Of + " " + Red(Kept(Trial.ChangedSugar)) + ", and the one left alone " + Kept(Trial.LeftSugar) + ". ";
            if (d.Stands != null) kept = Trial.ChangedSugar == Trial.LeftSugar ? "Both beds have " + Trial.LeftSugar + " " + d.Unit + ". "
                : d.Of + " has " + Red(Trial.ChangedSugar + " " + d.Unit) + ", and the one left alone " + Trial.LeftSugar + ". ";
            if (d.Of == "Each bed") kept = kept.Replace("Each bed ", "It ").Replace("the one left", "the bed left");
            var r = d.Remedies[Trial.Tried];
            bool choice = Trial.Found && !Solved;
            verdict.text = kept + r.Seen + (choice ? "\n" + Red(r.Way) : "");
            on.Label.text = choice ? "Take this way" : Trial.Found ? "See why it helped" : "Try something else";
            aside.Label.text = choice ? "Try the others first" : Trial.Found ? "Read of it in the book" : "Back to the wood";
        }

        static string Kept(int sugar) => sugar < 0 ? "lost " + -sugar + " sugar" : "kept " + sugar + " sugar";

        static int Sum(Wood w)
        {
            int sum = 0;
            foreach (var p in w.S.places) if (p.tree.Here) sum += p.tree.size[0] + p.tree.size[1] + p.tree.size[2];
            return sum;
        }

        int[] Counts(Wood w)
        {
            var p = Trial.PlantOf(w);
            if (w.Inner && p.Here)
            {
                var d = Trial.Day == 0 ? Trial.Yesterday : Trial.DeedOf(w);
                var share = Wood.Nimble(p.Kind) ? w.Best(p.Kind, d.Caught, d.Leaves, w.GlareUnder(w.Now)) : w.ShareOf(p.kind);
                return new[] { share.Green, share.Gold, share.White, d.Jars, w.LeavesOf(p) };
            }
            return new[] { w.LeavesOf(p), w.BranchesOf(p), w.RootsOf(p), w.PipeOf(p), w.S.places[0].water };
        }

        void Show(Bed b, Wood w, int sugar, string name)
        {
            int large = Sheet.Tall ? 38 : 34;
            if (Trial.Of.Stands != null && Trial.Day == 0) b.Stood = sugar;
            float turf = b.H * 0.7f, scale = turf / 372;
            int stand = Stands(places => places[1].tree) ? 2 : 1;
            bool beneath = Stands(places => places[0].under);
            // A bed that was given more is drawn a little greater than the other, and one that was cut back a little smaller.
            float more = stand > 1 || beneath ? 1 : 1 + 0.35f * (Mathf.Sqrt(Sum(w) / (float)Mathf.Max(1, Sum(Trial.Left))) - 1);
            int age = 0;
            foreach (var bed in new[] { Trial.Changed, Trial.Left }) foreach (var place in bed.S.places) if (place.tree.Here) age = Mathf.Max(age, place.tree.age);
            float near = Near[age];
            for (int t = 0; t < 2; t++)
            {
                var p = w.S.places[t].tree;
                float x = b.W * (beneath ? 0.40f : stand == 1 ? 0.5f : t == 0 ? 0.28f : 0.73f), size = (stand == 1 ? 1 : 0.86f) * scale * near * more;
                b.Trees[t].Show(w, t, false, High ? (int)w.Season + 0.5f : 1.5f, size);
                b.Trees[t].Root.anchoredPosition = new Vector2(x, -turf - 5);
                ShowRoots(b, b.Roots[t], p, x, turf, scale * (0.4f + 0.7f * near), b.W * 0.9f / stand);
            }
            var home = w.S.places[0];
            b.Under.Show(home.under, 1.5f, false, scale * near * 1.15f);
            b.Under.Root.anchoredPosition = new Vector2(b.W * 0.74f, -turf - 9);
            ShowRoots(b, b.UnderRoots, home.under, b.W * 0.74f, turf, scale * (0.4f + 0.7f * near), b.W * 0.4f);
            float deep = w.Site == Site.Rock ? (b.H - turf) * 0.24f * Mathf.Clamp01(w.S.deep / 120f) : 0;
            Quill.Place(b.Deep.rectTransform, 0, b.H - deep, b.W, deep);
            b.Tap.enabled = home.tree.tap;
            ShowTap(b.Tap, b.W * (stand == 1 ? 0.5f : 0.28f), turf + 8, b.H - turf - 14);
            b.Cover.enabled = home.cover > 0;
            b.Cover.sprite = Quill.Has("thing_cover") ? Quill.Art("thing_cover") : null;
            b.Cover.color = b.Cover.sprite ? Color.white : new Color(0.34f, 0.28f, 0.12f, 0.9f);
            b.Name.text = name;
            b.Log.enabled = w.S.places[0].logs > 0;
            b.Humus.color = new Color(1, 1, 1, 0.2f * w.S.places[0].rich);
            int[] counts = Counts(w);
            for (int k = 0; k < 5; k++)
            {
                b.Signs[k].enabled = b.Counts[k].enabled = (stand == 1 || Trial.Of.Clues.Length > 3) && Trial.Tried >= 0;
                b.Signs[k].sprite = Quill.Art(w.Inner ? Quill.Either(HandSigns[k], "mote") : Signs[k]);
                b.Counts[k].text = counts[k].ToString();
                b.Counts[k].color = b == beds[0] && given[k] ? Quill.Rubric : Quill.Ink;
            }
            if (Trial.Tried < 0)
            {
                var was = Trial.Yesterday;
                b.Day.color = Quill.Ink;
                bool any = Trial.PlantOf(Trial.Left).Here, sleeps = any && was.Leaves == 0, hot = Trial.Left.Dry && Trial.Of.Sky == Sky.Heat;
                Quill.Snug(b.Sugar, Trial.Of.Stands != null ? sugar + " " + Trial.Of.Unit : was.Made + " sugar a day", large);
                b.Day.text = sleeps ? "It has no leaf open, and makes nothing." : any && Trial.Left.Frozen ? "The ground is frozen. Without water it makes no sugar." : any && Trial.Of.Stands != null ? "It makes " + was.Made + " sugar a day, and burns " + was.Burnt + " to stay alive." : !any ? "Nobody stands in the gap." : (was.Burnt == 0 ? "On such a day it does no work at all." : Small ? "The " + Who(Trial.Left) + " burns " + was.Burnt + " to stay alive."
                    : stand == 1 ? "It burns " + was.Burnt + (was.Burnt <= was.Made && was.Made > 0 ? " of them" : "") + " to stay alive." : "The first tree burns " + was.Burnt + " of them.")
                    + (Trial.Left.Inner ? "\nEach jar that is baked makes one sugar." : hot ? Trial.Left.S.narrow ? "\nEach sugar takes one ray and one water." : "\nIn this heat, each sugar takes two water." : "\nEach sugar takes one ray and one water.");
                return;
            }
            if (Trial.Of.Stands != null) Quill.Snug(b.Sugar, sugar + " " + Trial.Of.Unit, large);
            else b.Sugar.text = Trial.Day == 0 ? "No sugar yet" : sugar < 0 ? -sugar + (Sheet.Tall ? " lost" : " sugar lost") : sugar + (Sheet.Tall ? " sugar" : " sugar kept");
            var deed = Trial.DeedOf(w);
            b.Day.color = Quill.FadedInk;
            b.Day.text = Trial.Day == 0 ? "" : !Trial.PlantOf(w).Here ? "Nobody stands here." : deed.Leaves == 0 ? "No leaf is open on the " + Who(w) + "." : w.Frozen ? "The ground is frozen. No water comes up."
                : w.Inner ? "It caught " + deed.Caught + " rays and filled " + deed.Jars + " jars. Its bakers could use " + deed.Bakes + ". It made " + deed.Made + " and burnt " + deed.Burnt + "."
                : "The " + Who(w) + " caught " + deed.Caught + " rays and drank " + deed.Drank + ". It made " + deed.Made + " and burnt " + deed.Burnt + ".";
        }

        /// <summary>Whether the riddle is about what grows beneath the tree.</summary>
        bool Small => Trial.Of.Small;
        /// <summary>The plant that the bed is about, in a word.</summary>
        string Who(Wood w) => Trial.Of.Of == "Each bed" ? Stands(places => places[1].tree) ? "first" : "tree" : Trial.Of.Of == "The sapling" ? "sapling" : Trial.PlantOf(w).Kind.Name.ToLowerInvariant();

        /// <summary>Whether such a plant stands in either of the beds.</summary>
        bool Stands(System.Func<List<Place>, Plant> which) => which(Trial.Changed.S.places).Here || which(Trial.Left.S.places).Here;

        static void ShowRoots(Bed b, Image roots, Plant p, float x, float turf, float scale, float most)
        {
            roots.enabled = p.Here;
            if (!p.Here) return;
            var look = Quill.Art("thing_roots_" + AgeIds[p.age]);
            roots.sprite = look;
            float wide = Mathf.Min(most, (40 + p.size[(int)Part.Roots] * 6f) * scale), tall = Mathf.Min(b.H - turf - 14, wide * look.rect.height / look.rect.width);
            Quill.Place(roots.rectTransform, x - wide / 2, turf + 1, wide, tall);
        }

        /// <summary>One root that goes straight down.</summary>
        static void ShowTap(Image tap, float x, float y, float tall)
        {
            bool painted = Quill.Has("thing_taproot");
            if (painted) tap.sprite = Quill.Art("thing_taproot");
            tap.color = painted ? Color.white : new Color(0.42f, 0.27f, 0.15f);
            float wide = painted ? tall * tap.sprite.rect.width / tap.sprite.rect.height : 5;
            Quill.Place(tap.rectTransform, x - wide / 2, y, wide, tall);
        }

        public override void Frame(float dt)
        {
            if (Trial == null) return;
            drift += dt;
            if (Trial.Tried >= 0 && !Trial.Over && (clock += dt / DayLength) >= 1)
            {
                clock = 0;
                Trial.Pass();
                Rise(beds[0], Trial.Changed);
                Rise(beds[1], Trial.Left);
                if (Trial.Over)
                {
                    (Trial.Found ? Book.Helped : Book.Failed).Add(Trial.Tried);
                    if (Trial.Found) Book.Lute.Solved(); else Book.Lute.Failed();
                    if (!Trial.Found || Trial.Of.Right == 1) Solve();
                }
                Refresh();
            }
            Move(beds[0], Trial.Changed, dt);
            Move(beds[1], Trial.Left, dt);
        }

        void Rise(Bed b, Wood w)
        {
            int kept = Trial.Of.Weighs(w);
            if (Trial.Of.Stands != null)
            {
                int stands = Trial.Of.Stands(w);
                kept = stands - b.Stood;
                b.Stood = stands;
            }
            b.Rising.text = kept == 0 && Trial.Of.Stands != null ? "" : (kept < 0 ? "\u2013" : "+") + Mathf.Abs(kept);
            b.Rise = 0;
        }

        static void Move(Bed b, Wood w, float dt)
        {
            foreach (var t in b.Trees) t.Frame(dt, 1);
            b.Under.Frame(dt, 1);
            float level = (b.H * 0.3f - 34) * Mathf.Clamp01(w.S.places[0].water / 80f);
            b.Level += (level - b.Level) * Mathf.Min(1, dt * 5);
            Quill.Place(b.Water.rectTransform, 0, b.H - b.Level, b.W, b.Level);
            if (b.Rise >= 1) return;
            b.Rise = Mathf.Min(1, b.Rise + dt / 0.75f);
            b.Rising.rectTransform.anchoredPosition = new Vector2(b.W / 2, -b.H * (0.36f - 0.12f * b.Rise));
            var c = b.Rising.color;
            c.a = Mathf.Clamp01(3 * (1 - b.Rise));
            b.Rising.color = c;
        }
    }
}
