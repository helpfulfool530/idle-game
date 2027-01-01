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
        bool Do(string name) => part == "" || part == name || part == "wide" && name == "shape"; if (Do("shape")) RiverShape(); if (Do("drift")) RiverDrift(); if (Do("fish")) RiverFish(); if (Do("fights")) RiverFights(false); else if (part == "sturgeon") RiverFights(true);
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

    /// <summary>One cast from the south bank to a place, with nothing done but waiting, and mending when it is asked for. Says what the rig did in each second.</summary>
    static List<(float X, float Across, float Drag, float Bowed, float Speed, float Water, bool Holds, float Lure, float Life)> Lies(Trip t, float standX, Vector2 to, float seconds, bool mends, float wind = 0)
    {
        var l = new List<(float, float, float, float, float, float, bool, float, float)>(); var p = River.Beside(new Vector2(standX, 0), false); var feet = new Vector3(p.X, Lake.Ground(p.X, p.Y), p.Y); var way = Vector2.Normalize(to - p); var (tip, axis) = Held(feet, new Vector3(to.X, 0, to.Y), t.Rod.Kind.Length, 0, 0, 1.68f); t.Baited = true;
        t.Cast(tip, way, Math.Clamp(Vector2.Distance(to, new Vector2(tip.X, tip.Z)) / t.Reach, 0.1f, 1)); float waits = 0, next = 0; var was = default(Vector2); const float dt = 1 / 30f; for (float s = 0; s < seconds + 20 && waits < seconds; s += dt)
        {
            t.World.Shoals.All.Clear(); (tip, axis) = Held(feet, t.Float, t.Rod.Kind.Length, 0, 0, 1.68f); var h = new Hands { Feet = feet, Tip = tip, Axis = axis, Brake = 0.5f }; if (t.Doing == Doing.Waiting) { waits += dt; if (mends && t.Tugs > 0.35f) h.Mend = true; h.Wind = wind; } t.Step(dt, h); if (t.Doing == Doing.Ready) break; if (t.Doing != Doing.Waiting || waits < next) continue;
            var at = new Vector2(t.Float.X, t.Float.Z); if (next > 0) l.Add((at.X, River.Across(at.X, at.Y), t.Drag, t.Bowed, Vector2.Distance(at, was) / 1, Lake.Flow(at.X, at.Y, 0).Length(), t.Holds, t.Speed, t.Life)); was = at; next += 1;
        }
        t.BackIn(); t.News.Clear(); return l;
    }

    static void RiverDrift()
    {
                Lake.Go(2); Trip Float(string reel, string rod, string line, float deep) => Trip(3 | Down, 34, rod, reel, line, "line_16", "hook_8", "float_drift", Bait.Roe, deep);
        var drags = new List<float>();
        // A float close by, on a short line, goes with the water. Far out over fast water the line bows, and drags it.
        foreach (var (name, x, near, far, deep) in new[] { ("upper run", -124f, -5f, 2f, 1.5f), ("tail-out", 0, -6, 2, 0.8f), ("lower run", 82, -5, 3, 1.5f) })
        {
            string Row(string what, List<(float X, float Across, float Drag, float Bowed, float Speed, float Water, bool Holds, float Lure, float Life)> l) { var q = l.Skip(3).ToList(); return $"{what} {q.Average(a => a.Drag):0.00} m/s of drag, bow {q.Average(a => a.Bowed):0.0} m, {l.Count} s and {(l.Count > 0 ? l[^1].X - l[0].X : 0):0} m"; }
            var close = Lies(Float("reel_creek", "rod_riffle", "line_16", Math.Min(deep, 0.7f)), x, River.At(x + 1, near - 1), 11, false); var left = Lies(Float("reel_creek", "rod_riffle", "line_16", deep), x, River.At(x - 3, far), 25, false); var mended = Lies(Float("reel_creek", "rod_riffle", "line_16", deep), x, River.At(x - 3, far), 25, true); var pin = Lies(Float("reel_millwheel", "rod_meander", "line_16", deep), x, River.At(x - 3, far), 25, true);
            Console.WriteLine($"      {name}: {Row("close by", close)}; {Row("far, left alone", left)}; {Row("mended", mended)}; {Row("long rod and centre-pin", pin)}"); float D(List<(float X, float Across, float Drag, float Bowed, float Speed, float Water, bool Holds, float Lure, float Life)> l) => l.Skip(3).Average(a => a.Drag);
            Check(D(close) < 0.12f, $"{name}: a float close by keeps the speed of the water"); drags.Add(D(left)); Check(D(left) > 1.4f * D(mended), $"{name}: far out the bow drags it, {D(left):0.00} m/s, and mending helps, {D(mended):0.00}"); Check(D(pin) < D(mended) * 1.02f, $"{name}: long rod and centre-pin drag least, {D(pin):0.00}");
        }
        Check(drags.Count(d => d > 0.08f) >= 2, "that is enough for fish to see it");
        // What holds where.
        var weights = Shop.Sinkers.Select(s => s.Id).ToArray(); foreach (var (name, x, n) in new[] { ("deep pool", -45f, 2f), ("lower pool", 146, 1), ("upper run", -112, 1), ("tail-out", 6, 0) })
        {
            var held = new List<string>(); var swept = new List<string>(); float least = 999; foreach (var s in Shop.Sinkers.GroupBy(s => s.Grams).Select(g => g.First()).OrderBy(s => s.Grams))
            {
                var t = Trip(3 | Down, 34, "rod_obsidian", "reel_osprey", "line_25", "line_20", "hook_6", "float_cork", Bait.Shrimp, 1); t.Rig.SinkerId = s.Id; var l = Lies(t, x, River.At(x, n), 40, false); if (l.Count == 0) continue; bool stays = l[^1].Holds && Math.Abs(l[^1].X - l[Math.Min(3, l.Count - 1)].X) < 1; if (stays) { held.Add($"{s.Grams:0}"); least = Math.Min(least, s.Grams); } else swept.Add($"{s.Grams:0} (after {l.Count} s {l[^1].X - x:0} m down, {-Lake.FromShore(River.At(l[^1].X, l[^1].Across).X, River.At(l[^1].X, l[^1].Across).Y):0} m from the bank)");
            }
            Console.WriteLine($"      {name}, bed {Lake.Flow(River.At(x, n).X, River.At(x, n).Y, Lake.Depth(River.At(x, n)) - 0.05f).Length():0.00} m/s: grams that hold {string.Join(" ", held)}; that do not {string.Join(", ", swept)}"); if (name == "deep pool") Check(least <= 30, "in the pool 30 g hold"); if (name == "upper run") Check(least is > 12 and <= 180, "in the run 12 g roll along the bed, and there is a weight that holds"); if (name == "tail-out") Check(least > 45, "in the tail-out a feeder is swept");
        }
        // Lures swing.
        foreach (string id in new[] { "lure_spinner", "lure_swing", "lure_flutter", "lure_kingplug", "lure_spoon" })
        {
            string rod = id == "lure_kingplug" ? "rod_tidewater" : "rod_talon"; var t = Trip(3 | Down, 34, rod, "reel_osprey", "line_25", "line_22", "hook_6", "float_cork", Bait.Shrimp, 1); t.Rig.LureId = id; float x = -120; var l = Lies(t, x, River.At(x + 6, 5), 45, false); var end = l[^1]; float alive = l.Take(20).Average(a => a.Life); Console.WriteLine($"      {id}: from {l[0].Across:0.0} to {end.Across:0.0} m across, {end.X - x:0} m down, {l.Count} s, {l.Take(20).Average(a => a.Lure):0.00} m/s through the water, life {alive:0.00}");
            if (Wide) Console.WriteLine("        " + string.Join(" ", l.Select(a => $"{a.X - x:0.0},{a.Across:0.0}/{a.Water:0.0}/{a.Lure:0.0}")));
            if (id is "lure_swing" or "lure_flutter" or "lure_kingplug") Check(end.Across < l[0].Across - 7 && alive > 0.5f, $"{id} swings over to the angler's bank, and lives on the way");
        }
        Lake.Go(0);
    }

    /// <summary>Ways to fish the river, for the checks and the careers.</summary>
    static Trip RiverTrip(int seed, double hours, string rod, string reel, string leader, string hook, string fl, Bait bait, float deep, string sinker = "sink_30", string lure = null) { var t = Trip(seed | Down, hours, rod, reel, Shop.Find(Shop.Reels, reel).LineId, leader, hook, fl, bait, deep); t.Rig.SinkerId = sinker; if (lure != null) t.Rig.LureId = lure; return t; }

    static void RiverFish()
    {
        if (Wide) { Lake.Go(2); foreach (var (x, n, id) in new[] { (-46f, 3f, "sink_60"), (92, -4, "") }) { var t = RiverTrip(1, 100, id == "" ? "rod_tamarack" : "rod_obsidian", id == "" ? "reel_creek" : "reel_osprey", "line_12", "hook_12", "float_reed", Bait.RedWorm, 1, id == "" ? "sink_30" : id); Tell2 = true; Console.WriteLine($"{x} {n}: depth {Lake.Depth(River.At(x, n)):0.0}, reach {t.Reach:0.0}, holding {(id != "" && Holding(t, River.At(x, n)))}"); Angle(t, null, River.At(x, n), null, null, default, 60, new Manner(), new Rand(3), false); Tell2 = false; } Lake.Go(0); return; }
        Lake.Go(2); Console.WriteLine("Runs by the day, as a share of the fullest:"); foreach (var k in Species.All.Where(k => k.Runs)) Console.WriteLine($"      {k.Name,-10} {string.Join(" ", Enumerable.Range(0, 25).Select(d => { var sky = new Sky(3, false, true); return $"{Runs.Of(k, 3, d * 6, sky):0.0}"; }))}");
        void Tell(string what, List<Outing> l) { float h = l.Sum(o => o.Seconds) / 3600; var f = l.SelectMany(o => o.Fish).ToList(); Console.WriteLine($"      {what,-44} {f.Count / h,5:0.0} fish, {f.Sum(c => c.Weight) / h,5:0.0} kg, ${f.Sum(c => c.Price) / h,4:0} an hour, lost {l.Sum(o => o.Lost) / h:0.0}, {l.Sum(o => o.Casts) / h:0} casts; {string.Join(", ", f.GroupBy(c => c.Kind).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count() / h:0.0} (to {g.Max(c => c.Weight):0.0})"))}"); }
        List<Outing> With(Func<int, Trip> make, float x, float n, Func<Lure, float, Feel> how, Manner m, int many = 48, float stands = 0) => Enumerable.Range(1, many).AsParallel().Select(i => { Stands = stands; var t = make(i); var p = River.At(x, n); if (how == null && t.Rig.Depth < 0) t.Rig.Depth = Math.Max(0.3f, Lake.Depth(p) + t.Rig.Depth); var o = Angle(t, null, p, null, how, (x - 10, x + 10), 900, m, new Rand((ulong)(i * 31 + 7)), false); Stands = 0; return o; }).ToList(); double At(int i) => 24 * (1 + i * 7 % 150) + new[] { 6.0, 10, 15, 19.5 }[i % 4];
        var plain = new Manner { React = 0.5f, Hand = Hand.Practised }; var mends = new Manner { React = 0.5f, Hand = Hand.Practised, Mends = 0.5f }; float Rate(List<Outing> l) => l.Sum(o => o.Fish.Count) / (l.Sum(o => o.Seconds) / 3600);
        float alone = 0, helped = 0; foreach (var (name, x, n) in new[] { ("upper run", -112f, 6f), ("tail-out", 2, 6), ("lower run", 92, 6) })
        {
            var left = With(i => RiverTrip(i, At(i), "rod_riffle", "reel_creek", "line_16", "hook_8", "float_drift", Bait.Roe, -0.3f), x, n, null, plain); var kept = With(i => RiverTrip(i, At(i), "rod_riffle", "reel_creek", "line_16", "hook_8", "float_drift", Bait.Roe, -0.3f), x, n, null, mends); Tell($"{name}, roe, line left alone", left); Tell($"{name}, roe, line mended", kept); Check(Rate(kept) > 0.95f * Rate(left), $"{name}: mending brings more bites"); alone += Rate(left); helped += Rate(kept);
        }
        Check(helped > 1.1f * alone, $"mending the line brings {100 * (helped / alone - 1):0} % more fish over the three places");
        Tell("pool, roe under a large float", With(i => RiverTrip(i, At(i), "rod_riffle", "reel_creek", "line_16", "hook_8", "float_steel", Bait.Roe, -0.4f), -52, 1, null, mends)); Tell("lower run, worm, thin, small hook", With(i => RiverTrip(i, At(i), "rod_tamarack", "reel_creek", "line_12", "hook_12", "float_reed", Bait.RedWorm, -0.15f), 92, -4, null, mends)); Tell("bank slack, maggot", With(i => RiverTrip(i, At(i), "rod_tamarack", "reel_creek", "line_10", "hook_16", "float_quill", Bait.Maggot, -0.08f), -66, -9, null, mends));
        Tell("upper run, split shot rolling, roe", With(i => RiverTrip(i, At(i), "rod_dipper", "reel_osprey", "line_18", "hook_6", "float_quill", Bait.Roe, 1, "sink_12"), -110, 0, null, plain)); Tell("pool, 60 g, crawler", With(i => RiverTrip(i, At(i), "rod_obsidian", "reel_osprey", "line_20", "hook_6", "float_quill", Bait.Nightcrawler, 1, "sink_60"), -46, 3, null, plain));
        Tell("pool, sturgeon set, smelt", With(i => RiverTrip(i, At(i), "rod_anvil", "reel_windlass", "line_50", "hook_7_0", "float_quill", Bait.Smelt, 1, "sink_180"), -48, 4, null, plain, 96)); Tell("lower pool, sturgeon set, shrimp", With(i => RiverTrip(i, At(i), "rod_anvil", "reel_windlass", "line_50", "hook_7_0", "float_quill", Bait.Shrimp, 1, "sink_180"), 148, 3, null, plain, 96));
        foreach (string lure in new[] { "lure_spinner", "lure_swing", "lure_flutter" }) Tell($"upper run, {lure}", With(i => RiverTrip(i, At(i), "rod_kestrel", "reel_osprey", "line_20", "hook_8", "float_quill", Bait.Roe, 1, "sink_30", lure), -112, 0, Right, plain)); Tell("lower run, jig", With(i => RiverTrip(i, At(i), "rod_kestrel", "reel_osprey", "line_18", "hook_8", "float_quill", Bait.Roe, 1, "sink_30", "lure_jig"), 92, 0, Right, plain));
        Tell("tail-out, salmon set, plug", With(i => RiverTrip(i, At(i), "rod_tidewater", "reel_breaker", "line_36", "hook_2_0", "float_quill", Bait.Roe, 1, "sink_30", "lure_kingplug"), 0, 0, Right, plain, 96)); Tell("pool, salmon set, plug", With(i => RiverTrip(i, At(i), "rod_tidewater", "reel_breaker", "line_36", "hook_2_0", "float_quill", Bait.Roe, 1, "sink_30", "lure_kingplug"), -50, 0, Right, plain, 96));
        Lake.Go(0);
    }

    /// <summary>Hooked fish in the current: who lands what with which tackle, and how long it takes.</summary>
    /// <summary>Seconds since the angler has noticed that the fish lies on the bed. A practised one lays the rod over to one side and then to the other; a beginner waits.</summary>
    static void Lies(Fight f, Hand hand, float dt, ref float since) { if (!f.Sulking) since = -(hand == Hand.Beginner ? 9 : 1.5f); else since += dt; }
    static float Around(Fight f) => f.Strength < 0.4f && River.Across(f.At.X, f.At.Z) > 15 ? 9 : 0;
    static void RiverFights(bool sturgeon)
    {
        Lake.Go(2); Console.WriteLine("Fights in the current"); float ashore = 0; var told = new List<(float Seconds, float Sulked, int Leaps, float Far, int Lain, int Runs)>(); (float Won, float Seconds, float Walk, float Most, string How) Fought(string kind, float kg, float x, string rod, string reel, string line, string leader, string hook, Hand hand, int many = 60)
        {
            var all = Enumerable.Range(1, many).AsParallel().Select(i =>
            {
                var k = Species.Find(kind); var r = new Rand((ulong)(i * 7919 + 13)); var own = new OwnRod { Id = rod }; var spool = new OwnReel { Id = reel }; spool.FillLine(Shop.Find(Shop.Lines, line)); bool still = !Lake.Runs; var at2 = still ? Lake.ShorePoint(1.2f) * 0.62f : River.At(x, r.Range(-1, 4)); var at = new Vector3(at2.X, -Lake.Depth(at2) + 0.3f, at2.Y); var p = still ? Lake.ShorePoint(1.2f) * 1.012f : River.Beside(at2, false); var feet = new Vector3(p.X, Lake.Ground(p.X, p.Y), p.Y); var h0 = Held(feet, at, own.Kind.Length, 1, 0, 1.68f); var tie = Shop.Find(Shop.Lines, leader); var barb = Shop.Find(Shop.Hooks, hook);
                var f = new Fight(k, kg, at, Vector3.Distance(h0.Item1, at) - 0.15f, own, spool, tie, barb, r); float bears = Math.Min(Math.Min(tie.Strength * 0.92f, barb.Strength), Math.Min(own.Load, Math.Min(spool.Load, spool.LineLoad))), brake = Math.Min(1, 0.72f * bears / spool.MaxBrake), walk = 0, far = 0, lies = 0, sulked = 0, lay = -9; int leaps = 0, runs = 0, lain = 0; var last = Mood.Run; var (top, axis) = h0; float start = feet.X, off = 0, high = 1, on = 0, beached = 0;
                for (float s = 0; s < 3600 && f.Over == Fight.End.None; s += 1 / 60f)
                {
                    bool slips = f.Slip > 0.2f; if (!still && (lies > 3 || f.Loose < 0.05f && !slips && Math.Abs(f.At.X + Around(f) - feet.X) > (f.Tired ? 1 : 5))) { float nx = Math.Clamp(feet.X + (lies > 3 ? 1 : Math.Sign(f.At.X + Around(f) - feet.X)) * 0.02f, -River.End, River.End); var q = River.Beside(new Vector2(nx, 0), false); feet = new Vector3(nx, Lake.Ground(q.X, q.Y), q.Y); walk += 0.02f; } far = Math.Max(far, f.LineOut);
                    float want = hand != Hand.Beginner && slips ? 0.45f : 0; Lies(f, hand, 1 / 60f, ref lies); if (lies > 0) want = lies % 8 < 4 ? 0.8f : -0.8f; sulked += f.Sulking ? 1 / 60f : 0; if (f.Sulking && lay < f.Seconds - 0.1f) lain++; leaps += f.Mood == Mood.Jump && last != Mood.Jump ? 1 : 0; runs += f.Mood == Mood.Run && f.LineOut > 25 && last != Mood.Run ? 1 : 0; last = f.Mood; if (f.Sulking) lay = f.Seconds; off += Math.Clamp(want - off, -0.027f, 0.027f); Follows(ref top, ref axis, Held(feet, f.At, own.Kind.Length, high, off, 1.68f), 0.13f); f.Step(1 / 60f, top, axis, feet, slips || f.Load > 0.88f ? 0 : 0.75f, f.Load > 0.8f ? brake * 0.85f : brake); if (!still) { float edge = Lake.FromShore(f.At.X, f.At.Z); beached = edge > 0.3f && f.LineOut > 7 ? beached + 1 / 60f : 0; on = Math.Max(on, beached); } if (f.Nettable(feet)) { lock (told) ashore = Math.Max(ashore, on); lock (told) told.Add((f.Seconds, sulked, leaps, far, lain, runs)); return (true, f.Seconds, walk, far, "netted"); }
                } return (false, f.Seconds, walk, far, f.Over == Fight.End.None ? $"never ends, {f.At.X:0} {River.Across(f.At.X, f.At.Z):0} feet {feet.X:0}, {f.LineOut:0} m, strength {f.Strength:0.0}" : $"{f.Over}{(f.Snagged ? " on wood" : "")}");
            }).ToList(); return (all.Average(a => a.Item1 ? 1f : 0), all.Average(a => a.Item2), all.Average(a => a.Item3), all.Average(a => a.Item4), string.Join(", ", all.Where(a => !a.Item1).GroupBy(a => a.Item5).Select(g => $"{g.Key} {g.Count()}")));
        }
        // A sturgeon of the usual size takes 3 to 5 minutes, and something happens on the way. Only the very large take longer.
        float Middle(IEnumerable<float> l) { var a = l.OrderBy(v => v).ToList(); return a.Count == 0 ? 0 : a[a.Count / 2]; } float Part(IEnumerable<float> l, float p) { var a = l.OrderBy(v => v).ToList(); return a.Count == 0 ? 0 : a[Math.Min(a.Count - 1, (int)(a.Count * p))]; }
        float great = 0; foreach (var hand in new[] { Hand.Practised, Hand.Beginner }) foreach (var (set, rod, reel, line, leader, hook) in new[] { ("sturgeon set", "rod_anvil", "reel_windlass", "line_60", "line_60", "hook_7_0"), ("bottom rod", "rod_basalt", "reel_granite", "line_28", "line_25", "hook_2_0") }) foreach (float kg in new[] { 5f, 9, 15, 26, 40, 55 })
        {
            if (set == "bottom rod" && (kg > 26 || hand == Hand.Beginner)) continue; told.Clear(); var q = Fought("sturgeon", kg, -46, rod, reel, line, leader, hook, hand, 200); float mid = Middle(told.Select(t => t.Seconds)) / 60, leaps = (float)told.Average(t => t.Leaps); Console.WriteLine($"      {hand,-9} {set,-12} {kg,3:0} kg: {q.Won * 100,3:0}% landed, {Part(told.Select(t => t.Seconds), 0.1f) / 60:0.0} / {mid:0.0} / {Part(told.Select(t => t.Seconds), 0.9f) / 60:0.0} min, on the bed {told.Average(t => t.Lain):0.0} times, {Middle(told.Select(t => t.Sulked)):0} s, {leaps:0.0} jumps, {told.Average(t => t.Runs):0.0} long runs, {Middle(told.Select(t => t.Far)):0} m (to {told.Max(t => t.Far):0}); {q.How}");
            if (hand == Hand.Practised && set == "sturgeon set") { if (kg is > 6 and < 20) Check(mid is >= 3 and <= 5, $"a sturgeon of {kg:0} kg takes {mid:0.0} minutes"); if (kg == 26) Check(mid is > 3 and < 6.5f, $"one of {kg:0} kg {mid:0.0}"); if (kg == 55) great = q.Won; if (kg is > 6 and < 30) Check(leaps > 0.3f && Middle(told.Select(t => t.Sulked)) > 4, $"it jumps {leaps:0.0} times and lies on the bed for {Middle(told.Select(t => t.Sulked)):0} s"); }
        }
        Check(ashore < 1.5f, $"no fish swims into the bank: at most {ashore:0.0} s, at the mouths of the side channel"); if (sturgeon) { Lake.Go(0); return; }
        var won = new Dictionary<(string, float, bool, string), float>(); var sets = new[] { ("first tackle", "rod_alder", "reel_pebble", "line_16", "line_12", "hook_8"), ("river float", "rod_riffle", "reel_creek", "line_20", "line_16", "hook_6"), ("long drift", "rod_meander", "reel_millwheel", "line_25", "line_25", "hook_2"), ("salmon set", "rod_tidewater", "reel_breaker", "line_40", "line_36", "hook_2_0"), ("sturgeon set", "rod_anvil", "reel_windlass", "line_60", "line_60", "hook_7_0") };
        foreach (var (kind, kgs) in new[] { ("sculpin", new[] { 0.03f }), ("whitefish", new[] { 0.5f }), ("cutthroat", new[] { 0.5f, 1.5f }), ("smallmouth", new[] { 0.6f, 1.9f }), ("coho", new[] { 4f, 7.4f }), ("steelhead", new[] { 4f, 8, 13 }), ("chinook", new[] { 8f, 17, 28 }), ("sturgeon", new[] { 9f, 26, 55 }) })
            foreach (float kg in kgs) foreach (float x in kind == "sturgeon" ? new[] { -46f } : new[] { -46f, 90 }) foreach (int water in Wide ? new[] { 0, 2 } : new[] { 2 }) { if (water == 0 && x > 0) continue; Lake.Go(water);  string row = $"      {kind,-10} {kg,5:0.00} kg {(water == 0 ? "lake" : x < 0 ? "pool" : "run"),-5}"; foreach (var (name, rod, reel, line, leader, hook) in sets) { if (name == "sturgeon set" && kind != "sturgeon" || kg < 1 && name.EndsWith("set") || kg > 9 && name == "first tackle") continue; var q = Fought(kind, kg, x, rod, reel, line, leader, hook, Hand.Practised, kg > 10 ? 24 : 40); row += $" | {q.Won * 100,3:0}% {q.Seconds / 60:0.0} min {q.Most:0} m{(q.How == "" ? "" : ", " + (Wide || q.How.Contains("never") ? q.How : ""))}"; won[(kind, kg, x < 0, name)] = q.Won; if (kg <= 1 && q.Won < 0.93f) Check(false, $"a {kind} of {kg:0.00} kg is easy with the {name}"); } Console.WriteLine(row); }
        float Of(string kind, float kg, bool pool, string set) => won.TryGetValue((kind, kg, pool, set), out float w) ? w : 0; Check(Of("steelhead", 8, false, "long drift") > 0.9f && Of("steelhead", 13, false, "salmon set") > 0.85f && Of("chinook", 28, true, "salmon set") > 0.85f && great > 0.8f, "with the right set out of the case the largest are landed more than eight times in ten");
        Check(Of("steelhead", 8, false, "first tackle") < 0.75f && Of("chinook", 17, false, "river float") < 0.75f, "with light tackle they are a gamble"); Lake.Go(0);
    }
}
