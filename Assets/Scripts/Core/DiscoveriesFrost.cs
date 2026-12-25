namespace LiberSilvae
{
    /// <summary>The riddles of the fifth chapter. All of them are about winter: what a tree gives up, what it keeps, and how it knows when.</summary>
    public sealed partial class Discovery
    {
        const int Frostmeadow = 12, Snowsaddle = 13, Bareridge = 14;

        static Discovery[] Frost() => new[]
        {
            new Discovery
            {
                Power = Power.Fall, Sky = Sky.Clear, Of = "The birch",
                Riddle = "The first frost came in the night. In the morning the leaves hung black, and all that was in them was lost.",
                Scene = "The Tapestries and the Gold Thread",
                Story = "All summer the green tapestries have hung in the open gallery and caught the sun. They are woven with threads of gold. Now it is autumn, and at night there are frost flowers on the railing.\n\n"
                    + "Up here winter does not knock. When the first snow blows into the gallery, it will ruin everything that hangs there. The housekeeper looks at the clouds. She cannot save the tapestries. But she knows what she would save first.",
                Ask = "Twenty-four leaves still hang on the birch, and frost will come on the third night. What should the tree do before then?",
                Healed = "The Gold Is in the Chest",
                Reason = "Before it lets a leaf go, a tree takes back what is worth most, and keeps it for the next spring. What falls to the ground is only the cloth.",
                Met = c => c.S.standing >= Frostmeadow && (c.Wood.S.frosted > 0 || c.Wood.Year > 0),
                Bed = w => { On(w, Site.Meadow); w.S.day = 2 * Wood.SeasonDays; Plant(w, 0, "birch", 2, 24, 24, 24, 80); Tree(w).store = 0; w.FrostNight = w.S.day + 2; },
                Stands = w => Tree(w).store, Unit = "leaves saved for spring",
                Clues = new[] { See(Sign.Light, "Only {0} rays a day are left of the summer's 32."), See(Sign.Leaves, "{0} still hang there, with all the gold in them."), See(Sign.Night, "Frost will come on the third night.") },
                Hint = "The leaves cannot be saved. Something in them can.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_call", Name = "Take Them Down Now", Words = "Pull out the gold thread, and let the rest fall.", Do = w => w.Call(), Seen = "The leaves turned yellow, for the green had gone home. Then they fell, and the frost found nothing." },
                    new Remedy { Art = "many_leaves", Name = "Hang Up More", Words = "Catch what is left of the autumn sun.", Do = w => Add(w, Part.Leaves, 8), Seen = "Now there were thirty-two black leaves on the tree, not twenty-four." },
                    Water("Water the tree well before the winter.", "The leaves were full of water when the frost came. That only made it worse."),
                },
                Opens = "Now thou canst call the leaves in, on any day of autumn. They fall in the evening, and the trees store two thirds of what they need in spring. A tree that the frost catches stores nothing, and loses a growth of leaves.",
                Art = "autumn", Title = "What a Tree Saves First",
                Text = "Before a leaf falls, the tree takes it apart. The green goes first, and the yellow that was there all along comes to light. On average, about 62 per cent of the nitrogen and 65 per cent of the phosphorus go back into the twigs. Then a thin layer of cork closes the stalk, and the leaf lets go.\n\n"
                    + "A frost that comes too soon kills the leaf with everything still in it. So many trees do not wait for the cold. They go by the length of the day, which is the same every year.",
            },
            new Discovery
            {
                Power = Power.Store, Sky = Sky.Clear,
                Riddle = "Spring is here and the sun shines, but only a few of the buds have opened.",
                Scene = "The Cellar in March",
                Story = "It is the first warm morning of the year, and the baker wants to light all his ovens. But a cold oven bakes no bread, and it costs a loaf of flour just to warm it up.\n\n"
                    + "Last year's bread is eaten, and this year's grain is not even sown. All that he can use now is what he carried down to the cellar in autumn. He takes the lantern and looks. There is enough there for eight ovens.",
                Ask = "Twenty-four buds are ready, and the store in the roots can open eight of them. What does the tree need before it can bake again?",
                Healed = "Flour to the Ceiling",
                Reason = "The first leaves of spring are built from last year's sugar. A tree that has filled its store in autumn opens all of its leaves at once, and earns everything back in a few days.",
                Met = c => c.S.standing >= Frostmeadow && (Any(c, Short.Store) || c.Wood.Year > 1),
                Bed = w => { On(w, Site.Meadow); w.S.day = 2; Plant(w, 0, "birch", 2, 24, 24, 24, 80); Tree(w).store = 8; },
                Clues = new[] { Sun, See(Sign.Leaves, "There are {0}, and most of them are still in the bud."), See(Sign.Store, "It holds enough to open {0} of them."), Below, Damp },
                Hint = Shortest,
                Remedies = new[]
                {
                    new Remedy { Art = "try_store", Name = "A Full Cellar", Words = "Put sugar by in autumn, down in the roots.", Do = w => Tree(w).store = 24, Seen = "On the first warm morning every bud on the tree opened, all in one day." },
                    MoreLeaves("Build more ovens.", "There were more cold ovens now, and the cellar was as empty as before."),
                    Water("Fetch more water from the well.", "There was water enough already. Nothing warms an oven but what is in the cellar."),
                },
                Opens = "Now thou canst fill the store of a tree, for one sugar a leaf. What is stored opens at once in spring. Every other leaf takes its time, and only one more opens each day.",
                Art = "store", Title = "The Larder in the Wood",
                Text = "In early spring a tree has no leaves to make sugar with. So the first leaves are built from what was put by the year before. Much of it is starch, the same stuff as flour, and it lies in the wood of twigs, trunk and roots.\n\n"
                    + "Grown trees keep more than they need for one set of leaves. That is why they can open a second set when frost or caterpillars have taken the first. But whoever has to do so spends the summer filling the cellar again.",
            },
            new Discovery
            {
                Power = Power.Spruce, Sky = Sky.Clear, Of = "The tree",
                Riddle = "It snowed all night, and in the morning the widest boughs lay on the ground.",
                Scene = "The Flat Roof on the Pass",
                Story = "The house on the pass was built by a man from the plain. He gave it a fine wide roof, as flat as a table, because that is how roofs are where he comes from.\n\n"
                    + "In the first winter the snow lay on it knee deep, and he was proud of the sight. In the second it lay as high as a man. He was sitting at his supper when the first beam broke. The carpenter has come up from the valley, and says that no beam in the world is thick enough.",
                Ask = "Boughs that reach for thirty rays hold up thirty rays' worth of snow, and more falls every night. How should a tree be built up here?",
                Healed = "A Roof Like a Spire",
                Reason = "The spruce does not carry the snow. Its boughs are short and hang down, and when the load grows heavy, they give way a little, and it slides off.",
                Met = c => c.S.standing >= Snowsaddle && (c.Wood.S.snowed > 0 || c.Wood.Year > 0),
                Bed = w => { On(w, Site.Saddle); w.S.day = 3 * Wood.SeasonDays; Plant(w, 0, "pine", 2, 28, 30, 28, 80); },
                Stands = w => w.BranchesOf(Tree(w)), Unit = "rays its boughs still reach",
                Clues = new[] { See(Sign.Branches, "They reach far out, for {0} rays, and snow lies on all of them."), See(Sign.Snow, "It is wet and heavy, and falls all night."), See(Sign.Trunk, "It is sound. It is the boughs that break.") },
                Hint = "Nobody can stop the snow. But it need not stay where it falls.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_spruce", Name = "A Steep Roof", Words = "A spruce, narrow as a spire, with hanging boughs.", Do = w => Plant(w, 0, "spruce", 2, 28, 30, 28, 80), Seen = "All night the snow slid off it with a sigh, and in the morning it stood there green." },
                    new Remedy { Art = "wide_branches", Name = "Wider Boughs", Words = "Spread the load over a larger roof.", Do = w => { }, Seen = "The larger roof caught more snow, and it broke in the same night." },
                    new Remedy { Art = "try_ring", Name = "A Thicker Trunk", Words = "A stronger wall to hold it all up.", Do = w => { Tree(w).parts[3]++; Tree(w).age++; }, Seen = "The wall stood firm, and the roof fell in all the same." },
                },
                Opens = "Now spruces can be sown. Snow never breaks them, and when the sun stands low they catch more of it than any other tree.",
                Art = "spruce", Title = "Built for Snow",
                Text = "Where much snow falls, spruces grow narrow, with short sloping boughs. The boughs bend under the load until the snow slides off. When researchers looked at spruces on the snowy hills of northern Finland, the trees with the broadest crowns were damaged the most.\n\n"
                    + "Even so, nobody is safe from wet snow, ice and wind together. In one winter in Alaska, more than a quarter of the trunks in an old spruce wood were broken.",
            },
            new Discovery
            {
                Power = Power.Signs, Sky = Sky.Clear, Of = "The birch",
                Riddle = "One warm week in winter, and not a single bud was fooled. How do they know?",
                Scene = "The Porter by the Fire",
                Story = "All winter long the porter sleeps in the gatehouse. When a mild day knocks in December, he does not stir. He keeps a tally stick, and cuts a notch for every night of frost. Before the stick is full, he believes nobody who says that it is spring.\n\n"
                    + "This year the novice felt sorry for him, and let him sleep in the hall beside the fire. Now it is April. The meadows are green, and the gate is still shut.",
                Ask = "This birch stood in a pot by the fire all winter. It is spring now, and its fourteen leaves are still shut in their buds. What does it lack?",
                Healed = "A Full Tally",
                Reason = "Buds count the cold. Only when they have had enough of it do they begin to listen for the warmth. A tree that has had no winter does not believe in spring.",
                Met = c => c.S.standing >= Snowsaddle && c.Wood.Year > 0 && c.Wood.Season == Season.Winter || c.S.standing >= Snowsaddle && c.Wood.Year > 1,
                Bed = w => { On(w, Site.Saddle); w.S.day = 2; Plant(w, 0, "birch", 1, 14, 14, 14, 80); Tree(w).bare = 99; },
                Clues = new[] { Sun, See(Sign.Leaves, "{0} are ready, but every bud is shut."), See(Sign.Night, "It has not had one, for it stood by the fire."), Below, Damp },
                Hint = "It had everything a tree could wish for, all winter long. That is the trouble.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_cold", Name = "A Winter Outside", Words = "Let it stand in the snow, and count the cold nights.", Do = w => Tree(w).bare = 0, Seen = "It stood out in the snow until the tally was full. Then one mild morning was enough." },
                    new Remedy { Art = "try_fire", Name = "A Bigger Fire", Words = "More warmth, so that it feels the spring.", Do = w => { }, Seen = "The porter pulled off his blanket, turned over, and slept on." },
                    Water("Water it well, to wake it up.", "The buds were wet now, and as shut as before."),
                },
                Opens = "Now thou canst read the signs as well. The almanac shows the sky of the next three days, and every night of frost.",
                Art = "signs", Title = "Counting the Cold",
                Text = "Buds sleep through the winter. If they only waited for warmth, any mild week in December would wake them, and the next frost would kill them. So they need a certain amount of cold first. A birch is content with a short winter, a beech wants a longer one. After a winter that was too mild, trees open late.\n\n"
                    + "In Germany some people cut cherry twigs on the 4th of December, Saint Barbara's Day, and bring them into a warm room. If there has been enough frost before, they blossom at Christmas.",
            },
            new Discovery
            {
                Power = Power.Larch, Sky = Sky.Clear, Of = "The tree",
                Riddle = "The pine stood green all winter. Now it is March, and its needles are turning brown.",
                Scene = "The Guests Who Stayed All Winter",
                Story = "The inn on the ridge has a rule: whoever sits at the table is given water. In summer that is easy. But now the well is one block of ice, and the innkeeper pulls at the rope in vain.\n\n"
                    + "His guests are needles in green cloaks. They have sat there since last year. The sun shines in at the window, the wind blows under the door, and both of them make thirsty. No one can drink, and no one wants to be the first to leave.",
                Ask = "Twenty-four needles lose water every sunny day, and not a cup comes up from the frozen ground. How could a tree get through a winter like this?",
                Healed = "Closed until Spring",
                Reason = "The larch sends its needles away in autumn, before the well freezes. A tree without needles hardly loses any water. It sleeps through the thirsty months, and puts out new ones in spring.",
                Met = c => c.S.standing >= Bareridge && (c.Wood.S.browned > 0 || c.Wood.Year > 0),
                Bed = w => { On(w, Site.Ridge); w.S.day = 3 * Wood.SeasonDays; Plant(w, 0, "pine", 2, 24, 24, 24, 65); },
                Stands = w => w.LeavesOf(Tree(w)), Unit = "needles it has in spring",
                Clues = new[] { See(Sign.Leaves, "{0} needles stay out in the sun and the wind, and lose water."), See(Sign.Roots, "They could draw {0} water, if there were any to draw."), See(Sign.Frozen, "It is as hard as stone. No water comes up before spring.") },
                Hint = "There is no way to bring up water. So who needs to be there at all?",
                Remedies = new[]
                {
                    new Remedy { Art = "try_larch", Name = "Send Them Home", Words = "A larch, which lets its needles fall in autumn.", Do = w => Plant(w, 0, "larch", 2, 24, 24, 24, 65), Seen = "It stood there like a dead thing all winter. In spring every twig of it was green." },
                    new Remedy { Art = "try_water", Name = "More Water", Words = "Pour a bucket on the ground each day.", Do = w => { }, Seen = "It made the ice around the roots a little thicker." },
                    new Remedy { Art = "deep_roots", Name = "A Longer Rope", Words = "More roots, to reach further down.", Do = w => Add(w, Part.Roots, 10), Seen = "The rope was longer, and the ice in the well was just as hard." },
                },
                Opens = "Now larches can be sown. A coat of wax helps too: with it, needles on the bare ridge come through the winter.",
                Art = "frost", Title = "Green in Winter, and Thirsty",
                Text = "On sunny, windy days in winter, needles lose water to the air. If the ground is frozen, the roots cannot replace it, and the needles dry out. Often nobody notices before spring, when they turn brown.\n\n"
                    + "The larch is a conifer that drops all its needles in autumn. High in the mountains of North America, researchers compared larches with firs that grew right beside them. The buds of the larches had dried out much less over the winter.",
            },
            new Discovery
            {
                Power = Power.Buds, Sky = Sky.Clear, Right = 2, Of = "The birch",
                Riddle = "The snow is melting. Is it time to open, or will there be one more frost?",
                Scene = "The First Rider over the Pass",
                Story = "Two merchants want to be at the spring market. The pass lies between, and there may still be snow.\n\n"
                    + "The first rides out today. If it goes well, he will be there before all others and sell at the best price. In case it goes badly, he takes a second load along. The other one sits down in front of the inn. She will go when the road is safe, and not an hour sooner. Both of them have grown rich this way.",
                Ask = "Twenty leaves are ready. Every day that they are open earns sugar, and one night of frost can take them all. Which merchant wouldst thou follow?",
                Healed = "Both at the Market",
                Reason = "Some trees open early, and keep spare buds in case the frost takes the first leaves. Others wait until it is safe, and give away a few days of sun. In mild years the first do better, in hard years the second.",
                Met = c => c.S.standing >= Bareridge && c.Wood.Year > 0 && c.Wood.DayOfYear >= 2,
                Bed = w => { On(w, Site.Ridge); w.S.day = 0; Plant(w, 0, "birch", 2, 20, 20, 20, 65); w.FrostNight = 2; },
                Clues = new[] { Sun, See(Sign.Leaves, "{0} are folded up in the buds, and open on the third day."), See(Sign.Night, "There will be one more frost, and nobody knows when."), Below, Damp },
                Hint = "Two of these three will help.",
                Remedies = new[]
                {
                    new Remedy { Art = "try_early", Name = "Ride Out Today", Words = "Open on the first day, and keep spare buds ready.", Do = w => w.Buds = 0, Seen = "The frost took the first leaves. By then they had paid for themselves, and the spare buds opened.",
                        Way = "From now on, broad leaves on the high frost open on the first day of spring. If frost takes them, a second set opens two days later." },
                    new Remedy { Art = "try_late", Name = "Wait for a Safe Road", Words = "Keep the buds tightly shut until the last frost is over.", Do = w => w.Buds = 1, Seen = "The frost came and found every door shut. Then the leaves opened, and lost nothing.",
                        Way = "From now on, no frost in spring can harm a broad leaf." },
                    new Remedy { Art = "try_store", Name = "Stay at Home", Words = "Put more by in the cellar, and see what happens.", Do = w => { }, Seen = "The cellar was full, and that was good. But the frost took the leaves all the same." },
                },
                Opens = "The road over the pass is open. This way holds in every wood from now on.",
                Art = "buds", Title = "Early or Late",
                Text = "In one experiment, researchers let young trees open their leaves at different times. The late ones grew less. The early ones had more days of sun, but some were caught by a frost. What counted then was whether they could begin again.\n\n"
                    + "Oaks have many spare buds, and were soon green once more. Wild cherries put out new shoots from the very bottom. Beeches made smaller leaves and thinner crowns. And of the hornbeams, three in ten did not survive the frost.",
            },
        };
    }
}
