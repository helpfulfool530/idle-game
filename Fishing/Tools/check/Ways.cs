using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>Spinning and bottom fishing: anglers who know how to work a lure, others who do not, and leads on the lake bed.</summary>
static partial class Program
{
    /// <summary>How somebody works a lure: the speed of winding, seconds of sinking first, and how often they stop or jerk.</summary>
    struct Feel { public float Wind, Sink, Stops, Pause, Jerk; }

    static Feel Right(Lure l, float reel) => l.Kind switch
    {
        Bait.Jig => new Feel { Wind = 0.7f, Sink = 6, Stops = 1.1f, Pause = 1.2f, Jerk = 0.5f }, Bait.Popper => new Feel { Wind = 0.6f, Sink = 1, Stops = 0.8f, Pause = 1.6f, Jerk = 0.8f }, Bait.Midge => new Feel { Wind = l.Pace / reel, Sink = 5, Stops = 2, Pause = 0.8f, Jerk = 0.1f },
        Bait.Spoon => new Feel { Wind = l.Pace / reel, Sink = 4, Stops = 3, Pause = 0.8f, Jerk = 0.2f }, Bait.Cricket => new Feel { Wind = l.Pace / reel, Sink = 1, Stops = 1.6f, Pause = 1.4f, Jerk = 0.3f }, Bait.Plug => new Feel { Wind = l.Pace / reel, Sink = 0.5f, Stops = 3.5f, Pause = 0.7f, Jerk = 0.2f }, _ => new Feel { Wind = l.Pace / reel, Sink = 4, Stops = 99, Pause = 0.5f, Jerk = 0 },
    };

    /// <summary>Somebody who walks along the shore between two angles, casting every few steps in another direction.</summary>
    static Tally Spin(int seed, double hours, string lure, Func<Lure, float, Feel> how, float from, float to, float seconds, string rod = "rod_kestrel", string reelId = "reel_creek", int which = -1)
    {
        var reel = new OwnReel { Id = reelId }; reel.FillLine(Shop.Find(Shop.Lines, reel.Kind.LineId)); var t = new Trip(new World(seed, hours), seed) { Rod = new OwnRod { Id = rod }, Reel = reel, Rig = new Rig { LureId = lure, LeaderId = "line_18" } };
        return Spin(t, how, which < 0 ? null : t.World.Shoals.All[which], from, to, seconds, new Rand((ulong)seed * 31 + 5), true);
    }

