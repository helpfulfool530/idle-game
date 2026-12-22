using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>The open book: a miniature of the tree on the left page, its growth on the right.</summary>
    public sealed class Book : MonoBehaviour
    {
        const int ForestPage = -1;
        // The miniature inside its painted frame, in page units.
        const float PicX = 114, PicY = 76, PicW = 612, PicH = 668, SoilDepth = 136;
        const float ColX = 850, ColW = 634;

        static readonly Color[] RibbonColours =
        {
            new Color32(0x3A, 0x7A, 0x48, 255), new Color32(0xB8, 0xA0, 0x3A, 255), new Color32(0x9A, 0x6A, 0x3A, 255),
            new Color32(0x3C, 0x86, 0x86, 255), new Color32(0x8A, 0x34, 0x58, 255),
        };

        sealed class Row
        {
            public GameObject Root;
            public Text Name, Effect;
            public PlateButton Buy;
        }

        sealed class Floater
        {
            public RectTransform Rect;
            public Text Text;
            public Image Mote;
            public float Life;
        }

        ForestGame game;
        Forest F => game.Forest;

        int page;
        int buyCount = 1; // 0 means as many as possible
        int drawnKey;
        float refreshIn, sayFor, pulse, creatureIn = 45, creatureX;
        bool confirmReset;

        RectTransform spread, picture, sunRays, sun, creature, treeHolder;
        Image sky, initialBox;
        InkGraphic groundInk, treeInk;
        readonly InkGraphic[] forestInk = new InkGraphic[5];
        GameObject forestScene;

        Text initial, title, subtitle, light, rate, lore, caption, said;
        GameObject treePage, sowPage, forestPage, giftsRoot, overlay;
        Text stageTitle, stageNeeds, sowTitle, sowNeeds, giftsTitle, overlayTitle, overlayText;
        PlateButton stageButton, sowButton, resetButton;
        readonly Row[] parts = new Row[3], gifts = new Row[3];
        readonly PlateButton[] countButtons = new PlateButton[3];
        readonly RectTransform[] ribbons = new RectTransform[6];
        readonly Image[] ribbonImages = new Image[6], ribbonNews = new Image[6];
        readonly Text[] ribbonLetters = new Text[6], censusNames = new Text[5], censusAges = new Text[5], censusLight = new Text[5];
        Text growthText, chronicle;
        RectTransform growthBar;
        readonly List<Floater> floaters = new List<Floater>();

        // ---------- binding the book ----------

        public void Open(ForestGame owner)
        {
            game = owner;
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

            spread = Quill.Box(canvas.transform, "Spread", 0, 0, 1600, 900);
            spread.anchorMin = spread.anchorMax = new Vector2(0.5f, 0.5f);
            spread.anchoredPosition = Vector2.zero;
            Quill.Picture(spread, "book", 0, 0, 1600, 900);

            BindPicture();
            BindHeading();
            BindTreePage();
            BindSowPage();
            BindForestPage();
            BindRibbons();
            BindCreature();
            BindOverlay();
            Turn(0);
        }

        void BindPicture()
        {
            sky = Quill.Picture(spread, "sky_pine", PicX, PicY, PicW, PicH, 0, true);
            picture = sky.rectTransform;
            picture.gameObject.AddComponent<RectMask2D>();
            sky.gameObject.AddComponent<PicturePad>().Gathered = OnGather;

            sun = Quill.Box(picture, "Sun", PicW - 140, 14, 126, 126);
            sunRays = Quill.Picture(sun, "sun_rays", 0, 0, 126, 126).rectTransform;
            Quill.Picture(sun, "sun_face", 0, 0, 126, 126);

            // The trees have their own canvas, so moving something else never rebuilds them.
            treeHolder = Holder("Tree");
            groundInk = InkOn(treeHolder, PicW / 2, SoilDepth);
            treeInk = InkOn(treeHolder, PicW / 2, SoilDepth);

            var scene = Holder("Forest");
            forestScene = scene.gameObject;
            var hills = InkOn(scene, 0, 0);
            hills.Paint(PaintHills);
            // Back to front.
            Vector2[] spots = { new Vector2(470, 226), new Vector2(118, 214), new Vector2(300, 176), new Vector2(498, 100), new Vector2(128, 84) };
            for (int i = 0; i < 5; i++) forestInk[i] = InkOn(scene, spots[i].x, spots[i].y);

            said = Quill.Write(picture, Quill.Italic, 24, Quill.Cream, TextAnchor.MiddleCenter, 20, PicH - 58, PicW - 40, 44);
            caption = Quill.Write(spread, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleCenter, PicX, 778, PicW, 40);
        }

        RectTransform Holder(string name)
        {
            var rt = Quill.Box(picture, name, 0, 0, PicW, PicH);
            rt.gameObject.AddComponent<Canvas>();
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(PicW / 2, -PicH);
            return rt;
        }

        static InkGraphic InkOn(RectTransform parent, float x, float y)
        {
            var rt = new GameObject("Ink", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(PicW * 2, PicH * 2); // generous, so masking never drops a tree early
            rt.anchoredPosition = new Vector2(x, y);
            var g = rt.gameObject.AddComponent<InkGraphic>();
            g.raycastTarget = false;
            return g;
        }

        void BindHeading()
        {
            initialBox = Quill.Picture(spread, "initial_blue", ColX, 46, 84, 84);
            initial = Quill.Write(initialBox.transform, Quill.Uncial, 58, Quill.Gold, TextAnchor.MiddleCenter, 0, -2, 84, 84);
            title = Quill.Write(spread, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleLeft, ColX + 98, 44, 330, 50);
            subtitle = Quill.Write(spread, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleLeft, ColX + 100, 92, 330, 32);
            light = Quill.Write(spread, Quill.Uncial, 38, Quill.Ink, TextAnchor.MiddleRight, ColX + 330, 44, ColW - 346, 50);
            rate = Quill.Write(spread, Quill.Italic, 23, Quill.Ink, TextAnchor.MiddleRight, ColX + 330, 92, ColW - 346, 32);
            lore = Quill.Write(spread, Quill.Italic, 22, Quill.FadedInk, TextAnchor.MiddleLeft, ColX, 134, ColW, 30);
        }

        GameObject Page(string name) => Quill.Box(spread, name, 0, 0, 1600, 900).gameObject;

        Row BindRow(Transform parent, float y, string icon, Color letterColour)
        {
            var plate = Quill.Picture(parent, "plate", ColX, y, ColW, 74, 8);
            var row = new Row { Root = plate.gameObject };
            if (icon != null) Quill.Picture(plate.transform, icon, 12, 10, 54, 54);
            float x = icon != null ? 80 : 16;
            row.Name = Quill.Write(plate.transform, Quill.Roman, 25, Quill.Ink, TextAnchor.MiddleLeft, x, 5, 380, 34);
            row.Name.supportRichText = true;
            row.Effect = Quill.Write(plate.transform, Quill.Italic, 20, Quill.FadedInk, TextAnchor.UpperLeft, x, 37, ColW - x - 180, 32);
            return row;
        }

        void BindTreePage()
        {
            treePage = Page("TreePage");
            var t = treePage.transform;

            var age = Quill.Picture(t, "plate", ColX, 170, ColW, 80, 8);
            stageTitle = Quill.Write(age.transform, Quill.Roman, 25, Quill.Ink, TextAnchor.MiddleLeft, 16, 6, 430, 34);
            stageNeeds = Quill.Write(age.transform, Quill.Italic, 21, Quill.FadedInk, TextAnchor.MiddleLeft, 16, 42, 440, 30);
            stageButton = Quill.Button(age.transform, ColW - 166, 13, 154, 54, 24, () => { if (F.Age(page)) Celebrate(); });

            Quill.Write(t, Quill.Uncial, 27, Quill.Rubric, TextAnchor.MiddleLeft, ColX, 256, 300, 36, "Growth");
            string[] counts = { "I", "X", "Max" };
            int[] values = { 1, 10, 0 };
            for (int i = 0; i < 3; i++)
            {
                int v = values[i];
                countButtons[i] = Quill.Button(t, ColX + ColW - 204 + i * 69, 257, 64, 34, 20, () => { buyCount = v; Refresh(); });
            }

            string[] icons = { "icon_trunk", "icon_branch", "icon_leaf" };
            for (int i = 0; i < 3; i++)
            {
                var part = (Part)i;
                parts[i] = BindRow(t, 296 + i * 79, icons[i], Quill.Ink);
                parts[i].Buy = Quill.Button(parts[i].Root.transform, ColW - 166, 10, 154, 54, 24, () => BuyPart(part));
            }

            giftsRoot = Page("Gifts");
            giftsTitle = Quill.Write(giftsRoot.transform, Quill.Uncial, 27, Quill.Rubric, TextAnchor.MiddleLeft, ColX, 536, ColW, 36);
            for (int i = 0; i < 3; i++)
            {
                int g = i;
                gifts[i] = BindRow(giftsRoot.transform, 576 + i * 79, null, Quill.Rubric);
                gifts[i].Effect.resizeTextForBestFit = false;
                gifts[i].Buy = Quill.Button(gifts[i].Root.transform, ColW - 166, 10, 154, 54, 24, () => BuyGift(g));
            }
        }

        void BindSowPage()
        {
            sowPage = Page("SowPage");
            var plate = Quill.Picture(sowPage.transform, "plate", ColX, 190, ColW, 300, 8).transform;
            sowTitle = Quill.Write(plate, Quill.Uncial, 34, Quill.Ink, TextAnchor.MiddleCenter, 20, 30, ColW - 40, 50);
            sowNeeds = Quill.Write(plate, Quill.Italic, 25, Quill.FadedInk, TextAnchor.UpperCenter, 60, 92, ColW - 120, 100);
            sowButton = Quill.Button(plate, ColW / 2 - 150, 206, 300, 62, 27, () =>
            {
                if (!F.Sow(page)) return;
                Say("A seed is laid in the earth");
                game.Save();
                Turn(page);
            });
        }

        void BindForestPage()
        {
            forestPage = Page("ForestPage");
            var t = forestPage.transform;

            var plate = Quill.Picture(t, "plate", ColX, 176, ColW, 112, 8).transform;
            growthText = Quill.Write(plate, Quill.Roman, 26, Quill.Ink, TextAnchor.MiddleLeft, 18, 8, ColW - 36, 40);
            Quill.Fill(plate, Quill.Ink, 18, 60, ColW - 36, 32);
            Quill.Fill(plate, new Color32(0xD8, 0xC2, 0x90, 255), 20, 62, ColW - 40, 28);
            growthBar = Quill.Fill(plate, new Color32(0x3F, 0x7A, 0x40, 255), 20, 62, 1, 28).rectTransform;
            growthBar.pivot = new Vector2(0, 0.5f);

            Quill.Write(t, Quill.Uncial, 27, Quill.Rubric, TextAnchor.MiddleLeft, ColX, 300, ColW, 36, "The Census of Trees");
            for (int i = 0; i < 5; i++)
            {
                float y = 342 + i * 45;
                censusNames[i] = Quill.Write(t, Quill.Roman, 25, Quill.Ink, TextAnchor.MiddleLeft, ColX + 10, y, 180, 40);
                censusAges[i] = Quill.Write(t, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleLeft, ColX + 200, y, 200, 40);
                censusLight[i] = Quill.Write(t, Quill.Roman, 24, Quill.Ink, TextAnchor.MiddleRight, ColX + 380, y, ColW - 390, 40);
                Quill.Fill(t, new Color(0.3f, 0.18f, 0.08f, 0.25f), ColX, y + 42, ColW, 1.2f);
            }
            chronicle = Quill.Write(t, Quill.Italic, 24, Quill.Ink, TextAnchor.UpperLeft, ColX, 588, ColW, 130);
            resetButton = Quill.Button(t, ColX, 752, 330, 50, 22, () =>
            {
                if (!confirmReset) { confirmReset = true; Refresh(); return; }
                game.BeginAnew();
                Turn(0);
            });
        }

        void BindRibbons()
        {
            for (int i = 0; i < 6; i++)
            {
                int target = i == 5 ? ForestPage : i;
                var img = Quill.Picture(spread, "ribbon", 1498, 60 + i * 68, 80, 56, 0, true);
                ribbons[i] = img.rectTransform;
                ribbonImages[i] = img;
                img.gameObject.AddComponent<Button>().onClick.AddListener(() => Turn(target));
                ribbonLetters[i] = Quill.Write(img.transform, Quill.Uncial, 32, Quill.Gold, TextAnchor.MiddleCenter, 2, -1, 60, 56);
                ribbonNews[i] = Quill.Picture(img.transform, "mote", 44, -8, 26, 26);
            }
        }

        void BindCreature()
        {
            var img = Quill.Picture(spread, "snail", 0, 0, 84, 56, 0, true);
            creature = img.rectTransform;
            img.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                double v = F.CatchCreature();
                Float("+" + Scribe.Number(v), creature.anchoredPosition + new Vector2(0, 40), Quill.Rubric);
                Say("The snail of the margin leaveth " + Scribe.Number(v) + " light");
                creature.gameObject.SetActive(false);
                creatureIn = (float)F.CreatureInterval;
                Refresh();
            });
            creature.gameObject.SetActive(false);
        }

        void BindOverlay()
        {
            var shade = Quill.Fill(spread, new Color(0.08f, 0.04f, 0.02f, 0.72f), -2000, -2000, 5600, 4900, true);
            overlay = shade.gameObject;
            var leaf = Quill.Picture(shade.transform, "leaf_page", 2000 + 420, 2000 + 210, 760, 480, 22);
            overlayTitle = Quill.Write(leaf.transform, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleCenter, 50, 50, 660, 60);
            overlayText = Quill.Write(leaf.transform, Quill.Roman, 28, Quill.Ink, TextAnchor.MiddleCenter, 70, 120, 620, 220);
            Quill.Button(leaf.transform, 260, 364, 240, 62, 27, () => overlay.SetActive(false)).Label.text = "Read on";
            overlay.SetActive(false);
        }

        // ---------- turning pages ----------

        void Turn(int to)
        {
            page = to;
            confirmReset = false;
            bool forest = to == ForestPage;
            sun.anchoredPosition = new Vector2(forest ? PicW * 0.5f : PicW - 77, -77); // clear of the trees
            treeHolder.gameObject.SetActive(!forest);
            forestScene.SetActive(forest);
            forestPage.SetActive(forest);
            sky.sprite = Quill.Art(forest ? "sky_forest" : "sky_" + Species.All[to].Id);
            initialBox.sprite = Quill.Art(forest || to % 2 == 1 ? "initial_red" : "initial_blue");
            string name = forest ? "Forest" : Species.All[to].Name;
            initial.text = name.Substring(0, 1);
            title.text = "The " + name;
            lore.text = forest ? "Many kinds together thrive as one kind alone doth not." : Species.All[to].Lore;
            drawnKey = 0;
            Refresh();
        }

        void Refresh()
        {
            refreshIn = 0.1f;
            bool forest = page == ForestPage, sown = !forest && F.S.trees[page].sown;
            treePage.SetActive(sown);
            sowPage.SetActive(!forest && !sown);
            giftsRoot.SetActive(!forest);

            light.text = Scribe.Number(F.S.light);
            rate.text = "light, and " + Scribe.Number(F.LightPerSecond) + " a second";
            caption.text = F.S.trees[0].leaves == 0
                ? "Press the picture to gather light: " + Scribe.Number(F.LightPerGather) + " each time"
                : "Press or hold the picture to gather " + Scribe.Number(F.LightPerGather) + " light";

            if (forest) RefreshForest();
            else
            {
                if (sown) RefreshTree(); else RefreshSow();
                RefreshGifts(sown);
            }
            RefreshRibbons();
            Redraw();
        }

        static string An(string noun) => ("AEIOU".IndexOf(noun[0]) >= 0 ? "an " : "a ") + noun;

        static string PartName(int tree, Part p) =>
            p == Part.Trunk ? "Trunk" : p == Part.Branches ? "Branches" : Species.All[tree].LeafWord;

        int CountFor(Part p) => buyCount == 0 ? F.Affordable(page, p) : buyCount;

        void RefreshTree()
        {
            var t = F.S.trees[page];
            subtitle.text = Species.All[page].Latin + ", " + (t.stage == Forest.Ancient ? "Ancient" : An(Forest.StageNames[t.stage]));

            if (t.stage < Forest.Ancient)
            {
                int next = t.stage + 1;
                stageTitle.text = "To become " + (next == Forest.Ancient ? "Ancient" : An(Forest.StageNames[next])) + (next > 1 ? ", and double its light" : "");
                string needs = "";
                for (int i = 0; i < 3; i++)
                {
                    int need = Forest.StageNeed(next, (Part)i);
                    if (need == 0) continue;
                    bool met = t.Level((Part)i) >= need;
                    if (needs != "") needs += "    ";
                    needs += $"<color={(met ? "#2E6B34" : "#9C2620")}>{PartName(page, (Part)i)} {Scribe.Roman(need)}</color>";
                }
                stageNeeds.text = needs;
                stageButton.gameObject.SetActive(true);
                stageButton.Set(t.stage == 0 ? "Sprout" : "Come of age", F.CanAge(page));
            }
            else
            {
                stageTitle.text = "This tree is Ancient";
                stageNeeds.text = "It hath stood " + Scribe.Duration(t.age) + ", and may still grow.";
                stageButton.gameObject.SetActive(false);
            }

            for (int i = 0; i < 3; i++)
            {
                var p = (Part)i;
                bool open = F.PartUnlocked(page, p);
                int level = t.Level(p), n = CountFor(p);
                parts[i].Name.text = PartName(page, p) + "  <color=#9C2620>" + Scribe.Roman(level) + "</color>";
                parts[i].Buy.gameObject.SetActive(open);
                if (!open)
                {
                    parts[i].Effect.text = p == Part.Branches ? "First raise a trunk" : "First put forth a branch";
                    continue;
                }
                // Try the purchase on for size to show exactly what it would add.
                double rateNow = F.LightPerSecond, handNow = F.LightPerGather;
                t.Add(p, n);
                double rateGain = F.LightPerSecond - rateNow, handGain = F.LightPerGather - handNow;
                t.Add(p, -n);
                string effect = rateGain > 0 ? "+" + Scribe.Number(rateGain) + " light a second" : "";
                if (p == Part.Trunk && handGain >= 0.1) effect = "+" + Scribe.Number(handGain) + " by hand" + (effect == "" ? "" : ", " + effect);
                if (effect == "") effect = "Makes room for leaves, and strengthens them";
                parts[i].Effect.text = effect;
                double cost = F.PartCost(page, p, n);
                parts[i].Buy.Set((n > 1 ? "\u00d7" + n + "  " : "") + Scribe.Number(cost), F.S.light >= cost);
            }
            int[] values = { 1, 10, 0 };
            string[] labels = { "I", "X", "Max" };
            for (int i = 0; i < 3; i++)
            {
                countButtons[i].Label.text = labels[i];
                countButtons[i].Plate.sprite = Quill.Art(buyCount == values[i] ? "btn_gold" : "btn_dim", 8);
            }
        }

        void RefreshGifts(bool sown)
        {
            var sp = Species.All[page];
            giftsTitle.text = "Gifts of the " + sp.Name;
            for (int g = 0; g < 3; g++)
            {
                var gift = sp.Gifts[g];
                int level = F.S.trees[page].gifts[g];
                bool open = F.GiftUnlocked(page, g), full = level >= gift.Max;
                gifts[g].Name.text = gift.Name + (level > 0 ? "  <color=#9C2620>" + Scribe.Roman(level) + "</color>" : "")
                                     + (open || !sown ? "" : "  <size=20><color=#5E4530>when " + An(Forest.StageNames[Forest.GiftStage(g)]) + "</color></size>");
                gifts[g].Effect.text = gift.Effect;
                gifts[g].Buy.gameObject.SetActive(open);
                if (!open) continue;
                double cost = F.GiftCost(page, g);
                gifts[g].Buy.Set(full ? "Complete" : Scribe.Number(cost), !full && F.S.light >= cost);
            }
        }

        void RefreshSow()
        {
            var sp = Species.All[page];
            subtitle.text = sp.Latin + ", not yet sown";
            sowTitle.text = "Sow " + An(sp.Name);
            bool allowed = F.SowAllowed(page);
            var before = Species.All[page - 1];
            sowNeeds.text = allowed
                ? "This leaf of the book standeth empty. A new kind of tree maketh every tree in the forest yield more light."
                : F.S.trees[page - 1].sown
                    ? "First let the " + before.Name + " become " + An(Forest.StageNames[sp.NeedsPreviousStage]) + "."
                    : "First sow the " + before.Name + ".";
            sowButton.Set(Scribe.Number(sp.SowCost) + " light", allowed && F.S.light >= sp.SowCost);
        }

        void RefreshForest()
        {
            subtitle.text = F.OldGrowth >= 1 ? "Silva, an old growth forest" : "Silva, a growing wood";
            growthText.text = "Old growth:  " + Mathf.FloorToInt((float)F.OldGrowth * 100) + " parts in the hundred";
            growthBar.anchoredPosition = new Vector2(20, -76);
            growthBar.sizeDelta = new Vector2((ColW - 40) * (float)F.OldGrowth, 28);
            for (int i = 0; i < 5; i++)
            {
                var t = F.S.trees[i];
                bool known = t.sown || i == 0 || F.S.trees[i - 1].sown;
                censusNames[i].text = known ? Species.All[i].Name : "Unwritten";
                censusAges[i].text = t.sown ? Forest.StageNames[t.stage] : "";
                censusLight[i].text = t.sown ? Scribe.Number(F.TreeLight(i)) + " a second" : "";
                censusNames[i].color = t.sown ? Quill.Ink : Quill.FadedInk;
            }
            chronicle.text =
                $"Each new kind of tree, and each Ancient, giveth the whole forest 25% more: now {Math.Round((F.VarietyBonus - 1) * 100)}%.\n"
                + $"Tended for {Scribe.Duration(F.S.played)}, gathering {Scribe.Number(F.S.lifetimeLight)} light in all.\n"
                + $"Snails met in the margin: {F.S.creatures}.";
            resetButton.Set(confirmReset ? "Truly? Press again to lose all" : "Begin the book anew", true);
        }

        void RefreshRibbons()
        {
            for (int i = 0; i < 6; i++)
            {
                bool forest = i == 5, chosen = page == (forest ? ForestPage : i);
                bool known = forest || F.S.trees[i].sown || (i > 0 && F.S.trees[i - 1].sown);
                ribbons[i].gameObject.SetActive(known && (!forest || F.S.trees[0].stage >= 2));
                if (!known) continue;
                ribbonLetters[i].text = forest ? "F" : Species.All[i].Name.Substring(0, 1);
                var c = forest ? (Color)new Color32(0x2F, 0x4E, 0x9E, 255) : RibbonColours[i];
                ribbonImages[i].color = chosen ? c : Color.Lerp(c, new Color(0.35f, 0.27f, 0.2f), 0.45f);
                ribbons[i].anchoredPosition = new Vector2((chosen ? 1490 : 1502) + 40, ribbons[i].anchoredPosition.y);
                bool news = !forest && !chosen && (F.CanAge(i) || (F.SowAllowed(i) && F.S.light >= Species.All[i].SowCost));
                ribbonNews[i].gameObject.SetActive(news);
            }
        }

        // ---------- the picture ----------

        int KeyOf(TreeState t) => ((((t.trunk * 1009 + t.branches) * 1009 + t.leaves) * 31 + t.stage) * 31 + t.gifts[0] + t.gifts[1] + t.gifts[2]) * 2 + (t.sown ? 1 : 0);

        void Redraw()
        {
            unchecked
            {
                int key = page * 7919 + 1;
                if (page == ForestPage) foreach (var t in F.S.trees) key = key * 486187739 + KeyOf(t);
                else key = key * 486187739 + KeyOf(F.S.trees[page]);
                if (key == drawnKey) return;
                drawnKey = key;
            }
            if (page == ForestPage)
            {
                float[] scale = { 0.72f, 0.70f, 0.78f, 0.74f, 0.74f };
                for (int i = 0; i < 5; i++)
                {
                    int n = i;
                    forestInk[i].Paint(m => { m.Scale = scale[n]; TreePainter.Tree(m, n, F.S.trees[n]); });
                }
                return;
            }
            int species = page;
            var tree = F.S.trees[species];
            groundInk.Paint(m => TreePainter.Ground(m, tree.stage, tree.sown && tree.trunk == 0, PicW / 2 + 4, SoilDepth + 4));
            treeInk.Paint(m => TreePainter.Tree(m, species, tree));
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
                    float x = -6 + (PicW + 12) * i / 30f;
                    p.Add(new Pt(x, h.height + h.swell * Mathf.Sin(x * 0.011f + h.phase)));
                }
                p.Add(new Pt(PicW + 6, -6));
                p.Add(new Pt(-6, -6));
                m.Outlined(p, new Pt(PicW / 2, 10), new LiberSilvae.Ink(h.colour), 2);
                for (int i = 0; i < 40; i++)
                {
                    float x = (i * 0.618034f % 1f) * PicW, y = h.height + h.swell * Mathf.Sin(x * 0.011f + h.phase) - 10 - (i * 37 % 46);
                    m.Line(new Pt(x, y), new Pt(x + 2, y + 7), 1.3f, new LiberSilvae.Ink(0x3F6328));
                }
            }
        }

        // ---------- doing things ----------

        void OnGather(Vector2 screen, Camera cam)
        {
            double v = F.Gather();
            pulse = 1;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(spread, screen, cam, out var local);
            var at = local + new Vector2(800 + UnityEngine.Random.Range(-16f, 16f), -450 + 18); // to top-left coordinates
            Float("+" + Scribe.Number(v), at, Quill.Cream);
            Refresh();
        }

        void BuyPart(Part p)
        {
            if (F.BuyPart(page, p, CountFor(p))) { pulse = 1; Refresh(); }
        }

        void BuyGift(int g)
        {
            if (F.BuyGift(page, g)) { pulse = 1; Refresh(); }
        }

        void Celebrate()
        {
            var t = F.S.trees[page];
            pulse = 2.5f;
            Say("The " + Species.All[page].Name + " is now " + (t.stage == Forest.Ancient ? "Ancient" : An(Forest.StageNames[t.stage])));
            for (int i = 0; i < 14; i++)
                Float("", new Vector2(PicX + PicW * (0.15f + 0.05f * i), -PicY - PicH * UnityEngine.Random.Range(0.35f, 0.8f)), Quill.Gold);
            if (F.OldGrowth >= 1 && !F.S.finished)
            {
                F.S.finished = true;
                Show("Explicit Liber Silvae", "Here endeth the Book of the Forest.\n\nFrom one pine seed thou hast raised an old growth wood of five kinds, in "
                                              + Scribe.Duration(F.S.played) + ".\nThe trees will go on growing as long as thou wilt.");
            }
            game.Save();
            Refresh();
        }

        public void Say(string words)
        {
            said.text = words;
            sayFor = 4.5f;
        }

        void Show(string heading, string words)
        {
            overlayTitle.text = heading;
            overlayText.text = words;
            overlay.SetActive(true);
        }

        public void WelcomeBack(double seconds, double gathered) =>
            Show("Well Returned", "Thou wast away " + Scribe.Duration(seconds) + ".\n\nIn that time the forest gathered\n<size=40><color=#9C2620>"
                                  + Scribe.Number(gathered) + " light</color></size>");

        void Float(string text, Vector2 at, Color colour)
        {
            Floater f = null;
            foreach (var x in floaters) if (x.Life <= 0) { f = x; break; }
            if (f == null)
            {
                if (floaters.Count >= 40) return;
                var rt = Quill.Box(spread, "Floater", 0, 0, 220, 40);
                rt.SetSiblingIndex(overlay.transform.GetSiblingIndex());
                f = new Floater { Rect = rt, Mote = Quill.Picture(rt, "mote", 98, -20, 24, 24), Text = Quill.Write(rt, Quill.Roman, 30, colour, TextAnchor.MiddleCenter, 0, 0, 220, 40) };
                f.Text.gameObject.AddComponent<Outline>().effectColor = new Color(0.12f, 0.06f, 0.03f, 0.85f);
                floaters.Add(f);
            }
            f.Text.text = text;
            f.Text.color = colour;
            f.Rect.anchoredPosition = at;
            f.Life = 1;
            f.Rect.gameObject.SetActive(true);
        }

        // ---------- each frame ----------

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if ((refreshIn -= dt) <= 0) Refresh();

            sunRays.localRotation = Quaternion.Euler(0, 0, -Time.unscaledTime * 6);
            pulse = Mathf.Max(0, pulse - dt * 5);
            sun.localScale = Vector3.one * (1 + 0.07f * pulse);
            treeHolder.localScale = new Vector3(1 + 0.006f * pulse, 1 - 0.010f * pulse, 1);

            if (sayFor > 0) sayFor -= dt;
            said.color = new Color(Quill.Cream.r, Quill.Cream.g, Quill.Cream.b, Mathf.Clamp01(sayFor));

            foreach (var f in floaters)
            {
                if (f.Life <= 0) continue;
                f.Life -= dt * 0.9f;
                if (f.Life <= 0) { f.Rect.gameObject.SetActive(false); continue; }
                f.Rect.anchoredPosition += new Vector2(0, 70 * dt);
                float a = Mathf.Clamp01(f.Life * 2);
                var c = f.Text.color; c.a = a; f.Text.color = c;
                f.Mote.color = new Color(1, 1, 1, a);
                f.Mote.rectTransform.localRotation = Quaternion.Euler(0, 0, f.Life * 180);
            }

            Crawl(dt);
        }

        void Crawl(float dt)
        {
            if (!creature.gameObject.activeSelf)
            {
                if (F.LightPerSecond <= 0 || (creatureIn -= dt) > 0) return;
                creatureX = 840;
                creature.gameObject.SetActive(true);
            }
            creatureX += 26 * dt;
            if (creatureX > 1500)
            {
                creature.gameObject.SetActive(false);
                creatureIn = (float)F.CreatureInterval;
                return;
            }
            // A snail goes by stretches.
            float stretch = Mathf.Sin(Time.unscaledTime * 3.2f);
            creature.anchoredPosition = new Vector2(creatureX, -838);
            creature.localScale = new Vector3(1 + 0.05f * stretch, 1 - 0.03f * stretch, 1);
        }
    }
}
