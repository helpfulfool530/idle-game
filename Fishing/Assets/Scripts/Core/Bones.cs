using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// The bones of one angler and how they are bent: arms and legs that reach for a place, and fingers that close. Everything
    /// is in the angler's own space: x right, y up, z ahead, the feet on y = 0. Sides are 0 for the left and 1 for the right.
    /// </summary>
    public sealed class Bones
    {
        public readonly int[] Parent; public readonly Vector3[] Head, Tail;
        /// <summary>The pose: how each bone is turned from its rest, and where its head is.</summary>
        public readonly Quaternion[] Turn; public readonly Vector3[] At;
        /// <summary>Moves the hips, and with them everything above.</summary>
        public Vector3 Sunk;
        /// <summary>Lets the shoulders slide after a hand that reaches too far. Only for arms whose body nobody sees: the player's own.</summary>
        public bool Loose;

        readonly Dictionary<string, int> id = new Dictionary<string, int>(); readonly Quaternion[] bend; readonly Vector3[] slide; readonly Side[] arm = new Side[2], leg = new Side[2]; readonly Quaternion[] palm = new Quaternion[2]; readonly Vector3[] middle = new Vector3[2], outward = new Vector3[2];

        struct Side { public int A, A2, B, B2, End; public Vector3 Way, Way2, Hinge; public float Long, Long2; }

        public Bones(string[] names, int[] parents, Vector3[] heads, Vector3[] tails)
        {
            int n = names.Length; Parent = parents; Head = heads; Tail = tails; Turn = new Quaternion[n]; At = new Vector3[n]; bend = new Quaternion[n]; slide = new Vector3[n]; for (int i = 0; i < n; i++) id[names[i]] = i;
            for (int s = 0; s < 2; s++)
            {
                arm[s] = Limb(s, "upperarm01", "upperarm02", "lowerarm01", "lowerarm02", "wrist"); leg[s] = Limb(s, "upperleg01", "upperleg02", "lowerleg01", "lowerleg02", "foot");
                // The palm: across it from the little finger to the index, and out of it to what it holds.
                var wrist = Head[Of("wrist", s)]; var row = (Head[Of("finger2-1", s)] + Head[Of("finger3-1", s)] + Head[Of("finger4-1", s)] + Head[Of("finger5-1", s)]) / 4; var across = Vector3.Normalize(Head[Of("finger2-1", s)] - Head[Of("finger5-1", s)]); var o = Vector3.Normalize(Vector3.Cross(row - wrist, across));
                if (Vector3.Dot(o, Tail[Of("finger3-3", s)] - row) < 0) o = -o; outward[s] = o; middle[s] = Vector3.Lerp(wrist, row, 0.78f) + o * 0.013f; palm[s] = Look(across, o);
            }
            Rest(); Solve();
        }

        public int Of(string name, int side) => id[name + (side == 0 ? ".L" : ".R")];
        public int Of(string name) => id[name];

        Side Limb(int s, string a, string a2, string b, string b2, string end)
        {
            var l = new Side { A = Of(a, s), A2 = Of(a2, s), B = Of(b, s), B2 = Of(b2, s), End = Of(end, s) }; var u = Head[l.B] - Head[l.A]; var v = Head[l.End] - Head[l.B]; l.Long = u.Length(); l.Long2 = v.Length(); l.Way = u / l.Long; l.Way2 = v / l.Long2; l.Hinge = Vector3.Normalize(Vector3.Cross(l.Way, l.Way2)); return l;
        }

        /// <summary>Everything back to the way the body was modelled, with the arms held out.</summary>
        public void Rest() { for (int i = 0; i < bend.Length; i++) { bend[i] = Quaternion.Identity; slide[i] = default; } Sunk = default; }

        public void Bend(int bone, Vector3 axis, float degrees) => bend[bone] = Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180);
        /// <summary>Leans forward, turns to the right and tilts one bone, in degrees.</summary>
        public void Bend(int bone, float forward, float right, float tilt) => bend[bone] = Quaternion.CreateFromYawPitchRoll(right * MathF.PI / 180, forward * MathF.PI / 180, tilt * MathF.PI / 180);

        /// <summary>Shares a bend among the five parts of the back.</summary>
        public void Back(float forward, float right) { foreach (var n in new[] { "spine05", "spine04", "spine03", "spine02", "spine01" }) Bend(Of(n), forward / 5, right / 5, 0); }
        public void Look(float down, float right) { Bend(Of("neck01"), down * 0.25f, right * 0.25f, 0); Bend(Of("neck02"), down * 0.25f, right * 0.25f, 0); Bend(Of("head"), down * 0.5f, right * 0.5f, 0); }

        /// <summary>Works out where every bone is. Parents come before their children.</summary>
        public void Solve()
        {
            for (int i = 0; i < bend.Length; i++) { int p = Parent[i]; if (p < 0) { Turn[i] = bend[i]; At[i] = Head[i] + Sunk; } else { Turn[i] = Quaternion.Normalize(Turn[p] * bend[i]); At[i] = At[p] + Vector3.Transform(Head[i] - Head[p], Turn[p]) + slide[i]; } }
        }

        void Set(int bone, Quaternion turn) => bend[bone] = Quaternion.Conjugate(Turn[Parent[bone]]) * turn;

        /// <summary>Two bones from their joint to an end, the middle joint pushed toward a side. Call after <see cref="Solve"/>; leaves the pose solved.</summary>
        void Reach(in Side l, Vector3 end, Quaternion endTurn, Vector3 toward, float early, float late)
        {
            slide[l.A] = default; Solve(); var from = At[l.A]; var d = end - from; float far = d.Length(), most = (l.Long + l.Long2) * 0.998f; if (Loose && far > most * 0.9f) { slide[l.A] = d * (1 - most * 0.9f / far); Solve(); from = At[l.A]; d = end - from; far = d.Length(); } else if (l.A == arm[0].A || l.A == arm[1].A) { float lacks = MathF.Min(0.055f, far - most * 0.97f); if (lacks > 0) { slide[l.A] = d * (lacks / far); Solve(); from = At[l.A]; d = end - from; far = d.Length(); } } float least = MathF.Abs(l.Long - l.Long2) + 0.06f; if (far < 1e-4f) { d = Vector3.UnitZ; far = 1; } var n = d / far; far = Math.Clamp(far, least, most);
            float x = (l.Long * l.Long - l.Long2 * l.Long2 + far * far) / (2 * far), h = MathF.Sqrt(MathF.Max(0, l.Long * l.Long - x * x)); var side = toward - n * Vector3.Dot(toward, n); side = side.LengthSquared() < 1e-8f ? Vector3.UnitY : Vector3.Normalize(side); var mid = from + n * x + side * h; end = from + n * far;
            var way = Vector3.Normalize(mid - from); var way2 = Vector3.Normalize(end - mid); var hinge = Vector3.Normalize(Vector3.Cross(side, n)); if (Vector3.Dot(hinge, Vector3.Cross(way, way2)) < 0) hinge = -hinge;
            var upper = Look(way, hinge) * Quaternion.Conjugate(Look(l.Way, l.Hinge)); var lower = Look(way2, hinge) * Quaternion.Conjugate(Look(l.Way2, l.Hinge));
            // The skin near a joint turns with it only in part, or it would be wrung out like a cloth.
            var plain = Between(Vector3.Transform(l.Way, Turn[Parent[l.A]]), way) * Turn[Parent[l.A]]; float t = Twist(Quaternion.Conjugate(plain) * upper, l.Way); Set(l.A, plain * Quaternion.CreateFromAxisAngle(l.Way, t * 0.5f)); Solve(); Set(l.A2, upper); Solve();
            t = Twist(Quaternion.Conjugate(lower) * endTurn, l.Way2); Set(l.B, lower * Quaternion.CreateFromAxisAngle(l.Way2, t * early)); Solve(); Set(l.B2, lower * Quaternion.CreateFromAxisAngle(l.Way2, t * late)); Solve(); Set(l.End, endTurn); Solve();
        }

        /// <summary>
        /// Puts a hand around a bar. The bar runs through a place; "along" is the way it points on the thumb's side, "into" is the way from the palm into the bar, and thick is the bar's radius.
        /// </summary>
        public void Hold(int s, Vector3 place, Vector3 along, Vector3 into, float thick, Vector3 elbow)
        {
            var turn = Look(Vector3.Normalize(along), into) * Quaternion.Conjugate(palm[s]); var a = arm[s]; var wrist = place + Vector3.Transform(Head[a.End] - middle[s] - outward[s] * thick, turn); Reach(a, wrist, turn, elbow, 0.3f, 0.75f);
        }

        /// <summary>Puts a foot down: the ankle's place, the way the toes point, and how far they point down, in degrees.</summary>
        public void Step(int s, Vector3 ankle, float right, float down, Vector3 knee) => Reach(leg[s], ankle, Quaternion.CreateFromYawPitchRoll(right * MathF.PI / 180, down * MathF.PI / 180, 0), knee, 0, 0);
        public Vector3 Ankle(int s) => Head[leg[s].End];
        public Vector3 Shoulder(int s) => At[arm[s].A];

        /// <summary>Closes the fingers. Curl is in degrees for the three joints; the outer fingers may close a little more ("fan"). The thumb crosses the palm, comes out toward the bar, and bends.</summary>
        public void Fingers(int s, float a, float b, float c, float fan, float across, float over, float thumb)
        {
            var o = outward[s];
            for (int f = 2; f <= 5; f++) for (int j = 1; j <= 3; j++) { int i = Of("finger" + f + "-" + j, s); var way = Vector3.Normalize(Tail[i] - Head[i]); Bend(i, Vector3.Normalize(Vector3.Cross(way, o)), (j == 1 ? a : j == 2 ? b : c) + fan * (f - 2)); }
            int k = Of("finger1-1", s); var up = Vector3.Normalize(Head[Of("finger3-1", s)] - Head[Of("wrist", s)]); var w = Vector3.Normalize(Tail[k] - Head[k]); var side = Vector3.Normalize(Vector3.Cross(w, o)); float hand = Vector3.Dot(Vector3.Cross(up, w), o) > 0 ? -1 : 1;
            bend[k] = Quaternion.CreateFromAxisAngle(o, hand * across * MathF.PI / 180) * Quaternion.CreateFromAxisAngle(side, over * MathF.PI / 180);
            var flex = Vector3.Normalize(Vector3.Cross(w, Vector3.Normalize(o * 0.6f + Vector3.Cross(o, w) * hand))); Bend(Of("finger1-2", s), flex, thumb * 0.6f); Bend(Of("finger1-3", s), flex, thumb); Solve();
        }

        // What an angler does with these bones.

        /// <summary>Stands or walks: how far along the step is, how much it walks (0 to 1), how far the knees give, how the back leans, how far the head looks down.</summary>
        public void Stand(float stride, float walk, float give, float lean, float down)
        {
            Rest(); Sunk = new Vector3(0, -0.035f - give - 0.02f * walk * MathF.Abs(MathF.Cos(stride)), 0); Back(lean, 0); Look(down, 0); Solve();
            for (int s = 0; s < 2; s++)
            {
                int q = s == 0 ? -1 : 1; float at = stride + s * MathF.PI, swing = MathF.Sin(at) * 0.33f * walk, lift = MathF.Max(0, MathF.Cos(at)) * 0.13f * walk; var foot = new Vector3(q * (0.09f + 0.05f * (1 - walk)), Ankle(s).Y + lift, swing + (1 - walk) * (s == 0 ? 0.12f : -0.09f));
                Step(s, foot, q * (6 + 8 * (1 - walk)), -swing * 40, new Vector3(q * 0.15f, 0, 1));
            }
        }

        /// <summary>The right hand around the seat of the rod, the reel's foot between its fingers. The rod points along "axis", and the reel hangs on the other side of "up".</summary>
        public void Rod(Vector3 seat, Vector3 axis, Vector3 up)
        {
            var right = Vector3.Normalize(Vector3.Cross(up, axis)); Hold(1, seat, axis, Vector3.Normalize(right * -0.80f - up * 0.45f), 0.0125f, right * 0.55f - Vector3.UnitY - Vector3.UnitZ * 0.35f); Fingers(1, 58, 74, 46, 3, 22, 34, 22);
        }

        /// <summary>The left hand on the knob of the reel, which sticks out to the left of the rod.</summary>
        public void Crank(Vector3 knob, Vector3 axis, Vector3 up)
        {
            var right = Vector3.Normalize(Vector3.Cross(up, axis)); Hold(0, knob, right, Vector3.Normalize(up * -0.6f - Vector3.UnitY * 0.5f), 0.009f, -right * 0.8f - Vector3.UnitY - Vector3.UnitZ * 0.2f); Fingers(0, 48, 72, 45, 4, 18, 36, 28);
        }

        /// <summary>The left hand around the rod above the reel, as when it rests.</summary>
        public void Fore(Vector3 place, Vector3 axis, Vector3 up) { var right = Vector3.Normalize(Vector3.Cross(up, axis)); Hold(0, place, axis, Vector3.Normalize(right * 0.55f + up * 0.8f), 0.014f, -right * 0.7f - Vector3.UnitY); Fingers(0, 58, 72, 44, 3, 24, 30, 26); }

        /// <summary>A fish shorter than this, in metres, lies in one hand.</summary>
        public const float Small = 0.24f;

        /// <summary>
        /// Holds a fish: the left hand under its belly behind the gills, and the right one around the root of the tail, unless the fish is so small that one hand does. "Girth" tells of
        /// a place between the tail's root (0) and the snout (1), as shares of the length: how far ahead of the middle, how high the axis lies, half the depth and half the width.
        /// </summary>
        public void Carry(Vector3 middle, Vector3 ahead, Vector3 back, float metres, Func<float, (float ahead, float axis, float deep, float wide)> girth, bool shown = false)
        {
            back = Vector3.Normalize(back - ahead * Vector3.Dot(back, ahead)); var near = Vector3.Normalize(Vector3.Cross(ahead, back)); if (near.Z > 0) near = -near; bool small = metres < Small; var g = girth(small ? 0.46f : 0.62f);
            if (small)
            {
                // It lies in the open palm and on the fingers, its side toward the eyes, and nothing is before it. The other hand hangs. For others to see ("shown"), the palm tips away from the body and the fingers lie flat, so that they do not hide it.
                var under = shown ? back * 0.85f - near * 0.53f : back * 0.80f + near * 0.60f; float up = Vector3.Dot(under, back), side = Vector3.Dot(under, near), half = MathF.Sqrt(up * up * g.deep * g.deep + side * side * g.wide * g.wide) * metres; float thin = Math.Clamp((0.23f - metres) / 0.08f, 0, 1); var fingers = shown ? back * -0.53f - near * 0.85f : back * 0.60f - near * 0.80f;
                Hold(0, middle + ahead * (g.ahead * metres) + back * (g.axis * metres) - fingers * (shown ? 0.040f : 0.030f * thin), ahead, under, half * 0.96f, new Vector3(-0.35f, -1, 0.1f)); if (shown) Fingers(0, 4, 8, 6, 2, -24, 6, 8); else Fingers(0, 16 + 8 * thin, 24 + 8 * thin, 16, 3, 2 - 30 * thin, 26 - 20 * thin, 8);
                Hang(); return;
            }
            // The palm tips toward the eyes, so that the thumb comes up on the near side.
            var into = Vector3.Normalize(back * 0.90f - near * 0.42f); var belly = middle + ahead * (g.ahead * metres) + back * ((g.axis - g.deep) * metres); Hold(0, belly + near * (g.wide * metres * 0.35f), ahead, into, 0.002f, new Vector3(-0.5f, -1, -0.1f)); float open = Math.Clamp(g.wide * metres / 0.05f, 0, 1); Fingers(0, 34 - 14 * open, 44 - 14 * open, 26, 2, 8, 42, 14);
            g = girth(0.06f); float thick = (g.deep + g.wide) * 0.5f * metres; var tail = middle + ahead * (g.ahead * metres) + back * (g.axis * metres); Hold(1, tail, -ahead, Vector3.Normalize(back * 0.75f - near * 0.66f), thick, new Vector3(0.6f, -1, -0.1f)); float shut = Math.Clamp(1 - (thick - 0.012f) / 0.035f, 0, 1); Fingers(1, 30 + 28 * shut, 42 + 30 * shut, 28 + 18 * shut, 3, 14, 38, 16 + 8 * shut);
        }

        /// <summary>The right arm hangs beside the body.</summary>
        void Hang() { Hold(1, Shoulder(1) + new Vector3(0.09f, -0.50f, 0.10f), Vector3.UnitZ, -Vector3.UnitX, 0, new Vector3(0.6f, 0, -1)); Fingers(1, 18, 26, 16, 3, 0, 12, 12); }

        /// <summary>The turn that takes z to one way and y as near as it can to another.</summary>
        static Quaternion Look(Vector3 z, Vector3 y) { var x = Vector3.Normalize(Vector3.Cross(y, z)); y = Vector3.Cross(z, x); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))); }

        static Quaternion Between(Vector3 a, Vector3 b) { float d = Vector3.Dot(a, b); if (d < -0.9999f) { var x = Vector3.Cross(a, MathF.Abs(a.X) < 0.8f ? Vector3.UnitX : Vector3.UnitY); return Quaternion.CreateFromAxisAngle(Vector3.Normalize(x), MathF.PI); } var c = Vector3.Cross(a, b); return Quaternion.Normalize(new Quaternion(c, 1 + d)); }

        /// <summary>How far a turn goes around an axis, between minus and plus half a circle.</summary>
        static float Twist(Quaternion q, Vector3 axis) { float t = 2 * MathF.Atan2(q.X * axis.X + q.Y * axis.Y + q.Z * axis.Z, q.W); return t > MathF.PI ? t - 2 * MathF.PI : t < -MathF.PI ? t + 2 * MathF.PI : t; }
    }
}
