using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>
    /// What the rings of past years give to every year after. Each is a plain whole number, and each says what it does
    /// in things you can count: one more card, two more leaves, ten more life.
    /// </summary>
    public sealed class Boon
    {
        public string Id, Name, Does, Icon;
        public int Circle;           // which circle of the trunk it is carved in, from the heart outward
        public int Price;

        /// <summary>How many boons must be carved before each circle opens.</summary>
        public static readonly int[] Opens = { 0, 2, 7, 14 };

        public static readonly IReadOnlyList<Boon> All = new List<Boon>
        {
            // the heart
            new Boon { Circle = 0, Price = 4, Id = "purse", Name = "Winter Store", Icon = "longday", Does = "Begin each year with 40 sugar." },
            new Boon { Circle = 0, Price = 5, Id = "resin1", Name = "Thick Resin", Icon = "pine", Does = "Pines strike 1 harder at every stage." },
            new Boon { Circle = 0, Price = 6, Id = "heart1", Name = "Deep Roots", Icon = "pine", Does = "The First Pine has 40 more life." },

            // the second circle
            new Boon { Circle = 1, Price = 9, Id = "fourth", Name = "A Fuller Packet", Icon = "packet", Does = "Every packet holds one more card." },
            new Boon { Circle = 1, Price = 8, Id = "birch1", Name = "Birch Leaves", Icon = "birch", Does = "Birches have 2 more leaves at every stage." },
            new Boon { Circle = 1, Price = 8, Id = "hazel1", Name = "Hard Nuts", Icon = "hazel", Does = "Hazels strike 1 harder at every stage." },
            new Boon { Circle = 1, Price = 9, Id = "gild1", Name = "Gold Leaf", Icon = "gold", Does = "One card in 12 is gilded, not one in 25." },
            new Boon { Circle = 1, Price = 10, Id = "start2", Name = "A Good Start", Icon = "pine", Does = "The First Pine begins the year as a full tree." },
            new Boon { Circle = 1, Price = 10, Id = "price1", Name = "Friend of the Seedsman", Icon = "packet", Does = "Packets cost 5 sugar less, down to 5." },

            // the third circle
            new Boon { Circle = 2, Price = 18, Id = "alder1", Name = "Root Knots", Icon = "alder", Does = "Alders feed one more leaf for every stage." },
            new Boon { Circle = 2, Price = 18, Id = "willow1", Name = "Bitter Bark", Icon = "willow", Does = "Willows hurt biters by 4 more." },
            new Boon { Circle = 2, Price = 20, Id = "mixed", Name = "Many Kinds Together", Icon = "threads", Does = "Each different kind beside a tree gives it 2 leaves a stage, not 1." },
            new Boon { Circle = 2, Price = 16, Id = "nests", Name = "More Nests", Icon = "tit", Does = "Helpers strike twice as often." },
            new Boon { Circle = 2, Price = 22, Id = "oak1", Name = "A Mast Year", Icon = "oak", Does = "Oaks strike 6 harder at every stage." },
            new Boon { Circle = 2, Price = 22, Id = "sapling", Name = "Strong Seed", Icon = "hazel", Does = "Every tree is planted as a sapling." },
            new Boon { Circle = 2, Price = 24, Id = "heart2", Name = "Heartwood", Icon = "pine", Does = "The First Pine has 150 more life." },

            // the bark
            new Boon { Circle = 3, Price = 38, Id = "fifth", Name = "The Fullest Packet", Icon = "packet", Does = "Every packet holds one more card again." },
            new Boon { Circle = 3, Price = 36, Id = "gild2", Name = "Burnished Gold", Icon = "gold", Does = "One card in 6 is gilded." },
            new Boon { Circle = 3, Price = 34, Id = "yew1", Name = "Old Poison", Icon = "yew", Does = "Yews hurt biters by 15 more." },
            new Boon { Circle = 3, Price = 34, Id = "rowan1", Name = "More Thrushes", Icon = "rowan", Does = "Rowans strike 8 harder at every stage." },
            new Boon { Circle = 3, Price = 40, Id = "autumn", Name = "Calling Home", Icon = "autumn", Does = "When autumn ends, each fallen leaf gives 30 sugar, not 10." },
            new Boon { Circle = 3, Price = 44, Id = "beech1", Name = "Leaves of Two Makes", Icon = "beech", Does = "Beeches have 8 more leaves at every stage." },
        };

        public static int Find(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
            throw new KeyNotFoundException(id);
        }
    }
}
