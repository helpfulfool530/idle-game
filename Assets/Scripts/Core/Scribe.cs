using System;
using System.Globalization;
using System.Text;

namespace LiberSilvae
{
    /// <summary>Writes numbers the way the book does.</summary>
    public static class Scribe
    {
        static readonly string[] Suffix = { "", "k", "m", "b", "t", "qa", "qi", "sx", "sp", "oc", "no" };
        static readonly int[] RomanValue = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        static readonly string[] RomanText = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };

        public static string Roman(int n)
        {
            if (n <= 0) return "\u2013";
            if (n >= 4000) return n.ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            for (int i = 0; i < RomanValue.Length; i++)
                while (n >= RomanValue[i]) { sb.Append(RomanText[i]); n -= RomanValue[i]; }
            return sb.ToString();
        }

        public static string Number(double v)
        {
            if (v < 1) return v.ToString("0.##", CultureInfo.InvariantCulture);
            if (v < 10 && v != Math.Floor(v)) return v.ToString("0.0", CultureInfo.InvariantCulture);
            if (v < 10000) return Math.Floor(v).ToString("#,0", CultureInfo.InvariantCulture);
            int e = Math.Min((int)(Math.Log10(v) / 3 + 1e-9), Suffix.Length - 1);
            double m = v / Math.Pow(1000, e);
            if (m >= 10000) return v.ToString("0.00e0", CultureInfo.InvariantCulture);
            // Round down, so a price never looks affordable before it is.
            double p = m < 10 ? 100 : m < 100 ? 10 : 1;
            return (Math.Floor(m * p + 1e-6) / p).ToString("0.##", CultureInfo.InvariantCulture) + Suffix[e];
        }

        public static string Duration(double seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            int hours = (int)t.TotalHours;
            if (hours == 0) return Count(t.Minutes, "minute");
            return Count(hours, "hour") + (t.Minutes > 0 ? " and " + Count(t.Minutes, "minute") : "");
        }

        public static string Count(int n, string thing) => n + " " + thing + (n == 1 ? "" : "s");
    }
}
