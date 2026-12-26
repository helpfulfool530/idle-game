using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    public enum Bottom { Silt, Sand, Gravel, Rock }

    /// <summary>
    /// The shape of the water one is at. The first is a forested lake about 230 by 150 metres, written here; the second is
    /// the <see cref="Tarn"/> above it. Everything is worked out from the position, so that the picture, the fish and the
    /// tests all see the same lake. Metres; x is east, z is north, and the water's surface is at height 0.
    /// </summary>
    public static class Lake
    {
        /// <summary>The names of the waters, and which of them all of this speaks of now.</summary>
        public static readonly string[] Names = { "Cedar Hollow Lake", Tarn.Name, River.Name };
        public static int Water { get; private set; } = -1;
        public static string Name => Names[Water];
        /// <summary>True at the tarn: high up, cold and clear, with few trees and no dock.</summary>
        public static bool High => Water == 1;
        /// <summary>True at the river: the water moves, see <see cref="Flow"/>.</summary>
        public static bool Runs => Water == 2;
        /// <summary>How fast the water goes at a place and so many metres below the surface. It stands still everywhere but at the river.</summary>
        public static Vector2 Flow(float x, float z, float down) => Runs ? River.Flow(x, z, down) : default;
        /// <summary>A place on the shore, or so many metres inland of it.</summary>
        public static Vector2 Shore(float angle, float off = 0) { if (Runs) return River.Bank(angle, off); var p = ShorePoint(angle); return off == 0 ? p : p * (1 + off / p.Length()); }
        /// <summary>The way from a place toward the middle of the water.</summary>
        public static Vector2 Inward(float x, float z) => Runs ? River.Inward(x, z) : -Vector2.Normalize(new Vector2(x, z));

        static Lake() { Go(0); }

        /// <summary>Goes to another water. A number that does not exist, as a stranger's computer might send, is the first.</summary>
        public static void Go(int water)
        {
            if (water < 0 || water >= Names.Length) water = 0; if (water == Water) return; if (water == 2) River.Make(); Water = water;
            if (High || Runs) { var t = Runs ? River.Stand() : Tarn.Stand(); DockStart = t.Start; DockDir = t.Way; DockLength = t.Long; } else { DockDir = new Vector2(0.12f, 0.9928f); DockStart = ShorePoint(-1.35f) - DockDir * 2.5f; DockLength = 15; }
            Snags = MakeSnags(); Trunks = Array.ConvertAll(Snags, TrunkOf); Wood = MakeWood(); Haunts = MakeHaunts();
        }

        /// <summary>Side of the square of land that is drawn, with the lake in the middle.</summary>
        public const float Land = 512;
        /// <summary>How far from the water one can walk.</summary>
        public const float Walk = 45;

        /// <summary>The dock on the south shore: where it leaves the land, its direction and its length. At the tarn it is a tongue of granite, which is part of the ground.</summary>
        public const float DockWidth = 2.2f, DockHeight = 0.55f;
        public static float DockLength { get; private set; }
        public static Vector2 DockDir { get; private set; }
        public static Vector2 DockStart { get; private set; }

        /// <summary>Drowned trees. Fish hide beside them, and a hooked one will try to reach them.</summary>
        public static Vector3[] Snags { get; private set; }

        /// <summary>How each of them lies: the trunk, from the foot on the side of the bank to the tip, which stands up toward the open water, and its branches.</summary>
        public struct Trunk { public Vector3 Foot, Mid, Tip; public (Vector3 From, Vector3 To)[] Twigs; }
        public static Trunk[] Trunks { get; private set; }
        /// <summary>What of them comes near enough to the surface to stop a boat, as points close to each other.</summary>
        public static Vector2[] Wood { get; private set; }

        static Trunk TrunkOf(Vector3 s)
        {
            var r = new Rand((ulong)(long)(s.X * 1000) ^ (ulong)(long)(s.Z * 7000)); var o = Vector3.Normalize(new Vector3(-s.X, 0, -s.Z)); if (Runs) { var i_ = River.Inward(s.X, s.Z); o = new Vector3(i_.X, 0, i_.Y); } var side = new Vector3(-o.Z, 0, o.X); var foot = new Vector3(s.X, 0, s.Z) - o * 3; foot.Y = Ground(foot.X, foot.Z) + 0.1f;
            var tip = new Vector3(s.X, 0, s.Z) + o * 3.4f; tip.Y = Ground(tip.X, tip.Z) + r.Range(0.4f, 1.6f); var t = new Trunk { Foot = foot, Tip = tip, Mid = (foot + tip) / 2 + side * r.Range(-0.4f, 0.4f), Twigs = new (Vector3, Vector3)[7] };
            for (int i = 0; i < 7; i++) { var p = Vector3.Lerp(foot, tip, r.Range(0.25f, 0.95f)); t.Twigs[i] = (p, p + Vector3.Normalize(side * r.Range(-1, 1) + new Vector3(0, r.Range(0.1f, 1), 0) + o * 0.5f) * r.Range(0.5f, 1.5f)); } return t;
        }

        static Vector2[] MakeWood()
        {
            var list = new List<Vector2>(); void Add(Vector3 a, Vector3 b) { int n = (int)Math.Ceiling(Vector3.Distance(a, b) / 0.12f); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); if (p.Y > -0.3f && p.Y < 0.7f) list.Add(new Vector2(p.X, p.Z)); } }
            foreach (var t in Trunks) { Add(t.Foot, t.Mid); Add(t.Mid, t.Tip); foreach (var (from, to) in t.Twigs) Add(from, to); }
            // The outer posts of the dock, whose corners might else come between two planks of a hull.
            if (!High && !Runs) foreach (int s in new[] { -1, 1 }) list.Add(DockStart + DockDir * (DockLength + 0.05f) + new Vector2(DockDir.Y, -DockDir.X) * (s * (DockWidth / 2 + 0.08f))); return list.ToArray();
        }

        public static float ShoreRadius(float angle) => High ? Tarn.ShoreRadius(angle) :
            92 + 22 * (float)Math.Cos(2 * angle) + 8 * (float)Math.Sin(3 * angle + 0.6f) + 4.5f * (float)Math.Sin(5 * angle + 1.9f) + 1.6f * (float)Math.Sin(13 * angle);

        public static Vector2 ShorePoint(float angle) => Runs ? River.Bank(angle, 0) :
            new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * ShoreRadius(angle);

        internal static float Toward(float angle, float at, float width)
        {
            float d = angle - at; if (d > 3.14f || d < -3.14f) d = (float)Math.IEEERemainder(d, 2 * Math.PI);
            return (float)Math.Exp(-0.5 * d * d / (width * width));
        }

        /// <summary>How much a place belongs to the shallow bay in the west, from 0 to 1.</summary>
        public static float Bay(float x, float z) => Runs ? 0 : High ? Tarn.Bay(x, z) : Toward((float)Math.Atan2(z, x), 3.14f, 0.55f);
        /// <summary>How much a place belongs to the rocky north shore, from 0 to 1.</summary>
        public static float Cliff(float x, float z) => Runs ? River.Point(x, z) : High ? Tarn.Cliff(x, z) : Toward((float)Math.Atan2(z, x), 1.45f, 0.45f);
        /// <summary>How much a place belongs to the mouth of the creek in the east, from 0 to 1.</summary>
        public static float Creek(float x, float z) => Runs ? 0 : High ? Tarn.Creek(x, z) : Toward((float)Math.Atan2(z, x), 0.1f, 0.22f);

        /// <summary>How much of the ground is bare rock, from 0 to 1. Only the tarn has such places.</summary>
        public static float Stone(float x, float z) => High ? Tarn.Stone(x, z) : Runs ? River.Point(x, z) : 0;

        /// <summary>Metres to the water's edge: above 0 on land, below 0 in the lake.</summary>
        public static float FromShore(float x, float z) => Runs ? River.FromShore(x, z) : (float)Math.Sqrt(x * x + z * z) - ShoreRadius((float)Math.Atan2(z, x));
        /// <summary>So far from the middle there is water in every direction, and nobody has to ask for the shore.</summary>
        public static float Open => Runs ? 0 : High ? 14 : 54;

        /// <summary>1 in the valley that opens behind the far shore, as seen from the dock, toward the snowy peak; 0 beside it.</summary>
        public static float Valley(float x, float z)
        {
            if (High) return Tarn.Valley(x, z); if (Runs) return 0; const float ax = 0.32f, az = 0.947f; float px = x - DockStart.X, pz = z - DockStart.Y, along = px * ax + pz * az; if (along < 0) return 0;
            float beside = Math.Abs(px * az - pz * ax), half = 26 + 0.20f * along; return M.Smooth(half * 1.7f, half * 0.6f, beside) * M.Smooth(60, 150, along);
        }

        /// <summary>Height of the ground or the lake bed.</summary>
        public static float Ground(float x, float z)
        {
            if (High) return Tarn.Ground(x, z); if (Runs) return River.Ground(x, z);
            float angle = (float)Math.Atan2(z, x), radius = ShoreRadius(angle), off = (float)Math.Sqrt(x * x + z * z) - radius, bay = Toward(angle, 3.14f, 0.55f), cliff = Toward(angle, 1.45f, 0.45f), creek = Toward(angle, 0.1f, 0.22f);
            if (off < 0)
            {
                float middle = M.Smooth(0.25f, 0.85f, -off / radius);
                float slope = 0.13f - 0.085f * bay + 0.32f * cliff - 0.03f * creek;
                float deepest = 6.5f - 4.7f * bay + 2.5f * cliff - 2.5f * creek;
                slope += (0.3f - slope) * middle; deepest += (10.5f - deepest) * middle;
                // In the very middle every direction must agree on the depth.
                float into = off + (-92 - off) * M.Smooth(0.55f, 0.97f, -off / radius);
                float depth = deepest * (1 - (float)Math.Exp(into * slope / deepest));
                // Holes and humps, which matter to somebody who sets a depth in centimetres.
                depth += (M.Fractal(x * 0.09f, z * 0.09f, 3) - 0.5f) * 1.3f * M.Smooth(2, 14, -off) * M.Smooth(0.2f, 2.5f, depth);
                return -Math.Max(0.02f, depth);
            }
            float bank = 0.35f * (1 - (float)Math.Exp(-off / 1.2f)) + off * (0.035f + 0.1f * cliff);
            float hills = M.Smooth(12, 170, off) * (10 + 46 * M.Fractal(x * 0.011f + 5, z * 0.011f + 9, 4));
            float bumps = (M.Fractal(x * 0.12f, z * 0.12f, 3) - 0.5f) * 0.9f * M.Smooth(1, 9, off);
            float rocks = cliff * 2.2f * M.Smooth(1, 7, off) * M.Noise(x * 0.23f, z * 0.23f);
            // The creek has cut a small valley.
            float cut = creek * M.Smooth(3, 30, off) * 0.8f;
            return Math.Max(0.02f, bank + bumps + rocks + hills * (1 - 0.6f * cut) * (1 - 0.86f * Valley(x, z)));
        }

        public static float Depth(float x, float z) => Math.Max(0, -Ground(x, z));
        public static float Depth(Vector2 p) => Depth(p.X, p.Y);

        /// <summary>How thick the plants of the edge stand, from 0 to 1: reeds at the lake, sedge at the tarn.</summary>
        public static float Reeds(float x, float z) => M.Smooth(0.5f, 0.62f, M.Fractal(x * 0.07f + 15, z * 0.07f + 25, 3) + 0.14f * Bay(x, z)) * (1 - Cliff(x, z)) * (Runs ? 0 : 1);
        /// <summary>Water plants, from 0 (bare) to 1 (a thick bed). They need light, so they stop at about 3.5 metres.</summary>
        public static float Weed(float x, float z) => Weed(x, z, Depth(x, z));
        /// <summary>The same for whoever knows the depth there already.</summary>
        public static float Weed(float x, float z, float d)
        {
            if (High) return Tarn.Weed(x, z, d); if (Runs) return 0;
            if (d < 0.25f || d > 4) return 0;
            float grows = M.Smooth(0.25f, 0.8f, d) * (1 - M.Smooth(2.4f, 3.8f, d));
            float patch = M.Smooth(0.46f, 0.68f, M.Fractal(x * 0.075f + 40, z * 0.075f + 80, 3) + 0.22f * Bay(x, z));
            return grows * patch * (1 - 0.85f * Cliff(x, z)) * (1 - 0.7f * Creek(x, z));
        }

        /// <summary>Lily pads float over the shallow plants of the bay.</summary>
        public static float Lilies(float x, float z)
        {
            float d = High || Runs ? 0 : Depth(x, z);
            return d < 0.3f || d > 1.7f ? 0 : M.Smooth(0.35f, 0.8f, Bay(x, z)) * M.Smooth(0.5f, 0.62f, M.Fractal(x * 0.1f + 3, z * 0.1f + 7, 2));
        }

        /// <summary>Shade and shelter from wood: the dock and the drowned trees, from 0 to 1.</summary>
        public static float Shelter(Vector2 p)
        {
            var d = p - DockStart; float along = M.Clamp(Vector2.Dot(d, DockDir), 0, DockLength);
            float best = Runs ? 99 : Vector2.Distance(p, DockStart + DockDir * along); if (Runs) foreach (var q in River.Rocks) best = Math.Min(best, Math.Max(0, Vector2.Distance(p, q.At) - q.Wide) + 1);
            foreach (var s in Snags) best = Math.Min(best, Vector2.Distance(p, new Vector2(s.X, s.Z)));
            return M.Bell(best, 0, 5);
        }

        /// <summary>A place where a large fish may live, and how anglers would speak of it.</summary>
        public struct Haunt { public Vector2 At; public string Where; }

        /// <summary>The drowned trees, the cliffs, the creek mouth, the lilies of the bay: all within a cast of the shore. And a few places far out, which only a boat or a heavy lead reaches.</summary>
        public static Haunt[] Haunts { get; private set; }

        static Haunt[] MakeHaunts()
        {
            var list = new List<Haunt>(); string[] sides = { "east", "northeast", "north", "northwest", "west", "southwest", "south", "southeast" };
            if (Runs) { foreach (var (x, across, where) in River.Places) list.Add(new Haunt { At = River.At(x, across), Where = where }); return list.ToArray(); }
            string Side(Vector2 p) => sides[((int)Math.Round(Math.Atan2(p.Y, p.X) / (Math.PI / 4)) + 8) % 8];
            foreach (var s in Snags) { var p = new Vector2(s.X, s.Z); if (FromShore(p.X, p.Y) > -21) list.Add(new Haunt { At = p, Where = $"by a drowned tree off the {Side(p)} shore" }); }
            void Off(float angle, float off, string where) { var p = ShorePoint(angle) * (1 - off / ShoreRadius(angle)); if (Depth(p) > 0.8f) list.Add(new Haunt { At = p, Where = where }); }
            if (High) { Tarn.Haunts(Off); return list.ToArray(); }
            foreach (float a in new[] { 1.15f, 1.45f, 1.75f }) { Off(a, 7, "under the cliffs"); Off(a, 15, "off the cliffs, where it is deep"); }
            Off(0.1f, 9, "at the creek mouth"); Off(-0.02f, 16, "off the creek mouth"); Off(0.24f, 15, "off the creek mouth");
            foreach (float a in new[] { 2.7f, 3.0f, 3.3f, 3.6f }) { Off(a, 12, "in Lily Bay"); Off(a, 19, "at the outer edge of Lily Bay"); }
            foreach (var (x, z, where) in new[] { (2f, 27f, "far out, off the cliffs"), (32f, 9f, "far out in the east, where the lake bed falls away"), (-33f, 9f, "far out, where Lily Bay drops into the deep"), (0f, 6f, "over the deepest part of the lake"), (9f, -16f, "far out, straight off the dock") }) list.Add(new Haunt { At = new Vector2(x, z), Where = where });
            return list.ToArray();
        }
        /// <summary>Too far out for an angler on the bank with a float or a lure.</summary>
        public static bool FarOut(Vector2 p) => FromShore(p.X, p.Y) < -27;

        public static Bottom BottomAt(float x, float z)
        {
            if (High) return Tarn.BottomAt(x, z); if (Runs) return River.BottomAt(x, z); if (Cliff(x, z) > 0.45f) return Bottom.Rock;
            if (Creek(x, z) > 0.35f) return Bottom.Gravel;
            return Bay(x, z) > 0.4f || Depth(x, z) > 5 ? Bottom.Silt : Bottom.Sand;
        }

        /// <summary>How deep the water is in which one stands in boots, and how deep in waders.</summary>
        public const float Boots = 0.65f, Waders = 1.1f;
        /// <summary>Whether somebody who goes so deep can walk here: over the dock, the land around, and out into the water.</summary>
        public static bool Walks(float x, float z, float deep, float steady = River.Steady) => Runs ? Math.Abs(x) < River.End && Ground(x, z) > -deep && FromShore(x, z) < Walk && River.Stands(x, z, steady) : OnDock(x, z, -0.12f) || Ground(x, z) > -deep && FromShore(x, z) < Walk && !(OnDock(x, z, 0.25f) && Ground(x, z) < 0.1f);

        /// <summary>Where the planks of the dock are, for walking and for casting.</summary>
        public static bool OnDock(float x, float z, float margin = 0)
        {
            if (High || Runs) return false; var p = new Vector2(x, z) - DockStart;
            float along = Vector2.Dot(p, DockDir), across = Math.Abs(p.X * DockDir.Y - p.Y * DockDir.X);
            return along > -margin && along < DockLength + margin && across < DockWidth / 2 + margin;
        }

        static Vector3[] MakeSnags()
        {
            if (Runs) return River.Wood(); var r = new Rand(High ? 78ul : 77); var list = new List<Vector3>();
            while (list.Count < (High ? 5 : 14))
            {
                float a = r.Range(0, 6.283f), off = r.Range(4, High ? 11 : 26); if (High && Vector2.Distance(ShorePoint(a), DockStart) < 14) continue;
                var p = ShorePoint(a) * (1 - off / ShoreRadius(a));
                float d = Depth(p);
                if (d > 1 && d < 5.5f) list.Add(new Vector3(p.X, -d, p.Y));
            }
            return list.ToArray();
        }
    }
}
