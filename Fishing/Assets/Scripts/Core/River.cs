using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// The third water: four hundred metres of a river in the valley below the lake. It runs from west to east: a riffle, a run, a deep pool with a back eddy behind a
    /// point of rock, a tail-out, a second riffle, where a side channel leaves around an island with a log jam at its head, a lower run along a gravel bar, a lower pool, and out of sight.
    /// Asked through <see cref="Lake"/>. The ground and the current are worked out once and kept in a table.
    /// </summary>
    public static class River
    {
        public const string Name = "Skookum Bend";
        /// <summary>So far up and down from the middle one can walk and fish. The water goes on beyond that.</summary>
        public const float End = 200;
        /// <summary>Cubic metres a second, and the share of them that takes the side channel.</summary>
        const float Flows = 17, Aside = 0.07f;

        // ---- the shape ----

        /// <summary>Along the river: half the width to the north and to the south of the middle line, the depth in the channel, how flat the bed is across (2 is a bowl, 5 a table), and where the channel lies between the banks, from -1 (south) to 1.</summary>
        static readonly (float X, float North, float South, float Deep, float Flat, float Lies)[] sections =
        {
            (-256, 14, 13, 0.62f, 4.5f, 0), (-160, 14, 13, 0.62f, 4.5f, 0.1f), (-138, 11.5f, 10, 1.35f, 3, 0.25f), (-104, 11, 9.5f, 1.75f, 2.6f, 0.2f), (-88, 12, 8.5f, 2.6f, 2.4f, 0.2f), (-70, 14, 17, 4.6f, 2.2f, 0.3f), (-45, 15, 18, 5.3f, 2.2f, 0.25f),
            (-22, 15, 15.5f, 3.2f, 2.4f, 0.1f), (4, 15, 14.5f, 1.05f, 3.4f, 0), (22, 14.5f, 14, 0.72f, 4.5f, 0), (44, 13.5f, 13, 0.60f, 4.5f, 0.1f), (62, 9.5f, 12.5f, 1.45f, 2.4f, 0.5f), (100, 9, 12.5f, 1.95f, 2.2f, 0.5f),
            (128, 11, 13, 2.7f, 2.2f, 0.4f), (150, 13, 13, 3.0f, 2.2f, 0.25f), (174, 14, 13.5f, 1.4f, 3, 0.1f), (194, 14, 13.5f, 0.75f, 4.5f, 0), (256, 14, 13.5f, 0.70f, 4.5f, 0),
        };
        static (float North, float South, float Deep, float Flat, float Lies) Section(float x)
        {
            int i = 0; while (i < sections.Length - 2 && x > sections[i + 1].X) i++; var a = sections[i]; var b = sections[i + 1]; float t = M.Smooth(a.X, b.X, x);
            return (M.Lerp(a.North, b.North, t), M.Lerp(a.South, b.South, t), M.Lerp(a.Deep, b.Deep, t), M.Lerp(a.Flat, b.Flat, t), M.Lerp(a.Lies, b.Lies, t));
        }

        /// <summary>The middle line, which winds, and its slope.</summary>
        public static float Middle(float x) => 13 * (float)Math.Sin(x / 60 + 0.6f) + 4.5f * (float)Math.Sin(x / 29 + 2);
        static float Slope(float x) => 13f / 60 * (float)Math.Cos(x / 60 + 0.6f) + 4.5f / 29 * (float)Math.Cos(x / 29 + 2);
        /// <summary>Metres to the north of the middle line.</summary>
        public static float Across(float x, float z) { float s = Slope(x); return (z - Middle(x)) / (float)Math.Sqrt(1 + s * s); }
        /// <summary>The place so far along and so far across.</summary>
        public static Vector2 At(float x, float across) { float s = Slope(x); return new Vector2(x, Middle(x) + across * (float)Math.Sqrt(1 + s * s)); }
        /// <summary>The way downstream.</summary>
        public static Vector2 Along(float x) => Vector2.Normalize(new Vector2(1, Slope(x)));

        const float Leaves = 40, Returns = 146, SideHalf = 3.1f;
        /// <summary>How far to the north of the middle line the side channel runs.</summary>
        static float SideAt(float x) => M.Lerp(9, 27, M.Smooth(Leaves, Leaves + 24, x) * (1 - M.Smooth(Returns - 26, Returns, x)));
        static bool HasSide(float x) => x > Leaves - 4 && x < Returns + 4;
        /// <summary>Whether a place belongs to the side channel.</summary>
        public static bool InSide(float x, float z) { if (x < Leaves + 14 || x > Returns - 16) return false; return Across(x, z) > Section(x).North + 2; }

        static float ShoreOf(float x, float n, in (float North, float South, float Deep, float Flat, float Lies) s) { float main = n > 0 ? n - s.North : -n - s.South; return HasSide(x) ? Math.Min(main, Math.Abs(n - SideAt(x)) - SideHalf) : main; }

        /// <summary>The gravel bar on the inside of the lower bend: 1 on it, 0 beside it.</summary>
        public static float Bar(float x, float z) => x < 48 || x > 146 ? 0 : M.Smooth(48, 70, x) * (1 - M.Smooth(124, 146, x)) * M.Smooth(4, -6, Across(x, z));
        /// <summary>The point of rock at the head of the pool, on the south side.</summary>
        public static float Point(float x, float z) => M.Bell(x, -90, 7) * M.Smooth(2, -5, Across(x, z));

        public struct Rock { public Vector2 At; public float Wide, High; /* metres above the bed */ }
        /// <summary>Boulders in the water. Behind each of them it is quiet.</summary>
        public static readonly Rock[] Rocks = Array.ConvertAll(new[]
        {
            (-196f, 4f, 0.9f, 0.7f), (-178, -5, 1.0f, 0.8f), (-150, 3, 1.1f, 1.0f), (-131, -3.5f, 1.5f, 1.5f), (-122, 4.5f, 1.2f, 1.2f), (-109, 1.5f, 1.7f, 1.7f), (-97, -4.5f, 1.1f, 1.1f), (-14, 6, 1.3f, 1.4f), (0, -5, 1.0f, 0.9f), (9, 5, 1.1f, 0.95f),
            (17, -8, 0.8f, 0.7f), (34, 3, 0.9f, 0.7f), (68, 1.5f, 1.1f, 1.1f), (81, 4.5f, 1.4f, 1.5f), (94, -2, 1.2f, 1.2f), (110, 4, 1.5f, 1.7f), (166, -4, 1.2f, 1.2f), (178, 5, 1.0f, 0.9f), (190, -2, 0.9f, 0.7f),
        }, r => new Rock { At = At(r.Item1, r.Item2), Wide = r.Item3, High = r.Item4 });

        /// <summary>The log jam at the head of the island, and three single trees.</summary>
        internal static Vector3[] Wood() => Array.ConvertAll(new[] { (57f, 8.2f), (60.5f, 7.6f), (64, 8.4f), (59, 5.6f), (-38, 13), (-10, -13.4f), (139, 10.4f) }, w => { var p = At(w.Item1, w.Item2); return new Vector3(p.X, -Lake.Depth(p), p.Y); });

        /// <summary>The place at the pool where the path from the landing comes down to the water.</summary>
        public static (Vector2 Start, Vector2 Way, float Long) Stand() { var p = At(-34, -Section(-34).South); var way = new Vector2(-Along(-34).Y, Along(-34).X); return (p - way * 4, way, 3.4f); }

        static float BedAt(float x, float n, in (float North, float South, float Deep, float Flat, float Lies) s)
        {
            float depth = 0; if (n < s.North && n > -s.South)
            {
                float q = n > 0 ? n / s.North : n / s.South, off = q > s.Lies ? (q - s.Lies) / (1 - s.Lies) : (s.Lies - q) / (1 + s.Lies);
                depth = s.Deep * (1 - (float)Math.Pow(off, s.Flat));
            }
            if (HasSide(x)) { float q = (n - SideAt(x)) / SideHalf; if (q > -1 && q < 1) depth = Math.Max(depth, (0.48f + 0.4f * M.Bell(x, 74, 9)) * (1 - q * q) * M.Smooth(Leaves - 4, Leaves + 8, x) * (1 - M.Smooth(Returns - 8, Returns + 4, x))); }
            return depth;
        }

        static float Shape(float x, float z)
        {
            float n = Across(x, z); var s = Section(x); float off = ShoreOf(x, n, s);
            if (off < 0)
            {
                float d = BedAt(x, n, s); d += (M.Fractal(x * 0.16f + 60, z * 0.16f + 20, 3) - 0.5f) * 0.5f * M.Smooth(0.5f, 4, -off) * M.Smooth(0.15f, 1.6f, d); float y = -Math.Max(0.02f, d);
                foreach (var r in Rocks) { float far = Vector2.Distance(r.At, new Vector2(x, z)) / r.Wide; if (far < 1) y = Math.Min(-0.02f, Math.Max(y, -d + r.High * (float)Math.Sqrt(1 - far * far) * 0.9f)); }
                return y;
            }
            float bar = Bar(x, z), point = Point(x, z), north = n > 0 ? 1 : 0; bool isle = HasSide(x) && n > 0 && n < SideAt(x);
            if (isle) return 0.5f * (1 - (float)Math.Exp(-off / 1.4f)) + 0.12f * off * M.Noise(x * 0.3f, z * 0.3f);
            float bank = (0.55f * (1 - (float)Math.Exp(-off / 1.3f)) + off * (0.05f + 0.05f * north)) * (1 - 0.8f * bar) + bar * 0.03f * off + point * 1.5f * M.Smooth(0, 2.5f, off) * (1 - M.Smooth(7, 13, off));
            float bumps = (M.Fractal(x * 0.12f + 31, z * 0.12f + 8, 3) - 0.5f) * 0.8f * M.Smooth(1.5f, 9, off) * (1 - 0.75f * bar) * (1 - Level(x, z)), hills = M.Smooth(24, 150, off) * (9 + 62 * M.Fractal(x * 0.010f + 71, z * 0.012f + 33, 4));
            return Math.Max(0.02f, bank + bumps + hills);
        }
        /// <summary>The meadow above the pool where the landing stands is nearly level.</summary>
        static float Level(float x, float z) { var (p, way, _) = Stand(); return 1 - M.Smooth(9, 18, Vector2.Distance(new Vector2(x, z), p - way * 12)); }

        // ---- the current ----

        const float EddyX = -66, EddyAcross = -10.8f, EddyLong = 15, EddyWide = 6, EddyTurns = 1.5f;
        static float Ring(float x, float n) { float a = (x - EddyX) / EddyLong, b = (n - EddyAcross) / EddyWide; return a * a + b * b; }
        /// <summary>How much a place belongs to the back eddy, from 0 to 1.</summary>
        public static float Eddy(float x, float z) { float q = Ring(x, Across(x, z)); return q > 1 ? 0 : 1 - q; }

        /// <summary>For every metre along the river, how fast the water goes for its depth: so much that all of it gets through.</summary>
        static readonly float[] pace = MakePace();
        static float[] MakePace()
        {
            var a = new float[513]; for (int i = 0; i <= 512; i++)
            {
                float x = i - 256, sum = 0; var s = Section(x); for (float n = -s.South; n < s.North; n += 0.25f) sum += (float)Math.Pow(BedAt(x, n, s) * (1 - M.Smooth(1.15f, 0.5f, Ring(x, n))), 5 / 3.0) * 0.25f;
                a[i] = Flows * (HasSide(x) && x > Leaves + 10 && x < Returns - 10 ? 1 - Aside : 1) / Math.Max(1, sum);
            } return a;
        }

        /// <summary>The speed of the water at a place, over the whole depth.</summary>
        static Vector2 Stream(float x, float z)
        {
            float n = Across(x, z); var s = Section(x); if (ShoreOf(x, n, s) >= 0) return default; float slope = Slope(x);
            if (InSide(x, z)) { float q = (n - SideAt(x)) / SideHalf, bend = (SideAt(x + 1) - SideAt(x - 1)) / 2; return Vector2.Normalize(new Vector2(1, slope + bend)) * (0.55f * (float)Math.Sqrt(Math.Max(0, 1 - q * q))); }
            var t = Section(x + 1); float share = M.Clamp(n > 0 ? n / s.North : n / s.South, -1, 1), widens = n > 0 ? t.North - s.North : t.South - s.South; float at = M.Clamp(x + 256, 0, 511.9f); int i = (int)at; float k = M.Lerp(pace[i], pace[i + 1], at - i);
            var way = Vector2.Normalize(new Vector2(1, slope + share * widens)); float ring = Ring(x, n); var v = way * (k * (float)Math.Pow(BedAt(x, n, s), 2 / 3.0) * (1 - M.Smooth(1.15f, 0.5f, ring)));
            // The eddy turns: with the river on the outside, and back along the bank.
            if (ring < 1) { float u = 4 * EddyTurns * (1 - ring) * (n - EddyAcross) / (EddyWide * EddyWide), w = -4 * EddyTurns * (1 - ring) * (x - EddyX) / (EddyLong * EddyLong); v += new Vector2(1, slope) * u + new Vector2(0, (float)Math.Sqrt(1 + slope * slope)) * w; }
            // Around a boulder the water parts, and closes again behind a patch of quiet water.
            var here = v; foreach (var r in Rocks)
            {
                var o = new Vector2(x, z) - r.At; float far2 = o.LengthSquared(); if (far2 > 400) continue; float speed = here.Length(); if (speed < 0.01f) break; var a = here / speed; float down = Vector2.Dot(o, a), side = o.X * a.Y - o.Y * a.X, wide = r.Wide * 0.9f, R2 = Math.Max(far2, wide * wide), c = wide * wide / (R2 * R2);
                if (down < r.Wide * 1.5f) v += a * (-speed * c * (down * down - side * side)) + new Vector2(a.Y, -a.X) * (-speed * c * 2 * down * side);
                if (down > -r.Wide * 0.5f) { float dead = 0.85f * (float)Math.Exp(-Math.Pow(side / (r.Wide * 1.1f), 2)) * M.Smooth(-0.5f * r.Wide, 0.6f * r.Wide, down) * (float)Math.Exp(-Math.Max(0, down - r.Wide) / (4.5f * r.Wide)); v *= 1 - dead; }
            }
            return v;
        }

        // ---- the table ----

        const float Cell = 0.5f, Low = -64; const int Wide = 1025, High = 257;
        static readonly float[] ground = new float[Wide * High], shore = new float[Wide * High]; static readonly Vector2[] stream = new Vector2[Wide * High];
        static bool made; static readonly object door = new object();
        /// <summary>Fills the table, once, before anybody asks. Not when the class is first touched: the threads that help would wait for that to be over, and it for them.</summary>
        internal static void Make()
        {
            lock (door) { if (made) return; made = true; }
            System.Threading.Tasks.Parallel.For(0, High, j => { for (int i = 0; i < Wide; i++) { float x = -256 + i * Cell, z = Low + j * Cell; int k = j * Wide + i; ground[k] = Shape(x, z); shore[k] = ShoreOf(x, Across(x, z), Section(x)); stream[k] = Stream(x, z); } });
        }
        static bool Find(float x, float z, out int k, out float u, out float v) { u = (x + 256) / Cell; v = (z - Low) / Cell; k = 0; if (!(u >= 0 && v >= 0 && u < Wide - 1 && v < High - 1)) return false; int i = (int)u, j = (int)v; u -= i; v -= j; k = j * Wide + i; return true; }
        static float Read(float[] a, int k, float u, float v) => (a[k] * (1 - u) + a[k + 1] * u) * (1 - v) + (a[k + Wide] * (1 - u) + a[k + Wide + 1] * u) * v;

        public static float Ground(float x, float z) => Find(x, z, out int k, out float u, out float v) ? Read(ground, k, u, v) : Shape(x, z);
        public static float FromShore(float x, float z) => Find(x, z, out int k, out float u, out float v) ? Read(shore, k, u, v) : ShoreOf(x, Across(x, z), Section(x));

        /// <summary>The speed of the water at a place and a depth below the surface: a fifth faster on top than on the average, and less than half of that among the stones of the bed.</summary>
        public static Vector2 Flow(float x, float z, float down)
        {
            if (!Find(x, z, out int k, out float u, out float v)) return default; var mean = Vector2.Lerp(Vector2.Lerp(stream[k], stream[k + 1], u), Vector2.Lerp(stream[k + Wide], stream[k + Wide + 1], u), v); float bed = Math.Max(0.05f, -Read(ground, k, u, v));
            return mean * (1.22f * (float)Math.Pow(M.Clamp((bed - down) / bed, 0.02f, 1), 0.22));
        }

        // ---- places ----

        /// <summary>A place on a bank: the first half of a turn goes down the south bank, the second half back up the north one. Above 0 the distance goes inland.</summary>
        public static Vector2 Bank(float angle, float off)
        {
            float t = angle / 6.2831853f; t -= (float)Math.Floor(t); bool north = t >= 0.5f; float x = north ? M.Lerp(End - 4, 4 - End, t * 2 - 1) : M.Lerp(4 - End, End - 4, t * 2); var s = Section(x);
            return At(x, north ? s.North + off : -s.South - off);
        }
        /// <summary>Where along the south bank somebody stands who fishes a place: beside it, or a little above.</summary>
        public static float AngleAt(float x) => M.Clamp01((x + End - 4) / (2 * End - 8)) * 3.1415926f * 0.99999f;

        /// <summary>The nearest dry ground to a place in the water: on the south bank, or over there.</summary>
        public static Vector2 Beside(Vector2 at, bool over, float off = 0.5f)
        {
            float x = M.Clamp(at.X, 4 - End, End - 4), n = Across(x, at.Y); if (InSide(at.X, at.Y)) return At(x, SideAt(x) + (n > SideAt(x) ? 1 : -1) * (SideHalf + off)); var s = Section(x); return At(x, over ? s.North + off : -s.South - off);
        }

        /// <summary>The way from a place to the middle of the water it belongs to.</summary>
        public static Vector2 Inward(float x, float z) { var a = Along(x); var north = new Vector2(-a.Y, a.X); float n = Across(x, z), mid = InSide(x, z) ? SideAt(x) : 0; return n > mid ? -north : north; }

        /// <summary>Somewhere in the water.</summary>
        internal static Vector2 Anywhere(Rand r)
        {
            float x = r.Range(4 - End, End - 4); if (x > Leaves + 16 && x < Returns - 18 && r.Next() < 0.16f) return At(x, SideAt(x) + SideHalf * r.Range(-0.8f, 0.8f)); var s = Section(x); float q = r.Range(-0.96f, 0.96f); return At(x, q > 0 ? q * s.North : q * s.South);
        }

        internal static readonly (float X, float Across, string Where)[] Places =
        {
            (-48, 4, "in the deepest part of the pool"), (-58, -3, "along the seam between the pool and the eddy"), (-68, -10, "in the back eddy below the rock point"), (-79, 3, "at the head of the pool, where the run comes in"), (-30, 5, "in the lower half of the pool"), (-36, 11.5f, "by the sunken tree across the pool"), (-54, -13, "in the slack of the eddy, close to the bank"),
            (-124, -3.2f, "behind the big boulder in the upper run"), (-102, 2, "in the slot of the upper run"), (-9, 5.5f, "at the lip of the tail-out"), (62, 5.5f, "beside the log jam"), (74, 26.4f, "in the hole of the side channel"), (88, 5, "in the lower run, behind the boulders"), (117, 4.5f, "where the lower run falls into the pool"), (148, 4, "in the lower pool"), (138, 8.6f, "by the tree of the lower pool"), (152, -4, "off the end of the gravel bar"), (172, 0, "in the tail of the lower pool"),
        };

        public static Bottom BottomAt(float x, float z) { float d = Lake.Depth(x, z); return Point(x, z) > 0.3f ? Bottom.Rock : Eddy(x, z) > 0.3f ? Bottom.Sand : d > 2.6f ? Bottom.Rock : Bottom.Gravel; }

        /// <summary>Whether somebody can stand in the current here: metres of depth times metres a second. With a staff as a third leg one bears more.</summary>
        public const float Steady = 0.6f, WithStaff = 1.0f;
        public static bool Stands(float x, float z, float steady) { float d = Lake.Depth(x, z); return d < 0.25f || d * Flow(x, z, d * 0.6f).Length() < steady; }
    }
}
