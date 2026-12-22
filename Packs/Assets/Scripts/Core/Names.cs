using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>What the villagers called their old trees, and what the scribe wrote in the margin.</summary>
    public static class Names
    {
        static readonly string[] Trees =
        {
            "Old Hob", "The Leaning Widow", "Gallows Tom", "Dame Marjory", "The King's Elbow", "Nine Men's Shade",
        };

        static readonly string[] Margin =
        {
            "The cat has walked on this page. It is staying.",
            "That snail was not here yesterday.",
        };

        /// <summary>A name no old tree has yet.</summary>
        public static string Next(List<OldTree> old)
        {
            var dice = new System.Random();
            for (int i = 0; i < 50; i++)
            {
                string n = Trees[dice.Next(Trees.Length)];
                if (!old.Exists(o => o.name == n)) return n;
            }
            return "Old " + Scribe.Roman(old.Count + 1);
        }

        public static string Remark(int n) => Margin[(n % Margin.Length + Margin.Length) % Margin.Length];
    }
}
