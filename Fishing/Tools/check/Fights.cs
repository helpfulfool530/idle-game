using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>Who lands how large a fish with which tackle, and whether the large ones have to be found: the game's scale of difficulty.</summary>
static partial class Program
{
    /// <summary>The first tackle, and what somebody would buy next.</summary>
    static readonly (string Name, string Rod, string Reel, string Leader, string Hook)[] Sets =
    {
        ("the first tackle", "rod_alder", "reel_pebble", "line_12", "hook_10"), ("the second", "rod_heron", "reel_creek", "line_16", "hook_8"),
        ("the third", "rod_tamarack", "reel_osprey", "line_20", "hook_6"), ("the best", "rod_kodiak", "reel_granite", "line_25", "hook_4"),
    };

    /// <summary>
    /// A beginner looks at the fish, winds whenever the brake is quiet and never touches its setting. A practised angler sets the brake closer to what the tackle bears, turns
    /// the rod against a run, though late and not far, and wins line back in the pauses. A master does so at once and firmly.
    /// </summary>
    enum Hand { Beginner, Practised, Master }

    static (OwnRod Rod, OwnReel Reel, Mono Leader, Hook Hook) Gear(int set)
    {
        var q = Sets[set]; var first = Save.New(1); var reel = set == 0 ? first.Reels[0] : new OwnReel { Id = q.Reel }; if (set > 0) reel.FillLine(Shop.Find(Shop.Lines, reel.Kind.LineId));
        return (set == 0 ? first.Rods[0] : new OwnRod { Id = q.Rod }, reel, Shop.Find(Shop.Lines, q.Leader), Shop.Find(Shop.Hooks, q.Hook));
    }

    static float Holds(int set) { var g = Gear(set); return Shop.Holds(g.Rod, g.Reel, g.Leader, g.Hook); }

    static (string End, float Seconds, float Most) Play(string kind, float kg, int set, Hand hand, int seed)
    {
        var r = new Rand((ulong)(seed * 7919 + set * 31 + (int)(kg * 1000))); var (rod, reel, leader, hook) = Gear(set); Vector3 Turned(Vector3 v, float a) { float c = MathF.Cos(a), s = MathF.Sin(a); return new Vector3(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c); }
        var stand = Lake.DockStart + Lake.DockDir * (Lake.DockLength - 0.5f); var feet = new Vector3(stand.X, Lake.DockHeight, stand.Y); var eye = feet + new Vector3(0, 1.68f, 0);
        var at = feet + Turned(new Vector3(Lake.DockDir.X, 0, Lake.DockDir.Y), r.Range(-0.7f, 0.7f)) * r.Range(8, 16); at.Y = -Math.Min(1.4f, Lake.Depth(at.X, at.Z) * 0.9f);
        float weakest = Math.Min(Math.Min(leader.Strength * 0.92f, hook.Strength), Math.Min(rod.Load, Math.Min(reel.Load, reel.LineLoad))), brake = Math.Min(1, (hand == Hand.Beginner ? 0.70f : hand == Hand.Practised ? 0.76f : 0.86f) * weakest / reel.MaxBrake);
        float off = 0, up = 34, side = 1, react = 0, most = 0, late = hand == Hand.Practised ? 1.3f : 0.4f, far = hand == Hand.Practised ? 0.45f : 0.85f; const float dt = 1 / 60f;
        Vector3 Way() { var d = at - feet; d.Y = 0; d = Vector3.Normalize(Turned(d, off)); float e = up * MathF.PI / 180; return new Vector3(d.X * MathF.Cos(e), MathF.Sin(e), d.Z * MathF.Cos(e)); }
        var axis = Way(); Vector3 Tip() => eye + new Vector3(axis.X * 0.6f, -0.25f, axis.Z * 0.6f) + axis * rod.Kind.Length; var f = new Fight(Species.Find(kind), kg, at, Vector3.Distance(Tip(), at) - 0.15f, rod, reel, leader, hook, r);
        while (f.Over == Fight.End.None && f.Seconds < 900)
        {
            at = f.At; most = MathF.Max(most, f.LineOut); bool slips = f.Slip > 0.02f; float wantOff = 0, wantUp = 34;
            if (hand != Hand.Beginner)
            {
                var d = f.At - feet; d.Y = 0; var v = f.Speed; v.Y = 0; float across = d.X * v.Z - d.Z * v.X;
                if (slips || v.Length() > 0.8f && Vector3.Dot(v, d) > 0) { react += dt; if (react > late) { if (react < late + 0.1f && MathF.Abs(across) > 0.15f * d.Length() * v.Length()) side = across > 0 ? -1 : 1; wantOff = side * far; wantUp = 30; } }
                else { react = 0; wantUp = 48; }
            }
            off += Math.Clamp(wantOff - off, -dt * 1.6f, dt * 1.6f); up += Math.Clamp(wantUp - up, -dt * 50, dt * 50); axis = Vector3.Normalize(Vector3.Lerp(axis, Way(), dt * 8));
            f.Step(dt, Tip(), axis, feet, slips || f.Load > 0.88f ? 0 : 0.75f, brake);
            if (f.Nettable(feet) && r.Next() < 0.03f || f.LineOut < rod.Kind.Length * 1.1f && f.Liftable) return ("landed", f.Seconds, most);
        }
        return (f.Over == Fight.End.None ? "endless" : f.Over == Fight.End.Broke ? f.Snagged ? "drowned tree" : "broke " + f.BrokePart : f.Over == Fight.End.Spooled ? "line ran out" : f.Over.ToString(), f.Seconds, most);
    }

