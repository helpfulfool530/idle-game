namespace LiberSilvae
{
    /// <summary>The riddles of the third chapter. All of them are about light: who has it, who does without, and who inherits it.</summary>
    public sealed partial class Discovery
    {
        const int Oldroof = 6, Narrowcleft = 7, Hollow = 8;

        static void Beneath(Wood w, string kind, int rings, int leaves, int branches, int roots)
        {
            var home = w.S.places[0];
            var above = home.tree;
            home.tree = new Plant();
            Plant(w, 0, kind, rings, leaves, branches, roots, home.water);
            home.under = home.tree;
            home.tree = above;
        }
        static Plant Low(Wood w) => w.S.places[0].under;

        static bool Somewhere(Codex c, System.Func<Wood, int, bool> test)
        {
            for (int i = 0; i < c.Wood.S.places.Count; i++) if (test(c.Wood, i)) return true;
            return false;
        }

        static readonly Clue Dim = See(Sign.Floor, "Only {0} rays come down to it through the crown above.");

        static Discovery[] Valley() => new[]
        {
            new Discovery
            {
                Power = Power.Beneath, Sky = Sky.Clear,
                Riddle = "The great tree is as wide as it can be, and still light falls through it to the ground.",
                Scene = "Crumbs from the High Table",
                Story = "The great folk sit at the high table with their backs to the hall. They eat what they can. But at every meal, ten crumbs of light slip through their fingers and fall to the floor.\n\n"
                    + "There they lie. Nobody sits down there. The great folk will not stoop, and longer arms would not help them, for the crumbs fall through all the same.",
                Ask = "Ten rays a day slip through this crown and reach the bare floor. Who could live on them?",
                Healed = "A Lower Table",
                Reason = "What is a crumb at the high table is a meal at the low one. A wood is a house of many storeys, and each of them lives on the light that the one above lets fall.",
                Met = c => c.S.standing >= Oldroof && Somewhere(c, (w, i) => w.S.places[i].tree.Here && w.S.places[i].tree.age >= Kind.Young && w.Ground[i] >= 5),
                Bed = w => { On(w, Site.Roof); Plant(w, 0, "birch", 2, 30, 30, 30, 90); },
                Clues = new[] { See(Sign.Light, "{0} rays a day are caught by the crown."), See(Sign.Leaves, "It could catch {0}, more than there are."), See(Sign.Floor, "10 more slip through, and reach the ground."), Below, Damp },
                Hint = "This tree cannot use them. Somebody smaller might.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_hazel", Name = "A Hazel Beneath", Words = "Set a low table, for one who is glad of crumbs.", Do = w => Beneath(w, "hazel", 1, 9, 10, 8), Seen = "The hazel spread its leaves under the birch, and lived well on what the birch let fall." },
                    MoreLeaves("More hands at the high table.", "They could not catch what slips through every crown, and they had to be fed."),
                    new Remedy { Art = "wide_branches", Name = "Wider Branches", Words = "Longer arms for the great folk.", Do = w => Add(w, Part.Branches, 12), Seen = "The arms grew longer, and the crumbs fell through them as before." },
                },
                Opens = "Now a second plant can grow beneath a tree, and the hazel is at home there. Other kinds can wait there, but not grow up.",
                Art = "storeys2", Title = "The Storeys of a Wood",
                Text = "A wood is built in storeys: tall trees, small trees, bushes, and then ferns and flowers. Each takes some of the light and passes on the rest. In one study of oak and beech, about seven tenths of the light came through the bare crowns in spring. When the leaves were out, only about one part in six reached the ground.\n\n"
                    + "The plants below are not weak. They are made for living on little.",
            },
            new Discovery
            {
                Power = Power.Shade, Sky = Sky.Clear, Small = true, Of = "The hazel",
                Riddle = "The plant beneath the tree has good thick leaves, and hardly lives.",
                Scene = "Great Ovens in a Small Kitchen",
                Story = "Below the stairs is a small kitchen with twelve great ovens, built for the baker of a king. They could bake for a whole town. But only six measures of flour come down in a day.\n\n"
                    + "A great oven must be kept hot whether there is much to bake or little. So the ovens eat firewood from morning to night, for six small loaves.",
                Ask = "Twelve thick leaves, made for full sun, share six rays a day. What would suit this kitchen better?",
                Healed = "Small Ovens, Well Used",
                Reason = "Leaves made for shade are thin and broad. They cost little to keep, and make the most of weak light. In full sun they would be no use, for they cannot work faster when more light comes.",
                Met = c => c.S.standing >= Oldroof && Somewhere(c, (w, i) => w.S.places[i].under.Here && w.UnderDeeds[i].Short == Short.Light),
                Bed = w => { On(w, Site.Roof); Plant(w, 0, "pine", 2, 28, 30, 28, 90); Beneath(w, "hazel", 1, 12, 12, 12); },
                Weighs = w => Net(w.UnderDeeds[0]),
                Clues = new[] { Dim, See(Sign.Leaves, "There are {0}, small and thick, made for full sun."), See(Sign.Branches, "They could hold {0} leaves out to the light."), Below, Damp },
                Hint = "There will be no more light down here. So the leaves must suit the light.",
                Remedies = new[]
                {
                    new Remedy { Art = "shade_leaves", Name = "Shade Leaves", Words = "Thin broad leaves, that cost little and waste nothing.", Do = w => Low(w).shade = true, Seen = "The new leaves were thin as parchment, and made more of every ray." },
                    new Remedy { Art = "many_leaves", Name = "More Leaves", Words = "Six more great ovens for the kitchen.", Do = w => Low(w).size[0] += 6, Seen = "No more flour came down the stairs, and there were more ovens to heat." },
                    new Remedy { Art = "wide_branches", Name = "Wider Branches", Words = "A longer kitchen, so that no oven stands in another's way.", Do = w => Low(w).size[1] += 10, Seen = "Not one of them stood in another's way before. It was flour they wanted." },
                },
                Opens = "Now a plant can wear leaves made for shade. They burn half as much, and make more of the first 10 rays, but can use no more than 14.",
                Art = "sunshade", Title = "Leaves for Sun, Leaves for Shade",
                Text = "One beech tree carries two sorts of leaves. Those at the top, in full sun, are small and thick. Those in the shade below are broad and thin.\n\n"
                    + "A thick leaf can make a great deal of sugar, but it burns a great deal just to stay alive. A thin one burns little, so it still earns something in light that would starve the other. In strong light it soon reaches its limit. Neither is better. Each is right for its place.",
            },
            new Discovery
            {
                Power = Power.Lean, Sky = Sky.Clear,
                Riddle = "The tree stands in the shadow of the cliff, and next to it the sun falls on empty ground.",
                Scene = "The Desk and the Window",
                Story = "This scribe was given a desk in the darkest corner, against the cold wall. Only ten rays a day reach his page. Yet the hall has a window, a few steps to the side, and the sun falls through it on the bare floor where nobody sits.\n\n"
                    + "He has asked for more pens and for a wider desk. Nobody has told him that he may move his chair.",
                Ask = "Ten rays a day reach these twenty leaves, and next door many more fall on empty ground. What should the tree do?",
                Healed = "The Chair by the Window",
                Reason = "A tree cannot walk, but it can grow. It leans, year by year, to the side where the light is, and holds its leaves out over the empty ground.",
                Met = c => c.S.standing >= Narrowcleft && (c.Wood.S.day > Wood.YearDays && Any(c, Short.Light) || c.Wood.Year > 2),
                Bed = w => { On(w, Site.Cleft); Plant(w, 0, "pine", 1, 20, 21, 20, 80); Tree(w).parts[3] = 2; },
                Clues = new[] { See(Sign.Light, "In the shadow of the cliff only {0} rays reach them."), Crown, See(Sign.Beside, "Next door, {0} rays fall on empty ground."), Below, Damp },
                Hint = "The light will not come to the tree.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_lean", Name = "Lean Over", Words = "Move the chair to where the light falls.", Do = w => Tree(w).lean = 1, Seen = "The trunk bent slowly to the side, and its crown came out into the sun." },
                    MoreLeaves("More pens for the scribe.", "They all sat in the same dark corner."),
                    MoreRoots("A longer lead for his inkwell.", "There was ink enough already. It was light he lacked."),
                },
                Opens = "Now a tree can lean to one side. It takes light from above that neighbour, if the neighbour is lower, and none from the other side.",
                Art = "lean", Title = "Growing Towards the Light",
                Text = "When light comes from one side, a growth hormone called auxin gathers on the side that is in shade. The cells there grow longer, and so the stem bends towards the light.\n\n"
                    + "Whole trees do it too. On steep wooded slopes most trunks lean downhill, because the neighbours uphill stand in their light. Researchers think that this is not the pull of the earth, but the trees' own answer to where the light is.",
            },
            new Discovery
            {
                Power = Power.Gap, Sky = Sky.Clear, Small = true, Of = "The small tree",
                Riddle = "A small tree has stood under the great one for years, and grown no taller than a child.",
                Scene = "The Heir in the Dark Hall",
                Story = "The old king has sat on his throne for longer than anyone remembers, and under it sits the heir. He is fifty years old and has never been outside. Six rays a day are his whole portion.\n\n"
                    + "He is not ill. He has roots enough, and leaves for more than twice the light. He is waiting for something, and he does not say what.",
                Ask = "Fourteen leaves live on six rays a day. The small tree is healthy, and has not grown for fifty years. What is it waiting for?",
                Healed = "The King Is Dead, Long Live the King",
                Reason = "When a great tree falls, light pours in through the gap. What has waited in its shade has roots and wood already, and is far ahead of any seed.",
                Met = c => c.S.standing >= Narrowcleft && (Somewhere(c, (w, i) => w.Waits(i, true)) || c.Wood.Year > 3),
                Bed = w => { On(w, Site.Roof); Plant(w, 0, "pine", 4, 30, 30, 30, 90); Beneath(w, "birch", 1, 14, 16, 14); },
                Weighs = w => Net(w.S.places[0].under.Here ? w.UnderDeeds[0] : w.TreeDeeds[0]),
                Clues = new[] { Dim, Crown, See(Sign.Branches, "They can hold {0} leaves out to the light."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "try_fell", Name = "Let the King Fall", Words = "Fell the great tree that stands above it.", Do = w => { w.S.day = Wood.SeasonDays; w.Fell(0, false); }, Seen = "Light came down like water, and the small tree drank it with every leaf." },
                    new Remedy { Art = "many_leaves", Name = "More Leaves", Words = "A longer cloak for the heir.", Do = w => Low(w).size[0] += 8, Seen = "They hung in the dark with the others." },
                    new Remedy { Art = "deep_roots", Name = "Longer Roots", Words = "Better shoes for the heir.", Do = w => Low(w).size[2] += 12, Seen = "It had water enough already. Water makes no sugar in the dark." },
                },
                Opens = "Now, when the tree above it falls, a tree that has waited grows for half the sugar for a whole year.",
                Art = "gap", Title = "A Gap in the Roof",
                Text = "In the shade of a closed wood, young trees may wait for many years and hardly grow. When a great tree falls, light pours through the gap, and the ones that waited race each other for the sky.\n\n"
                    + "Beech is a master of waiting. In an old beech forest in the Ukrainian Carpathians, researchers reckon that a young beech stands in the shade for about 65 years before its first gap opens. Old woods are a patchwork of gaps of every age.",
            },
            new Discovery
            {
                Power = Power.Raise, Sky = Sky.Clear, Small = true, Of = "The hazel",
                Riddle = "Below the great tree it is so dark that even the hazel starves.",
                Scene = "The Low Curtains",
                Story = "In this hall the curtains hang down to the floor. The lord of the house sits high above them, in full light. Down here the servants feel their way along the walls.\n\n"
                    + "Nobody drew these curtains to be cruel. They were hung when the lord was small, and he has long grown past them. They do nothing for him now but hang there, and gather dust.",
                Ask = "Six rays a day reach the hazel's sixteen leaves, and the great tree has more boughs than it needs. How can both of them live well?",
                Healed = "The Curtains Drawn Up",
                Reason = "The lowest boughs hang in the shade of their own crown, and earn little. Without them the great tree loses almost nothing, and the light comes in under it from the side.",
                Met = c => c.S.standing >= Hollow && (Somewhere(c, (w, i) => w.S.places[i].under.Here && w.UnderDeeds[i].Light < 8) || c.Wood.Year > 2),
                Bed = w => { On(w, Site.Roof); Plant(w, 0, "pine", 3, 28, 34, 28, 90); Beneath(w, "hazel", 1, 16, 16, 16); },
                Weighs = w => Net(w.UnderDeeds[0]),
                Clues = new[] { Dim, Crown, See(Sign.Branches, "They can hold {0} leaves out to the light."), Below, Damp },
                Hint = "What hangs between the hazel and the light?",
                Remedies = new[]
                {
                    new Remedy { Art = "try_raise", Name = "Raise the Crown", Words = "Cut the lowest boughs of the great tree.", Do = w => { Tree(w).size[1] -= 8; Tree(w).raised = 2; }, Seen = "Light came in under the great crown, and the hazel woke. The great tree hardly noticed." },
                    new Remedy { Art = "many_leaves", Name = "More Leaves", Words = "Give the hazel more hands to feel its way.", Do = w => Low(w).size[0] += 8, Seen = "Eight more leaves felt about in the dark." },
                    Water("Carry more water into the hall.", "The floor was wet already. It was a lamp they wanted."),
                },
                Opens = "Now each cut of the branches also raises the crown, up to three times. Every time, 4 more rays come in to what grows below.",
                Art = "raise", Title = "Letting the Light In",
                Text = "As a tree grows tall, its lowest branches fall into the shade of its own crown. Many trees let them die and drop. Then more light reaches the ground, and other plants can live there.\n\n"
                    + "People in the Middle Ages knew this well. They kept many woods in two storeys on purpose: a few tall oaks for beams, and below them hazel, cut every few years for fences and firewood. Too many oaks, and the hazel died.",
            },
            new Discovery
            {
                Power = Power.Beech, Sky = Sky.Clear, Right = 2, Of = "The gap",
                Riddle = "An old tree has fallen, and the throne stands empty. Who will have it?",
                Scene = "The Empty Throne",
                Story = "Two cousins have come to claim the empty throne. The first came riding from far away on the wind, all speed and no baggage. She will have her crown by summer, and she will not grow old.\n\n"
                    + "The second was here all the time. He sat in the dark behind the curtain, and grew roots, and said nothing. He will be slow to rise. But nobody who sits below him will ever see the sun again.",
                Ask = "A gap has opened, and the sun falls on bare ground. The runner and the waiter could both fill it. Whom wouldst thou crown?",
                Healed = "The Throne Is Filled",
                Reason = "Every wood needs both. The birch closes a wound quickly, and the beech lasts. Where nothing disturbs a wood, the waiter wins in the end. Where storms and fires come often, the runner does.",
                Met = c => c.S.standing >= Hollow && c.Wood.S.day > Wood.YearDays && (Somewhere(c, (w, i) => w.S.places[i].logs > 0) || c.Wood.Year > 2),
                Bed = w => { On(w, Site.Giant); w.S.places[0].logs = 3; w.S.places[0].rich = 3; w.S.places[0].water = 80; Plant(w, 1, "pine", 1, 6, 9, 8, 80); },
                Weighs = w => Net(w.TreeDeeds[0]),
                Clues = new[] { See(Sign.Rich, "{0} of its 8 parts are dark and rich. The old tree lies here."), Damp, See(Sign.Kind, "Next door stands a small pine.") },
                Hint = "Two of these three will help.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_birch", Name = "The Runner", Words = "A birch, whose seeds ride the wind.", Do = w => Plant(w, 0, "birch", 1, 15, 15, 14, 80), Seen = "The birch was up before anyone had looked twice, and stood in full leaf.",
                        Way = "From now on every birch is young, not a sapling, from the day thou sowest it." },
                    new Remedy { Art = "try_beech", Name = "The Waiter", Words = "A beech, which stood in the shade for sixty years.", Do = w => { Plant(w, 0, "beech", 2, 13, 18, 18, 80); }, Seen = "The beech did not hurry. It unfolded one flat branch after another, and closed the roof.",
                        Way = "From now on trees that wait beneath another burn no sugar." },
                    new Remedy { Art = "try_empty", Name = "Nobody", Words = "Leave the throne empty, and the ground bare.", Do = w => { }, Seen = "The sun shone on bare earth, and nothing came of it." },
                },
                Opens = "Now beeches can be sown.",
                Art = "race", Title = "The Runner and the Waiter",
                Text = "A birch makes a huge number of tiny seeds, and the wind carries them far. In open ground they shoot up. But a birch cannot bear shade, and few grow much older than a hundred years.\n\n"
                    + "A beech drops heavy nuts that do not go far. It grows slowly, but it can wait in deep shade for decades, and may live for three hundred years. Its own shade is so dark that little else survives under it. Woods that are left alone in the middle of Europe often end as beech woods.",
            },
        };
    }
}
