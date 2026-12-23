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
        static readonly string[] Wants = { "", "Short of light", "Short of water", "Short of leaves", "Short of branches", "Short of roots" };
        const float StripY = 652, StripH = 204;

        sealed class PartCard
        {
            public GameObject Box;
            public Text Have, Short;
            public PlateButton Grow;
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
        readonly Image[] days = new Image[5], pips = new Image[5];
        readonly PlateButton[] pace = new PlateButton[3];
        PlateButton treeTab, underTab, fell;
        Text soil, title, words, account, boons;
        Gauge water;
        readonly PartCard[] parts = new PartCard[4];
        readonly KindCard[] kinds = new KindCard[Kind.All.Count];
        GameObject partRow, kindRow;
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
            omen = Quill.Write(Leaf, Quill.Italic, 21, Quill.Rubric, TextAnchor.MiddleLeft, 750, 40, 160, 44);

            Quill.Write(Leaf, Quill.Italic, 18, Quill.FadedInk, TextAnchor.MiddleRight, 900, 36, 78, 50, "Marks of\nold growth");
            for (int i = 0; i < 5; i++) pips[i] = Quill.Picture(Leaf, "pip_empty", 986 + i * 27, 48, 26, 26);
            Quill.Touch(Leaf, 900, 36, 226, 52, () => Book.Turn(Book.Ribbon.Pages));

            for (int i = 0; i < 3; i++)
            {
                int p = i;
                pace[i] = Quill.Button(Leaf, 1140 + i * 50, 42, 46, 40, 20, () => { Book.Game.Pace = p; Refresh(); });
                pace[i].Label.fontSize = 19;
            }
            Quill.Picture(Leaf, "mote", 1302, 42, 40, 40);
            sugar = Quill.Write(Leaf, Quill.Roman, 42, Quill.Ink, TextAnchor.MiddleLeft, 1348, 32, 180, 46);
            net = Quill.Write(Leaf, Quill.Italic, 18, Quill.Ink, TextAnchor.MiddleLeft, 1350, 70, 190, 24);

            // ---------- the strip below ----------
            var left = Quill.Picture(Leaf, "plate", 64, StripY, 262, StripH, 8).transform;
            treeTab = Quill.Button(left, 10, 10, 242, 40, 20, () => Book.Choose(Book.Chosen, false));
            underTab = Quill.Button(left, 10, 54, 242, 40, 20, () => Book.Choose(Book.Chosen, true));
            soil = Quill.Write(left, Quill.Roman, 19, Quill.Ink, TextAnchor.MiddleLeft, 14, 98, 240, 26);
            water = new Gauge(left, new Color32(0x4F, 0x86, 0xC8, 255), 12, 126, 238, 20);
            fell = Quill.Button(left, 10, 156, 242, 38, 19, Fell);

            var mid = Quill.Picture(Leaf, "plate", 336, StripY, 846, StripH, 8).transform;
            title = Quill.Write(mid, Quill.Uncial, 25, Quill.Rubric, TextAnchor.MiddleLeft, 18, 6, 500, 36);
            words = Quill.Write(mid, Quill.Italic, 20, Quill.Ink, TextAnchor.MiddleRight, 330, 6, 498, 36);
            partRow = Quill.Box(mid, "Parts", 0, 0, 846, StripH).gameObject;
            for (int i = 0; i < 4; i++) parts[i] = BindPart(partRow.transform, i);
            kindRow = Quill.Box(mid, "Kinds", 0, 0, 846, StripH).gameObject;
            for (int i = 0; i < kinds.Length; i++) kinds[i] = BindKind(kindRow.transform, i);
            clear = Quill.Button(mid, 263, 98, 320, 58, 25, () => { if (Wood.Open(Book.Chosen)) Changed(); });

            var right = Quill.Picture(Leaf, "plate", 1192, StripY, 344, StripH, 8).transform;
            account = Quill.Write(right, Quill.Roman, 19, Quill.Ink, TextAnchor.UpperLeft, 16, 10, 316, 124);
            account.lineSpacing = 1.02f;
            boons = Quill.Write(right, Quill.Italic, 18, Quill.FadedInk, TextAnchor.LowerLeft, 16, 128, 316, 68);

            BindNotice(21);
        }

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
                else if (Book.Newest >= 0) Book.Turn(Book.Ribbon.Lessons);
            });
        }

        PartCard BindPart(Transform row, int i)
        {
            float x = 12 + i * 206;
            var plate = Quill.Picture(row, "plate", x, 44, 204, 150, 8);
            var c = new PartCard { Box = plate.gameObject };
            var t = plate.transform;
            Quill.Picture(t, PartArt[i], 10, 10, 50, 50);
            Quill.Write(t, Quill.Uncial, 23, Quill.Ink, TextAnchor.MiddleLeft, 68, 6, 132, 30, PartNames[i]);
            c.Have = Quill.Write(t, Quill.Roman, 18, Quill.Ink, TextAnchor.UpperLeft, 68, 36, 134, 44);
            c.Short = Quill.Write(t, Quill.Italic, 18, Quill.Rubric, TextAnchor.MiddleCenter, 6, 74, 192, 24);
            c.Grow = Quill.Button(t, 10, 102, 184, 40, 20, () => Grow(i));
            return c;
        }

        void Grow(int part)
        {
            if (!Wood.Grow(Book.Chosen, Book.ChosenUnder, (Part)part)) return;
            Glade.Grew(Book.Chosen, Book.ChosenUnder);
            Changed();
        }

        void Sow(int kind)
        {
            if (!Wood.Sow(kind, Book.Chosen, Book.ChosenUnder)) return;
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
            Quill.Touch(plate.transform, 0, 0, 90, 150, () =>
            {
                // A finger cannot rest upon a kind to read of it, so its first touch only tells.
                if (Input.touchCount > 0 && picked != k) { picked = k; Refresh(); }
                else Sow(k);
            });
            c.Sow = Quill.Button(plate.transform, 6, 106, 78, 38, 20, () => Sow(k));
            var look = plate.gameObject.AddComponent<Hover>();
            look.Over = over => { hovered = over ? k : hovered == k ? -1 : hovered; Refresh(); };
            return c;
        }

        int hovered = -1, picked = -1;

        void Changed()
        {
            sureToFell = -1;
            Book.Game.Save();
            Refresh();
        }

        void Fell()
        {
            if (sureToFell != Book.Chosen) { sureToFell = Book.Chosen; Refresh(); return; }
            bool under = Book.ChosenUnder;
            if (!Wood.S.over && Wood.S.offer == 0) Glade.Felling(Book.Chosen, under);
            if (Wood.Fell(Book.Chosen, under) && under) Book.Choose(Book.Chosen, false);
            Changed();
        }

        public void Chose()
        {
            sureToFell = hovered = picked = -1;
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
            int newest = Book.Newest;
            string tell = News(w) ?? (newest >= 0 ? "A new lesson: " + Red(Lesson.All[newest].Title) + ". Press here to read it." : Guide(w));
            notice.SetActive(tell != null && w.S.offer == 0);
            if (tell != null)
            {
                noticeWords.text = tell;
                if (Sheet.Tall) { NoticeTall(); return; }
                float tall = noticeWords.preferredHeight > 40 ? 78 : 52; // room for a second line
                Quill.Place((RectTransform)notice.transform, 415, 128, 770, tall);
                Quill.Place(noticeWords.rectTransform, 16, 0, 738, tall - 1);
            }
        }

        string news;
        int newsUntil;

        /// <summary>Tells what has just happened in the wood, for a few days or until it is pressed.</summary>
        public void Tell(string words) { news = words; newsUntil = Wood.S.day + 6; }
        string News(Wood w) => news != null && w.S.day < newsUntil && newsUntil - w.S.day <= 6 ? news : null;

        /// <summary>A few words for the first steps of the first wood.</summary>
        string Guide(Wood w)
        {
            if (Codex.S.woods > 0 || w.S.day > 60) return null;
            var first = w.S.places[3].tree;
            if (!first.Here) return "One pine seed is thine. Press “Sow here”, then " + (Sheet.Tall ? "“Sow pine”." : "choose the pine.");
            if (first.Growths == 0 && w.CanGrow(3, false, Part.Leaves)) return "Each day it makes sugar. Spend it below, on leaves, branches or roots.";
            if (first.Growths > 0 && first.Growths < 3) return "A tree is only as strong as what it lacks. The little sign beneath it shows which.";
            if (w.OpenPlaces == 1 && w.S.sugar >= w.OpenCost) return "There is sugar enough to clear a place beside it. One tree is not yet a wood.";
            return null;
        }

        void Heading(Wood w)
        {
            year.text = "The " + Ordinals[Mathf.Min(w.Year, 9)] + " Year";
            initial.text = Ordinals[Mathf.Min(w.Year, 9)].Substring(0, 1);
            int left = w.S.years - w.Year;
            season.text = w.Season + (left > 1 ? ".  " + Scribe.Count(left, "year") + " to the storm" : ".  The storm is near");
            for (int i = 0; i < days.Length; i++) days[i].sprite = Quill.Art(SkyArt[(int)w.SkyOn(w.S.day + i)]);
            string says = OmenWords[(int)w.Omen];
            omen.text = says == "" ? "" : Cap(says);
            int met = w.MarksMet;
            for (int i = 0; i < 5; i++) pips[i].sprite = Quill.Art(i < met ? "pip_full" : "pip_empty");
            string[] signs = { "II", "I", "III" };
            pace[0].Choose("❙❙", Book.Game.Pace == 0);
            pace[1].Choose("1", Book.Game.Pace == 1);
            pace[2].Choose("2", Book.Game.Pace == 2);
            pace[0].Label.text = signs[0];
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
            underTab.gameObject.SetActive(place.tree.Here);
            soil.text = "Rich soil " + place.rich + " of " + Wood.Richest + ",  water " + place.water;
            water.Show(place.water / (double)w.HoldOf(place));
            fell.gameObject.SetActive(p.Here && p.age >= Kind.Young);
            fell.Set(sureToFell == at ? "Truly? Press again" : under ? "Cut it down" : "Fell this tree", true);

            if (Sheet.Tall) StripTall(p, place.open);
            partRow.SetActive(p.Here && !(Sheet.Tall && reading));
            kindRow.SetActive(!p.Here && place.open);
            clear.gameObject.SetActive(!place.open);
            if (!place.open)
            {
                title.text = "Wild Ground";
                bool edge = w.AtEdge(at);
                words.text = edge ? Sheet.Tall ? "Clear it, and another tree can grow here. Tall trees beside it already use some of its light." : "Clear it, and another tree can grow here." : "The wood spreads from its edge. Clear the place beside it first.";
                clear.gameObject.SetActive(edge);
                clear.Set("Clear for " + w.OpenCost + " sugar", w.CanOpen(at));
                account.text = "Each place has its own light, soil and water. Tall trees beside it already use some of its light.";
                boons.text = "";
                return;
            }
            if (!p.Here) { Sowing(w, under); return; }

            var d = under ? w.UnderDeeds[at] : w.TreeDeeds[at];
            bool waits = w.Waits(at, under), full = p.Growths >= Wood.MostGrowths;
            title.text = p.Kind.Name + ", " + Kind.Ages[p.age].ToLowerInvariant();
            int next = p.age < Kind.Ancient ? Wood.AgeAt[p.age + 1] - p.Growths : under ? 0 : Mathf.Max(0, Wood.LateGift - p.Growths);
            words.text = waits ? "It waits. When the tree above falls, it will take its place." : full ? "It has grown as great as it can."
                : p.age < Kind.Ancient ? Scribe.Count(next, "growth") + " more to be " + Kind.Ages[p.age + 1].ToLowerInvariant()
                : next > 0 ? Scribe.Count(next, "growth") + " more to another gift" : "Ancient, and still growing";
            int[] have = { w.LeavesOf(p), w.BranchesOf(p), w.RootsOf(p), w.StoreOf(p) };
            string[] does = { "catch {0} rays", "reach {0} rays", "draw {0} water", "stores {0} water" };
            for (int i = 0; i < 4; i++)
            {
                var part = (Part)i;
                parts[i].Have.text = string.Format(does[i], have[i]);
                bool lacks = d.Short == Short.Leaves && i == 0 || d.Short == Short.Branches && i == 1 || d.Short == Short.Roots && i == 2 || d.Short == Short.Water && i == 3;
                parts[i].Short.text = lacks ? (d.Short == Short.Water ? "dry soil: store more" : "what it lacks most") : "";
                parts[i].Grow.Set(waits || full ? "no room" : "+" + w.GainOf(p, part) + (Sheet.Tall ? "\nfor " : "  for ") + w.GrowCost(p, part), w.CanGrow(at, under, part));
            }
            Account(w, p, d, at);
        }

        void Account(Wood w, Plant p, Deed d, int at)
        {
            if (!w.InLeaf(p)) account.text = "Its branches are bare, and it sleeps.\nIt burns nothing until the leaves open.";
            else if (d.Leaves == 0) account.text = "Its first day.\n" + p.Kind.Words;
            else
            {
                int works = Mathf.Min(d.Caught, d.Made), more = d.Made - works;
                account.text = "Yesterday " + d.Light + " rays came. It caught " + Red(d.Caught.ToString()) + (Sheet.Tall ? " " : "\n") + "and drank " + d.Drank + " water.\n"
                    + "Made " + Red(d.Made.ToString()) + " sugar" + (more > 0 ? ", " + more + " of it by good soil" + (Sheet.Tall ? " " : "\n") + "and good company" : "") + ".  Burnt " + d.Burnt + ".\n"
                    + (d.Short == Short.Light ? Red("It uses all the light it gets.") : d.Short == Short.Nothing ? "" : Red(Wants[(int)d.Short] + "."));
            }
            var s = new StringBuilder();
            foreach (int b in p.boons) s.Append(s.Length > 0 ? ", " : "").Append(Boon.All[b].Name);
            boons.text = s.Length > 0 ? s.ToString() : p.Kind.Words;
        }

        void Sowing(Wood w, bool under)
        {
            title.text = under ? "Sow Beneath" : "Sow Here";
            if (Sheet.Tall) { SowingTall(w, under); return; }
            int n = 0;
            for (int k = 0; k < kinds.Length; k++)
            {
                bool fits = Codex.S.kinds[k] && (under || !Kind.All[k].UnderOnly);
                kinds[k].Box.SetActive(fits);
                if (!fits) continue;
                Quill.Place((RectTransform)kinds[k].Box.transform, 14 + n++ * 92, 44, 90, 150);
                kinds[k].Picture.sprite = Quill.Art(TreeView.Portrait(k, Kind.Mature));
                kinds[k].Name.text = Kind.All[k].Name;
                int cost = w.SowCost(k);
                kinds[k].Sow.Set(cost == 0 ? "free" : cost.ToString(), w.CanSow(k, Book.Chosen, under));
            }
            words.text = n == 1 ? "More kinds will come with the wind." : under ? "In shade, choose what can live on little light." : "A different kind next door makes both grow better.";
            int show = hovered >= 0 ? hovered : picked;
            if (show >= 0 && !kinds[show].Box.activeSelf) show = -1;
            account.text = show >= 0 ? Red(Kind.All[show].Name) + " (" + Kind.All[show].Latin + ")\n" + Kind.All[show].Words
                : under ? "The light that slips through the crown above falls here." : (Application.isMobilePlatform ? "Press" : "Rest upon") + " a kind to read what it does.";
            boons.text = "";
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
