using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;

namespace Fishing.Core
{
    /// <summary>
    /// A map of the lake bed: bands of color for the depth, lines between them, and the places where a number fits on a line.
    /// It only makes the picture's bytes, so that it can be looked at without Unity.
    /// </summary>
    public sealed class Chart
    {
        /// <summary>Where the lines are drawn, in metres. They lie closer together in the shallows, where a float is fished.</summary>
        public static readonly float[] InFeet = { 2 * Foot, 4 * Foot, 6 * Foot, 8 * Foot, 10 * Foot, 15 * Foot, 20 * Foot, 25 * Foot, 30 * Foot };
        public static readonly float[] InMetres = { 0.5f, 1, 1.5f, 2, 3, 4, 5, 6, 8 };
        const float Foot = 0.3048f; const int Step = 3;

        public struct Mark { public Vector2 At; public float Turn; public int Level; }

        public readonly int W, H; public readonly Vector2 Middle; public readonly float Scale; public readonly float[] Levels;
        /// <summary>Four bytes for each point, from the lower left.</summary>
        public readonly byte[] Pixels; public readonly List<Mark> Marks = new List<Mark>();
        readonly float[] ground; readonly byte[] bed; readonly int gw, gh;

        /// <param name="scale">Metres in one point of the picture.</param>
        public Chart(int w, int h, Vector2 middle, float scale, bool metric)
        {
            W = w; H = h; Middle = middle; Scale = scale; Levels = metric ? InMetres : InFeet; Pixels = new byte[w * h * 4]; gw = w / Step + 3; gh = h / Step + 3; ground = new float[gw * gh];
            Parallel.For(0, gh, j => { for (int i = 0; i < gw; i++) { var p = Place((i - 1) * Step, (j - 1) * Step); ground[j * gw + i] = Lake.Ground(p.X, p.Y); } });
            bed = new byte[Pixels.Length]; Parallel.For(0, H, Row); Numbers();
        }

        /// <summary>The place in the lake that a point of the picture shows, and the other way round.</summary>
        public Vector2 Place(float x, float y) => Middle + new Vector2(x - W / 2f, y - H / 2f) * Scale;
        public Vector2 Point(Vector2 p) => (p - Middle) / Scale + new Vector2(W / 2f, H / 2f);

        float At(float x, float y)
        {
            x = M.Clamp(x / Step + 1, 0, gw - 1.001f); y = M.Clamp(y / Step + 1, 0, gh - 1.001f); int i = (int)x, j = (int)y; x -= i; y -= j; int k = j * gw + i;
            return (ground[k] * (1 - x) + ground[k + 1] * x) * (1 - y) + (ground[k + gw] * (1 - x) + ground[k + gw + 1] * x) * y;
        }

        /// <summary>The color of a band: 0 is the water's edge, and the last is deeper than every line.</summary>
        public static Vector3 Band(int band, int count)
        {
            float t = band / (float)count * 3; var c = new[] { new Vector3(0.79f, 0.90f, 0.86f), new Vector3(0.38f, 0.67f, 0.74f), new Vector3(0.11f, 0.33f, 0.52f), new Vector3(0.035f, 0.10f, 0.24f) }; int i = Math.Min(2, (int)t); return Vector3.Lerp(c[i], c[i + 1], t - i);
        }

        static readonly Vector3 Ink = new Vector3(0.02f, 0.09f, 0.16f), Pale = new Vector3(0.45f, 0.66f, 0.76f), Green = new Vector3(0.10f, 0.42f, 0.16f), Sand = new Vector3(0.85f, 0.79f, 0.62f), Wood = new Vector3(0.60f, 0.46f, 0.30f), Orange = new Vector3(0.98f, 0.45f, 0.10f);

        static void Put(byte[] to, int k, Vector3 c) { to[k] = (byte)(255 * M.Clamp01(c.X)); to[k + 1] = (byte)(255 * M.Clamp01(c.Y)); to[k + 2] = (byte)(255 * M.Clamp01(c.Z)); to[k + 3] = 255; }

        /// <summary>One row of what never changes: the bed, the lines, the plants and the land.</summary>
        void Row(int y)
        {
            const int cell = 9; int row = y / cell, shift = row % 2 * 5; bool tuft = false;
            for (int x = 0; x < W; x++)
            {
                float g = At(x, y), gx = At(x + 1, y) - g, gy = At(x, y + 1) - g, steep = Math.Max(1e-5f, (float)Math.Sqrt(gx * gx + gy * gy)); Vector3 c;
                // Plants are small green tufts.
                if (y % cell < 4 && (x == 0 || (x + shift) % cell == 0)) { var q = Place(x + 2, row * cell + 2); tuft = Lake.Weed(q.X, q.Y) > 0.5f || Lake.Lilies(q.X, q.Y) > 0.5f; }
                if (g < 0)
                {
                    int b = 0; while (b < Levels.Length && -g > Levels[b]) b++; c = Band(b, Levels.Length); if (tuft && y % cell < 4 && (x + shift) % cell < 4) c = Vector3.Lerp(c, Green, 0.75f);
                    float line = 9; foreach (float l in Levels) line = Math.Min(line, Math.Abs(-g - l) / steep); c = Vector3.Lerp(c, b > 5 ? Pale : Ink, 0.62f * M.Clamp01(1.15f - line));
                }
                else { var p = Place(x, y); c = new Vector3(0.21f, 0.27f, 0.18f) * (1 + M.Clamp((gx + gy) / Scale * 0.5f, -0.3f, 0.45f)); if (Lake.FromShore(p.X, p.Y) > Lake.Walk) c *= 0.74f; }
                if (g > -0.05f) c = Vector3.Lerp(c, Sand, M.Clamp01(2.2f - Math.Abs(g) / steep));
                if (Math.Abs(g) < 3) { var p = Place(x, y); if (Lake.OnDock(p.X, p.Y)) c = Wood; }
                Put(bed, (y * W + x) * 4, c);
            }
        }

