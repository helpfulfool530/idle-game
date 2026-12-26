using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    public sealed partial class Arms
    {
        /// <summary>
        /// The body of one fish without its fins, as rings along it: how far ahead of its middle each one is, how high its axis lies, half its depth and half its width, in metres.
        /// In its own space x goes across, y to the back and z to the head.
        /// </summary>
        public sealed class Body
        {
            /// <summary>Its length, how fat it is (1: as usual), and its shape with all fins as it is drawn, if that is known.</summary>
            public readonly float Metres, Plump = 1; public readonly FishShape Shape; readonly (float ahead, float axis, float deep, float wide)[] cut; readonly float first, whole, cover0 = 9, cover1 = 9; /* where the gill cover lifts */
            public Body(float metres, Func<float, (float ahead, float axis, float deep, float wide)> at) { Metres = metres; cut = new (float, float, float, float)[49]; for (int i = 0; i < cut.Length; i++) { var c = at(i / 48f); cut[i] = (c.ahead * metres, c.axis * metres, c.deep * metres, c.wide * metres); } first = cut[0].ahead; whole = cut[48].ahead - first; }

            public Body(float metres, float plump, FishShape shape) : this(metres, t => { var f = shape.Trace; return Ring(t, f.top, f.bottom, f.x0, f.x1, f.body0, f.body1, f.wide, z => FishShape.Fat(z, plump)); }) { Plump = plump; Shape = shape; (cover0, cover1) = (shape.Cover.from * metres, shape.Cover.to * metres); }

            /// <summary>The ring at a place between the root of the tail (0) and the snout (1).</summary>
            public (float ahead, float axis, float deep, float wide) At(float t) { float q = Math.Clamp(t, 0, 1) * 48; int i = Math.Min((int)q, 47); q -= i; var a = cut[i]; var b = cut[i + 1]; return (a.ahead + (b.ahead - a.ahead) * q, a.axis + (b.axis - a.axis) * q, a.deep + (b.deep - a.deep) * q, a.wide + (b.wide - a.wide) * q); }

            /// <summary>Where the body ends and the fin of the tail begins, in metres ahead of the middle.</summary>
            public float Root => first;
            /// <summary>The place that lies so many metres ahead of the tail's root.</summary>
            public float Whole(float metres) => metres / whole;

            /// <summary>How far a place is from its skin: negative inside.</summary>
            public float Far(Vector3 p)
            {
                var c = At((p.Z - first) / whole); if (p.Z > cover0 - 0.02f * Metres && p.Z < cover1) c.wide += 0.0060f * Metres * MathF.Min(1, MathF.Min((p.Z - cover0) / (0.02f * Metres) + 1, (cover1 - p.Z) / (cover1 - cover0) * 1.3f)); float tail = MathF.Max(0, first - p.Z), beyond = MathF.Max(p.Z - first - whole, 0);
                // Behind its root the body runs out flat.
                float run = 0.032f * Metres, past = MathF.Max(0, tail - run); if (tail > 0) { float k = 1 - MathF.Min(1, tail / run); c.wide *= MathF.Pow(k, 0.8f); c.deep *= 0.7f + 0.3f * k; } beyond += past; float deep = MathF.Max(0.0015f, c.deep), wide = MathF.Max(0.0012f, c.wide), x = MathF.Abs(p.X), y = MathF.Abs(p.Y - c.axis);
                // The nearest place on an ellipse, by three steps along its curve.
                float a = 0.7071f, b = 0.7071f; for (int k = 0; k < 3; k++) { float ex = (wide * wide - deep * deep) * a * a * a / wide, ey = (deep * deep - wide * wide) * b * b * b / deep, rx = wide * a - ex, ry = deep * b - ey, qx = x - ex, qy = y - ey, r = MathF.Sqrt(rx * rx + ry * ry), q = MathF.Sqrt(qx * qx + qy * qy) + 1e-9f; a = Math.Clamp((qx * r / q + ex) / wide, 0, 1); b = Math.Clamp((qy * r / q + ey) / deep, 0, 1); float n = MathF.Sqrt(a * a + b * b) + 1e-9f; a /= n; b /= n; }
                float dx = x - wide * a, dy = y - deep * b, off = MathF.Sqrt(dx * dx + dy * dy); if (x * x / (wide * wide) + y * y / (deep * deep) < 1) off = -off; if (beyond > 0) off = MathF.Sqrt(beyond * beyond + MathF.Max(0, off) * MathF.Max(0, off)); return Shape == null || p.Z > first + 0.03f ? off : MathF.Min(off, Fin(p));
            }
            /// <summary>How far a place is from the fin of the tail, which has its true outline. It counts as a little thicker than it is, so that no side of the skin can lie across it.</summary>
            float Fin(Vector3 p)
            {
                float fat = FishShape.Fat(p.Z / Metres, Plump), y = Shape.Tail.At(p.Z / Metres, p.Y / Metres / (p.Y < 0 ? 1 + (fat - 1) * 1.35f : fat)) * Metres - 0.0012f, x = MathF.Abs(p.X) - 0.0012f - 0.0040f * Metres; return x < 0 && y < 0 ? MathF.Max(x, y) : MathF.Sqrt(MathF.Max(x, 0) * MathF.Max(x, 0) + MathF.Max(y, 0) * MathF.Max(y, 0));
            }
            public Vector3 Out(Vector3 p) { const float e = 0.0004f; var n = new Vector3(Far(p + new Vector3(e, 0, 0)) - Far(p - new Vector3(e, 0, 0)), Far(p + new Vector3(0, e, 0)) - Far(p - new Vector3(0, e, 0)), Far(p + new Vector3(0, 0, e)) - Far(p - new Vector3(0, 0, e))); float l = n.Length(); return l > 1e-9f ? n / l : Vector3.UnitY; }
        }

        /// <summary>The rings of a fish out of the traced picture of its side (see FishPicture): the outline above and below, the ends of the whole fish and of its body, all in pixels, and the greatest width as a share of the depth.</summary>
        public static (float ahead, float axis, float deep, float wide) Ring(float t, float[] top, float[] bottom, float x0, float x1, float body0, float body1, float wide, Func<float, float> fatness)
        {
            int n = top.Length; float whole = x1 - x0, mid = 0, most = 0; for (int i = 0; i < n; i++) { most = MathF.Max(most, bottom[i] - top[i]); mid += (top[i] + bottom[i]) / 2 / n; } float Read(float[] a) { float q = Math.Clamp(t, 0, 1) * (n - 1); int i = Math.Min((int)q, n - 2); return a[i] + (a[i + 1] - a[i]) * (q - i); }
            float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); } float up = Read(top), low = Read(bottom), c = (up + low) / 2, tall = (low - up) / 2 * 1.015f, ahead = (body0 + (body1 - body0) * t - x0) / whole - 0.5f, fat = fatness(ahead);
            float half = wide * most / whole / 2 * MathF.Pow(MathF.Max(0, low - up) / most, 0.72f) * (0.45f + 0.55f * Smooth(0, 0.55f, t)) * (0.2f + 0.8f * Smooth(0, 0.09f, t)), y0 = (mid - c + tall) / whole, y1 = (mid - c - tall) / whole; float Fat(float y) => y * (y < 0 ? 1 + (fat - 1) * 1.35f : fat); y0 = Fat(y0); y1 = Fat(y1); return (ahead, (y0 + y1) / 2, (y0 - y1) / 2, half * fat);
        }

        /// <summary>A fish shorter than this, in metres, lies in one hand.</summary>
        public const float Small = 0.33f;
        /// <summary>And one that is shorter than this lies on its side on the open palm.</summary>
        public const float Tiny = 0.12f;

        /// <summary>How the hands hold one fish: found once, while it is still being fought, because it takes a second.</summary>
        public sealed class Cradle { public Body Fish; public Grip[] Grips = new Grip[2]; public Vector3[][] Own = new Vector3[2][]; /* How its fins lie, for each point of its shape; and how far toward the tail (-0.5) it is held still. */ public Vector3[] Fold; public float Still = 1; /* which fingers lie on it */ public string[][] Holds = { new[] { "1", "2", "3", "4", "5" }, new[] { "1", "2", "3", "4", "5" } }; }
        /// <summary>Holds a fish whose middle is here, whose head points ahead and whose back points back.</summary>
        public void Carry(Cradle c, Vector3 middle, Vector3 ahead, Vector3 back)
        {
            back = Vector3.Normalize(back - ahead * Vector3.Dot(back, ahead)); var turn = Look(ahead, back);
            for (int s = 0; s < 2; s++)
            {
                var g = c.Grips[s]; if (g == null) { Rest(s); continue; } var a = Both[s]; if (a.Own != c.Own[s]) a.known = false;
                var aim = Around(s, new Thing { Own = g, At = middle, Turn = turn }); Bring(s, aim, new Vector3(s == 0 ? -0.5f : 0.6f, -1, -0.1f), true, 0.13f); for (int i = fingers; i < elbow; i++) a.Angles[i] = g.Angles[i]; Flesh(a, 1); a.Own = c.Own[s];
                // The arm comes to within half a millimetre of it. The hand itself lies on the fish to a hair, or it would sink into it.
                a.Turn[hand] = aim.Turn; a.At[hand] = aim.Wrist; Follow(a);
            }
        }

        /// <summary>Closes one right hand around a fish, finger by finger, until each lies on it, and then presses the flesh out of the way.</summary>
        sealed class Closing
        {
            readonly Model m; readonly Body fish; readonly float[] q; readonly Quaternion[] turn; readonly Vector3[] at; readonly int hand; readonly Vector3 W; Quaternion R; Vector3 w; readonly int[] main; readonly float[] near = new float[6];
            readonly int[] knuckles;
            static readonly string[] inner = { "hand", "mc4", "mc5", "mcp2h", "mcp3h", "mcp4h", "mcp5h" };

            public Closing(Model model, Body f)
            {
                m = model; fish = f; keep = new float[m.Skin.Length]; knuckles = new[] { m.B("pp2"), m.B("pp3"), m.B("pp4"), m.B("pp5") }; q = new float[m.Turnings.Length]; turn = new Quaternion[m.Bones.Length]; at = new Vector3[m.Bones.Length]; hand = m.B("hand"); W = m.Bones[hand].Head; main = new int[m.Skin.Length]; for (int i = 0; i < main.Length; i++) { int b = 0; for (int k = 1; k < 4; k++) if (m.Share[i * 4 + k] > m.Share[i * 4 + b]) b = k; main[i] = m.Of[i * 4 + b]; }
            }

            int[] Part(int step, params string[] bones) { var set = new HashSet<int>(); foreach (var b in bones) set.Add(m.B(b)); var l = new List<int>(); int n = 0; for (int i = 0; i < main.Length; i++) if (set.Contains(main[i]) && n++ % step == 0) l.Add(i); return l.ToArray(); }

            void Stand() { for (int i = 0; i < hand; i++) { turn[i] = R; at[i] = w + Vector3.Transform(m.Bones[i].Head - W, R); } Follow(m, q, turn, at, hand, R, w); }
            float Deep(int[] part, int from = -1, int to = -1) { Stand(); float d = 1; foreach (int i in part) d = MathF.Min(d, fish.Far(Place(m, 1, turn, at, m.Skin[i], i))); if (from >= 0) d = MathF.Min(d, Clear(from) - 0.0012f); if (to >= 0) d = MathF.Min(d, MathF.Min(Clear(to), Palm(to)) - 0.0012f); return d; }
            /// <summary>How far the end of a finger is from the palm of its own hand.</summary>
            float Palm(int tip) { var b = m.Bones[tip]; float d = 1; for (int k = 1; k <= 2; k++) { var p = at[tip] + Vector3.Transform((b.Tail - b.Head) * (0.5f * k), turn[tip]); foreach (int f in knuckles) { var a = at[hand]; var e = at[f] - a; float t = Math.Clamp(Vector3.Dot(p - a, e) / e.LengthSquared(), 0.2f, 1); d = MathF.Min(d, Vector3.Distance(p, a + e * t) - 0.025f); } } return d; }
            float Gap(int f) { Stand(); float d = 1; foreach (var k in new[] { "pp", "mp", "dp" }) foreach (int i in m.Pads[k + f]) d = MathF.Min(d, fish.Far(Place(m, 1, turn, at, m.Skin[i], i))); return d; }
            /// <summary>How far a finger's bone, with the least flesh that has to stay on it, is from the fish. The fish's edges can be thinner than the skin's places are apart, so the skin alone would not feel them.</summary>
            float Clear(int bone)
            {
                var b = m.Bones[bone]; float wide = b.Name[0] == 'p' ? 0.0078f : b.Name[0] == 'm' ? 0.0070f : 0.0064f, d = 1; for (int k = 0; k <= 9; k++) { float t = 0.08f + 0.105f * k; d = MathF.Min(d, fish.Far(at[bone] + Vector3.Transform((b.Tail - b.Head) * t, turn[bone])) - (k == 9 && b.Name[0] == 'd' ? 0.0045f : wide)); } return d;
            }
            /// <summary>The mean of the nearest eighth of a pad.</summary>
            float Rests(int[] pad) { Span<float> d = stackalloc float[pad.Length]; for (int i = 0; i < pad.Length; i++) d[i] = fish.Far(Place(m, 1, turn, at, m.Skin[pad[i]], pad[i])); int n = Math.Max(3, pad.Length / 8); float s = 0; for (int k = 0; k < n; k++) { int b = k; for (int i = k + 1; i < d.Length; i++) if (d[i] < d[b]) b = i; (d[k], d[b]) = (d[b], d[k]); s += d[k]; } return s / n; }

            public void Close(Vector3 thumb, Vector3 into, Vector3 point, float up, float mostKnuckle, float mostMiddle, float press, Vector3 lies)
            {
                int T(string n) => m.T(n); void Couple(int f) { int p = T("pf" + f), d = p + 1; q[d] = MathF.Min(78, 0.62f * (q[p] + m.Turnings[p].Rest) - m.Turnings[d].Rest); } float Lim(string n, float v) { var t = m.Turnings[T(n)]; return Math.Clamp(v, t.Least + 1 - t.Rest, t.Most - 1 - t.Rest); }
                thumb = Vector3.Normalize(thumb); into = Vector3.Normalize(into - thumb * Vector3.Dot(into, thumb));
                // The hand lies along the fish's own slope: from the first finger's side to the last one's.
                float Up(float along) { float d = -0.2f; var p = point + thumb * along; for (int k = 0; k < 60; k++) { float f = fish.Far(p + into * d); if (f < 0.0002f || d > 0.05f) break; d += MathF.Max(f * 0.9f, 0.0002f); } return d; }
                float slope = Math.Clamp((Up(0.030f) - Up(-0.030f)) / 0.060f, -0.6f, 0.6f); thumb = Vector3.Normalize(thumb + into * slope); into = Vector3.Normalize(into - thumb * Vector3.Dot(into, thumb)); float hands = Vector3.Dot(Vector3.Cross(m.Side, m.Up), m.Back) > 0 ? 1 : -1; var ahead = Vector3.Cross(-into, thumb) * hands;
                // From the hand's own three ways to those that it has on the fish.
                Matrix4x4 Of(Vector3 a, Vector3 b, Vector3 c) => new Matrix4x4(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, c.X, c.Y, c.Z, 0, 0, 0, 0, 1); var from = Of(m.Side, m.Up, m.Back); var to = Of(thumb, ahead, -into); R = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(Matrix4x4.Transpose(from) * to));
                var palm = Part(5, inner); for (int f = 2; f <= 5; f++) { q[T("mf" + f)] = -14; q[T("pf" + f)] = 0; Couple(f); } q[T("c4")] = 2; q[T("c5")] = 5; q[T("tcs")] = Lim("tcs", 34); q[T("tcf")] = Lim("tcf", -6);
                // The palm comes up to the fish until it is pressed in a little.
                var anchor = W + m.Up * up - m.Back * 0.012f; float lo = -0.02f, hi = 0.16f; for (int k = 0; k < 16; k++) { float h = (lo + hi) / 2; w = point - into * h - Vector3.Transform(anchor - W, R); if (Deep(palm) < -0.0007f * press) lo = h; else hi = h; } w = point - into * hi - Vector3.Transform(anchor - W, R);
                foreach (int f in new[] { 3, 4, 2, 5 })
                {
                    var all = Part(3, "pp" + f, "mp" + f, "dp" + f, "pip" + f + "h", "dip" + f + "h"); var rest = Part(3, "mp" + f, "dp" + f, "dip" + f + "h", "pip" + f + "h"); int a = T("mf" + f), b = T("pf" + f); float limitA = mostKnuckle - m.Turnings[a].Rest, limitB = mostMiddle - m.Turnings[b].Rest;
                    // Bends one joint until the skin is pressed in by a set depth.
                    void Bend(int j, int[] part, float most, float deep, int low, int high) { float step = 4; while (step > 0.2f) { if (q[j] + step > most) { step /= 2; continue; } q[j] += step; Couple(f); if (Deep(part, low, high) < -deep) { q[j] -= step; Couple(f); step /= 2; } } }
                    int near1 = m.B("pp" + f), near2 = m.B("mp" + f), near3 = m.B("dp" + f); Bend(a, all, limitA, 0.0012f, near1, near3); Bend(b, rest, limitB, 0.0012f, near2, near3);
                    // Where the whole finger could still come nearer, both joints share it.
                    for (int k = 0; k < 8; k++) { float was = q[b]; q[a] -= 1.5f; Couple(f); Bend(b, rest, limitB, 0.0012f, near2, near3); Stand(); float now = Rests(m.Pads["dp" + f]) + 0.6f * Rests(m.Pads["mp" + f]) + 0.6f * Rests(m.Pads["pp" + f]); if (k == 0) near[f] = 1; if (now < near[f] - 0.00005f) near[f] = now; else { q[a] += 1.5f; q[b] = was; Couple(f); break; } }
                    // A finger that still hangs in the air closes further, until it lies on the fish too.
                    if (Gap(f) > 0.0006f) { Bend(a, all, MathF.Max(limitA, 78 - m.Turnings[a].Rest), 0.0012f, near2, near3); Bend(b, rest, MathF.Max(limitB, 88 - m.Turnings[b].Rest), 0.0012f, near2, near3); }
                }
                Thumb(lies);

                void Thumb(Vector3 way)
                {
                    var names = new[] { "tcf", "tcs", "tcr", "tmf", "tif" }; var ease = new[] { 2f, 22, 0, 12, 14 }; var wide = new[] { 16f, 16, 8, 18, 22 }; var part = Part(6, "mc1", "pp1", "dp1", "mcp1h", "ip1h"); var pad = m.Pads["dp1"]; var low = m.Pads["pp1"]; way = Vector3.Normalize(way); int tip = m.B("dp1"), mid = m.B("pp1"); var others = new[] { m.B("pp2"), m.B("mp2"), m.B("dp2"), m.B("mp3"), m.B("dp3"), m.B("mp4"), m.B("dp4") };
                    float Cost(float[] x)
                    {
                        float c = 0; for (int k = 0; k < 5; k++) { var t = m.Turnings[T(names[k])]; q[T(names[k])] = x[k]; float over = MathF.Max(0, MathF.Max(t.Least + 2 - x[k] - t.Rest, x[k] + t.Rest - t.Most + 2)); c += over * over * 0.3f + (x[k] - ease[k]) * (x[k] - ease[k]) / (wide[k] * wide[k]) * 0.5f; }
                        Stand(); float deep = 0; foreach (int i in part) { var p = Place(m, 1, turn, at, m.Skin[i], i); float d = fish.Far(p) * 1000 + 0.9f; if (d < 0) deep += d * d; if (Side == default || p.Z < fish.Root - 0.03f || p.Z > fish.Metres * 0.5f) continue; d = Vector3.Dot(p, Side) * 1000 - 1.5f; if (d < 0) { var g = fish.At(fish.Whole(p.Z - fish.Root)); if (p.Y > g.axis - g.deep && p.Y < g.axis + g.deep + 0.004f) deep += d * d; } } c += deep * 0.10f; foreach (int b in new[] { mid, tip }) { float d = Clear(b) * 1000; if (d < 0) c += d * d * 0.8f; } float on = Rests(pad) * 1000 + 0.6f; c += on * on * (on > 0 ? 0.35f : 0.6f); on = MathF.Max(0, Rests(low) * 1000); c += MathF.Min(on, 12) * 0.08f;
                        // The thumb keeps clear of the first finger.
                        Vector3 End(int b, Vector3 p) => at[b] + Vector3.Transform(p - m.Bones[b].Head, turn[b]); var a0 = at[mid]; var a1 = at[tip]; var a2 = End(tip, m.Bones[tip].Tail); foreach (int b in others) { var b0 = at[b]; var b1 = End(b, m.Bones[b].Tail); for (int i = 0; i <= 4; i++) { var p = i < 2 ? Vector3.Lerp(a0, a1, i / 2f) : Vector3.Lerp(a1, a2, (i - 2) / 2f); var e = b1 - b0; float t = Math.Clamp(Vector3.Dot(p - b0, e) / e.LengthSquared(), 0, 1), gap = Vector3.Distance(p, b0 + e * t) * 1000 - 20; if (gap < 0) c += gap * gap * 0.4f; } }
                        // Nor does it lie on the fin of the tail, or in the eye.
                        for (int i = 1; i <= 4; i++) { float z = (i < 2 ? Vector3.Lerp(a0, a1, i / 2f) : Vector3.Lerp(a1, a2, (i - 2) / 2f)).Z, off = MathF.Max(Least - z, z - Most) * 1000; if (off > 0) c += off * off * 0.06f; }
                        // It stays on the side of the fish that is turned to the eyes.
                        if (Side != default) for (int i = 1; i <= 4; i++) { var p = i < 2 ? Vector3.Lerp(a0, a1, i / 2f) : Vector3.Lerp(a1, a2, (i - 2) / 2f); var g = fish.At(fish.Whole(p.Z - fish.Root)); if (p.Y < g.axis - g.deep || p.Z < fish.Root - 0.03f || p.Z > fish.Metres * 0.5f) continue; float off = 9 + g.wide * 700 - Vector3.Dot(p, Side) * 1000; if (off > 0) c += off * off * 0.05f; }
                        c += (1 - Vector3.Dot(Vector3.Normalize(a2 - a1), way)) * 5; return c;
                    }
                    float[] best = null; float least = 1e9f; foreach (var start in new[] { new[] { 0f, 20, 0, 10, 10 }, new[] { 20f, 5, 6, 20, 20 }, new[] { -14f, 34, 0, 6, 4 } })
                    {
                        var x = (float[])start.Clone(); for (int k = 0; k < 5; k++) x[k] = Lim(names[k], x[k]); float now = Cost(x); for (float step = 10; step > 0.6f; step *= 0.55f) for (int turns = 0; turns < 4; turns++) { bool any = false; for (int k = 0; k < 5; k++) foreach (int sign in new[] { 1, -1 }) { float old = x[k]; x[k] = old + sign * step; float c = Cost(x); if (c < now) { now = c; any = true; break; } x[k] = old; } if (!any) break; } if (now < least) { least = now; best = x; }
                    }
                    Cost(best);
                }
            }

            /// <summary>Holds the open hand under a fish that is too small to be closed around: the fingers a little bent, the thumb out of the way, and the palm up against it.</summary>
            public void Open(Vector3 thumb, Vector3 into, Vector3 point, float up)
            {
                int T(string n) => m.T(n); void Set(string n, float v) { var t = m.Turnings[T(n)]; q[T(n)] = Math.Clamp(v, t.Least + 1, t.Most - 1) - t.Rest; }
                thumb = Vector3.Normalize(thumb); into = Vector3.Normalize(into - thumb * Vector3.Dot(into, thumb)); float hands = Vector3.Dot(Vector3.Cross(m.Side, m.Up), m.Back) > 0 ? 1 : -1; var ahead = Vector3.Cross(-into, thumb) * hands;
                Matrix4x4 Of(Vector3 a, Vector3 b, Vector3 c) => new Matrix4x4(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, c.X, c.Y, c.Z, 0, 0, 0, 0, 1); R = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(Matrix4x4.Transpose(Of(m.Side, m.Up, m.Back)) * Of(thumb, ahead, -into)));
                for (int f = 2; f <= 5; f++) { Set("mf" + f, 14 + 5 * (f - 2)); Set("pf" + f, 24 + 4 * (f - 2)); int p = T("pf" + f), d = p + 1; q[d] = 0.62f * (q[p] + m.Turnings[p].Rest) - m.Turnings[d].Rest; } Set("c4", 2); Set("c5", 5); Set("tcf", 2); Set("tcs", 30); Set("tcr", 0); Set("tmf", 10); Set("tif", 12);
                // The hand comes up from below, step by step: in one jump it could pass a fish as thin as this without touching it.
                var under = Part(1, "hand", "mc4", "mc5", "mcp2h", "mcp3h", "mcp4h", "mcp5h", "pp2", "pp3", "pp4", "pp5"); var anchor = W + m.Up * up - m.Back * 0.012f; void At(float h) => w = point - into * h - Vector3.Transform(anchor - W, R);
                float at_ = 0.05f, step = 0.0008f; for (; step > 0.00004f; step /= 4) { while (at_ > -0.02f) { At(at_ - step); if (Deep(under) < -0.0006f) break; at_ -= step; } } At(at_);
            }

            /// <summary>The thumb stays between these two places along the fish.</summary>
            public float Least = -9, Most = 9; public Vector3 Side;
            /// <summary>The place of the thumb that lies nearest to the tail, along the fish.</summary>
            public float Hindmost() { Stand(); float z = 9; foreach (int i in Part(3, "pp1", "dp1")) z = MathF.Min(z, Place(m, 1, turn, at, m.Skin[i], i).Z); return z; }
            /// <summary>How much further each place of the skin keeps from the fish.</summary>
            readonly float[] keep;
            public void Yield(HashSet<int> places) { foreach (int i in places) keep[i] += 0.0004f + keep[i] * 0.4f; }

            /// <summary>Presses the flesh out of the way of the fish.</summary>
            public (Grip, Vector3[]) Press()
            {
                var shapes = new float[m.Shapes.Length]; Weigh(m, q, shapes, 0); var own = new Vector3[m.Skin.Length]; for (int k = 0; k < shapes.Length; k++) { var h = m.Shapes[k]; if (shapes[k] == 0 || h.Name == "down" || h.Name == "up" || h.Name == "rad" || h.Name == "uln") continue; for (int i = 0; i < h.Where.Length; i++) own[h.Where[i]] += h.Moved[i] * shapes[k]; }
                Stand(); int n = own.Length; var place = new Vector3[n]; var move = new Vector3[n]; var next = new Vector3[n]; for (int i = 0; i < n; i++) place[i] = Place(m, 1, turn, at, m.Skin[i] + own[i], i);
                // What lies inside the fish goes out of it, and draws along the skin around it.
                const float skin = 0.00012f; var near = new List<int>(); for (int i = 0; i < n; i++) if (MathF.Abs(place[i].X) < 0.09f && fish.Far(place[i]) < 0.018f) near.Add(i);
                for (int turns = 0; turns < 14; turns++)
                {
                    foreach (int i in near) { float d = fish.Far(place[i] + move[i]); if (d < skin + keep[i]) move[i] += fish.Out(place[i] + move[i]) * (skin + keep[i] - d); } if (turns == 13) break;
                    foreach (int i in near) { int a = m.First[i], b = m.First[i + 1]; var s = Vector3.Zero; for (int k = a; k < b; k++) s += move[m.Next[k]]; next[i] = b > a ? Vector3.Lerp(move[i], s / (b - a), 0.75f) : move[i]; } (move, next) = (next, move);
                }
                for (int i = 0; i < n; i++) { if (move[i].LengthSquared() < 1e-12f) continue; var t = default(Quaternion); for (int k = 0; k < 4; k++) { var u = turn[m.Of[i * 4 + k]] * (m.Share[i * 4 + k] / 255f); t = Quaternion.Dot(t, u) < 0 ? t - u : t + u; } own[i] += Vector3.Transform(move[i], Quaternion.Conjugate(Quaternion.Normalize(t))); }
                var inverse = Quaternion.Conjugate(R); return (new Grip { Name = "fish", Angles = (float[])q.Clone(), Turn = Matrix4x4.CreateFromQuaternion(inverse), At = W - Vector3.Transform(w, inverse) }, own);
            }
        }
    }
}
