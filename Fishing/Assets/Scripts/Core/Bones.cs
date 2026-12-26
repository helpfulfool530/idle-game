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

        /// <summary>Moves some angles in smaller and smaller steps for as long as that makes the hold better.</summary>
        static float[] Settle(float[] at, Func<float[], float> cost)
        {
            float best = cost(at);
            for (float step = 8; step > 0.3f;) { bool better = false; for (int i = 0; i < at.Length; i++) foreach (float by in new[] { step, -step }) { at[i] += by; float c = cost(at); if (c < best - 1e-5f) { best = c; better = true; } else at[i] -= by; } if (!better) step /= 2; }
            return at;
        }

        /// <summary>One hand closed around a bar: how the bar lies in the palm, and how each joint is bent for it.</summary>
        sealed class Grip { public Quaternion Palm; public Vector3 Bar; public int[] Joints; public Quaternion[] Bends; }
        /// <summary>The grips found so far, for all hands of the same build.</summary>
        static readonly Dictionary<(Vector3, float, float, int), Grip> grips = new Dictionary<(Vector3, float, float, int), Grip>();

        /// <summary>Finds the grips that fishing needs, before the game begins, because each takes longer than a frame has.</summary>
        public void Ready() { var x = Vector3.UnitX; var y = Vector3.UnitY; var z = Vector3.UnitZ; foreach (var (s, b) in new[] { (1, Seat(x, z, y)), (0, Knob(x, z, y)), (0, Butt(x, z, y)), (0, Oar(x, x, y, z)), (1, Oar(x, -x, y, z)) }) Close(s, b.Lean, b.Thick, b.Thumb); }

        /// <summary>
        /// Finds the grip for a bar that leans in the palm: 0 lies straight across it, and more lets the wrist come from behind, as when the bar goes on under the forearm.
        /// Every finger closes joint by joint until it touches, and the thumb searches for its place: along the bar (1), or around it to meet the fingers (0).
        /// A small knob is held as one holds a key (2): on the side of the half closed first finger, with the thumb on top. It points away from the palm, and "lean" says how far from the way of the hand.
        /// </summary>
        Grip Close(int s, float lean, float thick, int thumb)
        {
            var key = (Head[Of("finger3-3", s)], lean, thick, thumb); if (grips.TryGetValue(key, out var g)) return g; var o = outward[s]; var hand = Head[Of("wrist", s)]; var row = Vector3.Zero; for (int f = 2; f <= 5; f++) row += Head[Of("finger" + f + "-1", s)] / 4;
            var across = Vector3.Normalize(Head[Of("finger2-1", s)] - Head[Of("finger5-1", s)]); across = Vector3.Normalize(across - o * Vector3.Dot(across, o)); var ahead = Vector3.Normalize(row - hand); ahead = Vector3.Normalize(ahead - o * Vector3.Dot(ahead, o) - across * Vector3.Dot(ahead, across)); float w = lean * MathF.PI / 180; bool tips = thumb == 2;
            var way = across * MathF.Cos(w) + ahead * MathF.Sin(w); var into = o; var above = across; var bar = middle[s] + o * thick; float half = 9; g = new Grip { Joints = new int[15], Bends = new Quaternion[15] }; Quaternion By(Vector3 axis, float degrees) => Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180);
            // Bends a finger, sideways and at its three joints, and says where the last two bones are.
            (Vector3 knuckle, Vector3 last, Vector3 tip) Bend(int f, float[] by)
            {
                var turn = Quaternion.Identity; var at = Head[Of("finger" + f + "-1", s)]; Vector3 from = at, before = at;
                for (int j = 1; j <= 3; j++) { int i = Of("finger" + f + "-" + j, s), k = f * 3 - 7 + j; var bone = Tail[i] - Head[i]; g.Joints[k] = i; g.Bends[k] = (j == 1 ? By(o, by[0]) : Quaternion.Identity) * By(Vector3.Normalize(Vector3.Cross(Vector3.Normalize(bone), o)), by[j]); turn *= g.Bends[k]; before = from; from = at; at += Vector3.Transform(bone, turn); }
                return (before, from, at);
            }
            if (tips)
            {
                // The fingers are half closed by themselves, and the knob lies on the side of the first one, where the thumb comes down on it.
                way = ahead * MathF.Cos(w) + o * MathF.Sin(w); into = o * MathF.Cos(w) - ahead * MathF.Sin(w); half = 0.012f; (way, above) = (way * MathF.Cos(0.35f) + across * MathF.Sin(0.35f), across * MathF.Cos(0.35f) - way * MathF.Sin(0.35f)); var a2 = Bend(2, Easy(2)); bar = Vector3.Lerp(a2.knuckle, a2.last, 0.75f) + above * (thick + 0.0082f) + way * 0.004f;
            }
            g.Palm = Look(way, into); g.Bar = bar; float[] Easy(int f) => f == 2 ? new[] { 0f, 46, 68, 30 } : f == 3 ? new[] { 0f, 58, 78, 38 } : f == 4 ? new[] { 0f, 66, 84, 42 } : new[] { 0f, 70, 86, 44 };
            // How far a piece of a finger is from the middle of the bar.
            float Near(Vector3 a, Vector3 b) { float least = 9; for (int i = 0; i <= 6; i++) { var p = Vector3.Lerp(a, b, i / 6f) - bar; least = MathF.Min(least, (p - way * Math.Clamp(Vector3.Dot(p, way), -half, half)).Length()); } return least; }
            for (int f = 2; f <= 5; f++)
            {
                if (tips)
                {
                    Bend(f, Easy(f)); continue;
                }
                var turn = Quaternion.Identity; var at = Head[Of("finger" + f + "-1", s)];
                for (int j = 1; j <= 3; j++)
                {
                    int i = Of("finger" + f + "-" + j, s), k = f * 3 - 7 + j; var bone = Tail[i] - Head[i]; var hinge = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(bone), o)); float most = j == 1 ? 82 : j == 2 ? 104 : 62, pad = thick + (j == 1 ? 0.0105f : j == 2 ? 0.0090f : 0.0080f) - (f == 5 ? 0.0012f : 0), found = most;
                    for (float a = j == 1 ? -8 : 0; a <= most; a += 2) { var q = turn * Quaternion.CreateFromAxisAngle(hinge, a * MathF.PI / 180); if (Near(at + Vector3.Transform(bone, q) * 0.35f, at + Vector3.Transform(bone, q)) < pad) { found = a; break; } }
                    g.Joints[k] = i; g.Bends[k] = Quaternion.CreateFromAxisAngle(hinge, found * MathF.PI / 180); turn *= g.Bends[k]; at += Vector3.Transform(bone, turn);
                }
            }
            // The thumb: tries many positions and keeps the one that lies best.
            int t1 = Of("finger1-1", s), t2 = Of("finger1-2", s), t3 = Of("finger1-3", s); var b1 = Tail[t1] - Head[t1]; var b2 = Tail[t2] - Head[t2]; var b3 = Tail[t3] - Head[t3]; var u = Vector3.Normalize(b1); var side = Vector3.Normalize(Vector3.Cross(u, o)); var flex = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(b2), Vector3.Normalize(o * 0.75f - across * 0.65f))); float best = 1e9f; float touch = thick + 0.0095f;
            if (tips)
            {
                g.Joints[12] = t1; g.Joints[13] = t2; g.Joints[14] = t3; var pad = bar + above * (thick + 0.0062f); var soft = o * 0.75f - across * 0.65f; var last = Vector3.Normalize(b3); soft = Vector3.Normalize(soft - last * Vector3.Dot(soft, last));
                float Cost(float[] q)
                {
                    g.Bends[12] = By(o, q[0]) * By(side, q[1]) * By(u, q[4]); g.Bends[13] = By(flex, q[2]); g.Bends[14] = By(flex, q[3]); var q2 = g.Bends[12] * g.Bends[13]; var q3 = q2 * g.Bends[14]; var p1 = Head[t1] + Vector3.Transform(b1, g.Bends[12]); var p2 = p1 + Vector3.Transform(b2, q2); var p3 = p2 + Vector3.Transform(b3, q3);
                    // The soft side of the thumb looks at the knob, and no joint goes farther than a thumb can.
                    return Vector3.Distance(p2 * 0.45f + p3 * 0.55f, pad) * 1500 + MathF.Max(0, thick + 0.0085f - Near(p1, p2)) * 3000 + (1 + Vector3.Dot(Vector3.Transform(soft, q3), above)) * 9 + (q[0] * q[0] + q[1] * q[1] + q[4] * q[4]) * 0.0016f + (q[2] - 18) * (q[2] - 18) * 0.0020f + (q[3] - 16) * (q[3] - 16) * 0.0020f + MathF.Max(0, -q[2]) + MathF.Max(0, -q[3]);
                }
                float[] found = null; foreach (float a in new[] { -25f, 0, 25 }) foreach (float b in new[] { -20f, 10, 40 }) { var q = Settle(new[] { a, b, 18, 16, 0 }, Cost); if (found == null || Cost(q) < Cost(found)) found = q; } Cost(found); return grips[key] = g;
            }
            float In(float n) => n < touch ? (touch - n) * (touch - n) * 9e5f : 0;
            for (float a = -45; a <= 45; a += 7.5f) for (float b = -30; b <= 60; b += 7.5f)
            {
                var q1 = By(o, a) * By(side, b); var p1 = Head[t1] + Vector3.Transform(b1, q1); float cost1 = In(Near(Head[t1] * 0.4f + p1 * 0.6f, p1)) + (a * a + b * b) * 0.0011f; if (cost1 >= best) continue;
                for (float c = -8; c <= 56; c += 8)
                {
                    var q2 = q1 * By(flex, c); var p2 = p1 + Vector3.Transform(b2, q2); float n2 = Near(p1, p2), cost2 = cost1 + In(n2) + MathF.Abs(n2 - touch) * 250 + c * c * 0.00066f; if (cost2 >= best) continue;
                    for (float d = -12; d <= 60; d += 8)
                    {
                        var p3 = p2 + Vector3.Transform(b3, q2 * By(flex, d)); float n3 = Near(p2, p3), cost = cost2 + In(n3) + MathF.Abs(n3 - touch) * 900 + d * d * 0.00088f; var last = Vector3.Normalize(p3 - p2);
                        cost += thumb == 1 ? (1 - Vector3.Dot(last, way)) * 26 + (1 - Vector3.Dot(Vector3.Normalize(p2 - p1), way)) * 9 : Vector3.Distance(p3, bar + ahead * (thick + 0.012f) + way * 0.012f) * 420; if (cost >= best) continue;
                        best = cost; g.Joints[12] = t1; g.Joints[13] = t2; g.Joints[14] = t3; g.Bends[12] = q1; g.Bends[13] = By(flex, c); g.Bends[14] = By(flex, d);
                    }
                }
            }
            return grips[key] = g;
        }

        /// <summary>A bar to hold: a place on it, its way on the thumb's side, the way from the palm into it, its radius, how it leans in the palm, and the thumb's place.</summary>
        public struct Bar { public Vector3 At, Along, Into; public float Thick, Lean; public int Thumb; }

        /// <summary>Closes a hand around a bar, or, while it goes from one to another, around something in between.</summary>
        public void Grasp(int s, in Bar a, in Bar b, float over, Vector3 elbow)
        {
            var g = Close(s, a.Lean, a.Thick, a.Thumb); var h = Close(s, b.Lean, b.Thick, b.Thumb); Quaternion Turned(in Bar q, Grip by) => Look(Vector3.Normalize(q.Along), q.Into) * Quaternion.Conjugate(by.Palm); var turn = Quaternion.Slerp(Turned(a, g), Turned(b, h), over);
            var wrist = Vector3.Lerp(a.At + Vector3.Transform(Head[arm[s].End] - g.Bar, turn), b.At + Vector3.Transform(Head[arm[s].End] - h.Bar, turn), over); Reach(arm[s], wrist, turn, elbow, 0.3f, 0.75f);
            for (int i = 0; i < 15; i++) bend[g.Joints[i]] = Quaternion.Slerp(g.Bends[i], h.Bends[i], over); Solve();
        }
        public void Grasp(int s, in Bar a, Vector3 elbow) => Grasp(s, a, a, 0, elbow);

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

        /// <summary>How a hand lies on something of any shape: how far the palm keeps away from it, and how the fingers are bent.</summary>
        static readonly (float, float)[] Palm = { (0.35f, 0.0240f), (0.5f, 0.0225f), (0.65f, 0.0200f), (0.8f, 0.0220f), (0.92f, 0.0235f), (1.04f, 0.0235f) };
        sealed class Lay { public float Off; public readonly int[] Joints = new int[15]; public readonly Quaternion[] Bends = new Quaternion[15]; }
        readonly Dictionary<(int, float, float, bool), Lay> lays = new Dictionary<(int, float, float, bool), Lay>();

        /// <summary>
        /// Holds something whose skin is known only by its distance from a place, negative inside. The palm is set down on it, and then every finger moves from its
        /// ease (as in <see cref="Fingers"/>) until it lies on the skin and nothing of it is inside. "Press" says how much the thumb wants to touch. What was found is kept under the key.
        /// </summary>
        void Lie((int, float, float, bool) key, int s, Vector3 place, Vector3 along, Vector3 into, float thick, Vector3 elbow, float[] ease, float press, Func<Vector3, float> skin)
        {
            if (!lays.TryGetValue(key, out var l))
            {
                if (lays.Count > 60) lays.Clear(); lays[key] = l = new Lay(); int wrist = Of("wrist", s); var o = outward[s];
                for (int k = 0; k < 12; k++)
                {
                    Hold(s, place, along, into, thick + l.Off, elbow); float deep = 0; void Skin(Vector3 rest, float r) => deep = MathF.Max(deep, r - skin(At[wrist] + Vector3.Transform(rest - Head[wrist], Turn[wrist])));
                    // The palm's flesh over the bones, from the wrist up to the roots of the fingers and between them.
                    for (int f = 2; f <= 5; f++) for (int web = 0; web < (f < 5 ? 2 : 1); web++) { var root = Head[Of("finger" + f + "-1", s)]; if (web == 1) root = (root + Head[Of("finger" + (f + 1) + "-1", s)]) / 2; foreach (var (up, flesh) in Palm) Skin(Vector3.Lerp(Head[wrist], root, up) + o * flesh, 0); }
                    Skin(Head[Of("finger1-1", s)] + o * 0.004f, 0.0165f); if (deep < 0.0003f) break; l.Off += deep;
                }
                for (int f = 1; f <= 5; f++)
                {
                    int i1 = Of("finger" + f + "-1", s), i2 = Of("finger" + f + "-2", s), i3 = Of("finger" + f + "-3", s), n = f * 3 - 3; var from = At[i1]; var turn = Turn[Parent[i1]]; var b1 = Tail[i1] - Head[i1]; var b2 = Tail[i2] - Head[i2]; var b3 = Tail[i3] - Head[i3]; var w1 = Vector3.Normalize(b1);
                    Quaternion By(Vector3 axis, float degrees) => Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180); Vector3 Hinge(Vector3 b, Vector3 to) => Vector3.Normalize(Vector3.Cross(Vector3.Normalize(b), to)); l.Joints[n] = i1; l.Joints[n + 1] = i2; l.Joints[n + 2] = i3;
                    var up = Vector3.Normalize(Head[Of("finger3-1", s)] - Head[wrist]); float hand = Vector3.Dot(Vector3.Cross(up, w1), o) > 0 ? -1 : 1; var side = Hinge(b1, o); var flex = Hinge(b1, Vector3.Normalize(o * 0.6f + Vector3.Cross(o, w1) * hand)); bool thumb = f == 1;
                    // The bones of the fingers run near their backs: the flesh is a row of balls beside the bone, "front" thick toward the palm's side and 4 mm at the back. The thumb is round about its bone.
                    float size = f == 5 ? 0.75f : f == 4 ? 0.93f : 1; Vector3 Front(Vector3 b) { b = Vector3.Normalize(b); return Vector3.Normalize(o - b * Vector3.Dot(o, b)); } var o1 = Front(b1); var o2 = Front(b2); var o3 = Front(b3);
                    var rest = thumb ? new[] { ease[4], ease[5], ease[6] * 0.6f, ease[6] } : new[] { 0, ease[0] + ease[3] * (f - 2), ease[1] + ease[3] * (f - 2), ease[2] + ease[3] * (f - 2) };
                    float Cost(float[] q)
                    {
                        l.Bends[n] = thumb ? By(o, hand * q[0]) * By(side, q[1]) : By(o, q[0]) * By(side, q[1]); l.Bends[n + 1] = By(thumb ? flex : Hinge(b2, o), q[2]); l.Bends[n + 2] = By(thumb ? flex : Hinge(b3, o), q[3]);
                        var q1 = turn * l.Bends[n]; var q2 = q1 * l.Bends[n + 1]; var p1 = from + Vector3.Transform(b1, q1); var p2 = p1 + Vector3.Transform(b2, q2); var p3 = p2 + Vector3.Transform(b3, q2 * l.Bends[n + 2]); float cost = 0;
                        var q3 = q2 * l.Bends[n + 2]; (Vector3 at, float r) Ball(Vector3 a, Vector3 b, Vector3 bone, Quaternion q, float t, float front) { var at = Vector3.Lerp(a, b, t); if (thumb) return (at, front); front *= size; return (at + Vector3.Transform(bone, q) * (front - 0.004f) / 2, (front + 0.004f) / 2); }
                        void Along(Vector3 a, Vector3 b, Vector3 bone, Quaternion q, float first, float last, float f0, float f1) { for (float t = first; t <= last; t += 0.25f) { var (at, r) = Ball(a, b, bone, q, t, f0 + (f1 - f0) * t); float deep = r - skin(at); if (deep > 0) cost += deep * 4000; } }
                        if (thumb) { Along(from, p1, o1, q1, 0.25f, 1, 0.0165f, 0.0125f); Along(p1, p2, o2, q2, 0, 1, 0.0140f, 0.0128f); Along(p2, p3, o3, q3, 0, 0.8f, 0.0128f, 0.0112f); }
                        else { Along(from, p1, o1, q1, 0.25f, 1, 0.0180f, 0.0160f); Along(p1, p2, o2, q2, 0, 1, 0.0158f, 0.0125f); Along(p2, p3, o3, q3, 0, 1, 0.0125f, 0.0050f); }
                        var pad = Ball(p2, p3, o3, q3, 0.5f, thumb ? 0.0120f : 0.0100f);
                        cost += MathF.Max(0, skin(pad.at) - pad.r) * (thumb ? press : 150); for (int i = 0; i < 4; i++) cost += (q[i] - rest[i]) * (q[i] - rest[i]) * (thumb ? 0.003f : i == 0 ? 0.04f : 0.004f);
                        if (thumb) { if (MathF.Abs(q[0]) > 45) cost += (MathF.Abs(q[0]) - 45) * 2; if (q[1] < -35) cost += (-35 - q[1]) * 2; if (q[1] > 50) cost += (q[1] - 50) * 2; } else if (q[1] < -22) cost += (-22 - q[1]) * 2; if (q[2] < -4) cost += (-4 - q[2]) * 2; if (q[3] < -8) cost += (-8 - q[3]) * 2; return cost;
                    }
                    // From its ease and from two others, because from one side a finger can be caught on the wrong side of a thin body.
                    float[] best = null; float least = 1e9f; foreach (var by in thumb ? new[] { (0f, 0f), (-30f, -25f), (30f, -25f), (0f, 30f) } : new[] { (0f, 0f), (0f, -25f), (0f, 25f) }) { var q = Settle(new[] { rest[0] + by.Item1, rest[1] + by.Item2, thumb ? rest[2] : MathF.Max(0, rest[2] + by.Item2), rest[3] }, Cost); float c = Cost(q); if (c < least) { least = c; best = q; } } Cost(best);
                }
            }
            Hold(s, place, along, into, thick + l.Off, elbow); for (int i = 0; i < 15; i++) bend[l.Joints[i]] = l.Bends[i]; Solve();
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

        /// <summary>
        /// Sits on a thwart, whose upper side is y = 0 here, with the feet against a bar. How the back leans ahead and turns to the right, how the head looks down and to the right,
        /// how far below the seat the floor is, and how far ahead of the hips the feet are.
        /// </summary>
        public void Sit(float lean, float right, float down, float side, float floor, float ahead, float planted = 0)
        {
            Rest(); var hip = Head[leg[0].A]; Sunk = new Vector3(0, 0.100f - hip.Y, -hip.Z); Back(lean, right); Look(down, side); Solve();
            float a = planted * MathF.PI / 180, cos = MathF.Cos(a), sin = MathF.Sin(a); Vector3 To(float x, float y, float z) => new Vector3(x * cos + z * sin, y, z * cos - x * sin);
            for (int s = 0; s < 2; s++) { int q = s == 0 ? -1 : 1; Step(s, To(q * 0.125f, Ankle(s).Y - floor + 0.030f, ahead), q * 7 + planted, -24, To(q * 0.10f, 1, 0.1f)); }
        }

        /// <summary>The right hand around the seat of the rod, the reel's foot between its fingers. The rod points along "axis", and the reel hangs on the other side of "up".</summary>
        public void Rod(Vector3 seat, Vector3 axis, Vector3 up) => Grasp(1, Seat(seat, axis, up), Right(axis, up) * 0.75f - Vector3.UnitY * 0.9f - Vector3.UnitZ * 0.2f);

        /// <summary>The left hand on the knob of the reel, which sticks out to the left of the rod. Seen from outside the arm comes down to it from the shoulder, so the hand points ahead, not up.</summary>
        public void Crank(Vector3 knob, Vector3 axis, Vector3 up) { var k = Knob(knob, axis, up); k.Into = new Vector3(0, 0.45f, -0.89f); Grasp(0, k, Right(axis, up) * -0.8f - Vector3.UnitY - Vector3.UnitZ * 0.2f); }

        static Vector3 Right(Vector3 axis, Vector3 up) => Vector3.Normalize(Vector3.Cross(up, axis));
        /// <summary>The seat of the reel, for the right hand: the palm comes from the right and a little from above, and the thumb lies along the rod.</summary>
        public static Bar Seat(Vector3 seat, Vector3 axis, Vector3 up) => new Bar { At = seat, Along = axis, Into = Vector3.Normalize(Right(axis, up) * -0.836f - up * 0.548f), Thick = 0.0125f, Lean = 46, Thumb = 1 };
        /// <summary>The knob of the reel, between the thumb of the left hand, which lies on top, and the side of the first finger. The hand goes on in the line of the forearm, so that the wrist is straight.</summary>
        public static Bar Knob(Vector3 knob, Vector3 axis, Vector3 up) => new Bar { At = knob, Along = Right(axis, up), Into = new Vector3(0, -0.35f, -0.94f), Thick = 0.009f, Lean = 50, Thumb = 2 };
        /// <summary>The end of the rod, which the left hand takes for a cast.</summary>
        public static Bar Butt(Vector3 end, Vector3 axis, Vector3 up) => new Bar { At = end, Along = axis, Into = Vector3.Normalize(Right(axis, up) * 0.9f + up * 0.2f), Thick = 0.0155f, Lean = 30, Thumb = 0 };

        /// <summary>The handle of an oar that is pushed away: the palm comes from behind and a little from above, with the thumb toward the handle's end.</summary>
        public static Bar Oar(Vector3 at, Vector3 end, Vector3 up, Vector3 ahead) => new Bar { At = at, Along = end, Into = Vector3.Normalize(ahead * 0.85f - up * 0.53f), Thick = 0.0168f, Lean = 14, Thumb = 0 };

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
            // The fish's skin: an ellipse at each place along it.
            const int cuts = 24; var cut = new (float ahead, float axis, float deep, float wide)[cuts + 1]; for (int i = 0; i <= cuts; i++) cut[i] = girth(i / (float)cuts); float first = cut[0].ahead, whole = cut[cuts].ahead - first;
            float Skin(Vector3 p)
            {
                p = (p - middle) / metres; float a = Vector3.Dot(p, ahead), q = Math.Clamp((a - first) / whole, 0, 1) * cuts; int i = Math.Min((int)q, cuts - 1); q -= i; var c = cut[i]; var d = cut[i + 1]; float beyond = MathF.Max(MathF.Max(first - a, a - first - whole), 0);
                float deep = MathF.Max(0.004f, c.deep + (d.deep - c.deep) * q), wide = MathF.Max(0.003f, c.wide + (d.wide - c.wide) * q), y = Vector3.Dot(p, back) - c.axis - (d.axis - c.axis) * q, x = Vector3.Dot(p, near); float k = MathF.Sqrt(x * x / (wide * wide) + y * y / (deep * deep)), k2 = MathF.Sqrt(x * x / (wide * wide * wide * wide) + y * y / (deep * deep * deep * deep)); float off = k2 < 1e-4f ? -MathF.Min(deep, wide) : k * (k - 1) / k2;
                return (beyond > 0 ? MathF.Sqrt(beyond * beyond + MathF.Max(0, off) * MathF.Max(0, off)) : off) * metres;
            }
            if (small)
            {
                // It lies in the open palm and on the fingers, its side toward the eyes, and nothing is before it. The other hand hangs. For others to see ("shown"), the palm tips away from the body and the fingers lie flat, so that they do not hide it.
                var under = shown ? back * 0.985f - near * 0.17f : back * 0.80f + near * 0.60f; float up = Vector3.Dot(under, back), side = Vector3.Dot(under, near), half = MathF.Sqrt(up * up * g.deep * g.deep + side * side * g.wide * g.wide) * metres; float thin = Math.Clamp((0.23f - metres) / 0.08f, 0, 1); var fingers = shown ? back * -0.17f - near * 0.985f : back * 0.60f - near * 0.80f;
                Lie((0, metres, g.deep, shown), 0, middle + ahead * (g.ahead * metres) + back * (g.axis * metres) - fingers * (shown ? 0.040f : 0.030f * thin), ahead, under, half * 0.96f, new Vector3(-0.35f, -1, 0.1f), shown ? new[] { 4f, 8, 6, 2, -24, 6, 8 } : new[] { 16 + 8 * thin, 24 + 8 * thin, 16, 3, 2 - 30 * thin, 26 - 20 * thin, 8 }, shown ? 0 : 120 * (1 - thin), Skin);
                Hang(); return;
            }
            // The palm tips toward the eyes, so that the thumb comes up on the near side.
            var into = Vector3.Normalize(back * 0.90f - near * 0.42f); var belly = middle + ahead * (g.ahead * metres) + back * ((g.axis - g.deep) * metres); float open = Math.Clamp(g.wide * metres / 0.05f, 0, 1); Lie((0, metres, g.deep, near.Z < 0), 0, belly + near * (g.wide * metres * 0.35f), ahead, into, 0.002f, new Vector3(-0.5f, -1, -0.1f), new[] { 34 - 14 * open, 44 - 14 * open, 26, 2, 8, 42, 14 }, 250, Skin);
            g = girth(0.06f); float thick = (g.deep + g.wide) * 0.5f * metres; var tail = middle + ahead * (g.ahead * metres) + back * (g.axis * metres); float shut = Math.Clamp(1 - (thick - 0.012f) / 0.035f, 0, 1); Lie((1, metres, g.deep, near.Z < 0), 1, tail, -ahead, Vector3.Normalize(back * 0.75f - near * 0.66f), thick, new Vector3(0.6f, -1, -0.1f), new[] { 30 + 28 * shut, 42 + 30 * shut, 28 + 18 * shut, 3, 14, 38, 16 + 8 * shut }, 250, Skin);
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
