using System;
using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;

namespace Fishing.View
{
    /// <summary>
    /// A rowing boat as one sees it: lapped planks over bent ribs, thwarts, oars, two rod holders, the anchor on its rope and the echo sounder. All of it is made here, from the
    /// lines of <see cref="Core.Boat"/>, so that the picture, the hole in the water and the simulation are one hull. The root stands in the middle of the boat, at the height of the water.
    /// </summary>
    public sealed partial class BoatView
    {
        public readonly Boat Of; public readonly Transform Root; readonly Transform[] oars = new Transform[2], holders = new Transform[2]; readonly Transform anchor, coil, sounder; readonly GameObject roped; readonly Mesh rope = new Mesh { name = "rope" }; readonly Shape strands = new Shape(); readonly float[] dipped = new float[2], swirl = new float[2], drip = new float[2]; readonly Material paint; readonly int slot;
        float laid = 1; Person body; float legs;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z); static Vector3 U(N3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>The turn of a boat with all its rocking.</summary>
        public static Quaternion Turn(Boat b) => Quaternion.Euler(-b.Pitch * Mathf.Rad2Deg, b.Head * Mathf.Rad2Deg, -b.Roll * Mathf.Rad2Deg);

        // ---- its shape ----

        static Mesh outside, inside, iron, oar, holder, claw, wound, box, glass; static Material wood, metal, plastic, line;
        /// <summary>The colours of the four berths: each angler knows the own boat from afar.</summary>
        static readonly Color[] colours = { new Color(0.22f, 0.36f, 0.25f), new Color(0.78f, 0.25f, 0.16f), new Color(0.22f, 0.36f, 0.56f), new Color(1.25f, 1.16f, 0.92f) };

        /// <summary>Half of a cut across the hull: points from the rail to the keel, evenly spaced along the plank, moved out of the wood by so much.</summary>
        static Vector2[] Cut(float z, int n, float out_)
        {
            const int fine = 96; float top = Boat.Rail(z), low = Boat.Keel(z); var p = new Vector2[fine + 1]; var far = new float[fine + 1]; for (int i = 0; i <= fine; i++) { float u = 1 - i / (float)fine, y = Mathf.Lerp(top, low, 1 - u * u * u); p[i] = new Vector2(i == fine ? 0 : Boat.Half(z, y), y); if (i > 0) far[i] = far[i - 1] + Vector2.Distance(p[i], p[i - 1]); }
            var q = new Vector2[n + 1]; for (int i = 0, k = 0; i <= n; i++) { float want = far[fine] * i / n; while (k < fine - 1 && far[k + 1] < want) k++; float t = Mathf.InverseLerp(far[k], far[k + 1], want); var a = p[Mathf.Max(0, k - 2)]; var b = p[Mathf.Min(fine, k + 3)]; var d = (b - a).normalized; q[i] = Vector2.Lerp(p[k], p[k + 1], t) + new Vector2(-d.y, d.x) * out_; if (q[i].x < 0) q[i].x = 0; }
            return q;
        }

        /// <summary>A triangle that is seen from the side its corners' normals point to.</summary>
        static void Face(Shape s, int a, int b, int c) { if (Vector3.Dot(Vector3.Cross(s.P[b] - s.P[a], s.P[c] - s.P[a]), s.N[a] + s.N[b] + s.N[c]) < 0) s.Tri(a, c, b); else s.Tri(a, b, c); }

        const int Strakes = 6, Fine = 4; static readonly float[] along = Places();
        static float[] Places() { var l = new List<float>(); for (int i = 0; i <= 44; i++) { float t = i / 44f; l.Add(Boat.Long * (Mathf.Lerp(t, 1 - (1 - t) * (1 - t), 0.45f) - 0.5f)); } return l.ToArray(); }

        /// <summary>The planks of both sides, each lapped over the next one below. "Out" is 1 for the painted side and -1 for the side one sees from the seat.</summary>
        static void Skin(Shape s, float off, int out_, Func<float, float, Color> colour)
        {
            const float lap = 0.0055f; var up = new float[] { 0, 0.05f, 0.34f, 0.67f, 0.97f, 1 }; int rows = up.Length, n = Strakes * Fine * 3; var cuts = Array.ConvertAll(along, z => Cut(z, n, off)); var r = new Rand(17);
            foreach (int side in new[] { -1, 1 }) for (int k = 0; k < Strakes; k++)
            {
                float u0 = (r.Pick(16) + 0.08f) / 16, v0 = r.Next(), tone = r.Range(0.88f, 1.06f); int first = s.P.Count;
                Vector3 At(int i, float w) { float f = Mathf.Clamp((k + w) / Strakes * n, 0, n); int a = Mathf.Min(n - 1, (int)f); var c = cuts[i]; var p = Vector2.Lerp(c[a], c[a + 1], f - a); var d = (c[Mathf.Min(n, a + 2)] - c[Mathf.Max(0, a - 1)]).normalized; float o = (w * 2 - 1) * lap * out_; p += new Vector2(-d.y, d.x) * o; return V(Mathf.Max(0, p.x) * side, p.y, along[i]); }
                for (int i = 0; i < along.Length; i++) for (int j = 0; j < rows; j++)
                {
                    var p = At(i, up[j]); var a = At(Mathf.Min(along.Length - 1, i + 1), up[j]) - At(Mathf.Max(0, i - 1), up[j]); var b = At(i, Mathf.Min(1, up[j] + 0.1f)) - At(i, Mathf.Max(0, up[j] - 0.1f)); var nn = Vector3.Cross(a, b).normalized; if (nn.x * side * out_ < 0 && Mathf.Abs(nn.x) > 0.05f || Mathf.Abs(nn.x) <= 0.05f && nn.y * -out_ < 0) nn = -nn;
                    // Under the lap of the plank above it is dark.
                    float shade = tone * (j == 0 && k > 0 ? 0.35f : j == 1 && k > 0 ? 0.72f : j == rows - 1 ? 0.82f : 1); s.Point(p, nn, new Vector2(u0 + 0.84f / 16 * up[j], v0 + along[i] / 2.15f)); s.C.Add(colour(p.y, up[j]) * shade);
                }
                for (int i = 0; i + 1 < along.Length; i++) for (int j = 0; j + 1 < rows; j++) { int a = first + i * rows + j; Face(s, a, a + 1, a + rows); Face(s, a + 1, a + rows + 1, a + rows); }
                // The lower edge of the plank.
                if (k == Strakes - 1) continue; first = s.P.Count; for (int i = 0; i < along.Length; i++) { var a = At(i, 1); var b = cuts[i]; int m = (k + 1) * n / Strakes; var d = (b[m + 1] - b[m - 1]).normalized; var low = b[m] - new Vector2(-d.y, d.x) * lap * out_; var nn = V(d.x * side, d.y, 0); s.Point(a, nn, new Vector2(u0, v0 + along[i] / 2.15f)); s.C.Add(colour(a.y, 1) * 0.5f); s.Point(V(Mathf.Max(0, low.x) * side, low.y, along[i]), nn, new Vector2(u0 + 0.005f, v0 + along[i] / 2.15f)); s.C.Add(colour(a.y, 1) * 0.3f); if (i > 0) { int q = s.P.Count - 4; Face(s, q, q + 1, q + 2); Face(s, q + 1, q + 3, q + 2); } }
            }
        }

        /// <summary>A beam along a path with soft edges: "across" is the way of its width at each point.</summary>
        static void Beam(Shape s, IList<Vector3> path, Func<int, Vector3> across, float wide, float thick, Rand r, Color c, float end = 1)
        {
            const int round = 12; int first = s.P.Count, n = path.Count; float u0 = r.Pick(16) / 16f, v0 = r.Next(), gone = 0;
            for (int i = 0; i < n; i++)
            {
                var dir = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized; var x = across(i); x = (x - dir * Vector3.Dot(x, dir)).normalized; var y = Vector3.Cross(dir, x); if (i > 0) gone += Vector3.Distance(path[i], path[i - 1]); float size = i == 0 || i == n - 1 ? end : 1;
                for (int j = 0; j <= round; j++) { float a = (j + 0.5f) * Mathf.PI * 2 / round, cx = Mathf.Cos(a), cy = Mathf.Sin(a), px = Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 0.42f), py = Mathf.Sign(cy) * Mathf.Pow(Mathf.Abs(cy), 0.42f); s.Point(path[i] + (x * (px * wide) + y * (py * thick)) * (size / 2), (x * (cx / wide) + y * (cy / thick)).normalized, new Vector2(u0 + (wide + thick) / 0.13f / 16 * Mathf.PingPong(j * 2f / round, 1), v0 + gone / 2.15f)); s.C.Add(c); }
            }
            int w = round + 1; for (int i = 0; i + 1 < n; i++) for (int j = 0; j < round; j++) { int a = first + i * w + j; Face(s, a, a + 1, a + w); Face(s, a + 1, a + w + 1, a + w); }
            foreach (int e in new[] { 0, n - 1 }) { var nn = (e == 0 ? path[0] - path[1] : path[e] - path[e - 1]).normalized; int m = s.Point(path[e], nn, new Vector2(u0, v0)); s.C.Add(c * 0.6f); for (int j = 0; j <= round; j++) { s.Point(s.P[first + e * w + j], nn, new Vector2(u0 + 0.01f, v0)); s.C.Add(c * 0.6f); } for (int j = 0; j < round; j++) Face(s, m, m + 1 + j, m + 2 + j); }
        }

