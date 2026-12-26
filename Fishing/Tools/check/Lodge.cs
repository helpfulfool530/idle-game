using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>The standing at the lodge, the orders that grow with it, and the days that bring something to eat.</summary>
static partial class Program
{
    static void Lodge(string only = "", int often = 1)
    {
        // Each kind of rise, with a bait that looks like it and one that does not, on the day itself and as if it were an ordinary one.
        var found = new Dictionary<string, List<(int Seed, int Day, Rise What)>>(); int none = 0, days = 0; for (int seed = 1; seed <= 30; seed++) { var sky = new Sky(seed); for (int d = 1; d < 25; d++) { days++; var x = Rise.Of(seed, d, sky); if (x == null) { none++; continue; } if (!found.TryGetValue(x.Name, out var l)) found[x.Name] = l = new List<(int, int, Rise)>(); l.Add((seed, d, x)); } }
        Check(found.Count == 6 && none > days / 8 && none < days / 2, $"six things to eat turn up, and {none * 100 / days}% of the days are ordinary: {string.Join(", ", found.Select(f => $"{f.Key} {f.Value.Count}"))}");
        float Hour(List<Tally> l) => l.Sum(t => t.Bites) / (l.Sum(t => t.Seconds) / 3600); 
        // A single trophy is worth more than a morning of other fish. So the few best stretches count no more than the next one, or chance would decide.
        float Pay(List<Tally> l) { float most = l.OrderByDescending(t => t.Money).ElementAt(l.Count / 16).Money; return l.Sum(t => Math.Min(t.Money, most)) / (l.Sum(t => t.Seconds) / 3600); }
        // The angler stands where fish of a kind that eats it are within reach, as somebody does who sees the rings.
        List<Tally> Fish(string rise, bool plain, Bait like, Bait bait, string hook, float up) => Enumerable.Range(0, rise[0] == 'W' ? Math.Max(3, often) /* the closest of them, which 48 days leave to chance */ : often).SelectMany(n => found[rise].Take(48)).Select((q, i) => (q, i)).AsParallel().Select(o => { var (q, i) = o;
            var world = new World(q.Seed, q.Day * 24 + q.What.From + 0.4); world.Shoals.Ordinary = plain; world.Shoals.Settle(world.Hours); var near = world.Shoals.All.Where(s => !s.Old && s.Fish.Count > 0 && q.What.Feeds(s.Kind) && s.Kind.Likes[(int)like] >= 0.5f).OrderBy(s => Vector2.Distance(s.At, Lake.ShorePoint((float)Math.Atan2(s.At.Y, s.At.X)))).Skip(i % 4).First(); float a = (float)Math.Atan2(near.At.Y, near.At.X); var spot = near.At; float bed = Lake.Depth(spot);
            if ((int)bait >= Shop.Naturals) { var reel = new OwnReel { Id = "reel_creek" }; reel.FillLine(Shop.Find(Shop.Lines, "line_18")); var lure = Shop.Lures.First(l => l.Kind == bait); return Spin(new Trip(world, i) { Rod = new OwnRod { Id = lure.Grams > 8 ? "rod_cutbank" : "rod_kestrel" }, Reel = reel, Rig = new Rig { LureId = lure.Id, LeaderId = "line_18" } }, Right, null, a - 0.3f, a + 0.3f, 480, new Rand((ulong)i)); }
            var t = Trip(q.Seed, 30, "rod_heron", "reel_creek", "line_18", "line_14", hook, "float_quill", bait, Math.Max(0.3f, up > 0 ? Math.Min(up, bed - 0.06f) : bed - 0.06f)); var own = new Trip(world, i) { Rod = t.Rod, Reel = t.Reel, Rig = t.Rig, Baited = true }; return Go(own, spot, 480, 0.45f, 0.5f, new Rand((ulong)i));
        }).ToList();
        foreach (var (rise, bait, hook, up, other, oHook, oUp) in new[] { ("Mayflies hatch", Bait.Cricket, "hook_12", 0.5f, Bait.RedWorm, "hook_12", 0f), ("Flying ants", Bait.Cricket, "hook_12", 0.5f, Bait.RedWorm, "hook_12", 0f), ("Cottonwood fluff", Bait.Bread, "hook_6", 0.5f, Bait.Maggot, "hook_12", 0f), ("Worms in the water", Bait.RedWorm, "hook_12", 0f, Bait.Cricket, "hook_12", 0.6f), ("Small fish at the shore", Bait.Spinner, "", 0f, Bait.RedWorm, "hook_12", 0f), ("Crayfish are out", Bait.Nightcrawler, "hook_8", 0f, Bait.Maggot, "hook_16", 0f) })
        {
            if (!rise.Contains(only)) continue;
            List<Tally> with = Fish(rise, false, bait, bait, hook, up), plain = Fish(rise, true, bait, bait, hook, up), off = Fish(rise, false, bait, other, oHook, oUp), offPlain = Fish(rise, true, bait, other, oHook, oUp);
            Check(Hour(with) > 1.05f * Hour(plain) && Pay(with) > 1.05f * Pay(plain) && Pay(with) > Pay(off), $"{rise}: {bait} brings {Hour(with):0} bites and ${Pay(with):0} an hour instead of {Hour(plain):0} and ${Pay(plain):0}, and {other} {Hour(off):0} and ${Pay(off):0} instead of {Hour(offPlain):0} and ${Pay(offPlain):0}");
        }

        // The standing: a new save, one that has done two of three deeds, and one that skipped a step.
        var save = Save.New(3); Check(Standing.Of(save) == 0, "everybody begins as a newcomer"); foreach (var id in new[] { "perch", "bluegill", "shiner", "crappie", "peamouth" }) save.Note(new Catch { Kind = id, Weight = Species.Find(id).Usual }); Check(Standing.Of(save) == 0, "one deed is not enough"); save.Delivered = 2; Check(Standing.Of(save) == 1, "two of the three are");
        save.Delivered = 50; for (int i = 0; i < 14; i++) save.Tales.Add(new Tale { Name = "x" + i, Kind = "carp", Met = 1 }); Check(Standing.Of(save) == 1, "no step is skipped: old fish and orders alone make nobody a master"); foreach (var k in Species.All) save.Note(new Catch { Kind = k.Id, Weight = k.Trophy }); Check(Standing.Of(save) == 5, $"with a trophy of nearly every kind one is a {Standing.All[Standing.Of(save)].Name.ToLowerInvariant()}");
        Check(Species.All.Count(k => k.Olds > 0) >= 10 && Shop.Rods.All(r => r.Rank < 6) && Shop.Rods.Where(r => r.Rank == 0).Select(r => r.Way).Distinct().Count() == 3, "every way of fishing is open to a newcomer, and nothing in the shop asks for the last step");
        float Best(int day, Save s) { s.OrderDay = -1; s.DayBegins(day); return s.Asked.Sum(o => o.Pays * o.Count); } var fresh = Save.New(3); float first = Enumerable.Range(1, 20).Average(d => Best(d, fresh)), later = Enumerable.Range(1, 20).Average(d => Best(d, save)); Best(4, save); Check(later > 1.5f * first && save.Orders.Any(o => o.Count == 1 && o.AtLeast >= (Species.Find(o.Kind).Usual + Species.Find(o.Kind).Trophy) / 2 * 0.94f), $"the orders of a day come to ${first:0} for a newcomer and ${later:0} for a master, with one for a large fish");
        var top = new OwnReel { Id = "reel_glacier" }; top.FillLine(top.Kind.LineId is var id2 ? Shop.Find(Shop.Lines, id2) : null); float holds = Shop.Holds(new OwnRod { Id = "rod_obsidian" }, top, Shop.Find(Shop.Lines, "line_32"), Shop.Find(Shop.Hooks, "hook_2")); Check(holds > 14, $"the best tackle there is holds {holds:0.0} kg in steady hands: any carp in the lake");
    }
}
