using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>The player's arms and hands: bones of true length, joints within their limits, flesh that keeps its volume, and hands that lie on what they hold.</summary>
static partial class Anatomy
{
    static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
    public static Arms.Model Load() => new Arms.Model(File.ReadAllBytes(Path.Combine(Root, "Assets/Resources/People/arm.bytes")));
    static Quaternion X(float d) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, d * MathF.PI / 180);

    /// <summary>Looks for the places of rod and shoulders at which both arms are at ease.</summary>
    public static int Seek()
    {
        var m = Load(); var a = new Arms(m); float[] R(params float[] v) => v; float shoulder = 0;
        string Best(string what, (float pitch, float raised, float back, float low)[] poses, IEnumerable<(string, Action)> ways)
        {
            var all = new List<(float, string)>();
            foreach (var (name, put) in ways)
            {
                put(); Arms.Home = new Vector3(0.198f, shoulder, 0.016f); float r = 0, l = 0, slide = 0, right = 0; string say = "";
                foreach (var p in poses)
                {
                    var (at, turn) = Arms.RodAt(p.pitch, p.raised, p.back, 0, p.low); a.Anew(); a.Rod(at, turn); r = MathF.Max(r, a.Both[1].Minds); right = MathF.Max(right, Vector3.Distance(a.Both[1].Shoulder, Arms.Home)); say += $"  {a.Read(1, "pro"):0}/{a.Read(1, "wflex"):0}/{a.Read(1, "wdev"):0}/{a.Read(1, "elbow"):0}";
                    void Left(int k) { l = MathF.Max(l, a.Both[0].Minds); slide = MathF.Max(slide, Vector3.Distance(a.Both[0].Shoulder, Arms.Home * new Vector3(-1, 1, 1))); if (k == 0) say += $" | {a.Read(0, "pro"):0}/{a.Read(0, "wflex"):0}/{a.Read(0, "wdev"):0}/{a.Read(0, "elbow"):0}"; }
                    if (p.back > 0.3f) { a.Draw(at, turn); Left(0); } else for (int k = 0; k < 360; k += 120) { a.Wind(Arms.KnobAt(at, turn, k), turn); Left(k); }
                }
                all.Add((r + l + slide * 60 + right * 60, $"{what} {name}: right {r:0.0} left {l:0.0} slide {slide * 1000:0} {right * 1000:0} {say}"));
            }
            return string.Join("\n", all.OrderBy(q => q.Item1).Take(3).Select(q => $"{q.Item1:0.0} " + q.Item2));
        }
        shoulder = 1.55f;
        foreach (float end in R(.24f, .29f, .345f)) foreach (float most in R(95, 108, 120))
        {
            IEnumerable<(string, Action)> Backs() { foreach (float lean in R(0, 15, 30)) foreach (float x in R(.06f, .12f, .18f, .24f)) foreach (float y in R(-.05f, -.10f, -.15f)) foreach (float z in R(.32f, .38f, .44f)) { var v = new Vector3(x, y, z); float le = lean; yield return ($"{v} lean {lean}", () => { Arms.End = end; Arms.Yaw = -12; Arms.Behind = v; Arms.Most = most; Arms.Lean = le; }); } }
            Console.WriteLine($"-- end {end} most {most}\n" + Best("back", new[] { (0f, 0f, 1f, 38f), (20, 0, 1, 34), (0, 0, 0.35f, 38), (0, 0, 0.65f, 38) }, Backs()));
        }
        return 0;
    }

    sealed class Traced { public float x0 { get; set; } public float x1 { get; set; } public float body0 { get; set; } public float body1 { get; set; } public float[] top { get; set; } public float[] bottom { get; set; } public float wide { get; set; } = 0.55f; }
    /// <summary>The body of a fish of one kind and weight, as the game shows it.</summary>
    public static Arms.Body Fish(string kind, float kg)
    {
        var t = System.Text.Json.JsonSerializer.Deserialize<Traced>(File.ReadAllText(Path.Combine(Root, "Assets/Resources/Fish/" + kind + ".json"))); float plump = MathF.Sqrt(Species.Plump(kg)); float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); } float Fat(float z) => 1 + (plump - 1) * (0.30f + 0.95f * Smooth(-0.38f, -0.12f, z) * Smooth(0.42f, 0.16f, z));
        return new Arms.Body(Species.Find(kind).Length(kg) / 100, q => Arms.Ring(q, t.top, t.bottom, t.x0, t.x1, t.body0, t.body1, t.wide, Fat));
    }
    public static readonly (string, float)[] Catches = { ("shiner", 0.02f), ("shiner", 0.05f), ("bluegill", 0.12f), ("bluegill", 0.25f), ("perch", 0.2f), ("bullhead", 0.4f), ("crappie", 0.5f), ("rainbow", 0.5f), ("rainbow", 1.2f), ("bass", 2.2f), ("pikeminnow", 3), ("carp", 4), ("carp", 9) };
    /// <summary>The fish where the game shows it (Game.Hold), in the angler's space.</summary>
    public static (Vector3 at, Vector3 ahead, Vector3 back) Shown(float m, float turned = 0, float tipped = 0)
    {
        float far = MathF.Min(0.40f + 0.38f * m + MathF.Max(0, m - 0.95f) * 0.5f, 0.95f); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turned * MathF.PI / 180); var ahead = Vector3.Transform(-Vector3.UnitX, turn);
        return (Arms.Eyes + new Vector3(-0.30f, m < Arms.Small ? -0.22f : -0.07f, 1) * far, ahead, Vector3.Transform(Vector3.UnitY, Quaternion.CreateFromAxisAngle(ahead, (tipped - (m < Arms.Small ? 24 : 0)) * MathF.PI / 180)));
    }
    public static int Fishes(string dump)
    {
        var m = Load(); var a = new Arms(m); BinaryWriter w = dump == null ? null : new BinaryWriter(File.Create(dump)); w?.Write(Catches.Length);
        foreach (var (kind, kg) in Catches)
        {
            var f = Fish(kind, kg); var t = System.Diagnostics.Stopwatch.StartNew(); var c = Arms.Lay(m, f); double ms = t.Elapsed.TotalMilliseconds; var (at, ahead, back) = Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); Console.WriteLine($"{kind} {kg} kg, {f.Metres * 100:0} cm: {ms:0} ms");
            var turn = Arms.Facing(ahead, back); w?.Write(f.Metres);
            for (int s = 0; s < 2; s++)
            {
                var p = a.Skin(s); if (w != null) foreach (var v in p) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); } if (c.Grips[s] == null) continue; float D(int i) => f.Far(Vector3.Transform(p[i] - at, Quaternion.Conjugate(turn))) * 1000; float deep = 0; for (int i = 0; i < p.Length; i++) deep = MathF.Min(deep, D(i));
                Console.WriteLine($"   {"LR"[s]} deepest {deep:0.00}  " + string.Join(" ", new[] { "dp1", "dp2", "dp3", "dp4", "dp5", "mp3", "pp3", "heads", "heel" }.Select(k => $"{k} {m.Pads[k].Select(D).OrderBy(x => x).Take(Math.Max(4, m.Pads[k].Length / 8)).Average():0.0}")));
                Console.WriteLine("      " + string.Join(" ", new[] { "pro", "wflex", "wdev", "elbow", "mf2", "pf2", "mf3", "pf3", "mf4", "pf4", "mf5", "pf5", "tcf", "tcs", "tcr", "tmf", "tif" }.Select(k => $"{k} {a.Read(s, k):0}")) + $" minds {a.Both[s].Minds:0.0} shoulder {Vector3.Distance(a.Both[s].Shoulder, Arms.Home * new Vector3(s == 1 ? 1 : -1, 1, 1)) * 1000:0}");
            }
            if (w != null) for (int i = 0; i <= 48; i++) { var r = f.At(i / 48f); for (int k = 0; k < 32; k++) { float b = k * MathF.PI / 16; var v = at + Vector3.Transform(new Vector3(MathF.Sin(b) * r.wide, r.axis + MathF.Cos(b) * r.deep, r.ahead), turn); w.Write(v.X); w.Write(v.Y); w.Write(v.Z); } }
        }
        w?.Dispose(); return 0;
    }

    /// <summary>How far each fish can be turned and tipped in the hands before a joint leaves its limits.</summary>
    public static int Turning()
    {
        var m = Load(); var a = new Arms(m); string Out(int s) { for (int i = 0; i < m.Turnings.Length; i++) { var t = m.Turnings[i]; float q = a.Both[s].Angles[i] + t.Rest; if (q < t.Least - 0.5f || q > t.Most + 0.5f) return $"{"LR"[s]} {t.Name} {q:0}"; } return null; }
        foreach (var (kind, kg) in Catches)
        {
            var f = Fish(kind, kg); var c = Arms.Lay(m, f); string say = $"{kind} {kg} ({f.Metres * 100:0} cm):"; foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { a.Anew(); int k = 0; string why = ""; float minds = 0; for (; k <= 75; k += 3) { var (at, ahead, back) = Shown(f.Metres, x * k, y * k); a.Carry(c, at, ahead, back); minds = MathF.Max(a.Both[0].Minds, c.Grips[1] == null ? 0 : a.Both[1].Minds); why = Out(0) ?? (c.Grips[1] == null ? null : Out(1)); if (why != null || minds > 25) break; } say += $"  {(x != 0 ? "turn" : "tip")} {(x + y) * k} ({why} {minds:0})"; }
            Console.WriteLine(say);
        }
        return 0;
    }

    public static int Oars()
    {
        var m = Load(); var a = new Arms(m); var all = new List<(float, string)>(); var strokes = Strokes().ToArray();
        foreach (float near in new[] { -20f, 0, 20, 40 }) foreach (float far in new[] { 30f, 45, 60 }) foreach (float ex in new[] { 0.45f, 0.8f, 1.2f }) foreach (float ey in new[] { -0.9f, -0.5f, -0.1f }) foreach (float side in new[] { 0f, 0.25f, -0.25f })
        {
            a.Anew(); float worst = 0, sum = 0; string w = ""; foreach (var (name, s, at, way) in strokes) { if (s == 0) continue; float t = Math.Clamp((at.Z - 0.23f) / 0.4f, 0, 1), q = (near + (far - near) * t) * MathF.PI / 180; a.Grasp(1, a.Oar(1, at, way, new Vector3(side * (1 - t), -MathF.Cos(q), MathF.Sin(q))), new Vector3(ex, ey, -0.35f)); float k = a.Both[1].Minds; sum += k; if (k > worst) { worst = k; w = $"{name} pro {a.Read(1, "pro"):0} flex {a.Read(1, "wflex"):0} dev {a.Read(1, "wdev"):0} elbow {a.Both[1].At[m.B("ulna")]:0.00}"; } }
            all.Add((worst + sum / 24, $"near {near} far {far} elbow {ex} {ey} side {side}: worst {worst:0.0} mean {sum / 24:0.0} {w}"));
        }
        foreach (var x in all.Where(x => !x.Item2.Contains(" -0.1 side")).OrderBy(x => x.Item1).Take(8)) Console.WriteLine(x.Item2); return 0;
    }

    /// <summary>The oars through a stroke, as the boat moves them, in the space of a rower who sits upright.</summary>
    public static IEnumerable<(string, int, Vector3, Vector3)> Strokes()
    {
        for (int k = 0; k < 24; k++)
        {
            float t = k / 24f, swing = MathF.Cos(t * 2 * MathF.PI) * Boat.Reach, dip = t < 0.5f ? MathF.Min(1, MathF.Sin(t * 2 * MathF.PI) * 3) : 0, lean = (5 - 20 * swing) * MathF.PI / 180; var eye = Boat.Seat + new Vector3(0, 0.80f * MathF.Cos(lean), 0.80f * MathF.Sin(lean) - 0.01f); var back = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -lean);
            for (int s = 0; s < 2; s++) { var (h, tip) = Boat.Oar(s, swing, dip); var way = Vector3.Normalize(tip - h); yield return ($"stroke {t * 100:0}%", s, Arms.Eyes + Vector3.Transform(h + way * 0.082f - eye, back), Vector3.Transform(way, back)); }
        }
    }

    public static int Look()
    {
        var m = Load(); var a = new Arms(m); string Say(int s) => $"pro {a.Read(s, "pro"),6:0} flex {a.Read(s, "wflex"),5:0} dev {a.Read(s, "wdev"),5:0} elbow {a.Read(s, "elbow"),5:0} elbow at {a.Both[s].At[m.B("ulna")] - Arms.Eyes:0.00} minds {a.Both[s].Minds:0.0} off {Vector3.Distance(a.Both[s].Shoulder, Arms.Home * new Vector3(s == 1 ? 1 : -1, 1, 1)) * 1000,4:0} mm";
        foreach (var (pitch, raised, back, low) in new[] { (0f, 0f, 0f, 40f), (0, 0, 0, 38), (25, 0, 0, 38), (-30, 0, 0, 38), (0, 0, -0.5f, 38), (0, 0, -0.2f, 38), (0, 0, -0.8f, 38), (0, 1, 0, 38), (0, 0.5f, 0, 38), (30, 1, 0, 38), (0, 0, 0.35f, 40), (0, 0, 0.7f, 40), (0, 0, 1, 40) })
        {
            var (at, turn) = Arms.RodAt(pitch, raised, MathF.Max(0, back), MathF.Max(0, -back), low); a.Anew(); a.Rod(at, turn); Console.WriteLine($"pitch {pitch,4} raised {raised} back {back} | right {Say(1)}"); if (back > 0) { a.Draw(at, turn); Console.WriteLine($"        butt | left {Say(0)}"); }
            else for (int k = 0; k < 360; k += 60) { a.Wind(Arms.KnobAt(at, turn, k), turn); Console.WriteLine($"        knob {k,3} | left {Say(0)}"); }
        }
        a.Anew(); foreach (var (name, s, at, way) in Strokes()) { a.Grasp(s, a.Oar(s, at, way), s == 1 ? Arms.RightRows : Arms.LeftRows); if (s == 1) Console.WriteLine($"{name} at {at:0.00} right {Say(1)}"); }
        return 0;
    }
}
