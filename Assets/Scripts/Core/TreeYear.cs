using System;

namespace LiberSilvae
{
    public enum Organ { Roots, Trunk, Branches, Leaves }

    /// <summary>What is holding photosynthesis back right now.</summary>
    public enum Limit { Night, Light, Air, Water }

    /// <summary>Lasting strengths, inherited from the seeds of earlier years. 1 is a first tree.</summary>
    [Serializable]
    public class Inheritance
    {
        public double light = 1, water = 1, air = 1, thrift = 1, start = 1;
    }

    /// <summary>
    /// One tree's year, about 14 minutes. Nothing is clicked for income: leaves catch light, roots and trunk
    /// bring water, pores let in air, and the sugar made is shared out as the player directs.
    ///
    /// The rules follow the real process, simplified:
    /// - sugar is made only as fast as the scarcest of light and air allows, and only while there is water;
    /// - leaves shade one another, so more leaves need more branches to spread them;
    /// - open pores let carbon dioxide in and water out;
    /// - every living part burns some sugar, day and night.
    /// </summary>
    public sealed class TreeYear
    {
        public const double Length = 840, Day = 30;
        const double PoreLoss = 0.42, AirPerLeaf = 1.15, Upkeep = 0.045;

        public readonly double[] Size = { 1.5, 1.5, 1.5, 1.5 };
        /// <summary>Shares of new sugar, ten in all, in the order of <see cref="Organ"/>.</summary>
        public readonly int[] Share = { 3, 2, 2, 3 };
        /// <summary>How far the pores are open, 0 to 1.</summary>
        public double Pores = 0.7;

        public double Time, Water, SugarMade;
        public double LightRate, AirRate, SugarRate, WaterIn, WaterOut;
        public Limit Holding;

        readonly Inheritance gift;
        readonly double[] rain;

        public TreeYear(Inheritance inherited, int seed)
        {
            gift = inherited;
            for (int i = 0; i < 4; i++) Size[i] *= gift.start;
            Water = Tank * 0.6;
            var dice = new Random(seed);
            rain = new double[(int)(Length / Day) + 1];
            // Wet spring, dry summer, mild autumn, with chance on top.
            for (int d = 0; d < rain.Length; d++)
            {
                double year = d / (double)rain.Length;
                rain[d] = Math.Max(0.25, 1.15 - 0.75 * Math.Sin(Math.PI * year) + 0.5 * (dice.NextDouble() - 0.5));
            }
        }

        double this[Organ o] => Size[(int)o];
        public bool Over => Time >= Length;
        public double Tank => 14 * this[Organ.Trunk];
        public double Rain => rain[Math.Min(rain.Length - 1, (int)(Time / Day))];
        public double Season => 0.45 + 0.55 * Math.Sin(Math.PI * Time / Length);
        /// <summary>0 at night, 1 at noon in high summer.</summary>
        public double Sun => Season * Math.Max(0, Math.Sin(2 * Math.PI * (Time % Day) / Day) * 0.75 + 0.35) / 1.1;

        /// <summary>How many leaves the branches can hold in full light.</summary>
        public double Spread => 2.2 * this[Organ.Branches];
        /// <summary>Leaves counted by the light they really catch, after shading one another.</summary>
        public double LitLeaves => Spread * (1 - Math.Exp(-this[Organ.Leaves] / Spread));

        public void Tick(double dt)
        {
            if (Over) return;
            LightRate = 2.0 * Sun * LitLeaves * gift.light;
            AirRate = AirPerLeaf * Pores * this[Organ.Leaves] * gift.air;
            WaterIn = Math.Min(0.75 * this[Organ.Roots] * Rain, 0.85 * this[Organ.Trunk]) * gift.water;
            WaterOut = PoreLoss * Pores * this[Organ.Leaves] * (0.35 + 0.95 * Sun);

            bool dry = Water <= 0 && WaterIn < WaterOut;
            double wet = dry ? WaterIn / WaterOut : 1;
            SugarRate = Math.Min(LightRate, AirRate) * wet;
            Holding = Sun <= 0 ? Limit.Night : dry ? Limit.Water : LightRate < AirRate ? Limit.Light : Limit.Air;
            Water = Math.Max(0, Math.Min(Tank, Water + (WaterIn - WaterOut) * dt));
            if (dry) Size[3] *= 1 - 0.012 * dt; // wilting

            double burnt = Upkeep * Total / gift.thrift, spare = (SugarRate - burnt) * dt;
            SugarMade += SugarRate * dt;
            if (spare > 0)
                for (int i = 0; i < 4; i++) Size[i] += spare * Share[i] / 10.0 * 0.075 * Math.Pow(Size[i], -0.12);
            Time += dt;
        }

        public double Total => Size[0] + Size[1] + Size[2] + Size[3];
        public int Seeds => (int)Math.Floor(Math.Pow(SugarMade / 60, 0.6));
    }
}
