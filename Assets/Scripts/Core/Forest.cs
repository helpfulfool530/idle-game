using System;

namespace LiberSilvae
{
    public enum Part { Trunk, Branches, Leaves }

    [Serializable]
    public class TreeState
    {
        public bool sown;
        public int trunk, branches, leaves, stage;
        public int[] gifts = new int[3];
        /// <summary>Seconds since it was sown, including time away.</summary>
        public double age;

        public int Level(Part p) => p == Part.Trunk ? trunk : p == Part.Branches ? branches : leaves;

        public void Add(Part p, int n)
        {
            if (p == Part.Trunk) trunk += n;
            else if (p == Part.Branches) branches += n;
            else leaves += n;
        }
    }

    [Serializable]
    public class ForestState
    {
        public int version = 1;
        public double light, lifetimeLight, played;
        public long lastSeenUnix;
        public double acornTimer;
        public int creatures;
        public bool finished;
        public TreeState[] trees = Array.Empty<TreeState>();
    }

    /// <summary>All the rules of the game. No Unity types, so it can be simulated and tested anywhere.</summary>
    public sealed class Forest
    {
        public const int Ancient = 5;
        public const double MaxAwaySeconds = 8 * 3600;
        const double AcornPeriod = 60;

        public static readonly string[] StageNames =
            { "Seed", "Sprout", "Sapling", "Young Tree", "Mature Tree", "Ancient" };

        // Trunk, branches and leaves needed to enter each stage.
        static readonly int[][] StageNeeds =
        {
            new[] { 0, 0, 0 }, new[] { 1, 0, 0 }, new[] { 4, 3, 6 },
            new[] { 13, 11, 28 }, new[] { 25, 22, 54 }, new[] { 40, 36, 85 },
        };

        static readonly double[] PartBaseCost = { 12, 30, 10 };
        static readonly double[] PartCostGrowth = { 1.33, 1.35, 1.15 };

        public readonly ForestState S;

        public Forest(ForestState state = null)
        {
            S = state ?? new ForestState();
            int n = Species.All.Count;
            var old = S.trees ?? Array.Empty<TreeState>();
            S.trees = new TreeState[n];
            for (int i = 0; i < n; i++)
            {
                var t = i < old.Length && old[i] != null ? old[i] : new TreeState();
                if (t.gifts == null || t.gifts.Length != 3) t.gifts = new int[3];
                S.trees[i] = t;
            }
            S.trees[0].sown = true;
            if (double.IsNaN(S.light) || S.light < 0) S.light = 0;
        }

        // ---------- lookups ----------

        public int GiftLevel(GiftKind kind)
        {
            for (int i = 0; i < Species.All.Count; i++)
                for (int g = 0; g < 3; g++)
                    if (Species.All[i].Gifts[g].Kind == kind) return S.trees[i].gifts[g];
            return 0;
        }

        public int SownCount { get { int c = 0; foreach (var t in S.trees) if (t.sown) c++; return c; } }
        public int AncientCount { get { int c = 0; foreach (var t in S.trees) if (t.stage >= Ancient) c++; return c; } }

        /// <summary>0 to 1: how near the wood is to old growth.</summary>
        public double OldGrowth
        {
            get
            {
                int sum = 0;
                foreach (var t in S.trees) sum += t.stage;
                return sum / (double)(Ancient * S.trees.Length);
            }
        }

        // ---------- light ----------

        /// <summary>
        /// Every kind of tree beyond the first strengthens all of them, and so does every Ancient,
        /// so the early trees stay worth tending.
        /// </summary>
        public double VarietyBonus => 1 + 0.25 * (SownCount - 1) + 0.25 * AncientCount;

        public double ForestMultiplier =>
            VarietyBonus
            * (1 + 0.05 * GiftLevel(GiftKind.Cones))
            * (1 + 0.02 * GiftLevel(GiftKind.Shelter) * S.trees[2].stage)
            * (1 + 0.08 * GiftLevel(GiftKind.Blessing));

        public double TreeLight(int i)
        {
            var t = S.trees[i];
            if (!t.sown || t.leaves == 0) return 0;
            var sp = Species.All[i];
            double perBranch = 0.10, perRing = 0.06, own = 1;
            switch (sp.Id)
            {
                case "birch": own = 1 + 0.3 * GiftLevel(GiftKind.SwiftGrowth); break;
                case "oak": perRing += 0.03 * GiftLevel(GiftKind.Heartwood); break;
                case "willow": perBranch += 0.02 * GiftLevel(GiftKind.WeepingBoughs); break;
                case "yew":
                    own = (1 + 0.1 * GiftLevel(GiftKind.DeepTime) * Math.Log(1 + t.age / 60))
                        * (1 + 0.1 * GiftLevel(GiftKind.Elders) * AncientCount);
                    break;
            }
            if (sp.Id != "birch") own *= 1 + 0.06 * GiftLevel(GiftKind.SilverBark);
            return sp.LeafLight * t.leaves * (1 + perBranch * t.branches) * (1 + perRing * t.trunk)
                   * StageMultiplier(t.stage) * own * ForestMultiplier;
        }

        public static double StageMultiplier(int stage) => Math.Pow(2, Math.Max(0, stage - 1));

        public double LightPerSecond
        {
            get { double sum = 0; for (int i = 0; i < S.trees.Length; i++) sum += TreeLight(i); return sum; }
        }

        public double LightPerGather
        {
            get
            {
                double best = 1;
                foreach (var t in S.trees)
                    if (t.sown) best = Math.Max(best, (1 + t.trunk) * StageMultiplier(t.stage));
                return (best + 0.01 * GiftLevel(GiftKind.Resin) * LightPerSecond)
                       * (1 + 0.5 * GiftLevel(GiftKind.MorningDew));
            }
        }

