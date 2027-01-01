using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>What the almanac may say of a wood that is sown on ground where one has fallen before: a blessing, and what it costs.</summary>
    public sealed class Portent
    {
        public readonly string Id, Name, Words;
        /// <summary>What must have been found out before it can come up.</summary>
        public readonly Power Needs;
        /// <summary>The first and the last ground on which it can come up.</summary>
        readonly Site from, to;
        Portent(string id, string name, string words, Power needs = Power.Rings, Site from = Site.Glade, Site to = Site.Court) { Id = id; Name = name; Words = words; Needs = needs; this.from = from; this.to = to; }
        public bool Fits(Wood w) => w.Site >= from && w.Site <= to;

        public const int HermitsPurse = 0, LateBell = 1, OldClearing = 2, BrightYears = 3, WetYears = 4, OldStock = 5, BlackSoil = 6, TwoGifts = 7, ThinBark = 8, Fellowship = 9, Hares = 10, KindReeve = 11, MushroomYear = 12, LongAutumn = 13, DeepSnow = 14, SoftVeil = 15, TwoHelpers = 16;

        public static readonly IReadOnlyList<Portent> All = new[]
        {
            new Portent("purse", "The Hermit's Purse", "Begin with 120 more sugar. The storm comes a year sooner."),
            new Portent("bell", "The Late Bell", "The storm comes two years later. Each hand of gifts has one card less."),
            new Portent("clearing", "The Old Clearing", "Two more places lie open. Clearing any other costs twice as much.", Power.Company),
            new Portent("bright", "Bright Years", "4 more rays fall on every place. Each place gathers 3 less water."),
            new Portent("wet", "Weeping Skies", "Each place gathers 6 more water. 3 fewer rays fall on it."),
            new Portent("stock", "The Old Stock", "The first tree is young from the day it is sown. Every ring costs 12 sugar more."),
            new Portent("soil", "Black Soil", "The soil is 3 parts richer everywhere. The wood begins without any sugar.", Power.Soil),
            new Portent("gifts", "The Generous Spring", "The first ring of each tree brings two gifts. The second brings none."),
            new Portent("bark", "Thin Bark", "Every ring costs a sixth less. Each autumn a gale breaks the greatest tree."),
            new Portent("fellowship", "Good Fellowship", "Company of another kind gives 4 sugar, not 2. Rich soil gives none.", Power.Company),
            new Portent("hares", "The Year of Hares", "All seeds are free. Growing leaves costs a third more.", Power.Company),
            new Portent("reeve", "The Kind Reeve", $"The soil feeds {Wood.ReeveFeeds} more leaves in every place. Leaf mould costs twice as much.", Power.Food, Site.Raked, Site.Needles),
            new Portent("mushrooms", "The Mushroom Year", "Every place is joined to the threads from the start. Each gathers 3 less water.", Power.Threads, Site.Raked, Site.Needles),
            new Portent("autumn", "The Long Autumn", "No frost comes before the last night of autumn. In spring it comes twice as often.", Power.Fall, Site.Meadow, Site.Ridge),
            new Portent("snow", "Deep Snow", "Under it the ground never freezes. Each winter it breaks boughs of every tree but the spruce.", Power.Store, Site.Meadow, Site.Ridge),
            new Portent("veil", "The Soft Veil", $"Glare burns nothing. {Wood.VeilTakes} fewer rays fall on every place.", Power.Shield, Site.Wall),
            new Portent("helpers", "Two Helpers at the Door", $"Every leaf has one hand more. Every tree burns {Wood.HelpersBurn} more sugar a day.", Power.Hands, Site.Mist),
        };
    }
}
