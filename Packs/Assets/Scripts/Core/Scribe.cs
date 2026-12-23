using System;
using System.Globalization;
using System.Text;

namespace LiberSeminum
{
    /// <summary>Writes numbers the way the book does.</summary>
    public static class Scribe
    {
        static readonly int[] RomanValue = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        static readonly string[] RomanText = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };

        public static string Roman(int n)
        {
            if (n <= 0 || n >= 4000) return n.ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            for (int i = 0; i < RomanValue.Length; i++)
                while (n >= RomanValue[i]) { sb.Append(RomanText[i]); n -= RomanValue[i]; }
            return sb.ToString();
        }

        /// <summary>Whole numbers up to 99,999, and then thousands.</summary>
        public static string Number(double v)
        {
            v = Math.Floor(v + 1e-6);
            if (v < 100000) return v.ToString("#,0", CultureInfo.InvariantCulture);
            if (v < 1e7) return Math.Floor(v / 1000).ToString("#,0", CultureInfo.InvariantCulture) + "k";
            return Math.Floor(v / 1e6).ToString("#,0", CultureInfo.InvariantCulture) + "m";
        }

        public static string Count(int n, string one, string many = null) => Number(n) + " " + (n == 1 ? one : many ?? one + "s");

        public static string Duration(double seconds)
        {
            int m = (int)(seconds / 60);
            return m < 60 ? Count(m, "minute") : Count(m / 60, "hour") + (m % 60 == 0 ? "" : " and " + Count(m % 60, "minute"));
        }
    }
}
