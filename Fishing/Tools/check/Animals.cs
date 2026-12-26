using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>The osprey, the deer and the otter: how often they come, that they move as they should, that friends see the same, and what the fish think of it.</summary>
static partial class Program
{
    static void Wild()
    {
        // How often. A day is an hour of play.
        var all = new List<Visit>(); const int days = 400; for (int d = 0; d < days; d++) all.AddRange(Animals.Plan(3 + d % 7, d)); float Each(Beast k) => all.Count(v => v.Kind == k) / (float)days; float shown = all.Sum(v => v.Long) / days / 60;
        Check(Each(Beast.Osprey) is > 1.6f and < 2.6f && Each(Beast.Deer) is > 1.1f and < 1.9f && Each(Beast.Otter) is > 0.9f and < 1.8f && shown < 18, $"in a day of one hour come {Each(Beast.Osprey):0.0} ospreys, {Each(Beast.Deer):0.0} deer and {Each(Beast.Otter):0.0} otters, for {shown:0} minutes together");
        Check(all.Where(v => v.Kind == Beast.Deer).All(v => Sky.HourOfDay(v.From) is < 7 or > 18), "deer come at dawn and at dusk only"); int slow = Animals.Plan(3, 5, 0.25f).Count; Check(slow > 2 * all.Count / days, $"where a day lasts four hours {slow} come in a day");

        // Every visit from its beginning to its end, on two computers with unequal frames, at both waters.
        foreach (int water in new[] { 0, 1 })
        {
            Lake.Go(water); var trunks = new List<Vector3>(); var q = new Rand(4); while (trunks.Count < 900) { var p = new Vector2(q.Range(-175, 175), q.Range(-140, 140)); float off = Lake.FromShore(p.X, p.Y); if (off > 2.5f && off < 60) trunks.Add(new Vector3(p.X, 0.25f, p.Y)); }
            Vector2 Push(Vector2 a, Vector2 b) { foreach (var t in trunks) { var d = b - new Vector2(t.X, t.Z); float far = d.Length(), least = t.Y + 0.28f; if (far < least && far > 0.001f) b = new Vector2(t.X, t.Z) + d / far * least; } return Lake.Ground(b.X, b.Y) > -0.65f ? b : a; }
            var none = new List<Vector2>(); string at = water == 0 ? "lake" : "tarn"; double worst = 0; float apart = 0; int seen = 0, blocked = 0, lucky = 0;
            ulong drank = 0;
            float quick = 0, jerk = 0, low = 99, deepest = 99, dive = 0; int dives = 0, struck = 0; float gait = 0, wet = 99, drink = 99, dry = 0, trunk = 99, turn = 0; int drinks = 0, bouts = 0, open = 0, close = 0; float shallow = 99, swim = 0, pier = 99, under = 0, over = 0; int ups = 0, downs = 0, meals = 0; string whereLow = "";
            for (int n = 0; n < 60; n++)
            {
                var kind = (Beast)(n % 3); int seed = 3 + n + (water << 16); var a = new World(seed, 24); var b = new World(seed, 24); var one = new Animals(a, Push); var two = new Animals(b, Push); var v = one.Next(kind); a.Hours = b.Hours = v.From - 0.5 * Sky.HoursPerSecond; b.Follows = true; Vector3 was = default, speed = default; bool had = false; float yaw = 0; var watch = new Stopwatch(); bool here = false, eats = false; float time = 0;
                for (int f = 0; f < (int)(v.Long + 1) * 60; f++)
                {
                    a.Hours += Sky.HoursPerSecond / 60; watch.Restart(); one.Step(1 / 60f, none); worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds); time += 1 / 60f; if (f % 2 == 1) { b.Hours += Sky.HoursPerSecond / 30; two.Step(1 / 30f, none); }
                    if (kind == Beast.Osprey)
                    {
                        var o = one.Osprey; if (o.Struck) { struck++; dive = Math.Max(dive, o.Now.Speed.Length()); } if (!o.Here || new Vector2(o.Now.At.X, o.Now.At.Z).Length() > 205) { had = false; speed = default; continue; } here = true; if (f % 2 == 1) apart = Math.Max(apart, Vector3.Distance(o.Now.At, two.Osprey.Now.At)); var m = o.Now;
                        if (had) { var s = (m.At - was) * 60; quick = Math.Max(quick, s.Length()); if (speed != default && Math.Abs(o.Time - o.DiveAt) > 0.3f) jerk = Math.Max(jerk, (s - speed).Length() * 60); speed = s; } was = m.At; had = true;
                        float clear = m.At.Y - Math.Max(0, Lake.Ground(m.At.X, m.At.Z)); if (Lake.FromShore(m.At.X, m.At.Z) > 2 && clear < low) { low = clear; whereLow = $"{Lake.FromShore(m.At.X, m.At.Z):0} m behind the shore"; } if (o.Struck) { dives++; if (o.Lucky) lucky++; deepest = Math.Min(deepest, Lake.Depth(o.Dive.X, o.Dive.Z)); }
                    }
                    else if (kind == Beast.Deer)
                    {
                        var d = one.Deer; if (!d.Here) { had = false; continue; } here = true; if (f % 2 == 1) apart = Math.Max(apart, Vector2.Distance(d.Now.At, two.Deer.Now.At)); var m = d.Now; var p = new Vector3(m.At.X, 0, m.At.Y); if (had) { gait = Math.Max(gait, Vector3.Distance(p, was) * 60); turn = Math.Max(turn, Math.Abs(Animals.Turn(yaw, m.Yaw)) * 60); } was = p; yaw = m.Yaw; had = true; wet = Math.Min(wet, Lake.Ground(m.At.X, m.At.Y)); foreach (var t in trunks) trunk = Math.Min(trunk, Vector2.Distance(m.At, new Vector2(t.X, t.Z)) - t.Y);
                        if (m.Does == DeerWay.Doing.Drink) { if (drank != v.Seed) { drank = v.Seed; bouts++; if (Vector2.Distance(m.At, Lake.DockStart + Lake.DockDir * Lake.DockLength) < 45) close++; if (!DeerWay.Hidden(m.At - Vector2.Normalize(m.At) * 0.62f)) open++; } drinks++; var nose = m.At + new Vector2((float)Math.Sin(m.Yaw), (float)Math.Cos(m.Yaw)) * 0.86f; drink = Math.Min(drink, Lake.FromShore(nose.X, nose.Y)); dry = Math.Max(dry, Lake.FromShore(nose.X, nose.Y)); }
                    }
                    else
                    {
                        var o = one.Otter; if (!o.Here) { had = false; continue; } here = true; if (f % 2 == 1) apart = Math.Max(apart, Vector3.Distance(o.Now.At, two.Otter.Now.At)); var m = o.Now; if (had) swim = Math.Max(swim, Vector3.Distance(m.At, was) * 60); was = m.At; had = true; shallow = Math.Min(shallow, Lake.Depth(m.At.X, m.At.Z)); if (o.Under) under += 1 / 60f; else over += 1 / 60f; if (o.Rose) ups++; if (o.Dived) downs++; if (m.Eats > 0.5f && !eats) meals++; eats = m.Eats > 0.5f;
                        for (float k = 0; k <= Lake.DockLength; k += 0.5f) if (!Lake.High) pier = Math.Min(pier, Vector2.Distance(new Vector2(m.At.X, m.At.Z), Lake.DockStart + Lake.DockDir * k));
                    }
                }
                if (here) seen++; else blocked++;
            }
            Lake.Go(water); Console.WriteLine($"      {at}: {seen} visits seen, {blocked} without an animal, the longest frame {worst:0.0} ms");
            Check(seen >= 54, $"{at}: nearly every visit brings its animal"); Check(apart < 0.4f, $"{at}: two computers agree within {apart:0.00} m");
            Check(quick < 24 && jerk < 75 && dives == 20 && struck == dives && deepest > 1.1f, $"{at}: the osprey flies at most {quick:0} m/s, hits the water at {dive:0} m/s, always once, never over less than {deepest:0.0} m of water, and gets a fish {lucky} times of {dives} (hardest change {jerk:0} m/s2)"); Check(low > 14, $"{at}: over the land it is at least {low:0} m above the ground, {whereLow}");
            Check(gait < 1.4f && turn < 1.2f && wet > -0.12f && trunk > 0.12f, $"{at}: the deer walks at most {gait:0.0} m/s, turns at most {turn * 57:0} degrees a second, goes in to {-wet:0.00} m, passes trunks at {trunk:0.00} m"); Check(drinks > 0 && drink > -0.5f && dry < 0.05f, $"{at}: where it drinks its mouth is over water, {-dry:0.00} to {-drink:0.00} m from the edge"); Check(open >= bouts * 0.9f, $"{at}: {open} of {bouts} deer drink where no reeds hide them, {close} of them within 45 m of the dock ({DeerWay.Places.Open} places of 480, {DeerWay.Places.Beside} near the dock)");
            Check(swim < 2.4f && shallow > 0.3f && pier > 1.6f && under > 0.3f * over && under < 2 * over && ups >= 60 && Math.Abs(ups - downs) < 25 && meals > 6, $"{at}: the otter swims at most {swim:0.0} m/s, over at least {shallow:0.0} m, {pier:0.0} m from the dock's middle, {100 * under / (under + over):0}% of the time under water, {downs / 20f:0.0} dives a visit, {meals / 20f:0.0} meals");
        }