    static (int Won, int RanOut, string Words) Many(string kind, float kg, int set, Hand hand, int n)
    {
        var all = Enumerable.Range(1, n).AsParallel().Select(i => Play(kind, kg, set, hand, i)).ToArray(); int won = all.Count(x => x.End == "landed");
        string lost = string.Join(", ", all.Where(x => x.End != "landed").GroupBy(x => x.End).OrderByDescending(x => x.Count()).Take(2).Select(x => $"{x.Key} {x.Count() * 100 / n}%"));
        return (won * 100 / n, all.Count(x => x.End == "line ran out") * 100 / n, $"{won * 100 / n,3}% in {(won > 0 ? all.Where(x => x.End == "landed").Average(x => x.Seconds) : 0),3:0} s, {all.Average(x => x.Most),2:0} m out{(lost == "" ? "" : " (" + lost + ")")}");
    }

    /// <summary>The whole table, for changing the numbers with open eyes.</summary>
    static void Table()
    {
        foreach (var (kind, kg) in new[] { ("rainbow", 0.9f), ("rainbow", 2.5f), ("carp", 5f), ("carp", 8f), ("carp", 13f) })
            for (int s = 0; s < Sets.Length; s++) Console.WriteLine($"{kind,-8}{kg,5:0.0} kg, {Sets[s].Name,-16} (holds {Holds(s):0.0}) | " + string.Join(" | ", new[] { Hand.Beginner, Hand.Practised, Hand.Master }.Select(h => $"{h}: {Many(kind, kg, s, h, 30).Words,-58}")));
    }

    static void Scale()
    {
        float before = 0;
        for (int s = 0; s < Sets.Length; s++)
        {
            float holds = Holds(s); var easy = Many("carp", holds * 0.8f, s, Hand.Beginner, 30); var hard = Many("carp", Math.Min(15, holds * 2), s, Hand.Master, 30);
            Check(easy.Won >= 85 && hard.Won >= 50 && holds > before * 1.3f, $"{Sets[s].Name} holds {holds:0.0} kg: a beginner lands {easy.Won}% of carp a little lighter, a master {hard.Won}% of those twice as heavy"); before = holds;
        }
        var lost = Many("carp", 6, 0, Hand.Beginner, 30); var won = Many("carp", 6, 0, Hand.Master, 30);
        Check(lost.Won <= 10 && lost.RanOut >= 50 && won.Won >= 50, $"a 6 kg carp on the first tackle: beginner {lost.Words}; master {won.Words}");
        foreach (var h in new[] { Hand.Beginner, Hand.Practised }) { var t = Many("rainbow", 0.6f, 0, h, 30); Check(t.Won >= 93, $"a 0.6 kg trout on the first tackle, {h}: {t.Words}"); }
    }

