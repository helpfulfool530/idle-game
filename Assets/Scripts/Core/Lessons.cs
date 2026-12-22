using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>
    /// A page of true things about how trees live, opened when the player meets the thing itself.
    /// These are written plainly, not in the book's old manner, because they are meant to teach.
    /// </summary>
    public sealed class Lesson
    {
        /// <summary>Its picture is lesson_ and this.</summary>
        public readonly string Id;
        public readonly string Title, Text;
        /// <summary>What to do with it in the game.</summary>
        public readonly string InPlay;
        public readonly Func<TreeYear, bool> Met;
        /// <summary>Years to finish before it can open. The first year keeps to what the player needs.</summary>
        public readonly int AfterYears;

        Lesson(string id, string title, string text, string inPlay, Func<TreeYear, bool> met, int afterYears = 0)
        {
            Id = id; Title = title; Text = text; InPlay = inPlay; Met = met; AfterYears = afterYears;
        }

        public static readonly IReadOnlyList<Lesson> All = new[]
        {
            new Lesson("recipe", "The Recipe",
                "Photosynthesis means “putting together with light”. Using the energy in sunlight, a leaf turns six parts of carbon dioxide and six parts of water into one part of sugar, and gives off six parts of oxygen.\n\n6 CO₂ + 6 H₂O + light = C₆H₁₂O₆ + 6 O₂",
                "Leaves bring light, pores bring carbon dioxide, and roots bring water. Sugar needs all three.",
                y => y.S.time > 3),
            new Lesson("scarcest", "The Scarcest Thing Rules",
                "A leaf can only work as fast as its scarcest supply allows. When light is strong but carbon dioxide is short, more light changes nothing. Scientists call this the law of limiting factors.",
                "Compare the Light and Air bars. The shorter one sets how much sugar is made.",
                y => y.S.time > 11 && y.Holding == Limit.Air),
            new Lesson("green", "Why Leaves Are Green",
                "Chlorophyll is the pigment that catches light. It takes in mostly red and blue light and reflects much of the green, and that reflected green is what reaches your eye.",
                "The gift of Chlorophyll helps every leaf catch more light.",
                y => y.S.time > 19, 1),
            new Lesson("night", "Night",
                "Without light, photosynthesis stops. The living cells do not. By day and by night they burn sugar to stay alive, which is called respiration. In forests, plants use up about half of the sugar they make this way.",
                "A bigger tree burns more each second. Growth that does not pay its way will slow you down.",
                y => y.S.time > 15 && y.Holding == Limit.Night),
            new Lesson("pores", "Pores",
                "A leaf breathes through tiny pores called stomata. Two guard cells beside each pore swell to open it and slacken to close it. Open pores let carbon dioxide in, but they let water out as vapour. Every plant has to trade one for the other.",
                "Open the pores on cool or rainy days. Narrow them in great heat, or when the trunk runs low.",
                y => y.S.time > 36),
            new Lesson("shade", "Leaves in Each Other's Way",
                "Leaves high in the crown shade the ones below. Past a certain point, extra leaves catch almost no new light but still cost sugar to keep. Branches spread the leaves apart so that more of them see the sky.",
                "When shading is high, grow branches before more leaves.",
                y => y.S.time > 60 && y.Shade > 0.27),
            new Lesson("water", "Where the Water Goes",
                "More than nine tenths of the water a plant takes up passes straight through it and out of the leaves. This is called transpiration. As water leaves the top, it pulls more up from the roots through fine tubes in the wood.",
                "Roots find the water, and the trunk carries and stores it. Either one can be the narrow place.",
                y => y.S.water < 0.55 * y.Tank && y.S.time > 60),
            new Lesson("wood", "What Wood Is Made Of",
                "In the 1600s Jan van Helmont planted a 5 pound willow in 200 pounds of dry soil. After five years of watering, the tree weighed 169 pounds, yet the soil had lost only about 2 ounces. He decided the tree was made of water. We now know that most of its dry weight comes from carbon dioxide in the air.",
                "Everything your tree builds is built out of sugar.",
                y => y.Total > 24, 1),
            new Lesson("workshops", "Two Workshops",
                "The work happens inside chloroplasts, in two stages. First, light splits water and charges up small energy carriers. Then the Calvin cycle spends that energy to build sugar from carbon dioxide. The second stage does not use light directly, but it soon stops without the first.",
                "This is why light and air must keep pace with one another.",
                y => y.Year > 0.36, 1),
            new Lesson("oxygen", "The Gift of Oxygen",
                "The oxygen a leaf gives off comes from the water it splits, not from the carbon dioxide it takes in. Nearly all the oxygen in the air we breathe was made this way, by plants, algae and bacteria.",
                "Every part of sugar your tree makes sends out six parts of oxygen.",
                y => y.Year > 0.5, 1),
            new Lesson("seeds", "Seeds or Wood",
                "Sugar spent on seeds cannot be spent on growing. A tree that seeds too early stays small, and one that waits too long leaves few young. Many trees grow in spring and early summer, then fill their seeds later in the year.",
                "Grow first, then turn the sugar to seeds before the light fails.",
                y => y.Year > 0.56),
            new Lesson("frost", "Thirst in the Frost",
                "Roots cannot drink ice. When the ground freezes, very little water comes in, while sun and wind still draw it out of the leaves. Needles meet this with a thick coat of wax and pores that shut tight. Broad leaves have no such armour, which is one reason most broadleaved trees drop them before winter.",
                "In a frost, watch the water. If it will not last the day, narrow the pores until it thaws.",
                y => y.Now == Weather.Frost && y.SunHeight > 0),
            new Lesson("weather", "Weather for Seeds",
                "The scales of a pine cone bend as they dry. In damp air the cone shuts, and in dry air it opens and lets its winged seeds go, so they travel on the days when the wind can carry them furthest. The cone does this even after it is dead. Yews trust to birds instead, which eat the red cup and carry off the seed.",
                "In autumn, open the cones or feed the birds on a dry day, and best of all in a great wind. Rain spoils it.",
                y => !y.Broadleaf && y.Year > 0.67),
            new Lesson("autumn", "Autumn Colours",
                "As days shorten, many trees break down their chlorophyll and draw its nitrogen back in to use again. Yellow pigments that were hidden all summer then show through. Reds are often made fresh in the last weeks.",
                "Light and warmth are fading. Evergreens such as pine and yew keep working in the cold.",
                y => y.Year > 0.7 && y.Broadleaf, 1),
            new Lesson("calling", "Calling the Leaves Home",
                "Before a leaf falls, the tree takes it apart and draws back what it can use again. On average it saves about six tenths of the nitrogen and phosphorus, and next spring's leaves are built with them. Then a layer of cells seals the place it grew from.",
                "In autumn a broadleaved tree can call its leaves home for more seeds. Do it before the frost takes them.",
                y => y.Broadleaf && y.Year > 0.67, 1),
        };
    }
}
