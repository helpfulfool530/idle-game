using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>A piece of ground, and the wood that must grow there before it can stand for good.</summary>
    public sealed class Goal
    {
        /// <summary>Grounds in each chapter.</summary>
        public const int PerChapter = 3;

        public string Name, Land, Words;
        public Site Site;
        /// <summary>Years until the storm, or none where the first woods set their own.</summary>
        public int Years;
        /// <summary>How far the wood has come, and how far it must, in rings of wood. An ancient tree has three.</summary>
        public Func<Wood, (int have, int want)> Count;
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
        static int Mixed(Wood w, int trees, int kinds, int most)
        {
            var greatest = new Dictionary<int, int>();
            var all = new List<int>();
            foreach (var p in w.S.places)
            {
                int rings = Rings(p.tree, most);
                if (rings == 0) continue;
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

        static bool InShadow(Wood w, Place p) => w.S.places.IndexOf(p) < Wood.CliffPlaces;

        /// <summary>The greatest tree of one kind, and so many others.</summary>
        static int With(Wood w, string kind, int others, int most)
        {
            int k = Kind.Find(kind);
            Place its = null;
            foreach (var p in w.S.places) if (p.tree.kind == k && Rings(p.tree, most) > (its == null ? 0 : Rings(its.tree, most))) its = p;
            return (its == null ? 0 : Rings(its.tree, most)) + Best(w, others, p => p == its ? 0 : Rings(p.tree, most));
        }

        public static readonly IReadOnlyList<Goal> All = new[]
        {
            new Goal { Name = "The Old Field", Site = Site.Glade, Land = "Good soil and an open sky.", Words = "one mature pine", Count = w => (Greatest(w, 1), 2),
                Story = "On the first evening a carter stopped his horse in the shade of the pine. He looked up, and took off his hat. “My grandfather,” he said, “told me that there used to be these.”" },
            new Goal { Name = "The Stony Bank", Site = Site.Stony, Land = "Thin soil that holds half the water.", Words = "an ancient pine beside an ancient birch", Count = w => (Pair(w), 6),
                Story = "Each spring the rain had carried a piece of the bank into the river. This spring the river ran clear. Brother Anselm laid his ear to the birch and said that he could hear it drink." },
            new Goal { Name = "The Windy Corner", Site = Site.Windy, Land = "Each autumn a gale breaks the greatest tree.", Words = "four ancient trees", Count = w => (Greatest(w, 4), 12),
                Story = "The candles in the chapel no longer blow out when the door is opened. Brother Anselm has taken an old map from the chest, and laid a pine cone on it, so that it stays flat." },

            new Goal { Name = "The Sunny Slope", Site = Site.Slope, Years = 3, Land = "The sun takes water from bare ground, and on hot days leaves lose twice as much.", Words = "three trees of four rings", Count = w => (Greatest(w, 3, 4), 12),
                Story = "A shepherd has moved her flock up from the plain. She says that the grass under the trees stays green a month longer. At night she hears an owl, and she asked the novice what it was." },
            new Goal { Name = "The Cracked Rock", Site = Site.Rock, Years = 3, Land = "Rain runs straight through it, into the deep.", Words = "three trees of four rings, each with a deep root", Count = w => (Best(w, 3, p => p.tree.tap ? Rings(p.tree, 4) : 0), 12),
                Story = "Old Wat, who burnt charcoal here as a boy, has climbed the hill on two sticks. He put his hand on the bark, and wept, and would not say why. Then he showed the novice where the deep cracks run." },
            new Goal { Name = "The Long Summer", Site = Site.Drought, Years = 3, Land = "No rain falls here from spring to autumn.", Words = "four trees of four rings, of three kinds", Count = w => (Mixed(w, 4, 3, 4), 16),
                Story = "“We cut this hill bare in eleven winters,” said Old Wat, “for the glass furnace. It made the blue window in the chapel. I never could look at it.” The next morning he looked at it." },

            new Goal { Name = "The Old Roof", Site = Site.Roof, Years = 3, Land = "The old trees on wild ground take the light from the places beside them.", Words = "two trees of four rings, and beneath each a hazel of two", Count = w => (Best(w, 2, p => Rings(p.tree) == 0 ? 0 : Rings(p.tree, 4) + (p.under.Here && p.under.kind == Kind.Find("hazel") ? Rings(p.under, 2) : 0)), 12),
                Story = "The axes never came down here. It was too steep for the carts. The novice walked for an hour without seeing the sky, and found the print of a deer, and then the deer." },
            new Goal { Name = "The Narrow Cleft", Site = Site.Cleft, Years = 4, Land = "The shadow of the cliff lies on the three places at the left.", Words = "four trees of four rings, two of them in the shadow", Count = w => (Best(w, 2, p => InShadow(w, p) ? Rings(p.tree, 4) : 0) + Best(w, 2, p => InShadow(w, p) ? 0 : Rings(p.tree, 4)), 16),
                Story = "On the cliff someone has scratched a row of short lines, one for each winter, and there are sixty-one of them. Below the last one stands a letter A. Brother Anselm was silent when he heard of it." },
            new Goal { Name = "The Hollow", Site = Site.Giant, Years = 4, Land = "One very old beech stands in the middle, and shades everything around it.", Words = "three trees of four rings of thine own, one of them a beech", Count = w => (With(w, "beech", 2, 4), 12),
                Story = "Brother Anselm let himself be carried down on a chair. “Sixty-one winters ago I picked up a seed here,” he said, “and I never dared to sow it, in case it failed. Then thou camest, and wast not afraid.”" },
        };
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
        public const int Written = 3;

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
            new Chapter { Name = "The Poor Sand", Land = new[] { 0.06f, 0.49f, 0.48f, 0.70f } },
            new Chapter { Name = "The High Frost", Land = new[] { 0.06f, 0.01f, 0.45f, 0.28f } },
            new Chapter { Name = "Inside the Leaf", Land = new[] { 0.58f, 0.50f, 0.94f, 0.73f } },
            new Chapter { Name = "The Living Wood", Land = new[] { 0.58f, 0.32f, 0.94f, 0.50f } },
            new Chapter { Name = "Old Growth", Land = new[] { 0.50f, 0.02f, 0.95f, 0.32f } },
        };
    }
}
