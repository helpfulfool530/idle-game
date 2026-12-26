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

    static Vector3 Turned(Vector3 v, float a) { float c = MathF.Cos(a), s = MathF.Sin(a); return new Vector3(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c); }

    static (string End, float Seconds, float Most) Play(string kind, float kg, int set, Hand hand, int seed)
    {
        var r = new Rand((ulong)(seed * 7919 + set * 31 + (int)(kg * 1000))); var (rod, reel, leader, hook) = Gear(set);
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
        string Big(Shoal s) => s.Kind.Id == "carp" ? "hook_6" : s.Kind.Trophy > 1.3f ? "hook_4" : s.Kind.Mouth > 0.08f ? "hook_8" : "hook_12"; (Bait, string, string) Right(Shoal s) => (s.Loves, Big(s), s.Kind.Trophy > 1.3f ? "line_18" : "line_14");
        (Bait, string, string) Other(Shoal s) => ((Bait)Enumerable.Range(0, (int)Bait.Boilie).Where(i => i != (int)s.Loves && i != (int)Bait.Maggot).OrderByDescending(i => s.Kind.Likes[i]).First(), Big(s), s.Kind.Trophy > 1.3f ? "line_18" : "line_14");
        int right = Found(s => s.Hour, Right), small = Found(s => s.Hour, s => (Bait.Maggot, "hook_14", "line_12")), late = Found(s => s.Hour + 9, Right), other = Found(s => s.Hour, Other);
        Check(right >= 40 && small < right * 0.6f && late < right * 0.6f && other < right * 0.85f && other > 10, $"an old fish takes within 8 minutes at its place in {right}% at its hour with its own bait, {other}% with another good one, {small}% with a maggot, {late}% at the wrong hour");
        int took = 0; int old = Enumerable.Range(1, 8).AsParallel().Count(seed => { bool o = Takes(new World(seed, 24 + 5 + seed % 4 * 4), Lake.DockStart + Lake.DockDir * (Lake.DockLength + 8), 20, Bait.RedWorm, "hook_12", "line_12", 1.4f, seed, out int n); System.Threading.Interlocked.Add(ref took, n); return o; });
        Check(old <= 1, $"off the dock {took} others took the bait in 160 minutes, and {old} of the old ones");
        var here = new World(3, 30); var there = new World(3, 30); foreach (var h in here.Shoals.Talk(30)) Console.WriteLine("      " + h.Text); Check(here.Shoals.Talk(30).Select(h => h.Text).SequenceEqual(there.Shoals.Talk(30, true).Select(h => h.Text)) && here.Shoals.Talk(30).Count == 3, "host and guest hear the same talk at the lodge");
        var names = here.Shoals.All.Where(s => s.Old).Select(s => s.Called).ToList(); Check(names.Distinct().Count() == names.Count, "every old fish has a name of its own: " + string.Join(", ", names));
        var told = Save.New(3); for (int day = 0; day < 4; day++) { var w = new World(3, 24 * (4 + day) + 10); foreach (var h in w.Shoals.Talk(w.Hours)) told.Learn(w, h.Fish, h.Clue); } int whole = told.Tales.Count(t => t.Place != null && t.Hour >= 0 && t.Bait >= 0); Check(told.Tales.Count == 5 && whole >= 2, $"who listens for four days hears of {told.Tales.Count} old fish, and everything about {whole} of them");
    }

    /// <summary>What becomes of a fish that is kept, lost or let go.</summary>
    static void Lives()
    {
        var save = Save.New(3); save.Hours = 30; var w = save.Wake(); int k = w.Shoals.All.FindIndex(s => s.Old && s.Kind.Id == "carp"); var one = w.Shoals.All[k]; string name = one.Called; float kg = one.Fish[0];
        Catch Of(Shoal s, float weight) => new Catch { Kind = s.Kind.Id, Weight = weight, Length = s.Kind.Length(weight), Hours = w.Hours };
        // Lost, it goes home. Let go, it stays away for some days and is heavier then. Kept, another takes its place.
        w.Do(new Deed { What = Deed.Kind.Take, Shoal = k, A = kg }); w.Do(new Deed { What = Deed.Kind.Back, Shoal = k, A = kg }); bool home = one.Fish.Count == 1 && one.Called == name;
        w.Do(new Deed { What = Deed.Kind.Take, Shoal = k, A = kg }); var c = Of(one, kg); save.Landed(c, w, one); float money = save.Money, paid = save.Release(c, w, one); w.Pass(6); save.Hours = w.Hours; w = save.Wake(); one = w.Shoals.All[k]; bool away = one.Fish.Count == 0; w.Pass(96); save.Hours = w.Hours; w = save.Wake(); one = w.Shoals.All[k];
        Check(home && away && paid > 0 && c.Called == name && one.Called == name && one.Fish.Count == 1 && one.Fish[0] > kg, $"{name} got away and went home; let go, it came back after some days with {one.Fish[0]:0.00} instead of {kg:0.00} kg");
        w.Do(new Deed { What = Deed.Kind.Take, Shoal = k, A = one.Fish[0] }); c = Of(one, kg * 1.02f); float read = save.Landed(c, w, one); save.Keep(c, w, one); w.Pass(96); save.Hours = w.Hours; w = save.Wake(); one = w.Shoals.All[k]; Check(read > 0 && one.Called != name && one.Fish.Count == 1 && save.Tales.Exists(t => t.Name == name && t.Kept && t.Met == 2), $"{name} was kept, and {one.Called} took its place");
        // A marked trout.
        int j = w.Shoals.All.FindIndex(s => !s.Old && s.Kind.Id == "rainbow" && s.Fish.Exists(f => f > 0.35f)); var from = w.Shoals.All[j]; float was = from.Fish.First(f => f > 0.35f); w.Do(new Deed { What = Deed.Kind.Take, Shoal = j, A = was }); c = Of(from, was); save.Landed(c, w, from); paid = save.Release(c, w, from);
        w.Pass(2); w.Shoals.Return(save.Tags, w.Hours); bool hidden = save.Tags[0].Now == 0; w.Pass(24 * 10); save.Hours = w.Hours; w = save.Wake(); float now = save.Tags[0].Now; var swims = w.Shoals.All.Where(s => s.Fish.Contains(now)).ToList(); w.Shoals.Return(save.Tags, w.Hours); int copies = w.Shoals.All.Sum(s => s.Fish.Count(f => f == save.Tags[0].Now));
        c = Of(swims[0], now); read = save.Landed(c, w, swims[0]); Check(paid > 0 && hidden && copies == 1 && swims[0].Kind.Id == "rainbow" && now > was * 1.08f && c.Was == was && read > paid, $"a marked trout of {was:0.00} kg swims in one shoal, weighs {now:0.00} kg ten days later, and is known again");
        int met = Enumerable.Range(1, 12).AsParallel().Count(seed => { var own = Save.New(3); own.Hours = 24 * 9 + 18; own.Tags.Add(new Tag { Kind = "rainbow", Lake = 3, Weight = 0.5f, First = 0.5f, Free = 30, X = 10, Z = -40 }); var x = own.Wake(); return x.Shoals.All.Exists(q => q.Fish.Contains(own.Tags[0].Now)) && x.Shoals.Marked.Contains(own.Tags[0].Now); }); Check(met == 12, "marked fish are known to the lake after loading");
        // An older save.
        var old = Save.New(3); old.Hours = 30; old.Gone.Add(k); w = old.Wake(); Check(w.Shoals.All[k].Fish.Count == 0 && old.Gone.Count == 0, "an old fish that was caught in an earlier version of the game stays away");
        // Days of another length.
        var slow = new World(3, 30) { Pace = 0.5f }; var normal = new World(3, 30); slow.Step(10); normal.Step(10); Check(Math.Abs((slow.Hours - 30) * 2 - (normal.Hours - 30)) < 1e-6, "days can be made twice as long");
    }

    /// <summary>Whether the game can say why a fish was lost.</summary>
    static void Losses()
    {
        var seen = new Dictionary<Loss.Why, Loss>(); int bad = 0;
        foreach (var (kind, kg, set, brake, how) in new[] { ("carp", 6f, 0, 0.45f, 0), ("carp", 6f, 0, 0.95f, 0), ("rainbow", 2f, 0, 0.95f, 0), ("bass", 2f, 0, 0.4f, 2), ("rainbow", 1f, 1, 0.4f, 1), ("crappie", 0.6f, 1, 0.9f, 0) })
            for (int seed = 1; seed <= 12; seed++)
            {
                var r = new Rand((ulong)(seed * 71 + kg * 10)); var (rod, reel, leader, hook) = Gear(set); var rig = new Rig { LeaderId = leader.Id, HookId = hook.Id }; var stand = Lake.DockStart + Lake.DockDir * (Lake.DockLength - 0.5f); var feet = new Vector3(stand.X, Lake.DockHeight, stand.Y); var at = feet + new Vector3(Lake.DockDir.X, 0, Lake.DockDir.Y) * 14; at.Y = -1.2f; if (how == 2) at = Lake.Snags.OrderBy(w => Vector3.Distance(w, feet)).First() + new Vector3(0, 0.4f, 0); var way = Vector3.Normalize(new Vector3(Lake.DockDir.X, 0.6f, Lake.DockDir.Y)); var tip = feet + new Vector3(0, 1.4f, 0) + way * rod.Kind.Length; var f = new Fight(Species.Find(kind), kg, at, Vector3.Distance(tip, at) - 0.15f, rod, reel, leader, hook, r); const float dt = 1 / 60f;
                while (f.Over == Fight.End.None && f.Seconds < 300) { if (how == 1 && f.Seconds > 6) f.LineOut += 1.2f * dt; f.Step(dt, tip, way, feet, how == 1 && f.Seconds > 6 || f.Slip > 0.02f ? 0 : 0.75f, brake); if (f.Nettable(feet)) break; }
                if (f.Over == Fight.End.None) continue; var l = Loss.Of(f, rod, reel, leader, hook, 30); seen[l.Cause] = l; if (l.Line.Length < 1 || l.Mark < 0 || l.Mark >= l.Line.Length || l.Better <= 0 || l.Line.Any(float.IsNaN) || (l.Cause == Loss.Why.TooTight && l.Better >= brake)) bad++;
            }
        Check(seen.Count >= 4 && bad == 0, "a lost fish leaves a reason: " + string.Join("; ", seen.Values.Select(l => $"{l.Cause} ({l.Kind}, {l.Part}, went wrong {l.Before:0.0} s before the end, brake at {l.Slipped:0.0} kg, bears {l.Bears:0.0}, better {l.Better * 100:0}%)")));
    }

    /// <summary>The first lesson: a fish comes soon, wherever the hook hangs, and stays on.</summary>
    static void Taught()
    {
        var all = Enumerable.Range(1, 12).AsParallel().Select(seed => { var own = Save.New(seed); own.Hours = 5.5 + seed * 2; var t = new Trip(own.Wake(), seed) { Rod = own.Rods[0], Reel = own.Reels[0], Rig = own.Rig, Teach = true }; var spot = Lake.DockStart + Lake.DockDir * (Lake.DockLength + 9); var g = Go(t, spot, 240, 0.4f, 0.9f, new Rand((ulong)seed)); return g; }).ToList();
        Check(all.All(g => g.Landed > 0) && all.Average(g => g.FirstTouch) < 40, $"in the first lesson somebody new lands {all.Average(g => g.Landed):0.0} fish in four minutes, the first touch after {all.Average(g => g.FirstTouch):0} s, of {all.Average(g => g.Kg / Math.Max(1, g.Landed)):0.00} kg");
    }
}
