using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The wood as it grows: the calendar and the count of sugar above the picture, and the chosen place below it.</summary>
    public sealed partial class GladePage : Page
    {
        static readonly string[] Ordinals = { "First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Ninth", "Tenth" };
        static readonly string[] SkyArt = { "weather_clear", "weather_cloud", "weather_rain", "weather_heat" };
        static readonly string[] OmenWords = { "", "a dry year", "a wet year", "a mild winter", "a late frost" };
        static readonly string[] PartNames = { "Leaves", "Branches", "Roots", "Trunk" };
        static readonly string[] PartArt = { "icon_leaf", "icon_branch", "icon_root", "icon_trunk" };
        static readonly string[] Wants = { "", "Short of light", "Short of water", "Short of leaves", "Short of branches", "Short of roots", "Its trunk is too thin", "Its narrow pores let in too little air", "Too hot for a sapling without shade", "The soil can feed only some of its leaves", "Its store could open only some of its leaves", "Frost has taken its leaves", "Its kitchen lacks hands", "Its attic lacks hands" };
        const float StripY = 652, StripH = 204;

        sealed class PartCard
        {
            public GameObject Box;
            public Image Look;
            public Text Name, Have, Short, Riddle;
            public PlateButton Grow, Cut;
        }

        sealed class KindCard
        {
            public GameObject Box;
            public Image Picture;
            public Text Name, Cost;
            public PlateButton Sow;
        }

        public readonly Glade Glade;
        Text initial, year, season, sugar, net, omen;
        readonly Image[] days = new Image[5];
        readonly PlateButton[] pace = new PlateButton[Sheet.Tall ? 3 : 4];
        PlateButton treeTab, underTab, fell;
        Text covered, soil, title, words, account, boons, goal, land;
        Gauge water;
        readonly PartCard[] parts = new PartCard[4];
        readonly KindCard[] kinds = new KindCard[Kind.All.Count];
        GameObject partRow, kindRow, craftRow;
        PlateButton clear;
        GameObject notice;
        Text noticeWords;
        int sureToFell = -1;
        float counted, beat;

        public GladePage(Book book) : base(book, "GladePage", "book_wide")
        {
            Glade = Sheet.Tall ? new Glade(book, Leaf, Edge, PictureY, Room, PictureH) : new Glade(book, Leaf);
            if (Sheet.Tall) BindTall();
            else BindWide();
        }

        void BindWide()
        {
            var box = Quill.Picture(Leaf, "initial_blue", 70, 36, 54, 54);
            initial = Quill.Write(box.transform, Quill.Uncial, 38, Quill.Gold, TextAnchor.MiddleCenter, 0, -1, 54, 54);
            year = Quill.Write(Leaf, Quill.Uncial, 29, Quill.Rubric, TextAnchor.MiddleLeft, 134, 32, 300, 36);
            season = Quill.Write(Leaf, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleLeft, 136, 64, 330, 28);

            Quill.Write(Leaf, Quill.Italic, 18, Quill.FadedInk, TextAnchor.MiddleRight, 424, 36, 88, 50, "The days\nto come");
            for (int i = 0; i < days.Length; i++) days[i] = Quill.Picture(Leaf, "weather_clear", i == 0 ? 516 : 530 + i * 44, i == 0 ? 38 : 43, i == 0 ? 48 : 38, i == 0 ? 48 : 38);
            BindFrosts();
            omen = Quill.Write(Leaf, Quill.Italic, 21, Quill.Rubric, TextAnchor.MiddleLeft, 750, 40, 160, 44);

            goal = Quill.Write(Leaf, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleCenter, 900, 32, 230, 58);

            for (int i = 0; i < 4; i++)
            {
                int p = i;
                pace[i] = Quill.Button(Leaf, 1136 + i * 41, 42, 38, 40, 20, () => { if (p == 3) Hurry(); else Go(p); });
                pace[i].Label.fontSize = pace[i].Size = i == 3 ? 27 : 19;
                if (i == 3) pace[i].Label.rectTransform.anchoredPosition += new Vector2(0, 2); // the sign sits low in its line
            }
            Quill.Picture(Leaf, "mote", 1302, 42, 40, 40);
            sugar = Quill.Write(Leaf, Quill.Roman, 42, Quill.Ink, TextAnchor.MiddleLeft, 1348, 32, 180, 46);
            net = Quill.Write(Leaf, Quill.Italic, 18, Quill.Ink, TextAnchor.MiddleLeft, 1350, 70, 190, 24);

            // ---------- the strip below ----------
            var left = Quill.Picture(Leaf, "plate", 64, StripY, 262, StripH, 8).transform;
            treeTab = Quill.Button(left, 10, 10, 242, 40, 20, () => Book.Choose(Book.Chosen, false));
            underTab = Quill.Button(left, 10, 54, 242, 40, 20, () => Book.Choose(Book.Chosen, true));
            land = Quill.Write(left, Quill.Italic, 17, Quill.FadedInk, TextAnchor.MiddleLeft, 14, 51, 240, 46);
            land.resizeTextForBestFit = true; // some grounds need more words than others
            land.resizeTextMinSize = 12;
            land.resizeTextMaxSize = 17;
            land.verticalOverflow = VerticalWrapMode.Truncate;
            soil = Quill.Write(left, Quill.Roman, 19, Quill.Ink, TextAnchor.MiddleLeft, 14, 98, 240, 26);
            water = new Gauge(left, new Color32(0x4F, 0x86, 0xC8, 255), 12, 126, 238, 20);
            covered = Quill.Edged(Quill.Write(left, Quill.Roman, 16, Quill.Cream, TextAnchor.MiddleCenter, 12, 125, 238, 20));
            fell = Quill.Button(left, 10, 156, 242, 38, 19, Fell);

            var mid = Quill.Picture(Leaf, "plate", 336, StripY, 846, StripH, 8).transform;
            title = Quill.Write(mid, Quill.Uncial, 25, Quill.Rubric, TextAnchor.MiddleLeft, 18, 6, 500, 36);
            words = Quill.Write(mid, Quill.Italic, 20, Quill.Ink, TextAnchor.MiddleRight, 330, 6, 498, 36);
            Fit(words, 13);
            partRow = Quill.Box(mid, "Parts", 0, 0, 846, StripH).gameObject;
            for (int i = 0; i < 4; i++) parts[i] = BindPart(partRow.transform, i);
            kindRow = Quill.Box(mid, "Kinds", 0, 0, 846, StripH).gameObject;
            for (int i = 0; i < kinds.Length; i++) kinds[i] = BindKind(kindRow.transform, i);
            BindCrafts(mid);
            clear = Quill.Button(mid, 263, 98, 320, 58, 25, Clear);

            var right = Quill.Picture(Leaf, "plate", 1192, StripY, 344, StripH, 8).transform;
            account = Quill.Write(right, Quill.Roman, 19, Quill.Ink, TextAnchor.UpperLeft, 16, 10, 316, 124);
            account.lineSpacing = 1.02f;
            boons = Quill.Write(right, Quill.Italic, 18, Quill.FadedInk, TextAnchor.LowerLeft, 16, 128, 316, 68);
            Fit(boons, 12);
            BindSwitches(98, 128, 176, 42, 19);

            Quill.Touch(Leaf, 900, 28, 232, 64, Book.ShowGoal);
            BindGoal(20);
            BindNights(20);
            BindNotice(21);
        }

        /// <summary>Beside each day to come, whether its night brings frost, for whoever can read the signs.</summary>
        readonly Image[] frosts = new Image[Wood.SignsShow];
        void BindFrosts()
        {
            for (int i = 0; i < frosts.Length; i++)
            {
                frosts[i] = Quill.Picture(days[i].transform, Quill.Either("icon_frost", "badge"), days[i].rectTransform.sizeDelta.x * 0.5f, days[i].rectTransform.sizeDelta.y * 0.5f, days[i].rectTransform.sizeDelta.x * 0.62f, days[i].rectTransform.sizeDelta.y * 0.62f);
                frosts[i].preserveAspect = true;
            }
        }

        /// <summary>Makes the letters as small as the room asks for, but no smaller than this.</summary>
        static void Fit(Text t, int least)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = least;
            t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>Where a ground asks for certain kinds, it says so beside the seeds.</summary>
        string SowingWords(int kinds, bool under) => kinds == 1 ? "One kind is all there is, for now." : under ? "In shade, choose what can live on little light."
            : Codex.S.standing >= 3 * Goal.PerChapter && Codex.Goal != null ? "It asks for " + Codex.Goal.Words + "." : "A different kind next door makes both grow better.";

        void BindNotice(int size)
        {
            var plaque = Quill.Picture(Leaf, "card", 0, 0, 770, 52, 14, true);
            notice = plaque.gameObject;
            noticeWords = Quill.Write(plaque.transform, Quill.Roman, size, Quill.Ink, TextAnchor.MiddleCenter, 16, 0, 738, 51);
            var press = notice.AddComponent<Button>();
            press.targetGraphic = plaque;
            press.onClick.AddListener(() =>
            {
                if (News(Wood) != null) { newsUntil = 0; Refresh(); }
                else if (Codex.Riddle != null) Book.Turn(Book.Ribbon.Garden);
                else if (Codex.WillStand) Book.StormComes();
            });
        }

        PartCard BindPart(Transform row, int i)
        {
            float x = 12 + i * 206;
            var plate = Quill.Picture(row, "plate", x, 44, 204, 150, 8);
            var c = new PartCard { Box = plate.gameObject };
            var t = plate.transform;
            c.Look = Quill.Picture(t, PartArt[i], 10, 10, 50, 50);
            c.Name = Quill.Write(t, Quill.Uncial, 23, Quill.Ink, TextAnchor.MiddleLeft, 68, 6, 132, 30, PartNames[i]);
            c.Have = Quill.Write(t, Quill.Roman, 18, Quill.Ink, TextAnchor.UpperLeft, 68, 36, 134, 44);
            c.Short = Quill.Write(t, Quill.Italic, 18, Quill.Rubric, TextAnchor.MiddleCenter, 6, 74, 192, 24);
            c.Riddle = Quill.Write(t, Quill.Italic, 19, Quill.FadedInk, TextAnchor.MiddleCenter, 14, 10, 176, 130, Hidden);
            c.Grow = Quill.Button(t, 10, 102, 184, 40, 20, () => Grow(i));
            c.Cut = Quill.Button(t, 122, 102, 74, 40, 17, () => Cut(i));
            c.Cut.gameObject.AddComponent<Hover>().Over = over => { cutting = over ? i : cutting == i ? -1 : cutting; Refresh(); };
            return c;
        }

        const string Hidden = "<size=52>?</size>\nstill a riddle";

        void Go(int at)
        {
            Book.Game.Hurry(false);
            Book.Game.Pace = at;
            Refresh();
        }

        /// <summary>Lets the days hurry by until something can be done, or stops them.</summary>
        void Hurry()
        {
            if (Wood.S.offer == 0) Book.Game.Hurry(!Book.Game.Skips);
            Refresh();
        }

        void Cut(int part)
        {
            var p = Wood.At(Book.Chosen, Book.ChosenUnder);
            bool lays = Wood.Lays, raises = Wood.Raises(p, (Part)part);
            if (!Wood.Prune(Book.Chosen, Book.ChosenUnder, (Part)part)) return;
            Glade.Grew(Book.Chosen, Book.ChosenUnder);
            Book.Lute.Snip();
            Tell((lays ? "What was cut off covers the ground here for " + Wood.S.places[Book.Chosen].cover + " days." : "What was cut off feeds the trunk, and the next ring now costs " + Wood.GrowCost(p, Part.Trunk) + ".")
                + (raises ? " The crown is raised, and " + Wood.RaiseLets * p.raised + " more rays come in below it." : "") + " The wounds heal until " + NextSeason(Wood) + ".");
            Changed();
        }

        void Grow(int part)
        {
            if (!Wood.Grow(Book.Chosen, Book.ChosenUnder, (Part)part)) return;
            Book.Lute.Grow(part);
            Glade.Grew(Book.Chosen, Book.ChosenUnder);
            Changed();
        }

        void Sow(int kind)
        {
            if (!Wood.Sow(kind, Book.Chosen, Book.ChosenUnder)) return;
            Book.Lute.Pluck(5);
            Glade.Grew(Book.Chosen, Book.ChosenUnder);
            Changed();
        }

        KindCard BindKind(Transform row, int k)
        {
            var c = new KindCard();
            var plate = Quill.Picture(row, "plate", 0, 44, 90, 150, 8, true);
            c.Box = plate.gameObject;
            c.Picture = Quill.Fill(plate.transform, Color.white, 6, 4, 78, 76);
            c.Picture.preserveAspect = true;
            c.Name = Quill.Write(plate.transform, Quill.Roman, 19, Quill.Ink, TextAnchor.MiddleCenter, 0, 80, 90, 24);
            var touch = (RectTransform)Quill.Touch(plate.transform, 0, 0, 90, 150, () =>
            {
                // A finger cannot rest upon a kind to read of it, so its first touch only tells.
                if (Input.touchCount > 0 && picked != k) { picked = k; Refresh(); }
                else Sow(k);
            }).transform;
            touch.anchorMin = Vector2.zero; touch.anchorMax = Vector2.one;
            touch.offsetMin = touch.offsetMax = Vector2.zero;
            c.Sow = Quill.Button(plate.transform, 6, 106, 78, 38, 20, () => Sow(k));
            var look = plate.gameObject.AddComponent<Hover>();
            look.Over = over => { hovered = over ? k : hovered == k ? -1 : hovered; Refresh(); };
            return c;
        }

        int hovered = -1, picked = -1, cutting = -1;

        static string NextSeason(Wood w) => ((Season)(((int)w.Season + 1) % 4)).ToString().ToLowerInvariant();

        void Changed()
        {
            sureToFell = -1;
            Book.Game.Hurry(false);
            Book.Game.Save();
            Refresh();
        }

        void Clear()
        {
            if (!Wood.Open(Book.Chosen)) return;
            Book.Lute.Thud();
            Changed();
        }

        void Fell()
        {
            if (sureToFell != Book.Chosen) { sureToFell = Book.Chosen; Refresh(); return; }
            bool under = Book.ChosenUnder;
            if (!Wood.S.over && Wood.S.offer == 0) { Glade.Felling(Book.Chosen, under); Book.Lute.Snip(); Book.Lute.Thud(); }
            if (Wood.Fell(Book.Chosen, under) && under) Book.Choose(Book.Chosen, false);
            Changed();
        }

        public void Chose()
        {
            sureToFell = hovered = picked = cutting = -1;
            Glade.LookAt(Book.Chosen);
        }

        public override void Opened() => Glade.LookAt(Book.Chosen, true);

        public override void Refresh()
        {
            var w = Wood;
            if (w == null) return;
            Glade.Refresh();
            Heading(w);
            Strip(w);
            string tell = News(w) ?? (Codex.Riddle != null ? Codex.Riddle.Riddle + " " + Red("Press here to try out what helps.")
                : Codex.WillStand ? "This wood is strong enough to stand for good. " + Red("Press here to let the storm come") + ", or grow on." : Guide(w) ?? LastCut(w));
            notice.SetActive(tell != null && w.S.offer == 0);
            float below = ShowGoal(w);
            if (Sheet.Tall) PlaceTools(below);
            if (!notice.activeSelf) ShowNights(w, below);
            if (tell != null)
            {
                noticeWords.text = tell;
                if (Sheet.Tall) { NoticeTall(below); return; }
                float tall = noticeWords.preferredHeight > 40 ? 78 : 52; // room for a second line
                Quill.Place((RectTransform)notice.transform, 415, below, 770, tall);
                Quill.Place(noticeWords.rectTransform, 16, 0, 738, tall - 1);
                if (notice.activeSelf) ShowNights(w, below + tall + 6);
            }
        }

        /// <summary>In the last days before the storm, what stands in the crown can still become a ring.</summary>
        string LastCut(Wood w)
        {
            if (!w.Can(Power.Prune) || w.S.years * Wood.YearDays - w.S.day > 2 * Wood.SeasonDays) return null;
            for (int i = 0; i < w.S.places.Count; i++)
                for (int part = 0; part < 3; part++)
                    if (w.At(i, false).Here && w.At(i, false).Rings < Kind.Ancient && w.CanPrune(i, false, (Part)part))
                        return "The storm is near, and new leaves have no time left to earn. Cut a tree back, and it may still gain a ring.";
            return null;
        }

        string news;
        int newsUntil;

        /// <summary>Tells what has just happened in the wood, for a few days or until it is pressed.</summary>
        public void Tell(string words) { if (Wood == null) return; news = words; newsUntil = Wood.S.day + 6; }

        /// <summary>The year, of this wood alone, in which the advice below was last given.</summary>
        (int seed, int year) advised = (0, -1);

        /// <summary>Once in every year, when a ring is within reach that this ground needs, tells what it costs and how soon it could be paid for.</summary>
        public void Advise(Wood w)
        {
            if (advised == (w.S.seed, w.Year) || News(w) != null || Codex.Riddle != null) return;
            var (place, cost, days) = Codex.WorthSaving();
            if (place < 0) return;
            advised = (w.S.seed, w.Year);
            Tell("Only rings hold against the storm. The next, for the " + w.At(place, false).Kind.Name.ToLowerInvariant() + ", costs " + Red(cost.ToString()) + ". Buy nothing else, and in about "
                + Scribe.Count(days, "day") + " there is sugar enough for it.");
        }

        string News(Wood w) => news != null && w.S.day < newsUntil && newsUntil - w.S.day <= 6 ? news : null;

        /// <summary>A few words for the first steps of the first wood.</summary>
        string Guide(Wood w)
        {
            if (Codex.S.woods > 0 || w.S.day > 60) return null;
            var first = w.S.places[3].tree;
            if (!first.Here) return "One pine seed is thine. Press “Sow here”, then " + (Sheet.Tall ? "“Sow pine”." : "choose the pine.");
            if (first.Growths == 0) return w.CanGrow(3, false, Part.Leaves) ? "Each day it makes sugar. Spend it below, and grow more leaves." : null;
            if (!Codex.S.skipped && w.S.day > 6 && w.Offers().Count == 0) return "Nothing to do today? Press » above, and the days hurry by until there is.";
            if (Codex.Can(Power.Rings) && first.Rings < Kind.Mature) return "The great storm fells every wood that is not strong enough. Two rings make a pine mature, and then it can stand.";
            if (Codex.Can(Power.Roots) && first.parts[(int)Part.Roots] == 0) return "Now roots can grow as well. Leaves can only use what the roots bring.";
            return null;
        }

        void Heading(Wood w)
        {
            year.text = "The " + Ordinals[Mathf.Min(w.Year, 9)] + " Year";
            initial.text = Ordinals[Mathf.Min(w.Year, 9)].Substring(0, 1);
            int left = w.S.years - w.Year;
            season.text = w.Season + (left > 1 ? ".  " + Scribe.Count(left, "year") + " to the storm" : ".  The storm is near");
            for (int i = 0; i < days.Length; i++) days[i].sprite = Quill.Art(SkyArt[(int)w.SkyOn(w.S.day + i)]);
            for (int i = 0; i < frosts.Length; i++) frosts[i].enabled = w.Cold && w.Can(Power.Signs) && w.FrostOn(w.S.day + i);
            string says = OmenWords[(int)w.Omen];
            omen.text = says == "" ? "" : Cap(says);
            goal.text = Codex.Goal == null ? "Every wood stands" : Codex.Goal.Name;
            bool skips = Book.Game.Skips;
            int now = skips ? -1 : Book.Game.Pace;
            pace[0].Choose("II", now == 0);
            if (Sheet.Tall) pace[1].Choose(Book.Game.Pace == 2 ? "2" : "1", now > 0);
            else for (int i = 1; i < 3; i++) pace[i].Choose(i.ToString(), now == i);
            pace[pace.Length - 1].Choose("»", skips);
            int today = w.MadeToday - w.BurntToday;
            net.text = w.S.day == 0 ? "sugar" : (today >= 0 ? "+" : "\u2013") + Mathf.Abs(today) + " yesterday";
        }

        void Strip(Wood w)
        {
            int at = Book.Chosen;
            bool under = Book.ChosenUnder;
            var place = w.S.places[at];
            var p = w.At(at, under);
            treeTab.Choose(place.tree.Here ? place.tree.Kind.Name + ", " + Kind.Ages[place.tree.age].ToLowerInvariant() : place.open ? "Open ground" : "Wild ground", !under);
            underTab.Choose(place.under.Here ? "Beneath: " + place.under.Kind.Name.ToLowerInvariant() : "Beneath: nothing yet", under);
            bool beneath = w.Can(Power.Beneath);
            underTab.gameObject.SetActive(beneath && place.tree.Here);
            if (land) { land.enabled = !beneath; land.text = Codex.Goal != null ? Codex.Goal.Land : Goal.All[0].Land; }
            bool deep = w.Can(Power.Deep);
            Quill.Snug(soil, w.Hungry && place.tree.Here ? "Rich " + place.rich + " of " + Wood.Richest + ",  feeds " + w.FedAt(at) + (Sheet.Tall ? "" : " leaves") : (deep ? "Rich " : "Rich soil ") + place.rich + " of " + Wood.Richest + ",  water " + place.water + (deep ? ",  deep " + w.S.deep : ""), Sheet.Tall ? 24 : 19);
            covered.text = !w.Can(Power.Cover) ? "" : place.cover > 0 ? "covered for " + Scribe.Count(place.cover, "day") : "bare ground";
            ShowSwitches(w);
            water.Show(place.water / (double)w.HoldOf(place));
            fell.gameObject.SetActive(p.Here && p.age >= Kind.Young && w.Can(Power.Company));
            fell.Set(sureToFell == at ? "Truly? Press again" : under ? "Cut it down" : "Fell this tree", true);

            if (Sheet.Tall) StripTall(p, place.open);
            bool crafts = crafting && p.Here && Crafty(w) && !(Sheet.Tall && reading);
            partRow.SetActive(p.Here && !crafts && !(Sheet.Tall && reading));
            craftRow.SetActive(crafts);
            craftTab.gameObject.SetActive(p.Here && Crafty(w));
            ShowLeafTab(w, p, under ? w.UnderDeeds[at] : w.TreeDeeds[at]);
            if (!Sheet.Tall)
            {
                craftTab.Choose(crafts ? "Its growth" : "Its crafts", crafts);
                int tabs = (craftTab.gameObject.activeSelf ? 1 : 0) + (leafTab.gameObject.activeSelf ? 1 : 0);
                Quill.Place((RectTransform)leafTab.transform, tabs > 1 ? 586 : 712, 6, 122, 34);
                Quill.Place(words.rectTransform, 230, 6, 590 - 122 * tabs, 36);
            }
            kindRow.SetActive(!p.Here && place.open);
            clear.gameObject.SetActive(!place.open);
            if (!place.open)
            {
                title.text = "Wild Ground";
                bool edge = w.AtEdge(at);
                if (!w.Can(Power.Company))
                {
                    words.text = "One tree is enough to learn from, for now.";
                    account.text = "Nobody has set a spade in it yet.";
                    boons.text = "";
                    clear.gameObject.SetActive(false);
                    return;
                }
                words.text = edge ? Sheet.Tall ? "Clear it, and another tree can grow here. Tall trees beside it already use some of its light." : "Clear it, and another tree can grow here." : "The wood spreads from its edge. Clear the place beside it first.";
                clear.gameObject.SetActive(edge);
                clear.Set("Clear for " + w.OpenCost + " sugar", w.CanOpen(at));
                account.text = "Each place has its own light, soil and water. Tall trees beside it already use some of its light.";
                boons.text = "";
                return;
            }
            if (!p.Here) { Sowing(w, under); return; }

            var d = under ? w.UnderDeeds[at] : w.TreeDeeds[at];
            bool waits = w.Waits(at, under), rings = w.Found(Part.Trunk), reads = w.Can(Power.Lack);
            title.text = p.Kind.Name + ", " + Kind.Ages[p.age].ToLowerInvariant();
            var aim = under || p.old ? null : Codex.Goal;
            string missing = p.Rings == 0 || aim == null || !aim.Open(w) ? null : aim.Lacks(place);
            string count = aim == null ? "" : p.Rings < aim.Need ? p.Rings + " of " + aim.Need + " rings. " : "Ready for the storm. ";
            words.text = missing != null ? Red(missing) : waits ? "It waits. When the tree above falls, it will take its place."
                : !rings ? "" : count + (p.age < Kind.Ancient ? "One more, and it is " + Kind.Ages[p.age + 1].ToLowerInvariant() + " and has a gift for thee"
                : p.Rings < Wood.LastGift ? "One more brings another gift" : p.Rings < Wood.MostRings ? "Ancient, and still growing" : "Its trunk is as thick as it can be.");
            int[] have = { w.LeavesOf(p), w.BranchesOf(p), w.RootsOf(p), w.PipeOf(p) };
            string[] does = { "catch {0} rays", "reach {0} rays", "draw {0} water", Sheet.Tall ? "carries {0}" : "carries {0} water" };
            for (int i = 0; i < 4; i++)
            {
                var part = (Part)i;
                var c = parts[i];
                bool found = w.Found(part), cuts = i < 3 && w.Can(Power.Prune), room = w.HasRoom(at, under, part);
                c.Look.enabled = c.Name.enabled = c.Have.enabled = c.Short.enabled = found;
                c.Riddle.enabled = !found;
                c.Grow.gameObject.SetActive(found);
                c.Cut.gameObject.SetActive(found && cuts);
                if (!found) continue;
                c.Have.text = string.Format(does[i], have[i]);
                bool lacks = reads && (d.Short == Short.Leaves && i == 0 || d.Short == Short.Branches && i == 1 || d.Short == Short.Roots && i == 2 || d.Short == Short.Trunk && i == 3);
                c.Short.text = lacks ? "what it lacks most" : i == 3 && p.laid > 0 ? p.laid + (Sheet.Tall && p.laid > 99 ? " by cutting" : " paid by cutting") : i == 3 && room ? SaveFor(w.DaysTo(w.GrowCost(p, part))) : "";
                if (Sheet.Tall) PartTall(c, i, cuts);
                else ((RectTransform)c.Grow.transform).sizeDelta = new Vector2(cuts ? 110 : 184, 40);
                if (!Sheet.Tall) ((RectTransform)c.Grow.transform).anchoredPosition = new Vector2(10 + (cuts ? 55 : 92), -122);
                c.Grow.Set(!room ? waits ? "no room" : "full grown" : (i == 3 ? "ring" : "+" + w.GainOf(p, part)) + (Sheet.Tall ? "\nfor " : "  for ") + w.GrowCost(p, part), w.CanGrow(at, under, part));
                if (cuts) c.Cut.Set(p.parts[i] > 0 && w.Heals(p) ? "heals" : w.CanPrune(at, under, part) ? w.Lays ? "cut, lay" : (Sheet.Tall ? "cut, ring \u2013" : "cut \u2013") + w.PruneGain(p, part) : "cut", w.CanPrune(at, under, part));
            }
            if (crafts) ShowCrafts(w, p, at, under);
            Account(w, p, d, at);
        }

        /// <summary>How soon a ring could be paid for, if nothing else were bought.</summary>
        static string SaveFor(int days) => days < 1 || days > 40 ? "" : "save for " + Scribe.Count(days, "day");

        void Account(Wood w, Plant p, Deed d, int at)
        {
            int leaves = w.LeavesOf(p), kept = Mathf.Min(p.store, leaves);
            if (!w.InLeaf(p)) account.text = !w.Cold || !w.Can(Power.Store) || p.Kind.Nature == Nature.Golden ? "Its branches are bare, and it sleeps.\nIt burns nothing until the leaves open."
                : "Its branches are bare, and it burns nothing.\nIn its store is enough for " + Red(kept + " of its " + leaves) + " leaves." + (kept < leaves ? " The others would open one a day." : " All of them will open at once.");
            else if (d.Leaves == 0) account.text = "Its first day.\n" + p.Kind.Words;
            else
            {
                int works = Mathf.Min(w.Inner ? Mathf.Min(d.Jars, d.Bakes) : d.Caught, d.Made), more = d.Made - works;
                string lacks = !w.Can(Power.Lack) || d.Short == Short.Nothing ? "" : d.Short == Short.Light ? "It uses all the light it gets." : d.Short == Short.Food ? "The soil feeds only " + d.Fed + " of its " + leaves + " leaves."
                    : d.Short == Short.Store ? "Only " + d.Leaves + " of its " + leaves + " leaves are open yet." : d.Short == Short.Frost ? "The ground is frozen, and no water comes up." : Wants[(int)d.Short] + ".";
                if (w.Inner)
                    account.text = "Yesterday " + d.Light + " rays came. It caught " + Red(d.Caught.ToString()) + (Sheet.Tall ? " " : "\n") + "and filled " + Red(Scribe.Count(d.Jars, "jar")) + ". Its bakers can use " + Red(d.Bakes.ToString()) + ".\n"
                        + "Made " + Red(d.Made.ToString()) + " sugar" + (more > 0 ? ", " + more + " of it by good soil" + (Sheet.Tall ? " " : "\n") + "and good company" : "") + ".  Burnt " + d.Burnt + (d.Scorched > 0 ? ", " + Red(d.Scorched + " by glare") : "") + ".\n"
                        + (lacks == "" ? "" : Red(lacks));
                else account.text = "Yesterday " + d.Light + " rays came. It caught " + Red(d.Caught.ToString()) + (Sheet.Tall ? " " : "\n") + "and drank " + d.Drank + " water" + (d.Skin > 0 ? ", and lost " + d.Skin + " by its skin" : "") + ".\n"
                    + "Made " + Red(d.Made.ToString()) + " sugar" + (more > 0 ? ", " + more + " of it by good soil" + (Sheet.Tall ? " " : "\n") + "and good company" : "") + ".  Burnt " + d.Burnt + ".\n"
                    + (lacks == "" ? "" : Red(lacks));
            }
            var s = new StringBuilder();
            foreach (int b in p.boons) s.Append(s.Length > 0 ? ", " : "").Append(Boon.All[b].Name);
            boons.text = s.Length > 0 ? s.ToString() : p.Kind.Words;
            // A tree with many gifts tells of them in smaller letters, below its account.
            float down = Mathf.Max(Sheet.Tall ? 126 : 100, 14 + account.preferredHeight);
            Quill.Place(boons.rectTransform, 16, down, Sheet.Tall ? Room - 32 : 316, (Sheet.Tall ? BelowH - 52 : 196) - down);
            if (cutting >= 0) TellCut(w, p, (Part)cutting);
        }

        /// <summary>What a cut would do, while the pointer rests on its button.</summary>
        void TellCut(Wood w, Plant p, Part part)
        {
            boons.text = "";
            if (w.Raises(p, part) && !w.Heals(p) && p.parts[(int)part] > 0 && (w.Lays || p.Rings >= Wood.MostRings))
            {
                account.text = Red("Raise the crown") + "\nIt will reach " + w.PruneLoss(p, part) + " rays less, and " + Wood.RaiseLets + " more rays will come in below it." + (w.Lays ? " The boughs cover the ground." : "");
                return;
            }
            if (w.Lays && !w.Heals(p) && p.parts[(int)part] > 0)
            {
                account.text = Red("Cut it back") + "\nWhat is cut off covers the ground here for " + Wood.CoverDays * w.PruneSize(p, part) + " more days. The sun takes nothing from covered ground.";
                return;
            }
            if (w.Heals(p)) { account.text = Red("Cut it back") + "\nIt was cut in this season already. It can be cut again in " + NextSeason(w) + "."; return; }
            if (p.Rings >= Wood.MostRings) { account.text = Red("Cut it back") + "\nIts trunk is as thick as it can be, and has no use for more."; return; }
            if (p.parts[(int)part] == 0) { account.text = Red("Cut it back") + "\nThere is nothing here to cut yet."; return; }
            int off = w.PruneLoss(p, part), pays = w.PruneGain(p, part), ring = w.GrowCost(p, Part.Trunk);
            account.text = Red("Cut it back") + "\n" + (part == Part.Leaves ? "It will catch " + off + " rays less." : part == Part.Branches ? "It will reach " + off + " rays less." : "It will draw " + off + " water less.")
                + (w.Raises(p, part) ? " The crown is raised: " + Wood.RaiseLets + " more rays come in below." : "") + " What is cut off feeds the trunk: the next ring will cost " + Red((ring - pays).ToString()) + " instead of " + ring + ".";
        }

        void Sowing(Wood w, bool under)
        {
            title.text = under ? "Sow Beneath" : "Sow Here";
            if (Sheet.Tall) { SowingTall(w, under); return; }
            int n = 0, all = 0;
            for (int k = 0; k < kinds.Length; k++) if (Codex.Knows(k) && (under || !Kind.All[k].UnderOnly)) all++;
            float step = Mathf.Min(92, 822f / Mathf.Max(1, all)); // the more kinds, the closer they stand
            bool low = all > 10; // and more than ten stand in two rows
            for (int k = 0; k < kinds.Length; k++)
            {
                bool fits = Codex.Knows(k) && (under || !Kind.All[k].UnderOnly);
                kinds[k].Box.SetActive(fits);
                if (!fits) continue;
                Fold(kinds[k], low);
                if (low) Quill.Place((RectTransform)kinds[k].Box.transform, 12 + n % ((all + 1) / 2) * 824f / ((all + 1) / 2), 44 + n++ / ((all + 1) / 2) * 77, 824f / ((all + 1) / 2) - 4, 74);
                else Quill.Place((RectTransform)kinds[k].Box.transform, 12 + (n++ + 0.5f) * step - 45, 44, 90, 150);
                kinds[k].Box.transform.localScale = Vector3.one * (low ? 1 : step / 92);
                kinds[k].Picture.sprite = Quill.Art(TreeView.Portrait(k, Kind.Mature));
                kinds[k].Name.text = Kind.All[k].Name;
                int cost = w.SowCost(k);
                kinds[k].Sow.Set(cost == 0 ? "free" : cost.ToString(), w.CanSow(k, Book.Chosen, under));
            }
            words.text = SowingWords(n, under);
            int show = hovered >= 0 ? hovered : picked;
            if (show >= 0 && !kinds[show].Box.activeSelf) show = -1;
            account.text = show >= 0 ? Red(Kind.All[show].Name) + " (" + Kind.All[show].Latin + ")\n" + Kind.All[show].Words
                : under ? "The light that slips through the crown above falls here." : (Application.isMobilePlatform ? "Press" : "Rest upon") + " a kind to read what it does.";
            boons.text = "";
        }

        /// <summary>A kind upright, with its price below, or lying down, with its name and its price beside the picture.</summary>
        static void Fold(KindCard c, bool low)
        {
            Quill.Place(c.Picture.rectTransform, low ? 3 : 6, 4, low ? 50 : 78, low ? 66 : 76);
            Quill.Place(c.Name.rectTransform, low ? 52 : 0, low ? 6 : 80, low ? 70 : 90, 24);
            Quill.Place((RectTransform)c.Sow.transform, low ? 54 : 6, low ? 34 : 106, low ? 66 : 78, low ? 34 : 38);
        }

        /// <summary>The sugar has been counted: the number beats once.</summary>
        public void DayDone(Wood w) { Glade.DayDone(w); beat = 1; }

        public override void Frame(float dt)
        {
            var w = Wood;
            if (w == null) return;
            Glade.Frame(dt);
            beat = Mathf.Max(0, beat - dt * 3);
            counted = Mathf.Abs(w.S.sugar - counted) < 1 ? w.S.sugar : Mathf.Lerp(counted, w.S.sugar, Mathf.Min(1, dt * 9));
            sugar.text = Scribe.Number(Mathf.Round(counted));
            sugar.rectTransform.localScale = Vector3.one * (1 + 0.05f * beat);
        }
    }
}
