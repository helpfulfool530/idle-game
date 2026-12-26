using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Fishing.Core;

/// <summary>The rowing boat: how it goes, what holds and stops it, how one fishes from it, what it is worth, and how friends see it.</summary>
static partial class Program
{
    /// <summary>An hour of the first days at which the wind is as asked for.</summary>
    static double When(int seed, Func<float, bool> wind) { var sky = new Sky(seed); for (double h = 6; h < 2000; h += 0.5) if (wind(sky.At(h).Wind) && wind(sky.At(h + 0.3).Wind)) return h; throw new Exception("no such wind"); }

    static Boat Out(World w, Vector2 at, float head = 0) { var b = new Boat(w) { At = at, Head = head, Lies = Berth.Afloat }; return b; }

    /// <summary>Is the boat somewhere where no boat can be? Says what it touches.</summary>
    static string Stuck(Boat b)
    {
        foreach (float z in new[] { -1.9f, -1.2f, -0.4f, 0.4f, 1.1f, 1.6f, 1.9f }) foreach (int s in new[] { -1, 0, 1 })
        {
            var p = b.At + b.Bow * z + b.Right * (Boat.Half(z) * s); if (Lake.FromShore(p.X, p.Y) > 0.05f || Lake.Depth(p) < 0.03f) return $"land at {p.X:0.0},{p.Y:0.0}"; if (Lake.OnDock(p.X, p.Y, 0.05f)) return "the dock"; if (Math.Abs(z) < 1.8f && Lake.Lilies(p.X, p.Y) > 0.9f) return "thick lilies";
            
        }
        if (Lake.Wood.Any(p => b.Over(p, -0.02f))) return "a drowned tree"; return null;
    }

    /// <summary>An angler in a boat who fishes one place for some seconds, much as <see cref="Go"/> does from the bank. The boat lies at anchor unless it is to drift.</summary>
    static Tally Sit(Trip t, Boat b, Vector2 spot, float seconds, Rand r, bool feed = false, Func<Lure, float, Feel> how = null)
    {
        var tally = new Tally(); t.Boat = b; const float dt = 1 / 60f; float strikeIn = -1, pause = 0, waited = 0, up = 0; var axis = Vector3.UnitY; var hand = how == null ? default : how(t.Rig.Lure, t.Reel.Speed * 2.1f); int fan = r.Pick(8); b.Lies = Berth.Afloat; if (b.Anchor == Anchor.Up && Lake.Depth(b.At) < 9) b.Weigh(); if (feed) for (int i = 0; i < 3; i++) t.ThrowFeed(spot);
        for (float s = 0; s < seconds; s += dt)
        {
            tally.Seconds += dt; b.Step(dt, new Swell(t.World.Weather, s), default, t.Haul); var feet = b.Out(Boat.Seat); var aim = t.Doing == Doing.Fighting ? new Vector2(t.Fight.At.X, t.Fight.At.Z) : how != null ? b.At + new Vector2(MathF.Cos(fan * 0.785f), MathF.Sin(fan * 0.785f)) * 22 : spot; float jerk = 0; var way = new Vector3(aim.X - feet.X, 0, aim.Y - feet.Z); way = way.Length() < 0.1f ? Vector3.UnitZ : Vector3.Normalize(way);
            var h = new Hands { Feet = feet, Brake = 0.45f, Axis = Vector3.Normalize(way + new Vector3(0, t.Doing == Doing.Fighting ? 1.1f : how != null ? 0.35f + up : 0.55f, 0)) };
            if (t.Doing == Doing.Fighting) { tally.FightSeconds += dt; h.Wind = t.Fight.Load > 0.85f || t.Fight.Slip > 0.02f ? 0 : 0.8f; h.Net = t.Fight.Nettable(feet) && r.Next() < dt * 2; if (t.Fight.Load > 0.8f) h.Brake *= 0.8f; }
            if (t.Doing == Doing.Waiting && how != null) { float clock = waited - hand.Sink, round = hand.Stops + hand.Pause, on = clock < 0 ? 0 : clock % round; h.Wind = clock < 0 || on > hand.Stops ? 0 : hand.Wind; jerk = clock > 0 && on > hand.Stops && on < hand.Stops + 0.3f ? hand.Jerk : 0; } up += (jerk * 1.4f - up) * Math.Min(1, dt * 9);
            h.Axis = axis = Vector3.Normalize(Vector3.Lerp(axis, h.Axis, how != null && t.Doing != Doing.Fighting ? 1 : dt * 3)); h.Tip = feet + new Vector3(0, 0.95f, 0) + axis * t.Rod.Kind.Length;
            if (t.Doing == Doing.Ready) { if ((pause -= dt) <= 0) { t.Baited = true; t.Filled = feed; t.Cast(h.Tip, new Vector2(way.X, way.Z), how != null ? r.Range(0.75f, 1) : Math.Clamp(Vector2.Distance(spot, new Vector2(h.Tip.X, h.Tip.Z)) / t.Reach, 0.1f, 1)); tally.Casts++; waited = 0; strikeIn = -1; } }
            else if (t.Doing == Doing.Waiting) { waited += dt; if (strikeIn > 0 && (strikeIn -= dt) <= 0) { h.Strike = true; tally.Strikes++; strikeIn = -1; } if (how == null && (!t.Baited || waited > 240)) { t.BackIn(); pause = 6; } }
            t.World.Step(dt); t.Step(dt, h);
            while (t.News.Count > 0)
            {
                var n = t.News.Dequeue(); if (n.What == What.Taken) { tally.Bites++; strikeIn = 0.45f * r.Range(0.7f, 1.6f); } if (n.What == What.Hooked) tally.Hooked++; if (n.What == What.Broke) { tally.Broke++; pause = 25; } if (n.What == What.Lost) { tally.Tore++; pause = 8; } if (n.What == What.BackIn) { pause = Math.Max(pause, 1.5f); fan += 3; }
                if (n.What == What.Landed) { tally.Landed++; tally.Kg += t.InHand.Weight; tally.Money += t.InHand.Price; tally.Fish.Add(t.InHand); tally.By.TryGetValue(t.InHand.Kind, out int k); tally.By[t.InHand.Kind] = k + 1; Netted?.Invoke(t); t.BackIn(); pause = 9; }
            }
            t.Rod.Broken = t.Reel.Broken = false; if (t.Reel.LineLeft < 60) t.Reel.LineLeft = 150;
        }
        return tally;
    }

