using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Fishing.Core;

/// <summary>Whether any triangle of a hand goes through any triangle of the fish that it holds, just as the game draws both: every kind, small to large, and through all that a fish in the hands does.</summary>
static partial class Anatomy
{
    static readonly Dictionary<string, FishShape> shapes = new Dictionary<string, FishShape>();
    /// <summary>What the game shows of one kind: the very triangles, and where its skin has holes.</summary>
    public static FishShape Drawn(string kind)
    {
        lock (shapes)
        {
            if (shapes.TryGetValue(kind, out var s)) return s; string at = Path.Combine(Root, "Assets/Resources/Fish/" + Species.Find(kind).Picture); var t = System.Text.Json.JsonSerializer.Deserialize<Trace>(File.ReadAllText(at + ".json"), new System.Text.Json.JsonSerializerOptions { IncludeFields = true }); var (mask, w, h) = Png(File.ReadAllBytes(at + "_mask.bytes")); return shapes[kind] = FishShape.Of(t, mask, w, h);
        }
    }

    /// <summary>A PNG in greys or colours, eight bits each: only its first channel.</summary>
    static (byte[], int, int) Png(byte[] f)
    {
        int Big(int i) => f[i] << 24 | f[i + 1] << 16 | f[i + 2] << 8 | f[i + 3]; int w = 0, h = 0, n = 1; var data = new MemoryStream(); for (int i = 8; i < f.Length;) { int len = Big(i); string kind = System.Text.Encoding.ASCII.GetString(f, i + 4, 4); if (kind == "IHDR") { w = Big(i + 8); h = Big(i + 12); if (f[i + 16] != 8) throw new InvalidDataException("not eight bits"); n = f[i + 17] switch { 0 => 1, 2 => 3, 4 => 2, 6 => 4, _ => throw new InvalidDataException("a palette") }; } else if (kind == "IDAT") data.Write(f, i + 8, len); i += len + 12; }
        data.Position = 0; var raw = new MemoryStream(); using (var z = new ZLibStream(data, CompressionMode.Decompress)) z.CopyTo(raw); var r = raw.ToArray(); int row = w * n; var now = new byte[row]; var was = new byte[row]; var o = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            int p = y * (row + 1), how = r[p++]; for (int x = 0; x < row; x++) { int a = x >= n ? now[x - n] : 0, b = was[x], c = x >= n ? was[x - n] : 0, e = a + b - c, pa = Math.Abs(e - a), pb = Math.Abs(e - b), pc = Math.Abs(e - c); now[x] = (byte)(r[p + x] + (how == 0 ? 0 : how == 1 ? a : how == 2 ? b : how == 3 ? (a + b) / 2 : pa <= pb && pa <= pc ? a : pb <= pc ? b : c)); }
            for (int x = 0; x < w; x++) o[y * w + x] = now[x * n]; (now, was) = (was, now);
        }
        return (o, w, h);
    }

    /// <summary>Ten weights of a kind, from the very smallest that swims in the lake (see Shoals) to the heaviest there is.</summary>
    public static IEnumerable<float> Sizes(Species s, int n = 10) { float least = s.Usual * 0.1f, most = s.Largest; for (int i = 0; i < n; i++) yield return least * MathF.Pow(most / least, i / (n - 1f)); }

    /// <summary>What the fish does in the hands (FishBody.Lie), at a moment: the way of its tail and gills.</summary>
    static IEnumerable<(Vector4 beat, float breath)> Idle(int n)
    {
        // The strongest stirs of ten minutes, on both sides, and quiet moments between them; the gills open and shut.
        var all = new List<(float stir, float time)>(); for (float t = 0; t < 600; t += 0.05f) all.Add((MathF.Pow(MathF.Max(0, MathF.Sin(t * 0.9f) * MathF.Sin(t * 0.37f + 1)), 3), t)); var strong = all.OrderByDescending(x => x.stir).Take(400).OrderBy(x => MathF.Sin(x.time * 7)).ToArray();
        for (int i = 0; i < n; i++) { var x = i % 2 == 0 ? strong[i * (strong.Length - 1) / Math.Max(1, n - 1)] : all[i * 997 % all.Count]; yield return (FishShape.Lying(x.time), i % 3 / 2f); }
    }

    /// <summary>One fish in the hands as the game shows it, and what of it the hands go through at its worst moment.</summary>
    static (List<(string fin, string hand)> worst, float metres, double ms) Hold(Arms.Model m, int[] tri, string kind, float kg, int moments)
    {
        var s = Drawn(kind); var f = Fish(kind, kg); var clock = System.Diagnostics.Stopwatch.StartNew(); var c = Arms.Lay(m, f); double ms = clock.Elapsed.TotalMilliseconds; var a = new Arms(m); var (at, ahead, back) = Arms.Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); var turn = Arms.Facing(ahead, back); var worst = new List<(string, string)>(); var fish = new Vector3[s.P.Count]; var skins = new[] { c.Grips[0] == null ? null : a.Skin(0), c.Grips[1] == null ? null : a.Skin(1) };
        foreach (var (beat, breath) in Idle(moments)) { for (int i = 0; i < fish.Length; i++) fish[i] = at + Vector3.Transform(s.Swum(s.P[i] + c.Fold[i], s.More[i], f.Plump, beat, c.Still, breath) * f.Metres, turn); var now = new List<(string, string)>(); for (int k = 0; k < 2; k++) if (skins[k] != null) foreach (var x in Arms.Through(skins[k], tri, s, fish)) now.Add((s.Is[s.T[x.Fish]].ToString().ToLowerInvariant(), "LR"[k] + " " + m.Bones[m.Of[tri[x.Hand] * 4]].Name)); if (now.Count > worst.Count) worst = now; }
        return (worst, f.Metres, ms);
    }

    /// <summary>How much of a fish in the hands is seen from the angler's eye: the share of its outline that no hand lies before.</summary>
    static float Seen(Arms.Model m, int[] tri, string kind, float kg, string picture = null)
    {
        var s = Drawn(kind); var f = Fish(kind, kg); var c = Arms.Lay(m, f); var a = new Arms(m); var (at, ahead, back) = Arms.Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); var turn = Arms.Facing(ahead, back);
        Vector3 Eye(Vector3 p) { p -= Arms.Eyes; return new Vector3(p.X / p.Z, p.Y / p.Z, p.Z); } var fish = new Vector3[s.P.Count]; for (int i = 0; i < fish.Length; i++) fish[i] = Eye(at + Vector3.Transform(s.Swum(s.P[i] + c.Fold[i], s.More[i], f.Plump, new Vector4(0, 0, 0, 1), c.Still, 0.5f) * f.Metres, turn));
        var lo = new Vector3(9); var hi = -lo; foreach (var p in fish) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } const int N = 260; float cell = MathF.Max(hi.X - lo.X, hi.Y - lo.Y) / N; var seen = new float[N + 1, N + 1]; var hand = new float[N + 1, N + 1]; for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++) seen[y, x] = hand[y, x] = 9;
        void Draw(float[,] to, Vector3 p, Vector3 q, Vector3 r, Func<float, float, bool> solid)
        {
            float area = (q.X - p.X) * (r.Y - p.Y) - (r.X - p.X) * (q.Y - p.Y); if (MathF.Abs(area) < 1e-14f) return; int x0 = Math.Max(0, (int)((MathF.Min(p.X, MathF.Min(q.X, r.X)) - lo.X) / cell)), x1 = Math.Min(N, (int)((MathF.Max(p.X, MathF.Max(q.X, r.X)) - lo.X) / cell) + 1), y0 = Math.Max(0, (int)((MathF.Min(p.Y, MathF.Min(q.Y, r.Y)) - lo.Y) / cell)), y1 = Math.Min(N, (int)((MathF.Max(p.Y, MathF.Max(q.Y, r.Y)) - lo.Y) / cell) + 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float X = lo.X + x * cell, Y = lo.Y + y * cell, v = ((X - p.X) * (r.Y - p.Y) - (r.X - p.X) * (Y - p.Y)) / area, u = ((q.X - p.X) * (Y - p.Y) - (X - p.X) * (q.Y - p.Y)) / area; if (v < 0 || u < 0 || u + v > 1) continue; float z = p.Z + (q.Z - p.Z) * v + (r.Z - p.Z) * u; if (z < to[y, x] && (solid == null || solid(v, u))) to[y, x] = z; }
        }
        for (int t = 0; t < s.T.Count; t += 3) { int i = s.T[t], j = s.T[t + 1], k = s.T[t + 2]; Draw(seen, fish[i], fish[j], fish[k], (v, u) => s.Solid(s.U[i] * (1 - v - u) + s.U[j] * v + s.U[k] * u)); }
        for (int g = 0; g < 2; g++) if (c.Grips[g] != null) { var skin = a.Skin(g); for (int i = 0; i < skin.Length; i++) skin[i] = Eye(skin[i]); for (int t = 0; t < tri.Length; t += 3) if (skin[tri[t]].Z > 0.05f && skin[tri[t + 1]].Z > 0.05f && skin[tri[t + 2]].Z > 0.05f) Draw(hand, skin[tri[t]], skin[tri[t + 1]], skin[tri[t + 2]], null); }
        int all = 0, open = 0; for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++) if (seen[y, x] < 9) { all++; if (seen[y, x] < hand[y, x]) open++; }
        if (picture != null) { using var o = new BinaryWriter(File.Create(picture)); o.Write(System.Text.Encoding.ASCII.GetBytes($"P5 {N + 1} {N + 1} 255\n")); for (int y = N; y >= 0; y--) for (int x = 0; x <= N; x++) o.Write((byte)(seen[y, x] < hand[y, x] ? 255 : hand[y, x] < 9 ? seen[y, x] < 9 ? 60 : 130 : 0)); }
        return all == 0 ? 0 : open / (float)all;
    }

    /// <summary>All kinds from the smallest to the largest: a fish that is held up to be looked at has to be seen.</summary>
    public static void Shows(Action<bool, string> check, bool tell, int sizes = 10)
    {
        var m = Load(); var tri = Arms.Triangles(m); var all = Species.All.SelectMany(s => Sizes(s, sizes).Select(kg => (s.Id, kg))).ToArray(); var seen = new float[all.Length]; Parallel.ForEach(Species.All, s => Drawn(s.Id)); Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 2 / 3) }, k => seen[k] = Seen(m, tri, all[k].Id, all[k].kg));
        foreach (var g in Enumerable.Range(0, all.Length).GroupBy(k => all[k].Id)) if (tell || g.Any(k => seen[k] < 0.667f)) Console.WriteLine($"   {g.Key}: " + string.Join("  ", g.Select(k => $"{Species.Find(g.Key).Length(all[k].kg):0} cm {seen[k] * 100:0}%")));
        int least = Array.IndexOf(seen, seen.Min()); check(seen[least] >= 0.667f, $"at least two thirds of every fish in the hands are seen, from the smallest to the largest of all kinds: {seen.Count(x => x < 0.667f)} of {all.Length} show less; the least is {seen[least] * 100:0}% of a {all[least].Id} of {Species.Find(all[least].Id).Length(all[least].kg):0} cm");
    }

    /// <summary>All kinds at ten sizes each: no hand goes through a fin or the body.</summary>
    public static void Clear(Action<bool, string> check, bool tell, int sizes = 10, int moments = 12)
    {
        var m = Load(); var tri = Arms.Triangles(m); double most = 0; var all = Species.All.SelectMany(s => Sizes(s, sizes).Select(kg => (s.Id, kg))).ToArray(); var said = new string[all.Length]; var bad = new bool[all.Length]; Parallel.ForEach(Species.All, s => Drawn(s.Id));
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 2 / 3) }, k => { var (w, metres, ms) = Hold(m, tri, all[k].Id, all[k].kg, moments); bad[k] = w.Count > 0; lock (bad) most = Math.Max(most, ms); said[k] = $"   {all[k].Id} {all[k].kg:0.000} kg, {metres * 100:0} cm, {ms:0} ms: " + (w.Count == 0 ? "clear" : string.Join(", ", w.GroupBy(x => x).OrderByDescending(g => g.Count()).Take(6).Select(g => $"{g.Key.hand} in the {g.Key.fin} ({g.Count()})"))); });
        for (int k = 0; k < all.Length; k++) if (tell || bad[k] && sizes == 10) Console.WriteLine(said[k]); int n = bad.Count(x => x); check(n == 0, $"no finger, palm or arm goes through a fin or the body of the fish in it: {n} of {all.Length} fish fail ({string.Join(", ", all.Where((x, k) => bad[k]).GroupBy(x => x.Id).Select(g => $"{g.Key} {g.Count()}"))})");
    }

    /// <summary>One fish in the hands in numbers: where the bones lie in the fish's own space (x across, y to the back, z to the head, in millimetres from its middle), and where a hand goes through it.</summary>
    public static void One(string kind, float kg)
    {
        var m = Load(); var tri = Arms.Triangles(m); var s = Drawn(kind); var f = Fish(kind, kg); var c = Arms.Lay(m, f); var a = new Arms(m); var (at, ahead, back) = Arms.Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); var un = Quaternion.Conjugate(Arms.Facing(ahead, back)); string V(Vector3 v) => $"({v.X * 1000,6:0.0} {v.Y * 1000,6:0.0} {v.Z * 1000,6:0.0})";
        Console.WriteLine($"{kind} {f.Metres * 100:0} cm, root {f.Root * 1000:0}, eye {s.Eye * f.Metres * 1000:0}, still {c.Still:0.00}"); for (int k = 0; k < 5; k++) { var g = f.At(k * 0.05f); Console.WriteLine($"  at {g.ahead * 1000:0}: axis {g.axis * 1000:0.0} deep {g.deep * 1000:0.0} wide {g.wide * 1000:0.0}"); }
        var fish = new Vector3[s.P.Count]; for (int i = 0; i < fish.Length; i++) fish[i] = s.Swum(s.P[i] + c.Fold[i], s.More[i], f.Plump, new Vector4(0, 0, 0, 1), 0, 0.5f) * f.Metres;
        // While it breathes and stirs.
        var told = new HashSet<string>(); foreach (var (beat, breath) in Idle(24).Concat(Idle(12)).Concat(Idle(60))) { var p = new Vector3[s.P.Count]; for (int i = 0; i < p.Length; i++) p[i] = s.Swum(s.P[i] + c.Fold[i], s.More[i], f.Plump, beat, c.Still, breath) * f.Metres; for (int k = 0; k < 2; k++) { if (c.Grips[k] == null) continue; var skin = a.Skin(k); for (int i = 0; i < skin.Length; i++) skin[i] = Vector3.Transform(skin[i] - at, un); foreach (var x in Arms.Through(skin, tri, s, p)) { int i = s.T[x.Fish]; var strip = s.Strips.FindIndex(q => i >= q.First && i < q.First + 2 * q.Columns * q.Rows); if (told.Count < 12 && told.Add($"{x.Fish}")) Console.WriteLine($"  breath {breath:0.00}: {"LR"[k]} {m.Bones[m.Of[tri[x.Hand] * 4]].Name} through {s.Is[i]} strip {strip}, column {(strip < 0 ? -1 : (i - s.Strips[strip].First) / s.Strips[strip].Rows % s.Strips[strip].Columns)} full {(strip < 0 ? false : s.Strips[strip].Full[(i - s.Strips[strip].First) / s.Strips[strip].Rows % s.Strips[strip].Columns])} at {V(x.At)}, {x.Long * 1000:0.0} mm, folded {V(c.Fold[i] * f.Metres)}"); } } }
        for (int k = 0; k < 2; k++) { if (c.Grips[k] == null) continue; var skin = a.Skin(k); for (int i = 0; i < skin.Length; i++) skin[i] = Vector3.Transform(skin[i] - at, un); foreach (var b in new[] { "hand", "mc1", "pp1", "dp1", "pp2", "mp2", "dp2", "dp3", "dp4", "dp5" }) { var pad = m.Pads.TryGetValue(b, out var pp) ? pp : null; if (pad == null) continue; var mean = Vector3.Zero; foreach (int i in pad) mean += skin[i] / pad.Length; Console.WriteLine($"  {"LR"[k]} {b} pad {V(mean)}"); } foreach (var x in Arms.Through(skin, tri, s, fish).Take(12)) Console.WriteLine($"  {"LR"[k]} {m.Bones[m.Of[tri[x.Hand] * 4]].Name} through {s.Is[s.T[x.Fish]]} at {V(x.At)}, {x.Long * 1000:0.0} mm; corners {string.Join(" ", Enumerable.Range(0, 3).Select(j => $"{f.Far(skin[tri[x.Hand + j]]) * 1000:0.00}"))} mm off"); }
    }
}
