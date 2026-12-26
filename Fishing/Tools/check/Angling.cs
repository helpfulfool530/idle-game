using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>
/// One angler at one place for some minutes, with everything that it costs: every bait, hook, leader, lure and metre of line is counted. The long careers are made of
/// such outings. It waits in steps of a twentieth of a second and fights in sixtieths,
/// and the lake moves on ten times a second. That is several times as fast as <see cref="Go"/>, and lands the same fish.
/// </summary>
static partial class Program
{
    /// <summary>How somebody fishes: seconds until the strike, the brake as a share of what the weakest part bears, or simply shut, and how the rod is held against a run.</summary>
    sealed class Manner { public float React = 0.55f, Share = 0.72f; public bool Shut, Over; public Hand Hand = Hand.Beginner; /* how far the line may bow before it is mended, in metres */ public float Mends = -1; }

    sealed class Outing
    {
        public readonly List<Catch> Fish = new List<Catch>(); public int Casts, Baits, Hooks, Leaders, Floats, Weights, Lures, Balls, Lost, Spooled; public float Metres, Seconds, Fighting; public bool Rod, Reel;
        public void Add(Outing o) { Fish.AddRange(o.Fish); Casts += o.Casts; Baits += o.Baits; Hooks += o.Hooks; Leaders += o.Leaders; Floats += o.Floats; Weights += o.Weights; Lures += o.Lures; Balls += o.Balls; Lost += o.Lost; Spooled += o.Spooled; Metres += o.Metres; Seconds += o.Seconds; Fighting += o.Fighting; Rod |= o.Rod; Reel |= o.Reel; }
    }

    /// <summary>What the weakest part of a tackle bears, in kilograms.</summary>
    static float Bears(Trip t) => Math.Min(Math.Min(t.Rig.Leader.Strength * 0.92f, t.Barb.Strength), Math.Min(t.Rod.Load, Math.Min(t.Reel.Load, t.Reel.LineLoad)));

    /// <summary>What the fins do for somebody who wants to stay in a place in the float tube: with the back to it kick back, else turn.</summary>
    static Row Stay(Boat b, Vector2 at)
    {
        var d = at - b.At; if (d.Length() < 1.5f) return default; d = Vector2.Normalize(d); float along = -Vector2.Dot(d, b.Bow), across = Vector2.Dot(d, b.Right); return new Row { Ahead = along > 0.5f ? -1 : 0, Turn = along > 0.9f ? 0 : across > 0 ? -1 : 1 };
    }

    /// <summary>How deep in the water the model angler stands, or 0 for the bank.</summary>
    [ThreadStatic] static float Stands;

    [ThreadStatic] static bool Tell2, Staffed;
    static bool Holding(Trip t, Vector2 at) => t.Rig.Sinker.Grams > Fishing.Core.Trip.Needs(Lake.Flow(at.X, at.Y, Lake.Depth(at) - 0.05f).Length() / 0.5f, t.Reel.Line.Thick, 22);