    static void Afloat(string part)
    {
        if (part == "" || part == "row") Rows(); if (part == "" || part == "fish") Angles(); if (part == "" || part == "lodge") Hires();
    }

    static void Rows()
    {
        const float dt = 1 / 60f; double calm = When(1, w => w < 0.8f), windy = When(1, w => w > 3.8f && w < 4.6f); var r = new Rand(3);
        // ---- the dock ----
        Lake.Go(0); for (int i = 0; i < 4; i++) { var b = new Boat(new World(1, calm), i); string s = Stuck(b); var beside = Lake.DockStart + Lake.DockDir * Vector2.Dot(b.At - Lake.DockStart, Lake.DockDir) + (i % 2 == 0 ? -1 : 1) * 0.7f * new Vector2(Lake.DockDir.Y, -Lake.DockDir.X); Check(s == null && b.Reachable(beside), $"place {i + 1} at the dock has {Lake.Depth(b.At):0.00} m of water, {(s ?? "free on all sides")}, and one can step in from the planks ({b.Beside(beside):0.00} m)"); b.Board(); for (int k = 0; k < 90; k++) b.Step(dt, default); Check(Stuck(b) == null && b.Ashore(out var to) && Lake.OnDock(to.X, to.Y), "  pushed off, it is still near enough to step out onto the dock"); }
        {
            // Stepping in and out, from everywhere on the dock that is near the boat, and from no place far from it.
            var d = Lake.DockDir; var side = new Vector2(d.Y, -d.X); int spots = 0, good = 0, far = 0, wrong = 0, tries = 0, outs = 0, back = 0; string bad = "";
            for (int i = 0; i < 4; i++)
            {
                var b = new Boat(new World(1, calm), i); float a = Vector2.Dot(b.At - Lake.DockStart, d);
                for (float u = 0.1f; u < Lake.DockLength; u += 0.2f) for (float v = -1.05f; v <= 1.06f; v += 0.15f) { bool can = b.Reachable(Lake.DockStart + d * u + side * v); if (Math.Abs(u - a) < Boat.Long / 2 + 1.8f) { spots++; if (can) good++; else bad = $", not at {u:0.0} {v:0.0} from place {i + 1}"; } else if (Math.Abs(u - a) > Boat.Long / 2 + 3) { far++; if (can) wrong++; } }
                for (int k = 0; k < 60; k++)
                {
                    b.Moor(); b.Board(); b.Speed = default; b.At += side * ((i % 2 == 0 ? -1 : 1) * r.Range(0, 1.1f)) + d * r.Range(-1.5f, 1); b.Head += r.Range(-0.5f, 0.5f); if (Stuck(b) != null) continue; tries++; if (!b.Ashore(out var to) || !Lake.OnDock(to.X, to.Y)) continue; outs++; b.Leave(); if (b.Reachable(to)) back++;
                }
            }
            Check(good == spots && wrong == 0 && far > 500, $"one can step in from {good} of {spots} places on the dock beside the boat, over its whole width, and from {wrong} of {far} places far from it{bad}"); Check(tries > 100 && outs == tries && back == outs, $"out onto the dock from {outs} of {tries} boats that lie loose beside it, and into the boat again from {back}");
        }
        // ---- rowing ----
        {
            var w = new World(1, calm); var b = Out(w, new Vector2(10, -40)); int strokes = 0; float turned; void Row(float s, Row row) { for (float t = 0; t < s; t += dt) { b.Step(dt, default, row); if (b.Caught) strokes++; } } var from = b.At; Row(12, new Row { Ahead = 1 }); float far = Vector2.Distance(from, b.At), quick = Vector2.Dot(b.Speed, b.Bow); int n = strokes; float lo = 9, hi = 0; for (int i = 0; i < 240; i++) { b.Step(dt, default, new Row { Ahead = 1 }); float v = Vector2.Dot(b.Speed, b.Bow); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            Check(n >= 5 && n <= 9 && far > 9 && far < 18 && Math.Abs(b.Head) < 0.12f, $"12 seconds at the oars are {n} strokes and {far:0.0} m, straight ahead to {b.Head * 57.3f:0} degrees; between strokes it runs from {lo:0.00} to {hi:0.00} m/s"); Check(hi - lo > 0.12f, "one feels each stroke");
            from = b.At; float when = 0; float start = b.Speed.Length(); while (b.Speed.Length() > start / 2) { Row(dt, default); when += dt; } Row(20, default); Check(when > 2 && when < 8 && Vector2.Distance(from, b.At) > 4, $"let alone, it glides on: half as fast after {when:0.0} s, and {Vector2.Distance(from, b.At):0.0} m in all");
            Row(12, new Row { Ahead = 1, Hard = true }); quick = 0; for (int i = 0; i < 240; i++) { Row(dt, new Row { Ahead = 1, Hard = true }); quick += Vector2.Dot(b.Speed, b.Bow) / 240; } Check(quick > 1.4f && quick < 2.2f, $"with all strength it makes {quick:0.00} m/s"); Row(15, default);
            float head = b.Head; Row(6, new Row { Turn = 1 }); turned = (b.Head - head) * 57.3f; Check(turned > 70 && turned < 200, $"6 seconds of turning to the right turn it by {turned:0} degrees"); Row(5, default); head = b.Head; Row(8, new Row { Ahead = 1, Turn = -1 }); Check(b.Head < head - 0.5f && b.Speed.Length() > 0.5f, $"ahead and left at once: {(b.Head - head) * 57.3f:0} degrees in 8 s, at {b.Speed.Length():0.0} m/s"); Row(12, default); from = b.At; var bow = b.Bow; Row(8, new Row { Ahead = -1 }); Check(Vector2.Dot(b.At - from, bow) < -3, $"it goes backward, too: {Vector2.Dot(b.At - from, bow):0.0} m in 8 s");
        }
        // ---- wind, waves and the anchor ----
        {
            var w = new World(1, windy); var here = new Vector2(0, -10); var b = Out(w, here); for (float t = 0; t < 60; t += dt) b.Step(dt, new Swell(w.Weather, t)); float gone = Vector2.Distance(b.At, here); var blows = new Vector2(MathF.Cos(w.Weather.WindAngle), MathF.Sin(w.Weather.WindAngle)); Check(gone > 6 && gone < 24 && Vector2.Dot(Vector2.Normalize(b.At - here), blows) > 0.8f, $"a wind of {w.Weather.Wind:0.0} m/s carries it {gone:0.0} m in a minute, downwind");
            float most = 0, least = 9, up = 0, down = 0; for (float t = 0; t < 60; t += dt) { b.Step(dt, new Swell(w.Weather, t)); most = Math.Max(most, Math.Abs(b.Roll)); up = Math.Max(up, b.Heave); down = Math.Min(down, b.Heave); least = Math.Min(least, Boat.Rail(0) + b.Heave - Math.Abs(b.Roll) * 0.71f); } Check(most > 0.02f && most < 0.13f && least > 0.2f, $"it rocks by {most * 57.3f:0.0} degrees and {(up - down) * 100:0} cm, and the rail stays {least * 100:0} cm above the water");
            float worst = 0; int held = 0, tried = 0; foreach (float deep in new[] { 1.2f, 3, 5, 7, 8.6f }) for (int k = 0; k < 4; k++)
            {
                Vector2 at; do at = Lake.ShorePoint(r.Range(0, 6.28f)) * r.Range(0.1f, 0.95f); while (Math.Abs(Lake.Depth(at) - deep) > 0.25f || Stuck(Out(w, at)) != null); b = Out(w, at, r.Range(0, 6.28f)); b.Weigh(); for (float t = 0; t < 25; t += dt) b.Step(dt, new Swell(w.Weather, t)); var a = b.AnchorAt; for (float t = 0; t < 240; t += dt) { b.Step(dt, new Swell(w.Weather, t)); worst = Math.Max(worst, Vector3.Distance(b.Out(Boat.Cleat), b.AnchorAt) - b.Rope); } tried++; if (b.Held && Vector3.Distance(a, b.AnchorAt) < 0.6f && b.Rope <= Boat.RopeLong) held++;
            }
            Check(held == tried && worst < 0.35f, $"at anchor it stays for four minutes in {held} of {tried} places from 1 to 9 m deep, and never more than {worst:0.00} m beyond its rope"); float went = Vector2.Distance(new Vector2(b.AnchorAt.X, b.AnchorAt.Z), b.At); b.Weigh(); float haul = 0; while (b.Anchor != Anchor.Up && haul < 60) { b.Step(dt, default); haul += dt; } Check(haul > 5 && haul < 25, $"hauling it in from {Lake.Depth(b.At):0.0} m takes {haul:0} s, and brings the boat over it first ({went:0.0} m)");
            var abyss = Vector2.Zero; for (float x = -60; x < 60; x += 2) for (float z = -45; z < 45; z += 2) if (Lake.Depth(x, z) > Lake.Depth(abyss)) abyss = new Vector2(x, z); b = Out(w, abyss); b.Weigh(); for (float t = 0; t < 20; t += dt) b.Step(dt, default); Check(!b.Held && b.Anchor == Anchor.Down, $"ten metres of rope do not reach the bottom at {Lake.Depth(abyss):0.0} m: it hangs, and the boat drifts"); for (float t = 0; t < 900 && !b.Bites; t += dt) b.Step(dt, default); Check(b.Bites || Lake.FromShore(b.At.X, b.At.Y) > -9, $"it takes hold where the wind brings the boat into {Lake.Depth(b.At):0.0} m");
        }
        // ---- what stops it ----
        {
            var log = new List<string>(); float bumps = 0, wild = 0; Parallel(60, i =>
            {
                var q = new Rand((ulong)i + 5); var w = new World(1 + i % 3, 30 + i * 3); Vector2 at; do at = Lake.ShorePoint(q.Range(0, 6.28f)) * q.Range(0.1f, 0.97f); while (Stuck(Out(w, at)) != null); var b = Out(w, at, q.Range(0, 6.28f)); var row = new Row(); float next = 0; string trouble = null;
                // Half of them make straight for something: a drowned tree, the dock, the lilies, the bank.
                Vector2 goal = i % 6 == 0 ? new Vector2(Lake.Snags[i % 14].X, Lake.Snags[i % 14].Z) : i % 6 == 1 ? Lake.DockStart + Lake.DockDir * q.Range(1, 15) : i % 6 == 2 ? Lake.ShorePoint(3.14f + q.Range(-0.3f, 0.3f)) * 0.9f : default; for (float t = 0; t < 300; t += dt)
                {
                    if ((next -= dt) < 0) { next = q.Range(1, 9); row = new Row { Ahead = q.Range(-0.6f, 1.6f), Turn = q.Next() < 0.4f ? q.Range(-1, 1) : 0, Hard = q.Next() < 0.5f }; } if (goal != default) { var to = goal - b.At; float off = (float)Math.IEEERemainder(Math.Atan2(to.X, to.Y) - b.Head, 2 * Math.PI); row = new Row { Ahead = 1, Turn = Math.Clamp(off * 2, -1, 1), Hard = true }; }
                    b.Step(dt, new Swell(w.Weather, t), row, i % 5 == 4 ? new Vector3(q.Range(-90, 90), 0, q.Range(-90, 90)) : default); trouble ??= Stuck(b); lock (log) { bumps = Math.Max(bumps, b.Bumped); wild = Math.Max(wild, b.Speed.Length()); }
                }
                lock (log) if (trouble != null) log.Add($"{i}: {trouble}");
            }); Check(log.Count == 0 && wild < 3, $"60 boats rowed about for five minutes each, on purpose against trees, dock, lilies and banks: {(log.Count == 0 ? "none went where a boat cannot go" : string.Join("; ", log.Take(5)))}, hardest bump {bumps:0.00}, fastest {wild:0.0} m/s");
            int found = 0, all = 0; var w0 = new World(1, calm); for (int i = 0; i < 40; i++) { float a = i * 0.157f; var at = Lake.ShorePoint(a); var b = Out(w0, at * (1 - 9 / at.Length()), a + 3.14f); b.Head = MathF.Atan2(at.X, at.Y); if (Stuck(b) != null) continue; for (float t = 0; t < 22; t += dt) b.Step(dt, default, new Row { Ahead = 1 }); for (float t = 0; t < 5; t += dt) b.Step(dt, default); all++; if (b.Ashore(out var to) && Lake.Ground(to.X, to.Y) > -0.45f) found++; } Check(found > all * 0.85f, $"rowed against the bank, one can step out at {found} of {all} places");
        }
    }

    static void Angles()
    {
        const float dt = 1 / 60f; double calm = When(1, w => w < 0.8f); var r = new Rand(3); Lake.Go(0);
        {
            float slip0 = 0, slip1 = 0, towed = 0, load0 = 0, load1 = 0; int won0 = 0, won1 = 0; const int n = 24; Parallel(n * 2, i =>
            {
                bool free = i % 2 == 0; var w = new World(1, calm); Vector2 at = new Vector2(20, 5 + i / 2 % 6); var b = Out(w, at, i); if (!free) { b.Weigh(); for (float t = 0; t < 12; t += dt) b.Step(dt, default); } var q = new Rand((ulong)(i / 2) + 40); var rod = new OwnRod { Id = "rod_kodiak" }; var reel = new OwnReel { Id = "reel_granite" }; reel.FillLine(Shop.Find(Shop.Lines, "line_28")); var feet = b.Out(Boat.Seat); var fish = new Vector3(at.X + 9, -2, at.Y); Vector3 Axis(Vector3 p) { var v = p - feet; v.Y = 0; return Vector3.Normalize(Vector3.Normalize(v) + new Vector3(0, 1.1f, 0)); } var axis = Axis(fish); var tip = feet + new Vector3(0, 0.95f, 0) + axis * 3.9f;
                var f = new Fight(Species.Find("carp"), 11, fish, Vector3.Distance(tip, fish), rod, reel, Shop.Find(Shop.Lines, "line_25"), Shop.Find(Shop.Hooks, "hook_6"), q) { Afloat = true }; float most = 0, sum = 0; int ticks = 0; var start = b.At; float moved = 0;
                while (f.Over == Fight.End.None && f.Seconds < 900 && !f.Nettable(feet)) { feet = b.Out(Boat.Seat); axis = Vector3.Normalize(Vector3.Lerp(axis, Axis(f.At), 0.05f)); tip = feet + new Vector3(0, 0.95f, 0) + axis * 3.9f; f.Step(dt, tip, axis, feet, f.Slip > 0.02f || f.Load > 0.85f ? 0 : 0.8f, 0.42f); b.Step(dt, default, default, Vector3.Normalize(f.At - tip) * f.Pull); if (f.Seconds < 60) { most = Math.Max(most, f.LineOut); sum += f.Pull; ticks++; if (f.Seconds < 30) moved = Vector2.Distance(start, b.At); } }
                lock (r) { if (free) { slip0 += most / n; towed += moved / n; load0 += sum / ticks / n; if (f.Over == Fight.End.None) won0++; } else { slip1 += most / n; load1 += sum / ticks / n; if (f.Over == Fight.End.None) won1++; } }
            }); Check(towed > 2.5f && towed < 25, $"a carp of 11 kg tows the boat {towed:0.0} m in half a minute"); Check(slip0 < slip1 * 0.92f && load0 <= load1 * 1.02f, $"which eases the pull: it takes {slip0:0} m of line instead of {slip1:0} m at anchor, with {load0:0} N instead of {load1:0} N; landed {won0} and {won1} of {n}");
        }
        {
            int n = 0, broke = 0, stuck = 0; var w = new World(1, calm); foreach (var (kind, kg) in new[] { ("shiner", 0.01f), ("perch", 0.2f), ("bullhead", 0.45f), ("bass", 0.9f), ("rainbow", 1.6f), ("rainbow", 3.2f), ("carp", 5f) }) foreach (float deep in new[] { 0.4f, 2, 4, 5.5f }) for (int i = 0; i < 12; i++)
            {
                var b = Out(w, new Vector2(0, 0), i); var save = Save.New(1); var rod = save.Rods[0]; var reel = save.Reels[0]; var feet = b.Out(Boat.Seat); var way = new Vector3(MathF.Cos(i), 0, MathF.Sin(i)); var axis = Vector3.Normalize(way + new Vector3(0, 1.4f, 0)); var tip = feet + new Vector3(0, 0.95f, 0) + axis * rod.Kind.Length; var at = feet + way * r.Range(-1, 3); at.Y = -deep; float far = Vector3.Distance(tip, at); if (far > 6.6f) continue;
                var t = new Trip(w, i) { Rod = rod, Reel = reel, Rig = save.Rig, Boat = b, Doing = Doing.Fighting }; t.Fight = new Fight(Species.Find(kind), kg, at, far, rod, reel, save.Rig.Leader, save.Rig.Hook, r) { Strength = kg < 1 ? 0.35f : 0.7f }; t.Tight(tip); n++;
                while (t.Doing == Doing.Fighting && t.Fight.Seconds < 60) { var v = t.Fight.At - feet; v.Y = 0; b.Step(dt, default, default, t.Haul); feet = b.Out(Boat.Seat); if (v.Length() > 0.3f) axis = Vector3.Normalize(Vector3.Lerp(axis, Vector3.Normalize(Vector3.Normalize(v) + new Vector3(0, 1.4f, 0)), 0.05f)); tip = feet + new Vector3(0, 0.95f, 0) + axis * rod.Kind.Length; var f = t.Fight; t.Step(dt, new Hands { Tip = tip, Axis = axis, Feet = feet, Wind = 1, Brake = 1 }); if (t.Doing == Doing.Ready && f.LineOut < 7 && (f.Over == Fight.End.Broke || f.Over == Fight.End.ToreOut)) broke++; } if (t.Doing == Doing.Fighting) stuck++;
            }
            Check(broke == 0, $"of {n} fish hoisted up beside the boat with the brake closed, from up to 5.5 m below it, {broke} broke something; {n - stuck} came in within a minute, wound in to the net from the seat");
        }
        {
            // Old and young, all ways of fishing, each hour of the day: from the bank and from the boat, at the places each reaches.
            Console.WriteLine("      way                 from the bank, $ and fish an hour   from the boat   from the boat, over deep water");
            float shoreBest = 0, boatBest = 0, shoreAll = 0, boatAll = 0; int ways = 0; foreach (var (name, way, bait, lure, rod, reel, leader, hook, sinker, up) in new[] { ("worm on the bottom", Way.Float, Bait.RedWorm, "", "rod_tamarack", "reel_osprey", "line_16", "hook_12", "sink_30", 0f), ("cricket near the top", Way.Float, Bait.Cricket, "", "rod_tamarack", "reel_osprey", "line_14", "hook_12", "sink_30", 0.7f), ("salmon egg, deep", Way.Float, Bait.SalmonEgg, "", "rod_tamarack", "reel_osprey", "line_16", "hook_10", "sink_30", 4.2f), ("feeder and crawler", Way.Bottom, Bait.Nightcrawler, "", "rod_basalt", "reel_granite", "line_22", "hook_8", "sink_60", 0f), ("spinner", Way.Spin, Bait.Spinner, "lure_spinner", "rod_cutbank", "reel_osprey", "line_18", "hook_8", "sink_30", 0f), ("plug", Way.Spin, Bait.Plug, "lure_plug", "rod_cutbank", "reel_osprey", "line_20", "hook_8", "sink_30", 0f), ("jig", Way.Spin, Bait.Jig, "lure_jig", "rod_cutbank", "reel_osprey", "line_20", "hook_8", "sink_30", 0f) })
            {
                var sums = new (float Money, int Fish)[3]; const int rounds = 16; Parallel(rounds * 3, i =>
                {
                    int kind = i % 3, round = i / 3; var q = new Rand((ulong)round * 31 + 7); double hours = 24 * (1 + round % 3) + new[] { 6.0, 10, 15, 19.5 }[round % 4]; var world = new World(1 + round, hours); var own = new OwnReel { Id = reel }; own.FillLine(Shop.Find(Shop.Lines, "line_22")); var t = new Trip(world, round) { Rod = new OwnRod { Id = rod }, Reel = own, Rig = new Rig { Bait = (int)bait, HookId = hook, LeaderId = leader, SinkerId = sinker, LureId = lure == "" ? "lure_spinner" : lure } }; float a = q.Range(0, 6.28f); Tally did;
                    if (way == Way.Spin && kind == 0) did = Spin(t, Right, null, a - 0.35f, a + 0.35f, 900, q);
                    else
                    {
                        Vector2 spot; do { a = q.Range(0, 6.28f); var s = Lake.ShorePoint(a); float out_ = kind == 2 ? q.Range(30, 60) : kind == 1 ? q.Range(8, 45) : way == Way.Bottom ? q.Range(12, 40) : q.Range(8, 16); spot = s * Math.Max(0.05f, 1 - out_ / s.Length()); } while (Lake.Depth(spot) < (kind == 2 ? 5 : 1)); float bed = Lake.Depth(spot); t.Rig.Depth = Math.Clamp(up > 0 ? Math.Min(up, bed - 0.06f) : bed - 0.06f, 0.3f, 6);
                        if (kind == 0) did = Go(t, spot, 900, 0.45f, 0.45f, q, false, way == Way.Bottom); else { Vector2 at; int tries = 0; do at = spot + new Vector2(q.Normal(), q.Normal()) * 7; while (tries++ < 200 && (Vector2.Distance(at, spot) < 6.5f || Lake.Depth(at) < 0.5f || Stuck(Out(world, at)) != null)); if (way != Way.Spin) did = Sit(t, Out(world, at, a), spot, 900, q, way == Way.Bottom);
                            else { did = new Tally(); for (int leg = 0; leg < 3; leg++) { var part = Sit(t, Out(world, at, a), spot, 260, q, false, Right); t.BackIn(); did.Money += part.Money; did.Landed += part.Landed; world.Step(40); at += Vector2.Normalize(new Vector2(q.Normal(), q.Normal())) * 25; if (Lake.Depth(at) < (kind == 2 ? 5 : 1) || Stuck(Out(world, at)) != null) at = spot; } } }
                    }
                    lock (sums) { sums[kind].Money += did.Money * 4 / rounds; sums[kind].Fish += did.Landed; }
                }); ways++; shoreBest = Math.Max(shoreBest, sums[0].Money); boatBest = Math.Max(boatBest, Math.Max(sums[1].Money, sums[2].Money)); shoreAll += sums[0].Money; boatAll += sums[1].Money; Console.WriteLine($"      {name,-22} ${sums[0].Money,4:0} {sums[0].Fish * 4f / rounds,5:0}                       ${sums[1].Money,4:0} {sums[1].Fish * 4f / rounds,5:0}     ${sums[2].Money,4:0} {sums[2].Fish * 4f / rounds,5:0}"); Check(sums[1].Fish + sums[2].Fish > 6, "  it catches from the boat");
            }
            Check(boatAll < shoreAll * 1.2f && boatBest < shoreBest * 1.35f, $"the bank stays worth it: ${shoreAll / ways:0} an hour there, ${boatAll / ways:0} from the boat");
        }
    }

    static void Hires()
    {
        var r = new Rand(3); Lake.Go(0);
        {
            var w = new World(2, 34); var b = Out(w, Vector2.Zero); var s = new Sounder(w); var perch = w.Shoals.All.First(q => q.Kind.Id == "perch" && Lake.Depth(q.At) > 1.5f); int with = 0, without = 0, pings = 0; float worst = 0; b.At = perch.At + b.Bow * 1.6f; for (int i = 0; i < 400; i++) if (s.Step(0.05f, b)) { pings++; if (s.Last.Marks.Count(m => Math.Abs(m.Deep - perch.Depth) < 1) > 0) with++; worst = Math.Max(worst, Math.Abs(s.Last.Deep - Lake.Depth(b.At - b.Bow * 1.6f))); }
            Vector2 empty; do empty = Lake.ShorePoint(r.Range(0, 6.28f)) * r.Range(0.1f, 0.8f); while (w.Shoals.All.Any(q => Vector2.Distance(q.At, empty) < 9)); b.At = empty + b.Bow * 1.6f; for (int i = 0; i < 400; i++) if (s.Step(0.05f, b) && s.Last.Marks.Count > 0) without++; Check(with > pings * 0.9f && without < pings * 0.08f && worst < 0.01f, $"the sounder marks a shoal in {with} of {pings} pings, and shows bubbles in {without} where there is none; it knows the depth, {Lake.Depth(empty):0.0} m, and {typeof(Sounder.Mark).GetFields().Length} things of a fish: its depth and how loud it echoes");
        }
        // ---- the lodge and the save ----
        {
            var json = new JsonSerializerOptions { IncludeFields = true, AllowTrailingCommas = true }; var save = Save.New(3); string text = JsonSerializer.Serialize(save, json); foreach (string f in new[] { "BoatDay", "OwnBoat", "Sounder" }) text = System.Text.RegularExpressions.Regex.Replace(text, $"\"{f}\":[^,}}]+,?", ""); var old = JsonSerializer.Deserialize<Save>(text, json); Check(!text.Contains("BoatDay") && old.BoatDay == -1 && !old.OwnBoat && !old.Sounder && !old.MayRow(12) && old.Money == save.Money && old.Rods.Count == 1, "a save from before the boat opens, and has none");
            save.Money = 20000; Check(!save.HireBoat(30) && !save.BuyBoat() && !save.BuySounder() && save.Money == 20000, "a newcomer gets no boat"); foreach (var k in Species.All) { var p = save.Page(k.Id); p.Caught = 3; p.Heaviest = k.Largest; } save.Delivered = 50; for (int i = 0; i < 12; i++) save.Tales.Add(new Tale { Number = i, Met = 1, Kind = "carp", Name = "x" }); Check(save.HireBoat(30) && save.MayRow(47.9) && !save.MayRow(48.1) && Math.Abs(save.Money - 20000 + Save.Hire) < 0.01f && save.HireBoat(40) && Math.Abs(save.Money - 20000 + Save.Hire) < 0.01f, "an old hand pays once for the day, and the day ends at midnight"); Check(save.BuyBoat() && save.MayRow(500) && !save.BuyBoat() && save.BuySounder(), "one's own is there every day"); var again = JsonSerializer.Deserialize<Save>(JsonSerializer.Serialize(save, json), json); Check(again.OwnBoat && again.Sounder && again.BoatDay == 1, "and all of it is saved");
            int far = 0, any = 0, change = 0; for (int seed = 1; seed <= 20; seed++) for (int moon = 0; moon < 4; moon++) { var w = new World(seed, 10 + moon * Shoals.Stay); foreach (var s in w.Shoals.All.Where(s => s.Old)) { any++; if (Lake.FarOut(s.Home)) far++; } } Check(far > any * 0.03f && far < any * 0.2f, $"{100f * far / any:0}% of the old fish keep to places far out, where the boat goes ({change})"); Check(Lake.Haunts.Count(h => Lake.FarOut(h.At)) >= 4 && Lake.Haunts.Where(h => Lake.FarOut(h.At)).All(h => Lake.Depth(h.At) > 5), "places far out: " + string.Join(", ", Lake.Haunts.Where(h => Lake.FarOut(h.At)).Select(h => $"{h.Where} ({Lake.Depth(h.At):0.0} m)")));
        }
        // ---- two players ----
        {
            var world = new World(4, 30); using var host = Party.Host(world, "Dana"); var guest = Party.Join(Party.Pack(System.Net.IPAddress.Loopback, host.Port, host.Key), "Ann"); Boat mine = null, theirs = null; float far = 0, jump = 0, turn = 0; int seen = 0; var show = new Boat(world, 1); Vector2 last = default; float gap = 0;
            for (float t = 0; t < 16; t += 0.02f)
            {
                world.Step(0.02f); guest.World?.Step(0.02f); if (guest.World != null && theirs == null) { mine = Out(world, new Vector2(0, -20)); theirs = Out(guest.World, new Vector2(12, -20), 1); } Stance Of(Boat b, float x) => b == null ? new Stance { Kind = 255 } : new Stance { Feet = b.Out(Boat.Seat), Kind = 255, Boat = b.Lies, BoatAt = b.At, BoatHead = b.Head, Oars = new Vector4(b.Swing[0], b.Dip[0], b.Swing[1], b.Dip[1]), AtOars = b.Rowing, Anchored = b.Anchor != Anchor.Up, AnchorAt = b.AnchorAt };
                if (theirs != null) { theirs.Step(0.02f, default, new Row { Ahead = 1, Turn = t % 6 > 4 ? 1 : 0 }); mine.Step(0.02f, default, default); } host.Step(0.02f, Of(mine, 0)); guest.Step(0.02f, Of(theirs, 1)); System.Threading.Thread.Sleep(4);
                if (host.Mates.Count == 1 && host.Mates[0].Now.Aboard && host.Mates[0].Before.Aboard) { show.Follow(host.Mates[0]); if (seen++ > 10) { float step = Vector2.Distance(last, show.At); jump = Math.Max(jump, step); gap = Math.Max(gap, Vector2.Distance(show.At, theirs.At)); turn = Math.Max(turn, (float)Math.Abs(Math.IEEERemainder(show.Head - theirs.Head, 2 * Math.PI))); far = Math.Max(far, Math.Abs(show.Swing[0])); } last = show.At; }
            }
            Check(seen > 400 && jump < 0.08f && gap < 0.4f && turn < 0.15f && far > 0.4f, $"a friend's boat is seen to move without a jump: at most {jump * 100:0.0} cm in a frame, {gap:0.00} m behind, and its oars swing"); Check(guest.Mates.Count == 1 && guest.Mates[0].Now.Aboard && Vector2.Distance(guest.Mates[0].Now.BoatAt, mine.At) < 0.3f, "and each sees the other's boat"); guest.Dispose();
        }
        Lake.Go(0); { var b = new Boat(new World(1 | 1 << 16, 30)); Check(!b.Ashore(out _), "Marten Tarn has no boat"); } Lake.Go(0);
    }

    static void Parallel(int n, Action<int> work) => System.Threading.Tasks.Parallel.For(0, n, work);
}
