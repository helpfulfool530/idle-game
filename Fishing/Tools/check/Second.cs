using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>The second rod on the bank: how the model angler looks after it, and what the bite alarms bring.</summary>
static partial class Program
{
    /// <summary>A bottom rod on its rest beside the model angler, who fishes on with another. It is cast, baited anew and struck as somebody would do it who has to walk a few steps for it.</summary>
    sealed class Bankside
    {
        public Trip T; public Vector2 Spot; public Manner M; public Rand R; public bool Feeds; public Action<Trip, float> Net; public readonly Outing Got = new Outing(); Vector3 feet, tip, axis; float strike, lain; bool called; int packed; public float Calls, Missed;
        public bool Wants => T.Doing == Doing.Ready || called && strike <= 0 || !T.Baited || lain > 420;

        /// <summary>Goes on while the other rod is fished. World time passes there.</summary>
        public void Step(float dt)
        {
            if (T.Doing == Doing.Ready) return; lain += dt; if (strike > 0) strike -= dt; T.Step(dt, new Hands { Feet = feet, Tip = tip, Axis = axis, Brake = 0.5f });
            while (T.News.Count > 0) if (T.News.Dequeue().What == What.Taken) { Calls++; called = true; strike = M.React * R.Range(0.7f, 1.6f) + R.Range(2, 6); }   // A few steps, and the other rod is laid down.
        }

        /// <summary>Goes to the rod: strikes if a fish has the bait, fights it, and casts again. Returns the seconds it took.</summary>
        public float Tend(float now)
        {
            float took = 0; if (T.Doing == Doing.Waiting && T.Biting) { T.Runs = false; T.Step(0.05f, new Hands { Feet = feet, Tip = tip, Axis = axis, Brake = 0.5f, Strike = true }); if (T.Doing == Doing.Fighting) { var two = Two; Two = null; var o = Angle(T, null, Spot, null, null, default, 0, M, R, false, (t, at) => Net?.Invoke(t, now + at)); Two = two; Got.Add(o); took += o.Seconds; } else Missed++; }
            if (T.Doing != Doing.Ready) T.BackIn(); T.News.Clear(); called = false; lain = 0; if (T.Rod.Broken || T.Reel.Broken) return took;
            if (T.LostHook) { T.LostHook = false; Got.Leaders++; Got.Hooks++; } if (T.LostFloat) { T.LostFloat = false; Got.Weights++; } if (!T.Baited) { T.Baited = true; Got.Baits++; } if (Feeds && T.Rig.Sinker.Feeds) { if (packed-- <= 0) { packed = 2; Got.Balls++; } T.Filled = true; }
            float a = MathF.Atan2(Spot.Y, Spot.X); var shore = Lake.ShorePoint(a) * 1.015f; if (Vector2.Distance(shore, Spot) > T.Reach) Spot = shore + Vector2.Normalize(Spot - shore) * T.Reach * 0.95f; var way = Vector2.Normalize(Spot - shore); feet = new Vector3(shore.X, Math.Max(0.1f, Lake.Ground(shore.X, shore.Y)), shore.Y); axis = Vector3.Normalize(new Vector3(way.X, 0.38f, way.Y)); tip = feet + new Vector3(0, 0.62f, 0) + axis * T.Rod.Kind.Length;
            T.Cast(tip, way, Math.Clamp(Vector2.Distance(Spot, new Vector2(tip.X, tip.Z)) / T.Reach, 0.1f, 1)); T.Runs = true; Got.Casts++; return took + 9;   // Bait, cast, and lay it on its rest.
        }
    }
    [ThreadStatic] static Bankside Two;

