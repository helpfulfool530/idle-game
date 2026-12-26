using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>How the hands of a leaf are shared out: green ones and golden ones in the attic, where light is caught, and bakers in the kitchen, where sugar is made.</summary>
    public struct Share
    {
        public int Green, Gold, White;
        public int All => Green + Gold + White;
        /// <summary>What the attic can catch. A golden hand passes on the light that two green ones leave over, so that each of them counts twice.</summary>
        public int Catch => Green + Math.Min(Wood.GreenForGold * Gold, Green);
        /// <summary>Green hands that no golden one shields.</summary>
        public int Bare => Math.Max(0, Green - Wood.GreenForGold * Gold);
        public int this[int trade] => trade == 0 ? Green : trade == 1 ? Gold : White;
        public Share Moved(int from, int to)
        {
            int[] n = { Green, Gold, White };
            n[from]--; n[to]++;
            return new Share { Green = n[0], Gold = n[1], White = n[2] };
        }
    }

    /// <summary>What a leaf does with one day's light: jars that the attic fills, jars that the kitchen can empty, and the harm that glare does.</summary>
    public struct Yield
    {
        public int Jars, Bakes, Scorched;
        public int Sugar => Math.Min(Jars, Bakes);
        public int Spilt => Math.Max(0, Jars - Bakes);
    }

    /// <summary>
    /// The sixth chapter looks into the leaf. Each leaf there has two workshops. In the attic light is caught and put into jars, in the kitchen the jars
    /// are used up to make sugar. Ten hands do both, and how they are shared out is decided for each kind of tree.
    /// </summary>
    public sealed partial class Wood
    {
        /// <summary>In the garden one can look into the leaves, and a ray is only worth what their hands make of it.</summary>
        public bool Inner => Site >= Site.Mist && Site <= Site.Court;
        /// <summary>Hands in a leaf, and more of them in a broad one. Five hands at one trade are enough for one ray, or one sugar.</summary>
        public const int Hands = 10, BroadHands = 2, HandsForOne = 5, GreenForGold = 2;
        /// <summary>Rays that the mist takes, and water that the gardener brings to every bed each day.</summary>
        public const int MistTakes = 6, WellBrings = 10, VeilTakes = 4, HelpersBurn = 2, ToughSpares = 2;

        /// <summary>One more hand in every leaf, and hands that can learn another trade on any day.</summary>
        public bool MoreHands, QuickHands;
        /// <summary>The way the player took: 0 for quick leaves, which gives one more hand to those that fall, 1 for lasting ones, which gives it to those that stay.</summary>
        public int Make = -1;

        public bool Misty => MistyIn(Season);
        bool MistyIn(Season season) => Site == Site.Mist || Site == Site.Court && season != Season.Summer;
        /// <summary>Before a white wall the light of a bright day falls on each leaf twice.</summary>
        public bool GlareUnder(Sky sky) => (sky == Sky.Clear || sky == Sky.Heat) && (Site == Site.Wall || Site == Site.Court && Season == Season.Summer);

        public int HandsOf(Kind k) => Hands + (k.Nature == Nature.Broad ? BroadHands : 0) + (MoreHands ? 1 : 0) + (Make == (k.Evergreen ? 1 : 0) ? 1 : 0) + (Fated(Portent.TwoHelpers) ? 1 : 0);
        /// <summary>Its hands change places by themselves.</summary>
        public static bool Nimble(Kind k) => k.Nature == Nature.Nimble;

        void FitHands()
        {
            int n = Kind.All.Count;
            if (S.green?.Length == n && S.gold?.Length == n && S.sharedOn?.Length == n) return;
            Array.Resize(ref S.green, n); Array.Resize(ref S.gold, n); Array.Resize(ref S.sharedOn, n);
        }

        /// <summary>How the hands of a kind are shared out now. Until the player does it, leaves in the mist are nearly all attic, and others are half and half.</summary>
        public Share ShareOf(int kind)
        {
            FitHands();
            int all = HandsOf(Kind.All[kind]), green = S.green[kind], gold = S.gold[kind];
            if (green == 0 && gold == 0 && S.sharedOn[kind] == 0) green = Site == Site.Mist ? 8 : 5;
            green = Math.Min(green, all); gold = Math.Min(gold, all - green);
            return new Share { Green = green, Gold = gold, White = all - green - gold };
        }

        /// <summary>Whether hands of this kind can change their trade today: on one day in every season.</summary>
        public bool CanShare(int kind)
        {
            if (!Inner || S.over || !Can(Power.Hands) || Nimble(Kind.All[kind])) return false;
            FitHands();
            int on = S.sharedOn[kind] - 1;
            return on < 0 || on == S.day || QuickHands || on / SeasonDays != S.day / SeasonDays;
        }

        /// <summary>Gives one hand another trade: 0 for green, 1 for gold, 2 for the kitchen.</summary>
        public bool Move(int kind, int from, int to)
        {
            var share = ShareOf(kind);
            if (!CanShare(kind) || from == to || share[from] == 0 || (from == 1 || to == 1) && !Can(Power.Gold)) return false;
            Give(kind, share.Moved(from, to));
            S.sharedOn[kind] = S.day + 1;
            return true;
        }

        void Give(int kind, Share share) { S.green[kind] = share.Green; S.gold[kind] = share.Gold; }

        /// <summary>Shares out the hands as they were in the wood before.</summary>
        public void Remember(int[] green, int[] gold)
        {
            FitHands();
            for (int k = 0; k < green.Length && k < S.green.Length; k++) { S.green[k] = green[k]; S.gold[k] = gold[k]; }
        }

        /// <summary>What so many open leaves make of the rays they catch.</summary>
        public Yield Work(Share share, int rays, int open, bool glare)
        {
            int bare = Can(Power.Shield) ? share.Bare : share.Green;
            return new Yield
            {
                Jars = (glare ? 2 : 1) * rays * share.Catch / HandsForOne,
                Bakes = open * share.White / HandsForOne,
                Scorched = glare && !Fated(Portent.SoftVeil) ? open * bare / 20 : 0,
            };
        }

        /// <summary>The share that makes the most of a day.</summary>
        public Share Best(Kind k, int rays, int open, bool glare)
        {
            int all = HandsOf(k), most = int.MinValue;
            var best = default(Share);
            for (int gold = 0; gold <= (Can(Power.Gold) ? all / 3 : 0); gold++)
                for (int green = 1; green + gold <= all; green++)
                {
                    var share = new Share { Green = green, Gold = gold, White = all - green - gold };
                    var y = Work(share, rays, open, glare);
                    int worth = y.Sugar - y.Scorched;
                    if (worth > most) { most = worth; best = share; }
                }
            return best;
        }

        /// <summary>Where hands are missing, if another share would clearly have made more of this day.</summary>
        Short Amiss(Plant p, Yield now, int rays, int open)
        {
            if (Nimble(p.Kind)) return Short.Nothing;
            bool glare = GlareUnder(Now);
            Share share = ShareOf(p.kind), best = Best(p.Kind, rays, open, glare);
            var y = Work(best, rays, open, glare);
            int more = y.Sugar - y.Scorched - now.Sugar + now.Scorched;
            return more < 2 || more * 6 < now.Sugar ? Short.Nothing : best.White > share.White ? Short.Kitchen : Short.Attic;
        }

        /// <summary>What all trees of a kind would make under this sky in this season, if their hands were shared out like this. It leaves out water, soil and company, which do not hang on the hands.</summary>
        public (int trees, int rays, int leaves, Yield yield) Forecast(int kind, Share share, Sky sky)
        {
            int trees = 0, rays = 0, leaves = 0;
            var sum = default(Yield);
            bool glare = GlareUnder(sky);
            for (int i = 0; i < S.places.Count; i++)
                foreach (bool under in new[] { false, true })
                {
                    var p = At(i, under);
                    if (p.kind != kind) continue;
                    trees++;
                    int open = OpenOf(p), above = S.places[i].tree.Here && under ? Math.Min(BranchesOf(S.places[i].tree), OpenOf(S.places[i].tree)) : 0;
                    int light = Math.Max(0, RaysAt(i, sky) - (Overhung.Length > i ? Overhung[i] : 0) - (under ? above : LetsOf(p)));
                    int caught = Math.Min(open, Math.Min(light, BranchesOf(p)));
                    var y = Work(Nimble(p.Kind) ? Best(p.Kind, caught, open, glare) : share, caught, open, glare);
                    rays += caught; leaves += open;
                    sum.Jars += y.Jars; sum.Bakes += y.Bakes; sum.Scorched += y.Scorched;
                }
            return (trees, rays, leaves, sum);
        }

        /// <summary>The most sugar that was left over on one day, after all that the trees burnt: on any day, in mist, and in glare.</summary>
        void Record()
        {
            if (!Inner) return;
            int left = MadeToday - BurntToday;
            S.best = Math.Max(S.best, left);
            if (GlareUnder(Now)) S.bestGlare = Math.Max(S.bestGlare, left);
            else if (Misty) S.bestMist = Math.Max(S.bestMist, left);
        }
    }
}
