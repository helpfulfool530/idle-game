namespace LiberSeminum
{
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
        /// <summary>The cards that are good against it, the best first.</summary>
        public string[] Answers;

        /// <summary>The great beast that closes a season.</summary>
        public static BeastKind Closing(int season)
        {
            foreach (var b in All) if (b.Boss && b.From == season) return b;
            return null;
        }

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
            new BeastKind { Id = "drake", Answers = new[] { "rowan", "owl", "juniper", "tit", "pine" }, Name = "The Fire Drake", Life = 130, Speed = 0.09, Bite = 12, Armour = 2, Reward = 120, From = 1, Until = 2, Boss = true,
                Note = "Its breath scorches every tree in the row before it." },
            new BeastKind { Id = "hareking", Answers = new[] { "fox", "oak", "hedgehog", "hazel" }, Name = "The Hare King", Life = 150, Speed = 0.09, Bite = 20, Armour = 3, Reward = 300, From = 2, Until = 3, Boss = true,
                Note = "He sounds his horn, and hares come running." },
            new BeastKind { Id = "wyrm", Answers = new[] { "rowan", "owl", "juniper", "pine" }, Name = "The Frost Wyrm", Life = 180, Speed = 0.08, Bite = 32, Armour = 4, Reward = 800, From = 3, Until = 4, Boss = true,
                Note = "Trees near it fall asleep in the cold." },
        };

        public static int Find(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
            throw new System.Collections.Generic.KeyNotFoundException(id);
        }
    }
}
