using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>Everything a species or a gift can change. Each multiplies one number in <see cref="TreeYear"/>.</summary>
    public enum Trait { Light, Air, Water, Loss, Upkeep, Spread, Growth, Start, Seeds, Cold }

    /// <summary>A lasting strength bought with seeds. Each level multiplies a trait.</summary>
    public sealed class Gift
    {
        /// <summary>Its emblem is gift_ and this.</summary>
        public readonly string Id;
        public readonly string Name, Effect;
        public readonly Trait Trait;
        public readonly double PerLevel, BaseCost, CostGrowth;
        public readonly int Max;

        public Gift(string id, string name, string effect, Trait trait, double perLevel, double cost, double growth, int max)
        {
            Id = id; Name = name; Effect = effect; Trait = trait; PerLevel = perLevel; BaseCost = cost; CostGrowth = growth; Max = max;
        }
    }

    public sealed class Species
    {
        public string Id, Name, Latin, Lore, Nature, LeafWord, SeedWord;
        /// <summary>How it closes its year in autumn, and the same as a condition.</summary>
        public string CloseWord = "Call leaves home", IfClosed = "if the leaves come home now";
        public int SeedCost;
        public (Trait trait, double times)[] Traits;
        public Gift[] Gifts;
        /// <summary>Colour its leaves turn before they fall; 0 for evergreens.</summary>
        public int Autumn;

        /// <summary>To add a species: add an entry here, a look in TreePainter, and a sky in Tools/art.</summary>
        public static readonly IReadOnlyList<Species> All = new[]
        {
            new Species
            {
                Id = "pine", Name = "Pine", Latin = "Pinus", LeafWord = "Needles", SeedWord = "Cones", CloseWord = "Open the cones", IfClosed = "if the cones open today", SeedCost = 0,
                Lore = "First in the wood, and green when all else sleepeth.",
                Nature = "Thin waxed needles: loses little water and works on in the cold, but gathers light slowly.",
                Traits = new[] { (Trait.Light, 0.92), (Trait.Loss, 0.75), (Trait.Cold, 1.6) },
                Gifts = new[]
                {
                    new Gift("waxed", "Waxed Needles", "Loses 8% less water", Trait.Loss, 0.92, 6, 1.7, 5),
                    new Gift("wintergreen", "Winter Green", "Makes 15% more sugar in the cold", Trait.Cold, 1.15, 9, 1.7, 5),
                },
            },
            new Species
            {
                Id = "birch", Name = "Birch", Latin = "Betula", LeafWord = "Leaves", SeedWord = "Catkins", SeedCost = 20, Autumn = 0xE0B030,
                Lore = "Pale as vellum, and swift to claim the open ground.",
                Nature = "A pioneer: grows fast in full sun, but burns more sugar to live.",
                Traits = new[] { (Trait.Light, 1.12), (Trait.Growth, 1.2), (Trait.Upkeep, 1.25) },
                Gifts = new[]
                {
                    new Gift("shoots", "Swift Shoots", "Grows 7% more from the same sugar", Trait.Growth, 1.07, 12, 1.7, 5),
                    new Gift("winged", "Winged Seeds", "Bears 10% more seeds", Trait.Seeds, 1.10, 15, 1.7, 5),
                },
            },
            new Species
            {
                Id = "oak", Name = "Oak", Latin = "Quercus", LeafWord = "Leaves", SeedWord = "Acorns", SeedCost = 50, Autumn = 0xB5652B,
                Lore = "Slow to rise and slower to fall; a king among trees.",
                Nature = "Deep roots find water in drought, and its acorns are many, but it grows slowly.",
                Traits = new[] { (Trait.Water, 1.4), (Trait.Seeds, 1.3), (Trait.Growth, 0.9) },
                Gifts = new[]
                {
                    new Gift("taproot", "Taproot", "Draws 12% more water", Trait.Water, 1.12, 25, 1.7, 5),
                    new Gift("mast", "Mast Year", "Bears 12% more seeds", Trait.Seeds, 1.12, 30, 1.7, 5),
                },
            },
            new Species
            {
                Id = "willow", Name = "Willow", Latin = "Salix", LeafWord = "Leaves", SeedWord = "Catkins", SeedCost = 100, Autumn = 0xE6C84A,
                Lore = "She weepeth by the water, and creatures come to listen.",
                Nature = "Wide pores drink in the air and make sugar quickly, but water pours out of them.",
                Traits = new[] { (Trait.Air, 1.35), (Trait.Light, 1.15), (Trait.Loss, 1.45), (Trait.Water, 1.15) },
                Gifts = new[]
                {
                    new Gift("river", "River Roots", "Draws 14% more water", Trait.Water, 1.14, 45, 1.7, 5),
                    new Gift("crown", "Broad Crown", "Branches spread 9% more leaves", Trait.Spread, 1.09, 55, 1.7, 5),
                },
            },
            new Species
            {
                Id = "yew", Name = "Yew", Latin = "Taxus", LeafWord = "Needles", SeedWord = "Berries", CloseWord = "Feed the birds", IfClosed = "if the birds feed today", SeedCost = 180,
                Lore = "Older than the abbey, and it shall outlast the book.",
                Nature = "Made for shade: its leaves work well beneath each other, and it lives on very little.",
                Traits = new[] { (Trait.Spread, 1.45), (Trait.Upkeep, 0.7), (Trait.Cold, 1.4), (Trait.Growth, 0.85) },
                Gifts = new[]
                {
                    new Gift("shade", "Shade Leaves", "Branches spread 10% more leaves", Trait.Spread, 1.10, 80, 1.7, 5),
                    new Gift("slow", "Slow Heart", "Burns 10% less sugar to live", Trait.Upkeep, 0.90, 95, 1.7, 5),
                },
            },
        };

        /// <summary>Gifts every tree inherits, whatever its kind.</summary>
        public static readonly IReadOnlyList<Gift> Common = new[]
        {
            new Gift("start", "Greater Seed", "Trees begin 20% larger", Trait.Start, 1.20, 4, 1.55, 8),
            new Gift("light", "Chlorophyll", "Leaves catch 8% more light", Trait.Light, 1.08, 5, 1.6, 8),
            new Gift("air", "Many Pores", "Leaves take in 8% more air", Trait.Air, 1.08, 5, 1.6, 8),
            new Gift("fungus", "Root Fungus", "Roots draw 10% more water", Trait.Water, 1.10, 5, 1.6, 8),
            new Gift("heartwood", "Heartwood", "Trees burn 7% less sugar to live", Trait.Upkeep, 0.93, 6, 1.6, 8),
            new Gift("harvest", "Full Harvest", "Trees bear 12% more seeds", Trait.Seeds, 1.12, 8, 1.7, 8),
        };
    }
}