        // Somebody comes near: first it stares, then it is gone. One who sits still from far does not matter.
        Lake.Go(0); int stared = 0, ran = 0, left = 0, calm = 0, came = 0; for (int n = 0; n < 20; n++)
        {
            var w = new World(40 + n, 24); var wild = new Animals(w); var v = wild.Next(Beast.Deer); w.Hours = v.From; var people = new List<Vector2> { Lake.DockStart + Lake.DockDir * 13 }; bool s = false, r = false, l = false, never = true; for (int f = 0; f < 60 * (int)v.Long; f++) { w.Hours += Sky.HoursPerSecond / 60; wild.Step(1 / 60f, people); var d = wild.Deer; if (!d.Here) { l |= r; continue; } s |= d.Stares; if (f / 60f < d.DrinksAt) { never &= !d.Runs; continue; } var to = d.Now.At - people[0]; if (!d.Runs) people[0] += Vector2.Normalize(to) * 1.9f / 60; s |= d.Stares; r |= d.Runs; }
            if (!s && !r && never || Vector2.Distance(wild.Deer.Water, Lake.DockStart) > 100) { calm++; continue; } came++; if (s) stared++; if (r) ran++; if (l) left++; if (!never) calm--;
        }
        Check(came >= 10 && stared > 0.8f * came && ran == came && left == came, $"somebody walks up to {came} deer from the dock: {stared} stare first, {ran} run, {left} are gone");