    /// <param name="only">Stops as soon as the fish it is after is on the hook.</param>
    static Tally Spin(Trip t, Func<Lure, float, Feel> how, Shoal goal, float from, float to, float seconds, Rand r, bool only = false)
    {
        var tally = new Tally(); var hand = how(t.Rig.Lure, t.Reel.Speed * 2.1f);
        const float dt = 1 / 60f; float pause = 0, clock = 0, jerk = 0, strikeIn = -1, up = 0; Vector3 feet = Vector3.Zero, top = default, along = Vector3.UnitY; var outward = Vector2.UnitX; int casts = 0; t.Baited = false;
        for (float s = 0; s < seconds; s += dt)
        {
            tally.Seconds += dt; if (t.Doing == Doing.Ready && (pause -= dt) <= 0)
            {
                float a = from + (to - from) * ((casts / 5) % 9) / 8f; var shore = Lake.ShorePoint(a) * 1.012f; feet = new Vector3(shore.X, Math.Max(0.1f, Lake.Ground(shore.X, shore.Y)), shore.Y); float fan = (casts % 5 - 2) * 0.32f; var inward = -Vector2.Normalize(shore); outward = Vector2.Transform(inward, Matrix3x2.CreateRotation(fan)); if (goal != null) outward = Vector2.Normalize(goal.Home - shore + new Vector2(r.Range(-3, 3), r.Range(-3, 3)));
                casts++; tally.Casts++; t.Cast(feet + new Vector3(outward.X, 3, outward.Y), outward, goal != null ? Math.Min(1, (Vector2.Distance(goal.Home, shore) + 5) / t.Reach) : r.Range(0.75f, 1)); clock = -hand.Sink; jerk = 0;
            }
            var h = new Hands { Feet = feet, Brake = 0.45f, Axis = Vector3.Normalize(new Vector3(outward.X, 0.35f + up, outward.Y)) }; (Vector3, Vector3) held = default;
            if (t.Doing == Doing.Waiting)
            {
                clock += dt; float round = hand.Stops + hand.Pause, at = clock < 0 ? 0 : clock % round; h.Wind = clock < 0 || at > hand.Stops ? 0 : hand.Wind; jerk = clock > 0 && at > hand.Stops && at < hand.Stops + 0.3f ? hand.Jerk : 0; if (strikeIn > 0 && (strikeIn -= dt) <= 0) { h.Strike = true; tally.Strikes++; }
            }
            up += (jerk * 1.4f - up) * Math.Min(1, dt * 9);
            if (t.Doing == Doing.Fighting) { tally.FightSeconds += dt; var f = t.Fight; held = Held(feet, f.At, t.Rod.Kind.Length, 1); h.Wind = f.Load > 0.85f || f.Slip > 0.2f ? 0 : 0.9f; h.Net = f.Nettable(feet) && r.Next() < dt * 2; if (f.Load > 0.8f) h.Brake *= 0.8f; }
            if (t.Doing == Doing.Fighting) { Follows(ref top, ref along, held, dt * 8); h.Tip = top; h.Axis = along; } else { along = h.Axis; h.Tip = top = feet + new Vector3(0, 1.4f, 0) + h.Axis * t.Rod.Kind.Length; } t.World.Step(dt); t.Step(dt, h);
            while (t.News.Count > 0)
            {
                var n = t.News.Dequeue(); if (n.What == What.Taken) { tally.Bites++; strikeIn = r.Range(0.35f, 0.8f); } if (n.What == What.Turned) tally.Turned++; if (n.What == What.Weed) tally.Weed++; if (n.What == What.Hooked) { tally.Hooked++; if (only && goal != null && t.From == goal) { tally.Seconds = -s; return tally; } } if (n.What == What.Broke) { tally.Broke++; pause = 25; } if (n.What == What.Lost) { tally.Threw++; pause = 6; }
                if (n.What == What.Landed) { tally.Landed++; tally.Kg += t.InHand.Weight; tally.Money += t.InHand.Price; tally.Fish.Add(t.InHand); tally.By.TryGetValue(t.InHand.Kind, out int k); tally.By[t.InHand.Kind] = k + 1; Netted?.Invoke(t); t.BackIn(); pause = 9; } if (n.What == What.BackIn) pause = Math.Max(pause, 1.5f);
            }
            t.LostHook = t.LostFloat = false; t.Rod.Broken = t.Reel.Broken = false; if (t.Reel.LineLeft < 50) t.Reel.LineLeft = t.Reel.Full;
        }
        return tally;
    }

    static string Sum(IReadOnlyCollection<Tally> all)
    {
        float hours = all.Sum(t => t.Seconds) / 3600; int n = all.Sum(t => t.Landed); var by = all.SelectMany(t => t.By).GroupBy(p => p.Key).OrderByDescending(g => g.Sum(p => p.Value)).Take(5).Select(g => $"{g.Key} {g.Sum(p => p.Value)}");
        return $"an hour: {all.Sum(t => t.Bites) / hours:0} bites, {all.Sum(t => t.Turned) / hours:0} turned away, {n / hours:0.0} landed of {all.Sum(t => t.Hooked) / hours:0.0} hooked, {all.Sum(t => t.Kg) / hours:0.0} kg, ${all.Sum(t => t.Money) / hours:0}; mean {all.Sum(t => t.Kg) / Math.Max(1, n) * 1000:0} g, weed {all.Sum(t => t.Weed)}; {string.Join(" ", by)}";
    }

    static readonly (int seed, double hours, float a, float b)[] Outings = Enumerable.Range(1, 12).Select(i => (i, 24 + new[] { 6.0, 10, 15, 19.5 }[i % 4], -2.6f + i * 0.45f, -2.6f + i * 0.45f + 0.7f)).ToArray();

