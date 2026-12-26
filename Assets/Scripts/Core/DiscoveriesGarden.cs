namespace LiberSilvae
{
    /// <summary>The riddles of the sixth chapter. All of them look into the leaf, where light is caught in one workshop and sugar made in another.</summary>
    public sealed partial class Discovery
    {
        const int Mistybeds = 15, Whitewall = 16, Twoskies = 17;

        /// <summary>Shares out the ten hands of a kind. Whoever has no other trade bakes.</summary>
        static void Hire(Wood w, string kind, int green, int gold)
        {
            w.ShareOf(0); // makes room for the numbers
            int k = Kind.Find(kind);
            w.S.green[k] = green; w.S.gold[k] = gold; w.S.sharedOn[k] = 1;
        }

        static Discovery[] Garden() => new[]
        {
            new Discovery
            {
                Power = Power.Hands, Sky = Sky.Clear, Of = "The pine",
                Riddle = "The leaves are full of light, and hardly any sugar comes of it.",
                Scene = "The Attic and the Kitchen",
                Story = "The novice lays the reading stone on a leaf, and looks into a house. Ten hands live there. Up in the attic, beneath a roof of glass, eight of them catch the light and put it into jars. It is quick work, and the jars stand piled up to the rafters.\n\n"
                    + "But nobody can eat light. Bread is baked down in the kitchen, out of plain air, and every loaf uses up a jar. There are only two bakers there, and they are very tired.",
                Ask = "Eight of ten hands fill jars, and only two bake. Every evening twenty-nine jars are left over. What does this house need?",
                Healed = "A Warm Kitchen",
                Reason = "To catch light and to make sugar are two trades, and a leaf needs both of them, in the right measure. Now no jar is left over, and more than twice as much is baked.",
                Met = c => c.S.standing >= Mistybeds && (Any(c, Short.Kitchen) && c.Wood.S.day >= 3 || c.Wood.Year > 0),
                Bed = w => { On(w, Site.Mist); Plant(w, 0, "pine", 2, 24, 24, 24, 80); Hire(w, "pine", 8, 0); },
                Clues = new[] { See(Sign.Light, "{0} rays come through the mist each day."), See(Sign.Attic, "{0} hands fill jars with light."), See(Sign.Kitchen, "{0} hands use the jars up, and bake sugar."), See(Sign.Jars, "Every evening {0} full jars are left over.") },
                Hint = "There is light enough in the house. Who makes something of it?",
                Remedies = new[]
                {
                    new Remedy { Art = "try_bakers", Name = "More Bakers", Words = "Send three hands down from the attic into the kitchen.", Do = w => Hire(w, "pine", 5, 0), Seen = "Five caught the light and five baked, and in the evening every jar was empty." },
                    new Remedy { Art = "try_green", Name = "More in the Attic", Words = "Send one of the bakers up, to catch still more light.", Do = w => Hire(w, "pine", 9, 0), Seen = "Now the jars stood on the stairs as well, and one baker alone looked at them." },
                    new Remedy { Art = "wide_branches", Name = "Wider Boughs", Words = "Hold the leaves further apart, so that more light comes in.", Do = w => Add(w, Part.Branches, 12), Seen = "There was light enough already. What was missing were hands in the kitchen." },
                },
                Opens = "Now thou canst open the leaf of every kind of tree, and share out its ten hands between the attic and the kitchen. They can change their trade on one day in every season.",
                Art = "workshops", Title = "Two Workshops",
                Text = "A leaf makes sugar in two steps, in tiny green grains called chloroplasts. In the first step light is caught, water is split, and the energy goes into small carriers, which are the jars of this story. The oxygen from the water is left over and goes out through the pores.\n\n"
                    + "In the second step the carriers are used up to build sugar from carbon dioxide. This needs no light of its own, but without fresh carriers it soon stops. The builder is a protein called rubisco. It handles only a few pieces of carbon dioxide a second, so leaves are packed with it. "
                    + "Leaves in the shade put more into catching light, and leaves in the sun put more into building.",
            },
            new Discovery
            {
                Power = Power.Gold, Sky = Sky.Rain, Of = "The pine",
                Riddle = "The light on the floor of the wood is green. If leaves live on light, why do they leave this part of it over?",
                Scene = "The Balls on the Floor",
                Story = "Light looks white, but when it falls through the glass roof it breaks into balls of many colours. Six hands in green tunics reach for the red ones and the blue ones, and quarrel over them. The sea green ones they do not even look at.\n\n"
                    + "Those roll away between their feet, and out at the door. And so the whole house looks green from outside. Down in the kitchen four bakers wait with folded arms, for on a rainy day in the mist there are never jars enough.",
                Ask = "Six hands all reach for the same red and blue, and what is sea green rolls away unused. Four bakers wait for jars. Who could help?",
                Healed = "A Clean Floor",
                Reason = "The golden helpers pick up what the green hands leave, and pass it on to them. One golden hand and two green ones together fill as many jars as four green ones.",
                Met = c => c.S.standing >= Mistybeds && c.Can(Power.Hands) && (c.Wood.Year > 0 && c.Wood.DayOfYear >= 3 || c.Wood.S.sharedOn != null && System.Array.Exists(c.Wood.S.sharedOn, d => d > 0 && d + 5 < c.Wood.S.day)),
                Bed = w => { On(w, Site.Mist); Plant(w, 0, "pine", 2, 35, 27, 27, 80); Hire(w, "pine", 6, 0); },
                Clues = new[] { See(Sign.Light, "Only {0} rays come through the rain and the mist."), See(Sign.Attic, "{0} hands, and all want the red and the blue."), See(Sign.Golden, "There are none in this house."), See(Sign.Kitchen, "{0} hands could bake more than they have jars for.") },
                Hint = "Nobody can order more light. But some of it is lying on the floor.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_gold", Name = "Golden Helpers", Words = "Give two of the six a golden dress, and a basket for the sea green balls.", Do = w => Hire(w, "pine", 4, 2), Seen = "They picked up all that rolled about, and handed it on. In the evening the floor was clean." },
                    new Remedy { Art = "try_green", Name = "More Green Hands", Words = "Call two of the bakers up into the attic.", Do = w => Hire(w, "pine", 8, 0), Seen = "Eight now quarrelled over the red and the blue, and in the kitchen there were too few." },
                    MoreLeaves("Build more houses like this one.", "The same few rays now fell into more houses, and in each of them the same thing happened."),
                },
                Opens = "Now thou canst put golden hands into the attic. Beside each of them, two green hands fill twice as many jars.",
                Art = "green", Title = "Why Leaves Are Green",
                Text = "Sunlight is a mixture of all colours. The green in leaves, chlorophyll, takes mostly the red and the blue. More of the green light is thrown back or let through, and that is the light we see, and the light on the floor of a wood.\n\n"
                    + "Leaves have yellow and orange helpers as well, the carotenoids. They catch blue and blue green light and pass it on to the chlorophyll. All summer long the green hides them. In autumn, when the chlorophyll is taken apart, they come to light.",
            },
            new Discovery
            {
                Power = Power.Lime, Sky = Sky.Rain, Of = "The tree",
                Riddle = "Every hand has its place, and still the bakers wait. This house can hold no more.",
                Scene = "Ten Stools",
                Story = "It is a good house, small, with thick walls, built for bright weather. In it stand ten stools. Four belong to the green hands, two to the golden ones, and four to the bakers.\n\n"
                    + "Two more stand outside in the mist, with their caps in their hands. They would gladly work. But wherever they might sit down, somebody else would have to get up. Out here, where the sun never burns, who needs such thick walls?",
                Ask = "Four green hands, two golden ones and four bakers fill every stool, and there is work for two more. Which tree builds a larger house?",
                Healed = "Room for Twelve",
                Reason = "In dim light a leaf can be broad and thin. It costs little, and the light gets through to every corner. The lime spreads such leaves side by side, like tiles on a roof.",
                Met = c => c.S.standing >= Mistybeds && c.Can(Power.Gold) && c.Wood.Year > 0 && c.Wood.DayOfYear >= 12,
                Bed = w => { On(w, Site.Mist); Plant(w, 0, "pine", 2, 36, 27, 27, 80); Hire(w, "pine", 4, 2); Hire(w, "lime", 5, 2); },
                Clues = new[] { See(Sign.Light, "Only {0} rays come through the rain and the mist."), See(Sign.Attic, "{0} green hands sit there."), See(Sign.Golden, "{0} sit beside them."), See(Sign.Kitchen, "{0} bakers, and every stool in the house is taken.") },
                Hint = "It is not the tree that is too small, but the leaf.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_lime", Name = "A Lime Tree", Words = "It has broad thin leaves, with room for twelve.", Do = w => Plant(w, 0, "lime", 2, 36, 27, 27, 80), Seen = "The two outside put on their caps, came in, and sat down. Nobody had to get up." },
                    new Remedy { Art = "try_ring", Name = "A Thicker Trunk", Words = "A stronger tree, with one more ring.", Do = w => { Tree(w).parts[3]++; Tree(w).age++; }, Seen = "The tree stood firmer, and in every leaf there were still ten stools." },
                    MoreLeaves("Build more small houses, for more hands.", "Each new house had ten stools as well, and there was no more light for any of them."),
                },
                Opens = "Now limes can be sown. In each of their leaves twelve hands are at work.",
                Art = "lime", Title = "Broad and Thin",
                Text = "Leaves that grow in the shade are broader and thinner than leaves that grow in the sun, even on the same tree. A thin leaf is cheap, and hardly any part of it stays dark. In full sun it would dry out and burn.\n\n"
                    + "Limes put up with more shade than most trees, and live in thick woods among many others. They can grow more than a thousand years old, even when they are cut down to the stump, because they sprout again from below.",
            },
            new Discovery
            {
                Power = Power.Shield, Sky = Sky.Clear, Of = "The pine",
                Riddle = "The sun stands on the white wall, and the leaves are turning pale. Can there be too much light?",
                Scene = "Fire in the Attic",
                Story = "Since the garden wall was painted white, the light comes twice, once from the sky and once from the wall. Five hands in the attic fill jars as fast as they can. But five bakers cannot empty so many, and by noon there is no empty jar left in the house.\n\n"
                    + "And still the sun shines in. Where the light finds no jar, it falls on the wooden floor, and there it begins to smoke.",
                Ask = "Fifty-two rays a day strike into a house that has a use for half of them. Five green hands stand in the glare without any cover. What should be done with the rest of the light?",
                Healed = "Shields of Gold",
                Reason = "The golden hands have a second trade. When there is too much light, they hold up their shields, and send away what nobody can use as a little harmless warmth.",
                Met = c => c.S.standing >= Whitewall && c.Can(Power.Gold) && (System.Array.Exists(c.Wood.TreeDeeds, d => d.Scorched > 0) || c.Wood.Year > 0),
                Bed = w => { On(w, Site.Wall); Plant(w, 0, "pine", 2, 26, 30, 26, 80); Hire(w, "pine", 5, 0); },
                Clues = new[] { See(Sign.Glare, "{0} rays strike in each day, half from the sky and half from the wall."), See(Sign.Attic, "{0} hands stand in the glare."), See(Sign.Golden, "There are none, and nobody holds up a shield."), See(Sign.Kitchen, "{0} hands bake as much as they can."), See(Sign.Burnt, "It burns {0} sugar a day, much of it for new floorboards.") },
                Hint = "Nobody can put out the sun. But who says that all of it must come in?",
                Remedies = new[]
                {
                    new Remedy { Art = "try_shield", Name = "Golden Shields", Words = "Give two of the five a golden shield, to turn away what is too much.", Do = w => Hire(w, "pine", 3, 2), Seen = "What was too much flew back out through the roof as warmth. The floor stayed whole." },
                    new Remedy { Art = "try_green", Name = "Fill More Jars", Words = "Call two bakers up, before the light falls on the floor.", Do = w => Hire(w, "pine", 7, 0), Seen = "Now seven stood in the glare, and fewer were left to empty the jars." },
                    Water("Pour water on the floor, wherever it smokes.", "It hissed, and smoked again a moment later. The sun was still shining in."),
                },
                Opens = "Now golden hands also hold up shields. In glare, every green hand without cover burns a little sugar each day. One golden hand covers two green ones.",
                Art = "shield", Title = "Too Much Light",
                Text = "At noon a leaf in full sun catches more light than it can use, and light that nobody uses does harm. Even fast growing crops and weeds let about half of it go again at the brightest hour. Slow evergreens often let go of more than nine tenths. The yellow helpers turn it into harmless warmth.\n\n"
                    + "The green grains in the leaf can move as well. In dim light they lie side by side along the top of each cell. In glare they press themselves against its side walls.",
            },
            new Discovery
            {
                Power = Power.Maple, Sky = Sky.Cloud, Of = "The tree",
                Riddle = "Clouds drift over the garden. Each time that the light changes, the leaves notice it too late.",
                Scene = "The Bakers Who Fell Asleep",
                Story = "This house was made ready for the glare. Two green hands and a golden one are enough up there, and seven bakers stand in the kitchen.\n\n"
                    + "Then the clouds come. Now and again a jar comes down the ladder, and then for a long time none. One baker sits down, and soon all seven are asleep with their heads on the table. Upstairs three hands run about, and cannot be everywhere at once.",
                Ask = "Two green hands cannot fill jars for seven bakers when the sky is grey, and nobody here can do another's work. Which tree should stand where the light keeps changing?",
                Healed = "Wide Awake",
                Reason = "In the maple's leaf everybody has learnt both trades. When a cloud comes, the bakers climb up. When the sun breaks through, they climb down, and the oven is still warm.",
                Met = c => c.S.standing >= Whitewall && c.Can(Power.Shield) && c.Wood.Year > 0 && (c.Wood.Now == Sky.Cloud || c.Wood.Year > 1),
                Bed = w => { On(w, Site.Wall); Plant(w, 0, "pine", 2, 26, 30, 26, 80); Hire(w, "pine", 2, 1); },
                Clues = new[] { See(Sign.Light, "{0} rays a day come through the clouds, and no glare."), See(Sign.Attic, "{0} green hands fill jars."), See(Sign.Golden, "{0} helps them."), See(Sign.Kitchen, "{0} bakers sit there, and wait.") },
                Hint = "Tomorrow the sun may shine again. There is no share that is right for both days.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_maple", Name = "A Maple", Words = "In its leaves the hands change places by themselves.", Do = w => Plant(w, 0, "maple", 2, 26, 30, 26, 80), Seen = "Nobody slept. Hands went up and down the ladder all day, always to where they were needed." },
                    MoreLeaves("Build more houses, for more light.", "There was no more light under the clouds, and in every new house seven bakers slept."),
                    Water("Wake them up with a bucket of water.", "They were awake now, and wet. But that did not fill a single jar."),
                },
                Opens = "Now maples can be sown. Their hands change places by themselves every day, just as the light asks.",
                Art = "maple", Title = "A Fleck of Sun",
                Text = "On the floor of a wood light comes in flecks: a few bright minutes, and then shade again. A leaf that has been in the dark first has to wake up. Its builders start slowly, and its pores open slowly too, so a part of every short fleck is lost.\n\n"
                    + "Young sugar maples live in very deep shade. In one wood in North America, researchers found that for more than three quarters of the day hardly any light reached them. Without the short flecks of sun, they reckoned, the little trees would gain 5 to 10 per cent less.",
            },
            new Discovery
            {
                Power = Power.Make, Sky = Sky.Clear, Right = 2, Of = "The tree",
                Riddle = "One leaf is as thin as paper, and gone in half a year. Another is as thick as leather, and stays for three. Which of them is better?",
                Scene = "Two Shoemakers in One Lane",
                Story = "The first of them sews light shoes, a pair in an hour. They cost next to nothing, one can run in them like the wind, and in autumn they are thrown away. The other works for three weeks on a single pair of boots. They are heavy and dear, and whoever buys them wears them for years.\n\n"
                    + "Each of them thinks that the other is a fool. But both have a full shop, and both have bread on the table.",
                Ask = "Six bakers cannot keep up with all this light, and one more baker would help. How should this tree make its leaves: quickly and cheaply, or slowly and well?",
                Healed = "Both Shops Are Full",
                Reason = "A quick leaf earns much in a short time, and is let go before the winter. A lasting one earns a little less each day, but it works for years, and costs less to keep. Woods all over the world have room for both.",
                Met = c => c.S.standing >= Twoskies && c.Can(Power.Maple) && c.Wood.S.day >= 12,
                Bed = w => { On(w, Site.Court); Plant(w, 0, "pine", 2, 30, 30, 30, 80); Hire(w, "pine", 3, 1); Hire(w, "birch", 3, 1); w.S.places[1].water = 80; },
                Clues = new[] { See(Sign.Glare, "{0} rays strike in each day."), See(Sign.Attic, "{0} green hands fill more jars than are needed."), See(Sign.Kitchen, "{0} bakers cannot keep up."), See(Sign.Burnt, "It burns {0} sugar each day.") },
                Hint = "Two of these three will help.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_quick", Name = "Light Shoes", Words = "Thin leaves, quickly made, and thrown away in autumn.", Do = w => { w.Make = 0; Plant(w, 0, "birch", 2, 30, 30, 30, 80); }, Seen = "They were done in no time, and danced from morning till evening.",
                        Way = "From now on, one more hand is at work in every leaf that falls in autumn." },
                    new Remedy { Art = "try_tough", Name = "Good Boots", Words = "Thick leaves, slowly made, that last for years.", Do = w => w.Make = 1, Seen = "They walked slowly, and they walked on. Hardly anything had to be mended.",
                        Way = "From now on, one more hand is at work in every leaf that stays in winter, and trees that keep their leaves burn 2 less sugar." },
                    new Remedy { Art = "try_empty", Name = "Go Barefoot", Words = "No leaves at all. That costs nothing.", Do = w => Tree(w).size[0] = 0, Seen = "It cost nothing, and it brought nothing." },
                },
                Opens = "This is now the way of thy garden, and holds in every wood there.",
                Art = "thrift", Title = "Quick Leaves and Lasting Leaves",
                Text = "Researchers compared the leaves of 2,548 kinds of plants from all over the world, and found that nearly all of them lie along one line. At one end are thin leaves that are cheap to build, work fast and soon die. At the other are thick, tough leaves that work slowly and last for years.\n\n"
                    + "Neither end is the better one. Where food and light are plenty, the quick leaf wins, because it has paid for itself so soon. Where they are scarce, it is better to build something that lasts.",
            },
        };
    }
}
