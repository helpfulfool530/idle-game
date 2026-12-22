using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The open book: a miniature on the left, one of four pages on the right, and ribbons to turn them.</summary>
    public sealed class Book : MonoBehaviour
    {
        public enum Ribbon { Tree, Forest, Lessons }

        /// <summary>The right-hand column of writing, in page units.</summary>
        public const float ColX = 850, ColW = 634;

        static readonly Color[] RibbonColours = { new Color32(0x3A, 0x7A, 0x48, 255), new Color32(0x2F, 0x4E, 0x9E, 255), new Color32(0x8A, 0x34, 0x58, 255) };

        public ForestGame Game { get; private set; }
        public Grove Grove => Game.Grove;
        public RectTransform Spread { get; private set; }

        Ribbon turned;
        Page page;
        TreePage treePage;
        WinterPage winterPage;
        ForestPage forestPage;
        LessonsPage lessonsPage;
        Miniature miniature;
        Text initial, title, subtitle, count, countNote, margin;
        GameObject overlay;
        RectTransform overlayLeaf, overlayFrame;
        Image overlayArt;
        Text overlayTitle, overlayText;
        PlateButton overlayButton;
        Action overlayThen;
        readonly RectTransform[] ribbons = new RectTransform[3];
        readonly Image[] ribbonImages = new Image[3];
        GameObject lessonNews;
        float refreshIn, marginGlow;

        // ---------- binding the book ----------

        public void Open(ForestGame owner)
        {
            Game = owner;
            var cam = GetComponent<Camera>();
            if (cam) cam.backgroundColor = new Color32(0x23, 0x16, 0x0F, 255);

            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvas = new GameObject("Book", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Spread = Quill.Box(canvas.transform, "Spread", 0, 0, 1600, 900);
            Spread.anchorMin = Spread.anchorMax = new Vector2(0.5f, 0.5f);
            Spread.anchoredPosition = Vector2.zero;
            Quill.Picture(Spread, "book", 0, 0, 1600, 900);

            miniature = new Miniature(this);
            BindHeading();
            treePage = new TreePage(this);
            winterPage = new WinterPage(this);
            forestPage = new ForestPage(this);
            lessonsPage = new LessonsPage(this);
            BindRibbons();
            BindOverlay();
            foreach (var p in new Page[] { treePage, winterPage, forestPage, lessonsPage }) p.Show(false);
            Turn(Ribbon.Tree);
        }

        void BindHeading()
        {
            var box = Quill.Picture(Spread, "initial_blue", ColX, 46, 84, 84);
            initial = Quill.Write(box.transform, Quill.Uncial, 58, Quill.Gold, TextAnchor.MiddleCenter, 0, -2, 84, 84);
            title = Quill.Write(Spread, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, ColX + 98, 44, 330, 50);
            subtitle = Quill.Write(Spread, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleLeft, ColX + 100, 92, 380, 32);
            count = Quill.Write(Spread, Quill.Roman, 40, Quill.Ink, TextAnchor.MiddleRight, ColX + 330, 44, ColW - 346, 50);
            countNote = Quill.Write(Spread, Quill.Italic, 22, Quill.Ink, TextAnchor.MiddleRight, ColX + 330, 92, ColW - 346, 32);

            // The margin under the picture tells of new lessons, and turns to them.
            var touch = Quill.Fill(Spread, Color.clear, Miniature.X, 776, Miniature.W, 44, true);
            touch.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (Newest >= 0) Turn(Ribbon.Lessons); });
            var leafTouch = Quill.Fill(Spread, Color.clear, Miniature.X, Miniature.Y, Miniature.W, Miniature.H, true);
            leafTouch.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (turned == Ribbon.Lessons) { lessonsPage.TurnPicture(); Refresh(); } });
            margin = Quill.Write(touch.transform, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleCenter, 0, 2, Miniature.W, 40);
        }

        public string LessonArt => lessonsPage.Art;

        void BindRibbons()
        {
            string[] letters = { "T", "F", "L" };
            for (int i = 0; i < 3; i++)
            {
                var target = (Ribbon)i;
                var img = Quill.Picture(Spread, "ribbon", 1498, 60 + i * 68, 80, 56, 0, true);
                ribbons[i] = img.rectTransform;
                ribbonImages[i] = img;
                img.gameObject.AddComponent<Button>().onClick.AddListener(() => Turn(target));
                Quill.Write(img.transform, Quill.Uncial, 32, Quill.Gold, TextAnchor.MiddleCenter, 2, -1, 60, 56, letters[i]);
            }
            lessonNews = Quill.Picture(ribbons[2], "mote", 44, -8, 26, 26).gameObject;
        }

        void BindOverlay()
        {
            var shade = Quill.Fill(Spread, new Color(0.08f, 0.04f, 0.02f, 0.72f), -2000, -2000, 5600, 4900, true);
            overlay = shade.gameObject;
            var leaf = Quill.Picture(shade.transform, "leaf_page", 2000 + 420, 2000 + 200, 760, 500, 22);
            overlayLeaf = leaf.rectTransform;
            overlayFrame = Quill.Fill(shade.transform, Quill.Gold, 2000 + 176, 2000 + 200, 458, 500).rectTransform;
            overlayArt = Quill.Fill(overlayFrame, Color.white, 6, 6, 446, 488);
            Quill.Picture(leaf.transform, "margin_knight", 26, 26, 96, 96);
            overlayTitle = Quill.Write(leaf.transform, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleCenter, 50, 42, 660, 60);
            overlayText = Quill.Write(leaf.transform, Quill.Roman, 27, Quill.Ink, TextAnchor.MiddleCenter, 64, 108, 632, 264);
            overlayText.lineSpacing = 1;
            overlayButton = Quill.Button(leaf.transform, 240, 388, 280, 62, 27, () =>
            {
                overlay.SetActive(false);
                var then = overlayThen;
                overlayThen = null;
                then?.Invoke();
            });
            overlay.SetActive(false);
        }

        // ---------- turning pages ----------

        public void Turn(Ribbon to)
        {
            turned = to;
            page?.Show(false);
            page = to == Ribbon.Forest ? forestPage : to == Ribbon.Lessons ? lessonsPage : Grove.Growing ? (Page)treePage : winterPage;
            Game.Reading = to == Ribbon.Lessons; // no one should lose a tree to reading
            page.Show(true);
            if (to == Ribbon.Lessons && Newest >= 0) lessonsPage.Read(Newest);
            page.Opened();
            miniature.Turned(to);
            for (int i = 0; i < 3; i++)
            {
                bool chosen = i == (int)to;
                ribbonImages[i].color = chosen ? RibbonColours[i] : Color.Lerp(RibbonColours[i], new Color(0.35f, 0.27f, 0.2f), 0.45f);
                ribbons[i].anchoredPosition = new Vector2((chosen ? 1490 : 1502) + 40, ribbons[i].anchoredPosition.y);
            }
            Refresh();
        }

        public void Head(string name, string under, string big, string small)
        {
            title.text = name;
            initial.text = name.StartsWith("The ") ? name.Substring(4, 1) : name.Substring(0, 1);
            subtitle.text = under;
            count.text = big;
            countNote.text = small;
        }

        void Refresh()
        {
            refreshIn = 0.1f;
            page.Refresh();
            miniature.Refresh();
            int newest = Newest;
            lessonNews.SetActive(newest >= 0);
            margin.color = newest >= 0 && turned != Ribbon.Lessons ? Quill.Rubric : Quill.Ink;
            margin.text = newest >= 0 && turned != Ribbon.Lessons ? "A new lesson: " + Lesson.All[newest].Title + ". Press here to read it."
                : turned == Ribbon.Lessons ? lessonsPage.Caption
                : turned == Ribbon.Forest ? "Many kinds together thrive as one kind alone doth not."
                : Grove.Growing ? "Water riseth in blue, and sugar cometh down in gold."
                : Species.All[winterPage.Chosen].Lore;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if ((refreshIn -= dt) <= 0) Refresh();
            miniature.Frame(dt);
            marginGlow = Mathf.Max(0, marginGlow - dt * 0.5f);
            margin.rectTransform.localScale = Vector3.one * (1 + 0.05f * Mathf.Abs(Mathf.Sin(marginGlow * 9)));
        }

        // ---------- lessons ----------

        /// <summary>Looks for anything the tree has just met for the first time.</summary>
        public void Notice()
        {
            if (Grove.Meet() >= 0) marginGlow = 1;
        }

        public bool Unread(int lesson) => Grove.S.lessons[lesson] && !Grove.S.read[lesson];
        public void HaveRead(int lesson) => Grove.S.read[lesson] = true;

        /// <summary>The first lesson that is open but not yet read, or -1.</summary>
        int Newest
        {
            get
            {
                for (int i = 0; i < Lesson.All.Count; i++) if (Unread(i)) return i;
                return -1;
            }
        }

        // ---------- the turn of the year ----------

        /// <summary>The year is over: the tree joins the forest, and its seeds are counted.</summary>
        public void WinterComes()
        {
            var y = Grove.Year;
            var kind = Species.All[y.S.species];
            int best = Grove.S.kinds[y.S.species].bestStage, stage = y.Stage;
            double shelter = Grove.Shelter;
            int seeds = Grove.Harvest();
            Game.Save();

            string words = $"The {kind.Name} grew to {(stage == TreeYear.Ancient ? "an Ancient" : "a " + TreeYear.StageNames[stage])}.\n"
                           + $"It made {Scribe.Number(y.S.sugarMade)} sugar, and let fall\n"
                           + $"<size=46><color=#9C2620>{Scribe.Count(seeds, "seed")}</color></size>\n";
            if (stage > best)
                words += $"It is the greatest {kind.Name} yet.\nThe forest standeth at {Math.Floor(Grove.OldGrowth * 100 + 1e-9)}% old growth, and its shelter\nhelpeth new trees grow {Math.Round((Grove.Shelter - 1) * 100)}% faster.";
            else if (y.S.seedSugar <= 0) words += "None of its sugar went to seeds.\nNext year, turn some to seeds before autumn.";
            else words += "Spend them on gifts that make\nevery tree after it stronger.";
            if (!y.S.closed && y.S.seedSugar > 0 && Grove.S.years <= 3)
                words += y.Broadleaf ? "\n<i>In autumn, call the leaves home before frost or wind can take them.</i>"
                    : "\n<i>In autumn, " + kind.CloseWord.ToLowerInvariant() + " on a dry or windy day for more seeds.</i>";
            bool done = Grove.OldGrowth >= 1 && !Grove.S.finished;
            Say("Winter", words, done ? "Read on" : "Spend the seeds", () =>
            {
                Turn(Ribbon.Tree);
                if (done) TheEnd();
            });
        }

        void TheEnd()
        {
            Grove.S.finished = true;
            Game.Save();
            Say("Explicit Liber Silvae", "Here endeth the Book of the Forest.\n\nFrom one pine seed thou hast raised\nan old growth forest of five kinds,\nin "
                                         + $"{Scribe.Count(Grove.S.years, "year")} of the wood\nand {Scribe.Duration(Grove.S.played)} of thine own.\n\nThou mayest sow again as long as thou wilt.", "Amen", null, "ending");
        }

        void Say(string heading, string words, string button, Action then, string art = null)
        {
            // With a picture, the two stand side by side.
            Quill.Place(overlayLeaf, 2000 + (art == null ? 420 : 654), 2000 + 200, 760, 500);
            overlayFrame.gameObject.SetActive(art != null);
            if (art != null) overlayArt.sprite = Quill.Art(art);
            overlayTitle.text = heading;
            overlayText.text = words;
            overlayButton.Label.text = button;
            overlayThen = then;
            overlay.SetActive(true);
        }
    }
}
