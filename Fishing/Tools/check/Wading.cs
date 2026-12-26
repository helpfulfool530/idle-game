using System;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>Waders: how far out they bring somebody, that nobody goes deeper, and what the same light rig catches from there.</summary>
static partial class Program
{
    static void Wading()
    {
        Console.WriteLine("Waders"); { var s = Save.New(3); Check(s.Wades == Lake.Boots, "without them one stands in 0.65 m"); s.Money = 5000; s.Buy(Array.Find(Shop.Gear, g => g.Id == Shop.Waders)); Check(s.Wades == Lake.Waders, "with them in 1.1 m"); }
        foreach (int water in new[] { 0, 1 })
        {
            Lake.Go(water); float Far(float a, float deep) { var p = Lake.ShorePoint(a); var i = -Vector2.Normalize(p); float d = 0; while (d < 40 && Lake.Depth(p + i * d) < deep) d += 0.1f; return d; }
            var round = Enumerable.Range(0, 180).Select(i => i * MathF.PI / 90).ToArray(); float boots = round.Average(a => Far(a, Lake.Boots)), waders = round.Average(a => Far(a, Lake.Waders)); string at = water == 0 ? "the lake" : "the tarn";
            Check(waders > boots + 0.8f, $"at {at} boots go {boots:0.0} m out and waders {waders:0.0} m, on the average");
            int deep = 0; for (float x = -90; x < 90; x += 0.5f) for (float z = -90; z < 90; z += 0.5f) if (Lake.Walks(x, z, Lake.Waders) && Lake.Ground(x, z) < -1.11f && !Lake.OnDock(x, z, 0.1f)) deep++; Check(deep == 0, $"nobody walks deeper than that at {at}");
            // How many of the old fish a light rod reaches from the bank or the dock, in boots and in waders.
            var homes = Enumerable.Range(1, 24).SelectMany(seed => new World(seed | (water == 1 ? Up : 0), 30).Shoals.All.Where(f => f.Old).Select(f => f.Home)).ToArray(); float Near(Vector2 home, float deep) { float least = 999; for (int i = 0; i < 360; i++) { float a = i * MathF.PI / 180; var p = Lake.ShorePoint(a); var q = p - Vector2.Normalize(p) * (deep > 0 ? Far(a, deep) - 0.1f : -0.5f); least = MathF.Min(least, Vector2.Distance(q, home)); } if (water == 0) least = MathF.Min(least, Vector2.Distance(home, Lake.DockStart + Lake.DockDir * Lake.DockLength)); return least; }
            foreach (float reach in new[] { 14f, 18, 24, 32 }) Console.WriteLine($"      old fish within {reach} m: from the bank {homes.Count(h => Near(h, 0) < reach) * 100 / homes.Length}%, in boots {homes.Count(h => Near(h, Lake.Boots) < reach) * 100 / homes.Length}%, in waders {homes.Count(h => Near(h, Lake.Waders) < reach) * 100 / homes.Length}%");
            const int trips = 72; foreach (var (name, bait, up) in water == 0 ? new[] { ("worm", Bait.RedWorm, 1.6f), ("salmon egg", Bait.SalmonEgg, 2.4f) } : new[] { ("cricket", Bait.Cricket, 0.7f), ("maggot, deep", Bait.Maggot, 2.4f) })
            {
                (float Fish, float Money) From(float stands)
                {
                    var all = Enumerable.Range(1, trips).AsParallel().Select(seed =>
                    {
                        Stands = stands; var r = new Rand((ulong)seed); var shore = Lake.ShorePoint(seed * 2.39996f); var spot = shore * Math.Max(0.02f, 1 - 30 / shore.Length());
                        var t = Trip(seed | (water == 1 ? Up : 0), 24 + new[] { 6.0, 10, 15, 19.5 }[seed % 4], "rod_heron", "reel_creek", "line_16", "line_12", "hook_12", "float_quill", bait, up); var o = Angle(t, null, spot, null, null, default, 900, new Manner { Hand = Hand.Practised }, r, false); Stands = 0; return o;
                    }).ToList();
                    float hours = all.Sum(o => o.Seconds) / 3600; return (all.Sum(o => o.Fish.Count) / hours, all.Sum(o => o.Fish.Sum(c => c.Price)) / hours);
                }
                var bank = From(0); var boot = From(Lake.Boots); var wade = From(Lake.Waders); Console.WriteLine($"      {name} at {at}: from the bank {bank.Fish:0} fish and ${bank.Money:0} an hour, in boots {boot.Fish:0} and ${boot.Money:0}, in waders {wade.Fish:0} and ${wade.Money:0}");
            }
        }
        Lake.Go(0);
    }
}
