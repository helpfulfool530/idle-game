using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>The third water: its shape, its current, and what the current does to floats, weights, lures and hooked fish.</summary>
static partial class Program
{
    const int Down = 2 << 16;

    static void RiverMap(float from = -200, float to = 200)
    {
        for (float z = 44; z > -46; z -= 2.5f) { string row = ""; for (float x = from; x < to; x += (to - from) / 200) { float g = Lake.Ground(x, z); row += Lake.Snags.Any(s => Math.Abs(s.X - x) < 1 && Math.Abs(s.Z - z) < 1.3f) ? 'T' : River.Rocks.Any(q => Math.Abs(q.At.X - x) < 1 && Math.Abs(q.At.Y - z) < 1.3f) ? 'o' : g > 0 ? g < 0.8f ? '.' : g < 3 ? ':' : '^' : Lake.Flow(x, z, 0).X < -0.02f ? '<' : (char)('0' + Math.Min(9, (int)-g)); } Console.WriteLine(row); }
    }

    /// <summary>All of it, or one part by its name, so that the parts can run side by side.</summary>
    static void Rivers(string part)
    {
        bool Do(string name) => part == "" || part == name || part == "wide" && name == "shape"; if (Do("shape")) RiverShape();
    }

    static void RiverShape()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); Lake.Go(2); Console.WriteLine($"River: {Lake.Name}, made in {clock.ElapsedMilliseconds} ms"); if (Wide) RiverMap();
        float wet = 0, deepest = 0; for (float x = -200; x < 200; x += 0.5f) for (float z = -50; z < 50; z += 0.5f) { float d = Lake.Depth(x, z); if (Lake.FromShore(x, z) < 0) { wet += 0.25f; deepest = Math.Max(deepest, d); } }
        Check(deepest is > 4.5f and < 6.5f && wet is > 9000 and < 14000, $"400 m of river, {wet:0} square metres, {deepest:0.0} m at the deepest");
        // Through every cross-section goes the same water.
        var through = new List<float>(); foreach (float x in Enumerable.Range(0, 40).Select(i => -195f + i * 10)) { float q = 0; var a = River.Along(x); for (float n = -20; n < 34; n += 0.2f) { var p = River.At(x, n); float d = Lake.Depth(p); if (Lake.FromShore(p.X, p.Y) >= 0) continue; for (int k = 0; k < 8; k++) q += Vector2.Dot(Lake.Flow(p.X, p.Y, d * (k + 0.5f) / 8), a) * d / 8 * 0.2f; } through.Add(q); }
        Check(through.Min() > 0.7f * through.Average() && through.Max() < 1.3f * through.Average(), $"everywhere {through.Average():0.0} cubic metres a second go through ({through.Min():0.0} to {through.Max():0.0})");
        (float Top, float Bed) Mid(float x, float n) { var p = River.At(x, n); float d = Lake.Depth(p); return (Lake.Flow(p.X, p.Y, 0).Length(), Lake.Flow(p.X, p.Y, d - 0.06f).Length()); }
        foreach (var (name, x, n) in new[] { ("upper riffle", -170f, 1f), ("upper run", -112, 3), ("deep pool", -45, 5), ("tail-out", 6, 1), ("lower riffle", 28, -2), ("lower run", 90, 1.5f), ("lower pool", 146, 3) }) { var (top, low) = Mid(x, n); var edge = Mid(x, 0.93f * -13); Console.WriteLine($"      {name,-13} {Lake.Depth(River.At(x, n)):0.0} m deep, {top:0.00} m/s on top, {low:0.00} at the bed"); }
        var riffle = Mid(-170, 1); var pool = Mid(-45, 5); Check(riffle.Top is > 1 and < 2 && pool.Top is > 0.2f and < 0.6f, $"a riffle is fast and a pool slow: {riffle.Top:0.00} and {pool.Top:0.00} m/s"); Check(new[] { -112f, -45, 6, 90, 146 }.All(x => { var (t, l) = Mid(x, 2); return l < 0.6f * t; }), "at the bed the water goes less than 0.6 times as fast as on top");
        Check(new[] { -112f, 6, 90, 146 }.All(x => { float s = -Enumerable.Range(0, 200).Select(i => i * 0.1f).First(i => Lake.FromShore(River.At(x, -i).X, River.At(x, -i).Y) > -1); return Mid(x, s).Top < 0.65f * Mid(x, 2).Top; }), "and a metre from the bank less than 0.65 times");
        var big = River.Rocks.OrderByDescending(r => r.Wide).First(); var way = River.Along(big.At.X); float Near(float along) { var p = big.At + way * along; return Lake.Flow(p.X, p.Y, 0.1f).Length(); } Check(Near(3) < 0.45f * Near(-6), $"behind the largest boulder it is quiet: {Near(3):0.00} m/s, and {Near(-6):0.00} above it");
        // A leaf in the eddy goes round, and one in the middle of the river leaves.
        Vector2 Leaf(float x, float n, float seconds, out float turned) { var p = River.At(x, n); turned = 0; var c = River.At(-66, -10.8f); for (float s = 0; s < seconds; s += 0.1f) { var was = p - c; p += Lake.Flow(p.X, p.Y, 0) * 0.1f; var now = p - c; turned += MathF.Atan2(was.X * now.Y - was.Y * now.X, Vector2.Dot(was, now)); } return p; }
        var round = Leaf(-66, -8, 300, out float turns); var gone = Leaf(-100, 2, 300, out _); Check(Math.Abs(turns) > 6.28f && Vector2.Distance(round, River.At(-66, -10.8f)) < 16, $"a leaf in the back eddy goes round {Math.Abs(turns) / 6.283f:0.0} times in five minutes and stays"); Check(gone.X > -30, $"one in the run is carried {gone.X + 100:0} m down in that time");
        // Where one can walk.
        int Reach(float deep, float steady, Func<Vector2, bool> counts) { var seen = new HashSet<(int, int)>(); var go = new Queue<(int, int)>(); var s = Lake.DockStart; (int, int) K(Vector2 p) => ((int)MathF.Round(p.X * 2), (int)MathF.Round(p.Y * 2)); go.Enqueue(K(s)); seen.Add(K(s)); int n = 0; while (go.Count > 0) { var (i, j) = go.Dequeue(); var p = new Vector2(i / 2f, j / 2f); if (counts(p)) n++; foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var q = (i + a, j + b); if (!seen.Contains(q) && Lake.Walks(q.Item1 / 2f, q.Item2 / 2f, deep, steady)) { seen.Add(q); go.Enqueue(q); } } } return n; }
        bool North(Vector2 p) => Lake.FromShore(p.X, p.Y) > 1 && River.Across(p.X, p.Y) > 10; bool Wet(Vector2 p) => Lake.FromShore(p.X, p.Y) < 0; int boots = Reach(Lake.Boots, River.Steady, Wet), waders = Reach(Lake.Waders, River.Steady, Wet), staff = Reach(Lake.Waders, River.WithStaff, Wet);
        Check(Lake.Walks(Lake.DockStart.X, Lake.DockStart.Y, Lake.Boots) && waders > 1.15f * boots && staff > 1.15f * waders, $"one wades over {boots / 4} square metres in boots, {waders / 4} in waders, {staff / 4} with a staff as well"); Check(Reach(Lake.Boots, River.Steady, North) == 0 && Reach(Lake.Waders, River.WithStaff, North) > 0, "the far bank is only reached with a staff");
        Check(Lake.Haunts.All(h => Lake.Depth(h.At) > 0.6f) && Lake.Snags.All(s => s.Y < -0.4f), $"{Lake.Haunts.Length} places for old fish and {Lake.Snags.Length} trees, all in the water"); if (Wide || Lake.Haunts.Any(h => Lake.Depth(h.At) < 0.6f) || Lake.Snags.Any(s => s.Y > -0.4f)) { foreach (var h in Lake.Haunts) Console.WriteLine($"      {Lake.Depth(h.At):0.0} m, {Lake.Flow(h.At.X, h.At.Y, 0).Length():0.00} m/s  {h.Where}"); foreach (var s in Lake.Snags) Console.WriteLine($"      tree {s.X:0} {s.Z:0} {s.Y:0.0}"); }
        Lake.Go(0);
    }
}