    static void Alarms()
    {
        Console.WriteLine("The second rod");
        {
            var s = Save.New(3); s.Rods.RemoveRange(1, s.Rods.Count - 1); s.Rod = 0; Check(!s.Change(), "with a single rod nothing else comes into the hands"); s.Own(Shop.Find(Shop.Rods, "rod_heron")); s.Reels.RemoveRange(1, s.Reels.Count - 1); s.Reel = 0; Check(!s.Change(), "nor with a single reel"); s.Reels.Add(NewReel("reel_creek")); s.Reels.Add(NewReel("reel_granite"));
            var first = (s.Rod, s.Reel, s.Rig); s.Own(Shop.Find(Shop.Rods, "rod_dipper")); s.Rod = s.Rods.Count - 1; s.Reel = 2; s.Rig.Bait = 3; var low = (s.Rod, s.Reel, s.Rig); Check(s.Change() && s.Rods[s.Rod].Kind.Way == Way.Float && s.Reel != low.Reel && s.Rig != low.Rig, $"beside a bottom rod it is a float rod, with the {s.Reels[s.Reel].Kind.Name}"); s.Rig.Bait = 1; var light = (s.Rod, s.Reel, s.Rig);
            s.Swap(); Check((s.Rod, s.Reel, s.Rig) == low && s.Rig.Bait == 3, "back at the first rod everything is tied as it was"); Check(s.Change() && (s.Rod, s.Reel, s.Rig) == light, "and the other one is remembered"); s.Swap(); s.Rods[light.Rod].Broken = true; Check(s.Change() && s.Rod != light.Rod, "a broken one is left out"); s.Spare = null; Check(s.Change(), "a save without it opens");
        }
        {
            var p = new Stance { Kind = 255, Second = true, Other = 5, Lies = new Vector3(1, 2, 3), LiesYaw = 40, Out = new Vector3(4, -5, 6), Nods = 0.2f, Calls = true }; Stance Round(Stance x) { var m = new MemoryStream(); x.Write(new BinaryWriter(m)); m.Position = 0; var y = Stance.Read(new BinaryReader(m)); Check(m.Position == m.Length, $"a stance of {m.Length} bytes is read to its end"); return y; }
            var q = Round(p); Check(q.Second && q.Other == 5 && q.Lies == p.Lies && q.LiesYaw == 40 && q.Out == p.Out && q.Nods == 0.2f && q.Calls, "friends hear of the second rod"); p.Second = false; Check(!Round(p).Second, "and that there is none");
        }
        const int trips = 96; foreach (var (hand, low, stick, wheel) in new[] { ("worm by the dock", "feeder with crawlers", "rod_dipper", "reel_creek"), ("corn on the bottom", "feeder with crawlers", "rod_basalt", "reel_granite"), ("salmon egg, deep", "feeder with boilies", "rod_basalt", "reel_granite") })
        {
            var one = Plans.First(p => p.Name == hand); var two = Plans.First(p => p.Name == low); Lake.Go(0); float calls = 0, missed = 0; object door = new object();
            (float Fish, float Money, float Kilos) Out_(bool float_, bool lies) { var all = Enumerable.Range(1, trips).AsParallel().Select(seed => { Lake.Go(0); var r = new Rand((ulong)seed); var w = new World(seed, 24 + new[] { 6.0, 10, 15, 19.5 }[seed % 4]); var rod = new OwnRod { Id = stick }; var reel = NewReel(wheel); if (lies) Two = Lay(two, w, rod, reel, new Manner { Hand = Hand.Practised }, seed + 7, r, null); var o = float_ ? Fish(one, w, new OwnRod { Id = "rod_heron" }, NewReel("reel_creek"), new Manner { Hand = Hand.Practised }, 900, seed, r, false) : Fish(two, w, rod, reel, new Manner { Hand = Hand.Practised }, 900, seed, r, false); if (Two != null) { o.Fish.AddRange(Two.Got.Fish); lock (door) { calls += Two.Calls; missed += Two.Missed; } } Two = null; return o; }).ToList(); float h = all.Sum(o => o.Seconds) / 3600; return (all.Sum(o => o.Fish.Count) / h, all.Sum(o => o.Fish.Sum(c => c.Price)) / h, all.Sum(o => o.Fish.Sum(c => c.Weight)) / h); }
            var f = Out_(true, false); var b = Out_(false, false); var both = Out_(true, true); Console.WriteLine($"      {hand}: {f.Fish:0} fish and ${f.Money:0} an hour; {low}: {b.Fish:0} and ${b.Money:0}; both at once: {both.Fish:0} and ${both.Money:0} ({calls:0} calls, {missed:0} struck in vain)"); Check(both.Money > 1.4f * f.Money && both.Money > 0.95f * b.Money, "a rod on its rest brings half as much again to whoever fishes with the float");
        }
    }

    /// <summary>The second rod for a plan: its trip, and the place it is cast to.</summary>
    static Bankside Lay(Plan plan, World world, OwnRod rod, OwnReel reel, Manner m, int luck, Rand r, Action<Trip, float> net)
    {
        var p = Lake.ShorePoint(r.Range(0, 6.28f)); return new Bankside { T = new Trip(world, luck) { Rod = rod, Reel = reel, Rig = new Rig { Bait = (int)plan.Bait, HookId = plan.Hook, LeaderId = Tied(plan.Leader, rod, reel), SinkerId = rod.Kind.CastMax > 100 ? "sink_60" : "sink_30" } }, Spot = p * (1 - Math.Min(plan.Reach, plan.Tarn ? 16 : 40) / p.Length()), M = m, R = r, Feeds = plan.Feeds, Net = net };
    }
}
