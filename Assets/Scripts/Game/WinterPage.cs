using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>Between years: spend seeds on lasting gifts, choose a kind of tree, and sow.</summary>
    public sealed class WinterPage : Page
    {
        const int WisePores = 6;

        sealed class Row
        {
            public Image Icon;
            public Text Name, Effect;
            public PlateButton Buy;
        }

        public int Chosen { get; private set; }
        readonly GameObject teaching, spending;
        readonly Row[] gifts = new Row[7], own = new Row[2];
        readonly PlateButton[] kinds = new PlateButton[5];
        readonly Text nature;
        readonly PlateButton sow;

        public WinterPage(Book book) : base(book, "WinterPage")
        {
            teaching = Quill.Box(Leaf, "Teaching", 0, 0, 1600, 900).gameObject;
            Quill.Write(teaching.transform, Quill.Uncial, 30, Quill.Rubric, TextAnchor.MiddleLeft, X, 146, W, 40, "How a Tree Is Grown");
            string[] art = { "icon_leaf", "icon_branch", "icon_root", "seed_pine", "icon_trunk" };
            string[] words =
            {
                "Leaves turn <color=#9C2620>light</color>, <color=#9C2620>air</color> and <color=#9C2620>water</color> into sugar. Whichever is scarcest sets the pace.",
                "Share the sugar among the parts of the tree by pressing the circles beside them.",
                "Open the pores to take in air. Narrow them when water runs low, for it escapes the same way.",
                "Grow through spring and summer. Then, before winter, turn the sugar into seeds.",
                "A year lasts about 11 minutes. Its seeds buy gifts that make every tree after it stronger.",
            };
            for (int i = 0; i < 5; i++)
            {
                var plate = Quill.Picture(teaching.transform, "plate", X, 194 + i * 88, W, 82, 8).transform;
                Quill.Picture(plate, art[i], 16, 16, 50, 50);
                Quill.Write(plate, Quill.Roman, 23, Quill.Ink, TextAnchor.MiddleLeft, 84, 4, W - 104, 74, words[i]);
            }

            spending = Quill.Box(Leaf, "Spending", 0, 0, 1600, 900).gameObject;
            var s = spending.transform;
            Quill.Write(s, Quill.Uncial, 26, Quill.Rubric, TextAnchor.MiddleLeft, X, 138, W, 34, "Gifts to Every Tree");
            for (int i = 0; i < 7; i++)
            {
                int g = i;
                gifts[i] = Bind(s, X, 174 + i * 43, W, () => { if (g == WisePores ? Grove.BuyWisePores() : Grove.BuyCommon(g)) Bought(); });
            }
            Quill.Write(s, Quill.Uncial, 26, Quill.Rubric, TextAnchor.MiddleLeft, X, 480, W, 34, "The Seed to Sow");
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                kinds[i] = Quill.Button(s, X + i * 128, 518, 122, 44, 22, () => { Chosen = k; Refresh(); });
            }
            var panel = Quill.Picture(s, "plate", X, 568, W, 160, 8).transform;
            nature = Quill.Write(panel, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleLeft, 14, 6, W - 28, 58);
            for (int i = 0; i < 2; i++)
            {
                int g = i;
                own[i] = Bind(panel, 6, 68 + i * 44, W - 12, () => { if (Grove.BuyKind(Chosen, g)) Bought(); });
            }
            Quill.Picture(Leaf, "margin_hare", X + 24, 728, 86, 86);
            Quill.Picture(Leaf, "margin_squirrel", X + W - 110, 728, 86, 86);
            sow = Quill.Button(Leaf, X + W / 2 - 190, 738, 380, 62, 28, Sow);
        }

        Row Bind(Transform parent, float x, float y, float w, UnityEngine.Events.UnityAction buy)
        {
            var row = new Row
            {
                Icon = Quill.Picture(parent, "gift_wise", x + 2, y + 1, 39, 39),
                Name = Quill.Write(parent, Quill.Roman, 22, Quill.Ink, TextAnchor.MiddleLeft, x + 48, y, 172, 40),
                Effect = Quill.Write(parent, Quill.Italic, 19, Quill.FadedInk, TextAnchor.MiddleLeft, x + 220, y, w - 342, 40),
                Buy = Quill.Button(parent, x + w - 118, y + 1, 114, 38, 20, buy),
            };
            row.Effect.lineSpacing = 0.8f;
            Quill.Fill(parent, new Color(0.3f, 0.18f, 0.08f, 0.22f), x, y + 41, w, 1.2f);
            return row;
        }

        void Bought()
        {
            Book.Game.Save();
            Refresh();
        }

        void Sow()
        {
            if (!Grove.S.kinds[Chosen].known)
            {
                if (!Grove.Learn(Chosen)) return;
                Bought();
                return;
            }
            Grove.Sow(Chosen, ForestGame.FreshSeed);
            if (Book.Game.Pace == 0) Book.Game.Pace = 1;
            Book.Game.Save();
            Book.Turn(Book.Ribbon.Tree);
        }

        public override void Opened() => Chosen = Grove.S.year.species;

        void Show(Row row, string art, string name, int level, string effect, bool full, int cost, bool open)
        {
            row.Icon.sprite = Quill.Art("gift_" + art);
            row.Name.text = name + (level > 0 ? "  " + Red(Scribe.Roman(level)) : "");
            row.Effect.text = effect;
            row.Buy.gameObject.SetActive(open);
            row.Buy.Set(full ? "Complete" : Seeds(cost), !full && Grove.S.seeds >= cost);
        }

        public override void Refresh()
        {
            var s = Grove.S;
            bool first = s.years == 0;
            teaching.SetActive(first);
            spending.SetActive(!first);
            if (first)
            {
                Book.Head("The Seed", "Here beginneth the book of the forest", "", "");
                sow.Set("Sow the pine seed", true);
                return;
            }
            Book.Head("Winter", "The forest sleepeth after year " + Scribe.Roman(s.years), s.seeds.ToString(), s.seeds == 1 ? "seed in the store" : "seeds in the store");
            for (int g = 0; g < Species.Common.Count; g++)
            {
                var gift = Species.Common[g];
                Show(gifts[g], gift.Id, gift.Name, s.gifts[g], gift.Effect, s.gifts[g] >= gift.Max, Grove.CommonCost(g), true);
            }
            Show(gifts[WisePores], "wise", "Wise Pores", 0, "The tree minds its own pores", s.wisePores, Grove.WisePoresCost, true);

            for (int i = 0; i < 5; i++)
            {
                bool seen = s.kinds[i].known || Grove.CanLearn(i);
                kinds[i].Choose(seen ? Species.All[i].Name : "Unwritten", Chosen == i);
                kinds[i].Label.color = s.kinds[i].known || Chosen == i ? Quill.Ink : Quill.FadedInk;
                kinds[i].Button.interactable = seen;
            }
            var kind = Species.All[Chosen];
            var state = s.kinds[Chosen];
            Quill.Balance(nature, kind.Nature);
            for (int g = 0; g < 2; g++)
                Show(own[g], kind.Gifts[g].Id, kind.Gifts[g].Name, state.gifts[g], kind.Gifts[g].Effect, state.gifts[g] >= kind.Gifts[g].Max, Grove.KindCost(Chosen, g), state.known);
            if (state.known) sow.Set("Sow the " + kind.Name, true);
            else sow.Set("Learn the " + kind.Name + " for " + Seeds(kind.SeedCost), s.seeds >= kind.SeedCost);
        }
    }
}