    /// <param name="boat">The boat one sits in, or nothing for somebody on the bank.</param>
    /// <param name="spot">Where the bait should lie. A lure is thrown past it when there is a goal, and around it from a boat.</param>
    /// <param name="how">How the lure is worked. Nothing means that a bait waits.</param>
    /// <param name="walk">Somebody who spins from the bank walks along it between these two angles.</param>
    static Outing Angle(Trip t, Boat boat, Vector2 spot, Shoal goal, Func<Lure, float, Feel> how, (float From, float To) walk, float seconds, Manner m, Rand r, bool feed, Action<Trip, float> net = null)
    {
        var o = new Outing(); bool spin = how != null; var hand = spin ? how(t.Rig.Lure, t.Reel.Speed * 2.1f) : default; float brake = m.Shut ? 1 : Math.Min(1, m.Share * Bears(t) / t.Reel.MaxBrake), late = m.Hand == Hand.Practised ? 1.3f : 0.4f, far = m.Hand == Hand.Practised ? 0.45f : 0.85f;
        float pause = 0, strikeIn = -1, waited = 0, up = 0, off = 0, high = 0, side = 1, react = 0, aim = 0, lies = 0; var lift = new Lift(); int fan = r.Pick(8); t.Boat = boat; t.LostHook = t.LostFloat = false; t.Baited = false; t.Filled = false; int packed = 0;
        Vector2 aimed = default; Vector3 feet = default, axis = Vector3.UnitY, top = default; Vector2 way = Vector2.UnitX; float owed = 0; void Pass(float dt) { if ((owed += dt) < 0.1f) return; t.World.Step(owed); owed = 0; }
        if (!spin && boat == null && !Lake.Runs) { float a = MathF.Atan2(spot.Y, spot.X); var shore = Lake.ShorePoint(a) * 1.015f; if (Stands > 0) { var out_ = Vector2.Normalize(spot - shore); while (Lake.Depth(shore) < Stands && Vector2.Distance(shore, spot) > 9) shore += out_ * 0.1f; } if (Vector2.Distance(shore, spot) > t.Reach) spot = shore + Vector2.Normalize(spot - shore) * t.Reach * 0.95f; feet = new Vector3(shore.X, Stands > 0 ? Lake.Ground(shore.X, shore.Y) : Math.Max(0.1f, Lake.Ground(shore.X, shore.Y)), shore.Y); way = Vector2.Normalize(spot - shore); }
        bool river = Lake.Runs && boat == null, reels = false; float stand = spot.X, slack = 0, walked = 0; var goal0 = spot; void Stay2(float x, Vector2 near) { var p = River.Beside(new Vector2(x, River.At(x, River.Across(near.X, near.Y)).Y), m.Over); if (Stands > 0) for (int i = 0; i < 80 && Vector2.Distance(p, near) > 5; i++) { var q = p + Lake.Inward(p.X, p.Y) * 0.1f; if (!Lake.Walks(q.X, q.Y, Stands, Staffed ? River.WithStaff : River.Steady)) break; p = q; } feet = new Vector3(p.X, Lake.Ground(p.X, p.Y), p.Y); }
        if (river) { if (spin) goal0 = spot = goal != null ? goal.Home : River.At(walk.From, 1); stand = spot.X; Stay2(stand, spot); }
        if (boat != null) { boat.Lies = Berth.Afloat; if (!boat.Tube && boat.Anchor == Anchor.Up && Lake.Depth(boat.At) < 9) boat.Weigh(); } var stays = boat?.At ?? default;
        if (t.Doing == Doing.Fighting) (top, axis) = Held(feet, t.Fight.At, t.Rod.Kind.Length, 0, 0, 1.68f);   // The rod is taken from its rest with the fish on.
        if (feed && t.Way == Way.Float) { for (int i = 0; i < 2; i++) t.ThrowFeed(spot); o.Balls += 2; }
        while (o.Seconds < seconds || t.Doing == Doing.Fighting && o.Seconds < seconds + 600)
        {
            bool fights = t.Doing == Doing.Fighting; float dt = fights ? 1 / 60f : t.Doing == Doing.Ready || !spin ? 1 / 20f : 1 / 30f; o.Seconds += dt; if (boat != null) { boat.Step(dt, new Swell(t.World.Weather, o.Seconds), boat.Tube ? Stay(boat, stays) : default, t.Haul); feet = boat.Out(boat.Sits); }
            if (Two != null) { Two.Step(dt); if (Two.Wants && !fights && o.Seconds < seconds && !t.Biting) { if (t.Doing != Doing.Ready) t.BackIn(); t.News.Clear(); o.Seconds += Two.Tend(o.Seconds); pause = 2; continue; } }
            if (t.Doing == Doing.Ready)
            {
                if ((pause -= dt) > 0) { Pass(dt); t.Step(dt, new Hands { Feet = feet, Tip = feet + new Vector3(0, 3, 0), Axis = Vector3.UnitY }); continue; } if (t.Rod.Broken || t.Reel.Broken || o.Seconds > seconds) break;
                if (t.LostHook) { t.LostHook = false; o.Leaders++; if (spin) o.Lures++; else o.Hooks++; } if (t.LostFloat) { t.LostFloat = false; if (t.Way == Way.Bottom) o.Weights++; else o.Floats++; } if (!spin && !t.Baited) { t.Baited = true; o.Baits++; } if (feed && t.Way == Way.Bottom && t.Rig.Sinker.Feeds && !t.Filled) { if (packed-- <= 0) { packed = 2; o.Balls++; } t.Filled = true; }
                float power = r.Range(0.75f, 1); reels = false; slack = 0; if (river)
                {
                    // A float or a rolling bait starts above the place, so that it is down and natural when it gets there. A lure goes over it, and swings down through it.
                    if (walked > 0) { walked = 0; } if (spin) { stand = goal != null ? goal.Home.X - 6 + r.Range(-2, 2) : walk.From + (walk.To - walk.From) * (o.Casts / 4 % 9) / 8f; spot = goal != null ? goal.Home : River.At(stand + 6, r.Range(-2, 5)); } Stay2(stand, spot);
                    var to = spot; float reach = t.Reach + 2; if (!spin) { float flow = Lake.Flow(spot.X, spot.Y, 0).Length(), sinks = t.Way == Way.Bottom ? 1 : t.Rig.Depth / (0.2f + 0.055f * t.Rig.Float.Shot); float up2 = t.Way == Way.Bottom && Holding(t, spot) ? 0 : Math.Min(9, flow * (sinks + 1.5f) + (flow > 0.15f ? 2 : 0)); to = River.At(spot.X - up2, River.Across(spot.X, spot.Y) + r.Range(-0.5f, 0.5f)); if (Lake.FromShore(to.X, to.Y) > -0.6f || River.InSide(to.X, to.Y) != River.InSide(spot.X, spot.Y)) to = spot; }
                    var from2 = new Vector2(feet.X, feet.Z); if (Vector2.Distance(to, from2) > reach) to = from2 + Vector2.Normalize(to - from2) * reach * 0.97f; way = Vector2.Normalize(to - from2); aimed = to;
                }
                else if (spin && boat == null)
                {
                    float a = walk.From + (walk.To - walk.From) * (o.Casts / 5 % 9) / 8f; var shore = Lake.ShorePoint(a) * 1.012f; feet = new Vector3(shore.X, Math.Max(0.1f, Lake.Ground(shore.X, shore.Y)), shore.Y); way = Vector2.Transform(-Vector2.Normalize(shore), Matrix3x2.CreateRotation((o.Casts % 5 - 2) * 0.32f));
                    if (goal != null) { way = Vector2.Normalize(goal.Home - shore + new Vector2(r.Range(-3, 3), r.Range(-3, 3))); power = Math.Min(1, (Vector2.Distance(goal.Home, shore) + 5) / t.Reach); }
                }
                else if (spin) { way = new Vector2(MathF.Cos(fan * 0.785f), MathF.Sin(fan * 0.785f)); if (goal != null) { way = goal.Home - new Vector2(feet.X, feet.Z) + new Vector2(r.Range(-3, 3), r.Range(-3, 3)); power = Math.Clamp((way.Length() + 5) / t.Reach, 0.1f, 1); way = Vector2.Normalize(way); } fan += 3; }
                else if (boat != null) way = Vector2.Normalize(spot - new Vector2(feet.X, feet.Z) + new Vector2(0.01f, 0));
                axis = Vector3.Normalize(new Vector3(way.X, spin ? 0.35f : 0.55f, way.Y)); var tip = feet + new Vector3(0, boat != null ? 0.95f : 1.4f, 0) + axis * t.Rod.Kind.Length; if (!spin || river) power = Math.Clamp(Vector2.Distance(river ? aimed : spot, new Vector2(tip.X, tip.Z)) / t.Reach, 0.1f, 1);
                t.Cast(tip, way, power); o.Casts++; waited = 0; strikeIn = -1; continue;
            }
            var h = new Hands { Feet = feet, Brake = brake }; float height = boat != null ? 0.95f : 1.4f, eyes = height + 0.28f, longs = t.Rod.Kind.Length;
            if (fights)
            {
                o.Fighting += dt; var f = t.Fight; bool slips = f.Slip > 0.2f; float wantOff = 0, wantUp = 0; var d = f.At - feet; d.Y = 0;
                if (m.Hand != Hand.Beginner) { var v = f.Speed; v.Y = 0; float across = d.X * v.Z - d.Z * v.X; if (slips || v.Length() > 0.8f && Vector3.Dot(v, d) > 0) { react += dt; if (react > late) { if (react < late + 0.1f && MathF.Abs(across) > 0.15f * d.Length() * v.Length()) side = across > 0 ? -1 : 1; wantOff = side * far; } } else { react = 0; wantUp = 1; } }
                Lies(f, m.Hand, dt, ref lies); if (lies > 0) wantOff = lies % 8 < 4 ? 0.8f : -0.8f;
                off += Math.Clamp(wantOff - off, -dt * 1.6f, dt * 1.6f); high = lift.Step(dt, wantUp > 0 || f.Seconds < 0.35f, f.Pull / Fight.G / t.Rod.Load, f.Loose, f.Seconds < 0.35f); Follows(ref top, ref axis, Held(feet, f.At, longs, high, off, eyes), dt * 8);
                h.Wind = slips || f.Load > 0.88f ? 0 : 0.75f; if (f.Load > 0.8f && !m.Shut) h.Brake *= 0.85f; h.Net = f.Nettable(feet) && r.Next() < dt * 2;
                // Along the bank with it, as far as the bank goes.
                if (river && (lies > 3 || f.Loose < 0.05f && !slips && Math.Abs(f.At.X + Around(f) - feet.X) > (f.Tired ? 1 : 5))) { float x = Math.Clamp(feet.X + (lies > 3 ? 1 : Math.Sign(f.At.X + Around(f) - feet.X)) * 1.2f * dt, -River.End, River.End); feet = new Vector3(x, feet.Y, feet.Z); Stay2(x, new Vector2(f.At.X, f.At.Z)); walked += dt; }
            }
            else
            {
                off = 0; high = 0; lift = new Lift(); react = 0; if (t.Doing == Doing.Waiting) waited += dt; if (strikeIn > 0 && (strikeIn -= dt) <= 0 && t.Doing == Doing.Waiting) h.Strike = true; float jerk = 0;
                if (spin && t.Doing == Doing.Waiting) { float clock = waited - hand.Sink, round = hand.Stops + hand.Pause, on = clock < 0 ? 0 : clock % round; h.Wind = clock < 0 || on > hand.Stops ? 0 : hand.Wind; jerk = clock > 0 && on > hand.Stops && on < hand.Stops + 0.3f ? hand.Jerk : 0; }
                if (river && t.Doing == Doing.Waiting)
                {
                    float past = t.Float.X - Math.Max(feet.X, goal0.X), goes = spin ? 0 : t.Holds ? 0 : Vector2.Distance(new Vector2(t.Float.X, t.Float.Z), new Vector2(t.Bow[0].X, t.Bow[0].Y));
                    if (spin) { if (waited > hand.Sink) { float down = Vector2.Distance(new Vector2(t.Float.X, t.Float.Z), new Vector2(feet.X, feet.Z)); reels |= (t.Float.X - feet.X) > 0.88f * down && (slack += dt) > 2.5f || waited > 40; h.Wind = reels ? hand.Wind : t.Speed < 0.45f * t.Rig.Lure.Pace ? 0.35f : 0; } else h.Wind = 0; }
                    else if (t.Quiet > 1 && t.Visitors.Count == 0 && !t.Holds && past > Math.Min(16, 7 + 0.35f * t.Rig.Depth * 4) || !t.Baited || waited > 240) { if (Tell2) Console.WriteLine($"  back after {waited:0.0} s: float {t.Float.X:0.0} {River.Across(t.Float.X, t.Float.Z):0.0} feet {feet.X:0.0} goal {goal0.X:0.0} aimed {aimed.X:0.0} quiet {t.Quiet:0.0} holds {t.Holds} baited {t.Baited}"); t.BackIn(); pause = 5; t.News.Clear(); continue; }
                    if (t.Way == Way.Float && m.Mends > 0 && t.Tugs > m.Mends && !t.Biting) h.Mend = true;
                }
                else if (!spin && t.Doing == Doing.Waiting && (!t.Baited || waited > 240)) { t.BackIn(); pause = 6; t.News.Clear(); continue; }
                aim += (jerk * 1.4f - aim) * Math.Min(1, dt * 9); up = aim; if (spin) { axis = Vector3.Normalize(new Vector3(way.X, 0.35f + up, way.Y)); top = feet + new Vector3(0, height, 0) + axis * longs; } else (top, axis) = Held(feet, t.Float, longs, 0, 0, eyes);
            }
            h.Axis = axis; h.Tip = top; Pass(dt); float left = t.Reel.LineLeft; t.Step(dt, h); o.Metres += Math.Max(0, left - t.Reel.LineLeft);
            while (t.News.Count > 0)
            {
                var n = t.News.Dequeue(); if (Tell2) Console.WriteLine($"  {o.Seconds:0.0} {n.What} {n.Text} at {t.Float.X:0.0} {River.Across(t.Float.X, t.Float.Z):0.0}, feet {feet.X:0.0} {River.Across(feet.X, feet.Z):0.0}, aimed {aimed.X:0.0} {River.Across(aimed.X, aimed.Y):0.0}, line {t.LineOut:0.0}"); if (n.What == What.Taken) strikeIn = spin ? r.Range(0.35f, 0.8f) * m.React / 0.55f : m.React * r.Range(0.7f, 1.6f); if (n.What == What.Broke) { o.Lost++; pause = 25; if (n.Text.StartsWith("It took all")) o.Spooled++; } if (n.What == What.Lost) { o.Lost++; pause = 8; } if (n.What == What.BackIn) pause = Math.Max(pause, 1.5f);
                if (n.What == What.Landed) { o.Fish.Add(t.InHand); net?.Invoke(t, o.Seconds); t.BackIn(); t.News.Clear(); pause = 11; }
            }
        }
        if (t.Doing != Doing.Ready) { t.BackIn(); t.News.Clear(); } if (t.LostHook) { o.Leaders++; if (spin) o.Lures++; else o.Hooks++; } if (t.LostFloat) { if (t.Way == Way.Bottom) o.Weights++; else o.Floats++; } t.LostHook = t.LostFloat = false; o.Rod = t.Rod.Broken; o.Reel = t.Reel.Broken; return o;
    }
}