    static List<Tally> Round(string lure, Func<Lure, float, Feel> how = null, string rod = null) => Outings.AsParallel().Select(o => Spin(o.seed, o.hours, lure, how ?? Right, o.a, o.b, 900, rod ?? (Shop.Find(Shop.Lures, lure).Grams > 8 ? "rod_cutbank" : "rod_kestrel"))).ToList();

    /// <summary>The same outings with another tackle that waits: a float, or a weight on the bottom.</summary>
    static List<Tally> Still(string rod, string reelId, string leader, string hook, string flt, string sinker, Bait bait, float reach, bool feeds = false) => Outings.AsParallel().Select(o =>
    {
        var reel = new OwnReel { Id = reelId }; reel.FillLine(Shop.Find(Shop.Lines, reel.Kind.LineId)); var spot = Vector2.Normalize(Lake.ShorePoint((o.a + o.b) / 2)) * (Lake.ShorePoint((o.a + o.b) / 2).Length() - reach);
        var t = new Trip(new World(o.seed, o.hours), o.seed) { Rod = new OwnRod { Id = rod }, Reel = reel, Rig = new Rig { FloatId = flt, SinkerId = sinker, LeaderId = leader, HookId = hook, Bait = (int)bait, Depth = Math.Min(6, Lake.Depth(spot) - 0.05f) } };
        return Go(t, spot, 900, 0.45f, 0.5f, new Rand((ulong)o.seed), false, feeds);
    }).ToList();

