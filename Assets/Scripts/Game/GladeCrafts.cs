using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>
    /// What a tree can be taught besides growing: a deep root, a coat of wax, leaves for shade, leaning, and the steward's care. Beside them
    /// are the switches that hold for the whole wood: the pores, what becomes of cut boughs, and the rain barrel.
    /// </summary>
    public sealed partial class GladePage
    {
        sealed class CraftCard
        {
            public GameObject Box;
            public Text Words;
            public PlateButton Do, Other;
        }

        const int Taps = 0, Waxes = 1, Turns = 2, Leans = 3, Tends = 4, Crafts = 5;
        static readonly string[] CraftNames = { "Deep Root", "Coat of Wax", "Its Leaves", "Lean Over", "The Steward" };
        static readonly string[] CraftArt = { "card_deep_roots", "card_waxed_leaves", "card_shade_leaves", "card_try_lean", "card_try_prune" };

        readonly CraftCard[] crafts = new CraftCard[Crafts];
        PlateButton craftTab, pores, boughs, barrel;
        /// <summary>Whether the crafts are shown rather than the parts of the tree.</summary>
        bool crafting;

        bool Has(Wood w, int craft) => craft == Taps ? w.Can(Power.Deep) : craft == Waxes ? w.Can(Power.Wax) : craft == Turns ? w.Can(Power.Shade) : craft == Leans ? w.Can(Power.Lean) : w.Steward;
        /// <summary>Whether there is anything to show there yet. On an upright page two of the switches lie there as well.</summary>
        bool Crafty(Wood w)
        {
            for (int c = 0; c < Crafts; c++) if (Has(w, c)) return true;
            return Sheet.Tall && (w.Can(Power.Cover) || w.Barrel);
        }

        void BindCrafts(Transform on)
        {
            craftTab = Quill.Button(on, 716, 6, 118, 34, 18, () => { crafting = !crafting; Refresh(); });
            craftRow = Quill.Box(on, "Crafts", 0, 0, 846, StripH).gameObject;
            for (int i = 0; i < Crafts; i++)
            {
                var plate = Quill.Picture(craftRow.transform, "plate", 0, 44, 162, 150, 8);
                var t = plate.transform;
                var c = crafts[i] = new CraftCard { Box = plate.gameObject };
                if (Quill.Has(CraftArt[i])) Quill.Picture(t, CraftArt[i], 7, 7, 42, 52).preserveAspect = true;
                Quill.Write(t, Quill.Uncial, 19, Quill.Ink, TextAnchor.MiddleLeft, 54, 6, 106, 54, CraftNames[i]).lineSpacing = 0.85f;
                c.Words = Quill.Write(t, Quill.Italic, 16, Quill.FadedInk, TextAnchor.UpperLeft, 9, 62, 148, 42);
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
                : craft == Leans ? Wood.Lean(at, under, Wood.At(at, under).lean == side ? 0 : side) : Wood.Tend(at, under);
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
            int n = 0;
            for (int i = 0; i < Crafts; i++)
            {
                var c = crafts[i];
                bool has = Has(w, i) && !(under && (i == Taps || i == Leans));
                c.Box.SetActive(has);
                if (!has) continue;
                if (Sheet.Tall) PlaceCraft(c, n);
                else Quill.Place((RectTransform)c.Box.transform, 12 + n * 165, 44, 162, 150);
                n++;
            }
            string For(int cost) => (Sheet.Tall ? "\nfor " : "for ") + cost;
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
            crafts[Tends].Words.text = p.tended ? "He grows what it lacks most." : "He would grow what it lacks most.";
            crafts[Tends].Do.Choose(Sheet.Tall ? p.tended ? "The steward\nminds it" : "Give it to\nthe steward" : p.tended ? "he minds it" : "let him", p.tended);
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
            Quill.Place((RectTransform)boughs.transform, Edge, y + BelowH - CraftH, CraftW, CraftH);
            Quill.Place((RectTransform)barrel.transform, Edge + CraftW + 7, y + BelowH - CraftH, CraftW, CraftH);
        }

        static float CraftW => (Room - 14) / 3;
        static float CraftH => (BelowH - 14) / 3;
        void PlaceCraft(CraftCard c, int n) => Quill.Place((RectTransform)c.Box.transform, n % 3 * (CraftW + 7), n / 3 * (CraftH + 7), CraftW, CraftH);
    }
}
