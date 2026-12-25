namespace LiberSilvae
{
    /// <summary>The riddles of the second chapter. All of them are about water: how it leaves a tree, and how a tree comes by it.</summary>
    public sealed partial class Discovery
    {
        const int Hillside = 3, Rockside = 4, Longsummer = 5; // how many woods stand when each ground of the hill is reached

        static void On(Wood w, Site site) => w.S.site = (int)site;
        static int Net(Deed d) => d.Made - d.Burnt;
        static readonly Clue Dry = See(Sign.Soil, "The soil is dry. Only {0} water comes each day.");

        static Discovery[] Hill() => new[]
        {
            new Discovery
            {
                Power = Power.Pores, Sky = Sky.Heat,
                Riddle = "The sun is bright, the roots are long, and by noon every leaf hangs limp.",
                Scene = "The House of Open Windows",
                Story = "Every leaf is a small house with windows in its floor. Through them comes the air that it makes its sugar from. Through the same windows, water goes out as steam.\n\n"
                    + "On this hill the wind is hot and dry. Sixteen windows stand wide open, and every sugar now costs two cups of water. Only nine cups come up in a day.",
                Ask = "Sixteen leaves stand wide open in the heat, and nine water a day is all there is. How can the tree make more of it?",
                Healed = "The Shutters Half Closed",
                Reason = "With its windows half closed, a leaf takes in less air, but it loses far less water. Each cup now makes twice the sugar. When the soil is wet again, the windows can be thrown open.",
                Met = c => c.S.standing >= Hillside && Any(c, Short.Water),
                Bed = w => { On(w, Site.Slope); Plant(w, 0, "pine", 1, 16, 18, 18, 0); },
                Clues = new[] { Sun, See(Sign.Leaves, "They can catch {0} rays, and all their pores stand wide open."), See(Sign.Thirst, "In this heat, one sugar costs 2 water."), Below, Dry },
                Hint = "There will be no more water. So less of it must be lost.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_narrow", Name = "Narrow Pores", Words = "Close every window by half.", Do = w => w.S.narrow = true, Seen = "Less air came in, and much less water went out. The same nine cups made twice the sugar." },
                    MoreRoots("Send more bearers down for water.", "The new roots found the soil as dry as the old ones had."),
                    MoreLeaves("Build more houses, with more windows.", "More windows shared the same nine cups, and all of them had to be fed."),
                },
                Opens = "Now thou canst set the pores of the whole wood, wide or narrow. Wide is best while the soil is wet, narrow when it is dry.",
                Art = "pores", Title = "Pores",
                Text = "A leaf breathes through tiny pores called stomata. Two guard cells beside each pore swell to open it and slacken to close it. Open pores let carbon dioxide in, but they let water out as vapour. Every plant has to trade one for the other.\n\n"
                    + "Hot, dry air pulls water out much faster. On such days many plants narrow their pores around noon. They make less sugar, but they get more of it from each drop.",
            },
            new Discovery
            {
                Power = Power.Cover, Sky = Sky.Heat,
                Riddle = "Water stood in the soil this morning. By evening it was gone, and no root had drunk it.",
                Scene = "The Pot Without a Lid",
                Story = "This hillside is a pot over the fire, and somebody has forgotten the lid. The sun beats down on the bare ground, and on a hot day fourteen cups go up as steam.\n\n"
                    + "The tree can draw no more than fourteen itself. So for every cup that it drinks, the sun drinks one as well.",
                Ask = "Fourteen cups a day go up from the bare ground, as many as the tree can draw. What will keep the water in the pot?",
                Healed = "The Lid on the Pot",
                Reason = "Leaves and cut boughs on the ground keep off the sun and the wind, so the water waits for the roots. In time the cover rots, and then it feeds them too.",
                Met = c => c.S.standing >= Hillside && c.Wood.Dried >= 8 && c.Wood.S.day >= 2 * Wood.SeasonDays,
                Bed = w => { On(w, Site.Slope); Plant(w, 0, "pine", 1, 14, 16, 14, 50); },
                Clues = new[] { Sun, Crown, Below, See(Sign.Dries, "The sun takes {0} water from the bare ground each day."), Damp },
                Hint = "The tree is not the only one who drinks here.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_cover", Name = "A Cover of Boughs", Words = "Lay cut boughs and leaves on the bare ground.", Do = w => w.S.places[0].cover = 60, Seen = "Under the boughs the earth stayed dark and cool, and the water lasted for days." },
                    new Remedy { Art = "try_empty", Name = "A Swept Floor", Words = "Carry off every leaf and twig.", Do = w => { }, Seen = "It looked neat, and the sun drank as much as before." },
                    MoreLeaves("Grow more leaves to use the water sooner.", "More leaves needed more water, and what was left dried up all the same."),
                },
                Opens = "Now what thou cuttest off can go into the trunk or onto the ground. The sun takes nothing from covered ground.",
                Art = "cover", Title = "The Blanket on the Ground",
                Text = "The floor of a wood is covered with fallen leaves, needles and twigs. This litter keeps sun and wind off the soil, so that less water is lost to the air. In one American study it saved more water than the shade of the trees did.\n\n"
                    + "Gardeners copy this when they spread mulch. And the blanket does not last. Fungi and worms take it apart, and what is left of it feeds the roots.",
            },
            new Discovery
            {
                Power = Power.Deep, Sky = Sky.Clear,
                Riddle = "It rained hard, and a day later the soil is as dry as it was.",
                Scene = "The Cellar Below the Cellar",
                Story = "Last night rain drummed on the roof, and the bearers ran down with their pails. But the cellar floor is cracked rock. The water had run straight through it, and only nine cups were left.\n\n"
                    + "Under this cellar lies another, deep and cold. A hundred and twenty cups stand there in the dark. The bearers can hear it drip, but every ladder they have ends too soon.",
                Ask = "The upper cellar gives nine cups a day to eighteen leaves. A hundred and twenty lie far below. How can the tree reach them?",
                Healed = "A Ladder to the Deep",
                Reason = "One root goes straight down, past all the dry stones, to where the rain has gone. It drinks there when the soil above has nothing to give.",
                Met = c => c.S.standing >= Rockside && Any(c, Short.Water),
                Bed = w => { On(w, Site.Rock); Plant(w, 0, "pine", 2, 18, 18, 18, 0); w.S.deep = 120; },
                Clues = new[] { Sun, Crown, Below, Dry, See(Sign.Deep, "Far below the rock lie {0} water.") },
                Hint = "There is water here. It is only a question of how far down.",
                Remedies = new[]
                {
                    new Remedy { Art = "deep_roots", Name = "One Deep Root", Words = "A single long ladder, straight down through the rock.", Do = w => Tree(w).tap = true, Seen = "It passed the dry stones, and came to the water that all the rains had left there." },
                    new Remedy { Art = "wide_roots", Name = "Roots All Around", Words = "Many short ladders, to every side.", Do = w => Add(w, Part.Roots, 18), Seen = "They ran far through the upper soil, and it was dry on every side." },
                    MoreLeaves("More leaves, to pull harder.", "They pulled at a soil that had nothing left to give."),
                },
                Opens = "Now a tree can send one root straight down. The deep water lies under the whole wood, all deep roots share it, and only rain fills it.",
                Art = "deep", Title = "The Long Way Down",
                Text = "Most roots lie near the surface, where the rain falls and the food is. But some go very far. In a review of plants from all over the world, the deepest roots were more than 70 metres down.\n\n"
                    + "How deep a root goes depends on where the water is. On dry hills it goes about as far as the rain sinks in. Where there is ground water within reach, it goes down to the edge of it, and stops there, because roots also need air.",
            },
            new Discovery
            {
                Power = Power.Juniper, Sky = Sky.Heat, Right = 2,
                Riddle = "No rain comes, and there is no more water to be found. How does a tree live through that?",
                Scene = "The Siege",
                Story = "The drought has laid siege to the town, and two captains quarrel about how to hold it.\n\n"
                    + "The first would shut the gates. Little is lost that way, but little comes in, and the town lives on its stores. The second would keep them open, and bring in bread through the enemy's lines. That feeds everyone, until the day a wall breaks.",
                Ask = "Nine water a day for twenty leaves, and no rain in sight. Both captains have won sieges. Which one wouldst thou follow?",
                Healed = "The Siege Is Lifted",
                Reason = "Both ways are found on dry hills. The pine shuts its pores early and waits. The juniper keeps them open and pulls hard on the dry soil. Each of them has outlived droughts that killed the other.",
                Met = c => c.S.standing >= Rockside && c.Wood.S.day > Wood.YearDays && (Any(c, Short.Water) || Any(c, Short.Air) || c.Wood.Year > 2),
                Bed = w => { On(w, Site.Drought); Plant(w, 0, "pine", 2, 20, 20, 20, 0); },
                Clues = new[] { Sun, Crown, See(Sign.Thirst, "In this heat, one sugar costs a pine 2 water."), Below, Dry },
                Hint = "Two of these three will help.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_narrow", Name = "Shut the Gates", Words = "The pine narrows its pores, and waits.", Do = w => w.S.narrow = true, Seen = "Little came in, but little was lost. The pine held out.",
                        Way = "From now on a pine burns no sugar while its pores are narrow." },
                    new Remedy { Art = "try_juniper", Name = "Hold Them Open", Words = "Set a juniper here, which wrings water from dry soil.", Do = w => { Plant(w, 0, "juniper", 2, 20, 20, 20, 0); }, Seen = "It drew water where the pine had found none, and it never stopped working.",
                        Way = "From now on every juniper is young, not a sapling, from the day thou sowest it." },
                    new Remedy { Art = "many_leaves", Name = "A Larger Garrison", Words = "More leaves on the walls.", Do = w => Add(w, Part.Leaves, 10), Seen = "There were more mouths in the town, and no more bread." },
                },
                Opens = "Now junipers can be sown.",
                Art = "siege", Title = "Two Ways Through a Drought",
                Text = "On dry hills in the American Southwest, piñon pine and juniper grow side by side and meet drought in opposite ways. The pine shuts its pores early. This keeps the threads of water in its wood from breaking, but it stops making sugar and lives on its stores. "
                    + "The juniper keeps its pores open much longer, at the risk that its water pipes fail.\n\nResearchers kept rain off both kinds for years. About four in five of the pines died, and about one in four of the junipers died or lost most of its crown.",
            },
            new Discovery
            {
                Power = Power.Wax, Sky = Sky.Heat,
                Riddle = "The pores are narrow and the ground is covered, and still water goes missing.",
                Scene = "The Sweating Barrels",
                Story = "The cellarer has driven in every plug and put the lids on. Still the barrels are lighter each morning. The staves are thin, and the damp goes out through the wood itself.\n\n"
                    + "Thirty leaves hang in the heat with their pores all but shut. Even so, twelve cups a day pass through their skins, and nothing is baked with them.",
                Ask = "Thirty leaves have narrowed their pores, yet twelve water a day still goes out through their skins. What will hold it in?",
                Healed = "Every Barrel Sealed",
                Reason = "A coat of wax holds the water in, by day and by night. Now a leaf loses water only when it opens its pores, and gets something for it.",
                Met = c => c.S.standing >= Longsummer && c.Wood.Skin >= 6,
                Bed = w => { On(w, Site.Drought); Plant(w, 0, "pine", 2, 30, 30, 20, 50); w.S.narrow = true; w.S.places[0].cover = 60; },
                Clues = new[] { Sun, See(Sign.Leaves, "They can catch {0} rays. Their pores are narrow already."), See(Sign.Skin, "{0} water a day goes out through their skin."), Below, Damp },
                Hint = "It does not go through the pores, and it does not go through the ground.",
                Remedies = new[]
                {
                    new Remedy { Art = "waxed_leaves", Name = "A Coat of Wax", Words = "Seal the staves with wax.", Do = w => Tree(w).wax = true, Seen = "The leaves shone, and the water stayed where it was until it was wanted." },
                    MoreRoots("Bring up more barrels from below.", "More was drawn up, and it went out through the skins as before."),
                    MoreLeaves("Hang up more leaves to share the loss.", "Every new leaf had a skin of its own, and lost water through it."),
                },
                Opens = "Now a tree can be given a coat of wax. Then no water goes out through the skin of its leaves.",
                Art = "wax", Title = "The Coat of a Leaf",
                Text = "A leaf is covered by a thin skin called the cuticle. The waxes in it do nearly all the work of holding water in. They are what makes holly and ivy shine, and water roll off a cabbage leaf.\n\n"
                    + "When a plant shuts its pores in a drought, this skin is all that stands between the wet leaf and the dry air. How long the plant can hold out then depends on how little the skin lets through.",
            },
            new Discovery
            {
                Power = Power.Nurse, Sky = Sky.Heat, Of = "The sapling",
                Riddle = "A hundred seeds come up on the bare hill each spring. By autumn nearly all of them are burnt.",
                Scene = "The Child in the Sun",
                Story = "A child has been set down alone in the middle of the hill, at noon, in the hottest week of the year. It is not hungry, and there is water by its side. But there is no shade anywhere, and it can only shut its eyes and wait for evening.\n\n"
                    + "Foresters used to clear away every bush before they planted, so that nothing would steal from the young trees.",
                Ask = "This sapling has light, water and roots, and on hot days it makes nothing at all. What does it want?",
                Healed = "Under the Nurse's Cloak",
                Reason = "A grown neighbour takes a little light and a little water. Here, its shade is worth more than both. Where life is hard, a sapling needs a nurse more than it needs room.",
                Met = c => c.S.standing >= Longsummer && (Any(c, Short.Shelter) || c.Wood.Year > 1),
                Bed = w => { On(w, Site.Drought); w.S.places[0].cover = 60; Plant(w, 0, "pine", 0, 8, 10, 8, 60); },
                Weighs = w => w.TreeDeeds[0].Made,
                Clues = new[] { See(Sign.Light, "{0} rays beat down on it, with no shade anywhere."), Crown, Below, Damp },
                Hint = "It has everything it could ask for, and too much of one thing.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_juniper", Name = "A Grown Neighbour", Words = "Let an old juniper stand beside it.", Do = w => Plant(w, 1, "juniper", 2, 14, 14, 14, 60), Seen = "In the juniper's shade it kept its leaves open all day, even in the heat." },
                    new Remedy { Art = "try_empty", Name = "A Bare Hill", Words = "Clear away every bush, so nothing steals from it.", Do = w => { }, Seen = "Nobody stole from it, and nobody shaded it. It made nothing at all." },
                    Water("Give it more to drink.", "The soil was wet already, and the leaves burnt all the same."),
                },
                Opens = "Saplings beside a grown tree now grow for half the sugar. And a thrush has brought the seeds of the rowan.",
                Art = "nurse", Title = "The Nurse",
                Text = "In the mountains of southern Spain, researchers planted young Scots pines on open ground and under sage bushes. After two summers, 55 of every 100 were alive under the bushes, and 22 of every 100 in the open.\n\n"
                    + "In a gentle place, neighbours mostly compete. In a harsh one, a little shade can be worth more than it costs. Birds help too: a thrush eats rowan berries, and drops the seeds where it perches, often under another tree.",
            },
        };
    }
}