    static void Ways()
    {
        var all = Shop.Lures.ToDictionary(l => l.Id, l => Round(l.Id)); foreach (var l in Shop.Lures) Console.WriteLine($"      {l.Name,-22} {Sum(all[l.Id])}");
        var fast = Round("lure_spinner", (l, reel) => new Feel { Wind = 1, Sink = 4, Stops = 99, Pause = 0.5f }); Console.WriteLine($"      spinner too fast       {Sum(fast)}"); var slow = Round("lure_spinner", (l, reel) => new Feel { Wind = 0.15f, Sink = 4, Stops = 99, Pause = 0.5f }); Console.WriteLine($"      spinner too slow       {Sum(slow)}"); var dull = Round("lure_jig", (l, reel) => new Feel { Wind = 0.45f, Sink = 6, Stops = 99, Pause = 0.5f }); Console.WriteLine($"      jig without a stop     {Sum(dull)}");
        var worm = Still("rod_heron", "reel_creek", "line_14", "hook_12", "float_quill", "sink_30", Bait.RedWorm, 12); Console.WriteLine($"      float with worms       {Sum(worm)}");
        var feeder = Still("rod_dipper", "reel_creek", "line_16", "hook_10", "float_quill", "sink_30", Bait.RedWorm, 32, true); Console.WriteLine($"      feeder, worms, far     {Sum(feeder)}"); var bare = Still("rod_dipper", "reel_creek", "line_16", "hook_10", "float_quill", "sink_30", Bait.RedWorm, 32); Console.WriteLine($"      the same, feeder empty {Sum(bare)}");
        var carp = Still("rod_basalt", "reel_granite", "line_25", "hook_6", "float_quill", "sink_60", Bait.Boilie, 16, true); Console.WriteLine($"      feeder, boilies, near  {Sum(carp)}");
        float Hours(List<Tally> l) => l.Sum(t => t.Seconds) / 3600; float Bites(List<Tally> l) => l.Sum(t => t.Bites) / Hours(l); float Mean(List<Tally> l) => l.Sum(t => t.Kg) / Math.Max(1, l.Sum(t => t.Landed)); float Money(List<Tally> l) => l.Sum(t => t.Money) / Hours(l); int Of(List<Tally> l, string kind) => l.Sum(t => t.By.TryGetValue(kind, out int n) ? n : 0); string First(string lure) => all[lure].SelectMany(t => t.By).GroupBy(p => p.Key).OrderByDescending(g => g.Sum(p => p.Value)).First().Key;
        Check(all.Values.All(l => Bites(l) > 12 && Bites(l) < 60), "every lure, worked as it wants to be, gets a dozen to sixty bites an hour");
        Check(Bites(fast) < 0.35f * Bites(all["lure_spinner"]) && Bites(slow) < 0.6f * Bites(all["lure_spinner"]) && Bites(dull) < 0.5f * Bites(all["lure_jig"]), "worked badly, it gets much less");
        // Single large fish move a mean about, so the middle one of all is compared, over the four lures that are not made for small mouths.
        float Middle(IEnumerable<Tally> l) { var w = l.SelectMany(t => t.Fish).Select(c => c.Weight).OrderBy(x => x).ToList(); return w[w.Count / 2]; } var four = new[] { "lure_spinner", "lure_spoon", "lure_plug", "lure_jig" }; float lured = Middle(four.SelectMany(l => all[l])), wormed = Middle(worm);
        Check(lured > 1.5f * wormed && four.All(l => Bites(all[l]) < 0.7f * Bites(worm)), $"lures bring fewer and larger fish than a worm: the middle one of {four.Sum(l => all[l].Sum(t => t.Landed))} weighs {lured * 1000:0} g, against {wormed * 1000:0} g of {worm.Sum(t => t.Landed)}; by lure {string.Join(", ", four.Select(l => $"{Middle(all[l]) * 1000:0}"))}");
        Check(First("lure_popper") == "bass" && Of(all["lure_midge"], "crappie") > Of(all["lure_plug"], "crappie") && Of(all["lure_spoon"], "rainbow") + Of(all["lure_spoon"], "cutthroat") > Of(all["lure_popper"], "rainbow") + Of(all["lure_popper"], "cutthroat"), "each lure has fish of its own");
        Check(Bites(feeder) > 1.25f * Bites(bare) && Of(feeder, "peamouth") > Of(worm, "peamouth"), "a filled feeder gets more bites, and reaches fish of the deep water");
        Check(Mean(carp) > 2.5f * Mean(worm) && Money(carp) > 1.6f * Money(worm), $"boilies on a strong bottom rod bring carp: ${Money(carp):0} an hour against ${Money(worm):0} with a float");
        Check(Money(all["lure_spinner"]) > Money(worm) * 0.8f && Money(all["lure_plug"]) > Money(worm) * 1.2f, $"spinning pays: ${Money(all["lure_spinner"]):0} with the spinner, ${Money(all["lure_plug"]):0} with the plug");
        // Old fish that want a lure.
        var olds = new List<(int seed, int i)>(); for (int seed = 1; seed <= 12; seed++) { var w = new World(seed, 25); for (int i = 0; i < w.Shoals.All.Count; i++) if (w.Shoals.All[i].Old && (int)w.Shoals.All[i].Loves >= Shop.Naturals) olds.Add((seed, i)); }
        (int hit, int of) Seek(Func<Shoal, string> lure, double late) { var got = olds.AsParallel().Select(o => { var s = new World(o.seed, 25).Shoals.All[o.i]; double hour = 24 + s.Hour - 0.4 + late; var w = new World(o.seed, hour); float a = (float)Math.Atan2(s.Home.Y, s.Home.X); if (Vector2.Distance(s.Home, Lake.ShorePoint(a)) > 26) return -1; return Seen(o.seed, hour, lure(s), a, o.i) ? 1 : 0; }).ToList(); return (got.Count(g => g == 1), got.Count(g => g >= 0)); }
        string Loved(Shoal s) => Shop.Lures.First(l => l.Kind == s.Loves).Id; var own = Seek(Loved, 0); var wrong = Seek(s => s.Loves == Bait.Plug ? "lure_spinner" : "lure_plug", 0); var off = Seek(Loved, 9);
        Check(own.hit > 0.5f * own.of && wrong.hit < 0.6f * own.hit && off.hit < 0.35f * own.hit, $"an old hunter is hooked within 10 minutes in {own.hit} of {own.of} with the lure it wants, in {wrong.hit} with another, and in {off.hit} nine hours later");
    }

    /// <summary>Casts past the home of an old fish for ten minutes. True if it was hooked.</summary>
    static bool Seen(int seed, double hours, string lure, float a, int which)
    {
        bool heavy = Shop.Find(Shop.Lures, lure).Grams > 8; return Spin(seed, hours, lure, Right, a, a, 600, heavy ? "rod_cutbank" : "rod_kestrel", "reel_osprey", which).Seconds < 0;
    }
}
