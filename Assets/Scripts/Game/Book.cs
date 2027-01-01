using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The open book: the wood, the pages that last, the discoveries, the trial garden, and what is laid over them.</summary>
    public sealed class Book : MonoBehaviour
    {
        /// <summary>The pages that can be turned to. The trial garden has no ribbon of its own: a riddle leads there.</summary>
        public enum Ribbon { Wood, Pages, Discoveries, Garden }

        static readonly Color[] RibbonColours = { new Color32(0x3A, 0x7A, 0x48, 255), new Color32(0x2F, 0x4E, 0x9E, 255), new Color32(0x8A, 0x34, 0x58, 255) };

        public ForestGame Game { get; private set; }
        public Codex Codex => Game.Codex;
        public RectTransform Spread { get; private set; }

        /// <summary>The place whose tree, or what grows beneath it, is shown in the strip.</summary>
        public int Chosen { get; private set; } = 3;
        public bool ChosenUnder { get; private set; }

        public Lute Lute { get; private set; }

        /// <summary>Which of the two shelves of the lasting pages is shown on an upright page.</summary>
        public int Shelf;

        /// <summary>What is being tried in the garden, or null, and which remedies have failed already.</summary>
        public Trial Trial { get; private set; }
        public readonly HashSet<int> Failed = new HashSet<int>();
        /// <summary>Where two ways are right: those that have been seen to help.</summary>
        public readonly HashSet<int> Helped = new HashSet<int>();

        Ribbon turned;
        Page page;
        GladePage gladePage;
        PagesPage pagesPage;
        DiscoveriesPage discoveriesPage;
        TrialPage trialPage;
        Cards cards;
        LeafHouse leafHouse;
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
        GameObject riddleNews, canvas;
        float refreshIn, misfit;

        /// <summary>On an upright page the ribbons lie along the foot, from here down.</summary>
        public static float TabsY => Sheet.H - 86;

        /// <summary>Whether something lies over the picture that must be answered first.</summary>
        public bool Waiting => overlay.activeSelf || cards.Shown || leafHouse.Shown;

        // ---------- binding the book ----------

        public void Open(ForestGame owner)
        {
            Game = owner;
            var cam = GetComponent<Camera>();
            if (cam) cam.backgroundColor = new Color32(0x23, 0x16, 0x0F, 255);

            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Lute = gameObject.AddComponent<Lute>();
            Lute.Muted = Game.Codex.S.mute;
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
            discoveriesPage = new DiscoveriesPage(this);
            trialPage = new TrialPage(this);
            foreach (var p in new Page[] { gladePage, pagesPage, discoveriesPage, trialPage }) p.Show(false);
            BindRibbons();
            leafHouse = new LeafHouse(this);
            cards = new Cards(this);
            BindOverlay();
        }

        /// <summary>The window has changed its shape, as when a phone is turned: the same page is laid out anew.</summary>
        void LayAgain()
        {
            bool said = overlay.activeSelf;
            var then = overlayThen;
            int read = discoveriesPage.Reading;
            Sheet.Fit();
            Lay();
            page = null;
            Turn(turned);
            if (turned == Ribbon.Discoveries && read >= 0) discoveriesPage.Read(read);
            if (said) Say(overlaySaid.heading, overlaySaid.words, overlaySaid.button, then, overlaySaid.art);
        }

        /// <summary>Opens the book where it was left, or at its very beginning.</summary>
        public void Restart()
        {
            Chosen = 3;
            ChosenUnder = false;
            if (Codex.Wood != null) { Turn(Ribbon.Wood); return; }
            Turn(Ribbon.Pages);
            if (Codex.S.woods > 0) { OpenChapter(); return; }
            Codex.S.told = 1;
            Say("Here Beginneth the Book of the Forest",
                "Thou hast one pine seed, one clear place in the wild, and three years until the great storm.\n\nThe wood will set thee seven riddles in this first chapter. Find the answers in the trial garden, "
                + "and each one gives thee a new power over thy trees.\n\n<size=22><color=#6B5236>The chapter takes about an hour. Nothing here asks for quick fingers, and the wood waits while the book is closed.</color></size>", "Sow the first seed", BeginWood, "sowing");
        }

        void BindRibbons()
        {
            if (Sheet.Tall)
            {
                string[] names = { "The Wood", "The Book", "Discoveries" };
                for (int i = 0; i < 3; i++)
                {
                    var target = (Ribbon)i;
                    tabs[i] = Quill.Button(Spread, 16 + i * 231, TabsY, 226, 74, 27, () => Turn(target));
                    tabs[i].Label.text = names[i];
                }
                riddleNews = Quill.Picture(tabs[2].transform, "mote", 184, 4, 34, 34).gameObject;
                return;
            }
            string[] letters = { "W", "B", "D" };
            for (int i = 0; i < 3; i++)
            {
                var target = (Ribbon)i;
                var img = Quill.Picture(Spread, "ribbon", 1528, 110 + i * 68, 72, 52, 0, true);
                ribbons[i] = img.rectTransform;
                ribbonImages[i] = img;
                img.gameObject.AddComponent<Button>().onClick.AddListener(() => Turn(target));
                Quill.Write(img.transform, Quill.Uncial, 28, Quill.Gold, TextAnchor.MiddleCenter, 0, -1, 56, 52, letters[i]);
            }
            riddleNews = Quill.Picture(ribbons[2], "mote", 38, -8, 26, 26).gameObject;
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
            // Beside a tall picture the leaf is as tall as its words, but not smaller than it looks well.
            Quill.Place(overlayText.rectTransform, 60, 0, 640, 10);
            Quill.Place(overlayTitle.rectTransform, 40, 0, 680, 10);
            float more = overlayTitle.preferredHeight > 60 ? wide ? 36 : 12 : 0; // a title of two lines
            float text = Mathf.Max(wide ? 230 : 260, overlayText.preferredHeight), leafH = wide ? 180 + more + text : 240 + more + text;
            // Long words below a wide picture make the picture smaller.
            float artW = wide ? Mathf.Min(640, (900 - 78 - 20 - leafH) * sprite.rect.width / sprite.rect.height) : 446, artH = has ? artW * sprite.rect.height / sprite.rect.width : 0;
            Quill.Place(overlayLeaf, O + (has && !wide ? 654 : 420), O + (wide ? 62 + artH + 16 : 450 - leafH / 2), 760, leafH);
            if (has)
            {
                Quill.Place(overlayFrame, O + (wide ? 800 - artW / 2 - 10 : 176), O + (wide ? 46 : 200 + 250 - artH / 2 - 10), artW + 20, artH + 20);
                Quill.Place(overlayArt.rectTransform, 10, 10, artW, artH);
            }
            Quill.Place(overlayTitle.rectTransform, 40, wide ? 22 : 34, 680, wide ? 54 + more : 100);
            Quill.Place(overlayText.rectTransform, 60, (wide ? 78 : 130) + more, 640, text);
            Quill.Place((RectTransform)overlayButton.transform, 230, (wide ? 96 : 144) + more + text, 300, 60);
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
            if (turned == Ribbon.Garden && trialPage.Solved) // the answer goes along, whichever way the garden is left
            {
                gladePage.Tell(Trial.Of.Opens);
                Trial = null;
            }
            if (to == Ribbon.Garden && Codex.Riddle != null && Trial?.Of != Codex.Riddle)
            {
                Trial = new Trial(Codex.Riddle, ForestGame.FreshSeed);
                Failed.Clear();
                Helped.Clear();
            }
            if (to == Ribbon.Garden && Trial == null) to = Ribbon.Wood;
            if (to == Ribbon.Wood && Codex.Wood == null) to = Ribbon.Pages;
            if (page != null && to != turned) Lute.Leaf();
            turned = to;
            page?.Show(false);
            page = to == Ribbon.Pages ? pagesPage : to == Ribbon.Discoveries ? discoveriesPage : to == Ribbon.Garden ? (Page)trialPage : gladePage;
            Game.Reading = to != Ribbon.Wood; // no one should lose a day to reading
            page.Show(true);
            if (to == Ribbon.Discoveries)
            {
                discoveriesPage.Shut();
                if (!Sheet.Tall && Codex.S.found > 0) discoveriesPage.Read(Codex.S.found - 1);
            }
            page.Opened();
            Refresh();
        }

        /// <summary>The scene of the riddle once more, now that all is well in it.</summary>
        public void ShowHealed()
        {
            var d = Trial.Of;
            string art = "scene_" + d.Art + "_after";
            string way = d.Right > 1 ? " " + d.Remedies[Trial.Tried].Way : "";
            Say(d.Healed, d.Reason + "\n\n<color=#9C2620>" + d.Opens + way + "</color>", "Take it to the wood", () => LeaveGarden(false), Quill.Has(art) ? art : "lesson_" + d.Art);
        }

        /// <summary>A riddle has been answered: back to the wood with the new power, or to its page in the book.</summary>
        public void LeaveGarden(bool read)
        {
            Turn(read ? Ribbon.Discoveries : Ribbon.Wood);
            if (read) discoveriesPage.Read(Codex.S.found - 1);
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
            if (!w.S.places[place].open && w.Open(place)) { Lute.Thud(); Game.Save(); }
            Choose(place, false);
        }

        /// <summary>Opens a leaf of this kind, to look at the hands that work in it.</summary>
        public void OpenLeaf(int kind) => leafHouse.Open(kind);

        /// <summary>The leaf has been closed again.</summary>
        public void Closed()
        {
            Lute.Leaf();
            Game.Save();
            Refresh();
        }

        /// <summary>A card has been chosen.</summary>
        public void Took(bool boon, int place, bool under)
        {
            if (boon) gladePage.Glade.Grew(place, under);
            Refresh();
        }

        /// <summary>The days have hurried by, and now there is something to do.</summary>
        public void Roused()
        {
            if (!Waiting && !Codex.Wood.S.over) Lute.Ready();
            Refresh();
        }

        public void Hush()
        {
            Lute.Muted = Codex.S.mute = !Codex.S.mute;
            Lute.Pluck(7);
            Game.Save();
            Refresh();
        }

        void Refresh()
        {
            refreshIn = 0.1f;
            page.Refresh();
            cards.Look();
            leafHouse.Refresh();
            riddleNews.SetActive(Codex.Riddle != null && turned != Ribbon.Garden);
            for (int i = 0; i < 3; i++)
            {
                bool chosen = i == Mathf.Min((int)turned, (int)Ribbon.Discoveries);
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
            leafHouse.Frame(dt);
        }

        // ---------- the days, and the storm ----------

        public void BeginWood()
        {
            Codex.Begin(ForestGame.FreshSeed);
            Codex.Wood.S.sugar += Game.Gift;
            if (Game.Pace == 0) Game.Pace = 1;
            Chosen = 3;
            while (Chosen > 0 && Codex.Wood.S.places[Chosen].tree.old) Chosen--; // where an old tree stands, the first seed goes beside it
            ChosenUnder = false;
            Game.Save();
            Turn(Ribbon.Wood);
            ShowGoal();
        }

        /// <summary>What the wood here must have before the storm comes: a page of its own before every new wood, and whenever the goal is pressed.</summary>
        public void ShowGoal()
        {
            var w = Codex.Wood;
            var goal = Codex.Goal;
            if (w == null || goal == null) return;
            bool begins = w.S.day == 0, rings = Codex.Can(Power.Rings);
            var says = new StringBuilder("<color=#6B5236>" + goal.Land + "</color>\n\nBefore the great storm, grow here:\n");
            foreach (var task in goal.Tasks)
            {
                bool closed = task.Needs is Power power && !Codex.Can(power);
                says.Append("\n<size=30>" + Rubric(task.Words) + "</size>");
                if (closed) says.Append("\n<size=22><color=#6B5236>A riddle that is still to come will show thee how.</color></size>");
                else if (!begins) says.Append(task.Done(w) ? "  <color=#3A7A48>done</color>" : "  " + task.Have(w) + " of " + task.Want);
            }
            int left = w.S.years - w.Year;
            says.Append("\n\n<size=23>" + (left > 1 ? "The storm comes in " + Scribe.Count(left, "year") + "." : "The storm comes this year.") + " If all of it is there, the wood stands for good, and new ground opens. If not, the wood falls, and its black earth helps the next one."
                + (rings ? " A tree gains a ring when thou payest for one at its trunk." : "") + "</size>");
            Say(goal.Name, says.ToString(), begins ? "To work" : "Back to the wood", null, PagesPage.GroundArt[Codex.S.standing]);
        }

        static string Rubric(string words) => "<color=#9C2620>" + words + "</color>";

        public void DayDone()
        {
            var w = Codex.Wood;
            gladePage.DayDone(w);
            if (w.DayOfSeason == 0) Lute.Season((int)w.Season);
            if (w.Limb >= 0)
            {
                Lute.Gale();
                string tree = w.S.places[w.Limb].tree.Kind.Name.ToLowerInvariant();
                gladePage.Tell(w.Site == Site.Windy ? "The autumn gale has broken branches and leaves from the great " + tree + "." : "A gale has broken a great limb from the " + tree + ". Left to lie, it feeds the soil.");
            }
            Weather(w);
            if (Codex.Meet())
            {
                Game.Save();
                var d = Codex.Riddle;
                string art = "scene_" + d.Art;
                Lute.Riddle();
                Say(d.Scene, d.Story, "To the trial garden", () => Turn(Ribbon.Garden), Quill.Has(art) ? art : "riddle");
            }
            gladePage.Advise(w);
            Refresh();
        }

        /// <summary>What wind, frost and snow have done in the night, told in the morning.</summary>
        void Weather(Wood w)
        {
            bool spring = (w.S.day - 1) % Wood.YearDays < Wood.SeasonDays;
            if (w.Froze)
            {
                Lute.Gale();
                gladePage.Tell(!spring ? "Frost came in the night, and leaves hang black. Nothing in them could be saved, and their trees have lost a growth of leaves."
                    : w.Buds == 0 ? "A late frost took the young leaves. In two days the spare buds will open." : "A late frost took the young leaves. New ones will not come before the summer.");
            }
            else if (w.Kept) gladePage.Tell("There was frost in the night. The straw kept it away from the trees, once in this year.");
            else if (w.Snapped) { Lute.Snip(); gladePage.Tell("Wet snow has broken boughs of every tree that keeps its needles. Only from a spruce it slides off."); }
            else if (w.Browned) gladePage.Tell("Over the frozen ground the needles dried out. Every tree that kept them without a coat of wax has lost a growth.");
            else if (w.Blown) gladePage.Tell("The spring wind has blown rich soil away from every place that nothing covered.");
            else if (w.Site == Site.Raked && w.Season == Season.Winter && w.DayOfSeason == 0 && w.Year < 2) gladePage.Tell("The men came with their rakes, and carried every fallen leaf down to the village.");
            else if (w.Site == Site.Court && w.Season == Season.Summer && w.DayOfSeason == 0) gladePage.Tell("The mist is gone. Now the white walls throw the light back, and on bright days every ray falls twice." + (w.Can(Power.Hands) ? " Do the hands in the leaves still stand right?" : ""));
            else if (w.Site == Site.Court && w.Season == Season.Autumn && w.DayOfSeason == 0) gladePage.Tell("Mist has come up from the river, and fills the court until next summer." + (w.Can(Power.Hands) ? " Do the hands in the leaves still stand right?" : ""));
        }

        /// <summary>The storm: the wood falls, or stands for good, and is counted.</summary>
        public void StormComes()
        {
            var w = Codex.Wood;
            if (w == null) return;
            var ground = Codex.Goal;
            bool stands = Codex.WillStand;
            string lacked = ground == null ? "" : string.Join("\n", ground.Tasks.Where(t => !t.Done(w)).Select(t => Rubric(t.Words) + "  " + t.Have(w) + " of " + t.Want));
            int best = Codex.S.bestEarth, earth = Codex.Fall();
            Game.Save();
            Turn(Ribbon.Pages);
            if (stands) Lute.Stands(); else Lute.Storm();
            string left = $"It leaves <size=34><color=#9C2620>{earth} black earth</color></size>.\n";
            if (stands)
            {
                Say("Thy Wood Stands", ground.Story + "\n\n" + $"<size=23>{ground.Name} now sends {Codex.StandingGives} black earth after every storm.</size>\n" + left,
                    "Open the book", Codex.S.standing % Goal.PerChapter == 0 ? EndChapter : (Action)null, Quill.Has("stands") ? "stands" : "storm");
                return;
            }
            string years = Scribe.Count(w.S.day / Wood.YearDays, "year"), made = Scribe.Number(w.S.made);
            string next = Codex.S.woods > 1 && earth > best ? "No wood before it has left so much." : "Write with it, and the next wood will grow greater.";
            if (ground != null && Codex.S.standing >= Goal.PerChapter && Codex.S.tries <= Codex.MostFallen)
                next = $"What has fallen feeds the next wood here: it begins with {Codex.FallenGives * Codex.S.tries} more sugar, on richer soil.";
            Say("The Great Storm", $"The wood has fallen. In {years} it made {made} sugar" + (ground == null ? ".\n" : ".\n\nTo stand, it still lacked:\n" + lacked + "\n\n" + (Codex.S.standing > 0 ? "Only rings hold against the storm, so save for them first.\n" : "")) + left + next, "Open the book",
                () => OpenChapter(), "storm");
        }

        /// <summary>The third wood of a chapter stands.</summary>
        void EndChapter()
        {
            int ended = Codex.S.standing / Goal.PerChapter - 1;
            var chapter = Chapter.All[ended];
            bool last = Codex.Goal == null;
            Codex.S.finished = true;
            Game.Save();
            Say("Here Endeth " + chapter.Heading, chapter.Ends + $"\n\n<size=23>{Scribe.Count(Codex.S.woods, "wood")} grown in all, in {Scribe.Duration(Codex.S.played)}."
                + (last ? " The chapters to come are not yet written. But if thou wilt, thy wood may grow on." : "") + "</size>", last ? "Amen" : "Turn the page", last ? null : (Action)OpenChapter, "ending");
        }

        /// <summary>Tells how a chapter opens, once, before the first of its woods is sown.</summary>
        void OpenChapter()
        {
            int now = Codex.Chapter;
            if (Codex.S.told > now) return;
            Codex.S.told = now + 1;
            Game.Save();
            var chapter = Chapter.All[now];
            if (chapter.Opens != null) Say($"<size={(Sheet.Tall ? 32 : 28)}>{chapter.Heading}</size>\n{chapter.Name}", chapter.Opens, "To new ground", null, Quill.Has(chapter.Art) ? chapter.Art : "sowing");
        }
    }
}
