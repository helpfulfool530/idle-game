using System;

namespace Fishing.Core
{
    /// <summary>What the sky and the water are like at one moment.</summary>
    public struct Weather
    {
        /// <summary>From 0 to 1.</summary>
        public float Cloud, Rain, Mist;
        /// <summary>Metres a second, and the direction it blows toward, in radians from east.</summary>
        public float Wind, WindAngle;
        public float Air;
        /// <summary>Hectopascals, and the change over the last three hours.</summary>
        public float Pressure, Trend;
    }

    /// <summary>
    /// Time, sun and weather, all worked out from the hours since midnight on the first of June. As in Russian Fishing 4,
    /// a day lasts one real hour. The seed makes each player's summer their own.
    /// </summary>
    public sealed class Sky
    {
        /// <summary>Game hours in one real second.</summary>
        public const double HoursPerSecond = 24.0 / 3600;
        const double Latitude = 47.6 * Math.PI / 180, Noon = 13.15;

        readonly float seed; readonly bool high, runs;
        /// <param name="high">Up at the tarn. The weather is the same as at the lake, but colder.</param>
        /// <param name="runs">Down at the river, whose water is mixed from top to bottom.</param>
        public Sky(int seed, bool high = false, bool runs = false) { this.seed = (seed % 997) * 13.7f; this.high = high; this.runs = runs; }

        public static double HourOfDay(double hours) => hours - Math.Floor(hours / 24) * 24;
        public static int Day(double hours) => (int)Math.Floor(hours / 24);
        public static string Clock(double hours)
        {
            double h = HourOfDay(hours);
            return $"{(int)h:00}:{(int)(h * 60 % 60):00}";
        }

        /// <summary>The sun's height above the horizon and its bearing from north, in radians.</summary>
        public static void Sun(double hours, out float height, out float bearing)
        {
            double tilt = 23.44 * Math.PI / 180 * Math.Cos(2 * Math.PI * (Day(hours) - 20) / 365), h = (HourOfDay(hours) - Noon) * Math.PI / 12;
            double s = Math.Sin(Latitude) * Math.Sin(tilt) + Math.Cos(Latitude) * Math.Cos(tilt) * Math.Cos(h);
            height = (float)Math.Asin(s);
            bearing = (float)(Math.Atan2(Math.Sin(h), Math.Cos(h) * Math.Sin(Latitude) - Math.Tan(tilt) * Math.Cos(Latitude)) + Math.PI);
        }

        float N(double t, float row) => M.Noise((float)t + seed, row + seed * 0.37f);

        float PressureAt(double hours) => 1014 + 22 * (0.7f * N(hours / 34, 1) + 0.3f * N(hours / 11, 2) - 0.5f);

        /// <summary>The weather, the light and the warmth of the surface that were asked for last. Within one moment they are asked for many times.</summary>
        double seenAt = double.NaN, litAt = double.NaN, warmAt = double.NaN; Weather seen; float litUnder, lit, warm;

        public Weather At(double hours)
        {
            if (hours == seenAt) return seen; var w = new Weather();
            float h = (float)HourOfDay(hours);
            w.Pressure = PressureAt(hours);
            w.Trend = w.Pressure - PressureAt(hours - 3);
            // Low and falling pressure brings the clouds, and thick cloud brings the rain.
            w.Cloud = M.Clamp01(0.42f + (1014 - w.Pressure) * 0.05f - w.Trend * 0.05f + (N(hours / 5, 3) - 0.5f) * 0.9f);
            w.Rain = M.Smooth(0.78f, 1, w.Cloud) * M.Smooth(0.35f, 0.6f, N(hours / 2.2, 4));
            float day = M.Smooth(8, 14, h) * (1 - M.Smooth(17, 22, h));
            w.Wind = 0.3f + 4.6f * N(hours / 4, 5) * (0.25f + 0.75f * day) + 2.2f * w.Rain;
            w.WindAngle = 6.283f * (N(hours / 26, 6) * 1.2f);
            w.Air = 14 + 6.5f * (float)Math.Sin((h - 9.5f) / 24 * 6.283f) - 3 * (w.Cloud - 0.4f) + 5 * (N(hours / 60, 7) - 0.5f) - (high ? 6 : 0);
            w.Mist = M.Smooth(3, 5, h) * (1 - M.Smooth(6.5f, 9, h)) * (1 - M.Smooth(0.8f, 2.2f, w.Wind)) * M.Smooth(0.3f, 0.7f, N(hours / 24, 8));
            // The river is colder than the air of the night: nearly every morning mist lies on it, and it goes late.
            if (runs) w.Mist = M.Smooth(2.5f, 4.5f, h) * (1 - M.Smooth(7.2f, 9.8f, h)) * (1 - M.Smooth(1.8f, 4, w.Wind)) * (1 - 0.8f * w.Rain) * (0.55f + 0.45f * M.Smooth(0.25f, 0.6f, N(hours / 24, 8)));
            seenAt = hours; return seen = w;
        }

        /// <summary>Daylight at the surface: 1 is a clear noon, about 0.02 is dusk, and night never quite reaches 0.</summary>
        public float Light(double hours, in Weather w)
        {
            if (hours == litAt && w.Cloud == litUnder) return lit; litAt = hours; litUnder = w.Cloud; Sun(hours, out float height, out _);
            float twilight = 0.03f * M.Smooth(-0.2f, 0.02f, height);
            return lit = 0.0006f + (twilight + Math.Max(0, (float)Math.Sin(height)) * 1.12f) * (1 - 0.72f * w.Cloud);
        }

        /// <summary>
        /// Water temperature in Celsius. In summer a warm layer lies over cold deep water, and between them, at about
        /// 5.5 metres, it falls quickly. Shallow water follows the day. The tarn is fed by snow, and the warm layer is thin.
        /// </summary>
        public float Water(double hours, float bed, float depth, in Weather w)
        {
            float h = (float)HourOfDay(hours);
            if (hours != warmAt) { warmAt = hours; warm = 17.2f + 0.02f * (float)(hours / 24) + 3 * (N(hours / 70, 9) - 0.5f); } float top = warm;
            float swing = (float)Math.Sin((h - 11) / 24 * 6.283f); if (runs) return 13.2f + 0.35f * (M.Clamp(top, 14, 20) - 17.5f) + swing * (0.9f + 1.8f * (1 - M.Smooth(0.5f, 1.6f, bed))) * (1 - 0.5f * w.Cloud);
            top += swing * (0.7f + 2.6f * (1 - M.Smooth(0.6f, 3, bed))) * (1 - 0.5f * w.Cloud);
            if (high) { top = 1.3f + 0.66f * top; return 5 + (top - 5) / (1 + (float)Math.Exp((depth - 3.4f) / 0.8f)); }
            return 7 + (top - 7) / (1 + (float)Math.Exp((depth - 5.5f) / 0.9f));
        }

        /// <summary>The share of daylight that reaches a depth. The lake is fairly clear, the tarn very clear.</summary>
        public static float Dim(float depth) => (float)Math.Exp((Lake.High ? -0.22f : Lake.Runs ? -0.30f : -0.38f) * depth);
    }
}
