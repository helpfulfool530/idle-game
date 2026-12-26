using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// The player's own two arms, built from the inside out (Tools/art/arms): the bones of a real right arm with their measured joints, the skin over them, and the
    /// shapes that the flesh takes when a joint bends or a hand closes around something. Everything is in the angler's own space, as in <see cref="Bones"/>: x right,
    /// y up, z ahead, the feet on y = 0, metres. Sides are 0 for the left and 1 for the right; the left arm is the right one in a mirror.
    /// </summary>
    public sealed partial class Arms
    {
        /// <summary>One bone: around which place it turns, by which angles, and where its far end is.</summary>
        public sealed class Bone { public string Name; public int Parent; public Vector3 Head, Tail; public bool Half; public int[] By; public Vector3[] Axis; public float[] Share; }
        /// <summary>One way a joint can turn, in degrees from the pose in which the arm was measured. "Rest" is what a doctor would read there, and the limits are given as the doctor's angles.</summary>
        public struct Turning { public string Name; public float Rest, Least, Most; }
        /// <summary>A hand closed around a thing that never changes: the angles, and where the thing lies in the hand.</summary>
        public sealed class Grip { public string Name; public float[] Angles; public Matrix4x4 Turn; public Vector3 At; public bool Mirrored; }
        /// <summary>A shape of the skin, as differences from the skin at rest, and the angle that brings it on, or 255.</summary>
        public sealed class Shape { public string Name; public int By; public float Full; public int[] Where; public Vector3[] Moved; }

        /// <summary>The sleeve, rolled up to just below the elbow.</summary>
        public sealed class Cloth { public Vector3[] Skin, Out; public Vector2[] Uv; public float[] Shade; public byte[] Of, Share; public int[] Quads; }

        /// <summary>The arm as it was built, the same for everybody who uses it.</summary>
        public sealed class Model
        {
            public Bone[] Bones; public Turning[] Turnings; public Grip[] Grips; public Shape[] Shapes; public Vector3 Side, Up, Back, Fore; public Vector3[] Skin; public byte[] Of, Share; public int[] Same; public Vector2[] Uv; public int[] Quads; public Dictionary<string, int[]> Pads = new Dictionary<string, int[]>(); public Cloth Sleeve;
            readonly Dictionary<string, int> bone = new Dictionary<string, int>(), turning = new Dictionary<string, int>(), grip = new Dictionary<string, int>(), shape = new Dictionary<string, int>();
            public int B(string n) => bone[n]; public int T(string n) => turning[n]; public int G(string n) => grip[n]; public int S(string n) => shape[n];
            /// <summary>The places of the skin next to each place: from First[i] to First[i + 1] in Next.</summary>
            public int[] First, Next;

            public Model(byte[] data)
            {
                var r = new BinaryReader(new MemoryStream(data)); string Word() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                if (r.ReadInt32() != 0x314D5241) throw new InvalidDataException("not an arm"); Bones = new Bone[r.ReadInt32()];
                for (int i = 0; i < Bones.Length; i++) { var b = Bones[i] = new Bone { Name = Word(), Parent = r.ReadInt32(), Head = V(), Tail = V(), Half = r.ReadByte() != 0 }; int n = r.ReadByte(); b.By = new int[n]; b.Axis = new Vector3[n]; b.Share = new float[n]; for (int k = 0; k < n; k++) { b.By[k] = r.ReadByte(); b.Axis[k] = V(); b.Share[k] = r.ReadSingle(); } bone[b.Name] = i; }
                Turnings = new Turning[r.ReadInt32()]; for (int i = 0; i < Turnings.Length; i++) { Turnings[i] = new Turning { Name = Word(), Rest = r.ReadSingle(), Least = r.ReadSingle(), Most = r.ReadSingle() }; turning[Turnings[i].Name] = i; }
                Side = V(); Up = V(); Back = V(); Fore = V(); Grips = new Grip[r.ReadInt32()];
                for (int i = 0; i < Grips.Length; i++) { var g = Grips[i] = new Grip { Name = Word(), Angles = new float[Turnings.Length] }; for (int k = 0; k < g.Angles.Length; k++) g.Angles[k] = r.ReadSingle(); var m = new float[9]; for (int k = 0; k < 9; k++) m[k] = r.ReadSingle(); g.Turn = new Matrix4x4(m[0], m[3], m[6], 0, m[1], m[4], m[7], 0, m[2], m[5], m[8], 0, 0, 0, 0, 1); g.At = V(); g.Mirrored = r.ReadByte() != 0; grip[g.Name] = i; }
                Shapes = new Shape[r.ReadInt32()]; for (int i = 0; i < Shapes.Length; i++) { var s = Shapes[i] = new Shape { Name = Word(), By = r.ReadByte(), Full = r.ReadSingle() }; int n = r.ReadInt32(); s.Where = new int[n]; s.Moved = new Vector3[n]; for (int k = 0; k < n; k++) s.Where[k] = r.ReadUInt16(); for (int k = 0; k < n; k++) s.Moved[k] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * 1e-6f; shape[s.Name] = i; }
                int skin = r.ReadInt32(), drawn = r.ReadInt32(), quads = r.ReadInt32(); r.ReadInt32(); Skin = new Vector3[skin]; for (int i = 0; i < skin; i++) Skin[i] = V(); Of = r.ReadBytes(skin * 4); Share = r.ReadBytes(skin * 4); Same = new int[drawn]; for (int i = 0; i < drawn; i++) Same[i] = r.ReadUInt16(); Uv = new Vector2[drawn]; for (int i = 0; i < drawn; i++) Uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); Quads = new int[quads * 4]; for (int i = 0; i < Quads.Length; i++) Quads[i] = r.ReadUInt16();
                int pads = r.ReadInt32(); for (int i = 0; i < pads; i++) { string n = Word(); var p = new int[r.ReadInt32()]; for (int k = 0; k < p.Length; k++) p[k] = r.ReadUInt16(); Pads[n] = p; }
                int cloth = r.ReadInt32(), folds = r.ReadInt32(); var c = Sleeve = new Cloth { Skin = new Vector3[cloth], Out = new Vector3[cloth], Uv = new Vector2[cloth], Shade = new float[cloth], Quads = new int[folds * 4] }; for (int i = 0; i < cloth; i++) c.Skin[i] = V(); for (int i = 0; i < cloth; i++) c.Out[i] = V(); for (int i = 0; i < cloth; i++) c.Uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < cloth; i++) c.Shade[i] = r.ReadByte() / 200f; c.Of = r.ReadBytes(cloth * 4); c.Share = r.ReadBytes(cloth * 4); for (int i = 0; i < c.Quads.Length; i++) c.Quads[i] = r.ReadUInt16();
                // Neighbours along the sides of the squares.
                var count = new int[skin + 1]; for (int i = 0; i < Quads.Length; i++) count[Same[Quads[i]] + 1]++; for (int i = 0; i < skin; i++) count[i + 1] += count[i]; var fill = (int[])count.Clone(); First = count; Next = new int[Quads.Length]; for (int i = 0; i < Quads.Length; i++) Next[fill[Same[Quads[i]]]++] = Same[Quads[i / 4 * 4 + (i + 1) % 4]];
            }
        }

        /// <summary>One arm as it is now.</summary>
        public sealed class Arm
        {
            public readonly int Side; public readonly float[] Angles; public readonly Quaternion[] Turn; public readonly Vector3[] At; public readonly float[] Shapes; public Vector3 Shoulder;
            /// <summary>Set while the hand holds something whose shape was worked out for it alone: the skin's differences from rest.</summary>
            public Vector3[] Own; public int Made;
            internal float swing, spin; internal bool known;
            /// <summary>How far the arm is from being at ease, for tests: 0 is at rest, above about 6 it would tire soon.</summary>
            public float Minds;
            public Arm(int side, Model m) { Side = side; Angles = new float[m.Turnings.Length]; Turn = new Quaternion[m.Bones.Length]; At = new Vector3[m.Bones.Length]; Shapes = new float[m.Shapes.Length]; }
        }

        public readonly Model Of; public readonly Arm[] Both = new Arm[2];
        // Numbers of the bones and turnings that are used by name every frame.
        readonly int humerus, ulna, radius, hand, pro, flex, dev, elbow, fingers; readonly Vector3 S0, E0, W0;
        public static Vector3 Home = new Vector3(0.198f, 1.55f, 0.016f);

        public Arms(Model m)
        {
            Of = m; humerus = m.B("humerus"); ulna = m.B("ulna"); radius = m.B("radius"); hand = m.B("hand"); pro = m.T("pro"); flex = m.T("wflex"); dev = m.T("wdev"); elbow = m.T("elbow"); fingers = m.T("c4"); S0 = m.Bones[humerus].Head; E0 = m.Bones[ulna].Head; W0 = m.Bones[hand].Head;
            for (int s = 0; s < 2; s++) { Both[s] = new Arm(s, m); Rest(s); }
        }

        static float Rad(float d) => d * MathF.PI / 180;
        static Vector3 Mirror(Vector3 v) => new Vector3(-v.X, v.Y, v.Z);
        static Quaternion Mirror(Quaternion q) => new Quaternion(q.X, -q.Y, -q.Z, q.W);

        // ---- the joints ----

        /// <summary>The turn of one bone against its parent, for a right arm.</summary>
        static Quaternion Own(Bone b, float[] q) { var t = Quaternion.Identity; for (int k = 0; k < b.By.Length; k++) if (q[b.By[k]] != 0) t *= Quaternion.CreateFromAxisAngle(b.Axis[k], Rad(q[b.By[k]] * b.Share[k])); return b.Half ? Quaternion.Normalize(t + (t.W < 0 ? -Quaternion.Identity : Quaternion.Identity)) : t; }

        /// <summary>Works out all bones from a given one on: that one stands at a place with a turn. Right arm.</summary>
        static void Follow(Model m, float[] q, Quaternion[] turn, Vector3[] at, int from, Quaternion t0, Vector3 a0)
        {
            turn[from] = t0; at[from] = a0;
            for (int i = from + 1; i < m.Bones.Length; i++) { var b = m.Bones[i]; int p = b.Parent; if (p < from) continue; var t = turn[p]; turn[i] = Quaternion.Normalize(t * Own(b, q)); at[i] = at[p] + Vector3.Transform(b.Head - m.Bones[p].Head, t); }
        }

        /// <summary>The arm beside the body, the hand half open.</summary>
        public void Rest(int s) { var a = Both[s]; Array.Clear(a.Angles, 0, a.Angles.Length); Array.Clear(a.Shapes, 0, a.Shapes.Length); a.Own = null; a.Shoulder = s == 1 ? Home : Mirror(Home); a.Angles[pro] = 80; for (int f = 2; f <= 5; f++) { a.Angles[Of.T("mf" + f)] = 14 + 3 * f; a.Angles[Of.T("pf" + f)] = 16 + 4 * f; } Couple(a.Angles); Stand(a, Quaternion.Identity, Home); }

        void Stand(Arm a, Quaternion turn, Vector3 shoulder)
        {
            Follow(Of, a.Angles, a.Turn, a.At, 0, turn, shoulder); if (a.Side == 0) for (int i = 0; i < a.At.Length; i++) { a.At[i] = Mirror(a.At[i]); a.Turn[i] = Mirror(a.Turn[i]); }
        }

        /// <summary>The last joint of a finger bends with the middle one, by about two thirds: they share a tendon.</summary>
        void Couple(float[] q) { for (int f = 2; f <= 5; f++) { int p = Of.T("pf" + f), d = p + 1; q[d] = MathF.Min(78, 0.62f * (q[p] + Of.Turnings[p].Rest) - Of.Turnings[d].Rest); } }

        /// <summary>An arm that hangs where it is and bends some joints, to angles as a doctor reads them: for tests and pictures.</summary>
        public void Bend(int s, params (string turning, float to)[] all) { Rest(s); var a = Both[s]; Array.Clear(a.Angles, 0, a.Angles.Length); foreach (var (n, to) in all) { int i = Of.T(n); a.Angles[i] = to - Of.Turnings[i].Rest; } bool tips = Array.Exists(all, x => x.turning.StartsWith("df")); if (!tips) Couple(a.Angles); Flesh(a, 0); Stand(a, Quaternion.Identity, Home); }

        /// <summary>What the angles are, as a doctor reads them.</summary>
        public float Read(int s, string turning) { int i = Of.T(turning); return Both[s].Angles[i] + Of.Turnings[i].Rest; }

        // ---- reaching ----

        /// <summary>An arm that reaches for something: angles of forearm and wrist, the shoulder's turn, and how much the arm minds.</summary>
        struct Reached { public float Pro, Flex, Dev, Elbow, Minds; public Quaternion Upper; public Vector3 Shoulder; }

        /// <summary>
        /// From the shoulder to a hand that stands somewhere with a turn. All for a right arm. "Toward" is the side to which the elbow points, and swing turns the elbow around the
        /// line from the shoulder to the wrist, away from that.
        /// </summary>
        Reached Reach(Vector3 shoulder, Quaternion turn, Vector3 wrist, Vector3 toward, float swing, bool loose, float pro0, float easy = 75)
        {
            var r = new Reached { Pro = pro0 }; Vector3 r0 = Of.Bones[radius].Head, axis = Of.Bones[radius].Axis[0], hinge = Of.Bones[ulna].Axis[0], a = E0 - S0; float need = 0;
            for (int k = 0; k < 3; k++)
            {
                // Where the wrist is on the forearm depends a little on how far that is turned.
                var w = r0 + Vector3.Transform(W0 - r0, Quaternion.CreateFromAxisAngle(axis, Rad(r.Pro))) - E0; var d = wrist - shoulder; float far = d.Length(); float along = Vector3.Dot(w, hinge); var across = w - hinge * along; float A = Vector3.Dot(a, across), B = Vector3.Dot(a, Vector3.Cross(hinge, across)), C = Vector3.Dot(a, hinge) * along; float most = MathF.Sqrt(a.LengthSquared() + w.LengthSquared() + 2 * (C + MathF.Sqrt(A * A + B * B)));
                r.Shoulder = shoulder; if (far > most * 0.93f) { need = far - most * 0.93f; if (loose || need < 0.05f) { r.Shoulder = shoulder + d * (need / far); need = 0; } else r.Shoulder = shoulder + d * (0.05f / far); d = wrist - r.Shoulder; far = d.Length(); }
                far = MathF.Max(far, 0.12f); float side = Math.Clamp((far * far - a.LengthSquared() - w.LengthSquared()) / 2 - C, -MathF.Sqrt(A * A + B * B), MathF.Sqrt(A * A + B * B)), bend = MathF.Atan2(B, A) + MathF.Acos(side / MathF.Sqrt(A * A + B * B)); bend = MathF.IEEERemainder(bend, 2 * MathF.PI); r.Elbow = bend * 180 / MathF.PI; var low = Quaternion.CreateFromAxisAngle(hinge, bend);
                // The whole arm in its own place, turned so that the wrist comes to where it has to be and the elbow points to its side.
                var mine = a + Vector3.Transform(w, low); var out0 = a - mine * (Vector3.Dot(a, mine) / mine.LengthSquared()); var n = Vector3.Normalize(d); var out1 = toward - n * Vector3.Dot(toward, n); if (out1.LengthSquared() < 1e-8f) out1 = Vector3.UnitY; if (swing != 0) out1 = Vector3.Transform(out1, Quaternion.CreateFromAxisAngle(n, Rad(swing)));
                r.Upper = Look(n, out1) * Quaternion.Conjugate(Look(Vector3.Normalize(mine), out0)); var left = Quaternion.Conjugate(r.Upper * low) * turn; Split(left, ref r);
            }
            var tp = Of.Turnings[pro]; var tf = Of.Turnings[flex]; var td = Of.Turnings[dev]; float Over(float v, float least, float mo) => v < least ? least - v : v > mo ? v - mo : 0; float f = r.Flex + tf.Rest, e = r.Dev + td.Rest;
            // A wrist likes to be a little bent back, and hates to be near its end.
            r.Minds = (f + 12) * (f + 12) * 0.0009f + (e + 8) * (e + 8) * 0.0030f + 0.6f * (Over(f, -42, 34) + 1.4f * Over(e, -30, 13)) + 3 * (Over(f, tf.Least + 4, tf.Most - 4) + Over(e, td.Least + 3, td.Most - 3) + Over(r.Pro, tp.Least + 3, tp.Most - 3)) + 0.12f * Over(r.Pro + Of.Turnings[pro].Rest, easy, 140) + swing * swing * 0.0030f + need * 100; return r;
        }

        /// <summary>Parts the turn of the hand against the forearm in the turn of the radius and the two of the wrist.</summary>
        void Split(Quaternion want, ref Reached r)
        {
            var h = Of.Bones[hand]; var axis = Of.Bones[radius].Axis[0]; Quaternion Of3(float p, float d, float f) => Quaternion.CreateFromAxisAngle(axis, Rad(p)) * Quaternion.CreateFromAxisAngle(h.Axis[0], Rad(d)) * Quaternion.CreateFromAxisAngle(h.Axis[1], Rad(f));
            for (int k = 0; k < 6; k++)
            {
                // What is still missing, as a turn in the hand's space, shared out among the three axes.
                var q = Of3(r.Pro, r.Dev, r.Flex); var e = Quaternion.Conjugate(q) * want; if (e.W < 0) e = -e; var v = new Vector3(e.X, e.Y, e.Z); float s = v.Length(); if (s < 1e-6f) break; v *= 2 * MathF.Atan2(s, e.W) / s * 180 / MathF.PI; var c = Quaternion.Conjugate(Quaternion.CreateFromAxisAngle(h.Axis[1], Rad(r.Flex))); var a3 = h.Axis[1]; var a2 = Vector3.Transform(h.Axis[0], c); var a1 = Vector3.Transform(Vector3.Transform(axis, Quaternion.Conjugate(Quaternion.CreateFromAxisAngle(h.Axis[0], Rad(r.Dev)))), c);
                float det = Vector3.Dot(a1, Vector3.Cross(a2, a3)); if (MathF.Abs(det) < 0.05f) det = det < 0 ? -0.05f : 0.05f; r.Pro += Vector3.Dot(v, Vector3.Cross(a2, a3)) / det; r.Dev += Vector3.Dot(a1, Vector3.Cross(v, a3)) / det; r.Flex += Vector3.Dot(a1, Vector3.Cross(a2, v)) / det;
            }
            // From fully open one goes the short way: between -90 and 270.
            while (r.Pro < -100) r.Pro += 360; while (r.Pro > 260) r.Pro -= 360;
        }

        /// <summary>A hand to be reached: its turn and the wrist's place, in the angler's space, and the axis of a round thing around which it may turn as it likes.</summary>
        struct Aim { public Quaternion Turn; public Vector3 Wrist, Round, Through; public float Free, Easy; }

        static Aim Spun(in Aim a, float by) { if (by == 0) return a; var q = Quaternion.CreateFromAxisAngle(a.Round, Rad(by)); return new Aim { Turn = q * a.Turn, Wrist = a.Through + Vector3.Transform(a.Wrist - a.Through, q), Round = a.Round, Through = a.Through, Free = a.Free, Easy = a.Easy }; }

        /// <summary>Brings an arm to a hand, with the elbow and, on a round thing, the hand itself turned to where the wrist is at ease.</summary>
        void Bring(int s, Aim aim, Vector3 toward, bool loose, float lower = 0)
        {
            var home = Home - Vector3.UnitY * lower;
            var a = Both[s]; if (s == 0) { aim.Turn = Mirror(aim.Turn); aim.Wrist = Mirror(aim.Wrist); aim.Through = Mirror(aim.Through); aim.Round = -Mirror(aim.Round); toward = Mirror(toward); }
            float pro0 = a.Angles[pro]; Reached Try(float swing, float spin) { var m = Spun(aim, spin); var r = Reach(home, m.Turn, m.Wrist, toward, swing, loose, pro0, aim.Easy); r.Minds += spin * spin * (aim.Free > 90 ? 0.0001f : aim.Free > 62 ? 0.0006f : 0.0016f); return r; }
            // First from many sides, then from the last one, in small steps, so that nothing jumps.
            float swing = a.known ? a.swing : 0, spin = a.known && aim.Free > 0 ? a.spin : 0; var best = Try(swing, spin); if (!a.known) for (float x = -60; x <= 60; x += 20) for (float y = -aim.Free; y <= aim.Free; y += 15) { var r = Try(x, y); if (r.Minds < best.Minds) { best = r; swing = x; spin = y; } if (aim.Free == 0) break; }
            for (float step = a.known ? 2 : 10; step > 0.2f; step /= 2) for (int k = 0; k < (aim.Free > 0 ? 4 : 2); k++) { float x = swing + (k == 0 ? step : k == 1 ? -step : 0), y = Math.Clamp(spin + (k == 2 ? step : k == 3 ? -step : 0), -aim.Free, aim.Free); if (MathF.Abs(x) > 75) continue; var r = Try(x, y); if (r.Minds < best.Minds) { best = r; swing = x; spin = y; } }
            a.swing = swing; a.spin = spin; a.known = true; a.Minds = best.Minds; a.Angles[pro] = best.Pro; a.Angles[flex] = best.Flex; a.Angles[dev] = best.Dev; a.Angles[elbow] = best.Elbow; a.Shoulder = s == 1 ? best.Shoulder : Mirror(best.Shoulder); Stand(a, best.Upper, best.Shoulder);
        }

        /// <summary>Forgets how the arms were held, so that the next hold is looked for from all sides.</summary>
        public void Anew() { Both[0].known = Both[1].known = false; }

        // ---- holding ----

        /// <summary>Something in the hand: which grip it takes, where its own middle is, and how it is turned. "Free" says how far, in degrees, the hand may turn around it.</summary>
        public struct Thing { public string Grip; public Grip Own; public Vector3 At; public Quaternion Turn; public float Free; }

        Aim Around(int s, in Thing t)
        {
            // The grip tells where the thing lies in a right hand; for the left one all of it is mirrored, and so is a thing that was looked at in a mirror.
            var g = t.Own ?? Of.Grips[Of.G(t.Grip)]; var m = g.Turn; var c = g.At; if (s == 0) { m = m * Matrix4x4.CreateScale(-1, 1, 1); c = Mirror(c); } if (m.GetDeterminant() < 0) m = Matrix4x4.CreateScale(-1, 1, 1) * m; var inHand = Quaternion.CreateFromRotationMatrix(m); var turn = Quaternion.Normalize(t.Turn * Quaternion.Conjugate(inHand)); var w = s == 1 ? W0 : Mirror(W0);
            return new Aim { Turn = turn, Wrist = t.At + Vector3.Transform(w - c, turn), Through = t.At, Round = Vector3.Transform(t.Grip == "knob" ? Vector3.UnitX : Vector3.UnitZ, t.Turn), Free = t.Free, Easy = t.Own != null ? 12 : 75 };
        }

        /// <summary>Closes a hand around a thing, or, on the way from one to another, lets it go, open a little, and take the next.</summary>
        public void Grasp(int s, in Thing a, in Thing b, float over, Vector3 elbow, bool loose = true)
        {
            var arm = Both[s]; var x = Around(s, a); if (over > 0) { var y = Around(s, b); x = new Aim { Turn = Quaternion.Slerp(x.Turn, y.Turn, over), Wrist = Vector3.Lerp(x.Wrist, y.Wrist, over), Through = Vector3.Lerp(x.Through, y.Through, over), Round = Vector3.Normalize(Vector3.Lerp(x.Round, Vector3.Dot(x.Round, y.Round) < 0 ? -y.Round : y.Round, over)), Free = x.Free + (y.Free - x.Free) * over, Easy = 75 }; }
            if (arm.Own != null) { arm.Own = null; arm.known = false; } float Low(string grip) => grip == "oar" ? 0.17f : 0; Bring(s, x, elbow, loose, Low(a.Grip) + (Low(b.Grip) - Low(a.Grip)) * over); var g = Of.Grips[Of.G(a.Grip)].Angles; var h = Of.Grips[Of.G(b.Grip)].Angles; float open = a.Grip == b.Grip ? 0 : MathF.Sin(MathF.PI * Math.Clamp(over, 0, 1)); for (int i = fingers; i < this.elbow; i++) { arm.Angles[i] = g[i] + (h[i] - g[i]) * over; } for (int f = 2; f <= 5; f++) { arm.Angles[Of.T("mf" + f)] -= 16 * open; arm.Angles[Of.T("pf" + f)] -= 20 * open; } if (open > 0) Couple(arm.Angles);
            Flesh(arm, 1); if (a.Grip == b.Grip) arm.Shapes[Of.S(a.Grip)] = 1; else { arm.Shapes[Of.S(a.Grip)] = 1 - over; arm.Shapes[Of.S(b.Grip)] = over; } Follow(arm);
        }
        public void Grasp(int s, in Thing a, Vector3 elbow, bool loose = true) => Grasp(s, a, a, 0, elbow, loose);

        // ---- what an angler does with them ----

        static float Mix(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0, 1); static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

        /// <summary>How far the shoulders turn down (or up) with the head, in degrees. With a rod they follow it nearly, so that the hands hold it alike wherever one looks; with a fish on the hands, by half.</summary>
        public static float Trunk(float pitch, float rod = 1) => Math.Clamp(pitch, -60, 65) * (0.55f + 0.30f * rod);
        /// <summary>Where in the picture the tip of the rod stands, in degrees above its middle: held low, and raised.</summary>
        public static float TipLow = 9, TipHigh = 25;
        /// <summary>
        /// Degrees that a rod of some length points above the horizon while its angler looks down by "pitch". Its tip stays a little above the middle of the picture, wherever one
        /// looks, and near the upper edge when it is raised. A long rod is held flatter for that than a short one, because the hand is below the eyes.
        /// </summary>
        public static float Up(float pitch, float raised, float length, float waits = 0)
        {
            raised = Math.Clamp(raised, 0, 1); var hand = Vector3.Transform(Hand(raised, waits), Quaternion.CreateFromAxisAngle(Vector3.UnitX, Rad(Trunk(pitch) - pitch))); float tip = Mix(TipLow, TipHigh, Ease(raised)) + (pitch > 0 ? 0.12f : 0.05f) * pitch, t = MathF.Tan(Rad(tip));
            return MathF.Min(88, tip + MathF.Asin(Math.Clamp((t * hand.Z - hand.Y) * MathF.Cos(Rad(tip)) / length, -0.9f, 0.9f)) / Rad(1) - pitch);
        }

        /// <summary>Degrees that a rod points to the side, so that its tip stands a little to the right of the middle of the picture, wherever the hand is and however long the rod.</summary>
        public static Vector3 Hand(float raised, float waits = 0) => Low + (High - Low) * raised + (Waits - Low) * (waits * (1 - raised));
        public static float Aside(float raised, float length, float waits = 0) => Math.Clamp(MathF.Asin(Math.Clamp((MathF.Tan(Rad(TipRight)) * (length + 0.4f) - Hand(raised, waits).X) / length, -0.5f, 0.5f)) / Rad(1), -9, 9);
        public static float TipRight = 3.5f;

        /// <summary>Who raises a rod leans back with it. Along one's own gaze that is hardly seen, but it draws the line in: metres, for the water.</summary>
        public static Vector3 Leant(Vector3 tip, Vector3 axis, float raised) { axis.Y = 0; float flat = axis.Length(); return flat < 0.05f ? tip : tip - axis / flat * (0.6f * Ease(raised)); }

        /// <summary>
        /// Where the rod's handle is before the angler, in the angler's space, and how it is turned: z along the rod, y away from the reel. The pitch of the head, how far the rod is
        /// raised, drawn back for a cast and swung forward in it (each 0 to 1), its length, and how steeply it has to point at least, so that its tip stays out of the water. "More" are the degrees that a bent rod is lifted beyond that.
        /// </summary>
        public static (Vector3 at, Quaternion turn) RodAt(float pitch, float raised, float back, float forward, float length, float least = -90, float more = 0, float waits = 0)
        {
            float angle = MathF.Min(88, MathF.Max(least, Up(pitch, raised, length, waits)) + more) + Trunk(pitch); angle = Mix(angle, Most, Ease(back)); float throws = MathF.Sin(Math.Clamp(forward, 0, 1) * MathF.PI); angle = Mix(angle, 22, throws); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Rad(Mix(Yaw + Aside(raised, length, waits), -12, Ease(back)))) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Rad(-Lean * back)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, Rad(-angle)) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Rad(-Mix(Mix(Cant, CantHigh, raised), 0, back)));
            return (Eyes + Hand(raised, waits) + (Behind - Low) * back + (Thrown - Low) * throws, turn);
        }
        /// <summary>Where the rod's seat is from the eyes: low, raised in a fight, and drawn back for a cast.</summary>
        public static float Yaw = 0, Most = 100, Lean = 30, Cant = 50, CantHigh = 42;
        /* While nothing is wound one hand holds the rod, a little further to the left. */ public static Vector3 Low = new Vector3(0.04f, -0.17f, 0.62f), Waits = new Vector3(-0.02f, -0.16f, 0.64f), High = new Vector3(0.05f, -0.14f, 0.58f), Behind = new Vector3(0.13f, -0.08f, 0.36f), Thrown = new Vector3(0.23f, -0.27f, 0.61f);
        /// <summary>Where the eyes are in the angler's space.</summary>
        public static readonly Vector3 Eyes = new Vector3(0, 1.66f, 0.02f);

        /// <summary>The middle of the reel's knob, which goes round under the rod.</summary>
        public static Vector3 KnobAt(Vector3 grip, Quaternion turn, float wound) => grip + Vector3.Transform(new Vector3(-0.026f, -0.085f, 0.004f) + Vector3.Transform(new Vector3(-0.043f, -0.050f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitX, Rad(wound))), turn);

        /// <summary>How far behind the reel the left hand takes the rod for a cast.</summary>
        public static float End = 0.240f;
        public static Thing Seat(Vector3 at, Quaternion turn) => new Thing { Grip = "seat", At = at, Turn = turn };
        public static Thing Knob(Vector3 at, Quaternion turn) => new Thing { Grip = "knob", At = at, Turn = turn, Free = 60 };
        public static Thing Butt(Vector3 at, Quaternion turn) => new Thing { Grip = "butt", At = at - Vector3.Transform(Vector3.UnitZ, turn) * End, Turn = turn, Free = 180 };
        /// <summary>To where the palm looks on an oar: ahead and down, and a little inward when the handle comes to the body.</summary>
        public static Vector3 Palm(int s, Vector3 at) { float t = Math.Clamp((at.Z - 0.23f) / 0.4f, 0, 1), q = Rad(40 + 5 * t); return new Vector3((s == 1 ? 0.25f : -0.25f) * (1 - t), -MathF.Cos(q), MathF.Sin(q)); }
        /// <summary>The elbows go out to the sides when one rows.</summary>
        public static readonly Vector3 RightRows = new Vector3(0.8f, -0.1f, -0.35f), LeftRows = new Vector3(-0.8f, -0.1f, -0.35f);
        /// <summary>The handle of an oar, which goes on to its blade, and to where the palm of the hand on it looks.</summary>
        public Thing Oar(int s, Vector3 at, Vector3 blade) => Oar(s, at, blade, Palm(s, at));
        public Thing Oar(int s, Vector3 at, Vector3 blade, Vector3 into)
        {
            // Where the palm looks to, seen from the oar: that way is turned to where it has to look.
            var g = Of.Grips[Of.G("oar")]; var m = g.Turn; if (g.Turn.GetDeterminant() < 0) m = Matrix4x4.CreateScale(-1, 1, 1) * m; var palm = Vector3.Transform(-Of.Back, Matrix4x4.Transpose(m)); if (s == 0) palm = Mirror(palm); float roll = MathF.Atan2(palm.X, palm.Y); return new Thing { Grip = "oar", At = at, Turn = Look(blade, into) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll), Free = 65 };
        }

        /// <summary>The side to which each elbow points while its hand holds something.</summary>
        /// <summary>Which way the right elbow goes: outwards, and down when the rod is drawn back for a cast.</summary>
        public static Vector3 Elbow(float back) => Vector3.Lerp(RightElbow, new Vector3(0.6f, -0.75f, -0.35f), Ease(back));
        public static Vector3 RightElbow = new Vector3(0.9f, -0.45f, -0.35f); public static readonly Vector3 LeftElbow = new Vector3(-0.55f, -0.9f, -0.25f);
        /// <summary>The right hand around the seat of the rod, with the reel's foot between middle and ring finger.</summary>
        public void Rod(Vector3 at, Quaternion turn, float back = 0) => Grasp(1, Seat(at, turn), Elbow(back));
        /// <summary>The left hand on the knob of the reel.</summary>
        public void Wind(Vector3 at, Quaternion turn) => Grasp(0, Knob(at, turn), LeftElbow);
        /// <summary>The left hand around the end of the rod.</summary>
        public void Draw(Vector3 at, Quaternion turn) => Grasp(0, Butt(at, turn), LeftElbow);

        /// <summary>Everything beyond the wrist once more, after the fingers were bent.</summary>
        void Follow(Arm a)
        {
            var t = a.Turn[hand]; var p = a.At[hand]; if (a.Side == 0) { t = Mirror(t); p = Mirror(p); } Follow(Of, a.Angles, a.Turn, a.At, hand, t, p); if (a.Side == 0) for (int i = hand; i < a.At.Length; i++) { a.At[i] = Mirror(a.At[i]); a.Turn[i] = Mirror(a.Turn[i]); }
        }

        /// <summary>Lets the flesh follow the joints. "Held" says how far the fingers have the shape of a hold instead (0 to 1); the wrist always has its own.</summary>
        void Flesh(Arm a, float held) => Weigh(Of, a.Angles, a.Shapes, held);
        static void Weigh(Model m, float[] q, float[] shapes, float held)
        {
            for (int i = 0; i < shapes.Length; i++) { var s = m.Shapes[i]; if (s.By == 255) { shapes[i] = 0; continue; } float x = Math.Clamp(q[s.By] / s.Full, 0, 1.15f); x *= 0.35f + 0.65f * MathF.Min(1, x); bool wrist = s.Name == "down" || s.Name == "up" || s.Name == "rad" || s.Name == "uln"; shapes[i] = wrist ? x : x * (1 - held); }
        }

        /// <summary>How firm the grip is, from 0 to 1: the tendons of the wrist and the muscles of the forearm stand out.</summary>
        public void Tense(int s, float firm) { int i = Array.FindIndex(Of.Shapes, x => x.Name == "tense"); if (i >= 0) Both[s].Shapes[i] = firm; }

        // ---- the skin ----

        /// <summary>The whole skin of an arm in the angler's space, worked out here as the graphics card does it: for tests, and to find how a hand lies on a fish.</summary>
        public Vector3[] Skin(int s) { var a = Both[s]; var rest = (Vector3[])Of.Skin.Clone(); if (a.Own != null) for (int i = 0; i < rest.Length; i++) rest[i] += a.Own[i]; for (int k = 0; k < a.Shapes.Length; k++) if (a.Shapes[k] != 0) { var h = Of.Shapes[k]; for (int i = 0; i < h.Where.Length; i++) rest[h.Where[i]] += h.Moved[i] * a.Shapes[k]; } var o = new Vector3[rest.Length]; for (int i = 0; i < o.Length; i++) o[i] = Place(Of, s, a.Turn, a.At, rest[i], i); return o; }

        static Vector3 Place(Model m, int s, Quaternion[] turn, Vector3[] at, Vector3 rest, int i)
        {
            var o = Vector3.Zero; for (int k = 0; k < 4; k++) { int w = m.Share[i * 4 + k]; if (w == 0) continue; int b = m.Of[i * 4 + k]; var v = rest - m.Bones[b].Head; if (s == 0) v = Mirror(v); o += (at[b] + Vector3.Transform(v, turn[b])) * (w / 255f); } return o;
        }

        /// <summary>The turn that takes z to one way and y as near as it can to another.</summary>
        static Quaternion Look(Vector3 z, Vector3 y) { z = Vector3.Normalize(z); var x = Vector3.Normalize(Vector3.Cross(y, z)); y = Vector3.Cross(z, x); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))); }
        public static Quaternion Facing(Vector3 ahead, Vector3 up) => Look(ahead, up);
    }
}
