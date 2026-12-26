using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>What the hands and ears notice: the sound of the brake, the throw, the lifting of the rod, the wheel.</summary>
static partial class Program
{
    static void Feels()
    {
        Sounds(); Throws(); Lifts();
    }

    static void Sounds()
    {
        // The same speed of the line gives the same clicks, however many pictures a second there are; and the speed that a fight tells is the true one.
        (int one, double all, Ratchet q) Heard(float speed, int fps) { var q = new Ratchet(); int n = 0; double all = 0; for (int i = 0; i < fps * 10; i++) { n += q.Step(1f / fps, speed); all += q.Rate / fps; } return (n, all, q); }
        var at = new[] { 30, 60, 144 }; foreach (float v in new[] { 0.1f, 0.3f, 1f, 2.7f }) { var h = at.Select(f => Heard(v, f)).ToArray(); double most = h.Max(o => o.all), least = h.Min(o => o.all); Check(most - least < 0.02 * most + 1 && h.Max(o => o.one) - h.Min(o => o.one) <= 1 + most * 0.01, $"line at {v} m/s clicks {h[0].all / 10:0.0}, {h[1].all / 10:0.0} and {h[2].all / 10:0.0} times a second at 30, 60 and 144 pictures; {h[1].one / 10f:0.0} of them singly, the row at a pitch of {h[1].q.Pitch:0.00}, loud {h[1].q.Loud:0.00}"); }
        var slow = Heard(0.3f, 60); var hard = Heard(2.7f, 60); Check(hard.all > 4 * slow.all && hard.q.Loud > slow.q.Loud * 2, $"a hard run is {hard.all / slow.all:0.0} times as fast to the ear as a creep");
        var runs = at.Select(fps =>
        {
            var r = new Rand(5); var (rod, reel, leader, hook) = Gear(1); var stand = Lake.DockStart + Lake.DockDir * (Lake.DockLength - 0.5f); var feet = new Vector3(stand.X, Lake.DockHeight, stand.Y); var to = feet + new Vector3(Lake.DockDir.X, 0, Lake.DockDir.Y) * 16; to.Y = -1; var (tip, axis) = Held(feet, to, rod.Kind.Length, 1);
            var f = new Fight(Species.Find("carp"), 5, to, Vector3.Distance(tip, to), rod, reel, leader, hook, r); var q = new Ratchet(); double told = 0, clicks = 0; float from = f.LineOut; for (int i = 0; i < fps * 8 && f.Over == Fight.End.None; i++) { f.Step(1f / fps, tip, axis, feet, 0, 0.3f); told += f.Slip / fps; q.Step(1f / fps, f.Slip); clicks += q.Rate / fps; }
            return (ran: f.LineOut - from, told, clicks);
        }).ToArray();
        Check(runs.All(q => Math.Abs(q.told - q.ran) < 0.03f * q.ran + 0.1f) && runs.Max(q => q.clicks) - runs.Min(q => q.clicks) < 0.04 * runs[0].clicks + 2, $"a carp that takes {runs[0].ran:0.0}, {runs[1].ran:0.0} and {runs[2].ran:0.0} m is heard with {runs[0].clicks:0}, {runs[1].clicks:0} and {runs[2].clicks:0} clicks, and the speed adds up to {runs[0].told:0.0}, {runs[1].told:0.0} and {runs[2].told:0.0} m");
    }

