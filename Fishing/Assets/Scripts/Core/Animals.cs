using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    public enum Beast { Osprey, Deer, Otter }

    /// <summary>One visit of an animal: when it begins, in hours of the lake, how many real seconds it lasts, and a number that decides the rest.</summary>
    public struct Visit { public Beast Kind; public double From; public float Long; public ulong Seed; public bool Is(in Visit o) => Kind == o.Kind && Seed == o.Seed && Long > 0; }

    /// <summary>
    /// The animals that come to the lake now and then. When they come, and where they go, follows from the lake's number and
    /// its clock alone, so friends see the same ones. Only a deer looks at where people stand: it stops, stares and flees.
    /// </summary>
    public sealed class Animals
    {
        const float Tick = 0.1f;
        readonly World world; readonly Func<Vector2, Vector2, Vector2> push; int planned = int.MinValue; float paced; double clock = double.NaN; readonly List<Visit> visits = new List<Visit>(); float scareIn;
        public readonly OspreyWay Osprey = new OspreyWay(); public readonly DeerWay Deer = new DeerWay(); public readonly OtterWay Otter = new OtterWay();
        public World Of => world;

        /// <param name="push">Keeps a walking animal out of the trunks: from, to, and the answer where it may go.</param>
        public Animals(World world, Func<Vector2, Vector2, Vector2> push = null) { this.world = world; this.push = push ?? ((a, b) => b); }

        /// <summary>One real second in hours of the lake, however long its days are.</summary>
        double Second => Sky.HoursPerSecond * Math.Max(0.05, world.Pace);

        // ---- when ----

        /// <summary>The visits of one day. An osprey about twice, a deer on most mornings and evenings, an otter once or twice; more of them where a day is longer, so that one waits as long for the next.</summary>
        public static List<Visit> Plan(int seed, int day, float pace = 1)
        {
            var r = new Rand((ulong)((uint)seed * 7919u + (uint)day * 104729u + 11)); var all = new List<Visit>(); int parts = Math.Clamp((int)Math.Round(1 / Math.Max(0.05f, pace)), 1, 4);
            void Add(Beast k, float from, float to, float often, float seconds) { float step = (to - from) / parts; for (int i = 0; i < parts; i++) { float at = r.Range(from + i * step, from + (i + (parts > 1 ? 0.7f : 1)) * step); if (r.Next() < often) all.Add(new Visit { Kind = k, From = day * 24.0 + at, Long = seconds, Seed = (ulong)((uint)seed * 31u + (uint)day * 977u) * 64 + (ulong)all.Count }); } }
            Add(Beast.Osprey, 6.3f, 9, 0.7f, 170); Add(Beast.Osprey, 10.2f, 13.5f, 0.7f, 170); Add(Beast.Osprey, 15, 18.6f, 0.7f, 170);
            Add(Beast.Deer, 5.1f, 6.7f, 0.75f, 230); Add(Beast.Deer, 18.2f, 19.9f, 0.75f, 230); Add(Beast.Otter, 7.2f, 11.5f, 0.7f, 125); Add(Beast.Otter, 15.5f, 20.2f, 0.7f, 125); return all;
        }

        /// <summary>The next visit of a kind from now on, for tests.</summary>
        public Visit Next(Beast kind, int skip = 0) { for (int d = Sky.Day(world.Hours); ; d++) foreach (var v in Plan(world.Seed, d, world.Pace)) if (v.Kind == kind && v.From > world.Hours && skip-- <= 0) return v; }

        // ---- each frame ----

        /// <param name="people">Where everybody stands.</param>
        public void Step(float dt, List<Vector2> people)
        {
            // A guest's clock is set by the host's every now and then. The animals must not jump with it, so they catch up little by little.
            double gone = world.Hours - clock; if (!(Math.Abs(gone) < 3 * Second)) clock = world.Hours; else { clock += dt * Second; clock += (world.Hours - clock) * (world.Follows ? Math.Min(1, 0.6 * dt) : 1); }
            int day = Sky.Day(clock); if (day != planned || world.Pace != paced) { planned = day; paced = world.Pace; visits.Clear(); visits.AddRange(Plan(world.Seed, day, paced)); }
            Visit osprey = default, deer = default, otter = default;
            foreach (var v in visits)
            {
                double t = (clock - v.From) / Second; if (t < 0 || t > v.Long) continue; if (v.Kind == Beast.Osprey && world.Sky.At(v.From).Rain > 0.45f) continue;
                if (v.Kind == Beast.Osprey) osprey = v; else if (v.Kind == Beast.Deer) deer = v; else otter = v;
            }
            Osprey.Go(osprey, Since(osprey), world); Deer.Go(deer, Since(deer), dt, people, push, world.Follows); Otter.Go(otter, Since(otter), dt, people);

            // Whoever leads the lake tells the fish. The otter troubles the shoals around it, the osprey one place for a moment.
            if (world.Follows) return; scareIn -= dt;
            if (Osprey.Struck) world.Do(new Deed { What = Deed.Kind.Scare, Shoal = -1, At = new Vector2(Osprey.Dive.X, Osprey.Dive.Z), A = 9, B = 0.8f });
            if (Otter.Here && scareIn <= 0) { scareIn = 1.5f; world.Do(new Deed { What = Deed.Kind.Scare, Shoal = -1, At = new Vector2(Otter.Now.At.X, Otter.Now.At.Z), A = 11, B = 0.45f }); }
        }

        float Since(in Visit v) => v.Long > 0 ? (float)((clock - v.From) / Second) : -1;

        internal static float Turn(float from, float to) => (float)Math.IEEERemainder(to - from, 2 * Math.PI);
        internal static float Ease(float x) => x <= 0 ? 0 : x >= 1 ? 1 : x * x * (3 - 2 * x);
        internal static int Index(float t, int n, out float part) { float k = M.Clamp(t / Tick, 0, n - 1.001f); int i = (int)k; part = k - i; return i; }
        internal const float Every = Tick;
    }

    /// <summary>An osprey's visit: over the trees, round in circles, a stop in the air, the dive, and away, about half the time with a fish.</summary>
    public sealed class OspreyWay
    {
        /// <summary>One moment. Yaw is where it faces. The rest goes from 0 to 1: how hard it beats its wings, hangs on the spot, tucks its wings in, holds out its feet, lies in the water, shakes itself.</summary>
        public struct Moment { public Vector3 At, Speed; public float Yaw, Beat, Hang, Tuck, Feet, Wet, Shake, Bank; }

        Visit visit; readonly List<Moment> way = new List<Moment>(); float before = -1;
        public bool Here { get; private set; } public Moment Now { get; private set; } public Vector3 Dive { get; private set; } public float DiveAt { get; private set; } public float Time { get; private set; }
        /// <summary>It caught something, and holds it from the dive on.</summary>
        public bool Lucky { get; private set; } public bool Holds => Lucky && Time > DiveAt + 0.4f;
        /// <summary>True in the one frame in which it hits the water.</summary>
        public bool Struck { get; private set; } public ulong Seed => visit.Seed;

        public void Go(in Visit v, float t, World world)
        {
            Struck = false; if (v.Long <= 0) { Here = false; before = -1; visit = default; return; }
            if (!visit.Is(v)) { visit = v; before = -1; Make(world); }
            Time = t; Here = t < (way.Count - 1) * Animals.Every; if (!Here) return;
            int i = Animals.Index(t, way.Count, out float f); Moment a = way[i], b = way[i + 1]; float L(float x, float y) => x + (y - x) * f;
            Moment y = way[Math.Max(0, i - 1)], z = way[Math.Min(way.Count - 1, i + 2)]; bool hits = Math.Abs(t - DiveAt) < 0.25f;   // Into the water there is no curve.
            Now = new Moment { At = hits ? Vector3.Lerp(a.At, b.At, f) : Curve(y.At, a.At, b.At, z.At, f), Speed = Vector3.Lerp(a.Speed, b.Speed, f), Yaw = a.Yaw + Animals.Turn(a.Yaw, b.Yaw) * f, Beat = L(a.Beat, b.Beat), Hang = L(a.Hang, b.Hang), Tuck = L(a.Tuck, b.Tuck), Feet = L(a.Feet, b.Feet), Wet = L(a.Wet, b.Wet), Shake = L(a.Shake, b.Shake), Bank = L(a.Bank, b.Bank) };
            Struck = before >= 0 && before < DiveAt && t >= DiveAt && t - before < 1; before = Math.Max(before, t);
        }

        /// <summary>Between two moments it goes on in a curve, not from corner to corner.</summary>
        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));

        /// <summary>How high the woods and hills reach on the way out of the valley in this direction, from so far out on.</summary>
        static float Hills(float angle, float from, float to = 215) { float most = 0; for (float k = from; k <= to; k += 9) for (int side = -1; side <= 1; side++) { float a = angle + side * 9 / Math.Max(9, k); most = Math.Max(most, Lake.Ground((float)Math.Cos(a) * k, (float)Math.Sin(a) * k)); } return most; }
        /// <summary>A way in or out where the hills are low: one of the best of many, as birds follow the valleys.</summary>
        static float Pass(Rand r) { var all = new List<(float High, float Angle)>(); float begin = r.Range(0, 0.4f); for (int i = 0; i < 16; i++) all.Add((Hills(begin + i * 0.3927f, 60), begin + i * 0.3927f)); all.Sort((x, y) => x.High.CompareTo(y.High)); return all[r.Pick(4)].Angle; }
        const float Trees = 33;

        void Make(World world)
        {
            const float dt = Animals.Every; var r = new Rand(visit.Seed + 5); way.Clear(); Lucky = r.Next() < 0.55f;
            // Where it will dive: over water of some depth, more often than not where somebody on the dock can see it well.
            var end = Lake.DockStart + Lake.DockDir * Lake.DockLength; Vector2 spot = default; for (int k = 0; k < 60; k++) { spot = r.Next() < 0.65f ? end + new Vector2(r.Range(-34, 34), r.Range(16, 46)) : Lake.ShorePoint(r.Range(0, 6.283f)) * r.Range(0.35f, 0.78f); if (Lake.Depth(spot) > 1.2f && Lake.FromShore(spot.X, spot.Y) < -9) break; }
            float from = Pass(r), side = r.Next() < 0.5f ? 1 : -1, wide = r.Range(17, 24), high = r.Range(25, 31); var middle = spot + new Vector2(r.Range(-9, 9), r.Range(-9, 9));
            var at = new Vector3((float)Math.Cos(from) * 210, Math.Max(54, Hills(from, 185) + Trees + 3), (float)Math.Sin(from) * 210); var speed = Vector3.Normalize(new Vector3(middle.X - at.X, 0, middle.Y - at.Z)) * 11; float yaw = (float)Math.Atan2(speed.X, speed.Z), beats = 0, rest = 2, turned = 0, time = 0;
            void Put(Moment m) { m.At = at; m.Speed = speed; m.Yaw = yaw; way.Add(m); time += dt; }
            // Every stretch steers: it wants a speed, and gets there as fast as a bird can.
            void Fly(Vector3 want, float quick, Moment m, bool face = true)
            {
                var old = speed; var change = want - speed; float most = quick * dt; if (change.Length() > most) change = Vector3.Normalize(change) * most; speed += change; at += speed * dt;
                if (face) { float to = (float)Math.Atan2(speed.X, speed.Z); m.Bank = M.Clamp((float)Math.Atan(Animals.Turn(yaw, to) / dt * new Vector2(speed.X, speed.Z).Length() / 9.8f), -0.85f, 0.85f); yaw = to; }
                Put(m);
            }
            float Beats(bool climbing) { rest -= dt; if (rest < 0) { beats = beats > 0.5f ? 0 : 1; rest = beats > 0.5f ? r.Range(1.2f, 2.4f) : r.Range(2.5f, 5); } return climbing ? 0.85f : beats * 0.6f; }
            Vector3 Round(Vector2 mid, float radius, float height, float pace, out float away)
            {
                var d = new Vector2(at.X, at.Z) - mid; away = d.Length(); var o = d / Math.Max(away, 0.1f); var tangent = new Vector2(-o.Y, o.X) * side; float pull = M.Clamp((away - radius) / 13, -1, 1); var w = Vector2.Normalize(tangent * (1 - 0.75f * Math.Abs(pull)) - o * pull) * pace; return new Vector3(w.X, M.Clamp((height - at.Y) * 0.35f, -3, 2.5f), w.Y);
            }

            float rounds = r.Range(1.3f, 2.3f) * 6.283f, was = 0; bool on = false;
            for (int k = 0; k < 900 && turned < rounds; k++)
            {
                var want = Round(middle, wide, high + 3 * (float)Math.Sin(time * 0.35f), 10.5f, out float away); if (!on && away > 60) { float out0 = new Vector2(at.X, at.Z).Length(), need = Math.Max(high + 14, Hills((float)Math.Atan2(at.Z, at.X), Math.Max(0, out0 - 45), out0 + 9) + Trees); want.Y = M.Clamp((need - at.Y) * 0.5f, -4, 4); }
                float a = (float)Math.Atan2(at.Z - middle.Y, at.X - middle.X); if (away < wide + 6) { if (on) turned += Math.Abs(Animals.Turn(was, a)); on = true; } was = a; Fly(want, 7, new Moment { Beat = Beats(false) });
            }
            // It stops in the air, looks down, and may try another place first.
            int stops = r.Next() < 0.45f ? 2 : 1; var wind = r.Range(0, 6.283f); var into = new Vector2((float)Math.Sin(wind), (float)Math.Cos(wind));
            for (int s = 0; s < stops; s++)
            {
                bool last = s == stops - 1; var over = last ? spot - into * 6 : spot + new Vector2(r.Range(-17, 17), r.Range(-17, 17)); float height = high - 3 - 4 * s, stay = r.Range(2.6f, 4.2f), hang = 0;
                for (int k = 0; k < 300 && stay > 0; k++)
                {
                    var to = new Vector3(over.X, height, over.Y) - at; float gap = to.Length(); var want = to * 0.75f; if (want.Length() > 9) want = Vector3.Normalize(want) * 9; want += new Vector3((float)Math.Sin(time * 1.7f), 0.8f * (float)Math.Sin(time * 2.3f), (float)Math.Cos(time * 1.3f)) * 0.35f; bool there = gap < 3; hang += ((there ? 1 : 0) - hang) * 0.12f; if (there) stay -= dt;
                    float level = new Vector2(speed.X, speed.Z).Length(), face = level > 3 ? (float)Math.Atan2(speed.X, speed.Z) : wind; yaw += M.Clamp(Animals.Turn(yaw, face), -1.9f * dt, 1.9f * dt); Fly(want, 5.5f, new Moment { Beat = 0.35f + 0.65f * hang, Hang = hang, Feet = 0.25f * hang }, false);
                }
            }
            // Down: wings half shut, head first, and the feet thrown forward at the last moment.
            var top = at; var first = speed; var low = new Vector3(spot.X, 0, spot.Y); float fall = (float)Math.Sqrt(2 * top.Y / 10.5f); int steps = (int)Math.Round(fall / dt); fall = steps * dt; float aim = (float)Math.Atan2(low.X - top.X, low.Z - top.Z);
            for (int k = 1; k <= steps; k++)
            {
                float s = k * dt / fall, drop = (float)Math.Pow(s, 1.95f), along = (float)Math.Pow(s, 1.6f), keep = (1 - s) * (1 - s) * k * dt; var p = new Vector3(top.X + (low.X - top.X) * along, top.Y * (1 - drop), top.Z + (low.Z - top.Z) * along) + first * keep; p.Y = Math.Max(p.Y, 0); speed = (p - at) / dt; at = p; yaw += M.Clamp(Animals.Turn(yaw, aim), -4 * dt, 4 * dt);
                Put(new Moment { Tuck = Animals.Ease(s / 0.25f) * (1 - 0.75f * Animals.Ease((s - 0.86f) / 0.14f)), Feet = Animals.Ease((s - 0.72f) / 0.2f), Beat = 0 });
            }
            Dive = low; DiveAt = (way.Count - 1) * dt;
            // In the water up to the wings, then out of it with deep beats.
            float lie = Lucky ? r.Range(2.2f, 3.2f) : r.Range(1.4f, 2); for (float t = dt; t < lie; t += dt) { speed = new Vector3((float)Math.Sin(yaw), 0, (float)Math.Cos(yaw)) * 0.35f; at += speed * dt; at.Y = 0.02f - 0.42f * (float)Math.Exp(-t * 3.2f) * (float)Math.Min(1, t * 6) + 0.04f * (float)Math.Sin(t * 5); Put(new Moment { Wet = 1, Feet = 1, Beat = 0.35f + 0.5f * Animals.Ease((t - lie + 0.8f) / 0.8f) }); }
            float leave = Pass(r), up = 0, above = Math.Max(43, Hills(leave, 40, 130) + Trees); bool gone = false; speed = new Vector3((float)Math.Sin(yaw) * 1.5f, 1.2f, (float)Math.Cos(yaw) * 1.5f); at.Y = Math.Max(at.Y, 0);
            for (int k = 0; k < 900; k++)
            {
                up += dt; float pace = Lucky ? 8.2f : 9.5f; var out_ = new Vector2((float)Math.Cos(leave), (float)Math.Sin(leave)); var here = new Vector2(at.X, at.Z); Vector3 want; if (at.Y > above) gone = true;
                if (gone) { var next = Vector2.Normalize(out_ * (here.Length() + 25) - here) * pace; want = new Vector3(next.X, M.Clamp((Hills(leave, here.Length(), 215) + Trees + 2 - at.Y) * 0.3f, 0.6f, 3.2f), next.Y); } else if (up < 5) { float home = (float)Math.Atan2(-at.X, -at.Z), to = yaw + M.Clamp(Animals.Turn(yaw, home), -0.5f, 0.5f), go = Math.Min(pace, 2.5f + up); want = new Vector3((float)Math.Sin(to) * go, 2.3f, (float)Math.Cos(to) * go); } else { want = Round(Vector2.Zero, Lake.High ? 30 : 46, 60, pace, out _); want.Y = Lucky ? 2.1f : 2.6f; }
                float shake = up > 2.6f && up < 3.7f ? (float)Math.Sin((up - 2.6f) / 1.1f * Math.PI) : 0; Fly(want, up < 3 ? 3.5f : 5, new Moment { Beat = gone ? 0.55f : up < 4 ? 1 : 0.85f, Shake = shake, Feet = Lucky ? 0.55f : 1 - Animals.Ease((up - 1) / 1.5f), Wet = Math.Max(0, 1 - up * 2.5f) }); if (gone && here.Length() > 215) break;
            }
        }
    }

    /// <summary>A deer's visit: out of the trees, slowly down to the water, a drink with many looks around, and back. Somebody who comes near sends it off in long bounds.</summary>
    public sealed class DeerWay
    {
        public enum Doing { Walk, Look, Drink, Browse }
        /// <summary>One moment: where it stands, where it faces, how fast it goes, and what its head does.</summary>
        public struct Moment { public Vector2 At; public float Yaw, Speed; public Doing Does; }

        Visit visit; readonly List<Moment> way = new List<Moment>(); float late, wary, bold, run; Vector2 off; bool blocked;
        public bool Here { get; private set; } public Moment Now { get; private set; } public bool Runs { get; private set; } public bool Bolted { get; private set; }
        /// <summary>It has seen somebody, and stares there.</summary>
        public bool Stares => wary > 0 && !Runs; public Vector2 Whom { get; private set; } public ulong Seed => visit.Seed;
        /// <summary>How long it has been running.</summary>
        public float Run => run; public const float Near = 17, Seen = 30;

        public void Go(in Visit v, float t, float dt, List<Vector2> people, Func<Vector2, Vector2, Vector2> push, bool guest = false)
        {
            Bolted = false; if (v.Long <= 0) { Here = false; visit = default; return; }
            if (!visit.Is(v)) { visit = v; late = wary = run = 0; bold = 0; Runs = false; Make(push);
                // It does not come out beside somebody. And a guest who arrives in the middle of a visit cannot know what has frightened this one before.
                if (!blocked) { var first = way[Animals.Index(t, way.Count, out _)].At; foreach (var p in people) blocked |= Vector2.Distance(p, first) < 24; } blocked |= guest && t > 4;
            }
            if (blocked) { Here = false; return; }
            if (Runs) { Flee(dt, push); return; }
            float at = t - late; Here = at < (way.Count - 1) * Animals.Every; if (!Here) return; int i = Animals.Index(at, way.Count, out float f); Moment a = way[i], b = way[i + 1];
            var now = new Moment { At = Vector2.Lerp(a.At, b.At, f), Yaw = a.Yaw + Animals.Turn(a.Yaw, b.Yaw) * f, Speed = a.Speed + (b.Speed - a.Speed) * f, Does = f < 0.5f ? a.Does : b.Does };
            // The nearest of all the people counts: from far it stops and stares for a while, from near it runs.
            float near = 1e9f; foreach (var p in people) { float d = Vector2.Distance(p, now.At); if (d < near) { near = d; Whom = p; } }
            if (near < Near) { Runs = Bolted = true; run = 0; Now = now; return; }
            if (near < Seen && bold <= 0 && wary <= 0) wary = 5; bold -= dt; if (wary > 0) { wary -= dt; late += dt; now.Speed = 0; now.Does = Doing.Look; if (wary <= 0) bold = 14; } Now = now;
        }

        void Flee(float dt, Func<Vector2, Vector2, Vector2> push)
        {
            run += dt; var n = Now; var up = Vector2.Normalize(n.At); var from = n.At - Whom; var to = Vector2.Normalize(up * 1.2f + (from.Length() > 0.1f ? Vector2.Normalize(from) : up)); if (Vector2.Dot(to, up) < 0.35f) to = Vector2.Normalize(to + up);
            // Out of the way of trunks: the first direction beside the wanted one that is free some metres ahead.
            for (int k = 0; k < 9; k++) { float turn = (k + 1) / 2 * 0.28f * (k % 2 == 0 ? 1 : -1); var w = new Vector2(to.X * (float)Math.Cos(turn) - to.Y * (float)Math.Sin(turn), to.X * (float)Math.Sin(turn) + to.Y * (float)Math.Cos(turn)); bool free = true; for (float s = 1.5f; s < 7 && free; s += 1) { var q = n.At + w * s; free = Vector2.Distance(push(q, q), q) < 0.02f; } if (free) { to = w; break; } }
            n.Yaw += M.Clamp(Animals.Turn(n.Yaw, (float)Math.Atan2(to.X, to.Y)), -5.5f * dt, 5.5f * dt); n.Speed += (8.2f - n.Speed) * (1 - (float)Math.Exp(-dt * 3.5f)); n.At += new Vector2((float)Math.Sin(n.Yaw), (float)Math.Cos(n.Yaw)) * n.Speed * dt; n.Does = Doing.Walk; Now = n; Here = Lake.FromShore(n.At.X, n.At.Y) < 85 && run < 25;
        }

        /// <summary>Whether reeds hide whoever drinks there from the water just before it, or, up to 60 metres from the dock, from there.</summary>
        public static bool Hidden(Vector2 edge)
        {
            if (Lake.High) return false; Vector2 Dock(float back) => Lake.DockStart + Lake.DockDir * (Lake.DockLength - back) - edge; var ahead = -Vector2.Normalize(edge) * 9;
            foreach (var w in Dock(0).Length() < 60 ? new[] { ahead, Dock(0), Dock(2.5f), Dock(5) } : new[] { ahead }) { float far = w.Length(); for (float s = -1; s < far; s += 0.8f) for (int side = -1; side <= 1; side++) { var p = edge + w * (s / far) + new Vector2(w.Y, -w.X) * (side * 1.4f / far); float y = Lake.Ground(p.X, p.Y); if (y > -0.8f && y < 0.15f && Lake.Reeds(p.X, p.Y) > 0.04f) return true; } } return false;
        }

        /// <summary>Where deer drink at the water one is at, as angles from its middle: the open shore, and the part of it that lies near the dock. Never at the cliffs.</summary>
        static readonly List<float> open = new List<float>(), beside = new List<float>(); static int looked = -1; const float Apart = 6.2832f / 480;
        static void Look()
        {
            if (looked == Lake.Water) return; looked = Lake.Water; open.Clear(); beside.Clear(); var dock = Lake.DockStart + Lake.DockDir * Lake.DockLength * 0.8f;
            for (int i = 0; i < 480; i++) { var edge = Lake.ShorePoint(i * Apart); float far = Vector2.Distance(edge, dock); if (far < 25 || Lake.Cliff(edge.X, edge.Y) > 0.25f || Hidden(edge)) continue; open.Add(i * Apart); if (far < 60) beside.Add(i * Apart); }
        }
        public static (int Open, int Beside) Places { get { Look(); return (open.Count, beside.Count); } }

        void Make(Func<Vector2, Vector2, Vector2> push)
        {
            const float dt = Animals.Every; way.Clear(); blocked = true; var r = new Rand(visit.Seed + 9); Look(); if (open.Count == 0) return;
            for (int tries = 0; tries < 40; tries++)
            {
                // More often than not on the shore beside the dock, in sight of it.
                var places = beside.Count > 0 && r.Next() < 0.6f ? beside : open; float angle = places[Math.Min(places.Count - 1, (int)(r.Next() * places.Count))] + r.Range(-0.5f, 0.5f) * Apart; var edge = Lake.ShorePoint(angle); float inland = r.Range(31, 37), aside = r.Range(-0.12f, 0.12f), back = r.Range(-0.16f, 0.16f); var up = Vector2.Normalize(edge);
                var stand = edge + up * 0.62f; var from = Lake.ShorePoint(angle + aside); from += Vector2.Normalize(from) * inland; var home = Lake.ShorePoint(angle + back); home += Vector2.Normalize(home) * inland; if (Vector2.Distance(from, Lake.DockStart) < 24) continue;
                way.Clear(); var at = from; float yaw = (float)Math.Atan2(edge.X - from.X, edge.Y - from.Y), speed = 0; bool stuck = false;
                void Stay(Doing d, float seconds) { for (float t = 0; t < seconds; t += dt) { speed = Math.Max(0, speed - 1.6f * dt); at += new Vector2((float)Math.Sin(yaw), (float)Math.Cos(yaw)) * speed * dt; way.Add(new Moment { At = at, Yaw = yaw, Speed = speed, Does = d }); } }
                void Walk(Vector2 to, float pace, float until = 0.25f)
                {
                    float begun = Vector2.Distance(at, to), idle = 0; for (int k = 0; k < 900; k++)
                    {
                        var d = to - at; float far = d.Length(); if (far < until || begun > 6 && far < 0.7f * begun && until > 3 && far < until) break; float want = (float)Math.Atan2(d.X, d.Y) + 0.22f * (float)Math.Sin(way.Count * 0.045f) * Math.Min(1, far / 6), slow = 1 - 0.5f * Math.Min(1, Math.Abs(Animals.Turn(yaw, want))); yaw += M.Clamp(Animals.Turn(yaw, want), -0.9f * dt, 0.9f * dt);
                        speed += M.Clamp(Math.Min(pace * slow, 0.25f + far * 0.9f) - speed, -1.2f * dt, 0.7f * dt); var next = at + new Vector2((float)Math.Sin(yaw), (float)Math.Cos(yaw)) * speed * dt; var free = push(at, next); if (Vector2.Distance(free, at) < 0.3f * speed * dt) { idle += dt; if (idle > 2) { stuck = true; return; } } if (Vector2.Distance(free, at) > 1.3f * dt) { stuck = true; return; } at = free; way.Add(new Moment { At = at, Yaw = yaw, Speed = speed, Does = Doing.Walk });
                    }
                }
                var half = Vector2.Lerp(from, stand, r.Range(0.4f, 0.6f)); Walk(half, 0.95f, 0.6f); Stay(Doing.Look, r.Range(3, 5)); if (r.Next() < 0.6f) Stay(Doing.Browse, r.Range(4, 7)); Stay(Doing.Look, 1.5f); Walk(stand + up * 5, 0.9f, 0.5f); Stay(Doing.Look, r.Range(2.5f, 4)); Walk(stand, 0.7f, 0.12f); if (stuck) continue;
                Stay(Doing.Look, r.Range(2, 3)); Stay(Doing.Drink, r.Range(9, 13)); Stay(Doing.Look, r.Range(3, 5)); Stay(Doing.Drink, r.Range(7, 12)); Stay(Doing.Look, r.Range(3, 5));
                var along = Lake.ShorePoint(angle + (back > 0 ? 1 : -1) * 0.055f); along += Vector2.Normalize(along) * 3.2f; Walk(along, 0.8f, 0.5f); Stay(Doing.Browse, r.Range(6, 10)); Stay(Doing.Look, 2.5f); Walk(home, 1.0f, 0.6f); if (stuck) continue; blocked = false; return;
            }
        }

        /// <summary>Where it will drink, for tests.</summary>
        public Vector2 Water { get { foreach (var m in way) if (m.Does == Doing.Drink) return m.At; return Now.At; } } public float DrinksAt { get { for (int i = 0; i < way.Count; i++) if (way[i].Does == Doing.Drink) return i * Animals.Every; return 0; } }
    }

    /// <summary>An otter's visit: along the shore, half of the time under water, once or twice with a fish to eat.</summary>
    public sealed class OtterWay
    {
        /// <summary>One moment. At.Y is 0 while it swims at the surface. Pitch above 0 is nose up; Rise 0 to 1 is the neck stretched out of the water; Eats 0 to 1.</summary>
        public struct Moment { public Vector3 At; public float Yaw, Pitch, Speed, Rise, Eats; }

        Visit visit; readonly List<Moment> way = new List<Moment>(); readonly List<float> dives = new List<float>(), ups = new List<float>(); float before = -1, shy;
        public bool Here { get; private set; } public Moment Now { get; private set; } public float Time { get; private set; } public ulong Seed => visit.Seed; public float Left => (way.Count - 1) * Animals.Every - Time;
        /// <summary>True in the one frame in which it goes under, or comes up.</summary>
        public bool Dived { get; private set; } public bool Rose { get; private set; } public bool Under => Now.At.Y < -0.25f;

        public void Go(in Visit v, float t, float dt, List<Vector2> people)
        {
            Dived = Rose = false; if (v.Long <= 0) { Here = false; before = -1; visit = default; return; } if (!visit.Is(v)) { visit = v; before = -1; shy = 0; Make(); }
            Time = t; Here = t < (way.Count - 1) * Animals.Every; if (!Here) return; var now = At(t);
            // Too near to somebody it stays down until it is past.
            float near = 1e9f; foreach (var p in people) near = Math.Min(near, Vector2.Distance(p, new Vector2(now.At.X, now.At.Z))); shy = M.Clamp01(shy + (near < 5 ? 1.6f : -0.8f) * dt); if (shy > 0) { float deep = -Math.Min(0.9f, Lake.Depth(now.At.X, now.At.Z) * 0.6f); now.At.Y = Math.Min(now.At.Y, deep * Animals.Ease(shy)); now.Rise *= 1 - shy; now.Eats *= 1 - shy; }
            Now = now; if (before >= 0 && t > before && t - before < 1) { foreach (var d in dives) Dived |= before < d && t >= d; foreach (var u in ups) Rose |= before < u && t >= u; } before = Math.Max(before, t);
        }

        /// <summary>Where it is at another moment of this visit, for the length of its body that follows the head.</summary>
        public Moment At(float t) { int i = Animals.Index(t, way.Count, out float f); Moment a = way[i], b = way[i + 1]; return new Moment { At = Vector3.Lerp(a.At, b.At, f), Yaw = a.Yaw + Animals.Turn(a.Yaw, b.Yaw) * f, Pitch = a.Pitch + (b.Pitch - a.Pitch) * f, Speed = a.Speed + (b.Speed - a.Speed) * f, Rise = a.Rise + (b.Rise - a.Rise) * f, Eats = a.Eats + (b.Eats - a.Eats) * f }; }

        void Make()
        {
            const float dt = Animals.Every; const int parts = 720; way.Clear(); dives.Clear(); ups.Clear(); var r = new Rand(visit.Seed + 3); float side = r.Next() < 0.5f ? 1 : -1, angle = (r.Next() < 0.6f ? -1.35f + r.Range(-0.25f, 0.25f) : r.Range(0, 6.283f)) - side * 0.62f, out0 = r.Range(3.6f, 5.5f);
            // How far from the shore it swims, all around the lake: never too shallow, and around the end of the dock.
            var off = new float[parts]; for (int i = 0; i < parts; i++) { float a = i * 6.2831853f / parts; float o = out0 + 1.6f * (M.Noise(a * 9 + visit.Seed % 97, 3) - 0.5f); for (; o < 0.7f * Lake.ShoreRadius(a) && o < 40; o += 0.5f) { var p = Lake.ShorePoint(a) * (1 - o / Lake.ShoreRadius(a)); if (Lake.Depth(p) > 0.45f && !Lake.OnDock(p.X, p.Y, 4.5f) && Clear(p)) break; } off[i] = o; }
            // Around what is in the way it swims in good time, not in a corner: first no step is steeper than the way is long, then wider by a little, then smooth by the same.
            for (int k = 0; k < parts * 4; k++) { bool back = k >= parts * 2; int i = back ? parts - 1 - k % parts : k % parts, o = (i + (back ? 1 : parts - 1)) % parts; float a = i * 6.2831853f / parts; off[i] = Math.Max(off[i], off[o] - 0.0087f * 0.9f * Lake.ShoreRadius(a)); }
            var wider = new float[parts]; for (int i = 0; i < parts; i++) for (int k = -5; k <= 5; k++) wider[i] = Math.Max(wider[i], off[(i + k + parts) % parts]); for (int i = 0; i < parts; i++) { float s = 0, w = 0; for (int k = -5; k <= 5; k++) { float g = 6 - Math.Abs(k); s += g * wider[(i + k + parts) % parts]; w += g; } off[i] = s / w; }
            Vector2 Path(float a) { float k = (float)(a / 6.2831853 - Math.Floor(a / 6.2831853)) * parts; int i = (int)k % parts; float o = off[i] + (off[(i + 1) % parts] - off[i]) * (k - (int)k); return Lake.ShorePoint(a) * (1 - o / Lake.ShoreRadius(a)); }

            var at = Path(angle); float deep = -1, speed = 1.4f, yaw = 0, time = 0, rise = 0, eats = 0, pitch = 0, next = r.Range(2, 4), hold = 0, chew = 0, bow = 9; bool under = true, first = true; int meals = 0;
            while (time < visit.Long - 3 || !under)
            {
                next -= dt; hold -= dt; chew -= dt; float floor = Lake.Depth(at);
                if (next <= 0)
                {
                    // At the surface it goes down again after a while; under water it comes up, sometimes with a fish.
                    if (under) { under = false; ups.Add(time + 0.35f); next = r.Range(9, 15); if (!first && meals < 2 && r.Next() < 0.45f) { meals++; chew = r.Range(7, 10); next = chew + 3; } else if (r.Next() < 0.6f) hold = r.Range(2.5f, 4); first = false; }
                    else { under = true; dives.Add(time + 0.25f); next = r.Range(6, 10); }
                }
                if (time > visit.Long - 6 && !under) { under = true; dives.Add(time + 0.25f); next = 99; }
                float goal = under ? -Math.Min(1.1f, floor * 0.62f) : 0, want = under ? 1.7f : chew > 0 ? 0.12f : hold > 0 ? 0.22f : 1.05f; speed += M.Clamp(want - speed, -1.3f * dt, 1.1f * dt); float was = deep; bow = under ? bow + dt : 0; deep += under && bow < 0.35f && deep > -0.02f ? 0.28f * dt : M.Clamp((goal - deep) * 2.2f, -0.85f, 0.75f) * dt;
                var to = Path(angle); for (int k = 0; k < 40 && Vector2.Distance(to, at) < 1; k++) { angle += side * 0.12f / Math.Max(20, at.Length()); to = Path(angle); } var d = to - at; float facing = (float)Math.Atan2(d.X, d.Y); if (way.Count == 0) yaw = facing; yaw += M.Clamp(Animals.Turn(yaw, facing), -1.8f * dt, 1.8f * dt); if (d.Length() > 0.01f) at += Vector2.Normalize(d) * Math.Min(d.Length(), speed * dt);
                float climb = (float)Math.Atan2((deep - was) / dt, Math.Max(0.5f, speed)); pitch += (climb * 1.5f - pitch) * 0.3f; rise += ((hold > 0 && !under ? 1 : 0) - rise) * 0.12f; eats += ((chew > 0 && !under && deep > -0.05f ? 1 : 0) - eats) * 0.1f;
                way.Add(new Moment { At = new Vector3(at.X, deep, at.Y), Yaw = yaw, Pitch = pitch, Speed = speed, Rise = rise, Eats = eats }); time += dt; if (time > visit.Long) break;
            }
        }

        static bool Clear(Vector2 p) { foreach (var s in Lake.Snags) if (Vector2.Distance(p, new Vector2(s.X, s.Z)) < 1.6f) return false; return true; }
    }
}
