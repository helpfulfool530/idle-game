using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Fishing.Core;

/// <summary>What must hold for the player's arms in every hold and at every joint. The bones are those of BodyParts3D, "BodyParts3D, © The Database Center for Life Science licensed under CC Attribution 4.0 International".</summary>
static partial class Anatomy
{
    // ---- the bones, and what they are compared with ----

    sealed class Real { public string Name; public int By; public Vector3[] At; }
    static Real[] Bony(Arms.Model m)
    {
        var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(Root, "Tools/check/bones.bytes")))); string Word() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); r.ReadInt32(); var o = new Real[r.ReadInt32()];
        for (int i = 0; i < o.Length; i++) { var b = o[i] = new Real { Name = Word(), By = m.B(Word()) }; b.At = new Vector3[r.ReadInt32()]; for (int k = 0; k < b.At.Length; k++) b.At[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); } return o;
    }
    /// <summary>From joint to joint, in mm: measured on the bones of BodyParts3D, brought to the size of a man of middle height (ANSUR II: hand 193 mm).</summary>
    static readonly (string from, string to, float mm)[] Segments = { ("mc1", "pp1", 41.3f), ("pp1", "dp1", 34.3f), ("dp1", null, 28.7f), ("pp2", "mp2", 44.3f), ("mp2", "dp2", 26.1f), ("dp2", null, 22.7f), ("pp3", "mp3", 48.7f), ("mp3", "dp3", 31.8f), ("dp3", null, 22.4f), ("pp4", "mp4", 45.8f), ("mp4", "dp4", 31.9f), ("dp4", null, 19.2f), ("pp5", "mp5", 37.7f), ("mp5", "dp5", 23.8f), ("dp5", null, 18.9f), ("ulna", "hand", 274.3f), ("humerus", "ulna", 294.6f) };
    /// <summary>Lengths of whole bones on X-rays of 66 adults, with their spread (Buryanov and Kotiuk 2010, International Journal of Morphology 28(3), table I).</summary>
    static readonly (string bone, float mm, float spread)[] XRay = { ("mc1", 46.22f, 3.94f), ("mc2", 68.12f, 6.27f), ("mc3", 64.60f, 5.38f), ("mc4", 58.00f, 5.06f), ("mc5", 53.69f, 4.36f), ("pp1", 31.57f, 3.13f), ("pp2", 39.78f, 4.94f), ("pp3", 44.63f, 3.81f), ("pp4", 41.37f, 3.87f), ("pp5", 32.74f, 2.77f), ("mp2", 22.38f, 2.51f), ("mp3", 26.33f, 3.00f), ("mp4", 25.65f, 3.29f), ("mp5", 18.11f, 2.54f), ("dp1", 21.67f, 1.60f), ("dp2", 15.82f, 2.26f), ("dp3", 17.40f, 1.85f), ("dp4", 17.30f, 2.22f), ("dp5", 15.96f, 2.45f) };
    static float Long(Vector3[] p) { Vector3 a = p[0], b; float d = 0; for (int k = 0; k < 4; k++) { b = p.OrderByDescending(q => Vector3.DistanceSquared(q, a)).First(); d = Vector3.Distance(a, b); a = b; } return d * 1000; }

    // ---- the skin as a body: how deep a place lies under it ----

    sealed class Hide
    {
        readonly Vector3[] p, n; readonly int[][] near; readonly Dictionary<(int, int, int), List<int>> grid = new Dictionary<(int, int, int), List<int>>(); const float C = 0.006f; readonly int[] tri;
        public Hide(Vector3[] skin, int[] triangles, int[][] around)
        {
            p = skin; tri = triangles; near = around; n = new Vector3[p.Length]; for (int i = 0; i < tri.Length; i += 3) { var c = Vector3.Cross(p[tri[i + 1]] - p[tri[i]], p[tri[i + 2]] - p[tri[i]]); n[tri[i]] += c; n[tri[i + 1]] += c; n[tri[i + 2]] += c; }
            for (int i = 0; i < p.Length; i++) { var k = Cell(p[i]); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); }
        }
        static (int, int, int) Cell(Vector3 v) => ((int)MathF.Floor(v.X / C), (int)MathF.Floor(v.Y / C), (int)MathF.Floor(v.Z / C));
        /// <summary>The way to the nearest place of the skin, in metres: more than 0 under it, less outside. Far inside it is only "far".</summary>
        public float Depth(Vector3 q)
        {
            var (x, y, z) = Cell(q); int best = -1; float d = 1e9f; for (int r = 1; r <= 3 && (best < 0 || d > (r - 1) * C * (r - 1) * C); r++) for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) for (int k = -r; k <= r; k++) { if (r > 1 && Math.Max(Math.Abs(i), Math.Max(Math.Abs(j), Math.Abs(k))) < r) continue; if (grid.TryGetValue((x + i, y + j, z + k), out var l)) foreach (int a in l) { float e = Vector3.DistanceSquared(q, p[a]); if (e < d) { d = e; best = a; } } }
            if (best < 0) return 0.02f; float least = MathF.Sqrt(d); Vector3 on = p[best]; foreach (int t in near[best]) { var c = Nearest(q, p[tri[t]], p[tri[t + 1]], p[tri[t + 2]]); float e = Vector3.Distance(c, q); if (e < least) { least = e; on = c; } }
            return Vector3.Dot(on - q, n[best]) >= 0 || Within(q) ? least : -least;
        }
        /// <summary>Whether the skin goes all around a place, however it is folded: the sum of the angles under which its triangles are seen from there.</summary>
        bool Within(Vector3 q) { double sum = 0; for (int i = 0; i < tri.Length; i += 3) { Vector3 a = p[tri[i]] - q, b = p[tri[i + 1]] - q, c = p[tri[i + 2]] - q; float x = a.Length(), y = b.Length(), z = c.Length(); sum += Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), x * y * z + Vector3.Dot(a, b) * z + Vector3.Dot(b, c) * x + Vector3.Dot(c, a) * y); } return sum > Math.PI; }
        static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a; var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b; float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
            var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c; float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6)); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6)); float k = 1 / (va + vb + vc); return a + ab * (vb * k) + ac * (vc * k);
        }
    }

    // ---- what the hands hold (the numbers of RodView.Handle and BoatView's oar), as distances in mm; z along the rod, y away from the reel ----

    static float Turned(Vector3 p, float[] at, float[] wide, float y = 0) { float z = p.Z, rho = new Vector2(p.X, p.Y - y).Length(); int i = 0; while (i < at.Length - 2 && z > at[i + 1]) i++; float t = Math.Clamp((z - at[i]) / (at[i + 1] - at[i]), 0, 1), slope = (wide[i + 1] - wide[i]) / (at[i + 1] - at[i]), dr = (rho - wide[i] - (wide[i + 1] - wide[i]) * t) / MathF.Sqrt(1 + slope * slope), dz = MathF.Abs(z - (at[0] + at[^1]) / 2) - (at[^1] - at[0]) / 2; return dr > 0 && dz > 0 ? new Vector2(dr, dz).Length() : MathF.Max(dr, dz); }
    static float Rod_(Vector3 p, Vector3 a, Vector3 b, float r, float s) { var e = b - a; float t = Math.Clamp(Vector3.Dot(p - a, e) / e.LengthSquared(), 0, 1); return Vector3.Distance(p, a + e * t) - r - (s - r) * t; }
    static float[] F(params float[] v) => v; static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
    static float RodAndReel(Vector3 p)
    {
        float d = MathF.Min(MathF.Min(Turned(p, F(-400, -390, -180, -60), F(14, 16.5f, 14.5f, 14.5f)), Turned(p, F(85, 120, 260, 275), F(14.5f, 15.5f, 12.5f, 9))), Turned(p, F(-60.5f, 85.5f), F(12.5f, 12.5f)));
        foreach (float q in F(-6, -2, 2, 6)) d = MathF.Min(d, MathF.Min(Rod_(p, P(0, -12, 12 + q), P(0, -45, 18 + q), 3.6f, 3.3f), Rod_(p, P(0, -45, 18 + q), P(0, -75, 30 + q * 0.8f), 3.3f, 5.0f)));
        return MathF.Min(d, Turned(p, F(-22, -12, 30, 38), F(12, 23, 26, 20), -85));
    }
    /// <summary>The knob of the reel and the arm of its crank, in a space with the crank's hinge at the origin and turned with it.</summary>
    static float Crank(Vector3 p) { var k = p - P(-43, -50, 0); return MathF.Min(Turned(P(k.Y, k.Z, k.X), F(-17, -13, -1, 11, 14, 19), F(6.5f, 9.6f, 9.2f, 9.2f, 7.5f, 4.0f)), Rod_(p, P(-27, -50, 0), P(-24.5f, -6, 0), 3.6f, 4.2f)); }
    static float OarOf(Vector3 p) => Turned(p, F(0, 4, 30, 100, 155, 190, 400), F(10, 15.5f, 17.2f, 16.0f, 17.2f, 22.5f, 24));

    sealed class Shot { public string Name; public int Side; public Vector3[] Skin; public Quaternion[] Turn; public Vector3[] At; public float[] Angles; public Func<Vector3, float> Thing; public string[] Holds; public float Minds; public bool Easy, Fish; }

    /// <summary>Every hold of the game, through all of its places: rod low, raised, drawn back and thrown, a whole turn of the reel, a whole stroke of the oars, and all fish.</summary>
    static List<Shot> Holds(Arms.Model m)
    {
        var all = new List<Shot>(); var a = new Arms(m); string[] five = { "1", "2", "3", "4", "5" };
        void Take(string name, int s, Func<Vector3, float> thing, string[] holds, bool easy = true) { var q = a.Both[s]; all.Add(new Shot { Name = name, Side = s, Skin = a.Skin(s), Turn = (Quaternion[])q.Turn.Clone(), At = (Vector3[])q.At.Clone(), Angles = (float[])q.Angles.Clone(), Thing = thing, Holds = holds, Minds = q.Minds, Easy = easy, Fish = name.Contains(" of ") }); }
        foreach (var (name, pitch, raised, back, forward, length, firm) in new[] { ("ready, a long rod", 0f, 0f, 0f, 0f, 4.2f, 0f), ("ready, a short rod", 0, 0, 0, 0, 2.1f, 0), ("waiting", 0, 0, 0, 0, 3, 0.2f), ("looking down", 45, 0, 0, 0, 3.6f, 0.2f), ("looking at one's feet", 75, 0, 0, 0, 2.1f, 0.2f), ("looking up", -40, 0, 0, 0, 3.6f, 0.2f), ("looking at the sky", -75, 0, 0, 0, 2.1f, 0.2f), ("one hand, waiting", 0, 0, 0, 0, 4.2f, 0.2f), ("one hand, looking down", 45, 0, 0, 0, 3, 0.2f), ("one hand, looking up", -40, 0, 0, 0, 2.1f, 0.2f), ("strike", 0, 0.5f, 0, 0, 3, 1), ("fight", 0, 1, 0, 0, 3, 1), ("fight, a short rod", 0, 1, 0, 0, 2.1f, 1), ("fight, looking down", 40, 1, 0, 0, 3.6f, 1), ("fight, looking up", -40, 1, 0, 0, 2.1f, 1), ("cast, half drawn", 0, 0, 0.5f, 0, 3, 0.5f), ("cast, drawn back", 0, 0, 1, 0, 3, 0.7f), ("throw", 0, 0, 0, 0.5f, 3, 0.7f), ("after the throw", 0, 0, 0, 0.2f, 3, 0.3f) })
        {
            var (at, turn) = Arms.RodAt(pitch, raised, back, forward, length, -25, 0, name.StartsWith("one hand") ? 1 : 0); var un = Quaternion.Conjugate(turn); Func<Vector3, float> rod = v => RodAndReel(Vector3.Transform(v - at, un) * 1000); a.Anew(); a.Rod(at, turn, back); a.Tense(1, firm); Take("rod, " + name, 1, rod, five);
            if (back > 0.3f) { a.Draw(at, turn); a.Tense(0, firm); Take("rod's end, " + name, 0, rod, five); }
            else if (forward == 0 && !name.StartsWith("one hand")) for (int k = 0; k < 360; k += name == "waiting" || name == "fight" ? 30 : 120)
                { a.Wind(Arms.KnobAt(at, turn, k), turn); a.Tense(0, firm); var with = Quaternion.CreateFromAxisAngle(Vector3.UnitX, k * MathF.PI / 180); var off = Quaternion.Conjugate(with); Take($"knob at {k}, {name}", 0, v => { var p = Vector3.Transform(v - at, un) * 1000; return MathF.Min(RodAndReel(p), Crank(Vector3.Transform(p - P(-26, -85, 4), off))); }, new[] { "1", "ix" }); }
        }
        a.Anew(); foreach (var (name, s, at, way) in Strokes()) { var o = a.Oar(s, at, way); a.Grasp(s, o, s == 1 ? Arms.RightRows : Arms.LeftRows); a.Tense(s, 0.6f); var un = Quaternion.Conjugate(o.Turn); Take("oar, " + name, s, v => OarOf(Vector3.Transform(v - at, un) * 1000 + P(0, 0, 82)), five); }
        foreach (var (kind, kg) in Catches)
        {
            var f = Fish(kind, kg); var c = Arms.Lay(m, f); { var (at, ahead, back) = Arms.Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); var un = Quaternion.Conjugate(Arms.Facing(ahead, back)); for (int s = 0; s < 2; s++) if (c.Grips[s] != null) Take($"{kind} of {kg} kg", s, v => f.Far(Vector3.Transform(v - at, un)) * 1000, c.Holds[s]); }
        }
        return all;
    }

    /// <summary>The body of a part of the arm, in mm³: its triangles, and its open ends closed over their middle.</summary>
    static double Volume(Vector3[] p, List<(int, int, int)> part)
    {
        var edges = new Dictionary<(int, int), int>(); double v = 0; var o = p[part[0].Item1]; void Add(Vector3 a, Vector3 b, Vector3 c) { a -= o; b -= o; c -= o; v += Vector3.Dot(a * 1000, Vector3.Cross(b * 1000, c * 1000)) / 6; }
        foreach (var (a, b, c) in part) { Add(p[a], p[b], p[c]); foreach (var (i, j) in new[] { (a, b), (b, c), (c, a) }) if (!edges.Remove((j, i))) edges[(i, j)] = 1; }
        var next = edges.Keys.GroupBy(e => e.Item1).ToDictionary(g => g.Key, g => g.First().Item2); while (next.Count > 0) { int first = next.Keys.First(), i = first; var ring = new List<int>(); while (next.Remove(i, out int j)) { ring.Add(i); i = j; } var mid = Vector3.Zero; foreach (int k in ring) mid += p[k]; mid /= ring.Count; for (int k = 0; k < ring.Count; k++) Add(p[ring[(k + 1) % ring.Count]], p[ring[k]], mid); }
        return Math.Abs(v);
    }

    public static int Prove(Action<bool, string> check, bool tell)
    {
        var m = Load(); var a = new Arms(m); var bony = Bony(m); var clock = System.Diagnostics.Stopwatch.StartNew();
        // The skin's triangles, the same for every pose.
        var tri = new int[m.Quads.Length / 4 * 6]; for (int i = 0, k = 0; i < m.Quads.Length; i += 4) { int A(int j) => m.Same[m.Quads[i + j]]; foreach (int j in new[] { 0, 1, 2, 0, 2, 3 }) tri[k++] = A(j); }
        a.Rest(1); { var p = a.Skin(1); double v = 0; for (int i = 0; i < tri.Length; i += 3) v += Vector3.Dot(p[tri[i]] - a.Both[1].At[m.B("ulna")], Vector3.Cross(p[tri[i + 1]] - a.Both[1].At[m.B("ulna")], p[tri[i + 2]] - a.Both[1].At[m.B("ulna")])); if (v < 0) for (int i = 0; i < tri.Length; i += 3) (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]); }
        var around = new List<int>[m.Skin.Length]; for (int i = 0; i < around.Length; i++) around[i] = new List<int>(); for (int i = 0; i < tri.Length; i += 3) for (int j = 0; j < 3; j++) around[tri[i + j]].Add(i); var near = around.Select(x => x.ToArray()).ToArray(); var tri2 = (int[])tri.Clone(); for (int i = 0; i < tri2.Length; i += 3) (tri2[i + 1], tri2[i + 2]) = (tri2[i + 2], tri2[i + 1]);

        // 1. The skeleton.
        float off = 0; string which = ""; var ratio = XRay.Average(x => Long(bony.First(b => b.Name == x.bone).At) / x.mm); float far = 0; string odd = "";
        foreach (var (bone, mm, spread) in XRay) { float have = Long(bony.First(b => b.Name == bone).At), by = MathF.Abs(have - mm * (float)ratio) / (spread * (float)ratio); if (tell) Console.WriteLine($"   {bone} {have:0.0} mm, X-rays {mm * ratio:0.0} ± {spread * ratio:0.0}"); if (by > far) { far = by; odd = bone; } }
        check(far < 2, $"bones have the proportions of real hands: the furthest from the middle of 66 X-rays is {odd}, by {far:0.0} times the usual spread");
        string Rays(string p) => string.Join(" ", Enumerable.Range(2, 4).Select(f => (Long(bony.First(b => b.Name == p + f).At) / Long(bony.First(b => b.Name == "mc" + f).At)).ToString("0.00"))); check(true, $"first bone of each finger against its bone in the palm: {Rays("pp")} (X-rays 0.58 0.69 0.71 0.61)");
        var holds = Holds(m); double took = clock.Elapsed.TotalSeconds;
        foreach (var h in holds) foreach (var (from, to, mm) in Segments) { int b = m.B(from); var end = to == null ? h.At[b] + Vector3.Transform((h.Side == 1 ? m.Bones[b].Tail - m.Bones[b].Head : (m.Bones[b].Tail - m.Bones[b].Head) * P(-1, 1, 1)), h.Turn[b]) : h.At[m.B(to)]; float e = MathF.Abs(Vector3.Distance(h.At[b], end) * 1000 / mm - 1); if (e > off) { off = e; which = from + " in " + h.Name; } }
        check(off < 0.05f, $"{Segments.Length} segments in {holds.Count} poses: at most {off * 100:0.0} % off the measured skeleton ({which})");

        // 2. Limits.
        float over = 0; string where = "nowhere"; foreach (var h in holds) for (int i = 0; i < m.Turnings.Length; i++) { var t = m.Turnings[i]; float q = h.Angles[i] + t.Rest, e = MathF.Max(t.Least - q, q - t.Most); if (e > over + 0.05f) { over = e; where = $"{t.Name} {q:0} in {h.Name}"; if (tell) Console.WriteLine("   " + where); } } check(over <= 0.5f, $"no joint leaves its limits ({where}, {over:0.0} degrees)");
        over = 0; foreach (var h in holds) for (int f = 2; f <= 5; f++) { int p = m.T("pf" + f); float mid = h.Angles[p] + m.Turnings[p].Rest, end = h.Angles[p + 1] + m.Turnings[p + 1].Rest; over = MathF.Max(over, MathF.Abs(end - MathF.Min(78, 0.62f * mid))); } check(over < 12, $"the last joint of each finger goes with the middle one, within {over:0} degrees");
        float Most(string turning, bool least, Func<Shot, bool> of) { int i = m.T(turning); var v = holds.Where(of).Select(h => h.Angles[i] + m.Turnings[i].Rest); return least ? v.Min() : v.Max(); } bool Easy(Shot h) => h.Easy; check(Most("wflex", true, Easy) > -55 && Most("wflex", false, Easy) < 45 && Most("wdev", true, Easy) > -34 && Most("wdev", false, Easy) < 21, $"wrists stay at ease: bent {Most("wflex", true, Easy):0} to {Most("wflex", false, Easy):0}, to the side {Most("wdev", true, Easy):0} to {Most("wdev", false, Easy):0} degrees");

        // 3. Bones under the skin, and 5. the skin on what is held.
        var skinned = holds.Select(h => (h, bone: 9f, bn: "", deep: 9f, dp: 0, hover: new Dictionary<string, float>(), near: 9f, nn: "")).ToArray(); string spot = null; float open = -0.212f; /* above it lies the sleeve */ var thin = new SortedDictionary<(string, string), (float, float)>();
        Parallel.For(0, holds.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 2 / 3) }, k =>
        {
            var h = holds[k]; var hide = new Hide(h.Skin, h.Side == 1 ? tri : tri2, near); float least = 9; string name = ""; var lows = new Dictionary<string, (float d, float t)>();
            foreach (var b in bony)
            {
                if (b.Name == "humerus") continue; for (int i = 0; i < b.At.Length; i++) { var rest = b.At[i]; if (Vector3.Dot(rest - m.Bones[m.B("hand")].Head, m.Fore) < open) continue; var v = rest - m.Bones[b.By].Head; if (h.Side == 0) v.X = -v.X; var now = h.At[b.By] + Vector3.Transform(v, h.Turn[b.By]); float d = hide.Depth(now) * 1000; if (d < least) { least = d; name = b.Name; if (tell && b.Name == "radius" && d < 1) spot = $"{h.Name} {h.Side} radius {(rest - m.Bones[m.B("hand")].Head) * 1000:0} {d:0.00}"; } if (!lows.TryGetValue(b.Name, out var low) || d < low.d) lows[b.Name] = (d, h.Thing(now)); else if (h.Thing(now) < low.t) lows[b.Name] = (low.d, h.Thing(now)); }
            }
            float deep = 9; int dp = 0; for (int i = 0; i < h.Skin.Length; i++) { float d = h.Thing(h.Skin[i]); if (d < deep) { deep = d; dp = i; } } var hover = new Dictionary<string, float>(); foreach (var f in h.Holds) hover[f] = Fingers(m, f, h.Fish).Min(i => h.Thing(h.Skin[i])); skinned[k] = (h, least, name, deep, dp, hover, lows.Count > 0 ? lows.Min(x => x.Value.t) : 9, lows.Count > 0 ? lows.OrderBy(x => x.Value.t).First().Key : ""); if (tell) lock (thin) foreach (var (n, v) in lows) if (v.d < 1.2f || v.t < 1) { var key = (h.Name.Split(new[] { ',', ' ' })[0] + h.Side, n); if (!thin.TryGetValue(key, out var w)) w = (9, 9); thin[key] = (MathF.Min(w.Item1, v.d), MathF.Min(w.Item2, v.t)); }
        });
        if (tell) foreach (var g in thin.GroupBy(x => x.Key.Item1)) Console.WriteLine($"   {g.Key}: bone under skin / from the thing: " + string.Join("  ", g.Select(x => $"{x.Key.Item2} {x.Value.Item1:0.0}/{x.Value.Item2:0.0}")));
        if (spot != null) Console.WriteLine("   " + spot);
        string Part(int i) => m.Bones[m.Of[i * 4]].Name; var worst = skinned.OrderBy(x => x.bone).First(); if (tell) foreach (var g in skinned.GroupBy(x => x.h.Name.Split(',')[0])) Console.WriteLine($"   {g.Key}: bone {g.Min(x => x.bone):0.0} ({g.OrderBy(x => x.bone).First().bn}, {g.OrderBy(x => x.bone).First().h.Name}), into it {g.Min(x => x.deep):0.00} ({Part(g.OrderBy(x => x.deep).First().dp)}, {g.OrderBy(x => x.deep).First().h.Name}), over it {string.Join(" ", g.First().hover.Keys.Select(f => $"{f}:{g.Max(x => x.hover.TryGetValue(f, out var q) ? q : 0):0.0}"))}, minds {g.Max(x => x.h.Minds):0.0}");
        check(worst.bone >= 1, $"no bone comes within 1 mm of the skin's outside: the least is {worst.bone:0.0} mm over {worst.bn} in {worst.h.Name}"); var into = skinned.OrderBy(x => x.deep).First(); check(into.deep > -1, $"the skin goes at most {-into.deep:0.00} mm into rod, reel, oar or fish ({Part(into.dp)}, {into.h.Name})");
        var hard = skinned.OrderBy(x => x.near).First(); check(hard.near > 1, $"no bone comes within 1 mm of what is held: the least is {hard.near:0.0} mm for {hard.nn} in {hard.h.Name}");
        var high = skinned.SelectMany(x => x.hover.Select(f => (x.h.Name, f.Key, f.Value))).OrderByDescending(x => x.Value).First(); check(high.Value < 1, $"every finger that holds touches: the furthest is {high.Value:0.00} mm away (finger {high.Key}, {high.Name})");

        // 4. A bent joint keeps its volume.
        double lost = 0, won = 0; string joint = "", grown = ""; void Bent(string name, List<(int, int, int)> part, double[] at, params (string, float)[][] poses) { a.Bend(1); double rest = Volume(a.Skin(1), part); string say = ""; foreach (var q in poses) { a.Bend(1, q); double v = Volume(a.Skin(1), part) / rest - 1; say += $" {q[0].Item2:0}:{v * 100:+0.0;-0.0}"; if (v < lost) { lost = v; joint = $"{name} at {q[0].Item2:0}"; } if (v > won) { won = v; grown = $"{name} at {q[0].Item2:0}"; } } if (tell) Console.WriteLine($"   {name}:{say} %"); }
        for (int f = 2; f <= 5; f++)
        {
            Bent("middle joint of finger " + f, Along(m, tri, "mp" + f, "dp" + f, "pp" + f, 14, 13), null, new[] { 20f, 45, 70, 95 }.Select(q => new[] { ("pf" + f, q), ("mf" + f, 20f) }).ToArray()); Bent("last joint of finger " + f, Along(m, tri, "dp" + f, null, "mp" + f, 11, 11), null, new[] { 30f, 60, 95, 105 }.Select(q => new[] { ("pf" + f, q), ("mf" + f, 20f) }).ToArray());
        }
        Bent("thumb's last joint", Along(m, tri, "dp1", null, "pp1", 14, 12), null, new[] { 20f, 40, 60 }.Select(q => new[] { ("tif", q) }).ToArray());
        var knuckles = Region(m, tri, 0.036f, false); Bent("knuckles", knuckles, null, new[] { 20f, 45, 70, 90 }.Select(q => Enumerable.Range(2, 4).Select(f => ("mf" + f, q)).ToArray()).ToArray());
        var wrist = Region(m, tri, -0.045f, true); Bent("wrist, bent", wrist, null, new[] { -60f, -40, -20, 20, 40, 60 }.Select(q => new[] { ("wflex", q) }).ToArray()); Bent("wrist, to the side", wrist, null, new[] { -30f, -15, 10, 20 }.Select(q => new[] { ("wdev", q) }).ToArray()); Bent("forearm, turned", wrist, null, new[] { 40f, 80, 120, 160 }.Select(q => new[] { ("pro", q) }).ToArray());
        check(lost > -0.05 && won < 0.06, $"a bent joint loses at most {-lost * 100:0.0} % of its volume ({joint}), and gains at most {won * 100:0.0} % ({grown})");
        check(skinned.Where(x => x.h.Easy).All(x => x.h.Minds < 12), $"arms are at ease in every hold ({skinned.Where(x => x.h.Easy).OrderByDescending(x => x.h.Minds).Select(x => $"{x.h.Minds:0.0} in {x.h.Name}").First()})"); Console.WriteLine($"{took:0.0} s for the holds, {clock.Elapsed.TotalSeconds:0.0} s in all"); return 0;
    }

    static readonly Dictionary<string, int[]> pulps = new Dictionary<string, int[]>();
    /// <summary>The palm's side of one finger; around a fish, which has edges, a finger may lie on it with its side as well.</summary>
    static int[] Fingers(Arms.Model m, string f, bool fish) { lock (pulps) { if (fish) { if (!pulps.TryGetValue("all" + f, out var w)) pulps["all" + f] = w = Enumerable.Range(0, m.Skin.Length).Where(i => { string n = m.Bones[m.Of[i * 4]].Name; return m.Share[i * 4] > 128 && n.Length == 3 && n[1] == 'p' && n[2] == f[0]; }).ToArray(); return w; } if (f == "ix") return m.Pads[f]; if (!pulps.TryGetValue(f, out var p)) pulps[f] = p = m.Pads.Where(x => (x.Key[0] is 'd' or 'm' or 'p') && x.Key.Length == 3 && x.Key[1] == 'p' && x.Key[2] == f[0]).SelectMany(x => x.Value).Distinct().ToArray(); return p; } }

    /// <summary>The skin around a joint of a finger: so many mm toward the hand and toward the tip.</summary>
    static List<(int, int, int)> Along(Arms.Model m, int[] tri, string bone, string next, string before, float back, float ahead)
    {
        int b = m.B(bone), c = m.B(before); var h = m.Bones[b].Head; var d1 = Vector3.Normalize(m.Bones[b].Tail - h); var d0 = Vector3.Normalize(h - m.Bones[c].Head); var on = new HashSet<int>(); string f = bone[2..];
        for (int i = 0; i < m.Skin.Length; i++) { float w = 0; for (int k = 0; k < 4; k++) { string n = m.Bones[m.Of[i * 4 + k]].Name; if (n[^1] == f[0] || (n[^1] == 'h' && n[^2] == f[0])) w += m.Share[i * 4 + k] / 255f; } if (w < 0.6f) continue; var v = m.Skin[i] - h; float s = Vector3.Dot(v, Vector3.Normalize(d0 + d1)) > 0 ? Vector3.Dot(v, d1) : Vector3.Dot(v, d0); if (s > -back / 1000 && s < ahead / 1000 && (v - d1 * Vector3.Dot(v, d1)).Length() < 0.02f) on.Add(i); }
        return Whole(tri, on);
    }
    /// <summary>The skin about the knuckles, or about the wrist.</summary>
    static List<(int, int, int)> Region(Arms.Model m, int[] tri, float from, bool wrist)
    {
        var w0 = m.Bones[m.B("hand")].Head; var on = new HashSet<int>(); for (int i = 0; i < m.Skin.Length; i++) { var v = m.Skin[i] - w0; float s = Vector3.Dot(v, m.Up), fore = Vector3.Dot(v, m.Fore); if (wrist) { if (fore > from && s < 0.030f) on.Add(i); continue; } float thumb = 0, far = 0; for (int k = 0; k < 4; k++) { string n = m.Bones[m.Of[i * 4 + k]].Name; float q = m.Share[i * 4 + k] / 255f; if (n == "mc1" || n == "pp1" || n == "dp1" || n.StartsWith("cmc") || n.StartsWith("mcp1") || n.StartsWith("ip1")) thumb += q; if (n.StartsWith("mp") || n.StartsWith("dp") || n.StartsWith("pip")) far += q; } if (s > from && thumb < 0.5f && far < 0.3f) on.Add(i); } return Whole(tri, on);
    }
    static List<(int, int, int)> Whole(int[] tri, HashSet<int> on) { var o = new List<(int, int, int)>(); for (int i = 0; i < tri.Length; i += 3) if (on.Contains(tri[i]) && on.Contains(tri[i + 1]) && on.Contains(tri[i + 2])) o.Add((tri[i], tri[i + 1], tri[i + 2])); return o; }
}
