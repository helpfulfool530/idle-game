using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    public sealed partial class Arms
    {
        /// <summary>From this weight on nobody lifts a fish of the river: it stays in the water, on its side in the shallows, and the angler kneels down to it.</summary>
        public const float Heavy = 14; public static bool Lies(Species kind, float kg) => kind != null && kind.Water == 2 && kg >= Heavy;
        /// <summary>Where a fish is held before the eyes, in the angler's space: its middle, the way of its head and that of its back.</summary>
        public static (Vector3 at, Vector3 ahead, Vector3 back) Shown(float metres)
        {
            // The smallest are brought nearer, and lie on their side on the open palm.
            if (metres < Tiny) return (Eyes + new Vector3(-0.27f, -0.27f, 1) * (0.33f + 0.6f * MathF.Max(0, metres - 0.05f)), -Vector3.UnitX, Vector3.Transform(Vector3.UnitY, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 58 * MathF.PI / 180)));
            bool one = metres < Small; float far = MathF.Min(0.40f + 0.38f * metres + MathF.Max(0, metres - 0.95f) * 0.5f, 0.95f);
            // A long fish is held lower, so that the arms go out of the picture below. The longest lies a little across, with its head further away: all of the head is seen, and the hand at the tail reaches it.
            if (metres > 0.8f) { float low = M.Smooth(0.8f, 1.1f, metres), across = M.Smooth(1.1f, 1.8f, metres), turn = 0.33f * across; return (Eyes + new Vector3(M.Lerp(-0.30f, -0.03f, across), -0.07f - 0.15f * low, 1) * far, new Vector3(-MathF.Cos(turn), 0, MathF.Sin(turn)), Vector3.UnitY); }
            return (Eyes + new Vector3(-0.30f, one ? -0.22f : -0.07f, 1) * far, -Vector3.UnitX, Vector3.Transform(Vector3.UnitY, Quaternion.CreateFromAxisAngle(-Vector3.UnitX, (one ? -24 : 0) * MathF.PI / 180)));
        }

        /// <summary>A place where a hand goes through the fish: the triangles of both (the first of three numbers in each list), and how long the cut is.</summary>
        public struct Crossing { public int Fish, Hand; public float Long; public Vector3 At; }

        /// <summary>The sides of the skin as triangles.</summary>
        public static int[] Triangles(Model m) { var tri = new int[m.Quads.Length / 4 * 6]; for (int i = 0, k = 0; i < m.Quads.Length; i += 4) foreach (int j in corners) tri[k++] = m.Same[m.Quads[i + j]]; return tri; }
        static readonly int[] corners = { 0, 1, 2, 0, 2, 3 };

        /// <summary>Finds every triangle of a hand that goes through one of the fish where something is drawn. Both in the same space.</summary>
        public static List<Crossing> Through(Vector3[] skin, int[] tri, FishShape s, Vector3[] fish)
        {
            const float C = 0.006f; var found = new List<Crossing>(); int I(float v) => (int)MathF.Floor(v / C); var lo = new Vector3(1e9f); var hi = -lo; foreach (var p in fish) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            var grid = new Dictionary<long, List<int>>(); long Key(int x, int y, int z) => ((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(z + 100000); var low = new Vector3(1e9f); var high = -low;
            for (int i = 0; i < tri.Length; i += 3)
            {
                var a = skin[tri[i]]; var b = skin[tri[i + 1]]; var c = skin[tri[i + 2]]; var l = Vector3.Min(a, Vector3.Min(b, c)); var u = Vector3.Max(a, Vector3.Max(b, c)); if (l.X > hi.X || l.Y > hi.Y || l.Z > hi.Z || u.X < lo.X || u.Y < lo.Y || u.Z < lo.Z) continue; low = Vector3.Min(low, l); high = Vector3.Max(high, u);
                for (int x = I(l.X); x <= I(u.X); x++) for (int y = I(l.Y); y <= I(u.Y); y++) for (int z = I(l.Z); z <= I(u.Z); z++) { long k = Key(x, y, z); if (!grid.TryGetValue(k, out var g)) grid[k] = g = new List<int>(); g.Add(i); }
            }
            var seen = new HashSet<int>(); var hit = new Vector3[6];
            for (int t = 0; t < s.T.Count; t += 3)
            {
                int ia = s.T[t], ib = s.T[t + 1], ic = s.T[t + 2]; var a = fish[ia]; var b = fish[ib]; var c = fish[ic]; var l = Vector3.Max(low, Vector3.Min(a, Vector3.Min(b, c))); var u = Vector3.Min(high, Vector3.Max(a, Vector3.Max(b, c))); if (l.X > u.X || l.Y > u.Y || l.Z > u.Z) continue; var normal = Vector3.Cross(b - a, c - a); float area = normal.Length(); if (area < 1e-12f) continue; normal /= area; seen.Clear();
                for (int x = I(l.X); x <= I(u.X); x++) for (int y = I(l.Y); y <= I(u.Y); y++) for (int z = I(l.Z); z <= I(u.Z); z++)
                {
                    if (MathF.Abs(Vector3.Dot(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * C - a, normal)) > C || !grid.TryGetValue(Key(x, y, z), out var g)) continue;
                    foreach (int i in g)
                    {
                        if (!seen.Add(i)) continue; var p = skin[tri[i]]; var q = skin[tri[i + 1]]; var r = skin[tri[i + 2]]; int n = 0; if (Pierce(p, q, a, b, c, out var h)) hit[n++] = h; if (Pierce(q, r, a, b, c, out h)) hit[n++] = h; if (Pierce(r, p, a, b, c, out h)) hit[n++] = h; if (Pierce(a, b, p, q, r, out h)) hit[n++] = h; if (Pierce(b, c, p, q, r, out h)) hit[n++] = h; if (Pierce(c, a, p, q, r, out h)) hit[n++] = h; if (n == 0) continue;
                        int e0 = 0, e1 = 0; float far = -1; for (int j = 0; j < n; j++) for (int k = j; k < n; k++) { float f = Vector3.DistanceSquared(hit[j], hit[k]); if (f > far) { far = f; e0 = j; e1 = k; } }
                        for (int k = 0; k <= 8; k++) { var v = Vector3.Lerp(hit[e0], hit[e1], k / 8f); float wb = Vector3.Dot(Vector3.Cross(v - a, c - a), normal) / area, wc = Vector3.Dot(Vector3.Cross(b - a, v - a), normal) / area; if (!s.Solid(s.U[ia] * (1 - wb - wc) + s.U[ib] * wb + s.U[ic] * wc)) continue; found.Add(new Crossing { Fish = t, Hand = i, Long = MathF.Sqrt(far), At = v }); break; }
                    }
                }
            }
            return found;
        }
        static bool Pierce(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c, out Vector3 at)
        {
            at = default; var e = q - p; var n = Vector3.Cross(b - a, c - a); float dp = Vector3.Dot(p - a, n), dq = Vector3.Dot(q - a, n); if (dp > 0 == dq > 0) return false; at = p + e * (dp / (dp - dq)); return Vector3.Dot(Vector3.Cross(b - a, at - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, at - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, at - c), n) >= 0;
        }

        /// <summary>
        /// The fins of a fish in the hands. Those of a pair lie folded along the body. A fin on the back or under the belly folds down where a hand is, as a
        /// real one does, and stands up again beside it. What lies under a finger is pressed flat into the skin.
        /// </summary>
        sealed class Folding
        {
            const float C = 0.005f, Room = 0.0045f, Scrap = 0.0026f; readonly FishShape s; readonly float metres, plump; readonly Dictionary<(int, int, int), List<Vector3>> grid = new Dictionary<(int, int, int), List<Vector3>>(); readonly float[][] most; readonly bool[] flat; public readonly Vector3[] Fold;

            /// <param name="hands">The skin of the hands, in the fish's own space, in metres.</param>
            public Folding(FishShape shape, float metres, float plump, List<Vector3[]> hands)
            {
                s = shape; this.metres = metres; this.plump = plump; Fold = s.Fold.ToArray(); flat = new bool[s.P.Count]; float reach = metres * 0.6f; foreach (var h in hands) foreach (var p in h) if (MathF.Abs(p.X) < 0.08f && MathF.Abs(p.Y) < reach && MathF.Abs(p.Z) < reach) { var k = Cell(p); if (!grid.TryGetValue(k, out var g)) grid[k] = g = new List<Vector3>(); g.Add(p); }
                most = new float[s.Strips.Count][]; for (int i = 0; i < most.Length; i++) most[i] = Stands(s.Strips[i]); for (int i = 0; i < flat.Length; i++) if (s.Is[i] == FishShape.What.Pair && Near(At(i, s.Fold[i]))) flat[i] = true; Lay();
            }

            static (int, int, int) Cell(Vector3 p) => ((int)MathF.Floor(p.X / C), (int)MathF.Floor(p.Y / C), (int)MathF.Floor(p.Z / C));
            bool Near(Vector3 p) { var (x, y, z) = Cell(p); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) for (int k = -1; k <= 1; k++) if (grid.TryGetValue((x + i, y + j, z + k), out var g)) foreach (var v in g) if (Vector3.DistanceSquared(v, p) < Room * Room) return true; return false; }
            Vector3 At(int i, Vector3 fold) => s.Swum(s.P[i] + fold, s.More[i], plump, default, 0, 0) * metres;

            /// <summary>How a place of a fin moves when the fin stands up by only so much: toward its root, and a little to the tail, as rays do that are laid down.</summary>
            Vector3 Down(FishShape.Strip f, int i, int root, float up) { var d = s.P[i] - s.P[root]; return new Vector3(0, -d.Y * (1 - up), -MathF.Abs(d.Y) * 0.6f * (1 - up) * up); }

            /// <summary>How far each ray can stand up before it comes near a hand.</summary>
            float[] Stands(FishShape.Strip f)
            {
                var up = new float[f.Columns]; for (int c = 0; c < up.Length; c++) { up[c] = 1; if (!f.Full[c] || f.Is == FishShape.What.Tail) continue; int root = f.At(1, c, 0), tip = f.At(1, c, f.Rows - 1); float tall = MathF.Abs(s.P[tip].Y - s.P[root].Y) * metres; int n = Math.Max(4, (int)(tall / 0.0015f)); for (int k = 0; k <= n; k++) { float u = k / (float)n; if (!Near(At(tip, Down(f, tip, root, u)))) continue; up[c] = MathF.Max(0, u - 0.08f); if (u < 0.35f) up[c] = 0; break; } }
                return up;
            }

            void Lay()
            {
                for (int q = 0; q < most.Length; q++)
                {
                    var f = s.Strips[q]; if (f.Is == FishShape.What.Tail) continue; var up = (float[])most[q].Clone(); float slope = f.Step * metres / 0.09f; for (int c = 1; c < up.Length; c++) up[c] = MathF.Min(up[c], up[c - 1] + slope); for (int c = up.Length - 2; c >= 0; c--) up[c] = MathF.Min(up[c], up[c + 1] + slope);
                    for (int c = 0; c < up.Length; c++) { float u = up[c] * up[c] * (3 - 2 * up[c]); if (up[c] >= 1 || u > most[q][c]) u = MathF.Min(1, most[q][c]); /* a fin that is laid down still shows as a low ridge */ up[c] = MathF.Max(u, MathF.Min(0.16f, most[q][c])); }
                    // Of a fin that a finger lies on, a scrap can be left beside the finger: too low or too short to be seen as a fin, only as a dark spot. It lies down with the rest.
                    for (int c = 0; c < up.Length;)
                    {
                        if (up[c] <= 0.01f) { c++; continue; } int from = c; float high = 0; for (; c < up.Length && up[c] > 0.01f; c++) if (f.Full[c]) high = MathF.Max(high, up[c] * MathF.Abs(s.P[f.At(1, c, f.Rows - 1)].Y - s.P[f.At(1, c, 0)].Y) * metres);
                        bool Cut(int b) => b >= 0 && b < up.Length && f.Full[b]; if ((Cut(from - 1) || Cut(c)) && (high < Scrap || (c - from) * f.Step * metres < 2 * Scrap)) for (int b = from; b < c; b++) up[b] = 0;
                    }
                    for (int c = 0; c < up.Length; c++) { float u = up[c]; for (int side = 0; side < 2; side++) for (int r = 0; r < f.Rows; r++) { int i = f.At(side, c, r); Fold[i] = u >= 1 ? Vector3.Zero : Down(f, i, f.At(side, c, 0), u); /* what lies flat sinks into the back */ if (u <= 0) Fold[i].Y -= MathF.Sign(s.P[f.At(side, c, f.Rows - 1)].Y - s.P[f.At(side, c, 0)].Y) * 0.0016f / metres; } }
                }
                for (int i = 0; i < flat.Length; i++) if (s.Is[i] == FishShape.What.Pair) { var o = s.Fold[i]; if (flat[i]) o.X -= MathF.Sign(s.P[i].X) * (0.0062f + 0.0006f / metres); Fold[i] = o; }
            }

            /// <summary>Lays down what still goes through a hand. False if none of it can be laid down.</summary>
            public bool Yield(List<Crossing> all)
            {
                bool any = false; foreach (var x in all) for (int k = 0; k < 3; k++)
                {
                    int i = s.T[x.Fish + k]; if (s.Is[i] == FishShape.What.Pair) { if (!flat[i]) flat[i] = any = true; continue; }
                    for (int q = 0; q < most.Length; q++) { var f = s.Strips[q]; int c = i - f.First; if (f.Is == FishShape.What.Tail || c < 0 || c >= 2 * f.Columns * f.Rows) continue; c = c / f.Rows % f.Columns; if (most[q][c] > 0) { most[q][c] = most[q][c] > 0.5f ? most[q][c] * 0.7f : 0; any = true; } }
                }
                if (any) Lay(); return any;
            }
        }

        /// <summary>
        /// Lays the hands around a fish: the left one under its belly behind the gills and the right one around the narrow part ahead of the tail fin, or, if it is small, the left one
        /// alone. No finger goes through a fin: the hand keeps ahead of the tail, and the other fins fold where it lies.
        /// </summary>
        public static Cradle Lay(Model m, Body fish)
        {
            var c = new Cradle { Fish = fish }; var tri = Triangles(m); var (at, ahead, back) = Shown(fish.Metres); var un = Quaternion.Conjugate(Facing(ahead, back)); var skins = new Vector3[2][]; var s = fish.Shape;
            Vector3[] Fish(Vector3[] fold, float breath) { var p = new Vector3[s.P.Count]; for (int i = 0; i < p.Length; i++) p[i] = s.Swum(s.P[i] + fold[i], s.More[i], fish.Plump, new Vector4(0, 0, 0, 1), 0, breath) * fish.Metres; return p; }
            var still = s?.Fold.ToArray(); var lying = s == null ? null : Fish(still, 0.5f); var shut = s == null ? null : Fish(still, 0); int Cut(List<Crossing> l, FishShape.What what) { int n = 0; foreach (var x in l) if (s.Is[s.T[x.Fish]] == what) n++; return n; }
            // One hand, and how its skin gives way. Each is found by itself, both at the same time.
            void Take(int side)
            {
                var one = new Cradle { Fish = fish }; var a = new Arms(m); Closing h; void Press() { (one.Grips[side], one.Own[side]) = h.Press(); }
                // Its skin just as the game shows it, in the fish's own space.
                Vector3[] Skin() { a.Anew(); a.Carry(one, at, ahead, back); var p = a.Skin(side); for (int i = 0; i < p.Length; i++) p[i] = Vector3.Transform(p[i] - at, un); return p; }
                if (side == 0) { h = fish.Metres < Tiny ? Flat(m, fish) : fish.Metres < Small ? One(m, fish) : Belly(m, fish); Press(); }
                else
                {
                    // The hand at the tail goes forward until its thumb does not lie on the tail fin, and until all of it is clear of that fin.
                    float forward = 0; h = Root(m, fish, 0); if (s != null) { float most = MathF.Max(0.012f, MathF.Min(0.075f, Palm(fish) - 0.088f - fish.Root - 0.028f)); for (int k = 0; k < 3; k++) { float short_ = fish.Root + 0.004f - h.Hindmost(); if (short_ < 0.003f || forward >= most) break; forward = MathF.Min(most, forward + short_); h = Root(m, fish, forward); } }
                    Press(); if (s != null) for (forward += 0.006f; forward < 0.09f && Cut(Through(Skin(), tri, s, lying), FishShape.What.Tail) > 0; forward += 0.006f) { h = Root(m, fish, forward); Press(); }
                }
                // The skin gives way until no side of it cuts the body, with its mouth and gills open or shut.
                if (s != null) for (int turns = 0; turns < 16; turns++) { var cut = new HashSet<int>(); var skin = Skin(); foreach (var pose in new[] { lying, shut }) foreach (var x in Through(skin, tri, s, pose)) { var what = s.Is[s.T[x.Fish]]; if (what == FishShape.What.Body || what == FishShape.What.Eye) for (int k = 0; k < 3; k++) cut.Add(tri[x.Hand + k]); } if (cut.Count == 0) break; h.Yield(cut); Press(); }
                c.Grips[side] = one.Grips[side]; c.Own[side] = one.Own[side]; if (s != null) skins[side] = Skin();
            }
            if (fish.Metres < Small) Take(0); else System.Threading.Tasks.Parallel.Invoke(() => Take(0), () => Take(1)); if (s == null) return c;
            var both = new List<Vector3[]>(); for (int side = 0; side < 2; side++) if (skins[side] != null) both.Add(skins[side]);
            var folds = new Folding(s, fish.Metres, fish.Plump, both); for (int turns = 0; turns < 30; turns++) { var shape = Fish(folds.Fold, 0.5f); var cut = new List<Crossing>(); foreach (var h in both) cut.AddRange(Through(h, tri, s, shape)); if (cut.Count == 0 || !folds.Yield(cut)) break; }
            c.Fold = folds.Fold;
            // Behind the hands the fish may stir.
            float last = 1; foreach (var h in both) foreach (var p in h) if (MathF.Abs(p.X) < 0.03f && fish.Far(p) < 0.012f) last = MathF.Min(last, p.Z / fish.Metres); c.Still = MathF.Max(-0.5f, last - 0.012f); return c;
        }

        /// <summary>A very small fish lies on its side across the open palm, where the fingers begin. Nothing closes around it: a finger would cover all of it.</summary>
        static Closing Flat(Model m, Body fish) { var left = Vector3.UnitX; var h = new Closing(m, fish) { Side = left }; h.Open(Vector3.UnitZ, left * 0.99f + Vector3.UnitY * 0.12f, new Vector3(0, fish.At(0.55f).axis, 0), 0.068f); return h; }
        /// <summary>A small fish lies across one hand. The thumb stands before the snout of the smallest, and lies behind the eye of the others.</summary>
        static Closing One(Model m, Body fish)
        {
            var left = Vector3.UnitX; float thin = Math.Clamp((0.23f - fish.Metres) / 0.08f, 0, 1), at = fish.At(0.46f).ahead, eye = fish.Shape == null ? 9 : fish.Shape.Eye * fish.Metres; bool tiny = fish.Metres < 0.17f; if (!tiny) at = MathF.Min(at, eye - 0.080f); var g = fish.At(fish.Whole(at - fish.Root));
            var h = new Closing(m, fish) { Side = left, Least = tiny ? fish.Metres * 0.5f + 0.010f : -9, Most = tiny ? 9 : eye - 0.026f }; h.Close(Vector3.UnitZ, Vector3.UnitY * 0.80f + left * 0.60f, new Vector3(0, g.axis, g.ahead), 0.070f + 0.016f * thin, 34, 46, 0.9f, new Vector3(0, tiny ? 0.35f : 0.8f, tiny ? 1 : 0.5f)); return h;
        }
        /// <summary>Where along the fish the palm under its belly lies: behind the gills, and far enough back for the thumb to stay out of the eye.</summary>
        static float Palm(Body fish) { float z = fish.At(0.62f).ahead; return fish.Shape == null ? z : MathF.Min(z, fish.Shape.Eye * fish.Metres - 0.088f); }
        static Closing Belly(Model m, Body fish)
        {
            var left = Vector3.UnitX; var g = fish.At(fish.Whole(Palm(fish) - fish.Root)); var h = new Closing(m, fish) { Side = left, Most = fish.Shape == null ? 9 : fish.Shape.Eye * fish.Metres - 0.026f }; h.Close(Vector3.UnitZ, Vector3.UnitY * 0.96f + left * 0.28f, new Vector3(left.X * g.wide * 0.15f, g.axis - g.deep, g.ahead), 0.060f, 75, 80, 1, new Vector3(0, 0.7f, 0.7f)); return h;
        }
        /// <param name="forward">So many metres further to the head than usual.</param>
        static Closing Root(Model m, Body fish, float forward)
        {
            var right = -Vector3.UnitX; var g = fish.At(fish.Whole(0.028f + forward + 0.055f * MathF.Max(0, fish.Metres - 0.45f))); var h = new Closing(m, fish) { Least = fish.Root + 0.012f, Side = right }; h.Close(-Vector3.UnitZ, Vector3.UnitY * 0.94f + right * 0.34f, new Vector3(0, g.axis, g.ahead), 0.078f, 92, 108, 1, new Vector3(-right.X * 0.05f, 0.9f, -0.1f)); return h;
        }
    }
}
