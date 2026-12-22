using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>What an upgrade unique to one species does. Rules live in <see cref="Forest"/>.</summary>
    public enum GiftKind
    {
        Resin, Cones, Evergreen,
        VellumBark, SilverBark, SwiftGrowth,
        Heartwood, Acorns, Shelter,
        WeepingBoughs, MorningDew, Riverbank,
        DeepTime, Elders, Blessing,
    }

    public sealed class Gift
    {
        public readonly GiftKind Kind;
        public readonly string Name, Effect;
        public readonly double BaseCost, CostGrowth;
        public readonly int Max;

        /// <param name="baseCost">Before the species' own cost scale is applied.</param>
        public Gift(GiftKind kind, string name, string effect, double baseCost, double growth, int max)
        {
            Kind = kind; Name = name; Effect = effect;
            BaseCost = baseCost; CostGrowth = growth; Max = max;
        }
    }

    public sealed class Species
    {
        public string Id, Name, Latin, Lore, LeafWord;
        /// <summary>Light needed to sow it.</summary>
        public double SowCost;
        /// <summary>Stage the previous species must have reached before this one can be sown.</summary>
        public int NeedsPreviousStage;
        /// <summary>Multiplies every growth cost of this species.</summary>
        public double CostScale;
        /// <summary>Light per second of a single leaf.</summary>
        public double LeafLight;
        public Gift[] Gifts;

        /// <summary>To add a species: add an entry here, a painter in TreePainter, and a sky in Tools/art.</summary>
        public static readonly IReadOnlyList<Species> All = new[]
        {
            new Species
            {
                Id = "pine", Name = "Pine", Latin = "Pinus", LeafWord = "Needles",
                Lore = "First in the wood, and green when all else sleepeth.",
                SowCost = 0, NeedsPreviousStage = 0, CostScale = 1, LeafLight = 0.3,
                Gifts = new[]
                {
                    new Gift(GiftKind.Resin, "Resin", "Each gathering by hand also yields 1% of thy light per second", 150, 2.6, 10),
                    new Gift(GiftKind.Cones, "Pine Cones", "The whole forest yields 5% more light", 1500, 2.4, 20),
                    new Gift(GiftKind.Evergreen, "Evergreen", "Gather 10% more of the light that falls while thou art away", 8000, 4, 5),
                },
            },
            new Species
            {
                Id = "birch", Name = "Birch", Latin = "Betula", LeafWord = "Leaves",
                Lore = "Pale as vellum, and swift to claim the open ground.",
                SowCost = 4000, NeedsPreviousStage = 2, CostScale = 150, LeafLight = 7,
                Gifts = new[]
                {
                    new Gift(GiftKind.SwiftGrowth, "Swift Growth", "The Birch yields 30% more light", 120, 2.3, 20),
                    new Gift(GiftKind.VellumBark, "Vellum Bark", "All growth in the forest costs 3% less", 700, 2.8, 10),
                    new Gift(GiftKind.SilverBark, "Silver Bark", "Every other tree yields 6% more light", 2500, 2.4, 20),
                },
            },
            new Species
            {
                Id = "oak", Name = "Oak", Latin = "Quercus", LeafWord = "Leaves",
                Lore = "Slow to rise and slower to fall; a king among trees.",
                SowCost = 1e6, NeedsPreviousStage = 2, CostScale = 30e3, LeafLight = 300,
                Gifts = new[]
                {
                    new Gift(GiftKind.Heartwood, "Heartwood", "Each ring of the Oak's trunk adds 3% more to its light", 150, 2.6, 15),
                    new Gift(GiftKind.Acorns, "Acorns", "Once a minute an acorn falls, worth 5 seconds of light", 700, 2.6, 12),
                    new Gift(GiftKind.Shelter, "Shelter", "The whole forest yields 2% more for each age of the Oak", 2500, 2.6, 15),
                },
            },
            new Species
            {
                Id = "willow", Name = "Willow", Latin = "Salix", LeafWord = "Leaves",
                Lore = "She weepeth by the water, and creatures come to listen.",
                SowCost = 150e6, NeedsPreviousStage = 2, CostScale = 4e6, LeafLight = 20e3,
                Gifts = new[]
                {
                    new Gift(GiftKind.WeepingBoughs, "Weeping Boughs", "Each branch of the Willow adds 2% more to its light", 150, 2.5, 15),
                    new Gift(GiftKind.MorningDew, "Morning Dew", "Gathering by hand yields 50% more", 700, 2.4, 20),
                    new Gift(GiftKind.Riverbank, "Riverbank", "Creatures of the margin come sooner and bring 20% more", 2500, 2.8, 10),
                },
            },
            new Species
            {
                Id = "yew", Name = "Yew", Latin = "Taxus", LeafWord = "Needles",
                Lore = "Older than the abbey, and it shall outlast the book.",
                SowCost = 30e9, NeedsPreviousStage = 2, CostScale = 900e6, LeafLight = 2e6,
                Gifts = new[]
                {
                    new Gift(GiftKind.DeepTime, "Deep Time", "The longer the Yew hath stood, the more light it yields", 150, 2.6, 15),
                    new Gift(GiftKind.Elders, "Elders", "The Yew yields 10% more for each Ancient tree", 700, 2.6, 15),
                    new Gift(GiftKind.Blessing, "Blessing", "The whole forest yields 8% more light", 2500, 2.4, 20),
                },
            },
        };
    }
}
