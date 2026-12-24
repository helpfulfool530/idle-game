using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>What a great beast does besides walking and biting. Each wood has beasts whose tricks turn its own rule against the player.</summary>
    public enum Trick { None, Scorch, Horn, Cold, Dive, Gnaw, Stone, Kneel, Burn, Rise, Hop, Dark, Song, Gale, Charge, Heal, Climb, Freeze, Heads }

    /// <summary>The creatures that scribes drew in the margins, come to eat the forest.</summary>
    public sealed class BeastKind
    {
        public string Id, Name, Note;
        public double Life, Speed;   // speed in plots a second
        public int Bite;             // harm done each second
        public int Armour;           // taken off every blow, though a blow always does at least 1
        public int Cost;             // how much of a wave it uses up
        public int Reward;           // sugar let fall
        public int From, Until = 4;  // seasons in which it comes: 0 spring to 3 winter
        public int Flock = 1;
        public bool Leaps, Boss;
        public Trick Trick;
        /// <summary>The wood that this great beast belongs to; null for the four that may come anywhere.</summary>
        public string Wood;
        /// <summary>The cards that are good against it, the best first.</summary>
        public string[] Answers;

        /// <summary>
        /// The great beast that closes a season. Every wood but the first has two of its own, for summer and for winter. The Old Heart
        /// borrows from the two woods whose nature it has this year, and keeps the last beast of the book for its winter.
        /// </summary>
        public static BeastKind Closing(int wood, int nature, int season)
        {
            string home = LiberSeminum.Wood.All[wood].Id;
            int from = season;
            if (wood == LiberSeminum.Wood.Heart && season is 1 or 2)
            {
                int first = -1, second = -1;
                foreach (var r in LiberSeminum.Wood.Natures) if ((nature & (int)r) != 0) { if (first < 0) first = (int)r; second = (int)r; }
                if (first >= 0) { home = LiberSeminum.Wood.Of((Rule)(season == 1 ? first : second)).Id; from = season == 1 ? 1 : 3; }
            }
            BeastKind any = null;
            foreach (var b in All)
            {
                if (!b.Boss) continue;
                if (b.Wood == home && b.From == from) return b;
                if (b.Wood == null && b.From == season) any = b;
            }
            return any;
        }

        /// <summary>The great beasts that a wood has of its own.</summary>
        public static List<BeastKind> Of(string wood)
        {
            var own = new List<BeastKind>();
            foreach (var b in All) if (b.Boss && (b.Wood ?? "clearing") == wood) own.Add(b);
            return own;
        }

        // A beast that closes another season than its own is made as strong as that season asks.
        static readonly double[] SeasonLife = { 100, 130, 150, 180 }, SeasonBite = { 6, 12, 20, 32 };
        public double LifeIn(int season) => Life * SeasonLife[season] / SeasonLife[From];
        public double BiteIn(int season) => Boss ? Bite * SeasonBite[season] / SeasonBite[From] : Bite;

        /// <summary>How many kinds come in crowds. They stand first in the list, the great beasts after them.</summary>
        public const int Common = 6;

        public static readonly BeastKind[] All =
        {
            new BeastKind { Id = "caterpillar", Answers = new[] { "oak", "hedgehog", "hazel" }, Name = "Caterpillar", Life = 2, Speed = 0.20, Bite = 1, Cost = 1, Reward = 1, From = 0, Until = 2, Flock = 3,
                Note = "They come in crowds and eat leaves." },
            new BeastKind { Id = "snail", Answers = new[] { "oak", "heron", "willow", "pine" }, Name = "Snail", Life = 9, Speed = 0.11, Bite = 2, Armour = 1, Cost = 3, Reward = 3, From = 0, Until = 3,
                Note = "Its shell turns weak blows aside." },
            new BeastKind { Id = "hare", Answers = new[] { "fox", "hazel", "tit" }, Name = "Hare", Life = 6, Speed = 0.42, Bite = 2, Cost = 3, Reward = 3, From = 1, Leaps = true,
                Note = "It leaps over the first tree it meets." },
            new BeastKind { Id = "beetle", Answers = new[] { "oak", "heron", "yew", "willow" }, Name = "Bark Beetle", Life = 5, Speed = 0.26, Bite = 4, Armour = 2, Cost = 4, Reward = 3, From = 1, Until = 3, Flock = 2,
                Note = "Small, hard, and quick through bark." },
            new BeastKind { Id = "stag", Answers = new[] { "yew", "willow", "heron", "owl" }, Name = "Stag", Life = 45, Speed = 0.17, Bite = 9, Cost = 11, Reward = 12, From = 2,
                Note = "It strips the bark of anything in its way." },
            new BeastKind { Id = "wolf", Answers = new[] { "yew", "owl", "heron", "pine" }, Name = "Frost Wolf", Life = 26, Speed = 0.36, Bite = 7, Armour = 1, Cost = 8, Reward = 8, From = 3,
                Note = "It runs with the snow." },

            new BeastKind { Id = "greatsnail", Answers = new[] { "oak", "heron", "willow", "pine", "hazel" }, Name = "The Great Snail", Life = 100, Speed = 0.07, Bite = 6, Armour = 1, Reward = 40, From = 0, Until = 1, Boss = true,
                Note = "It carries a castle, and does not hurry." },
            new BeastKind { Id = "drake", Answers = new[] { "rowan", "owl", "juniper", "tit", "pine" }, Name = "The Fire Drake", Life = 130, Speed = 0.09, Bite = 12, Armour = 2, Reward = 120, From = 1, Until = 2, Boss = true, Trick = Trick.Scorch,
                Note = "Its breath scorches every tree in the row before it." },
            new BeastKind { Id = "hareking", Answers = new[] { "fox", "oak", "hedgehog", "hazel" }, Name = "The Hare King", Life = 150, Speed = 0.09, Bite = 20, Armour = 3, Reward = 300, From = 2, Until = 3, Boss = true, Trick = Trick.Horn,
                Note = "He sounds his horn, and hares come running." },
            new BeastKind { Id = "wyrm", Answers = new[] { "rowan", "owl", "juniper", "pine" }, Name = "The Frost Wyrm", Life = 180, Speed = 0.08, Bite = 32, Armour = 4, Reward = 800, From = 3, Until = 4, Boss = true, Trick = Trick.Cold,
                Note = "Trees near it fall asleep in the cold." },

            // Two for each wood of the valley. Their life is found by Tools/check beasts, so that none is much harder than another.
            Summer("stream", "pike", "The Great Pike", 160, 0.09, Trick.Dive, "It swims up the front row, and dives where no blow can reach it.", "rowan", "knight", "owl", "oak", "pine"),
            Winter("stream", "beaver", "The Beaver Abbot", 255, 0.08, Trick.Gnaw, "Every few seconds he gnaws half through the tree before him.", "pine", "rowan", "oak", "owl"),
            Summer("hill", "cockatrice", "The Cockatrice", 125, 0.09, Trick.Stone, "It looks at your strongest tree, and for a while the tree is stone.", "rowan", "hazel", "oak", "pine"),
            Winter("hill", "giant", "The Stone Giant", 245, 0.08, Trick.Kneel, "When he kneels he is only a rock, and most blows glance off.", "owl", "oak", "pine", "rowan"),
            Summer("heath", "salamander", "The Salamander", 155, 0.09, Trick.Burn, "It walks in its own fire, and burns the trees on every side of it.", "rowan", "juniper", "oak", "pine"),
            Winter("heath", "phoenix", "The Phoenix", 180, 0.08, Trick.Rise, "Drive her off, and she rises once more out of her ashes.", "juniper", "rowan", "owl", "oak", "pine"),
            Summer("dell", "toadking", "The Toad King", 110, 0.09, Trick.Hop, "He hops over whatever stands in his way.", "yew", "pine", "juniper", "oak"),
            Winter("dell", "nightmare", "The Night Mare", 185, 0.08, Trick.Dark, "She brings the dark with her: only what stands close by can strike her.", "yew", "oak", "fox", "pine", "hazel"),
            Summer("cliff", "siren", "The Siren", 160, 0.09, Trick.Song, "While she sings, the animals in your trees forget their work.", "rowan", "juniper", "pine", "oak"),
            Winter("cliff", "griffin", "The Storm Griffin", 240, 0.08, Trick.Gale, "Its wings beat a gale that hurts every tree with fewer than two others beside it.", "threads", "juniper", "rowan", "pine"),
            Summer("park", "boar", "The King's Boar", 140, 0.09, Trick.Charge, "It lowers its head and charges.", "rowan", "juniper", "pine", "oak"),
            Winter("park", "unicorn", "The White Unicorn", 165, 0.08, Trick.Heal, "Its horn heals its wounds, until it begins to rage.", "rowan", "knight", "juniper", "owl", "pine"),
            Summer("pass", "ibex", "The Great Ibex", 170, 0.09, Trick.Climb, "It leaps from row to row.", "rowan", "juniper", "hart", "yew", "pine"),
            Winter("pass", "winterking", "The Winter King", 140, 0.08, Trick.Freeze, "One bare tree after another freezes, until he is gone. Evergreens stand it.", "juniper", "hart", "pine", "yew"),
            Winter("heart", "sevenheads", "The Seven-Headed Beast", 200, 0.08, Trick.Heads, "Each of its heads knows the trick of another great beast.", "juniper", "rowan", "yew", "hart", "pine"),
        };

        static BeastKind Summer(string wood, string id, string name, double life, double speed, Trick trick, string note, params string[] answers) =>
            new BeastKind { Id = id, Name = name, Wood = wood, Life = life, Speed = speed, Trick = trick, Note = note, Answers = answers, Bite = 12, Armour = 2, Reward = 120, From = 1, Until = 2, Boss = true };
        static BeastKind Winter(string wood, string id, string name, double life, double speed, Trick trick, string note, params string[] answers) =>
            new BeastKind { Id = id, Name = name, Wood = wood, Life = life, Speed = speed, Trick = trick, Note = note, Answers = answers, Bite = 32, Armour = 4, Reward = 800, From = 3, Until = 4, Boss = true };

        public static int Find(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
            throw new System.Collections.Generic.KeyNotFoundException(id);
        }
    }
}