        /// <summary>A plank across the boat, or along it, with its upper side at this height.</summary>
        static void Across(Shape s, float z, float wide, float top, float gap, Rand r, Color c) { float len = 2 * (Mathf.Min(Boat.Half(z - wide / 2, top - 0.028f), Boat.Half(z + wide / 2, top - 0.028f)) - gap); s.Board(V(0, top - 0.014f, z), Quaternion.identity, len, wide, 0.028f, r, c * r.Range(0.9f, 1.08f), false, 0.0008f); }

        static void Build()
        {
            var r = new Rand(23); var honey = new Color(1.16f, 0.78f, 0.45f); var dark = new Color(0.78f, 0.49f, 0.27f); Vector3 Rail(int side, float z, float in_ = 0, float up = 0) => V(side * Mathf.Max(0, Boat.Half(z) - in_), Boat.Rail(z) + up, z);

            // Painted: the planks, the outside of the transom, and the red below the water that keeps weed away.
            var s = new Shape(); Color Coat(float y, float w) => Color.Lerp(new Color(0.55f, 0.34f, 0.28f), Color.white, M.Smooth(-0.004f, 0.004f, y - 0.022f)) * (1 - 0.35f * M.Bell(y, 0.035f, 0.05f)); Skin(s, 0.007f, 1, Coat); Transom(s, -Boat.Long / 2, -1, Coat); outside = s.Make("hull", true);

            // Varnished: everything one sees from the seat.
            s = new Shape(); Skin(s, -0.007f, -1, (y, w) => honey * Mathf.Lerp(0.55f, 0.95f, M.Smooth(-0.14f, 0.25f, y))); Transom(s, -Boat.Long / 2 + 0.03f, 1, (y, w) => honey * 0.85f);
            foreach (int side in new[] { -1, 1 })
            {
                var path = new List<Vector3>(); foreach (float z in along) path.Add(Rail(side, z, 0.004f, 0.006f)); Beam(s, path, i => V(side, 0, -side * Slope(along[i], z => Boat.Half(z))), 0.050f, 0.030f, r, dark * 1.05f);
                path = new List<Vector3>(); for (int i = 0; i <= 26; i++) { float z = Mathf.Lerp(-1.90f, 1.45f, i / 26f); path.Add(V(side * (Boat.Half(z, 0.128f) - 0.030f), 0.128f, z)); } Beam(s, path, i => V(0, 1, 0), 0.050f, 0.018f, r, dark);
                // The block that carries the oar's lock.
                float pin = Boat.Pin.Z; path = new List<Vector3> { Rail(side, pin - 0.13f, 0.006f, 0.022f), Rail(side, pin - 0.09f, 0.006f, 0.034f), Rail(side, pin + 0.09f, 0.006f, 0.034f), Rail(side, pin + 0.13f, 0.006f, 0.022f) }; Beam(s, path, i => V(side, 0, 0), 0.052f, 0.034f, r, dark * 0.9f, 0.7f);
            }
            for (float z = -1.62f; z < 1.45f; z += 0.34f) { var path = new List<Vector3>(); var c = Cut(z, 14, -0.019f); for (int i = 0; i <= 14; i++) path.Add(V(-c[i].x, c[i].y - (i == 0 ? 0.02f : 0), z)); for (int i = 13; i >= 0; i--) path.Add(V(c[i].x, c[i].y - (i == 0 ? 0.02f : 0), z)); Beam(s, path, i => V(0, 0, 1), 0.026f, 0.013f, r, dark * r.Range(0.75f, 0.9f)); }
            { var path = new List<Vector3>(); for (int i = 0; i <= 20; i++) { float z = Mathf.Lerp(-1.9f, 1.6f, i / 20f); path.Add(V(0, Boat.Keel(z) + 0.030f, z)); } Beam(s, path, i => V(1, 0, 0), 0.085f, 0.022f, r, dark * 0.7f); }
            // Bottom boards, on which one stands.
            var lengthwise = Quaternion.Euler(0, -90, 0); for (int i = -2; i <= 2; i++) { float from = -1.45f + 0.05f * Mathf.Abs(i), to = 1.22f - 0.06f * Mathf.Abs(i), edge = Mathf.Abs(i) * 0.096f + 0.052f; while (Boat.Half(from, -0.119f) < edge) from += 0.01f; while (Boat.Half(to, -0.119f) < edge) to -= 0.01f; s.Board(V(i * 0.096f, -0.108f, (from + to) / 2), lengthwise, to - from, 0.089f, 0.018f, r, honey * r.Range(0.55f, 0.68f), false, 0.001f); }
            // Three thwarts, and a bar to brace the feet against.
            foreach (float z in new[] { -0.215f, -0.065f }) Across(s, z, 0.146f, Boat.Seat.Y, 0.012f, r, honey); foreach (float z in new[] { -1.60f, -1.455f, -1.31f }) Across(s, z, 0.140f, 0.185f, 0.012f, r, honey); foreach (float z in new[] { 1.07f, 1.205f }) Across(s, z, 0.130f, 0.195f, 0.012f, r, honey);
            { float z = 0.74f, half = Boat.Half(z + 0.03f, -0.065f) - 0.004f; Beam(s, new[] { V(-half, -0.035f, z), V(half, -0.035f, z) }, i => V(0, 0.8f, -0.6f), 0.060f, 0.024f, r, dark); foreach (float x in new[] { 0f }) Beam(s, new[] { V(x, -0.12f, -0.14f), V(x, 0.143f, -0.14f) }, i => V(1, 0, 0), 0.05f, 0.03f, r, dark); }
            // A small deck closes the bow, and the stem stands up before it.
            for (int i = 0; i < 4; i++) { float z = 1.555f + i * 0.095f; float half = Boat.Half(z + 0.045f) - 0.012f; if (half > 0.02f) s.Board(V(0, Boat.Rail(z) - 0.014f, z), Quaternion.Euler(-2, 0, 0), half * 2, 0.092f, 0.016f, r, honey * 0.95f, false, 0.0005f); }
            { var path = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float z = Mathf.Lerp(-1.93f, 1.95f, Mathf.Pow(i / 24f, 0.8f)); path.Add(V(0, Boat.Keel(z) - 0.012f, z + 0.006f)); } path.Add(V(0, Boat.Rail(1.95f) - 0.02f, 1.958f)); path.Add(V(0, Boat.Rail(1.95f) + 0.055f, 1.962f)); Beam(s, path, i => V(1, 0, 0), 0.036f, 0.055f, r, dark * 0.75f); }
            // The transom's cap, and a notch in it for an oar.
            { float z = -Boat.Long / 2 + 0.012f, half = Boat.Half(z) - 0.012f, top = Boat.Rail(z); var path = new List<Vector3>(); for (int i = 0; i <= 16; i++) { float x = Mathf.Lerp(-half, half, i / 16f); path.Add(V(x, top + 0.012f - 0.035f * Mathf.Exp(-x * x / 0.0022f), z)); } Beam(s, path, i => V(0, 0, 1), 0.052f, 0.024f, r, dark); }
            inside = s.Make("boards", true);

