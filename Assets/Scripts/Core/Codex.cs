using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>Lasting help that black earth can write into the book, for every wood after.</summary>
    public sealed class Leaf
    {
        public readonly string Id, Name, Words;
        /// <summary>How many woods must stand before it can be written.</summary>
        public readonly int Needs;
        /// <summary>Black earth for each time it can be written.</summary>
        public readonly int[] Prices;
        Leaf(string id, string name, string words, int needs, params int[] prices) { Id = id; Name = name; Words = words; Needs = needs; Prices = prices; }

        public const int Seedbag = 0, Dew = 1, Green = 2, Peace = 3, Saw = 4, Glade = 5, Survivor = 6, Cards = 7,
            Barrel = 8, Wary = 9, Almanac = 10, Redraw = 11, Steward = 12, Hurdle = 13, Cart = 14, Memory = 15, Barrow = 16, Threads = 17, Cellar = 18, Straw = 19, Eleventh = 20, QuickHands = 21;
        public const int BagHolds = 25, DewGives = 2, HurdleDays = 20;

        public static readonly IReadOnlyList<Leaf> All = new[]
        {
            new Leaf("seedbag", "A Fuller Seed Bag", $"Each wood begins with {BagHolds} more sugar.", 0, 4, 9, 18),
            new Leaf("dew", "Morning Dew", $"Every place gathers {DewGives} more water a day.", 0, 6, 14),
            new Leaf("green", "Greener Leaves", "Every plant at work makes 1 more sugar a day.", 0, 8, 18, 34),
            new Leaf("peace", "A Longer Peace", "The great storm comes a year later.", 1, 10, 22, 40),
            new Leaf("saw", "The Forester's Axe", "Clearing a place costs half the sugar.", 1, 18),
            new Leaf("glade", "A Wider Glade", "Each wood begins with one more place cleared.", 2, 26),
            new Leaf("survivor", "The One That Stood", "The greatest tree lives on, young again, in the next wood.", 2, 30),
            new Leaf("cards", "A Fourth Card", "Choose from four gifts, not three.", 2, 36),
            new Leaf("barrel", "The Rain Barrel", $"Once in each season, pour {Wood.BarrelHolds} water on a place of thy choice.", 3, 30),
            new Leaf("wary", "Wary Leaves", "Each tree sets its own pores by the day, as the soil allows.", 4, 44),
            new Leaf("almanac", "A Thicker Almanac", "It lies open at three portents, not two.", 4, 50),
            new Leaf("redraw", "A Second Thought", "Once in each wood, send back a hand of gifts and draw anew.", 5, 60, 100),
            new Leaf("steward", "The Steward", "He saves for the next ring of every tree in his care, and pays for it.", 6, 90),
            new Leaf("hurdle", "The First Litter", $"The ground of a new wood is covered for its first {HurdleDays} days.", 5, 55),
            new Leaf("cart", "The Woodman's Cart", $"A felled tree brings {Wood.CartPays} sugar for each of its rings.", 4, 40),
            new Leaf("memory", "A Long Memory", "The tree that lives on in the next wood keeps all its gifts.", 6, 80),
            new Leaf("barrow", "The Abbey's Barrow", "The first barrow of leaf mould in each year costs nothing.", 10, 70),
            new Leaf("threads", "Old Threads", "In a new wood, the three places in the middle are joined to the threads.", 11, 90),
            new Leaf("cellar", "A Deeper Cellar", "Leaves called in fill the store to the brim, and frost leaves a third of it.", 13, 90),
            new Leaf("straw", "Straw Around the Stem", "Once in each year, a night of frost does no harm.", 14, 110),
            new Leaf("eleventh", "The Eleventh Hand", "In the garden, one more hand is at work in every leaf.", 16, 120),
            new Leaf("quick", "Hands That Learn", "In the garden, the hands of a leaf can be shared out anew on any day.", 17, 100),
        };
    }

    /// <summary>Everything that is saved: the wood that grows now, and what the woods before it have left.</summary>
    [Serializable]
    public class CodexState
    {
        public int version = 4;
        public int earth, earthEver, woods, bestEarth;
        /// <summary>How many riddles are answered, and how many woods stand for good.</summary>
        public int found, standing;
        /// <summary>Whether the next riddle has shown itself, and how many trials went wrong in all.</summary>
        public bool riddle;
        public int wrong;
        public bool finished;
        public int survivor = -1;
        public List<int> survivorGifts = new List<int>();
        public int[] leaves = Array.Empty<int>();
        public bool growing;
        public WoodState wood = new WoodState();
        public double played;
        public int pace = 1;
        /// <summary>Whether the player has let the days hurry by at least once, and whether the sound is off.</summary>
        public bool skipped, mute;
        /// <summary>How many chapters have been opened, how often this ground has been tried, and the way taken where a riddle had two answers, counted from one.</summary>
        public int told, tries, siege, race, purse, buds, make;
        /// <summary>How the hands of the leaves were shared out in the last wood on this ground.</summary>
        public int[] green = new int[0], gold = new int[0];
    }

    /// <summary>What passes from one wood to the next: black earth, what has been found out, the woods that stand, and lasting help.</summary>
    public sealed class Codex
    {
        public readonly CodexState S;
        /// <summary>The wood that is growing, or null between woods.</summary>
        public Wood Wood { get; private set; }

        public Codex(CodexState state = null)
        {
            S = state ?? new CodexState();
            var fit = new int[Leaf.All.Count];
            if (S.leaves != null) Array.Copy(S.leaves, fit, Math.Min(S.leaves.Length, fit.Length));
            S.leaves = fit;
            if (S.growing && (S.wood == null || S.wood.places.Count != Wood.Places)) S.growing = false;
            if (S.growing) Take(new Wood(S.wood));
        }

        /// <summary>A book as it is when a chapter opens, counted from none, for whoever looks into a later chapter first:
        /// every riddle before it is answered, and the help that can be had by then is written, except what the last woods brought.</summary>
        public static CodexState Opening(int chapter)
        {
            int standing = chapter * Goal.PerChapter, found = Discovery.First(chapter);
            int Way(Power of) => (int)of < found ? 1 : 0;
            var s = new CodexState { found = found, standing = standing, told = chapter, woods = 6 * chapter, earth = 60, leaves = new int[Leaf.All.Count],
                siege = Way(Power.Juniper), race = Way(Power.Beech), purse = Way(Power.Purse), buds = Way(Power.Buds), make = Way(Power.Make) };
            for (int l = 0; l < Leaf.All.Count; l++) s.leaves[l] = Leaf.All[l].Needs < standing - 2 ? Leaf.All[l].Prices.Length : 0;
            return s;
        }

        int Times(int leaf) => S.leaves[leaf];

        public bool Can(Power power) => (int)power < S.found;
        /// <summary>Pine is there from the first day, and every other kind comes with a riddle that it helped to answer.</summary>
        public bool Knows(int kind)
        {
            switch (Kind.All[kind].Id)
            {
                case "pine": return true;
                case "birch": return Can(Power.Company);
                case "juniper": return Can(Power.Juniper);
                case "rowan": return Can(Power.Nurse);
                case "hazel": return Can(Power.Beneath);
                case "beech": return Can(Power.Beech);
                case "alder": return Can(Power.Alder);
                case "aspen": return Can(Power.Aspen);
                case "spruce": return Can(Power.Spruce);
                case "larch": return Can(Power.Larch);
                case "lime": return Can(Power.Lime);
                case "maple": return Can(Power.Maple);
                default: return false;
            }
        }

        void Take(Wood w)
        {
            w.Known = Knows;
            w.Can = Can;
            w.MoreSugar = Times(Leaf.Green);
            w.MoreDew = Leaf.DewGives * Times(Leaf.Dew);
            w.Choices = 3 + Times(Leaf.Cards);
            w.CheapClearing = Times(Leaf.Saw) > 0;
            w.Barrel = Times(Leaf.Barrel) > 0;
            w.Wary = Times(Leaf.Wary) > 0;
            w.Steward = Times(Leaf.Steward) > 0;
            w.Cart = Times(Leaf.Cart) > 0;
            w.Barrow = Times(Leaf.Barrow) > 0;
            w.Cellar = Times(Leaf.Cellar) > 0;
            w.Straw = Times(Leaf.Straw) > 0;
            w.MoreHands = Times(Leaf.Eleventh) > 0;
            w.QuickHands = Times(Leaf.QuickHands) > 0;
            w.Portents = 2 + Times(Leaf.Almanac);
            w.Redraws = Times(Leaf.Redraw);
            Choose(w);
            Wood = w;
        }

        /// <summary>The ways that the player took where a riddle had two right answers.</summary>
        void Choose(Wood w)
        {
            w.Siege = S.siege - 1;
            w.Race = S.race - 1;
            w.Purse = S.purse - 1;
            w.Buds = S.buds - 1;
            w.Make = S.make - 1;
        }

        /// <summary>What must grow on the ground that is being sown now, or null when every wood of the chapter stands.</summary>
        public Goal Goal => S.standing < Goal.All.Count && (Wood == null || Wood.Site == Goal.All[S.standing].Site) ? Goal.All[S.standing] : null;
        /// <summary>The chapter that is being played, counted from none. After the last one it stays there.</summary>
        public int Chapter => Math.Min(S.standing / Goal.PerChapter, LiberSilvae.Chapter.Written - 1);
        public (int have, int want) Progress => Goal != null && Wood != null ? Goal.Count(Wood) : (0, 1);
        public bool WillStand => Wood != null && Goal != null && Progress.have >= Progress.want;

        public void Begin(int seed)
        {
            if (S.growing) return;
            var w = Wood.Begin(1 + Times(Leaf.Glade), seed);
            S.wood = w.S;
            S.growing = true;
            var ground = Goal;
            w.S.years = (ground != null && ground.Years > 0 ? ground.Years : Math.Min(FirstYears + S.woods, MostYears)) + Times(Leaf.Peace);
            w.S.site = (int)(ground?.Site ?? Site.Glade);
            w.Settle();
            w.S.sugar += Leaf.BagHolds * Times(Leaf.Seedbag);
            int fallen = ground == null || S.standing < Goal.PerChapter ? 0 : Math.Min(S.tries, MostFallen);
            w.S.sugar += FallenGives * fallen;
            if (Can(Power.Soil)) foreach (var p in w.S.places) p.rich = Math.Min(Wood.Richest, (w.Hungry ? 0 : RichFrom) + fallen);
            if (w.Site == Site.Needles) foreach (var p in w.S.places) p.needles = Wood.NeedlesLock;
            if (Times(Leaf.Threads) > 0) for (int i = Wood.Places / 2 - 1; i <= Wood.Places / 2 + 1; i++) w.S.places[i].threads = true;
            if (Times(Leaf.Hurdle) > 0) foreach (var p in w.S.places) p.cover = Leaf.HurdleDays;
            Take(w);
            if (Times(Leaf.Survivor) > 0 && S.survivor >= 0) w.Plant(S.survivor, Times(Leaf.Memory) > 0 ? S.survivorGifts : null);
            if (w.Inner && S.tries > 0 && S.green != null && S.gold != null) w.Remember(S.green, S.gold);
            if (S.tries > 0) w.OfferPortents();
        }

        /// <summary>The first wood is short, the second a year longer, and all after them have five years.</summary>
        public const int FirstYears = 3, MostYears = 5;

        /// <summary>How rich the soil of a new wood is, once the player knows what fallen wood is good for.</summary>
        public const int RichFrom = 3;

        /// <summary>From the second chapter on, a wood that fell feeds the next one on the same ground: a richer part of soil and some sugar, for so many woods at most.</summary>
        public const int FallenGives = 150, MostFallen = 9;

        /// <summary>Black earth that the woods which stand send after every storm.</summary>
        public const int StandingGives = 4;

        /// <summary>The great storm: the wood falls and turns to black earth, or it stands for good. Returns the black earth.</summary>
        public int Fall()
        {
            if (!S.growing) return 0;
            int earth = Wood.BlackEarth + StandingGives * S.standing;
            S.earth += earth;
            S.earthEver += earth;
            S.woods++;
            S.bestEarth = Math.Max(S.bestEarth, earth);
            var greatest = Wood.Greatest();
            S.survivor = greatest?.kind ?? -1;
            S.survivorGifts = new List<int>(greatest?.boons ?? new List<int>());
            S.tries++;
            S.green = (int[])Wood.S.green.Clone();
            S.gold = (int[])Wood.S.gold.Clone();
            if (WillStand) { S.standing++; S.tries = 0; }
            S.growing = false;
            Wood = null;
            return earth;
        }

        // ---------- what is worth saving for ----------

        /// <summary>A ring this many days away is near enough to save for.</summary>
        public const int NearRing = 2 * Wood.SeasonDays;

        /// <summary>The cheapest ring that this ground can still use, when sugar will be enough for it within a few days if nothing else is bought. The place is -1 when there is none, or when it could be paid for at once.</summary>
        public (int place, int cost, int days) WorthSaving()
        {
            var none = (-1, 0, 0);
            if (!S.growing || Wood.S.over || Wood.S.offer != 0 || Goal == null || WillStand || S.standing == 0 || !Can(Power.Rings)) return none;
            int at = Wood.NextRing(S.standing < Goal.PerChapter ? Kind.Ancient : Wood.LastGift);
            if (at < 0) return none;
            int cost = Wood.GrowCost(Wood.At(at, false), Part.Trunk), days = Wood.DaysTo(cost);
            return days > 0 && days <= NearRing ? (at, cost, days) : none;
        }

        // ---------- riddles ----------

        /// <summary>The riddle that waits for an answer, or null.</summary>
        public Discovery Riddle => S.riddle && S.found < Discovery.All.Count ? Discovery.All[S.found] : null;

        /// <summary>Looks whether the wood has shown the next riddle today. Returns true when it has just come up.</summary>
        public bool Meet()
        {
            if (!S.growing || S.riddle || S.found >= Discovery.All.Count || !Discovery.All[S.found].Met(this)) return false;
            return S.riddle = true;
        }

        /// <summary>A trial has ended. When it found the answer, the power is open. Where two answers are right, this is called for the one that the player takes.</summary>
        public bool Judge(Trial trial)
        {
            if (Riddle == null || trial.Of != Riddle || !trial.Over) return false;
            if (!trial.Found) { S.wrong++; return false; }
            if (trial.Of.Power == Power.Juniper) S.siege = trial.Tried + 1;
            if (trial.Of.Power == Power.Beech) S.race = trial.Tried + 1;
            if (trial.Of.Power == Power.Purse) S.purse = trial.Tried + 1;
            if (trial.Of.Power == Power.Buds) S.buds = trial.Tried + 1;
            if (trial.Of.Power == Power.Make) S.make = trial.Tried + 1;
            S.found++;
            S.riddle = false;
            if (S.growing) Choose(Wood);
            if (S.growing) Wood.S.vain = false;
            return true;
        }

        // ---------- writing in the book ----------

        public int LeafCost(int leaf) => S.leaves[leaf] < Leaf.All[leaf].Prices.Length ? Leaf.All[leaf].Prices[S.leaves[leaf]] : -1;
        public bool LeafOpen(int leaf) => S.standing >= Leaf.All[leaf].Needs && (leaf != Leaf.Memory || Times(Leaf.Survivor) > 0);

        public bool WriteLeaf(int leaf)
        {
            int cost = LeafCost(leaf);
            if (S.growing || cost < 0 || !LeafOpen(leaf) || S.earth < cost) return false;
            S.earth -= cost;
            S.leaves[leaf]++;
            return true;
        }
    }
}
