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
            if (shapes.TryGetValue(kind, out var s)) return s; string at = Path.Combine(Root, "Assets/Resources/Fish/" + kind); var t = System.Text.Json.JsonSerializer.Deserialize<Trace>(File.ReadAllText(at + ".json"), new System.Text.Json.JsonSerializerOptions { IncludeFields = true }); var (mask, w, h) = Png(File.ReadAllBytes(at + "_mask.bytes")); return shapes[kind] = FishShape.Of(t, mask, w, h);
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

    /// <summary>Eight weights of a kind, from about the smallest that bites to the heaviest there is.</summary>
    public static IEnumerable<float> Sizes(Species s, int n = 8) { float least = s.Usual * MathF.Exp(-2.4f * s.Spread), most = s.Largest * 0.95f; for (int i = 0; i < n; i++) yield return least * MathF.Pow(most / least, i / (n - 1f)); }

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

    /// <summary>All kinds at eight sizes each: no hand goes through a fin or the body.</summary>
    public static void Clear(Action<bool, string> check, bool tell, int sizes = 8, int moments = 12)
    {
        var m = Load(); var tri = Arms.Triangles(m); double most = 0; var all = Species.All.SelectMany(s => Sizes(s, sizes).Select(kg => (s.Id, kg))).ToArray(); var said = new string[all.Length]; var bad = new bool[all.Length]; Parallel.ForEach(Species.All, s => Drawn(s.Id));
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 2 / 3) }, k => { var (w, metres, ms) = Hold(m, tri, all[k].Id, all[k].kg, moments); bad[k] = w.Count > 0; lock (bad) most = Math.Max(most, ms); said[k] = $"   {all[k].Id} {all[k].kg:0.000} kg, {metres * 100:0} cm, {ms:0} ms: " + (w.Count == 0 ? "clear" : string.Join(", ", w.GroupBy(x => x).OrderByDescending(g => g.Count()).Take(6).Select(g => $"{g.Key.hand} in the {g.Key.fin} ({g.Count()})"))); });
        for (int k = 0; k < all.Length; k++) if (tell || bad[k] && sizes == 8) Console.WriteLine(said[k]); int n = bad.Count(x => x); check(n == 0, $"no finger, palm or arm goes through a fin or the body of the fish in it: {n} of {all.Length} fish fail ({string.Join(", ", all.Where((x, k) => bad[k]).GroupBy(x => x.Id).Select(g => $"{g.Key} {g.Count()}"))})");
    }

    /// <summary>One fish in the hands in numbers: where the bones lie in the fish's own space (x across, y to the back, z to the head, in millimetres from its middle), and where a hand goes through it.</summary>
    public static void One(string kind, float kg)
    {
        var m = Load(); var tri = Arms.Triangles(m); var s = Drawn(kind); var f = Fish(kind, kg); var c = Arms.Lay(m, f); var a = new Arms(m); var (at, ahead, back) = Arms.Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); var un = Quaternion.Conjugate(Arms.Facing(ahead, back)); string V(Vector3 v) => $"({v.X * 1000,6:0.0} {v.Y * 1000,6:0.0} {v.Z * 1000,6:0.0})";
        Console.WriteLine($"{kind} {f.Metres * 100:0} cm, root {f.Root * 1000:0}, eye {s.Eye * f.Metres * 1000:0}, still {c.Still:0.00}"); for (int k = 0; k < 5; k++) { var g = f.At(k * 0.05f); Console.WriteLine($"  at {g.ahead * 1000:0}: axis {g.axis * 1000:0.0} deep {g.deep * 1000:0.0} wide {g.wide * 1000:0.0}"); }
        var fish = new Vector3[s.P.Count]; for (int i = 0; i < fish.Length; i++) fish[i] = s.Swum(s.P[i] + c.Fold[i], s.More[i], f.Plump, new Vector4(0, 0, 0, 1), 0, 0.5f) * f.Metres;
        for (int k = 0; k < 2; k++) { if (c.Grips[k] == null) continue; var skin = a.Skin(k); for (int i = 0; i < skin.Length; i++) skin[i] = Vector3.Transform(skin[i] - at, un); foreach (var b in new[] { "hand", "mc1", "pp1", "dp1", "pp2", "mp2", "dp2", "dp3", "dp4", "dp5" }) { var pad = m.Pads.TryGetValue(b, out var pp) ? pp : null; if (pad == null) continue; var mean = Vector3.Zero; foreach (int i in pad) mean += skin[i] / pad.Length; Console.WriteLine($"  {"LR"[k]} {b} pad {V(mean)}"); } foreach (var x in Arms.Through(skin, tri, s, fish).Take(12)) Console.WriteLine($"  {"LR"[k]} {m.Bones[m.Of[tri[x.Hand] * 4]].Name} through {s.Is[s.T[x.Fish]]} at {V(x.At)}, {x.Long * 1000:0.0} mm; corners {string.Join(" ", Enumerable.Range(0, 3).Select(j => $"{f.Far(skin[tri[x.Hand + j]]) * 1000:0.00}"))} mm off"); }
    }
}
