using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The open book: the wood, the pages that last, the lessons, and what is laid over them.</summary>
    public sealed class Book : MonoBehaviour
    {
        public enum Ribbon { Wood, Pages, Lessons }

        static readonly Color[] RibbonColours = { new Color32(0x3A, 0x7A, 0x48, 255), new Color32(0x2F, 0x4E, 0x9E, 255), new Color32(0x8A, 0x34, 0x58, 255) };

        public ForestGame Game { get; private set; }
        public Codex Codex => Game.Codex;
        public RectTransform Spread { get; private set; }

        /// <summary>The place whose tree, or what grows beneath it, is shown in the strip.</summary>
        public int Chosen { get; private set; } = 3;
        public bool ChosenUnder { get; private set; }

        /// <summary>Which of the three shelves of the lasting pages is shown on an upright page.</summary>
        public int Shelf;

        Ribbon turned;
        Page page;
        GladePage gladePage;
        PagesPage pagesPage;
        LessonsPage lessonsPage;
        Cards cards;
        GameObject overlay;
        RectTransform overlayLeaf, overlayFrame;
        Image overlayArt;
        Text overlayTitle, overlayText;
        PlateButton overlayButton;
        Action overlayThen;
        (string heading, string words, string button, string art) overlaySaid;
        readonly RectTransform[] ribbons = new RectTransform[3];
        readonly Image[] ribbonImages = new Image[3];
        readonly PlateButton[] tabs = new PlateButton[3];
        GameObject lessonNews, canvas;
        float refreshIn, misfit;

        /// <summary>On an upright page the ribbons lie along the foot, from here down.</summary>
        public static float TabsY => Sheet.H - 86;

        /// <summary>Whether something lies over the picture that must be answered first.</summary>
        public bool Waiting => overlay.activeSelf || cards.Shown;

        // ---------- binding the book ----------

        public void Open(ForestGame owner)
        {
            Game = owner;
            var cam = GetComponent<Camera>();
            if (cam) cam.backgroundColor = new Color32(0x23, 0x16, 0x0F, 255);

            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Sheet.Fit();
            Lay();
            Restart();
        }

        /// <summary>Lays out every page for the window as it is now.</summary>
        void Lay()
        {
            if (canvas)
            {
                canvas.SetActive(false);
                Destroy(canvas);
            }
            EventSystem.current.pixelDragThreshold = Sheet.Slip;
            canvas = new GameObject("Book", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Sheet.W, Sheet.H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Spread = Quill.Box(canvas.transform, "Spread", 0, 0, Sheet.W, Sheet.H);
            Spread.anchorMin = Spread.anchorMax = new Vector2(0.5f, 0.5f);
            Spread.anchoredPosition = Vector2.zero;

            gladePage = new GladePage(this);
            pagesPage = new PagesPage(this);
            lessonsPage = new LessonsPage(this);
            foreach (var p in new Page[] { gladePage, pagesPage, lessonsPage }) p.Show(false);
            BindRibbons();
            cards = new Cards(this);
            BindOverlay();
        }

        /// <summary>The window has changed its shape, as when a phone is turned: the same page is laid out anew.</summary>
        void LayAgain()
        {
            bool said = overlay.activeSelf;
            var then = overlayThen;
            int lesson = lessonsPage.Reading;
            Sheet.Fit();
            Lay();
            page = null;
            Turn(turned);
            if (turned == Ribbon.Lessons && lesson >= 0) lessonsPage.Read(lesson);
            if (said) Say(overlaySaid.heading, overlaySaid.words, overlaySaid.button, then, overlaySaid.art);
        }

        /// <summary>Opens the book where it was left, or at its very beginning.</summary>
        public void Restart()
        {
            Chosen = 3;
            ChosenUnder = false;
            if (Codex.Wood != null) { Turn(Ribbon.Wood); return; }
            Turn(Ribbon.Pages);
            if (Codex.S.woods > 0) return;
            Say("Here Beginneth the Book of the Forest",
                "Thou hast one pine seed, one clear place in the wild, and eight years until the great storm.\n\nGrow a wood of many kinds that share the light, the water and the soil. "
                + "What the storm fells turns to black earth, and from it the next wood grows greater.", "Sow the first seed", BeginWood, "sowing");
        }

        void BindRibbons()
        {
            if (Sheet.Tall)
            {
                string[] names = { "The Wood", "The Book", "Lessons" };
                for (int i = 0; i < 3; i++)
                {
                    var target = (Ribbon)i;
                    tabs[i] = Quill.Button(Spread, 16 + i * 231, TabsY, 226, 74, 27, () => Turn(target));
                    tabs[i].Label.text = names[i];
                }
                lessonNews = Quill.Picture(tabs[2].transform, "mote", 184, 4, 34, 34).gameObject;
                return;
            }
            string[] letters = { "W", "B", "L" };
            for (int i = 0; i < 3; i++)
            {
                var target = (Ribbon)i;
                var img = Quill.Picture(Spread, "ribbon", 1528, 110 + i * 68, 72, 52, 0, true);
                ribbons[i] = img.rectTransform;
                ribbonImages[i] = img;
                img.gameObject.AddComponent<Button>().onClick.AddListener(() => Turn(target));
                Quill.Write(img.transform, Quill.Uncial, 28, Quill.Gold, TextAnchor.MiddleCenter, 0, -1, 56, 52, letters[i]);
            }
            lessonNews = Quill.Picture(ribbons[2], "mote", 38, -8, 26, 26).gameObject;
        }

        void BindOverlay()
        {
            var shade = Quill.Fill(Spread, new Color(0.08f, 0.04f, 0.02f, 0.74f), -2000, -2000, 5600, 4900 + Sheet.H - 900, true);
            overlay = shade.gameObject;
            overlayFrame = Quill.Picture(shade.transform, "card", 0, 0, 100, 100, 14).rectTransform;
            overlayArt = Quill.Fill(overlayFrame, Color.white, 10, 10, 80, 80);
            var leaf = Quill.Picture(shade.transform, "leaf_page", 0, 0, 760, 500, 22);
            overlayLeaf = leaf.rectTransform;
            overlayTitle = Quill.Write(leaf.transform, Quill.Uncial, 36, Quill.Rubric, TextAnchor.MiddleCenter, 40, 34, 680, 100);
            overlayText = Quill.Write(leaf.transform, Quill.Roman, 26, Quill.Ink, TextAnchor.MiddleCenter, 60, 130, 640, 260);
            overlayText.lineSpacing = 1;
            overlayButton = Quill.Button(leaf.transform, 230, 404, 300, 60, 26, () =>
            {
                overlay.SetActive(false);
                var then = overlayThen;
                overlayThen = null;
                then?.Invoke();
            });
            overlay.SetActive(false);
        }

        /// <summary>Lays a leaf with a picture over the book. A tall picture stands beside the words, and a wide one above them.</summary>
        void Say(string heading, string words, string button, Action then, string art)
        {
            const float O = 2000;
            bool has = Quill.Has(art);
            var sprite = has ? Quill.Art(art) : null;
            overlaySaid = (heading, words, button, art);
            overlayTitle.text = heading;
            overlayText.text = words;
            overlayButton.Label.text = button;
            overlayThen = then;
            overlay.SetActive(true);
            overlayFrame.gameObject.SetActive(has);
            if (has) overlayArt.sprite = sprite;
            if (Sheet.Tall) { SayTall(O, sprite); return; }
            bool wide = has && sprite.rect.width > sprite.rect.height;
            float artW = wide ? 640 : 446, artH = has ? artW * sprite.rect.height / sprite.rect.width : 0;
            float leafH = wide ? 400 : 500;
            Quill.Place(overlayLeaf, O + (has && !wide ? 654 : 420), O + (wide ? 62 + artH + 16 : 200), 760, leafH);
            if (has)
            {
                Quill.Place(overlayFrame, O + (wide ? 800 - artW / 2 - 10 : 176), O + (wide ? 46 : 200 + 250 - artH / 2 - 10), artW + 20, artH + 20);
                Quill.Place(overlayArt.rectTransform, 10, 10, artW, artH);
            }
            Quill.Place(overlayTitle.rectTransform, 40, wide ? 22 : 34, 680, wide ? 54 : 100);
            Quill.Place(overlayText.rectTransform, 60, wide ? 78 : 130, 640, wide ? 230 : 260);
            Quill.Place((RectTransform)overlayButton.transform, 230, wide ? 316 : 404, 300, 60);
        }

        /// <summary>On an upright page the picture is always above, and the leaf is as tall as its words.</summary>
        void SayTall(float o, Sprite art)
        {
            const float LeafW = 688;
            Quill.Place(overlayTitle.rectTransform, 44, 0, LeafW - 88, 10);
            Quill.Place(overlayText.rectTransform, 44, 0, LeafW - 88, 10);
            float title = overlayTitle.preferredHeight, text = overlayText.preferredHeight, leafH = 44 + title + 24 + text + 30 + 80 + 40;
            float artW = 0, artH = 0;
            if (art)
            {
                float fit = Mathf.Min(640 / art.rect.width, Mathf.Min(560, Sheet.H - leafH - 60) / art.rect.height);
                artW = art.rect.width * fit;
                artH = art.rect.height * fit;
            }
            float y = o + (Sheet.H - leafH - (art ? artH + 32 : 0)) / 2;
            if (art)
            {
                Quill.Place(overlayFrame, o + (Sheet.W - artW) / 2 - 10, y, artW + 20, artH + 20);
                Quill.Place(overlayArt.rectTransform, 10, 10, artW, artH);
                y += artH + 32;
            }
            Quill.Place(overlayLeaf, o + (Sheet.W - LeafW) / 2, y, LeafW, leafH);
            Quill.Place(overlayTitle.rectTransform, 44, 44, LeafW - 88, title);
            Quill.Place(overlayText.rectTransform, 44, 68 + title, LeafW - 88, text);
            Quill.Place((RectTransform)overlayButton.transform, (LeafW - 400) / 2, 98 + title + text, 400, 80);
        }

        // ---------- turning pages ----------

        public void Turn(Ribbon to)
        {
            if (to == Ribbon.Wood && Codex.Wood == null) to = Ribbon.Pages;
            turned = to;
            page?.Show(false);
            page = to == Ribbon.Pages ? pagesPage : to == Ribbon.Lessons ? (Page)lessonsPage : gladePage;
            Game.Reading = to != Ribbon.Wood; // no one should lose a day to reading
            page.Show(true);
            if (to == Ribbon.Lessons) lessonsPage.Shut();
            if (to == Ribbon.Lessons && Newest >= 0) lessonsPage.Read(Newest);
            page.Opened();
            Refresh();
        }

        public void Choose(int place, bool under)
        {
            var w = Codex.Wood;
            if (w == null) return;
            Chosen = place;
            ChosenUnder = under && w.S.places[place].tree.Here;
            gladePage.Chose();
            Refresh();
        }

        /// <summary>The button that stands in an empty place: it clears wild ground, or turns the strip to sowing.</summary>
        public void PressPlace(int place)
        {
            var w = Codex.Wood;
            if (w == null) return;
            if (!w.S.places[place].open && w.Open(place)) Game.Save();
            Choose(place, false);
        }

        /// <summary>A card has been chosen.</summary>
        public void Took(bool boon, int place, bool under)
        {
            if (boon) gladePage.Glade.Grew(place, under);
            Refresh();
        }

        void Refresh()
        {
            refreshIn = 0.1f;
            page.Refresh();
            cards.Look();
            lessonNews.SetActive(Newest >= 0);
            for (int i = 0; i < 3; i++)
            {
                bool chosen = i == (int)turned;
                if (Sheet.Tall)
                {
                    tabs[i].gameObject.SetActive(i != 0 || Codex.Wood != null);
                    tabs[i].Choose(tabs[i].Label.text, chosen);
                    continue;
                }
                ribbons[i].gameObject.SetActive(i != 0 || Codex.Wood != null);
                ribbonImages[i].color = chosen ? RibbonColours[i] : Color.Lerp(RibbonColours[i], new Color(0.35f, 0.27f, 0.2f), 0.45f);
                ribbons[i].anchoredPosition = new Vector2((chosen ? 1522 : 1530) + 36, ribbons[i].anchoredPosition.y);
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            misfit = Sheet.Misfits ? misfit + dt : 0;
            if (misfit > 0.25f) { misfit = 0; LayAgain(); } // once the window has come to rest
            if ((refreshIn -= dt) <= 0) Refresh();
            page.Frame(dt);
            cards.Frame(dt);
        }

        // ---------- lessons ----------

        /// <summary>The first lesson that is open but not yet read, or -1.</summary>
        public int Newest
        {
            get
            {
                for (int i = 0; i < Lesson.All.Count; i++) if (Codex.S.lessons[i] && !Codex.S.read[i]) return i;
                return -1;
            }
        }

        // ---------- the days, and the storm ----------

        public void BeginWood()
        {
            Codex.Begin(ForestGame.FreshSeed);
            Codex.Wood.S.sugar += Game.Gift;
            if (Game.Pace == 0) Game.Pace = 1;
            Chosen = 3;
            ChosenUnder = false;
            Game.Save();
            Turn(Ribbon.Wood);
        }

        public void DayDone()
        {
            var w = Codex.Wood;
            gladePage.DayDone(w);
            int came = Codex.Arrive();
            if (came >= 0) gladePage.Tell(Kind.All[came].Arrival);
            if (w.Limb >= 0) gladePage.Tell("A gale has broken a great limb from the " + w.S.places[w.Limb].tree.Kind.Name.ToLowerInvariant() + ". Left to lie, it feeds the soil.");
            if (w.Year >= 5 && w.DayOfYear == 1 && w.S.places.FindAll(p => p.logs > 0).Count == 1 && w.S.places.Exists(p => p.tree.Here && p.logs == 0))
                gladePage.Tell("An old wood has fallen trees in it. Fell one, and it feeds whatever grows there next.");
            Codex.Meet();
            Refresh();
            if (w.OldGrowth && !Codex.S.finished) TheEnd();
        }

        /// <summary>The wood falls, and is counted.</summary>
        public void StormComes()
        {
            var w = Codex.Wood;
            if (w == null) return;
            int years = w.Year, ancient = 0, trees = w.Count, made = w.S.made, best = Codex.S.bestEarth, marks = w.MarksMet;
            foreach (var p in w.S.places) ancient += (p.tree.Here && p.tree.age == Kind.Ancient ? 1 : 0) + (p.under.Here && p.under.age == Kind.Ancient ? 1 : 0);
            int earth = Codex.Fall();
            Game.Save();
            Turn(Ribbon.Pages);
            string words = $"In {Scribe.Count(years, "year")} thy wood made {Scribe.Number(made)} sugar. {Scribe.Count(trees, "tree")} stood in it, {ancient} of them ancient, and it had {marks} of the 5 marks of old growth.\n"
                + $"It leaves <size=34><color=#9C2620>{earth} black earth</color></size>.\n" + (Codex.S.woods > 1 && earth > best ? "No wood before it has left so much." : "Write with it, and the next wood will grow greater.");
            Say("The Great Storm", words, "Open the book", null, "storm");
        }

        void TheEnd()
        {
            Codex.S.finished = true;
            Game.Save();
            Say("Explicit Liber Silvae", $"Here endeth the Book of the Forest.\n\nFrom one pine seed thou hast raised an old growth forest, in {Scribe.Count(Codex.S.woods + 1, "wood")} "
                + $"and {Scribe.Duration(Codex.S.played)}.\n\nThe forest may grow on as long as thou wilt.", "Amen", null, "ending");
        }
    }
}
