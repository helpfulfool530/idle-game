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
        string Best(string what, (float pitch, float raised, float back, float length)[] poses, IEnumerable<(string, Action)> ways)
        {
            var all = new List<(float, string)>();
            foreach (var (name, put) in ways)
            {
                put(); Arms.Home = new Vector3(0.198f, shoulder, 0.016f); float r = 0, l = 0, slide = 0, right = 0; string say = "";
                foreach (var p in poses)
                {
                    var (at, turn) = Arms.RodAt(p.pitch, p.raised, p.back, 0, p.length); a.Anew(); a.Rod(at, turn); r = MathF.Max(r, a.Both[1].Minds); right = MathF.Max(right, Vector3.Distance(a.Both[1].Shoulder, Arms.Home)); say += $"  {a.Read(1, "pro"):0}/{a.Read(1, "wflex"):0}/{a.Read(1, "wdev"):0}/{a.Read(1, "elbow"):0}";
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
            Console.WriteLine($"-- end {end} most {most}\n" + Best("back", new[] { (0f, 0f, 1f, 3f), (20, 0, 1, 4), (0, 0, 0.35f, 3), (0, 0, 0.65f, 2.1f) }, Backs()));
        }
        return 0;
    }

    /// <summary>A fish of one kind and weight, as the game shows it.</summary>
    public static Arms.Body Fish(string kind, float kg) => new Arms.Body(Species.Find(kind).Length(kg) / 100, MathF.Sqrt(Species.Plump(kg)), Drawn(kind));
    public static readonly (string, float)[] Catches = { ("shiner", 0.02f), ("shiner", 0.05f), ("bluegill", 0.12f), ("bluegill", 0.25f), ("perch", 0.2f), ("bullhead", 0.4f), ("crappie", 0.5f), ("rainbow", 0.5f), ("rainbow", 1.2f), ("bass", 2.2f), ("pikeminnow", 3), ("carp", 4), ("carp", 9) };
    public static int Fishes(string dump)
    {
        var m = Load(); var a = new Arms(m); BinaryWriter w = dump == null ? null : new BinaryWriter(File.Create(dump)); w?.Write(Catches.Length);
        foreach (var (kind, kg) in Catches)
        {
            var f = Fish(kind, kg); var t = System.Diagnostics.Stopwatch.StartNew(); var c = Arms.Lay(m, f); double ms = t.Elapsed.TotalMilliseconds; var (at, ahead, back) = Arms.Shown(f.Metres); a.Anew(); a.Carry(c, at, ahead, back); Console.WriteLine($"{kind} {kg} kg, {f.Metres * 100:0} cm: {ms:0} ms");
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

    /// <summary>Tries places of the hand for a rod that is held low (0) or raised (1), over all lengths and ways to look.</summary>
    public static int Where(float raised)
    {
        var m = Load(); var a = new Arms(m); var all = new List<(float, string)>(); bool high = raised > 0; Arms.Low = new Vector3(0.21f, -0.31f, 0.54f);
        foreach (var elbow in new[] { new Vector3(0.45f, -0.9f, -0.35f), new Vector3(0.7f, -0.7f, -0.35f), new Vector3(0.9f, -0.45f, -0.35f) }) foreach (float x in new[] { .20f, .25f }) foreach (float y in high ? new[] { -.20f, -.24f, -.28f } : new[] { -.25f, -.28f, -.31f }) foreach (float z in high ? new[] { .46f, .54f } : new[] { .52f, .56f }) foreach (float cant in high ? new[] { Arms.Cant } : new[] { 12f, 25 })
        {
            if (high) Arms.High = new Vector3(x, y, z); else Arms.Low = new Vector3(x, y, z); Arms.Cant = cant; Arms.RightElbow = elbow; float right = 0, left = 0, dev = 0, flex = 0; string worst = "", wl = "";
            foreach (float pitch in new[] { -75f, -30, 0, 35, 75 }) foreach (float length in new[] { 2.1f, 4.2f })
            {
                var (at, turn) = Arms.RodAt(pitch, raised, 0, 0, length, -22); a.Anew(); a.Rod(at, turn); if (a.Both[1].Minds > right) { right = a.Both[1].Minds; worst = $"{pitch} {length}"; } dev = MathF.Min(dev, a.Read(1, "wdev")); flex = MathF.Min(flex, a.Read(1, "wflex")); if (right > 9) break;
                if (pitch != -30 && pitch != 75) for (int k = 0; k < 360; k += 90) { a.Wind(Arms.KnobAt(at, turn, k), turn); if (a.Both[0].Minds > left) { left = a.Both[0].Minds; wl = $"{pitch} {length} knob {k}"; } }
            }
            all.Add((right + left, $"{x:0.00} {y:0.00} {z:0.00} cant {cant} elbow {elbow.X}: right {right:0.0} ({worst}; dev {dev:0} flex {flex:0}) left {left:0.0} ({wl})"));
        }
        foreach (float y in all.Select(q => float.Parse(q.Item2.Split(' ')[1])).Distinct()) Console.WriteLine(string.Join("\n", all.Where(q => q.Item2.Split(' ')[1] == $"{y:0.00}").OrderBy(q => q.Item1).Take(5).Select(q => $"{q.Item1:0.0} {q.Item2}"))); return 0;
    }

    /// <summary>Hand places that bring the reel nearer to the middle of the picture, with what the wrists think of them. In percent from the left and from the top, looking level through the game's lens.</summary>
    public static int Middle(float x, float raised)
    {
        var a = new Arms(Load()); var all = new List<(float, string)>();
        foreach (var elbow in new[] { new Vector3(0.9f, -0.45f, -0.35f), new Vector3(1f, -0.2f, -0.2f), new Vector3(1f, 0.1f, -0.1f) }) foreach (float y in new[] { -.12f, -.16f, -.20f, -.24f }) foreach (float z in raised > 0 ? new[] { .44f, .50f, .56f, .62f } : new[] { .56f, .60f, .64f, .68f }) foreach (float cant in new[] { 25f, 40, 55 })
        {
            if (raised > 0) Arms.High = new Vector3(x, y, z); else Arms.Low = new Vector3(x, y, z); Arms.Cant = Arms.CantHigh = cant; Arms.RightElbow = elbow; float right = 0, left = 0; string worst = "";
            foreach (float pitch in new[] { 0f, 35, -30, 75, -75 }) foreach (float length in new[] { 4.2f, 2.1f })
            {
                if (right > 12) break; var (at, turn) = Arms.RodAt(pitch, raised, 0, 0, length, -22); a.Anew(); a.Rod(at, turn); if (a.Both[1].Minds > right) { right = a.Both[1].Minds; worst = $"{pitch} {length} dev {a.Read(1, "wdev"):0} flex {a.Read(1, "wflex"):0} pro {a.Read(1, "pro"):0}"; }
                if (pitch != -30 && pitch != 75) for (int k = 0; k < 360; k += 90) { a.Wind(Arms.KnobAt(at, turn, k), turn); left = MathF.Max(left, a.Both[0].Minds); }
            }
            { var (at, turn) = Arms.RodAt(0, raised, 0, 0, 3.9f, -22); string At(Vector3 v) { v -= Arms.Eyes; return $"{50 + 50 * v.X / v.Z / 0.5543f / 1.7778f:0}/{50 - 50 * v.Y / v.Z / 0.5543f:0}"; } all.Add((right + left, $"{x:0.00} {y:0.00} {z:0.00} cant {cant,2} elbow {elbow.X} | reel {At(at + Vector3.Transform(new Vector3(0, -0.085f, 0.04f), turn))} hand {At(at)} tip {At(at + Vector3.Transform(new Vector3(0, 0, 3.9f), turn))} | right {right:0.0} ({worst}) left {left:0.0}")); }
        }
        foreach (var g in all.GroupBy(q => q.Item2.Split(' ')[1])) Console.WriteLine(string.Join("\n", g.OrderBy(q => q.Item1).Take(2).Select(q => $"{q.Item1:0.0} {q.Item2}"))); return 0;
    }

    public static int Look()
    {
        var m = Load(); var a = new Arms(m); string Say(int s) => $"pro {a.Read(s, "pro"),6:0} flex {a.Read(s, "wflex"),5:0} dev {a.Read(s, "wdev"),5:0} elbow {a.Read(s, "elbow"),5:0} elbow at {a.Both[s].At[m.B("ulna")] - Arms.Eyes:0.00} minds {a.Both[s].Minds:0.0} off {Vector3.Distance(a.Both[s].Shoulder, Arms.Home * new Vector3(s == 1 ? 1 : -1, 1, 1)) * 1000,4:0} mm";
        foreach (var (pitch, raised, back, length) in new[] { (0f, 0f, 0f, 2.1f), (0, 0, 0, 3.96f), (25, 0, 0, 2.1f), (45, 0, 0, 3.96f), (70, 0, 0, 2.1f), (-30, 0, 0, 2.1f), (-60, 0, 0, 2.1f), (0, 0, -0.5f, 3), (0, 0, -0.2f, 3), (0, 0, -0.8f, 3), (0, 1, 0, 2.1f), (0, 1, 0, 3.96f), (0, 0.5f, 0, 3), (30, 1, 0, 3), (-40, 1, 0, 3), (0, 0, 0.35f, 3), (0, 0, 0.7f, 3), (0, 0, 1, 3) })
        {
            var (at, turn) = Arms.RodAt(pitch, raised, MathF.Max(0, back), MathF.Max(0, -back), length); a.Anew(); a.Rod(at, turn); Console.WriteLine($"pitch {pitch,4} raised {raised} back {back} | right {Say(1)}"); if (back > 0) { a.Draw(at, turn); Console.WriteLine($"        butt | left {Say(0)}"); }
            else for (int k = 0; k < 360; k += 60) { a.Wind(Arms.KnobAt(at, turn, k), turn); Console.WriteLine($"        knob {k,3} | left {Say(0)}"); }
        }
        a.Anew(); foreach (var (name, s, at, way) in Strokes()) { a.Grasp(s, a.Oar(s, at, way), s == 1 ? Arms.RightRows : Arms.LeftRows); if (s == 1) Console.WriteLine($"{name} at {at:0.00} right {Say(1)}"); }
        return 0;
    }
}