            // Iron: the locks on their pins, the ring and the cleat at the bow.
            s = new Shape(); foreach (int side in new[] { -1, 1 })
            {
                var pin = V(Boat.Pin.X * side, Boat.Pin.Y, Boat.Pin.Z); var arc = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 14; i++) { float a = Mathf.Lerp(-3.55f, 0.41f, i / 14f); arc.Add(pin + V(0, Mathf.Sin(a) * 0.034f, Mathf.Cos(a) * 0.034f)); w.Add(i == 0 || i == 14 ? 0.0055f : 0.0068f); } s.Tube(arc, w, 8, 1, 1, true); s.Tube(new[] { pin + V(0, -0.034f, 0), pin + V(0, -0.075f, 0) }, new[] { 0.0075f, 0.0085f }, 8, 1, 1, true);
            }
            { var c = V(Boat.Cleat.X, Boat.Cleat.Y + 0.016f, Boat.Cleat.Z); s.Tube(new[] { c + V(0, 0.026f, -0.07f), c + V(0, 0.022f, -0.045f), c + V(0, 0.022f, 0.045f), c + V(0, 0.026f, 0.07f) }, new[] { 0.005f, 0.0085f, 0.0085f, 0.005f }, 8, 1, 1, true); foreach (float z in new[] { -0.022f, 0.022f }) s.Tube(new[] { c + V(0, 0.022f, z), c + V(0, -0.02f, z) }, new[] { 0.007f, 0.010f }, 8, 1, 1, true); } iron = s.Make("iron", true);

            Oar(); Tackle(); wood = Art.Boards(0.62f); wood.SetFloat("_Dry", 1); metal = Art.Plain(new Color(0.30f, 0.30f, 0.31f), 0.42f); metal.SetFloat("_Metal", 0.35f); plastic = Art.Plain(new Color(0.135f, 0.138f, 0.143f), 0.50f); line = Art.Boards(0.95f);
        }
        static float Slope(float z, Func<float, float> f) => (f(Mathf.Min(1.94f, z + 0.03f)) - f(Mathf.Max(-1.94f, z - 0.03f))) / 0.06f;

        /// <summary>The board that closes the stern.</summary>
        static void Transom(Shape s, float z, int way, Func<float, float, Color> colour)
        {
            const int n = 24; var c = Cut(z, n, way < 0 ? 0.008f : -0.004f); int first = s.P.Count; for (int i = 0; i <= n; i++) for (int j = 0; j <= 4; j++) { float x = c[i].x * (j / 2f - 1); s.Point(V(x, c[i].y, z), V(0, 0, way), new Vector2((c[i].y + 0.2f) / 0.14f / 16, x / 2.15f + 0.3f)); s.C.Add(colour(c[i].y, 0.5f)); }
            for (int i = 0; i < n; i++) for (int j = 0; j < 4; j++) { int a = first + i * 5 + j; Face(s, a, a + 1, a + 5); Face(s, a + 1, a + 6, a + 5); }
        }

        /// <summary>An oar along z, from the end of its handle to the tip of its blade. The blade stands upright.</summary>
        static void Oar()
        {
            var s = new Shape(); const int round = 14; float all = Boat.Inside + Boat.Outside; var knots = new (float z, float a, float b)[] { (0, 0.010f, 0.010f), (0.004f, 0.0155f, 0.0155f), (0.03f, 0.0172f, 0.0172f), (0.10f, 0.0160f, 0.0160f), (0.155f, 0.0172f, 0.0172f), (0.19f, 0.0225f, 0.0225f), (0.40f, 0.0240f, 0.0240f), (1.2f, 0.0225f, 0.0225f), (1.58f, 0.0190f, 0.0190f), (1.66f, 0.027f, 0.0175f), (1.76f, 0.050f, 0.0150f), (1.90f, 0.064f, 0.0110f), (2.10f, 0.069f, 0.0075f), (2.215f, 0.068f, 0.0060f), (2.243f, 0.060f, 0.0050f), (all, 0.030f, 0.0030f) };
            // The blade is thin, with a ridge where the shaft runs out in it.
            float gone = 0; for (int i = 0; i < knots.Length; i++) { var (z, a, b) = knots[i]; if (i > 0) gone = z; for (int j = 0; j <= round; j++) { float q = j * Mathf.PI * 2 / round, x = Mathf.Cos(q), y = Mathf.Sin(q), flat = M.Smooth(1.62f, 1.9f, z), thin = b * Mathf.Lerp(x, Mathf.Sign(x) * (0.45f * Mathf.Abs(x) + 0.95f * Mathf.Pow(Mathf.Abs(x), 7)) , flat); s.Point(V(thin, y * a, z), V(x / b, y / a, 0).normalized, new Vector2(0.02f + j * 0.05f / round, gone / 2.15f)); var tone = z > 1.93f ? new Color(1.35f, 1.20f, 0.88f) : new Color(1.18f, 0.80f, 0.46f); s.C.Add(tone * (z < 0.16f ? 0.72f : 1)); } }
            for (int i = 0; i + 1 < knots.Length; i++) for (int j = 0; j < round; j++) { int a = i * (round + 1) + j; Face(s, a, a + 1, a + round + 1); Face(s, a + 1, a + round + 2, a + round + 1); }
            // Both ends are closed; the end of the handle shows its grain.
            foreach (int i in new[] { 0, knots.Length - 1 }) { var (z, a, b) = knots[i]; int c = s.P.Count; var way = V(0, 0, i == 0 ? -1 : 1); for (int j = 0; j <= round; j++) { float q = j * Mathf.PI * 2 / round; bool centre = j == round; s.Point(centre ? V(0, 0, z) : V(Mathf.Cos(q) * b, Mathf.Sin(q) * a, z), way, new Vector2(0.3f + (centre ? 0 : 0.01f * Mathf.Cos(q)), 0.3f + (centre ? 0 : 0.01f * Mathf.Sin(q)))); s.C.Add(new Color(1.05f, 0.80f, 0.52f) * 0.8f); } for (int j = 0; j < round; j++) { int u = c + j, v = c + (j + 1) % round; if (i == 0) Face(s, c + round, v, u); else Face(s, c + round, u, v); } }
            // Leather where it lies in the lock, and a ring that keeps it from sliding out.
            int first = s.P.Count; s.Tube(new[] { V(0, 0, Boat.Inside - 0.12f), V(0, 0, Boat.Inside - 0.118f), V(0, 0, Boat.Inside + 0.12f), V(0, 0, Boat.Inside + 0.122f) }, new[] { 0.0235f, 0.0268f, 0.0262f, 0.023f }, 14, 0.06f, 0.5f, true); s.Tube(new[] { V(0, 0, Boat.Inside - 0.075f), V(0, 0, Boat.Inside - 0.070f), V(0, 0, Boat.Inside - 0.052f), V(0, 0, Boat.Inside - 0.047f) }, new[] { 0.027f, 0.035f, 0.035f, 0.027f }, 14, 0.06f, 0.5f, true); s.Paint(first, (p, n) => new Color(0.42f, 0.21f, 0.10f)); oar = s.Make("oar", true);
        }

        /// <summary>The rod holder, the anchor, its coiled rope, and the echo sounder.</summary>
        static void Tackle()
        {
            var s = new Shape(); s.Tube(new[] { V(0, 0, -0.40f), V(0, 0, -0.395f), V(0, 0, -0.13f), V(0, 0, -0.105f), V(0, 0, -0.10f) }, new[] { 0.019f, 0.0225f, 0.0225f, 0.027f, 0.024f }, 16, 1, 1, true); s.Tube(new[] { V(0, -0.015f, -0.27f), V(0, -0.045f, -0.27f) }, new[] { 0.013f, 0.013f }, 10, 1, 1, true); holder = s.Make("holder", true);
            // A folding anchor of four arms.
            s = new Shape(); s.Tube(new[] { V(0, 0, 0), V(0, -0.34f, 0) }, new[] { 0.0085f, 0.0105f }, 10, 1, 1, true); { var ring = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 14; i++) { float a = i * Mathf.PI / 7; ring.Add(V(Mathf.Cos(a) * 0.022f, 0.02f + Mathf.Sin(a) * 0.022f, 0)); w.Add(0.0045f); } s.Tube(ring, w, 7); }
            for (int k = 0; k < 4; k++) { var turn = Quaternion.Euler(0, 90 * k + 45, 0); s.Tube(new[] { turn * V(0.008f, -0.335f, 0), turn * V(0.07f, -0.330f, 0), turn * V(0.125f, -0.285f, 0), turn * V(0.150f, -0.225f, 0), turn * V(0.152f, -0.195f, 0) }, new[] { 0.0095f, 0.0085f, 0.0085f, 0.0110f, 0.0025f }, 8, 1, 1, true); } s.Tube(new[] { V(0, -0.320f, 0), V(0, -0.325f, 0), V(0, -0.350f, 0), V(0, -0.355f, 0) }, new[] { 0.012f, 0.018f, 0.018f, 0.011f }, 12, 1, 1, true); claw = s.Make("anchor", true);
            s = new Shape(); { var turns = new List<Vector3>(); var w = new List<float>(); var dice = new Rand(6); for (int i = 0; i <= 200; i++) { float a = i * 0.25f, far = 0.080f + 0.010f * Mathf.Sin(a * 0.37f) + 0.014f * Mathf.PingPong(i / 25f, 1); turns.Add(V(Mathf.Cos(a) * far * 1.15f, 0.007f + 0.0135f * (i / 50) + 0.003f * Mathf.Sin(a * 1.7f), Mathf.Sin(a) * far)); w.Add(0.0062f); } s.Tube(turns, w, 6, 0.05f, 3, true); s.Paint(0, (p, n) => hemp * (0.6f + 0.4f * Mathf.Clamp01(p.y / 0.05f + 0.3f))); } wound = s.Make("coil", true);
            s = new Shape(); s.Box(V(0, 0, 0), V(0.180f, 0.128f, 0.036f), Quaternion.identity); s.Box(V(0, 0, 0.004f), V(0.196f, 0.142f, 0.022f), Quaternion.identity); s.Tube(new[] { V(0, -0.06f, 0.01f), V(0, -0.115f, 0.03f) }, new[] { 0.010f, 0.016f }, 10, 1, 1, true); for (int i = 0; i < 4; i++) s.Tube(new[] { V(-0.078f, 0.040f - i * 0.026f, -0.018f), V(-0.078f, 0.040f - i * 0.026f, -0.0215f) }, new[] { 0.0075f, 0.0065f }, 10, 1, 1, true); box = s.Make("sounder", true);
            s = new Shape(); s.Quad(V(-0.062f, -0.054f, -0.0188f), V(0.082f, -0.054f, -0.0188f), V(0.082f, 0.054f, -0.0188f), V(-0.062f, 0.054f, -0.0188f), Vector3.back, Vector2.zero, Vector2.one); glass = s.Make("glass", true);
        }
        static readonly Color hemp = new Color(1.25f, 1.02f, 0.66f);

        public BoatView(Boat boat, int wake)
        {
            Of = boat; slot = wake; if (boat.Tube) { Root = Ring(); return; } if (outside == null) Build(); Root = new GameObject("boat").transform; paint = Art.Boards(0.50f); Paint(); Landscape.Still("hull", outside, paint, Root); Landscape.Still("boards", inside, wood, Root); Landscape.Still("iron", iron, metal, Root);
            for (int i = 0; i < 2; i++) { oars[i] = Landscape.Still("oar", oar, wood, Root).transform; holders[i] = Landscape.Still("holder", holder, plastic, Root).transform; }
            anchor = Landscape.Still("anchor", claw, metal, Root).transform; coil = Landscape.Still("coil", wound, line, Root).transform; coil.localPosition = V(-0.17f, 0.196f, 1.14f); sounder = Landscape.Still("sounder", box, plastic, Root).transform; sounder.localPosition = V(-0.475f, 0.535f, 0.90f); sounder.localRotation = Quaternion.LookRotation(sounder.localPosition - V(0, 0.95f, -0.14f)); rope.MarkDynamic(); roped = Landscape.Still("rope", rope, line, null, false); sounder.gameObject.SetActive(false);
        }
        int painted = -1; void Paint() { if (painted == Of.Number) return; painted = Of.Number; paint.SetColor("_Tint", colours[painted & 3]); }

        public void Gone() { UnityEngine.Object.Destroy(Root.gameObject); UnityEngine.Object.Destroy(roped); UnityEngine.Object.Destroy(rope); UnityEngine.Object.Destroy(paint); }

        // ---- the rod in its holder ----

        /// <summary>Where a rod that stands in the holder of one side is gripped, in the boat's space.</summary>
        public static Vector3 Holder(int side) => V(side * (Boat.Half(HolderAt) + 0.015f), Boat.Rail(HolderAt) + 0.26f, HolderAt); const float HolderAt = -0.52f;
        /// <summary>The way of a rod that is out of the way while its owner rows: up and back.</summary>
        public static readonly Quaternion Stowed = Quaternion.Euler(-48, 163, 0);
        /// <summary>The rod in a holder: which side, and its turn in the boat's space. The empty one stands as it was left.</summary>
        public int Holds = -1; public Quaternion Held = Stowed;

        // ---- the oars ----

        /// <summary>The middle of a hand on an oar, and the way to the handle's end, on the lake.</summary>
        public (Vector3 at, Vector3 end) Grip(int side) { var o = oars[side]; return (o.TransformPoint(V(0, 0, 0.082f)), -o.forward); }

        void Row(int i)
        {
            var (h, t) = Of.Oar(i); int side = i == 0 ? -1 : 1; float e = Mathf.SmoothStep(0, 1, laid), up = 0.34f * Mathf.Sin(Mathf.PI * e); var a = Vector3.Lerp(U(h), V(side * 0.455f, 0.213f, 0.50f), e) + Vector3.up * (up * 0.45f); var b = Vector3.Lerp(U(t), V(side * 0.385f, 0.215f, -1.70f), e) + Vector3.up * up;
            // In the pull the blade stands upright; on the way back it lies flat over the water.
            float flat = Mathf.Lerp(78 * (1 - M.Smooth(0, 0.5f, Of.Dip[i])), 90, e); oars[i].localPosition = a; oars[i].localRotation = Quaternion.LookRotation(b - a) * Quaternion.Euler(0, 0, side * flat);
        }

        // ---- each frame ----

        /// <summary>Puts everything where the simulation has it, and lets the water know. "Spray" throws drops: where, how many, how fast.</summary>
        public void Show(float dt, bool atOars, WaterView water, Sound sound, Camera eye, Action<Vector3, int, float> spray)
        {
            if (Of.Tube) { Float(dt, water, sound); return; } Paint(); Root.SetPositionAndRotation(V(Of.At.X, Of.Heave, Of.At.Y), Turn(Of)); laid = Mathf.MoveTowards(laid, atOars ? 0 : 1, dt / 0.6f); Row(0); Row(1); bool near = Vector3.Distance(eye.transform.position, Root.position) < 70; water.Hull(Of);
            for (int i = 0; i < 2; i++) { int side = i * 2 - 1; var turn = Holds == i ? Held : Quaternion.Euler(-48, side * 163, 0); holders[i].localPosition = Holder(side); holders[i].localRotation = turn; }
            float speed = Of.Speed.Length(); if (dt > 0 && Of.Lies != Berth.Afloat) speed = 0; var bow = U(Of.Out(new N3(0, 0, 1.50f))); bow.y = 0; water.Wake(bow, Of.Lies == Berth.Afloat ? Mathf.Clamp01(speed / 1.25f) * 2.3f : 0, slot);
            if (near && laid < 0.5f) Strokes(dt, water, sound, spray); Ropes(near, eye);
        }

        void Strokes(float dt, WaterView water, Sound sound, Action<Vector3, int, float> spray)
        {
            for (int i = 0; i < 2; i++)
            {
                float dip = Of.Dip[i], was = dipped[i]; dipped[i] = dip; var at = U(Of.Blade(i)) - oars[i].forward * 0.25f; at.y = 0;
                if (dip > 0.35f && was <= 0.35f) { water.Ring(at, 0.62f); spray(at + Vector3.up * 0.02f, 9, 0.8f); sound.Blade(at, 0.42f); if (i == 0) sound.Lock(U(Of.Out(Boat.Pin)), 0.16f); }
                if (dip < 0.45f && was >= 0.45f) { water.Ring(at, 0.5f); spray(at + Vector3.up * 0.05f, 12, 1.0f); sound.Blade(at, 0.22f); drip[i] = 0.75f; }
                // An eddy stands behind the blade in the pull, and drops fall from it on the way back.
                if (dip > 0.5f && (swirl[i] -= dt) < 0) { swirl[i] = 0.22f; water.Ring(at, 0.26f); } if (drip[i] > 0) { drip[i] -= dt; if ((swirl[i] -= dt) < 0) { swirl[i] = 0.13f; water.Ring(at, 0.09f); spray(U(Of.Blade(i)), 1, 0.1f); } }
            }
        }

        // ---- ropes ----

        void Strand(Vector3 a, Vector3 b, float slack, float thick, float floor)
        {
            const int n = 12; int first = strands.P.Count; float span = Vector3.Distance(a, b), deep = Mathf.Min(span * 0.5f, Mathf.Sqrt(0.375f * span * Mathf.Max(0, slack))); var path = new Vector3[n + 1]; var w = new float[n + 1];
            for (int i = 0; i <= n; i++) { float q = i / (float)n; var v = Vector3.Lerp(a, b, q) + Vector3.down * (4 * q * (1 - q) * deep); if (v.y < floor) v.y = floor; path[i] = v; w[i] = thick; } strands.Tube(path, w, 6, 0.05f, 3); strands.Paint(first, (p, n2) => hemp * (p.y < 0.01f ? 0.55f : 1));
        }

        void Ropes(bool near, Camera eye)
        {
            bool up = Of.Anchor == Anchor.Up; if (anchor.gameObject.activeSelf != near) anchor.gameObject.SetActive(near); coil.localScale = up ? Vector3.one : V(0.92f, 0.45f, 0.92f);
            if (up) { anchor.localPosition = V(0.02f, 0.222f, 1.10f); anchor.localRotation = Quaternion.Euler(0, 24, 84); } else anchor.SetPositionAndRotation(U(Of.AnchorAt) + Vector3.up * (Of.Bites ? 0.12f : 0), Quaternion.Euler(Of.Bites ? 62 : 0, Of.Head * Mathf.Rad2Deg, 0));
            bool shows = near && (!up || Of.Lies == Berth.Moored); if (roped.activeSelf != shows) roped.SetActive(shows); if (!shows) return; strands.P.Clear(); strands.N.Clear(); strands.U.Clear(); strands.T.Clear(); strands.C.Clear(); var bow = U(Of.Out(Boat.Cleat)) + Vector3.up * 0.035f;
            if (!up) { var stem = U(Of.Out(new N3(0, Boat.Rail(1.93f) + 0.022f, 1.93f))); Strand(bow, stem, 0, 0.0062f, -99); var end = U(Of.AnchorAt); Strand(stem, end, Of.Anchor == Anchor.Down && Of.Bites ? Of.Rope - Vector3.Distance(stem, end) : 0, 0.0062f, -Lake.Depth(end.x, end.z) + 0.01f); }
            else { Moored(bow, 0.05f); Moored(U(Of.Out(new N3((Of.Number % 2 == 0 ? 1 : -1) * (Boat.Half(-1.9f) - 0.03f), Boat.Rail(-1.9f) + 0.02f, -1.9f))), 0.03f); }
            rope.Clear(); rope.SetVertices(strands.P); rope.SetNormals(strands.N); rope.SetUVs(0, strands.U); rope.SetColors(strands.C); rope.SetTriangles(strands.T, 0); rope.RecalculateTangents(); rope.RecalculateBounds();
        }

        /// <summary>From the boat to the nearest post of the dock, and twice around it.</summary>
        void Moored(Vector3 from, float slack)
        {
            var d = V(Lake.DockDir.X, 0, Lake.DockDir.Y); var side = V(Lake.DockDir.Y, 0, -Lake.DockDir.X); var start = V(Lake.DockStart.X, 0, Lake.DockStart.Y); float a = Vector3.Dot(from - start, d), across = Vector3.Dot(from - start, side) > 0 ? 1 : -1; a = 0.73f + 2.86f * Mathf.Clamp(Mathf.Round((a - 0.73f) / 2.86f), 0, 5); var post = start + d * a + side * (across * (Lake.DockWidth / 2 + 0.07f)) + Vector3.up * (Lake.DockHeight - 0.10f);
            var flat = from - post; flat.y = 0; flat = flat.normalized; Strand(from, post + flat * 0.108f, slack, 0.0075f, 0.01f); var loop = new Vector3[25]; var w = new float[25]; for (int i = 0; i <= 24; i++) { float q = i * Mathf.PI / 6; loop[i] = post + Quaternion.Euler(0, q * Mathf.Rad2Deg, 0) * flat * 0.107f + Vector3.up * (0.0006f * i); w[i] = 0.0075f; } int first = strands.P.Count; strands.Tube(loop, w, 6, 0.05f, 3); strands.Paint(first, (p, n) => hemp * 0.9f);
        }

        // ---- who sits in it ----

        /// <summary>The legs turn to the stern when somebody looks back for long, and else stay toward the bow. Gives the way they point, from the bow to the right, and the rest that the back has to turn.</summary>
        public static (float legs, float back, float feet, float reach) Seated(ref float legs, float yaw, float dt)
        {
            float back = Mathf.Abs(Mathf.DeltaAngle(0, legs)) > 90 ? 180 : 0; if (Mathf.Abs(Mathf.DeltaAngle(back, yaw)) > 112) back = 180 - back; float want = back + Mathf.Clamp(Mathf.DeltaAngle(back, yaw), -34, 34) * 0.6f; legs = Mathf.LerpAngle(legs, want, 1 - Mathf.Exp(-dt * 5)); legs = Mathf.DeltaAngle(0, legs);
            // The feet stay on their boards while the hips turn, and are drawn in as far as the planks want it.
            float feet = 180 * M.Smooth(24, 156, Mathf.Abs(legs)) * Mathf.Sign(legs), reach = 0.74f; while (reach > 0.30f && !Fits(feet, reach)) reach -= 0.02f; return (legs, Mathf.Clamp(Mathf.DeltaAngle(legs, yaw), -62, 62), Mathf.DeltaAngle(legs, feet), reach);
        }
        static bool Fits(float way, float reach)
        {
            for (int q = -1; q <= 1; q += 2) foreach (float far in new[] { 0, 0.20f }) { var p = Quaternion.Euler(0, way, 0) * V(q * (0.125f + far * 0.12f), 0, reach + far); float z = p.z + Boat.Seat.Z; if (Mathf.Abs(p.x) + 0.045f > Boat.Half(z, -0.06f)) return false; }
            return true;
        }

        /// <summary>The angler's own body, seen when one looks down: the legs and the belly. The arms are those of <see cref="RodView"/>.</summary>
        public void Sit(bool on, float yaw, float lean, float dt, Vector3 eye)
        {
            if (!on) { if (body != null) body.Seen = false; return; } if (body == null) { body = new Person("tom", Root); body.Headless(); body.Layer(WaterView.HandLayer); } body.Seen = true; float rel = Mathf.DeltaAngle(Of.Head * Mathf.Rad2Deg, yaw); var (hips, back, feet, reach) = Seated(ref legs, rel, dt); if (Of.Tube) { hips = Mathf.Clamp(rel, -50, 50); back = Mathf.Clamp(rel - hips, -62, 62); feet = 0; }
            body.Root.localPosition = U(Of.Sits) - V(0, 0, 0.02f); body.Root.localRotation = Quaternion.Euler(0, hips, 0); body.Bones.Sit(lean, back, 0, 0, Of.Tube ? 0.52f : 0.268f, Of.Tube ? 0.24f : reach, feet); body.Show();
        }

        /// <summary>The picture on the echo sounder, or nothing where there is none.</summary>
        public void Sounds(Texture picture) { if (Of.Tube) return; bool on = picture != null; if (sounder.gameObject.activeSelf != on) sounder.gameObject.SetActive(on); if (!on || screen != null) return; var m = Art.Thing((Texture2D)picture, null, 0.25f); m.SetFloat("_Vary", 0); m.SetColor("_Glow", new Color(0.9f, 0.9f, 0.9f)); screen = Landscape.Still("glass", glass, m, sounder, false); }
        GameObject screen;
    }
}