    /// <summary>The rod goes up and down softly, and a weight slows it.</summary>
    static void Lifts()
    {
        (float Takes, float First, float Last, float Most) Goes(bool up, float load, bool strikes = false, int fps = 60)
        {
            var l = new Lift(); float dt = 1f / fps, t = 0; if (!up) for (int i = 0; i < 4 * fps; i++) l.Step(dt, true); for (int i = 0; i < 2 * fps; i++) l.Step(dt, !up, load); float from = l.At, was = from, first = 0, last = 0, most = 0, last10 = up ? 0.97f : 0.03f;
            while (t < 4) { t += dt; float at = l.Step(dt, up, load, 0, strikes), v = Math.Abs(at - was) / dt; was = at; most = Math.Max(most, v); if (t <= 0.05f) first = Math.Max(first, v); if (up ? at >= last10 : at <= last10) { last = v; break; } }
            return (t, first, last, most);
        }
        foreach (int fps in new[] { 30, 60, 144 }) { var u = Goes(true, 0, false, fps); var d = Goes(false, 0, false, fps); Check(u.Takes > 0.5f && u.Takes < 0.72f && d.Takes > 0.8f && d.Takes < 1.08f, $"at {fps} pictures the rod is up after {u.Takes:0.00} s and down after {d.Takes:0.00} s"); }
        var a = Goes(true, 0); var b = Goes(false, 0); Check(a.First < 0.35f * a.Most && a.Last < 0.5f * a.Most && b.First < 0.35f * b.Most && b.Last < 0.5f * b.Most, $"it starts and ends softly: up {a.First:0.0}, {a.Most:0.0} and {a.Last:0.0}, down {b.First:0.0}, {b.Most:0.0} and {b.Last:0.0} a second");
        var h = Goes(true, 0.8f); Check(h.Takes > 1.4f * a.Takes, $"with a heavy fish it takes {h.Takes:0.00} s to raise it"); var s = Goes(true, 0, true); Check(s.First > 3 && s.Takes < 0.5f, $"a strike is at {s.First:0.0} a second at once and up after {s.Takes:0.00} s");
        { var l = new Lift(); for (int i = 0; i < 200; i++) l.Step(1 / 60f, true); for (int i = 0; i < 120; i++) l.Step(1 / 60f, false, 0.3f, 0.25f); Check(l.At > 0.97f, "with a line that hangs loose it waits up there"); }
    }

    static void Throws()
    {
        const float dt = 1 / 480f; var forward = new Vector3(0, 0, 1); float before = 0; foreach (float power in new[] { 0.1f, 0.5f, 1f }) foreach (float length in new[] { 2.1f, 4.2f })
        {
            var s = new Swing(); for (float p = 0; p < power; p += dt / 1.25f) s.Step(dt, p); float drawn = s.Back; s.Let(power); float t = 0, leaves = -1, best = 0, when = 0, back = 0; Vector3 was = default; for (int i = 0; t < 3; i++, t += dt) { if (s.Step(dt, 0)) leaves = t; back = MathF.Max(back, s.Back); var (at, turn) = Arms.RodAt(4, 0, s.Back, s.Forward, length); var tip = at + Vector3.Transform(forward, turn) * length; if (i > 0 && (tip.Z - was.Z) / dt > best) { best = (tip.Z - was.Z) / dt; when = t; } was = tip; }
            Check(MathF.Abs(leaves - when) < 0.05f && MathF.Abs(leaves - Swing.Wait(power)) < 0.01f && drawn < 0.35f && back > drawn + 0.25f && s.Back == 0 && s.Forward == 0, $"power {power * 100:0}%, a rod of {length} m: the line leaves {leaves:0.00} s after the button, {(leaves - when) * 1000:0} ms from where the tip is fastest ({best:0} m/s)"); Check(length > 3 || leaves > before, "a harder throw takes longer"); before = leaves;
        }
        // Where it lands: as before, when the line left from a place 1.6 m before the angler.
        var world = new World(7, 34); var feet = Lake.DockStart + Lake.DockDir * (Lake.DockLength - 0.5f); float off = 0; var fars = new List<string>(); foreach (float power in new[] { 0.15f, 0.5f, 1f }) for (int i = 0; i < 5; i++)
        {
            Trip Of() { var t = Trip(7, 34, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_10", "float_quill", Bait.RedWorm, 1.2f); return t; } var stands = feet + Lake.DockDir * 1.6f; var a = Of(); a.Cast(new Vector3(stands.X, 2.6f, stands.Y), Lake.DockDir, power); var b = Of(); b.Cast(new Vector3(feet.X, 4.4f, feet.Y) + new Vector3(Lake.DockDir.X, 0, Lake.DockDir.Y) * 2.7f, Lake.DockDir, power, stands); off = MathF.Max(off, Vector3.Distance(a.CastTo, b.CastTo)); if (i == 0) fars.Add($"{Vector2.Distance(new Vector2(b.CastTo.X, b.CastTo.Z), feet):0.0} m");
        }
        Check(off < 0.01f, $"a lob, half and full power land where they did: {string.Join(", ", fars)}");
    }
}
