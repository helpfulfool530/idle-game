using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// A fish made from a picture of its side, with its outline traced: Resources/Fish/perch (the tracing), perch_colour,
    /// perch_mask and perch_bump. Tools/art/fish.py makes them. Pixels count from the upper left; the head points right.
    /// </summary>
    [Serializable]
    public sealed class Trace
    {
        public int w, h;
        /// <summary>The ends of the whole fish, tail to snout, and of its body, from the root of the tail to the snout.</summary>
        public float x0, x1, body0, body1;
        /// <summary>The outline of the body without its fins, at even steps from body0 to body1.</summary>
        public float[] top, bottom;
        /// <summary>The greatest width, as a share of the greatest depth.</summary>
        public float wide = 0.55f;
        /// <summary>The fin behind the gills: x, y, x, y and so on. The first two points are its root.</summary>
        public float[] pectoral;
        /// <summary>The fin under the belly in the same way, where the picture shows one of the pair.</summary>
        public float[] pelvic;
        /// <summary>Where the same fin, cut out alone, lies in the picture: so much further right and down.</summary>
        public float[] pectoralAt, pelvicAt;
        /// <summary>How far down the picture the whole fish reaches; the loose fins lie below. 0: to its end.</summary>
        public float deep;
        /// <summary>The eye: its middle and its size.</summary>
        public float[] eye;
        public bool Whole => top != null && top.Length >= 4 && bottom != null && bottom.Length == top.Length;
    }

    /// <summary>The mesh of a fish, one metre long from snout to the end of its tail: z to the head, y to the back. Plain numbers, so that the checks see the very triangles that the game draws.</summary>
    public sealed class FishShape
    {
        public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(), Fold = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<Vector4> More = new List<Vector4>(); public readonly List<int> T = new List<int>();

        /// <summary>What each point belongs to.</summary>
        public enum What : byte { Body, Back, Belly, Tail, Pair, Eye }
        public readonly List<What> Is = new List<What>();
        /// <summary>A fin that stands in the middle, as a grid: columns along the fish, each with its rows from inside the body out to the rim, first the whole left side of the fin, then the right one. A column without any fin is empty.</summary>
        public sealed class Strip { public What Is; public int First, Columns, Rows; public float Step; public bool[] Full; public int At(int side, int column, int row) => First + (side * Columns + column) * Rows + row; }
        public readonly List<Strip> Strips = new List<Strip>();
        /// <summary>How far each place of the picture is from the edge of the tail fin, as a share of the length: more than nothing outside of it. In the fish's own space, y up and z ahead.</summary>
        public Field Tail; /// <summary>From the hind edge of the gill cover to where it is fast, and the eye, along the fish.</summary>
        public (float from, float to) Cover; public float Eye; public Trace Trace; public byte[] Mask; public int W, H;

        /// <summary>Whether something is drawn at a place of the picture, between four pixels as the card reads them.</summary>
        public bool Solid(Vector2 u)
        {
            float x = Math.Clamp(u.X, 0, 1) * W - 0.5f, y = (1 - Math.Clamp(u.Y, 0, 1)) * H - 0.5f; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); x -= i; y -= j;
            float A(int a, int b) => Mask[Math.Clamp(b, 0, H - 1) * W + Math.Clamp(a, 0, W - 1)] / 255f; return (A(i, j) * (1 - x) + A(i + 1, j) * x) * (1 - y) + (A(i, j + 1) * (1 - x) + A(i + 1, j + 1) * x) * y > 0.35f;
        }

        /// <summary>Distances to the edge of a shape in a plane, on a grid: negative inside.</summary>
        public sealed class Field
        {
            readonly float x0, y0, cell; readonly int nx, ny; readonly float[] d;
            public Field(float x0, float y0, float x1, float y1, float cell, Func<float, float, bool> inside)
            {
                this.x0 = x0; this.y0 = y0; this.cell = cell; nx = (int)((x1 - x0) / cell) + 2; ny = (int)((y1 - y0) / cell) + 2; var solid = new bool[nx * ny]; for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) solid[j * nx + i] = inside(x0 + i * cell, y0 + j * cell);
                var a = Near(solid, true); var b = Near(solid, false); d = new float[nx * ny]; for (int i = 0; i < d.Length; i++) d[i] = (solid[i] ? 0.5f - MathF.Sqrt(b[i]) : MathF.Sqrt(a[i]) - 0.5f) * cell;
            }
            /// <summary>The squared distance of each cell to the nearest one of a sort: along the rows first, then along the columns.</summary>
            float[] Near(bool[] solid, bool to)
            {
                const float far = 1e8f; var g = new float[nx * ny]; int most = Math.Max(nx, ny); var f = new float[most]; var o = new float[most]; var v = new int[most]; var z = new float[most + 1]; for (int i = 0; i < g.Length; i++) g[i] = solid[i] == to ? 0 : far;
                void Line(int n) { int k = 0; v[0] = 0; z[0] = -far; z[1] = far; for (int q = 1; q < n; q++) { float s; while (true) { int p = v[k]; s = (f[q] + (float)q * q - f[p] - (float)p * p) / (2 * q - 2 * p); if (s > z[k] || k == 0 && s <= z[0]) break; k--; } if (s <= z[k]) { v[k] = q; } else { k++; v[k] = q; z[k] = s; } z[k + 1] = far; } k = 0; for (int q = 0; q < n; q++) { while (z[k + 1] < q) k++; o[q] = (q - v[k]) * (float)(q - v[k]) + f[v[k]]; } }
                for (int i = 0; i < nx; i++) { for (int j = 0; j < ny; j++) f[j] = g[j * nx + i]; Line(ny); for (int j = 0; j < ny; j++) g[j * nx + i] = o[j]; } for (int j = 0; j < ny; j++) { for (int i = 0; i < nx; i++) f[i] = g[j * nx + i]; Line(nx); for (int i = 0; i < nx; i++) g[j * nx + i] = o[i]; } return g;
            }
            /// <summary>The distance at a place. Outside of the grid it is at least the way to it.</summary>
            public float At(float x, float y)
            {
                float u = (x - x0) / cell, v = (y - y0) / cell, a = Math.Clamp(u, 0, nx - 1.001f), b = Math.Clamp(v, 0, ny - 1.001f), off = MathF.Sqrt((u - a) * (u - a) + (v - b) * (v - b)) * cell; int i = (int)a, j = (int)b; a -= i; b -= j; int k = j * nx + i; return (d[k] * (1 - a) + d[k + 1] * a) * (1 - b) + (d[k + nx] * (1 - a) + d[k + nx + 1] * a) * b + off;
            }
        }

        static float Clamp01(float x) => Math.Clamp(x, 0, 1); static float Mix(float a, float b, float t) => a + (b - a) * Clamp01(t); static float Part(float a, float b, float x) => a == b ? 0 : Clamp01((x - a) / (b - a)); static float Smooth(float a, float b, float x) { x = Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Turn(float from, float to) { float d = (to - from) % (2 * MathF.PI); if (d > MathF.PI) d -= 2 * MathF.PI; if (d < -MathF.PI) d += 2 * MathF.PI; return d; }
        What now; int Point(Vector3 p, Vector3 n, Vector2 u) { P.Add(p); N.Add(n); U.Add(u); Is.Add(now); return P.Count - 1; }
        void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        /// <summary>How much of its fatness a fish shows at a place between its tail (-0.5) and its snout (0.5): the belly and the back all of it, the head and the tail little. Fish.shader does the same.</summary>
        public static float Fat(float ahead, float plump) => 1 + (plump - 1) * (0.30f + 0.95f * Smooth(-0.38f, -0.12f, ahead) * Smooth(0.42f, 0.16f, ahead));

        /// <summary>Where Fish.shader draws a point: the way of a fish that is folded in the hands, fat or lean, breathing, and stirring its tail.</summary>
        /// <param name="beat">Phase of the tail, how wide it beats, the bend of a turn, how far the gills open.</param>
        public Vector3 Swum(int i, float plump, Vector4 beat, float held, float breath)
        {
            return Swum(held < 0.9f ? P[i] + Fold[i] : P[i], More[i], plump, beat, held, breath);
        }
        public Vector3 Swum(Vector3 p, Vector4 more, float plump, Vector4 beat, float held, float breath)
        {
            float fat = Fat(p.Z, plump); p.X *= fat; p.Y *= p.Y < 0 ? 1 + (fat - 1) * 1.35f : fat;
            float b = beat.W * breath; p.X += more.Z * (0.0015f + 0.0085f * b); p.Y -= more.W * 0.013f * b; p.Z -= MathF.Abs(more.W) * 0.003f * b; float back = Clamp01(0.35f - p.Z);
            p.X += (MathF.Sin(beat.X + p.Z * 5.5f) * beat.Y * back * back * 1.6f + beat.Z * back * back) * (held < 0.9f ? Smooth(held, held - 0.16f, p.Z) : 1); return p;
        }

        /// <summary>What a fish does that lies in the hands, at a time in seconds: it stirs its tail now and then. The way of <see cref="Swum"/>.</summary>
        public static Vector4 Lying(float time) { float stir = MathF.Pow(MathF.Max(0, MathF.Sin(time * 0.9f) * MathF.Sin(time * 0.37f + 1)), 3); return new Vector4(-time * 7, 0.012f + 0.09f * stir, 0.03f * MathF.Sin(time * 0.6f), 0.5f); }

        /// <param name="mask">What of the picture is fish, a byte for each pixel, from the upper left.</param>
        public static FishShape Of(Trace f, byte[] mask, int across, int down)
        {
            var s = new FishShape { Trace = f, Mask = mask, W = across, H = down }; int w = f.w, h = f.h; float x0 = f.x0, x1 = f.x1, body0 = f.body0, body1 = f.body1, wide = f.wide, deep = f.deep; float[] top = f.top, bottom = f.bottom, pectoral = f.pectoral, eye = f.eye;
            int n = top.Length; float whole = x1 - x0, mid = 0, most = 0; for (int i = 0; i < n; i++) { most = MathF.Max(most, bottom[i] - top[i]); mid += (top[i] + bottom[i]) / 2 / n; }
            float Z(float px) => (px - x0) / whole - 0.5f; float Y(float py) => (mid - py) / whole; Vector2 At(float px, float py) => new Vector2(px / w, 1 - py / h);
            float Read(float[] a, float t) { t = Clamp01(t) * (n - 1); int i = Math.Min((int)t, n - 2); return Mix(a[i], a[i + 1], t - i); } float Half(float t) { float d = (Read(bottom, t) - Read(top, t)) / most; return wide * most / whole / 2 * MathF.Pow(MathF.Max(0, d), 0.72f) * Mix(0.45f, 1, Smooth(0, 0.55f, t)) * Mix(0.2f, 1, Smooth(0, 0.09f, t)); }
            var fin = s.More; var fold = s.Fold; const int rings = 56, around = 48, ends = 6; float gill = pectoral != null && pectoral.Length > 3 ? (pectoral[0] + pectoral[2]) / 2 + w * 0.012f : Mix(body0, body1, 0.76f), lips = (top[n - 1] + bottom[n - 1]) / 2, root = whole * 0.032f;
            s.Cover = (Z(gill), Z(gill + w * 0.10f)); s.Eye = eye != null && eye.Length > 0 ? Z(eye[0]) : 0.40f;
            // Where a place of a ring takes its colour from, as a share of the way from the ridge to the middle: straight from the side at first, and from "bend" on along the skin.
            float Around(float y, float round)
            {
                const float bend = 0.42f, rim = 0.075f; if (y <= bend) return 1 - y; float Way(float from, float to) { float way = 0, was = MathF.Sqrt(1 - from * from) * round, at = from; for (int k = 1; k <= 12; k++) { float a = MathF.Asin(from) + (MathF.Asin(Math.Min(to, 1)) - MathF.Asin(from)) * k / 12, q = MathF.Sin(a), x = MathF.Cos(a) * round; way += MathF.Sqrt((q - at) * (q - at) + (x - was) * (x - was)); at = q; was = x; } return way; }
                float all = Way(bend, 1), t = Clamp01(Way(bend, y) / all), v0 = 1 - bend, steep = MathF.Sqrt(1 - bend * bend), m0 = -steep / MathF.Sqrt(steep * steep + bend * bend * round * round) * all, m1 = (rim - v0) * 0.6f; m0 = MathF.Max(m0, (rim - v0) * 2.2f); float t2 = t * t, t3 = t2 * t;
                return (2 * t3 - 3 * t2 + 1) * v0 + (t3 - 2 * t2 + t) * m0 + (3 * t2 - 2 * t3) * rim + (t3 - t2) * m1;
            }
            // How much of a fin the root of the tail is: scales run out onto it, and only behind them it is thin.
            float Thin(float px) => px >= body0 ? 1 : Smooth(body0, body0 - root * 1.5f, px);
            for (int i = -ends; i <= rings; i++)
            {
                // More rings toward the head, where the shape turns quickly. Behind its last ring the body runs out flat into the fin of the tail.
                float t = i < 0 ? 0 : 1 - MathF.Pow(1 - i / (float)rings, 1.35f), beyond = i < 0 ? -i / (float)ends : 0, px = Mix(body0, body1, t) - root * beyond, a0 = Read(top, t), b0 = Read(bottom, t), c = (a0 + b0) / 2, tall = (b0 - a0) / 2 * (1 - 0.3f * beyond), half = Half(t) * MathF.Pow(1 - beyond, 0.8f), flat = Smooth(0.10f, 0, t);
                for (int j = 0; j <= around; j++)
                {
                    float a = j * MathF.PI * 2 / around, x = MathF.Sin(a), y = MathF.Cos(a), py = c - y * tall * 1.015f;
                    // Seen from the side the skin is the picture. Over the back and under the belly the picture would be drawn out sideways: there what is left of it is laid around the bend, evenly, up to the ridge.
                    float side = 1 - MathF.Abs(y) * 1.015f, level = Around(MathF.Abs(y), half * whole / MathF.Max(tall, 1)), laid = 1 - flat; s.Point(new Vector3(x * half, Y(py), Z(px)), Vector3.UnitY, At(px, c - (y < 0 ? -1 : 1) * tall * (1 - Mix(side, level, laid))));
                    // The gill cover lifts at its hind edge, which is round, and the lower jaw sinks.
                    float edge = gill - w * 0.05f * MathF.Pow(MathF.Abs(y), 2.5f), lift = px >= edge ? Smooth(edge + w * 0.10f, edge, px) * Smooth(1, 0.55f, MathF.Abs(y)) : 0, jaw = Smooth(body1 - w * 0.075f, body1, px) * Smooth(lips - tall * 0.05f, lips + tall * 0.25f, py); fin.Add(new Vector4(i < 0 ? Thin(px) : 0, 0, lift * (x < 0 ? -1 : 1), jaw));
                }
            }
            // The snout is closed and round.
            const int caps = 3; { float a0 = Read(top, 1), b0 = Read(bottom, 1), c = (a0 + b0) / 2, tall = (b0 - a0) / 2, half = Half(1); for (int i = 1; i <= caps; i++) { float g = i * MathF.PI / 2 / caps, k = MathF.Cos(g), out_ = MathF.Sin(g) * MathF.Min(tall, half * whole) * 0.45f; for (int j = 0; j <= around; j++) { float a = j * MathF.PI * 2 / around, x = MathF.Sin(a) * k, y = MathF.Cos(a) * k, py = c - y * tall * 1.015f; s.Point(new Vector3(x * half, Y(py), Z(body1 + out_)), Vector3.UnitZ, At(body1 - w * 0.003f, c - y * tall * 0.8f)); fin.Add(new Vector4(0, 0, 0, Smooth(lips - tall * 0.05f, lips + tall * 0.25f, py))); } } }
            int row = around + 1, all = rings + ends + caps; for (int i = 0; i < all; i++) for (int j = 0; j < around; j++) { int a = i * row + j; s.Tri(a, a + row, a + 1); s.Tri(a + 1, a + row, a + row + 1); }
            Vector3 Unit(Vector3 v, Vector3 or) => v.LengthSquared() > 1e-12f ? Vector3.Normalize(v) : or;
            for (int i = 0; i <= all; i++) for (int j = 0; j <= around; j++) { int up = Math.Min(i + 1, all), dn = Math.Max(i - 1, 0), jn = (j + 1) % around, jp = (j + around - 1) % around; var along = s.P[up * row + j] - s.P[dn * row + j]; var over = s.P[i * row + jn] - s.P[i * row + jp]; s.N[i * row + j] = Unit(Vector3.Cross(over, along), i == all ? Vector3.UnitZ : -Vector3.UnitZ); if (i == all) s.N[i * row + j] = Vector3.UnitZ; var out_ = s.P[i * row + j] - (s.P[i * row] + s.P[i * row + around / 2]) / 2; if (i < all && Vector3.Dot(s.N[i * row + j], new Vector3(out_.X, out_.Y, 0)) < 0) s.N[i * row + j] = -s.N[i * row + j]; }
            // Where the body has run out it faces the same way as the fin that goes on from it.
            for (int i = 0; i <= ends + 5; i++) for (int j = 0; j <= around; j++) { int a = i * row + j; float k = i <= ends ? Smooth(ends, 0, i) * 0.6f + 0.4f : 0.4f * (1 - (i - ends) / 6f), to = j % (around / 2) == 0 ? 0 : MathF.Sin(j * MathF.PI * 2 / around); s.N[a] = Unit(Vector3.Lerp(s.N[a], j == around / 2 ? -Vector3.UnitY : new Vector3(j > around / 2 ? -1 : 1, 0, 0), k * (i <= ends ? 1 : MathF.Abs(to))), Vector3.UnitX); }
            // How far the skin is from the middle at a place of the picture.
            float Skin(Vector2 q) { float t = Part(body0, body1, q.X), a0 = Read(top, t), b0 = Read(bottom, t), y = Math.Clamp((q.Y - (a0 + b0) / 2) / MathF.Max(1, (b0 - a0) / 2), -1, 1); return Half(t) * MathF.Max(0.3f, MathF.Sqrt(1 - y * y)); }
            // The fins that are single stand in the middle. Each is a thin body of its own: thick at its root, inside the fish, and running out to its rim.
            float low = deep > 0 ? deep : h; float kx = across / (float)w, ky = down / (float)h; bool Drawn(float px, float py) { int i = (int)(px * kx), j = (int)(py * ky); return px >= 0 && py >= 0 && py < low && i < across && j < down && mask[j * across + i] > 80; }
            var edge_ = new Field(-0.56f, Y(low) - 0.02f, 0.54f, Y(0) + 0.02f, 0.0035f, (z, y) => Drawn((z + 0.5f) * whole + x0, mid - y * whole)); s.Tail = new Field(-0.60f, Y(low) - 0.1f, Z(body0) + 0.06f, Y(0) + 0.1f, 0.003f, (z, y) => z <= Z(body0) && Drawn((z + 0.5f) * whole + x0, mid - y * whole));
            float Thick(float px, float py, float most_) => most_ * MathF.Pow(Clamp01(-edge_.At(Z(px), Y(py)) / 0.032f), 0.75f) + 0.00025f;
            float Edge(float[] a, float px) => px > body1 ? Mix(a[n - 1], lips, (px - body1) / MathF.Max(1, x1 - body1)) : Read(a, Part(body0, body1, px));
            void Stand(What what, float from, float to, int columns, int rows, Func<float, (float a, float b)> reach, float thick, float[] of = null)
            {
                s.now = what; var z = new Strip { Is = what, First = s.P.Count, Columns = columns, Rows = rows, Step = (to - from) / (columns - 1) / whole, Full = new bool[columns] }; var ends_ = new (float a, float b)[columns]; for (int i = 0; i < columns; i++) ends_[i] = reach(Mix(from, to, i / (columns - 1f)));
                // Where only a trace of the picture reaches over the outline of the body there is no fin: it would stand on the back as a row of splinters.
                if (of != null) { var tall = new float[columns]; for (int i = 0; i < columns; i++) { float px = Mix(from, to, i / (columns - 1f)); tall[i] = float.IsNaN(ends_[i].a) ? 0 : MathF.Abs(ends_[i].b - Edge(of, px)) - 2.5f; } for (int i = 0; i < columns; i++) { bool fins = false; for (int k = Math.Max(0, i - 3); k <= Math.Min(columns - 1, i + 3); k++) fins |= tall[k] > whole * 0.0115f; if (!fins) ends_[i] = (float.NaN, 0); } }
                for (int side = 0; side < 2; side++) for (int i = 0; i < columns; i++)
                {
                    float px = Mix(from, to, i / (columns - 1f)); var (a, b) = ends_[i]; bool full = !float.IsNaN(a); if (full) z.Full[i] = true; else a = b = mid;
                    for (int j = 0; j < rows; j++) { float py = Mix(a, b, j / (rows - 1f)); float t = Thick(px, py, thick); int x = side == 0 ? -1 : 1; s.Point(new Vector3(x * t, Y(py), Z(px)), new Vector3(x, 0, 0), At(px, py)); fin.Add(new Vector4(Thin(px), 0, 0, 0)); }
                }
                for (int side = 0; side < 2; side++) for (int i = 0; i + 1 < columns; i++) if (z.Full[i] && z.Full[i + 1]) for (int j = 0; j + 1 < rows; j++) { int a = z.At(side, i, j), b = a + 1, c = z.At(side, i + 1, j), d = c + 1; if (side == 1 == Vector3.Cross(s.P[b] - s.P[a], s.P[c] - s.P[a]).X > 0) { s.Tri(a, b, c); s.Tri(c, b, d); } else { s.Tri(a, c, b); s.Tri(c, d, b); } }
                s.Strips.Add(z);
            }
            // Of the back and of the belly: from a little inside the body to as far as anything is drawn beyond its outline there or right beside.
            Func<float, (float, float)> Beyond(float[] of, int way) => px =>
            {
                float far = -1; for (float q = px - whole * 0.0095f; q <= px + whole * 0.0095f; q += MathF.Max(1, whole * 0.0019f)) { float from = Edge(of, q); if (q < body0 - whole * 0.012f) continue; for (float d = 2; from + way * d > 0 && from + way * d < low; d += 1.5f) if (Drawn(q, from + way * d)) far = MathF.Max(far, (from + way * d - Edge(of, px)) * way); }
                if (far < 3) return (float.NaN, 0); float t = Part(body0, body1, px), tall = (Read(bottom, t) - Read(top, t)) / 2, at = Edge(of, px); return (at - way * tall * 0.10f, at + way * (far + 2.5f));
            };
            Stand(What.Back, body0, MathF.Max(x1, body1 + 1), 112, 10, Beyond(top, -1), 0.0030f, top); Stand(What.Belly, body0, MathF.Max(x1, body1 + 1), 112, 10, Beyond(bottom, 1), 0.0028f, bottom);
            (float, float) Whole(float px) { float a = 1e9f, b = -1e9f; for (float q = px - whole * 0.0095f; q <= MathF.Min(body0 + 2, px + whole * 0.0095f); q += MathF.Max(1, whole * 0.0019f)) for (float py = 0; py < low; py += 1.5f) if (Drawn(q, py)) { a = MathF.Min(a, py); b = MathF.Max(b, py); } return a > b ? (float.NaN, 0) : (a - 2.5f, b + 2.5f); }
            Stand(What.Tail, x0 - 2, body0, 26, 22, Whole, 0.0034f); s.now = What.Pair;
            // The fins that are pairs grow out of the skin on both sides and point outward a little. In the hands they lie folded back along the body, as they do out of the water: closed like a fan and swung toward the tail.
            void Pair(float[] q0, float[] cell, float outward)
            {
                if (q0 == null || q0.Length < 6) return; int k = q0.Length / 2; const int fan = 16, far = 9; var a = new Vector2(q0[0], q0[1]); var b = new Vector2(q0[2], q0[3]); var hinge = Vector2.Normalize(b - a); float along = MathF.Sqrt(1 - outward * outward); var put = cell != null && cell.Length > 1 ? new Vector2(cell[0], cell[1]) : Vector2.Zero;
                Vector2 Rim(float u) { float g = u * (k - 1); int i = Math.Min((int)g, k - 2); Vector2 O(int q) => q == 0 ? a : new Vector2(q0[2 * (k - q)], q0[2 * (k - q) + 1]); return Vector2.Lerp(O(i), O(i + 1), g - i); }
                var grid = new Vector2[(fan + 1) * (far + 1)]; var middle = Vector2.Zero; for (int i = 0; i <= fan; i++) { float u = i / (float)fan; var from = Vector2.Lerp(a, b, u); var to = from + (Rim(u) - from) * 1.04f; middle += (to - from) / (fan + 1); for (int j = 0; j <= far; j++) grid[i * (far + 1) + j] = Vector2.Lerp(from, to, j / (float)far); }
                float Belly(float px) => Read(bottom, Part(body0, body1, px)); float Angle(Vector2 d) => MathF.Atan2(d.Y, -d.X);   // 0 points to the tail, positive down
                float axis = Angle(middle), slope = MathF.Atan2(Belly(a.X - w * 0.08f) - Belly(a.X), w * 0.08f), swung = MathF.Abs(axis - slope) < 0.5f ? axis : slope, close = MathF.Abs(axis - slope) < 0.5f ? 0.8f : 0.5f;
                Vector2 Folded(int i, int j) { var from = grid[i * (far + 1)]; var d = grid[i * (far + 1) + j] - from; float len = d.Length(); if (len < 0.01f) return from; float turn = swung + Turn(axis, Angle(d)) * close; return from + new Vector2(-MathF.Cos(turn), MathF.Sin(turn)) * len; }
                // Its lowest ray stays above the edge of the belly: it turns up a little, and what is still missing the whole fin moves up.
                float Under() { float worst = -1e9f; for (int i = 0; i <= fan; i++) for (int j = 0; j <= far; j++) { var q = Folded(i, j); worst = MathF.Max(worst, q.Y - Belly(q.X) + most * 0.03f); } return worst; }
                for (int tries = 0; tries < 5 && Under() > 0; tries++) swung -= 0.035f; float up = MathF.Max(0, Under());
                foreach (int side in new[] { -1, 1 }) foreach (int face in new[] { 1, -1 })   // Each has an outer and an inner side.
                {
                    int start = s.P.Count; while (fold.Count < start) fold.Add(Vector3.Zero);
                    for (int i = 0; i <= fan; i++) for (int j = 0; j <= far; j++)
                    {
                        var q = grid[i * (far + 1) + j]; var on = a + hinge * Math.Clamp(Vector2.Dot(q - a, hinge), 0, (b - a).Length()); var off = q - on; var p = on + off * along; float thin = face * (0.0013f * MathF.Pow(1 - j / (float)far, 0.7f) + 0.0002f) * (i == 0 || i == fan ? 0.2f : 1); var place = new Vector3(side * (Skin(on) * 0.94f + off.Length() / whole * outward + thin), Y(p.Y), Z(p.X)); s.Point(place, Vector3.Normalize(new Vector3(side, 0.2f, 0.3f)) * face, At(q.X + put.X, q.Y + put.Y)); fin.Add(new Vector4(1, 0, 0, 0));
                        var z = Folded(i, j); z.Y -= up; float t = Part(body0, body1, z.X), a0 = Read(top, t), b0 = Read(bottom, t), v = Math.Clamp((z.Y - (a0 + b0) / 2) / MathF.Max(1, (b0 - a0) / 2 * 1.015f), -1, 1), rise = j / (float)far; fold.Add(new Vector3(side * (Half(t) * MathF.Sqrt(1 - v * v) + (j == 0 ? -0.001f : 0.0022f + 0.0015f * rise) + thin), Y(z.Y), Z(z.X)) - place);
                    }
                    for (int i = 0; i < fan; i++) for (int j = 0; j < far; j++) { int q = start + i * (far + 1) + j, z = q + far + 1; if (side * face > 0 == Vector3.Cross(s.P[q + 1] - s.P[q], s.P[z + 1] - s.P[q]).X > 0) { s.Tri(q, q + 1, z + 1); s.Tri(q, z + 1, z); } else { s.Tri(q, z + 1, q + 1); s.Tri(q, z, z + 1); } }
                }
            }
            Pair(pectoral, f.pectoralAt, 0.45f); Pair(f.pelvic, f.pelvicAt, 0.3f);
            s.now = What.Eye;   // The eyes are balls that stand out of the skin a little.
            if (eye != null && eye.Length == 3) foreach (int side in new[] { -1, 1 })
            {
                int start = s.P.Count; const int circles = 6, points = 20; float size = eye[2] * 1.12f; float On(Vector2 q) { float u = Part(body0, body1, q.X), a0 = Read(top, u), b0 = Read(bottom, u), v = Math.Clamp((q.Y - (a0 + b0) / 2) / MathF.Max(1, (b0 - a0) / 2), -1, 1); return Half(u) * MathF.Sqrt(1 - v * v); }
                for (int i = 0; i <= circles; i++) for (int j = 0; j <= points; j++)
                {
                    float g = i / (float)circles, a = j * MathF.PI * 2 / points; var d = new Vector2(MathF.Cos(a), MathF.Sin(a)) * g; var q = new Vector2(eye[0], eye[1]) + d * size; float up = MathF.Sqrt(MathF.Max(0, 1 - g * g * 0.92f)) - 0.32f;
                    s.Point(new Vector3(side * (Mix(On(new Vector2(eye[0], eye[1])), On(q), 0.6f) + up * size / whole * 0.52f), Y(q.Y), Z(q.X)), Vector3.Normalize(new Vector3(side * MathF.Sqrt(1 - 0.72f * g * g), -d.Y * 0.85f, d.X * 0.85f)), At(q.X, q.Y)); fin.Add(new Vector4(0, 1, 0, 0));
                }
                for (int i = 0; i < circles; i++) for (int j = 0; j < points; j++) { int a = start + i * (points + 1) + j, b = a + points + 1; if (side > 0) { s.Tri(a, b, a + 1); s.Tri(a + 1, b, b + 1); } else { s.Tri(a, a + 1, b); s.Tri(a + 1, b + 1, b); } }
            }
            while (fold.Count < s.P.Count) fold.Add(Vector3.Zero); return s;
        }
    }
}
