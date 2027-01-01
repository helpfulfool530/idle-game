using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// What can be done for a tree besides growing it: leaf mould, fungus threads, a store for the winter, a deep root, a coat of wax, leaves for shade,
    /// leaning, and the steward's care. Beside them are the switches that hold for the whole wood: the pores, what becomes of cut boughs, and the rain barrel.
    /// </summary>
    public sealed partial class GladePage
    {
        sealed class CraftCard
        {
            public GameObject Box;
            public Image Look;
            public Text Name, Words;
            public PlateButton Do, Other;
        }

        const int Taps = 0, Waxes = 1, Turns = 2, Leans = 3, Tends = 4, Feeds = 5, Joins = 6, Stores = 7, Crafts = 8;
        static readonly string[] CraftNames = { "Deep Root", "Coat of Wax", "Its Leaves", "Lean Over", "The Steward", "Leaf Mould", "The Threads", "Its Store" };
        static readonly string[] CraftArt = { "card_deep_roots", "card_waxed_leaves", "card_shade_leaves", "card_try_lean", "card_try_prune", "card_try_mould", "card_try_threads", "card_try_store" };
        /// <summary>What a ground needs most comes first.</summary>
        static readonly int[] CraftOrder = { Feeds, Joins, Stores, Waxes, Taps, Turns, Leans, Tends };

        readonly CraftCard[] crafts = new CraftCard[Crafts];
        PlateButton craftTab, pores, boughs, barrel;
        /// <summary>Whether the crafts are shown rather than the parts of the tree.</summary>
        bool crafting;

        static bool Has(Wood w, int craft)
        {
            switch (craft)
            {
                case Taps: return w.Can(Power.Deep);
                case Waxes: return w.Can(Power.Wax) && !w.Inner && !w.Hungry && (!w.Cold || w.Site == Site.Ridge); // elsewhere the air is moist enough
                case Turns: return w.Can(Power.Shade) && !w.Inner; // there the hands are changed instead
                case Leans: return w.Can(Power.Lean);
                case Feeds: return w.Can(Power.Food) && w.Hungry;
                case Joins: return w.Can(Power.Threads) && w.Hungry;
                case Stores: return w.Can(Power.Store) && w.Cold;
                default: return w.Steward;
            }
        }
        /// <summary>Whether there is anything to show there yet. On an upright page two of the switches lie there as well.</summary>
        bool Crafty(Wood w)
        {
            for (int c = 0; c < Crafts; c++) if (Has(w, c)) return true;
            return Sheet.Tall && (w.Can(Power.Cover) || w.Barrel);
        }

        PlateButton leafTab;

        /// <summary>In the garden one can look into the leaves of the chosen tree. The button is gilded while hands stand wrong there and can be moved.</summary>
        void ShowLeafTab(Wood w, Plant p, Deed d)
        {
            bool shown = LeafHouse.CanOpen(w) && p.Here;
            leafTab.gameObject.SetActive(shown);
            if (shown) leafTab.Choose("Open the leaf", (d.Short == Short.Kitchen || d.Short == Short.Attic) && w.CanShare(p.kind));
        }

        void BindCrafts(Transform on)
        {
            leafTab = Quill.Button(on, 586, 6, 122, 34, 18, () => Book.OpenLeaf(Wood.At(Book.Chosen, Book.ChosenUnder).kind));
            craftTab = Quill.Button(on, 716, 6, 118, 34, 18, () => { crafting = !crafting; Refresh(); });
            craftRow = Quill.Box(on, "Crafts", 0, 0, 846, StripH).gameObject;
            for (int i = 0; i < Crafts; i++)
            {
                var plate = Quill.Picture(craftRow.transform, "plate", 0, 44, 162, 150, 8);
                var t = plate.transform;
                var c = crafts[i] = new CraftCard { Box = plate.gameObject };
                if (Quill.Has(CraftArt[i])) (c.Look = Quill.Picture(t, CraftArt[i], 7, 7, 42, 52)).preserveAspect = true;
                c.Name = Quill.Write(t, Quill.Uncial, 19, Quill.Ink, TextAnchor.MiddleLeft, 54, 6, 106, 54, CraftNames[i]);
                c.Name.lineSpacing = 0.85f;
                c.Words = Quill.Write(t, Quill.Italic, 16, Quill.FadedInk, TextAnchor.UpperLeft, 9, 62, 148, 42);
                Fit(c.Words, 13);
                BindCraft(t, i, 7, 106, 148, 37, 18);
            }
        }

        void BindCraft(Transform on, int i, float x, float y, float w, float h, int size)
        {
            var c = crafts[i];
            float half = i == Leans ? (w - 4) / 2 : w;
            c.Do = Quill.Button(on, x, y, half, h, size, () => Work(i, -1));
            if (i == Leans) c.Other = Quill.Button(on, x + half + 4, y, half, h, size, () => Work(i, 1));
        }

        /// <summary>Does one of the crafts on the chosen plant. Leaning again to the side it leans to lets it stand upright.</summary>
        void Work(int craft, int side)
        {
            int at = Book.Chosen;
            bool under = Book.ChosenUnder;
            bool done = craft == Taps ? Wood.Tap(at, under) : craft == Waxes ? Wood.Wax(at, under) : craft == Turns ? Wood.Turn(at, under)
                : craft == Leans ? Wood.Lean(at, under, Wood.At(at, under).lean == side ? 0 : side)
                : craft == Feeds ? Wood.Feed(at) : craft == Joins ? Wood.Join(at, under) : craft == Stores ? Wood.Store(at, under) : Wood.Tend(at, under);
            if (!done) return;
            Book.Lute.Grow(craft % 4);
            Glade.Grew(at, under);
            Changed();
        }

        /// <summary>The switches for the whole wood, one below another.</summary>
        void BindSwitches(float x, float y, float w, float h, int size)
        {
            pores = Quill.Button(Leaf, x, y, w, h, size, () => { Wood.S.narrow = !Wood.S.narrow; Book.Lute.Pluck(Wood.S.narrow ? 2 : 6); Changed(); });
            boughs = Quill.Button(Leaf, x, y + h + 5, w, h, size, () => { Wood.S.toGround = !Wood.S.toGround; Book.Lute.Pluck(3); Changed(); });
            barrel = Quill.Button(Leaf, x, y + 2 * (h + 5), w, h, size, () => { if (Wood.Pour(Book.Chosen)) { Book.Lute.Pluck(8); Changed(); } });
        }

        /// <summary>The buttons that lie over the picture on an upright page.</summary>
        void PlaceTools(float y)
        {
            Quill.Place((RectTransform)pores.transform, Edge + 12, y, 214, 54);
            Quill.Place((RectTransform)leafTab.transform, Edge + 12 + (pores.gameObject.activeSelf ? 222 : 0), y, 214, 54);
        }

        void ShowSwitches(Wood w)
        {
            pores.gameObject.SetActive(w.Can(Power.Pores) && !w.Wary);
            pores.Choose(w.S.narrow ? "Pores are narrow" : "Pores are wide", w.S.narrow);
            bool shown = !Sheet.Tall || crafting && !reading && w.At(Book.Chosen, Book.ChosenUnder).Here;
            boughs.gameObject.SetActive(w.Can(Power.Cover) && shown);
            boughs.Choose(w.S.toGround ? "Cuts cover the soil" : "Cuts feed the trunk", w.S.toGround);
            barrel.gameObject.SetActive(w.Barrel && shown);
            barrel.Set(w.CanPour ? "Pour the barrel" : "Barrel is empty", w.CanPour);
        }

        void ShowCrafts(Wood w, Plant p, int at, bool under)
        {
            int n = 0, all = 0;
            foreach (int i in CraftOrder)
            {
                bool has = Has(w, i) && !(under && (i == Taps || i == Leans || i == Joins));
                crafts[i].Box.SetActive(has);
                if (has) all++;
            }
            foreach (int i in CraftOrder)
            {
                if (!crafts[i].Box.activeSelf) continue;
                if (Sheet.Tall) PlaceCraft(crafts[i], n++);
                else PlaceCraftWide(crafts[i], n++, Mathf.Min(165, 825f / all));
            }
            string For(int cost) => (Sheet.Tall ? "\nfor " : "for ") + (cost > 0 ? cost.ToString() : "nothing");
            string Said(string name, string words) => Sheet.Tall ? name + words : words.TrimStart();
            crafts[Taps].Words.text = p.tap ? "It draws up to " + Wood.TapDraws(p) + " water from the deep." : "It would draw " + Wood.TapDraws(p) + " water from the deep each day.";
            crafts[Taps].Do.Set(Said("A deep root", p.tap ? "\nis grown" : For(w.TapCost(p))), w.CanTap(at, under));
            int skin = w.SkinOf(p);
            crafts[Waxes].Words.text = p.wax || p.Kind.Nature == Nature.Hardy ? "No water goes out through its skin." : skin > 0 ? skin + " water a day goes out through its skin." : "It holds in the water where the air is dry.";
            crafts[Waxes].Do.Set(Said("A coat of wax", p.wax ? "\nis on it" : For(w.WaxCost(p))), w.CanWax(at, under));
            crafts[Turns].Words.text = p.shade ? "Made for shade: they burn half, and use " + Wood.ShadeMost + " rays." : "Made for full sun.";
            crafts[Turns].Do.Set(Said(p.shade ? "Leaves for sun" : "Leaves for shade", Sheet.Tall ? For(w.TurnCost(p)) : (p.shade ? "for sun, " : "for shade, ") + w.TurnCost(p)), w.CanTurn(at, under));
            crafts[Leans].Words.text = p.lean == 0 ? "To take light from above a lower neighbour." : "It leans to the " + (p.lean < 0 ? "left" : "right") + ", for more light.";
            crafts[Leans].Do.Choose(Sheet.Tall ? "Lean\nleft" : "left", p.lean < 0);
            crafts[Leans].Other.Choose(Sheet.Tall ? "Lean\nright" : "right", p.lean > 0);
            var place = w.S.places[at];
            bool full = place.rich >= Wood.Richest;
            crafts[Feeds].Words.text = full ? "The soil here is as rich as it can be." : "It feeds " + w.FedAt(at) + " leaves. A barrow feeds " + Wood.RichFeeds * Mathf.Min(Wood.BarrowHolds, Wood.Richest - place.rich) + " more.";
            crafts[Feeds].Do.Set(Said("Leaf mould", full ? "\nis enough" : For(w.BarrowCost)), w.CanFeed(at));
            crafts[Joins].Words.text = place.threads ? "They feed " + w.ThreadsGive + " of its leaves" + (w.Purse == 1 ? ", for nothing." : ", for " + Wood.ThreadsTake + " sugar a day.") : "They would feed " + w.ThreadsGive + " more of its leaves.";
            crafts[Joins].Do.Set(Said("The threads", place.threads ? "\nare joined" : For(w.JoinCost)), w.CanJoin(at, under));
            int leaves = w.LeavesOf(p), kept = Mathf.Min(p.store, leaves);
            bool never = p.Kind.Evergreen || p.Kind.Nature == Nature.Golden, hang = w.Season == Season.Autumn && w.InLeaf(p);
            crafts[Stores].Words.text = never ? "It has no need of a store." : hang ? "Call its leaves in first. What is in them fills the store." : w.Season == Season.Summer || w.Season == Season.Spring ? kept + " of its " + leaves + " leaves can open now." : "It can open " + kept + " of its " + leaves + " leaves in spring.";
            crafts[Stores].Do.Set(Said("Its store", never || hang ? "\nfills later" : kept >= leaves ? "\nis full" : For(w.StoreCost(p))), w.CanStore(at, under));
            crafts[Tends].Words.text = p.old ? "It stood here long before him." : p.tended ? "He saves for its next ring." : "He would save for its next ring.";
            crafts[Tends].Do.Choose(Sheet.Tall ? p.tended ? "The steward\nminds it" : "Give it to\nthe steward" : p.tended ? "he minds it" : "let him", p.tended);
        }

        /// <summary>Six cards need a little less room each than five.</summary>
        void PlaceCraftWide(CraftCard c, int n, float step)
        {
            float w = step - 3, on = w - 14;
            Quill.Place((RectTransform)c.Box.transform, 12 + n * step, 44, w, 150);
            Quill.Place(c.Name.rectTransform, 52, 6, w - 54, 54);
            c.Name.fontSize = w < 150 ? 15 : 19;
            c.Do.Size = w < 150 ? 16 : 18;
            Quill.Place(c.Words.rectTransform, 9, 60, w - 14, 46);
            float half = c.Other ? (on - 4) / 2 : on;
            Quill.Place((RectTransform)c.Do.transform, 7, 107, half, 37);
            if (c.Other) Quill.Place((RectTransform)c.Other.transform, 7 + half + 4, 107, half, 37);
        }

        // ---------- the nights of autumn ----------

        GameObject nights;
        Text nightWords;
        PlateButton call;

        void BindNights(int size)
        {
            var plaque = Quill.Picture(Leaf, "card", 0, 0, 770, 64, 14);
            nights = plaque.gameObject;
            nightWords = Quill.Write(plaque.transform, Quill.Roman, size, Quill.Ink, TextAnchor.MiddleLeft, 18, 0, 520, 63);
            nightWords.lineSpacing = 0.95f;
            call = Quill.Button(plaque.transform, 548, 9, 210, 45, size, Call);
        }

        void Call()
        {
            if (!Wood.Call()) return;
            Book.Lute.Leaf();
            Tell("The green goes home into the wood. This evening the leaves will fall, and the frost will find nothing.");
            Changed();
        }

        /// <summary>On the high frost, everything that is known of the coming nights stands beside the button that calls the leaves in.</summary>
        void ShowNights(Wood w, float below)
        {
            nights.SetActive(w.CanCall);
            if (!w.CanCall) return;
            string sky;
            if (w.Can(Power.Signs))
            {
                int first = 0;
                while (first < Wood.SignsShow && !w.FrostOn(w.S.day + first)) first++;
                sky = first == 0 ? Red("Frost comes tonight.") : first == 1 ? "No frost tonight, but " + Red("tomorrow night") + "." : first < Wood.SignsShow ? "Two nights without frost, and then it comes." : "There will be no frost for three nights.";
            }
            else
            {
                int tonight = w.FrostChanceTonight, next = w.DayOfSeason + 1 < Wood.SeasonDays ? w.FrostChance(Season.Autumn, w.DayOfSeason + 1) : 100;
                sky = tonight >= 100 ? Red("Frost comes tonight, for certain.") : "Frost comes in " + Red(tonight + " of 100") + " nights like this" + (next >= 100 ? ", and tomorrow for certain." : ", and in " + next + " like the next.");
            }
            nightWords.text = sky + " Called in, the trees keep what is in their leaves.";
            call.Set(Sheet.Tall ? "Call the\nleaves in" : "Call the leaves in", true);
            if (Sheet.Tall)
            {
                Quill.Place((RectTransform)nights.transform, 34, below, 652, 106);
                Quill.Place(nightWords.rectTransform, 18, 0, 456, 105);
                Quill.Place((RectTransform)call.transform, 480, 14, 160, 76);
            }
            else Quill.Place((RectTransform)nights.transform, 415, below, 770, 64);
        }

        void BindCraftsTall(float y)
        {
            craftTab = Quill.Button(Leaf, 0, 0, 100, 60, 24, () => { reading = false; crafting = true; Refresh(); });
            craftTab.Label.text = "Crafts";
            craftRow = Quill.Box(Leaf, "Crafts", Edge, y, Room, BelowH).gameObject;
            for (int i = 0; i < Crafts; i++)
            {
                var box = Quill.Box(craftRow.transform, CraftNames[i], 0, 0, CraftW, CraftH);
                var c = crafts[i] = new CraftCard { Box = box.gameObject };
                c.Words = Quill.Write(box, Quill.Italic, 16, Quill.FadedInk, TextAnchor.UpperLeft, 0, 0, 10, 10);
                c.Words.enabled = false; // the buttons say it all
                BindCraft(box, i, 0, 0, CraftW, CraftH, 24);
            }
            BindSwitches(Edge + 12, PictureY + 12, 214, 54, 23);
            leafTab = Quill.Button(Leaf, Edge + 12, PictureY + 12, 214, 54, 24, () => Book.OpenLeaf(Wood.At(Book.Chosen, Book.ChosenUnder).kind));
            Quill.Place((RectTransform)boughs.transform, Edge, y + BelowH - CraftH, CraftW, CraftH);
            Quill.Place((RectTransform)barrel.transform, Edge + CraftW + 7, y + BelowH - CraftH, CraftW, CraftH);
        }

        static float CraftW => (Room - 14) / 3;
        static float CraftH => (BelowH - 14) / 3;
        void PlaceCraft(CraftCard c, int n) => Quill.Place((RectTransform)c.Box.transform, n % 3 * (CraftW + 7), n / 3 * (CraftH + 7), CraftW, CraftH);
    }
}
