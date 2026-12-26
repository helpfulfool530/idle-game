using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>A piece of ground, and the wood that must grow there before it can stand for good.</summary>
    public sealed partial class Goal
    {
        /// <summary>Grounds in each chapter.</summary>
        public const int PerChapter = 3;

        public string Name, Land, Words;
        public Site Site;
        /// <summary>Years until the storm, or none where the first woods set their own.</summary>
        public int Years;
        /// <summary>How far the wood has come, and how far it must, in rings of wood. An ancient tree has three.</summary>
        public Func<Wood, (int have, int want)> Count;
        /// <summary>What a place still needs before the rings of its tree count, or nothing.</summary>
        public Func<Place, string> Misses;
        /// <summary>What the scribe writes when a wood stands here.</summary>
        public string Story;

        /// <summary>Rings that count. What stood here before the player came does not.</summary>
        static int Rings(Plant p, int most = Kind.Ancient) => p.Here && !p.old ? Math.Min(p.Rings, most) : 0;

        /// <summary>The most that so many places have to give, each counted by itself.</summary>
        static int Best(Wood w, int places, Func<Place, int> worth)
        {
            var all = new List<int>();
            foreach (var p in w.S.places) all.Add(worth(p));
            all.Sort();
            int sum = 0;
            for (int i = 0; i < places && i < all.Count; i++) sum += all[all.Count - 1 - i];
            return sum;
        }

        /// <summary>The rings of the greatest trees, so many of them.</summary>
        static int Greatest(Wood w, int trees, int most = Kind.Ancient) => Best(w, trees, p => Rings(p.tree, most));

        /// <summary>The rings of the greatest two neighbours that are of different kinds, or of the greatest tree alone.</summary>
        static int Pair(Wood w)
        {
            int best = Greatest(w, 1);
            for (int i = 0; i + 1 < w.S.places.Count; i++)
            {
                Plant a = w.S.places[i].tree, b = w.S.places[i + 1].tree;
                if (a.Here && b.Here && a.kind != b.kind) best = Math.Max(best, Rings(a) + Rings(b));
            }
            return best;
        }

        /// <summary>The rings of so many trees, among which there must be so many kinds. The greatest of each kind is counted first.</summary>
        static int Mixed(Wood w, int trees, int kinds, int most, Func<Place, bool> counts = null)
        {
            var greatest = new Dictionary<int, int>();
            var all = new List<int>();
            foreach (var p in w.S.places)
            {
                int rings = Rings(p.tree, most);
                if (rings == 0 || counts != null && !counts(p)) continue;
                all.Add(rings);
                greatest[p.tree.kind] = greatest.TryGetValue(p.tree.kind, out int had) ? Math.Max(had, rings) : rings;
            }
            var first = new List<int>(greatest.Values);
            first.Sort((a, b) => b - a);
            if (first.Count > kinds) first.RemoveRange(kinds, first.Count - kinds);
            int sum = 0;
            foreach (int r in first) { sum += r; all.Remove(r); }
            all.Sort((a, b) => b - a);
            for (int i = 0; i < trees - kinds && i < all.Count; i++) sum += all[i];
            return sum;
        }

        /// <summary>The rings of the best so many places side by side.</summary>
        static int Row(Wood w, int trees, int most, Func<Place, bool> counts)
        {
            int best = 0;
            for (int i = 0; i + trees <= w.S.places.Count; i++)
            {
                int sum = 0;
                for (int k = i; k < i + trees; k++) sum += counts(w.S.places[k]) ? Rings(w.S.places[k].tree, most) : 0;
                best = Math.Max(best, sum);
            }
            return best;
        }

        static bool Is(Place p, string kind) => p.tree.Here && p.tree.kind == Kind.Find(kind);

        static bool InShadow(Wood w, Place p) => w.S.places.IndexOf(p) < Wood.CliffPlaces;

        /// <summary>The greatest tree of one kind, and so many others.</summary>
        static int With(Wood w, string kind, int others, int most)
        {
            int k = Kind.Find(kind);
            Place its = null;
            foreach (var p in w.S.places) if (p.tree.kind == k && Rings(p.tree, most) > (its == null ? 0 : Rings(its.tree, most))) its = p;
            return (its == null ? 0 : Rings(its.tree, most)) + Best(w, others, p => p == its ? 0 : Rings(p.tree, most));
        }

        public const int RichEnough = 5;

        /// <summary>On the frost meadow, one tree more: the greatest that is not among the three with falling leaves.</summary>
        static int Rest(Wood w)
        {
            var three = Leaders(w, 3, p => p.tree.Here && !p.tree.Kind.Evergreen);
            return Best(w, 1, p => three.Contains(p) ? 0 : Rings(p.tree, 4));
        }

        /// <summary>The places with the greatest trees among those that count.</summary>
        static List<Place> Leaders(Wood w, int trees, Func<Place, bool> counts)
        {
            var all = w.S.places.FindAll(p => counts(p));
            all.Sort((a, b) => Rings(a.tree, 4) != Rings(b.tree, 4) ? Rings(b.tree, 4) - Rings(a.tree, 4) : w.S.places.IndexOf(a) - w.S.places.IndexOf(b));
            return all.GetRange(0, Math.Min(trees, all.Count));
        }

        /// <summary>On the bare ridge, every tree but the greatest larch and the greatest spruce.</summary>
        static bool Others(Wood w, Place p) => !Leaders(w, 1, q => Is(q, "larch")).Contains(p) && !Leaders(w, 1, q => Is(q, "spruce")).Contains(p);

        public static readonly IReadOnlyList<Goal> All = new[]
        {
            new Goal { Name = "The Old Field", Site = Site.Glade, Land = "Good soil and an open sky.", Words = "one pine of two rings", Count = w => (Greatest(w, 1), 2),
                Story = "On the first evening a carter stopped his horse in the shade of the pine. He looked up, and took off his hat. “My grandfather,” he said, “told me that there used to be these.”" },
            new Goal { Name = "The Stony Bank", Site = Site.Stony, Land = "Thin soil that holds half the water.", Words = "a pine and a birch side by side, each of three rings", Count = w => (Pair(w), 6),
                Story = "Each spring the rain had carried a piece of the bank into the river. This spring the river ran clear. Brother Anselm laid his ear to the birch and said that he could hear it drink." },
            new Goal { Name = "The Windy Corner", Site = Site.Windy, Land = "Each autumn a gale breaks the greatest tree.", Words = "four trees of three rings", Count = w => (Greatest(w, 4), 12),
                Story = "The candles in the chapel no longer blow out when the door is opened. Brother Anselm has taken an old map from the chest, and laid a pine cone on it, so that it stays flat." },

            new Goal { Name = "The Sunny Slope", Site = Site.Slope, Years = 3, Land = "The sun takes water from bare ground, and on hot days leaves lose twice as much.", Words = "four trees of four rings", Count = w => (Greatest(w, 4, 4), 16),
                Story = "A shepherd has moved her flock up from the plain. She says that the grass under the trees stays green a month longer. At night she hears an owl, and she asked the novice what it was." },
            new Goal { Name = "The Cracked Rock", Site = Site.Rock, Years = 3, Land = "Rain runs straight through it, into the deep.", Words = "four trees of four rings, each with a deep root", Count = w => (Best(w, 4, p => p.tree.tap ? Rings(p.tree, 4) : 0), 16),
                Story = "Old Wat, who burnt charcoal here as a boy, has climbed the hill on two sticks. He put his hand on the bark, and wept, and would not say why. Then he showed the novice where the deep cracks run." },
            new Goal { Name = "The Long Summer", Site = Site.Drought, Years = 3, Land = "No rain falls here from spring to autumn.", Words = "four trees of four rings, of three kinds", Count = w => (Mixed(w, 4, 3, 4), 16),
                Story = "“We cut this hill bare in eleven winters,” said Old Wat, “for the glass furnace. It made the blue window in the chapel. I never could look at it.” The next morning he looked at it." },

            new Goal { Name = "The Old Roof", Site = Site.Roof, Years = 3, Land = "The old trees on wild ground take the light from the places beside them.", Words = "two trees of four rings, and beneath each a hazel of two", Count = w => (Best(w, 2, p => Rings(p.tree) == 0 ? 0 : Rings(p.tree, 4) + (p.under.Here && p.under.kind == Kind.Find("hazel") ? Rings(p.under, 2) : 0)), 12),
                Story = "The axes never came down here. It was too steep for the carts. The novice walked for an hour without seeing the sky, and found the print of a deer, and then the deer." },
            new Goal { Name = "The Narrow Cleft", Site = Site.Cleft, Years = 4, Land = "The shadow of the cliff lies on the three places at the left.", Words = "four trees of four rings, two of them in the shadow", Count = w => (Best(w, 2, p => InShadow(w, p) ? Rings(p.tree, 4) : 0) + Best(w, 2, p => InShadow(w, p) ? 0 : Rings(p.tree, 4)), 16),
                Story = "On the cliff someone has scratched a row of short lines, one for each winter, and there are sixty-one of them. Below the last one stands a letter A. Brother Anselm was silent when he heard of it." },
            new Goal { Name = "The Hollow", Site = Site.Giant, Years = 4, Land = "One very old beech stands in the middle, and shades everything around it.", Words = "three trees of four rings of thine own, one of them a beech", Count = w => (With(w, "beech", 2, 4), 12),
                Story = "Brother Anselm let himself be carried down on a chair. “Sixty-one winters ago I picked up a seed here,” he said, “and I never dared to sow it, in case it failed. Then thou camest, and wast not afraid.”" },

            new Goal { Name = "The Raked Heath", Site = Site.Raked, Years = 3, Land = "The soil can feed only a few leaves in each place. In autumn all that falls is raked up and carried away.", Words = "five trees of four rings, each on soil of five rich parts", Count = w => (Best(w, 5, p => p.rich >= RichEnough ? Rings(p.tree, 4) : 0), 20), Misses = p => p.rich >= RichEnough ? null : "Its rings count here once its soil has five rich parts",
                Story = "In autumn the reeve came with twelve men and twelve rakes, as every year. He took up a handful of the black soil under the trees, smelled it, and put it in his pocket. Then he sent the men home." },
            new Goal { Name = "The Drifting Sand", Site = Site.Drift, Years = 3, Land = "Seeds cost three times as much. No fallen leaf stays, and each spring the wind takes a rich part of soil wherever nothing covers it.", Words = "five trees side by side, each of four rings, on soil of three rich parts", Count = w => (Row(w, 5, 4, p => p.rich >= 3), 20), Misses = p => p.rich >= 3 ? null : "Its rings count here once its soil has three rich parts",
                Story = "The baker of the village sent a loaf up to the abbey, with greetings from his whole street. It was the first loaf in living memory that did not crunch between the teeth." },
            new Goal { Name = "The Needle Bed", Site = Site.Needles, Years = 3, Land = "The food of forty years lies locked in old needles, six parts in each place.", Words = "seven trees of four rings, of five kinds, all joined to the threads", Count = w => (Mixed(w, 7, 5, 4, p => p.threads), 28), Misses = p => p.threads ? null : "Its rings count here once it is joined to the threads",
                Story = "A letter lay in Brother Anselm's old herbal. It was from the village, sixty years old, and it asked him to come home. He had never answered it. “I will answer it now,” he said, and dictated the whole afternoon." },

            new Goal { Name = "The Frost Meadow", Site = Site.Meadow, Years = 3, Land = "Strong light, and an early frost. Broad leaves hang until thou callest them in. In winter the ground is frozen.", Words = "four trees of four rings, three of them with leaves that fall", Count = w => (Best(w, 3, p => p.tree.Here && !p.tree.Kind.Evergreen ? Rings(p.tree, 4) : 0) + Rest(w), 16),
                Story = "The meadow was red and gold for nine days, and people walked up from three villages to see it. Brother Anselm had his bed moved to the window. He said that he had never had time for it before." },
            new Goal { Name = "The Snow Saddle", Site = Site.Saddle, Years = 4, Land = "Frost, as on the meadow. And each winter, snow breaks boughs of every tree that keeps its needles.", Words = "five trees of four rings, two of them spruces", Count = w => (Best(w, 2, p => Is(p, "spruce") ? Rings(p.tree, 4) : 0) + Best(w, 3, p => Is(p, "spruce") ? 0 : Rings(p.tree, 4)), 20),
                Story = "A carter was caught by the snow on the pass, and lived, because he had crept in under the lowest boughs of a spruce. It was dry there, he said, and almost warm, and somebody had been there before him. It was a hare." },
            new Goal { Name = "The Bare Ridge", Site = Site.Ridge, Years = 3, Land = "Frost, as on the meadow. And each winter, needles without a coat of wax dry out and fall.", Words = "five trees of four rings, among them a larch and a spruce", Count = w => (Best(w, 1, p => Is(p, "larch") ? Rings(p.tree, 4) : 0) + Best(w, 1, p => Is(p, "spruce") ? Rings(p.tree, 4) : 0) + Best(w, 3, p => Others(w, p) ? Rings(p.tree, 4) : 0), 20),
                Story = "From up here one sees all fifteen woods at once. The novice drew them on the back of a letter, and carried it down through the first snow, to show it to Brother Anselm before the evening." },

            new Goal { Name = "The Misty Beds", Site = Site.Mist, Years = 4, Land = "Mist from the river takes a part of the light. But behind the garden wall no wind blows, and water lasts twice as long. Here thou seest into the leaves, and a ray is only worth what the hands in them make of it.",
                Words = $"five trees of four rings, and a day on which {MistDay} sugar is left over", Count = w => (Greatest(w, 5, 4) + Reached(w.S.best, MistDay), 24),
                Story = "The mist still comes up from the river every morning, but it no longer gets as far as the chapel. The cook found the novice asleep on the garden wall, with the reading stone in one hand and a lime leaf in the other. She took neither of them away, and spread a blanket over all three." },
            new Goal { Name = "The White Wall", Site = Site.Wall, Years = 4, Land = "On bright days the white wall throws the light back, and every ray falls on a leaf twice. Such glare can burn.",
                Words = $"five trees of four rings, one of them a lime, and a day on which {WallDay} sugar is left over", Count = w => (With(w, "lime", 4, 4) + Reached(w.S.best, WallDay), 24),
                Story = "The mason who had painted the wall came to see how it was keeping. There was nothing left of it to see. He was not angry. He sat down in the shade before it, took off his cap, and said that it was the best wall he had ever built." },
            new Goal { Name = "The Court of Two Skies", Site = Site.Court, Years = 5, Land = "In summer the white walls throw the light back. In every other season the court is full of mist.",
                Words = $"six trees of four rings, a day of mist that leaves {CourtMist} sugar over, and a day of glare that leaves {CourtGlare}", Count = w => (Greatest(w, 6, 4) + Reached(w.S.bestMist, CourtMist) + Reached(w.S.bestGlare, CourtGlare), 32),
                Story = "On feast days the whole abbey now eats out here at one long table. “Which is the best of all these trees?” asked the abbot. “That depends on the hour,” said the novice. The abbot thought about it all through the soup, and then had it carved above the door." },
        };

        /// <summary>Sugar that has to be left over in the garden on one day.</summary>
        public const int MistDay = 150, WallDay = 420, CourtMist = 240, CourtGlare = 480;
        /// <summary>How near the best day has come to what is asked, counted like the rings of one tree.</summary>
        static int Reached(int best, int asked) => Math.Min(4, 4 * best / asked);
    }

    /// <summary>One of the eight chapters of the valley, whether it is written yet or not.</summary>
    public sealed class Chapter
    {
        public string Name, Heading;
        /// <summary>The piece of the painted map that is its own: from the left, from the top, to the right, to the foot, from 0 to 1.</summary>
        public float[] Land;
        /// <summary>The picture over the words with which it opens.</summary>
        public string Art;
        /// <summary>What is told when it opens and when it ends.</summary>
        public string Opens, Ends;

        /// <summary>Chapters that can be played.</summary>
        public const int Written = 6;

        public static readonly IReadOnlyList<Chapter> All = new[]
        {
            new Chapter { Name = "The Seed", Heading = "The First Chapter", Land = new[] { 0.06f, 0.66f, 0.42f, 0.92f },
                Ends = "Three woods stand on the edge of the valley. From the last of them one can see the hill behind, bare and yellow in the sun. Not a single tree grows on it." },
            new Chapter { Name = "The Thirsty Hill", Heading = "The Second Chapter", Art = "wood_hill", Land = new[] { 0.06f, 0.28f, 0.50f, 0.49f },
                Opens = "“There was a forest on that hill,” says Brother Anselm. “The abbey cut it down before my time. Three times I have tried to sow it again, and each time the summer took everything.”\n\n"
                    + "He gives thee his old straw hat. “Watch where the water goes,” he says. “I never did.”",
                Ends = "The hill is green, and the shade reaches down to the road. On its far side the ground falls away into a valley so deep that no light comes up from it. A sound comes up, though. It is the wind in very old trees." },
            new Chapter { Name = "The Dark Valley", Heading = "The Third Chapter", Art = "wood_valley", Land = new[] { 0.54f, 0.74f, 0.95f, 0.97f },
                Opens = "Down here the forest was never cut. The trees are so old that nobody has named them, and it is dark at noon. Wherever one of them stands, nothing else gets enough light to grow.\n\n"
                    + "“Then how does a forest have children?” asks the novice. Brother Anselm smiles. “Go and see.”",
                Ends = "So that is where the first seed came from. Brother Anselm sleeps now for most of the day, and the novice writes the book alone. On the map there are five places left without any colour." },
            new Chapter { Name = "The Poor Sand", Heading = "The Fourth Chapter", Art = "wood_sand", Land = new[] { 0.06f, 0.49f, 0.48f, 0.70f },
                Opens = "Between the abbey and the village lies a stretch of bare sand. A forest stood there too. Nobody cut it down. But every autumn, for three hundred years, the village raked up all its leaves, as beds for the cows, and carried them away.\n\n"
                    + "“I was a boy in that village,” says Brother Anselm. “I had a rake of my own. I was very proud of it.”",
                Ends = "The rakes hang in the barn now, and the village has asked for seedlings. Brother Anselm has had an answer to his letter. It came with a small wooden rake, just long enough for a child, and he keeps it beside his bed. Above the woods, the first snow lies on the mountains." },
            new Chapter { Name = "The High Frost", Heading = "The Fifth Chapter", Art = "wood_frost", Land = new[] { 0.06f, 0.01f, 0.45f, 0.28f },
                Opens = "The path up to the mountains is steep, and Brother Anselm will not see it again. He is ninety, and his hands are cold even in the sun.\n\n"
                    + "“Go up there in autumn,” he tells the novice, “and watch the trees when the first frost is coming. They cannot keep everything. See what they save first. I should like to know whether I have done it right.”",
                Ends = "Brother Anselm died in the night of the first snow. On his table lay everything he knew about trees, written out fair, ninety-one pages of it, and on top a note for the novice. “I have called my leaves in,” it said. “It was time, and nothing is lost. The last page is about the inside of a leaf. I never got further than the door.”" },
            new Chapter { Name = "Inside the Leaf", Heading = "The Sixth Chapter", Art = "wood_garden", Land = new[] { 0.58f, 0.50f, 0.94f, 0.73f },
                Opens = "The last page lay on the desk all winter before anyone dared to touch it. It shows a leaf, as large as a hand, and in the leaf a door, as small as the prick of a needle. What lies behind it, Brother Anselm did not draw.\n\n"
                    + "In his drawer the novice has found his reading stone, a drop of clear glass that makes small things great. “Come into the garden,” says the novice, “and pick a leaf. We are going to knock.”",
                Ends = "The last page is full now. It shows a leaf cut open like a house, with a hand at every window. Beneath it the novice has written: “Thou wast at the right door, Brother Anselm. It was open.”\n\n"
                    + "In the evening something hums along the garden wall. It is a wild bee, the first of the year. It looks into every tree, one after another, and finds nothing there that it could use. Then it flies over the wall, into the meadow." },
            new Chapter { Name = "The Living Wood", Land = new[] { 0.58f, 0.32f, 0.94f, 0.50f } },
            new Chapter { Name = "Old Growth", Land = new[] { 0.50f, 0.02f, 0.95f, 0.32f } },
        };
    }
}