    /// <summary>The old, very large fish: whether they bite where and when they are said to, and hardly ever anywhere else.</summary>
    static void Olds()
    {
        bool Takes(World w, Vector2 spot, float minutes, Bait bait, string hook, string leader, float depth, int seed, out int others)
        {
            var save = Save.New(1); var t = new Trip(w, seed) { Rod = save.Rods[0], Reel = save.Reels[0], Rig = new Rig { Bait = (int)bait, HookId = hook, LeaderId = leader, Depth = Math.Min(depth, Lake.Depth(spot) - 0.05f) }, Baited = true }; others = 0;
            var shore = Lake.ShorePoint(MathF.Atan2(spot.Y, spot.X)) * 1.015f; var way = spot - shore; var h = new Hands { Tip = new Vector3(shore.X, 3, shore.Y), Axis = Vector3.Normalize(new Vector3(way.X, 2, way.Y)), Feet = new Vector3(shore.X, 0.3f, shore.Y), Brake = 0.4f }; const float dt = 1 / 30f;
            for (float x = 0; x < minutes * 60; x += dt)
            {
                if (t.Doing == Doing.Ready) { t.Baited = true; t.SetClip = way.Length(); t.Cast(h.Tip, way, 1); }
                w.Step(dt); t.Step(dt, h); var v = t.Visitors.Find(q => q.Now == Visitor.Step.Holding); if (v != null && v.From.Old) return true; if (v != null) { others++; t.BackIn(); } else if (!t.Baited && t.Doing == Doing.Waiting) t.BackIn();
            }
            return false;
        }
        var homes = Enumerable.Range(1, 4).SelectMany(seed => new World(seed, 30).Shoals.All.Select((s, i) => (seed, s, i)).Where(x => x.s.Old)).ToArray();
        int Found(Func<Shoal, double> hour, Func<Shoal, (Bait, string, string)> rig) => homes.AsParallel().Count(x => { var w = new World(x.seed, 24 + hour(x.s) - 0.5); var s = w.Shoals.All[x.i]; var q = rig(s.Kind == null ? x.s : s); return s.Fish.Count > 0 && Takes(w, s.Home, 8, q.Item1, q.Item2, q.Item3, s.Depth, x.seed * 100 + x.i, out _); }) * 100 / homes.Length;
        (Bait, string, string) Right(Shoal s) => s.Kind.Id == "carp" ? (Bait.Corn, "hook_6", "line_18") : s.Kind.Trophy > 1.5f ? (Bait.Nightcrawler, "hook_4", "line_18") : (Bait.Nightcrawler, "hook_8", "line_14");
        int right = Found(s => s.Hour, Right), small = Found(s => s.Hour, s => (Bait.Maggot, "hook_14", "line_12")), late = Found(s => s.Hour + 9, Right);
        Check(right >= 40 && small < right * 0.6f && late < right * 0.6f, $"an old fish takes within 8 minutes at its place in {right}% at its hour with a big bait, {small}% with a maggot, {late}% at the wrong hour");
        int took = 0; int old = Enumerable.Range(1, 8).AsParallel().Count(seed => { bool o = Takes(new World(seed, 24 + 5 + seed % 4 * 4), Lake.DockStart + Lake.DockDir * (Lake.DockLength + 8), 20, Bait.RedWorm, "hook_12", "line_12", 1.4f, seed, out int n); System.Threading.Interlocked.Add(ref took, n); return o; });
        Check(old <= 1, $"off the dock {took} others took the bait in 160 minutes, and {old} of the old ones");
        var here = new World(3, 30); var there = new World(3, 30); foreach (var line in here.Shoals.Talk(30)) Console.WriteLine("      " + line); Check(here.Shoals.Talk(30).SequenceEqual(there.Shoals.Talk(30, true)) && here.Shoals.Talk(30).Count == 3, "host and guest hear the same talk at the lodge");
        // Caught, it stays away for as long as others keep their places. Lost, it goes home.
        int k = here.Shoals.All.FindIndex(s => s.Old); var one = here.Shoals.All[k]; float kg = one.Fish[0]; here.Do(new Deed { What = Deed.Kind.Take, Shoal = k, A = kg }); here.Pass(6); bool away = one.Fish.Count == 0 && here.Shoals.Gone.Count == 1; var again = new World(3, here.Hours); again.Shoals.Know(new List<int>(here.Shoals.Gone)); away &= again.Shoals.All[k].Fish.Count == 0;
        there.Do(new Deed { What = Deed.Kind.Take, Shoal = k, A = kg }); there.Do(new Deed { What = Deed.Kind.Back, Shoal = k, A = kg }); here.Pass(200); Check(away && there.Shoals.All[k].Fish.Count == 1 && there.Shoals.Gone.Count == 0 && one.Fish.Count == 1, "a caught old fish stays away, also after loading; a lost one goes home; after some days another lives there");
    }
}
