using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>
    /// A page of true things about how trees and woods live, opened when the player meets the thing itself.
    /// These are written plainly, not in the book's old manner, because they are meant to teach.
    /// </summary>
    public sealed class Lesson
    {
        /// <summary>Its picture is lesson_ and this.</summary>
        public readonly string Id;
        public readonly string Title, Text;
        /// <summary>What to do with it in the game.</summary>
        public readonly string InPlay;
        public readonly Func<Wood, bool> Met;

        /// <summary>Black earth for reading one for the first time.</summary>
        public const int Reward = 2;

        Lesson(string id, string title, string text, string inPlay, Func<Wood, bool> met)
        {
            Id = id; Title = title; Text = text; InPlay = inPlay; Met = met;
        }

        static bool Any(Wood w, Func<Plant, bool> test)
        {
            foreach (var p in w.S.places) if (p.tree.Here && test(p.tree) || p.under.Here && test(p.under)) return true;
            return false;
        }

        static bool Some(Wood w, Short what)
        {
            for (int i = 0; i < w.S.places.Count; i++)
                if (w.S.places[i].tree.Here && w.TreeDeeds[i].Short == what || w.S.places[i].under.Here && w.UnderDeeds[i].Short == what) return true;
            return false;
        }

        public static readonly IReadOnlyList<Lesson> All = new[]
        {
            new Lesson("recipe", "The Recipe",
                "Photosynthesis means “putting together with light”. Using the energy in sunlight, a leaf turns six parts of carbon dioxide and six parts of water into one part of sugar, and gives off six parts of oxygen.\n\n6 CO₂ + 6 H₂O + light = C₆H₁₂O₆ + 6 O₂",
                "A ray of light and a drink of water make one sugar.",
                w => w.S.day >= 1 && w.S.made > 0),
            new Lesson("scarcest", "The Scarcest Thing Rules",
                "A plant can only work as fast as its scarcest supply allows. When water is short, more light changes nothing. When light is short, more water changes nothing. Scientists call this the law of limiting factors.",
                "Press a tree to see what it is short of, and grow that part first.",
                w => w.S.day >= 6 && Any(w, p => p.Growths >= 2)),
            new Lesson("shade", "Leaves in Each Other's Way",
                "Leaves high in the crown shade the ones below. Past a certain point, extra leaves catch almost no new light but still cost sugar to keep. Branches spread the leaves apart so that more of them see the sky.",
                "When a tree has more leaves than its branches can reach light for, grow branches.",
                w => Some(w, Short.Branches)),
            new Lesson("water", "Where the Water Goes",
                "More than nine tenths of the water a plant takes up passes straight through it and out of the leaves. This is called transpiration. As water leaves the top, it pulls more up from the roots through fine tubes in the wood.",
                "Roots draw the water, and the trunk stores some for dry days.",
                w => Some(w, Short.Water) || Some(w, Short.Roots)),
            new Lesson("night", "The Cost of Living",
                "Light makes sugar, but living burns it. By day and by night every living cell uses sugar to stay alive, which is called respiration. In forests, plants use up about half of the sugar they make this way.",
                "The greater a tree is, the more it burns each day. It must catch enough light to pay for itself.",
                w => w.BurntToday >= 3 && w.S.day > 14),
            new Lesson("autumn", "Autumn Colours",
                "As days shorten, many trees break down their chlorophyll and draw its nitrogen back in to use again. Yellow pigments that were hidden all summer then show through. Reds are often made fresh in the last weeks.",
                "Broad leaves stop work before autumn ends. Pine and yew keep working in the cold.",
                w => w.Season == Season.Autumn && w.DayOfSeason >= 2),
            new Lesson("storeys", "The Storeys of a Wood",
                "A wood is built in storeys: tall trees, small trees, bushes, and then ferns and flowers. Each takes some of the light and passes on the rest. In one study of oak and beech, about seven tenths of the light came through the bare crowns in spring. When the leaves were out, only about one part in six reached the ground.",
                "Plant beneath your trees, so that light which slips through one crown is caught by another.",
                w => { foreach (var p in w.S.places) if (p.tree.age >= Kind.Mature) return true; return false; }),
            new Lesson("pores", "Pores",
                "A leaf breathes through tiny pores called stomata. Two guard cells beside each pore swell to open it and slacken to close it. Open pores let carbon dioxide in, but they let water out as vapour. Every plant has to trade one for the other.",
                "In great heat the soil dries fast. Waxed leaves lose less water.",
                w => w.Now == Sky.Heat && w.S.day > 20),
            new Lesson("wood", "What Wood Is Made Of",
                "In the 1600s Jan van Helmont planted a 5 pound willow in 200 pounds of dry soil. After five years of watering, the tree weighed 169 pounds, yet the soil had lost only about 2 ounces. He decided the tree was made of water. We now know that most of its dry weight comes from carbon dioxide in the air.",
                "Everything your trees build is built out of sugar.",
                w => Any(w, p => p.parts[(int)Part.Trunk] >= 2)),
            new Lesson("frost", "Thirst in the Frost",
                "Roots cannot drink ice. When the ground freezes, very little water comes in, while sun and wind still draw it out of the leaves. Needles meet this with a thick coat of wax and pores that shut tight. Broad leaves have no such armour, which is one reason most broadleaved trees drop them before winter.",
                "In winter there is little light to share, and only evergreens catch it.",
                w => w.Season == Season.Winter && w.Year >= 1),
            new Lesson("green", "Why Leaves Are Green",
                "Chlorophyll is the pigment that catches light. It takes in mostly red and blue light and reflects much of the green, and that reflected green is what reaches your eye.",
                "Greener Leaves, written in the book, help every plant in every wood.",
                w => w.Year >= 1 && w.Season == Season.Summer),
            new Lesson("gap", "A Gap in the Roof",
                "In the shade of a closed wood, young trees may wait for many years and hardly grow. When a great tree falls, light pours through the gap, and the ones that waited race each other for the sky. Old woods are a patchwork of gaps of every age.",
                "A sapling can wait beneath a great tree. When that tree is felled, it takes its place in the light.",
                w => { for (int i = 0; i < w.S.places.Count; i++) if (w.Waits(i, true)) return true; return w.Year >= 3; }),
            new Lesson("threads", "Threads in the Soil",
                "Most forest trees live in partnership with fungi. Threads far finer than roots wrap the root tips and reach into places that roots cannot. The fungus brings water, nitrogen and phosphorus, and the tree pays with sugar.",
                "The Fungus lets every tree drink from any place, for a little sugar each day.",
                w => w.S.friends.Contains(Friend.Fungus) || w.Year >= 4),
            new Lesson("workshops", "Two Workshops",
                "The work happens inside chloroplasts, in two stages. First, light splits water and charges up small energy carriers. Then the Calvin cycle spends that energy to build sugar from carbon dioxide. The second stage does not use light directly, but it soon stops without the first.",
                "This is why a leaf needs light and water together.",
                w => w.S.made > 1500),
            new Lesson("oxygen", "The Gift of Oxygen",
                "The oxygen a leaf gives off comes from the water it splits, not from the carbon dioxide it takes in. Nearly all the oxygen in the air we breathe was made this way, by plants, algae and bacteria.",
                "Every part of sugar your wood makes sends out six parts of oxygen.",
                w => w.S.made > 5000),
            new Lesson("nitrogen", "The Tree That Feeds the Soil",
                "Leaves need nitrogen to make chlorophyll. The air is full of it, but plants cannot use it in that form. Alder roots carry small round nodules where bacteria turn nitrogen from the air into food for the tree. Its fallen leaves then feed everything around it.",
                "Plant an alder between your best trees.",
                w => Any(w, p => p.Kind.Nature == Nature.Nitrogen && p.age >= Kind.Young)),
            new Lesson("calling", "Calling the Leaves Home",
                "Before a leaf falls, the tree takes it apart and draws back what it can use again. On average it saves about six tenths of the nitrogen and phosphorus, and next spring's leaves are built with them. What is left feeds the worms and the soil.",
                "Birch leaves make the soil richer. In rich soil every plant makes more sugar.",
                w => w.Season == Season.Autumn && Any(w, p => !p.Kind.Evergreen && p.age >= Kind.Young)),
            new Lesson("deadwood", "Life in Dead Wood",
                "A fallen tree is not wasted. Fungi and beetles eat it, woodpeckers and owls nest in it, and seedlings root along its back. At least one in four of the species in a forest needs dead wood or old hollow trees at some time in its life.",
                "Old growth needs fallen wood. Fell a tree that has done its work.",
                w => { foreach (var p in w.S.places) if (p.logs > 0) return true; return false; }),
        };
    }
}
