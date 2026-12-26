using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// The waves of the lake. The picture draws them with a tile of slopes that is laid over the water three times, in three sizes; a boat asks here how high the same
    /// water stands under it. The numbers of <see cref="Slopes"/> are those of the water's shader.
    /// </summary>
    public struct Swell
    {
        /// <summary>One train of waves: whole numbers of waves to the tile, so that its edges meet, how high it is and where it begins.</summary>
        public struct Train { public int X, Y; public float High, From; }

        public static readonly Train[] All = Make();
        static Train[] Make()
        {
            var r = new Rand(12); var list = new List<Train>();
            for (int k = 0; k < 46; k++)
            {
                float len = r.Range(1.5f, 13), dir = r.Range(-1.15f, 1.15f); int kx = Round(len * (float)Math.Cos(dir)), ky = Round(len * (float)Math.Sin(dir)); if (kx == 0 && ky == 0) continue;
                list.Add(new Train { X = kx, Y = ky, High = 1 / (float)Math.Pow(kx * kx + ky * ky, 0.55), From = r.Range(0, 6.283f) });
            }
            return list.ToArray();
        }
        static int Round(float f) => (int)Math.Round(f, MidpointRounding.ToEven);

        /// <summary>The height of the tile at a place of it, which runs from 0 to 1.</summary>
        public static float Tile(float u, float v)
        {
            float h = 0; foreach (var t in All) { float a = (t.X * u + t.Y * v) * (float)Math.PI; h += t.High * (1 - 1.6f * Math.Abs((float)Math.Sin(a + t.From)) + 0.2f * (float)Math.Sin(2 * a + t.From)); }
            return h;
        }

        /// <summary>How steep the picture of the tile makes its waves: twice 1.3, over two of its 256 points.</summary>
        const float Slopes = 2.6f * 2 / 256;

        /// <summary>The direction the wind blows toward, how strongly from 0 to 1, and the seconds that the waves have run.</summary>
        public Vector2 Way; public float Strong, Seconds;

        public Swell(in Weather w, float seconds) { Way = new Vector2((float)Math.Cos(w.WindAngle), (float)Math.Sin(w.WindAngle)); Strong = M.Clamp01(w.Wind / 5.5f); Seconds = seconds; }

        /// <summary>Metres that the water stands above or below its mean. The finest waves are left out: no boat feels them.</summary>
        public float At(float x, float z)
        {
            float high = 0.10f + 1.35f * Strong, u = 0.045f, v = 0.17f; const float ruffled = 0.7f;
            return Slopes * high * (Tile(x * u + Way.X * Seconds * 0.012f, z * u + Way.Y * Seconds * 0.012f) - mean) + Slopes * high * 0.07f / 0.17f * ruffled * (Tile(z * v + Way.Y * Seconds * 0.035f, x * v + Way.X * Seconds * 0.035f) - mean);
        }
        static readonly float mean = Mean();
        static float Mean() { float sum = 0; for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) sum += Tile(x / 32f, y / 32f); return sum / 1024; }
    }
}
