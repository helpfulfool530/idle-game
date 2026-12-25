using System;
using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>What makes one land unlike another. The Old Heart has two of these each year.</summary>
    [Flags]
    public enum Rule { None = 0, Wet = 1, Stony = 2, Fire = 4, Dark = 8, Windy = 16, Deer = 32, Frost = 64 }

    /// <summary>
    /// One of the nine woods of the valley. Each is grown from its own First Pine, with its own trunk and its own old trees,
    /// and has one rule that changes what is worth planting where.
    /// </summary>
    public sealed class Wood
    {
        public string Id, Name, Place, Says, Advice;
        public Rule Rule;
        public int Old;              // old trees that make it an old growth forest
        public string Finds;         // the card that joins the packets when it is finished
        public double X, Y;          // where it lies on the wide map of the valley, 0 to 1 from the top left
        public double TallX, TallY;  // and on the map for an upright page

        public static readonly IReadOnlyList<Wood> All = new List<Wood>
        {
            new Wood { Id = "clearing", Name = "The Clearing", Place = "Open ground in the middle of the valley", Old = 5, Finds = "bees", X = 0.5, Y = 0.84, TallX = 0.5, TallY = 0.86,
                Says = "Good earth, and room for every kind.",
                Advice = "Put many kinds side by side." },
            new Wood { Id = "stream", Name = "The Stream Bank", Place = "Where the valley's water runs", Old = 6, Rule = Rule.Wet, Finds = "heron", X = 0.17, Y = 0.86, TallX = 0.17, TallY = 0.77,
                Says = "The front row is wet. Alder and willow there have twice the leaves, every other tree half.",
                Advice = "Alder and willow in front, the rest behind." },
            new Wood { Id = "hill", Name = "The Stony Hill", Place = "Thin soil over rock", Old = 7, Rule = Rule.Stony, Finds = "juniper", X = 0.755, Y = 0.58, TallX = 0.56, TallY = 0.4,
                Says = "Trees do not grow by themselves, unless an alder or golden threads are beside them.",
                Advice = "Alders feed the soil, and a second card always grows a tree." },
            new Wood { Id = "heath", Name = "The Burnt Heath", Place = "Dry ground that remembers fire", Old = 8, Rule = Rule.Fire, Finds = "fox", X = 0.88, Y = 0.83, TallX = 0.85, TallY = 0.55,
                Says = "Every summer a fire runs through. Seedlings and saplings burn, the rest lose half their life, and the ash gives each tree left a stage or a bough.",
                Advice = "Have full trees standing by midsummer." },
            new Wood { Id = "dell", Name = "The Dark Dell", Place = "A steep hollow where the sun is a visitor", Old = 8, Rule = Rule.Dark, Finds = "holly", X = 0.065, Y = 0.65, TallX = 0.12, TallY = 0.52,
                Says = "Only the back row and the First Pine stand in the sun. All other places are in shade.",
                Advice = "Hazel, beech and yew like the shade." },
            new Wood { Id = "cliff", Name = "The Sea Cliff", Place = "The last land before the water", Old = 9, Rule = Rule.Windy, Finds = "wind", X = 0.775, Y = 0.17, TallX = 0.9, TallY = 0.31,
                Says = "Bad weather comes twice in every season.",
                Advice = "Leave no tree with fewer than two others beside it." },
            new Wood { Id = "park", Name = "The King's Park", Place = "Walled long ago, for the hunt", Old = 9, Rule = Rule.Deer, Finds = "hart", X = 0.475, Y = 0.56, TallX = 0.42, TallY = 0.62,
                Says = "Stags come in every season. Every 20 creatures driven off let a packet fall, not every 40.",
                Advice = "Willow and yew hurt whatever strips their bark." },
            new Wood { Id = "pass", Name = "The High Pass", Place = "Snow on both sides of it", Old = 9, Rule = Rule.Frost, Finds = "greenman", X = 0.545, Y = 0.17, TallX = 0.3, TallY = 0.14,
                Says = "Spring is short, and winter is almost twice as long.",
                Advice = "Pine, yew, juniper and holly make sugar in the snow." },
            new Wood { Id = "heart", Name = "The Old Heart", Place = "Where the first forest stood", Old = 9, Finds = "", X = 0.17, Y = 0.42, TallX = 0.58, TallY = 0.22,
                Says = "Every year it takes the nature of two other woods.",
                Advice = "Everything you have learned." },
        };

        public const int Heart = 8;
        /// <summary>How many unfinished woods may be chosen from at one time, once the Clearing is grown.</summary>
        public const int OpenAtOnce = 2;

        public static readonly Rule[] Natures = { Rule.Wet, Rule.Stony, Rule.Fire, Rule.Dark, Rule.Windy, Rule.Deer, Rule.Frost };

        /// <summary>The wood that has a nature by itself.</summary>
        public static Wood Of(Rule r) { foreach (var w in All) if (w.Rule == r && r != Rule.None) return w; return All[0]; }

        public static int Find(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
            throw new KeyNotFoundException(id);
        }
    }
}
