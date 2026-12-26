using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fishing.Core;

/// <summary>Whether the fingers on a fish bend alike. In a hand at rest no finger stands up between bent ones: neighbours differ by little, at every joint, whatever they lie on.</summary>
static partial class Anatomy
{
    /// <summary>The most that two neighbours may differ at a joint, in degrees.</summary>
    const float Alike = 20;
    static readonly string[] joints = { "mf", "pf", "df" };

    /// <summary>The bend of the four fingers of one hand at their three joints, and by how much neighbours differ at most.</summary>
    static (float most, string say) Bent(Arms a, int side)
    {
        float most = 0; string say = ""; foreach (string j in joints) { var v = Enumerable.Range(2, 4).Select(f => a.Read(side, j + f)).ToArray(); for (int f = 0; f < 3; f++) most = MathF.Max(most, MathF.Abs(v[f] - v[f + 1])); say += $" {j} {string.Join("/", v.Select(x => x.ToString("0")))}"; } return (most, say);
    }

    /// <summary>All kinds from the smallest to the largest, both hands.</summary>
    public static void Even(Action<bool, string> check, bool tell, int sizes = 10)
    {
        var m = Load(); var all = Species.All.SelectMany(s => Sizes(s, sizes).Select(kg => (s.Id, kg))).ToArray(); var most = new float[all.Length]; var said = new string[all.Length]; Parallel.ForEach(Species.All, s => Drawn(s.Id));
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 2 / 3) }, k =>
        {
            var f = Fish(all[k].Id, all[k].kg); var c = Arms.Lay(m, f); var a = new Arms(m); var (at, ahead, back) = Arms.Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); said[k] = $"   {all[k].Id} {all[k].kg:0.000} kg, {f.Metres * 100:0} cm:";
            for (int s = 0; s < 2; s++) if (c.Grips[s] != null) { var (d, say) = Bent(a, s); most[k] = MathF.Max(most[k], d); said[k] += $"  {"LR"[s]} {d:0}:{say}"; }
        });
        for (int k = 0; k < all.Length; k++) if (tell || most[k] > Alike + 0.5f && sizes == 10) Console.WriteLine(said[k]); int worst = Array.IndexOf(most, most.Max());
        check(most[worst] <= Alike + 0.5f, $"the fingers on a fish bend alike, neighbours within {Alike:0} degrees at every joint, on all kinds from the smallest to the largest: {most.Count(x => x > Alike + 0.5f)} of {all.Length} do not; the most is {most[worst]:0} on a {all[worst].Id} of {Species.Find(all[worst].Id).Length(all[worst].kg):0} cm");
    }
}