        public double Gather()
        {
            double v = LightPerGather;
            Gain(v);
            return v;
        }

        void Gain(double v) { S.light += v; S.lifetimeLight += v; }

        /// <summary>Advances time. Returns light brought by acorns that fell during it.</summary>
        public double Tick(double dt)
        {
            Gain(LightPerSecond * dt);
            S.played += dt;
            foreach (var t in S.trees) if (t.sown) t.age += dt;

            int acorns = GiftLevel(GiftKind.Acorns);
            if (acorns == 0) return 0;
            S.acornTimer += dt;
            int falls = (int)(S.acornTimer / AcornPeriod);
            if (falls == 0) return 0;
            S.acornTimer -= falls * AcornPeriod;
            double v = falls * 5 * acorns * LightPerSecond;
            Gain(v);
            return v;
        }

        public double AwayShare => 0.5 + 0.1 * GiftLevel(GiftKind.Evergreen);

        public double ReturnAfter(double seconds)
        {
            if (seconds <= 0) return 0;
            double v = LightPerSecond * Math.Min(seconds, MaxAwaySeconds) * AwayShare;
            foreach (var t in S.trees) if (t.sown) t.age += seconds;
            Gain(v);
            return v;
        }

        // ---------- creatures of the margin ----------

        public double CreatureInterval => 110 / (1 + 0.1 * GiftLevel(GiftKind.Riverbank));

        public double CatchCreature()
        {
            double v = Math.Max(15 * LightPerGather, 45 * LightPerSecond) * (1 + 0.2 * GiftLevel(GiftKind.Riverbank));
            S.creatures++;
            Gain(v);
            return v;
        }

        // ---------- growth ----------

        double Discount => Math.Pow(0.97, GiftLevel(GiftKind.VellumBark));

        /// <summary>Rounds up, forgiving the tiny error that would turn 30 into 31.</summary>
        static double RoundUp(double v) => Math.Ceiling(v * (1 - 1e-12));

        public double PartCost(int tree, Part p, int count = 1)
        {
            double g = PartCostGrowth[(int)p];
            double first = PartBaseCost[(int)p] * Species.All[tree].CostScale * Discount
                           * Math.Pow(g, S.trees[tree].Level(p));
            return RoundUp(first * (Math.Pow(g, count) - 1) / (g - 1));
        }

        /// <summary>How many of a part could be bought right now; at least 1, for showing a price.</summary>
        public int Affordable(int tree, Part p)
        {
            double g = PartCostGrowth[(int)p];
            double first = PartCost(tree, p);
            int n = (int)Math.Floor(Math.Log(S.light * (g - 1) / first + 1) / Math.Log(g));
            n = Math.Max(1, n);
            while (PartCost(tree, p, n + 1) <= S.light) n++;
            while (n > 1 && PartCost(tree, p, n) > S.light) n--;
            return n;
        }

        /// <summary>A seed must first put up a trunk, then a branch, before it can bear leaves.</summary>
        public bool PartUnlocked(int tree, Part p)
        {
            var t = S.trees[tree];
            if (p == Part.Trunk) return true;
            return p == Part.Branches ? t.trunk >= 1 : t.branches >= 1;
        }

        public bool BuyPart(int tree, Part p, int count = 1)
        {
            if (!S.trees[tree].sown || !PartUnlocked(tree, p) || count < 1) return false;
            double cost = PartCost(tree, p, count);
            if (S.light < cost) return false;
            S.light -= cost;
            S.trees[tree].Add(p, count);
            return true;
        }

        public static int StageNeed(int stage, Part p) => StageNeeds[stage][(int)p];

        public bool CanAge(int tree)
        {
            var t = S.trees[tree];
            if (!t.sown || t.stage >= Ancient) return false;
            var n = StageNeeds[t.stage + 1];
            return t.trunk >= n[0] && t.branches >= n[1] && t.leaves >= n[2];
        }

        public bool Age(int tree)
        {
            if (!CanAge(tree)) return false;
            S.trees[tree].stage++;
            return true;
        }

        // ---------- gifts ----------

        /// <summary>The three gifts open as the tree becomes a Sapling, a Young Tree and a Mature Tree.</summary>
        public static int GiftStage(int gift) => gift + 2;

        public bool GiftUnlocked(int tree, int gift) => S.trees[tree].stage >= GiftStage(gift);

        public double GiftCost(int tree, int gift)
        {
            var g = Species.All[tree].Gifts[gift];
            return RoundUp(g.BaseCost * Species.All[tree].CostScale * Discount
                                * Math.Pow(g.CostGrowth, S.trees[tree].gifts[gift]));
        }

        public bool BuyGift(int tree, int gift)
        {
            var t = S.trees[tree];
            if (!GiftUnlocked(tree, gift) || t.gifts[gift] >= Species.All[tree].Gifts[gift].Max) return false;
            double cost = GiftCost(tree, gift);
            if (S.light < cost) return false;
            S.light -= cost;
            t.gifts[gift]++;
            return true;
        }

        // ---------- sowing ----------

        public bool SowAllowed(int tree) =>
            tree > 0 && !S.trees[tree].sown && S.trees[tree - 1].stage >= Species.All[tree].NeedsPreviousStage;

        public bool Sow(int tree)
        {
            if (!SowAllowed(tree) || S.light < Species.All[tree].SowCost) return false;
            S.light -= Species.All[tree].SowCost;
            S.trees[tree].sown = true;
            return true;
        }
    }
}