        /// <summary>Lays over the bed what changes: an orange line where the hook, as deep as it is set, just touches the bottom, and a broken circle as far as a full cast goes.</summary>
        public void Draw(float hook, Vector2 angler, float reach)
        {
            Buffer.BlockCopy(bed, 0, Pixels, 0, bed.Length);
            Parallel.For(0, H, y =>
            {
                for (int x = 0; x < W; x++)
                {
                    float g = At(x, y); if (g > 0 && reach <= 0) continue; float over = 0; int k = (y * W + x) * 4;
                    if (Math.Abs(-g - hook) < 0.6f) { float gx = At(x + 1, y) - g, gy = At(x, y + 1) - g; over = M.Clamp01(2.1f - Math.Abs(-g - hook) / Math.Max(1e-5f, (float)Math.Sqrt(gx * gx + gy * gy))); if (over > 0) Blend(k, Orange, over); }
                    if (reach > 0) { var d = Place(x, y) - angler; float off = Math.Abs(d.Length() - reach) / Scale; if (off < 1.6f && (int)((Math.Atan2(d.Y, d.X) + 7) * reach / Scale / 9) % 2 == 0) Blend(k, Vector3.One, 0.8f * M.Clamp01(1.6f - off)); }
                }
            });
            Snags();
        }

        void Blend(int k, Vector3 c, float a) => Put(Pixels, k, Vector3.Lerp(new Vector3(Pixels[k], Pixels[k + 1], Pixels[k + 2]) / 255, c, a));

        /// <summary>Drowned trees are small crosses, as on a sea chart.</summary>
        void Snags()
        {
            foreach (var s in Lake.Snags)
            {
                var p = Point(new Vector2(s.X, s.Z)); int x = (int)p.X, y = (int)p.Y;
                for (int i = -6; i <= 6; i++) for (int j = -6; j <= 6; j++) { int d = Math.Min(Math.Abs(i - j), Math.Abs(i + j)); if (d > 2 || x + i < 0 || y + j < 0 || x + i >= W || y + j >= H) continue; int k = ((y + j) * W + x + i) * 4; byte v = d < 1 ? (byte)25 : (byte)235; if (d == 1 && Math.Abs(i) + Math.Abs(j) < 11) v = 25; Pixels[k] = v; Pixels[k + 1] = (byte)(v * 0.95f); Pixels[k + 2] = (byte)(v * 0.85f); }
            }
        }

        /// <summary>Finds places on the lines where a number can stand: where the next line is far enough away, and not close to another number.</summary>
        void Numbers()
        {
            var all = new List<(float room, Mark m)>();
            for (int y = 26; y < H - 26; y += 4) for (int x = 34; x < W - 34; x += 4)
            {
                float g = At(x, y); if (g > -0.3f) continue; float gx = (At(x + 3, y) - At(x - 3, y)) / 6, gy = (At(x, y + 3) - At(x, y - 3)) / 6, steep = (float)Math.Sqrt(gx * gx + gy * gy); if (steep < 1e-5f) continue;
                int l = 0; for (int i = 1; i < Levels.Length; i++) if (Math.Abs(-g - Levels[i]) < Math.Abs(-g - Levels[l])) l = i; float off = (-g - Levels[l]) / steep; if (Math.Abs(off) > 3) continue;
                float room = 99; if (l > 0) room = Math.Min(room, (Levels[l] - Levels[l - 1]) / steep); if (l + 1 < Levels.Length) room = Math.Min(room, (Levels[l + 1] - Levels[l]) / steep); if (room < 12) continue;
                // The number reads along the line, and never upside down.
                float turn = (float)(Math.Atan2(gx, -gy) * 180 / Math.PI); if (turn > 90) turn -= 180; if (turn < -90) turn += 180; var n = new Vector2(gx, gy) / steep; all.Add((Math.Min(room, 40) - Math.Abs(turn) * 0.15f, new Mark { At = new Vector2(x, y) + n * off, Turn = turn, Level = l }));
            }
            all.Sort((a, b) => b.room.CompareTo(a.room));
            foreach (var (_, m) in all) { bool free = true; foreach (var o in Marks) { float d = Vector2.Distance(o.At, m.At); if (d < 46 || o.Level == m.Level && d < 210) { free = false; break; } } if (free) Marks.Add(m); }
        }
    }
}
