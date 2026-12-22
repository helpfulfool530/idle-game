using System;

namespace LiberSilvae
{
    /// <summary>Where new sugar can go.</summary>
    public enum Organ { Roots, Trunk, Branches, Leaves, Seeds }

    /// <summary>What is holding photosynthesis back right now.</summary>
    public enum Limit { Night, Light, Air, Water }

    public enum Weather { Clear, Cloud, Rain, Heat }

    [Serializable]
    public class YearState
    {
        public bool alive;
        public int species, seed;
        public double time, water, sugarMade, seedSugar, pores = 0.7;
        /// <summary>Roots, trunk, branches, leaves.</summary>
        public double[] size = { 1.5, 1.5, 1.5, 1.5 };
        /// <summary>How much of the sugar each organ asks for, 0 to 5, in the order of <see cref="Organ"/>.</summary>
        public int[] ask = { 2, 1, 1, 3, 0 };
        /// <summary>The tree minds its own pores.</summary>
        public bool selfPores;
        /// <summary>When this year's last lesson opened.</summary>
        public double lessonAt = -1000;
    }

    /// <summary>
    /// One tree's year. Nothing is clicked for income: leaves catch light, roots and trunk bring water,
    /// pores let in air, and the sugar made is shared out as the player directs.
    ///
    /// The rules follow the real process, simplified:
    /// - sugar is made only as fast as the scarcer of light and air allows, and only while there is water;
    /// - leaves shade one another, so more leaves need more branches to spread them;
    /// - open pores let carbon dioxide in and water out;
    /// - every living part burns sugar, day and night;
    /// - sugar put into seeds is not put into growing.
    /// </summary>
    public sealed class TreeYear
    {
        /// <summary>Seconds in a year and in a day.</summary>
        public const double Length = 840, Day = 30;
        public const int Days = (int)(Length / Day);
        public const int Ancient = 5;

        const double LightPerLeaf = 2.0, AirPerLeaf = 1.2, LossPerLeaf = 0.65;
        const double RootDraw = 0.55, TrunkCarry = 0.75, TankPerTrunk = 14;
        const double LivingCost = 0.045, WoodPerSugar = 0.105, Slowing = 38;

        public static readonly string[] StageNames = { "Seed", "Sprout", "Sapling", "Young Tree", "Mature Tree", "Ancient" };
        static readonly double[] StageSizes = { 0, 0, 14, 60, 200, 500 };

        public readonly YearState S;
        readonly double[] trait;
        readonly Weather[] weather = new Weather[Days + 1];

        // Rates a second, as of the last tick, for showing.
        public double LightRate, AirRate, SugarRate, BurnRate, WaterIn, WaterOut;
        public Limit Holding;

        public TreeYear(YearState state, double[] traits)
        {
            S = state;
            trait = traits;
            Forecast();
        }

        public static YearState Sow(int species, int seed, double[] traits)
        {
            var s = new YearState { alive = true, species = species, seed = seed };
            for (int i = 0; i < 4; i++) s.size[i] *= traits[(int)Trait.Start];
            s.water = 0.7 * TankPerTrunk * s.size[1];
            return s;
        }

        void Forecast()
        {
            // Weather comes in spells of a few days, so it is worth answering. Rain is likelier in spring and
            // autumn, heat in summer.
            var dice = new Random(S.seed);
            var last = Weather.Clear;
            for (int d = 0; d < weather.Length;)
            {
                double summer = Math.Sin(Math.PI * d / Days), rain = 0.34 - 0.18 * summer, heat = Math.Max(0, 0.62 * summer - 0.2);
                double roll = dice.NextDouble();
                var next = roll < rain ? Weather.Rain : roll < rain + heat ? Weather.Heat : roll < rain + heat + 0.2 ? Weather.Cloud : Weather.Clear;
                if (next == last && next != Weather.Clear) next = Weather.Clear;
                int days = 2 + dice.Next(next == Weather.Heat ? 3 : 2);
                for (int k = 0; k < days && d < weather.Length; k++) weather[d++] = next;
                last = next;
            }
            // A gentle opening, the same every year.
            weather[0] = Weather.Clear; weather[1] = Weather.Rain; weather[2] = Weather.Clear;
        }

        double T(Trait t) => trait[(int)t];
        public double Size(Organ o) => S.size[(int)o];
        public bool Over => S.time >= Length;
        public double Year => Math.Min(1, S.time / Length);
        public int DayNumber => Math.Min(Days - 1, (int)(S.time / Day));
        public Weather WeatherOn(int day) => weather[Math.Min(day, Days)];
        public Weather Now => WeatherOn(DayNumber);
        /// <summary>0 spring, 1 summer, 2 autumn, 3 the edge of winter.</summary>
        public int Season => Year < 0.3 ? 0 : Year < 0.65 ? 1 : Year < 0.95 ? 2 : 3;

