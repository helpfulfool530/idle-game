using System;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>The float tube: how fast the fins push it, what the wind does with it, that it stays in the water, and what is caught from it.</summary>
static partial class Program
{
    static void Tubing()
    {
        Console.WriteLine("The float tube"); Lake.Go(1); const float dt = 1 / 60f; var still = new World(1 | Up, When(1 | Up, w => w < 0.8f));
        float Pace(float ahead, bool hard, out float turned) { var b = Out(still, Vector2.Zero); for (float t = 0; t < 20; t += dt) b.Step(dt, default, new Row { Ahead = ahead, Hard = hard }); turned = b.Head; return b.Speed.Length(); }
        float on = Pace(1, false, out _), back = Pace(-1, false, out _), quick = Pace(-1, true, out float off); Check(on is > 0.25f and < 0.5f && back > on * 1.15f && back < 0.75f && quick > back && quick < 0.95f && MathF.Abs(off) < 0.7f, $"fins push it {on:0.00} m/s ahead, {back:0.00} back, and {quick:0.00} in a hurry; an oar boat makes three times that");
        { var b = Out(still, Vector2.Zero); for (float t = 0; t < 3; t += dt) b.Step(dt, default, new Row { Turn = 1 }); float a = b.Head * 57.3f; Check(a is > 40 and < 170, $"three seconds of kicking to one side turn it by {a:0} degrees, to the right"); }
        {
            var w = new World(1 | Up, When(1 | Up, x => x > 4.5f && x < 6.5f)); var blow = new Vector2(MathF.Cos((float)w.Weather.WindAngle), MathF.Sin((float)w.Weather.WindAngle)); float least = 1; int drift = 0; for (int i = 0; i < 8; i++) { var b = Out(w, -8 * blow, i * 0.785f); for (float t = 0; t < 60; t += dt) b.Step(dt, default); least = MathF.Min(least, Vector2.Dot(b.Bow, blow)); if (Vector2.Dot(b.At, blow) > -5) drift++; }
            Check(drift == 8 && least > 0.8f, $"a wind of {w.Weather.Wind:0} m/s carries it off from every bearing, and turns its back to itself within a minute (the worst {MathF.Acos(M.Clamp(least, -1, 1)) * 57.3f:0} degrees off)");
            var c = Out(w, Vector2.Zero, 1.57f); var from = c.At; for (float t = 0; t < 60; t += dt) c.Step(dt, default, Stay(c, from)); Check(Vector2.Distance(c.At, from) < 4, $"with the fins one stays where one is in that wind, within {Vector2.Distance(c.At, from):0.0} m");
        }
        {
            var r = new Rand(5); int land = 0, stuck = 0; float shallow = 9; for (int i = 0; i < 60; i++) { var b = Out(still, Lake.ShorePoint(r.Range(0, 6.28f)) * 0.4f, r.Range(0, 6.28f)); for (float t = 0; t < 120; t += dt) b.Step(dt, default, new Row { Ahead = -1, Hard = true }); if (Lake.FromShore(b.At.X, b.At.Y) > 0) land++; shallow = MathF.Min(shallow, Lake.Depth(b.At)); if (!b.Ashore(out var to) || !Lake.Walks(to.X, to.Y, Lake.Boots)) stuck++; }
            Check(land == 0, $"sixty ways to the bank end in the water, the shallowest in {shallow:0.00} m"); Check(stuck <= 6, $"and at {60 - stuck} of them one can stand up");
            foreach (int k in new[] { 0, 1, 2, 3 }) { var b = new Boat(still, k, true); var by = b.At - b.Bow * 1.2f; if (!(Lake.Depth(b.At) is > 0.1f and < 0.6f && b.Reachable(by) && Lake.Walks(by.X, by.Y, Lake.Boots) && Vector2.Distance(b.At, Lake.DockStart) < 30)) Check(false, $"tube {k} lies {Vector2.Distance(b.At, Lake.DockStart):0} m from the granite in {Lake.Depth(b.At):0.00} m of water"); } { var a = new Boat(still, 0, true); var b = new Boat(still, 1, true); Check(Vector2.Distance(a.At, b.At) > 1.4f, $"it lies at the edge of the water, {Vector2.Distance(a.At, Lake.DockStart):0} m from the granite, and a friend's beside it"); }
            var s = Out(still, Vector2.Zero); s.Weigh(); Check(s.Anchor == Anchor.Up, "it has no anchor"); s.Leave(); Check(s.Lies == Berth.Landed, "and it stays where one leaves it");
        }
        const int trips = 144; foreach (var (name, way) in new[] { ("tarn, cricket", 0), ("tarn, maggot, deep", 0), ("tarn, worm", 0), ("tarn, spinner", 1) })
        {
            (float Fish, float Money) From(int where) { var all = Enumerable.Range(1, trips).AsParallel().Select(seed => { Lake.Go(1); var r = new Rand((ulong)seed); var w = new World(seed | Up, 24 + new[] { 6.0, 10, 15, 19.5 }[seed % 4]); var p = Plans.First(x => x.Name == name).Clone(); p.Boat = where == 2; Stands = where == 1 && way == 0 ? Lake.Waders : 0; var o = Fish(p, w, new OwnRod { Id = way == 0 ? "rod_heron" : "rod_kestrel" }, NewReel("reel_creek"), new Manner { Hand = Hand.Practised }, 900, seed, r, false); Stands = 0; return o; }).ToList(); float h = all.Sum(o => o.Seconds) / 3600; return (all.Sum(o => o.Fish.Count) / h, all.Sum(o => o.Fish.Sum(c => c.Price)) / h); }
            var bank = From(0); var wade = From(1); var tube = From(2); Console.WriteLine($"      {name}: from the bank {bank.Fish:0} fish and ${bank.Money:0} an hour, {(way == 0 ? $"in waders {wade.Fish:0} and ${wade.Money:0}, " : "")}from the float tube {tube.Fish:0} and ${tube.Money:0}");
        }
        Lake.Go(0);
    }
}
