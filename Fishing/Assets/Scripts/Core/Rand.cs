using System;

namespace Fishing.Core
{
    /// <summary>A small seeded random source, so that a simulated trip can be repeated exactly.</summary>
    public sealed class Rand
    {
        ulong s;
        public Rand(ulong seed) { s = seed * 0x9E3779B97F4A7C15UL + 0x1234567UL; if (s == 0) s = 1; }

        public float Next()
        {
            s ^= s << 13; s ^= s >> 7; s ^= s << 17;
            return (float)((s >> 40) / (double)(1UL << 24));
        }

        public float Range(float a, float b) => a + (b - a) * Next();
        public int Pick(int n) => Math.Min(n - 1, (int)(Next() * n));
        /// <summary>True about once every 1/rate seconds.</summary>
        public bool Chance(float rate, float dt) => Next() < 1 - (float)Math.Exp(-rate * dt);

        public float Normal()
        {
            float u = Math.Max(1e-6f, Next());
            return (float)(Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * Next()));
        }
    }

    /// <summary>Smooth noise and small shaping functions.</summary>
    public static class M
    {
        public static float Clamp01(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        public static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        /// <summary>1 at the middle, falling to 0.61 one width away and 0.14 two widths away.</summary>
        public static float Bell(float x, float mid, float width) { float d = (x - mid) / width; return (float)Math.Exp(-0.5 * d * d); }
        /// <summary>1 inside a range, and a bell's tail outside it.</summary>
        public static float Within(float x, float lo, float hi, float tail) => x < lo ? Bell(x, lo, tail) : x > hi ? Bell(x, hi, tail) : 1;

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        /// <summary>Value noise from 0 to 1.</summary>
        public static float Noise(float x, float y)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        public static float Fractal(float x, float y, int octaves)
        {
            float sum = 0, amp = 0.5f, all = 0;
            for (int i = 0; i < octaves; i++) { sum += amp * Noise(x, y); all += amp; amp *= 0.5f; x = x * 2.03f + 17.1f; y = y * 2.03f + 31.7f; }
            return sum / all;
        }
    }
}
