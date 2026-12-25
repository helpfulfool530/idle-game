namespace LiberSilvae
{
    /// <summary>The riddles of the fourth chapter. All of them are about the food in the soil: who needs it, who can fetch it, and who gives it back.</summary>
    public sealed partial class Discovery
    {
        const int Rakedheath = 9, Driftingsand = 10, Needlebed = 11;

        static readonly Clue Hungry = See(Sign.Fed, "The soil can feed only {0} leaves. The others are pale.");
        static readonly Clue Wet = See(Sign.Soil, "The soil holds {0} water, and that is plenty.");

        static Discovery[] Sand() => new[]
        {
            new Discovery
            {
                Power = Power.Food, Sky = Sky.Clear,
                Riddle = "The leaves have sun and water, and most of them stay pale.",
                Scene = "The Empty Pot of Green",
                Story = "Every leaf is a page, and before it can catch any light, somebody has to paint it green. Twenty pages lie ready in this writing room. The sun is in the windows, and the jugs are full.\n\n"
                    + "But green is not made of sun and water. It takes a pinch of something from the soil, and this soil has been raked bare for three hundred years. The pot is empty after eight pages.",
                Ask = "Eight leaves are green and twelve are pale, though there is light and water for all. What does the painter lack?",
                Healed = "A Full Pot of Green",
                Reason = "Old leaves are full of what new leaves are made from. The black earth they turn into fills the pot again, and all twenty pages can be painted.",
                Met = c => c.S.standing >= Rakedheath && Any(c, Short.Food),
                Bed = w => { On(w, Site.Raked); Plant(w, 0, "pine", 2, 20, 22, 20, 55); },
                Clues = new[] { Sun, Crown, Hungry, Below, Wet },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "try_mould", Name = "A Barrow of Leaf Mould", Words = "Black earth from an old wood, dug in around the roots.", Do = w => w.S.places[0].rich += 2, Seen = "Within days the pale leaves turned green, one after another, from the top down." },
                    MoreLeaves("Lay ten more pages on the desks.", "Ten more pages lay there unpainted."),
                    Water("Fill the water jugs to the brim.", "The jugs ran over. Water makes no green."),
                },
                Opens = "Now thou canst bring leaf mould by the barrow. Each barrow makes the soil of one place two parts richer, and feeds 8 more leaves on hungry ground.",
                Art = "food", Title = "What Green Is Made Of",
                Text = "A leaf is green because of chlorophyll, the stuff that catches the light. It cannot be made without nitrogen, and neither can the tools that turn light into sugar. More than half of all the nitrogen in a leaf is at work there. When it runs short, the leaf stays pale.\n\n"
                    + "For centuries, villagers in the middle of Europe raked up fallen leaves as beds for their animals, and spread them on their fields afterwards. With every cart, a little of the wood's food went to the fields, and none came back.",
            },
            new Discovery
            {
                Power = Power.Alder, Sky = Sky.Clear, Of = "The pine",
                Riddle = "The leaves starve for nitrogen, and the wind that blows around them is full of it.",
                Scene = "The Locked Chest",
                Story = "In the middle of the hungry hall stands a chest as big as a cart, full of bread to the lid. It is the air. Four parts in five of it are nitrogen, the very thing that the leaves are starving for.\n\n"
                    + "They stand in it up to their necks, and cannot take a crumb. The chest has three locks, and no tree in the world has the key. But the key exists. Someone very small has it, and is looking for a room to let.",
                Ask = "All the nitrogen the pine could wish for is in the air, locked away. Who could open the chest?",
                Healed = "The Locksmiths Move In",
                Reason = "The alder has small rooms on its roots, and lets them to the locksmiths. They are bacteria that can take nitrogen from the air. The alder pays them in sugar, and what they bring feeds all who stand near.",
                Met = c => c.S.standing >= Rakedheath && Any(c, Short.Food) && (c.Wood.S.barrows > 2 || c.Wood.S.day > Wood.YearDays / 2) || c.S.standing >= Driftingsand,
                Bed = w => { On(w, Site.Raked); Plant(w, 0, "pine", 2, 18, 20, 18, 55); w.S.places[1].water = 55; },
                Weighs = w => Net(w.TreeDeeds[0]),
                Clues = new[] { See(Sign.Air, "Four parts in five of it are nitrogen, but no leaf can use it."), Crown, Hungry, Below, Wet },
                Hint = "The pine cannot open the chest, however it tries. Who can?",
                Remedies = new[]
                {
                    new Remedy { Art = "try_alder", Name = "An Alder Next Door", Words = "It has rooms to let, right on its roots.", Do = w => Plant(w, 1, "alder", 2, 14, 14, 14, 55), Seen = "Orange knobs swelled on the alder's roots, and before long the pine beside it turned green." },
                    MoreLeaves("More hands to pull at the lid.", "There were more hands on the chest, and more hungry mouths. The lid did not move."),
                    new Remedy { Art = "try_pine", Name = "A Second Pine", Words = "Two are stronger than one.", Do = w => Plant(w, 1, "pine", 2, 14, 14, 14, 55), Seen = "Now two pines stood before the chest, and neither of them had the key." },
                },
                Opens = "Now alders can be sown. An alder needs nothing from the soil, and feeds the leaves of every tree beside it.",
                Art = "nitrogen", Title = "The Alder's Lodgers",
                Text = "Almost four fifths of the air is nitrogen. But its atoms cling to each other in pairs, so tightly that no plant can part them. Some bacteria can. One kind, called Frankia, lives in knobs on the roots of alders. The tree feeds it sugar, and gets nitrogen in return.\n\n"
                    + "Alder leaves are rich in nitrogen, rot quickly and feed the soil for everyone. On a piece of land a hundred metres long and wide, alders can take up to about 300 kilograms of it from the air in a year.",
            },
            new Discovery
            {
                Power = Power.Threads, Sky = Sky.Clear,
                Riddle = "There is food left between the grains of sand, and the roots cannot get at it.",
                Scene = "The Weavers at the Door",
                Story = "The root has strong brown hands, and they have emptied every pocket of this soil that they fit into. But most of the gold lies in the cracks between the stones, and the fingers are too thick.\n\n"
                    + "Three women in white stand at the cellar door. They have been knocking for days. Their yarn is finer than any hair and goes through every crack, they say, and they would bring up whatever lies there. They want no gold for it. They want bread.",
                Ask = "Twenty leaves need food, the roots can bring up enough for eleven, and white threads hang at their tips. What should the tree do with them?",
                Healed = "The Weavers' Bargain",
                Reason = "The threads are a fungus. They reach where no root can, and bring the tree food and water. The tree makes sugar, which no fungus can. Each has what the other lacks.",
                Met = c => c.S.standing >= Driftingsand && Any(c, Short.Food) || c.S.standing >= Needlebed,
                Bed = w => { On(w, Site.Drift); w.S.places[0].rich = 1; Plant(w, 0, "birch", 2, 20, 20, 20, 45); },
                Clues = new[] { Crown, See(Sign.Fed, "The roots find food for only {0} leaves."), See(Sign.Threads, "Fine white threads hang at their tips, and reach into every crack."), Below, Damp },
                Hint = "The food is there. It is a question of thinner fingers.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_threads", Name = "Let Them In", Words = "Give the threads a loaf of sugar each day, and see what they bring.", Do = w => w.S.places[0].threads = true, Seen = "The threads ran through the sand to all sides, and food came back along every one of them." },
                    new Remedy { Art = "try_scrub", Name = "Scrub the Roots", Words = "Brush off the white stuff. A clean root is a strong root.", Do = w => { }, Seen = "The roots were as clean as spoons. They found as little as before." },
                    MoreLeaves("Grow more leaves to pay for the search.", "The new leaves were as pale as the others, and nobody had searched for anything."),
                },
                Opens = "Now a tree can be joined to the threads. They feed 8 more of its leaves for 2 sugar a day, and joined trees share their water and what food they have to spare.",
                Art = "threads", Title = "The Weavers Below",
                Text = "Nearly all trees live together with fungi. Fungus threads are far finer than the finest root, and grow into gaps where no root can go. They bring the tree water, nitrogen and phosphorus, and the tree pays them in sugar.\n\n"
                    + "Do the threads also join the trees to each other, so that one can help another? That is a famous idea, and it has been seen in pots. In real forests it has hardly been shown yet, and researchers argue about it. In this book, we let the trees share.",
            },
            new Discovery
            {
                Power = Power.Aspen, Sky = Sky.Clear, Of = "The bare place",
                Riddle = "Whatever is sown on the moving sand is blown away or buried.",
                Scene = "The Sand That Held No Seed",
                Story = "Nine times Brother Anselm sowed on this dune when he was young. The name sticks still stand there, crooked and half buried. The wind turns the sand over like a page, and whatever was written on it is gone.\n\n"
                    + "“A seed is one small letter,” he says. “It is easily lost. Thou wouldst have to write something here that holds on to itself.”",
                Ask = "No seed stays in this sand for even a week. What could grow here all the same?",
                Healed = "One Long Line",
                Reason = "The aspen does not trust in seeds. It sends one root along under the sand, and new trunks rise from it, each of them fed by all the others. The wind can take a letter, but not the whole line.",
                Met = c => c.S.standing >= Driftingsand && c.Wood.S.day > Wood.SeasonDays * 2 || c.S.standing >= Needlebed,
                Bed = w => { On(w, Site.Drift); w.S.places[0].water = 45; w.S.places[0].rich = 1; Plant(w, 1, "birch", 1, 7, 9, 8, 45); },
                Weighs = w => Net(w.TreeDeeds[0]),
                Clues = new[] { See(Sign.Sand, "The wind turns it over every night. A seed is gone by morning."), Damp, See(Sign.Rich, "{0} of its 8 parts is dark and rich."), See(Sign.Kind, "Next door stands a young birch.") },
                Hint = "What the wind can lift, it will lift.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_aspen", Name = "An Aspen Root", Words = "One long root under the sand, that puts up trunks of its own.", Do = w => Plant(w, 0, "aspen", 2, 14, 16, 14, 45), Seen = "First there was one shoot, then a row of them, and behind them the sand lay still." },
                    new Remedy { Art = "try_seeds", Name = "A Whole Sack of Seeds", Words = "One of them will surely stay.", Do = w => { }, Seen = "For a moment the air was full of seeds. Then it was empty, and so was the sack." },
                    new Remedy { Art = "try_rake", Name = "A Good Raking", Words = "Make the ground smooth and tidy first.", Do = w => { }, Seen = "It was smooth until the evening. By morning it had moved three steps to the east." },
                },
                Opens = "Now aspens can be sown. All aspens drink and eat together, and each spring a grown one sends up a shoot in an empty place beside it, for nothing.",
                Art = "aspen", Title = "One Tree with Many Trunks",
                Text = "In Utah stands a wood with about 47,000 trunks. They all rise from the same roots, so the whole wood is one single tree. It is an aspen, and it is called Pando, which is Latin for “I spread”. It covers 43 hectares and weighs almost 6,000 tonnes.\n\n"
                    + "The trunks standing there now are not very old, about 120 to 150 years. When old ones die, the root puts up new ones. That is why aspens are among the first to return where fire or wind has cleared the ground.",
            },
            new Discovery
            {
                Power = Power.Mull, Sky = Sky.Clear,
                Riddle = "Needles lie a foot deep on the ground. There must be food in them, and the trees above go hungry.",
                Scene = "The Barn Nobody Would Thresh",
                Story = "The barn is full to the roof. Every year the farmer brings in his harvest of needles, sheaf upon sheaf, and there is enough grain in it for the whole village. But it is still in the husk.\n\n"
                    + "The threshers sit outside with folded arms. They are worms, mushrooms and a thousand smaller folk. “Nothing but needles, year in, year out,” they say. “Nobody can live here. Ask us again when there is something else on the table.”",
                Ask = "Six parts of food lie locked in the needles, and those who could unlock them will not work here. How could they be won over?",
                Healed = "Bread and Company",
                Reason = "Among broad leaves the threshers feel at home, and then they work through the needles as well. It is not the needles that are bad. A wood of only one kind is.",
                Met = c => c.S.standing >= Needlebed && c.Wood.S.day >= Wood.SeasonDays * 2,
                Bed = w => { On(w, Site.Needles); w.S.places[0].needles = Wood.NeedlesLock; Plant(w, 0, "pine", 2, 24, 26, 24, 60); },
                Clues = new[] { Crown, Hungry, See(Sign.Needles, "{0} more parts of food are locked in old needles."), See(Sign.Kind, "Only conifers have ever stood here."), Damp },
                Hint = "The needles need not go away. Something is missing beside them.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_mix", Name = "Broad Leaves Among Them", Words = "Let birch leaves fall on the needles.", Do = w => { w.S.places[0].needles -= 4; w.S.places[0].rich += 4; }, Seen = "Under the yellow leaves it began to stir. The needles grew dark, and then they were earth." },
                    new Remedy { Art = "try_rake", Name = "Rake Them Away", Words = "Clear out the barn and start afresh.", Do = w => w.S.places[0].needles = 0, Seen = "The ground was clean, and the harvest of forty years was gone with the needles." },
                    MoreLeaves("Grow more needles, to add to the heap.", "The heap grew higher, and nobody came to thresh it."),
                },
                Opens = "Now, where a conifer and a broad leaved tree stand side by side, the soil of both grows a part richer each autumn. Each broad leaved tree also unlocks a part of the old needles, beneath it and next door.",
                Art = "mull", Title = "Why Needles Pile Up",
                Text = "Researchers filled small net bags with fallen leaves and needles, laid them out in different woods, and weighed what was left after three years. Among spruces alone, two thirds were still there. Where spruce and beech grew together, less than half was.\n\n"
                    + "The needles themselves were not to blame. They rotted well enough in the mixed wood. In a wood of nothing but spruce, the creatures that do the work have a hard life. A few beeches were enough to change that.",
            },
            new Discovery
            {
                Power = Power.Purse, Sky = Sky.Clear, Right = 2,
                Riddle = "There is food in the soil, but it takes work to gather it. Who shall do the work?",
                Scene = "The Two Stewards",
                Story = "The lord's purse is empty, and his two stewards quarrel about how to fill it.\n\n"
                    + "“Send our own people,” says the first. “Many of them, thin and nimble, into every corner. Then we owe nobody anything.” “Pay the messenger well,” says the second. “She knows every road, and she rides while our people sleep.” They have quarrelled about this for longer than there have been lords.",
                Ask = "Twenty-four leaves need food, and there is enough at hand for eleven. Both stewards have filled purses before. Which one wouldst thou trust?",
                Healed = "Two Full Purses",
                Reason = "Some plants grow many fine roots, and search the soil themselves. Others grow few thick ones, and pay fungi to search for them. Both ways are as old as the woods, and both work.",
                Met = c => c.S.standing >= Needlebed && c.Wood.S.day > Wood.YearDays,
                Bed = w => { On(w, Site.Needles); w.S.places[0].rich = 1; Plant(w, 0, "birch", 2, 24, 24, 24, 60); },
                Clues = new[] { Crown, See(Sign.Fed, "There is food at hand for only {0} of them."), See(Sign.Threads, "A few thin white threads have found the roots."), See(Sign.Roots, "They can draw {0} water. They are few and thick."), Damp },
                Hint = "Two of these three will help.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_fine_roots", Name = "Our Own People", Words = "Many roots as fine as hair, that search every corner.", Do = w => w.S.places[0].rich += 2, Seen = "They crept into every corner, and what they found belonged to the tree alone.",
                        Way = $"From now on, every {Wood.RootsForOne} water that a tree's roots can draw also feed one more leaf on hungry ground." },
                    new Remedy { Art = "try_wages", Name = "Pay the Messenger", Words = "More sugar for the threads, so that they ride further.", Do = w => { w.S.places[0].threads = true; w.S.places[0].rich += 1; }, Seen = "She came back with full saddlebags, ate her loaf, and rode out again.",
                        Way = $"From now on the threads take no sugar, and feed {Wood.ThreadsFeed + Wood.WagesFeed} more leaves of each tree, not {Wood.ThreadsFeed}." },
                    new Remedy { Art = "many_leaves", Name = "A Larger Household", Words = "More leaves, to earn more.", Do = w => Add(w, Part.Leaves, 10), Seen = "There were ten more mouths at the table, and the purse was as empty as before." },
                },
                Opens = "The purse is full. This way holds in every wood from now on.",
                Art = "purse", Title = "Do It Thyself, or Send Someone",
                Text = "Researchers compared the roots of 1,810 kinds of plants, from all over the world, and found that they fall along one line. At one end are plants with very thin roots, which search the soil themselves. At the other end are plants with thick roots, which give a home to fungi and let them do the searching.\n\n"
                    + "The researchers called the two ends “do it yourself” and “outsourcing”. Thin roots are cheap to build. Thick ones cost more, and so do the fungi, but they reach further. Neither way has won.",
            },
        };
    }
}
