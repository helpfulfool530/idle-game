using System;

namespace Fishing.Core
{
    /// <summary>
    /// Salmon and steelhead do not live in the river: they come up it from the sea, each kind in its season, and not evenly but in waves of a few days, the larger ones after rain. So the river of
    /// today is not that of last week. All of it follows from the lake's number, the date and the weather, and is the same for friends. Day 0 is the first of June, see <see cref="Sky"/>.
    /// </summary>
    public static class Runs
    {
        /// <summary>1 from one day of the year to another, and less for so many days before and after.</summary>
        static float Between(int day, float from, float to, float tail) { float y = day % 365, best = 0; foreach (float d in new[] { y, y - 365, y + 365 }) best = Math.Max(best, M.Within(d, from, to, tail)); return best; }

        /// <summary>How much of its season a kind has on a day, from 0 to 1.</summary>
        public static float Season(Species k, int day) => k.Id switch
        {
            // Summer steelhead come from June to October and winter fish from December to April; a few are there all year.
            "steelhead" => Math.Max(0.18f, Math.Max(Between(day, 8, 110, 20), 0.9f * Between(day, 200, 300, 22))),
            // Spring Chinook until early in July, and the large run of the autumn, in September.
            "chinook" => Math.Max(0.06f, Math.Max(0.75f * Between(day, -50, 16, 13), Between(day, 78, 125, 15))),
            "coho" => Math.Max(0.02f, Between(day, 92, 165, 15)),
            _ => 1,
        };

        /// <summary>The wave of the day: every six to nine days fish come in from the sea, and pass on within a few days.</summary>
        static float Wave(Species k, int seed, int day)
        {
            float best = 0; int kind = Array.IndexOf(Species.All, k); for (int c = day / 8 - 1; c <= day / 8; c++) { var r = new Rand((ulong)((seed & 0xFFFF) * 733 + c * 97 + kind * 7919 + 5)); r.Next(); int since = day - (c * 8 + r.Pick(5)); float high = r.Range(0.6f, 1); if (since >= 0) best = Math.Max(best, high * (since < 2 ? 1 : since < 3 ? 0.8f : since < 4 ? 0.5f : since < 5 ? 0.25f : 0)); } return best;
        }

        /// <summary>How many of a kind are in the river on a day, as a share of the most there can be.</summary>
        public static float Of(Species k, int seed, int day, Sky sky)
        {
            if (!k.Runs) return 1; float rain = 0; for (int h = -30; h < 4; h += 3) rain += sky.At(Math.Max(0, day * 24 + h)).Rain; return M.Clamp01(Season(k, day) * (0.22f + 0.78f * Wave(k, seed, day) + M.Clamp(rain * 0.12f, 0, 0.35f)));
        }

        /// <summary>What people at the landing say in the morning, or nothing on a day like any other.</summary>
        public static string Told(int seed, int day, Sky sky)
        {
            string most = null; float best = 0.45f; foreach (var k in Species.All) { if (!k.Runs) continue; float now = Of(k, seed, day, sky); if (now > best && now > 1.25f * Of(k, seed, Math.Max(0, day - 2), sky)) { best = now; most = k.Name; } } return most == null ? null : $"{most} came up in the night. The pools are full of fresh fish.";
        }
    }
}
