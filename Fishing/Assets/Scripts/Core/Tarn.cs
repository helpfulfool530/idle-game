using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// The shape of the second water: a cold tarn of about 100 by 60 metres and six metres deep under a mountain wall, two hours on foot above the lake.
    /// A tongue of granite reaches into it from the south, and one fishes from its end. A brook comes in from the west over
    /// a fan of gravel, and leaves through a wet meadow in the southeast. Asked through <see cref="Lake"/>, never directly.
    /// </summary>
    static class Tarn
    {
        public const string Name = "Marten Tarn";
        /// <summary>The directions, from the middle, of the granite tongue, the wall, the brook and the meadow.</summary>
        public const float Tongue = -1.35f, Wall = 1.5f, Brook = 3.05f, Meadow = -0.5f;
        /// <summary>How far the tongue reaches out, and half its width, as an angle.</summary>
        const float Reach = 8, Half = 0.095f;

        static float C(float x) => (float)Math.Cos(x);
        static float S(float x) => (float)Math.Sin(x);
        static float Angle(float x, float z) => (float)Math.Atan2(z, x);

        /// <summary>Metres from the middle to the shore as it would be without the tongue.</summary>
        static float Plain(float a) => 37.5f + 9 * C(2 * a) + 2.6f * S(3 * a + 0.9f) + 1.8f * S(5 * a + 2.2f) + 0.6f * S(13 * a);
        /// <summary>1 on the tongue, falling to 0 within a step beside it.</summary>
        static float OnTongue(float a, float wider = 1) { float d = (float)Math.IEEERemainder(a - Tongue, 2 * Math.PI) / (Half * wider); d *= d; return (float)Math.Exp(-d * d * d); }

        public static float ShoreRadius(float a) => Plain(a) - Reach * OnTongue(a);

        /// <summary>Where one walks onto the tongue, the way to its end, and the length of it.</summary>
        public static (Vector2 Start, Vector2 Way, float Long) Stand()
        {
            var o = new Vector2(C(Tongue), S(Tongue)); return (o * (Plain(Tongue) + 1), -o, Reach + 0.4f);
        }

        /// <summary>The wet meadow where the brook leaves, the wall in the north with its fallen rock, and the fan of gravel.</summary>
        public static float Bay(float x, float z) => Lake.Toward(Angle(x, z), Meadow, 0.3f);
        public static float Cliff(float x, float z) => Lake.Toward(Angle(x, z), Wall, 0.6f);
        public static float Creek(float x, float z) => Lake.Toward(Angle(x, z), Brook, 0.3f);

        /// <summary>The land falls away behind the meadow, and one looks far out.</summary>
        public static float Valley(float x, float z)
        {
            float off = Lake.FromShore(x, z); return off < 0 ? 0 : Lake.Toward(Angle(x, z), Meadow, 0.34f) * M.Smooth(4, 40, off);
        }

        /// <summary>The packer has pitched his tent on the most level ground there is.</summary>
        static readonly Vector2 camp = Level();
        static Vector2 Level() { var (start, way, _) = Stand(); return start - way * 13 + new Vector2(way.Y, -way.X) * 8; }

        public static float Ground(float x, float z)
        {
            float a = Angle(x, z), radius = ShoreRadius(a), off = (float)Math.Sqrt(x * x + z * z) - radius, bay = Lake.Toward(a, Meadow, 0.3f), cliff = Lake.Toward(a, Wall, 0.6f), creek = Lake.Toward(a, Brook, 0.3f);
            if (off < 0)
            {
                // Beside the tongue the rock goes down steeply, and under the wall the fallen blocks do.
                float share = -off / radius, middle = M.Smooth(0.25f, 0.85f, share), rock = OnTongue(a, 1.25f);
                float slope = 0.24f - 0.14f * bay + 0.42f * cliff - 0.14f * creek + 0.5f * rock;
                float deepest = 4.3f - 3 * bay + 2.2f * cliff - 2.5f * creek;
                slope += (0.4f - slope) * middle; deepest += (7.1f - deepest) * middle;
                float into = off + (-37 - off) * M.Smooth(0.55f, 0.97f, share), depth = deepest * (1 - (float)Math.Exp(into * slope / deepest));
                depth += (M.Fractal(x * 0.13f + 30, z * 0.13f + 50, 3) - 0.5f) * 1.1f * M.Smooth(1.5f, 9, -off) * M.Smooth(0.2f, 2, depth);
                return -Math.Max(0.02f, depth);
            }
            float beside = off - Reach * OnTongue(a), bank = 0.3f * (1 - (float)Math.Exp(-off / 1.0f)) + Math.Max(0, beside) * (0.05f + 0.16f * cliff) * (1 - 0.8f * bay);
            float hills = M.Smooth(14, 130, off) * (7 + 24 * M.Fractal(x * 0.014f + 25, z * 0.014f + 49, 4) + 58 * Lake.Toward(a, Wall, 0.95f));
            float bumps = (M.Fractal(x * 0.15f + 7, z * 0.15f + 3, 3) - 0.5f) * 1.1f * M.Smooth(1, 9, beside) * (1 - M.Smooth(7, 3.8f, Vector2.Distance(new Vector2(x, z), camp))), rocks = cliff * 3 * M.Smooth(1, 8, off) * M.Noise(x * 0.21f + 9, z * 0.21f + 4);
            // The tongue itself: a low back of rock, a little higher in its middle.
            float back = OnTongue(a, 0.8f) * M.Smooth(9, 5, off) * (0.16f * M.Smooth(0.2f, 1.6f, off) + 0.07f * M.Noise(x * 0.8f, z * 0.8f));
            return Math.Max(0.02f, bank + bumps + rocks + back + hills * (1 - 0.94f * Valley(x, z)));
        }

        /// <summary>The granite of the tongue and of the wall, and slabs that show here and there in the meadow.</summary>
        public static float Stone(float x, float z)
        {
            float off = Lake.FromShore(x, z), slabs = M.Smooth(0.60f, 0.68f, M.Fractal(x * 0.07f + 44, z * 0.07f + 17, 3)) * M.Smooth(2, 6, off), wall = Cliff(x, z) * M.Smooth(0.35f, 0.6f, M.Fractal(x * 0.09f + 3, z * 0.09f + 66, 3) + 0.2f * Cliff(x, z));
            return Math.Max(OnTongue(Angle(x, z), 1.1f) * M.Smooth(12, 8, off), Math.Max(slabs, wall));
        }

        /// <summary>Little grows in water that is under ice for half of the year.</summary>
        public static float Weed(float x, float z, float d)
        {
            if (d < 0.35f || d > 3.6f) return 0;
            float patch = M.Smooth(0.52f, 0.72f, M.Fractal(x * 0.11f + 12, z * 0.11f + 90, 3) + 0.25f * Bay(x, z));
            return 0.85f * patch * M.Smooth(0.35f, 0.9f, d) * (1 - M.Smooth(2.4f, 3.5f, d)) * (1 - Cliff(x, z)) * (1 - 0.9f * Creek(x, z)) * (1 - OnTongue(Angle(x, z), 2));
        }

        public static Bottom BottomAt(float x, float z)
        {
            float a = Angle(x, z); if (Cliff(x, z) > 0.4f || OnTongue(a, 1.7f) > 0.4f && Lake.FromShore(x, z) > -5) return Bottom.Rock; if (Creek(x, z) > 0.3f) return Bottom.Gravel;
            return Bay(x, z) > 0.4f || Lake.Depth(x, z) > 4.6f ? Bottom.Silt : Bottom.Sand;
        }

        public static void Haunts(Action<float, float, string> off)
        {
            foreach (float a in new[] { 1.1f, 1.5f, 1.9f }) { off(a, 4, "under the wall, among the fallen rock"); off(a, 11, "off the wall, where it is deep"); }
            off(Brook, 6, "at the gravel fan of the brook"); off(Brook - 0.22f, 13, "off the gravel fan"); off(Brook + 0.3f, 12, "off the gravel fan");
            off(Meadow, 8, "off the wet meadow"); off(Meadow + 0.5f, 7, "near the outlet"); off(Meadow + 0.2f, 15, "outside the outlet, over the edge of the deep water");
            off(Tongue + 0.3f, 7, "in the shade of the granite tongue"); off(Tongue - 0.32f, 8, "on the west side of the granite tongue"); off(2.45f, 9, "off the northwest shore"); off(-2.3f, 8, "off the southwest shore");
        }
    }
}
