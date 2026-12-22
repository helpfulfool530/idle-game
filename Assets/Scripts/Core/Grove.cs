using System;

namespace LiberSilvae
{
    [Serializable]
    public class KindState
    {
        public bool known;
        public int bestStage, years;
        public double bestSize;
        /// <summary>The best tree of this kind as it stood at its end, for the forest picture.</summary>
        public double[] shape = new double[4];
        public int[] gifts = new int[2];
    }

    [Serializable]
    public class GroveState
    {
        public int version = 2;
        public int seeds, seedsEver, years;
        public int[] gifts = Array.Empty<int>();
        public bool wisePores, finished;
        public KindState[] kinds = Array.Empty<KindState>();
        /// <summary>Which lessons have opened, and which of those have been read.</summary>
        public bool[] lessons = Array.Empty<bool>(), read = Array.Empty<bool>();
        public YearState year = new YearState();
        public double played;
        public int pace = 1;
    }

    /// <summary>What passes from one year to the next: seeds, gifts, and the forest that is left standing.</summary>
    public sealed class Grove
    {
        public const int WisePoresCost = 20;

        public readonly GroveState S;
        public TreeYear Year { get; private set; }

        public Grove(GroveState state = null)
        {
            S = state ?? new GroveState();
            S.gifts = Fit(S.gifts, Species.Common.Count);
            S.lessons = Fit(S.lessons, Lesson.All.Count);
            S.read = Fit(S.read, Lesson.All.Count);
            S.kinds = Fit(S.kinds, Species.All.Count);
            for (int i = 0; i < S.kinds.Length; i++)
            {
                var k = S.kinds[i] = S.kinds[i] ?? new KindState();
                k.gifts = Fit(k.gifts, 2);
                k.shape = Fit(k.shape, 4);
            }
            S.kinds[0].known = true;
            // Last year's tree is kept through the winter, so the book can still show it.
            if (S.year == null || S.year.species < 0 || S.year.species >= S.kinds.Length || S.year.size == null || S.year.size.Length != 4 || S.year.prime == null || S.year.prime.Length != 4 || S.year.ask == null || S.year.ask.Length != 5)
                S.year = new YearState();
            if (S.year.alive) Year = new TreeYear(S.year, TraitsOf(S.year.species));
        }

        static T[] Fit<T>(T[] a, int n)
        {
            var b = new T[n];
            if (a != null) Array.Copy(a, b, Math.Min(a.Length, n));
            return b;
        }

        // ---------- the forest ----------

        /// <summary>Ages reached by the best tree of each kind, added up.</summary>
        public int Ages { get { int n = 0; foreach (var k in S.kinds) n += k.bestStage; return n; } }
        public double OldGrowth => Ages / (double)(TreeYear.Ancient * S.kinds.Length);
        /// <summary>The standing forest shelters whatever grows next.</summary>
        public double Shelter => 1 + 0.02 * Ages;

        public double[] TraitsOf(int species)
        {
            var t = new double[Enum.GetValues(typeof(Trait)).Length];
            for (int i = 0; i < t.Length; i++) t[i] = 1;
            foreach (var (trait, times) in Species.All[species].Traits) t[(int)trait] *= times;
            for (int g = 0; g < Species.Common.Count; g++)
                t[(int)Species.Common[g].Trait] *= Math.Pow(Species.Common[g].PerLevel, S.gifts[g]);
            for (int g = 0; g < 2; g++)
                t[(int)Species.All[species].Gifts[g].Trait] *= Math.Pow(Species.All[species].Gifts[g].PerLevel, S.kinds[species].gifts[g]);
            t[(int)Trait.Growth] *= Shelter;
            return t;
        }

        // ---------- the turn of the year ----------

        public bool Growing => Year != null;

        public void Sow(int species, int seed)
        {
            if (Growing || !S.kinds[species].known) return;
            var before = S.year;
            var traits = TraitsOf(species);
            S.year = TreeYear.Sow(species, seed, traits);
            S.year.selfPores = S.wisePores && before.selfPores;
            Year = new TreeYear(S.year, traits);
        }

        /// <summary>Winter: the tree joins the forest and its seeds are gathered.</summary>
        public int Harvest()
        {
            if (!Growing) return 0;
            int seeds = Year.Seeds;
            var k = S.kinds[S.year.species];
            k.years++;
            k.bestStage = Math.Max(k.bestStage, Year.Stage);
            if (Year.Greatest > k.bestSize)
            {
                k.bestSize = Year.Greatest;
                Array.Copy(S.year.prime, k.shape, 4);
            }
            S.seeds += seeds;
            S.seedsEver += seeds;
            S.years++;
            S.year.alive = false;
            Year = null;
            return seeds;
        }

        // ---------- lessons ----------

        /// <summary>Lessons keep this many seconds apart, so there is time for each.</summary>
        public const double LessonGap = 50;

        /// <summary>Opens the first lesson the tree has earned, if it is time for one. Returns it, or -1.</summary>
        public int Meet()
        {
            if (!Growing || S.year.time < S.year.lessonAt + LessonGap) return -1;
            for (int i = 0; i < S.lessons.Length; i++)
            {
                if (S.lessons[i] || S.years < Lesson.All[i].AfterYears || !Lesson.All[i].Met(Year)) continue;
                S.year.lessonAt = S.year.time;
                S.lessons[i] = true;
                return i;
            }
            return -1;
        }

        // ---------- spending seeds ----------

        static int Price(Gift g, int level) => (int)Math.Ceiling(g.BaseCost * Math.Pow(g.CostGrowth, level) - 1e-9);

        public int CommonCost(int g) => Price(Species.Common[g], S.gifts[g]);
        public int KindCost(int species, int g) => Price(Species.All[species].Gifts[g], S.kinds[species].gifts[g]);

        bool Pay(int cost)
        {
            if (S.seeds < cost) return false;
            S.seeds -= cost;
            return true;
        }

        public bool BuyCommon(int g)
        {
            if (S.gifts[g] >= Species.Common[g].Max || !Pay(CommonCost(g))) return false;
            S.gifts[g]++;
            return true;
        }

        public bool BuyKind(int species, int g)
        {
            var k = S.kinds[species];
            if (!k.known || k.gifts[g] >= Species.All[species].Gifts[g].Max || !Pay(KindCost(species, g))) return false;
            k.gifts[g]++;
            return true;
        }

        public bool BuyWisePores()
        {
            if (S.wisePores || !Pay(WisePoresCost)) return false;
            return S.wisePores = S.year.selfPores = true;
        }

        /// <summary>Kinds are learned in the order of the book.</summary>
        public bool CanLearn(int species) => species > 0 && !S.kinds[species].known && S.kinds[species - 1].known;

        public bool Learn(int species)
        {
            if (!CanLearn(species) || !Pay(Species.All[species].SeedCost)) return false;
            return S.kinds[species].known = true;
        }
    }
}
