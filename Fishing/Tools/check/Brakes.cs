using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>What the wheel does: the same fish on the same tackle, with the brake at different shares of what the weakest part bears, near and far.</summary>
static partial class Program
{
    struct Tug { public float Metres, Tired, Most, Slips; public Fight.End End; /* it broke, and not on a drowned tree; and that close to the angler */ public bool Broke, Near; }

    /// <summary>One fish that has just been hooked some metres away, held on a raised rod by somebody who winds whenever the brake is quiet, and never touches the setting.</summary>
    static Tug Tugged(string kind, float kg, int set, float share, float away, int seed, float seconds)
    {
        var r = new Rand((ulong)(seed * 7919 + (int)(kg * 1000))); var (rod, reel, leader, hook) = Gear(set); float bears = Shop.Bears(rod, reel, leader, hook), brake = Math.Min(1, share * bears / reel.MaxBrake);
        var stand = Lake.DockStart + Lake.DockDir * (Lake.DockLength - 0.5f); var feet = new Vector3(stand.X, Lake.DockHeight, stand.Y); var at = feet + Turned(new Vector3(Lake.DockDir.X, 0, Lake.DockDir.Y), r.Range(-0.5f, 0.5f)) * (rod.Kind.Length + away); at.Y = -Math.Min(1.2f, Lake.Depth(at.X, at.Z) * 0.8f);
        var (tip, axis) = Held(feet, at, rod.Kind.Length, 1); var f = new Fight(Species.Find(kind), kg, at, Vector3.Distance(tip, at) - 0.1f, rod, reel, leader, hook, r); const float dt = 1 / 60f; var o = new Tug { Tired = seconds }; float first = f.LineOut, most = first; int slips = 0, n = 0;
        while (f.Over == Fight.End.None && f.Seconds < seconds) { Follows(ref tip, ref axis, Held(feet, f.At, rod.Kind.Length, 1), dt * 8); f.Step(dt, tip, axis, feet, f.Slip > 0.2f ? 0 : 0.75f, brake); n++; if (f.Slip > 0.2f) slips++; if (f.Seconds < 8) most = Math.Max(most, f.LineOut); o.Most = Math.Max(o.Most, f.Load); if (f.Tired && o.Tired == seconds) { o.Tired = f.Seconds; break; } }
        o.Metres = most - first; o.Slips = (float)slips / Math.Max(1, n); o.End = f.Over; o.Broke = f.Over == Fight.End.Broke && !f.Snagged; o.Near = f.LineOut < 2.95f * rod.Kind.Length; return o;
    }