        // An otter near a shoal: it is alarmed, on the leader's computer only, and forgets it after some minutes.
        var lake = new World(9, 24); var beasts = new Animals(lake); var guest = new World(9, 24) { Follows = true }; var there = new Animals(guest); lake.Hours = guest.Hours = beasts.Next(Beast.Otter).From; float most = 0, calmed = 0, other = 0; int told = 0; guest.Told += d => told++; int scared = 0;
        var touched = new HashSet<Shoal>(); for (int f = 0; f < 130 * 30; f++) { foreach (var x in new[] { lake, guest }) x.Hours += Sky.HoursPerSecond / 30; beasts.Step(1 / 30f, new List<Vector2>()); there.Step(1 / 30f, new List<Vector2>()); lake.Shoals.Step(lake.Hours, 1 / 30f); foreach (var s in lake.Shoals.All) { most = Math.Max(most, s.Alarm); if (s.Alarm > 0.4f) touched.Add(s); } foreach (var s in guest.Shoals.All) other = Math.Max(other, s.Alarm); }
        scared = touched.Count; for (; calmed < 600 && lake.Shoals.All.Any(s => s.Alarm > 0.1f); calmed += 0.5f) { lake.Hours += Sky.HoursPerSecond / 2; lake.Shoals.Step(lake.Hours, 0.5f); }
        Check(most > 0.6f && scared >= 1 && scared < lake.Shoals.All.Count / 2 && calmed is > 20 and < 200 && other == 0 && told == 0, $"the otter puts {scared} of {lake.Shoals.All.Count} shoals down; {calmed:0} s after it has gone all is quiet again; a guest's computer leaves the fish alone");
        Lake.Go(0);
    }
}