        public double Total => S.size[0] + S.size[1] + S.size[2] + S.size[3];
        public int Stage
        {
            get
            {
                int s = 1;
                while (s < Ancient && Total >= StageSizes[s + 1]) s++;
                return s;
            }
        }
        public static double StageSize(int stage) => StageSizes[stage];

        /// <summary>Height of the sun: 0 at night, 1 at midday.</summary>
        public double SunHeight => SunAt(S.time);
        public static double SunAt(double time) => Math.Max(0, Math.Sin(2 * Math.PI * (time % Day) / Day - 0.35) * 0.76 + 0.24);
        /// <summary>The shares of a day at which the sun rises and sets.</summary>
        public const double Dawn = 0.0046, Dusk = 0.6068;
        double Warmth
        {
            get
            {
                double w = 0.42 + 0.58 * Math.Sin(Math.PI * Math.Min(1, 0.08 + 0.92 * Year));
                return w >= 0.75 ? w : Math.Min(0.75, w * T(Trait.Cold));
            }
        }
        double Sky => Now == Weather.Rain ? 0.55 : Now == Weather.Cloud ? 0.6 : Now == Weather.Heat ? 1.1 : 1;
        /// <summary>Strength of light on the leaves.</summary>
        public double Sun => SunHeight * Warmth * Sky;
        double Thirst => Now == Weather.Rain ? 0.45 : Now == Weather.Cloud ? 0.7 : Now == Weather.Heat ? 2.1 : 1;
        double Soil => Now == Weather.Rain ? 1.9 : Now == Weather.Heat ? 0.5 : 0.95 - 0.35 * Math.Sin(Math.PI * Year);

        public double Tank => TankPerTrunk * Size(Organ.Trunk);
        /// <summary>How many leaves the branches can hold out to the light.</summary>
        public double Spread => 1.9 * Size(Organ.Branches) * T(Trait.Spread);
        /// <summary>Leaves counted by the light they really catch, after shading one another.</summary>
        public double LitLeaves => Spread * (1 - Math.Exp(-Size(Organ.Leaves) / Spread));
        /// <summary>0 to 1: the share of leaves lost to shade.</summary>
        public double Shade => 1 - LitLeaves / Size(Organ.Leaves);
        /// <summary>True when the trunk, not the roots, limits the water.</summary>
        public bool TrunkNarrow => TrunkCarry * Size(Organ.Trunk) < RootDraw * Size(Organ.Roots) * Soil * T(Trait.Water);

        /// <summary>The opening at which air just keeps up with light.</summary>
        public double BestPores =>
            Math.Min(1, LightPerLeaf * Sun * LitLeaves * T(Trait.Light) / (AirPerLeaf * Size(Organ.Leaves) * T(Trait.Air)));

        public double OpenPores => SunHeight <= 0 ? 0 : S.pores; // pores close at night by themselves

        public void Tick(double dt)
        {
            if (Over || !S.alive) return;
            if (S.selfPores)
            {
                double want = BestPores;
                if (S.water < 0.3 * Tank) want = Math.Min(want, 0.35);
                if (SunHeight > 0) S.pores += (want - S.pores) * Math.Min(1, dt * 2);
            }
            double leaves = Size(Organ.Leaves);
            LightRate = LightPerLeaf * Sun * LitLeaves * T(Trait.Light);
            AirRate = AirPerLeaf * OpenPores * leaves * T(Trait.Air);
            WaterIn = Math.Min(RootDraw * Size(Organ.Roots) * Soil * T(Trait.Water), TrunkCarry * Size(Organ.Trunk));
            WaterOut = LossPerLeaf * OpenPores * leaves * (0.3 + SunHeight) * Thirst * T(Trait.Loss);

            bool dry = S.water <= 0 && WaterIn < WaterOut;
            SugarRate = Math.Min(LightRate, AirRate) * (dry ? WaterIn / WaterOut : 1);
            Holding = SunHeight <= 0 ? Limit.Night : dry ? Limit.Water : LightRate <= AirRate ? Limit.Light : Limit.Air;
            S.water = Math.Max(0, Math.Min(Tank, S.water + (WaterIn - WaterOut) * dt));
            if (dry) S.size[(int)Organ.Leaves] = Math.Max(1, leaves * (1 - 0.03 * dt)); // they wilt and drop

            BurnRate = LivingCost * Total * T(Trait.Upkeep);
            S.sugarMade += SugarRate * dt;
            double spare = (SugarRate - BurnRate) * dt;
            int asked = 0;
            foreach (int a in S.ask) asked += a;
            if (spare > 0 && asked > 0)
            {
                S.seedSugar += spare * S.ask[4] / asked;
                for (int i = 0; i < 4; i++) // the larger a part is, the more each addition costs
                    S.size[i] += spare * S.ask[i] / asked * WoodPerSugar * T(Trait.Growth) / (1 + S.size[i] / Slowing);
            }
            S.time += dt;
        }

        /// <summary>Seeds this year would leave if winter came now.</summary>
        public int Seeds => (int)Math.Floor(Stage + Math.Pow(S.seedSugar / 10, 0.62) * T(Trait.Seeds));
    }
}