    /// <summary>Where the tip of a rod is and how the rod points while its angler looks at something: as the game holds it, low or raised, and turned to one side by "off" (in radians).</summary>
    static (Vector3 Tip, Vector3 Axis) Held(Vector3 feet, Vector3 at, float length, float raised, float off = 0, float eyes = 1.68f)
    {
        var eye = feet + new Vector3(0, eyes, 0); var d = at - eye; float flat = new Vector2(d.X, d.Z).Length(), pitch = Math.Clamp(MathF.Atan2(-d.Y, flat) * 180 / MathF.PI, -80, 80), yaw = MathF.Atan2(d.X, d.Z) - off; Vector3 Out(Vector3 v) => Vector3.Transform(v, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
        var hand = eye + Out(Vector3.Transform(Arms.Hand(raised), Quaternion.CreateFromAxisAngle(Vector3.UnitX, Arms.Trunk(pitch) * MathF.PI / 180))); float up = MathF.Max(Arms.Up(pitch, raised, length), MathF.Asin(Math.Clamp((0.3f - hand.Y) / length, -1, 1)) * 180 / MathF.PI) * MathF.PI / 180;
        float side = Arms.Aside(raised, length) * MathF.PI / 180; var axis = Out(new Vector3(MathF.Sin(side) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(side) * MathF.Cos(up))); return (Arms.Leant(hand + axis * length, axis, raised), axis);
    }
    /// <summary>Arms take a moment to follow.</summary>
    static void Follows(ref Vector3 tip, ref Vector3 axis, (Vector3 Tip, Vector3 Axis) to, float share) { tip = Vector3.Lerp(tip, to.Tip, Math.Min(1, share)); axis = Vector3.Normalize(Vector3.Lerp(axis, to.Axis, Math.Min(1, share))); }

    static void Brakes()
    {
        // A save from before knows only a share of the reel's own force. It must give line at about the same pull as it did.
        float worst = 0; int shut = 0, kept = 0; foreach (var reel in new[] { "reel_pebble", "reel_creek", "reel_osprey" }) foreach (var leader in new[] { "line_12", "line_14", "line_18", "line_22" }) for (float b = 0.05f; b < 1.01f; b += 0.05f)
        {
            var s = Save.New(3); s.Drag = 0; s.Brake = b; s.Reels[0].Id = reel; s.Rig.LeaderId = leader; float was = b * s.Reels[0].MaxBrake, bears = s.Bears; if (was > 1.3f * bears) { shut++; if (s.Slips < 1.25f * bears) worst = 9; } else if (was > 0.1f * bears) { kept++; worst = Math.Max(worst, Math.Abs(s.Slips - was) / bears); }
        }
        Check(worst < 0.01f && kept > 50, $"{kept} settings of older saves give line within {worst * 100:0.0}% of the leader of where they did, and {shut} that were far too tight still are");
        {
            var s = Save.New(3); int up = 0, down = 0; float last = 0; s.Turn(-40); last = s.Slips; float least = last / s.Bears; for (; up < 40; up++) { s.Turn(1); if (s.Slips <= last * 1.001f) break; last = s.Slips; } float most = s.Slips / s.Bears; for (; down < 40; down++) { s.Turn(-1); if (s.Slips >= last * 0.999f) break; last = s.Slips; }
            Check(least < 0.11f && most > 1.05f && up == down && up == Wheel.Steps - 1, $"with the first tackle {up} steps go from {least * 100:0}% to {most * 100:0}% of what the leader bears, and as many back");
        }
        foreach (var (kind, kg, set) in new[] { ("rainbow", 1.6f, 0), ("bass", 3.2f, 1), ("carp", 6f, 2) }) foreach (float away in new[] { 5f, 25f })
        {
            var by = new Dictionary<int, Tug[]>(); foreach (int s in new[] { 10, 25, 50, 75, 90, 110, 130 }) by[s] = Enumerable.Range(1, 40).AsParallel().Select(i => Tugged(kind, kg, set, s / 100f, away, i, 240)).ToArray();
            float Out(int s) => by[s].Average(q => q.Metres); float Till(int s) => by[s].Average(q => q.Tired); int Broke(int s) => by[s].Count(q => q.Broke) * 100 / 40; int Near(int s) => by[s].Count(q => q.Broke && q.Near); string Say(int s) => $"{s}%: {Out(s):0.0} m out, tired after {Till(s):0} s, load up to {by[s].Average(q => q.Most) * 100:0}%{(Broke(s) > 0 ? $", {Broke(s)}% break" : "")}";
            Console.WriteLine($"      {kind} of {kg} kg on {Sets[set].Name}, hooked {away} m from the tip | " + string.Join(" | ", by.Keys.Select(Say)));
            Check(Out(25) > 1.25f * Out(50) && Out(50) > 1.2f * Out(75) && Till(25) > 1.15f * Till(50) && Till(50) > 1.08f * Till(75), $"{kind}, {away} m: a quarter, a half and three quarters of what the leader bears are three different fights");
            if (away < 10) Check(Near(110) + Near(130) == 0, $"{kind}: within three lengths of the rod nothing breaks, even with the brake shut"); else Check(Broke(130) > 25 && Broke(75) == 0, $"{kind}: far out a brake that is too tight breaks it in {Broke(130)}%, and one at three quarters never");
        }
    }
}
