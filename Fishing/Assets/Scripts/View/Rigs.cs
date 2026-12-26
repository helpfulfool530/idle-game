using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>The small things at the end of the line for spinning and bottom fishing, and the rest that a bottom rod stands on. A lure points along z, with its eye at the origin.</summary>
    public static class Rigs
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material Metal(Color c, float rough = 0.22f) { var m = Art.Plain(c, rough); m.SetFloat("_Metal", 0.85f); return m; }
        static readonly Color steel = new Color(0.42f, 0.42f, 0.45f), silver = new Color(0.66f, 0.67f, 0.69f), brass = new Color(0.72f, 0.54f, 0.25f);

        /// <summary>A body as from a lathe, along z, from the front to the back. Its outline goes smoothly through knots of a place on z and a half width there; where it turns back, it is hollow.</summary>
        static Shape Turned(int sides, float around, float along, params float[] knots)
        {
            var s = new Shape(); int n = knots.Length / 2; Vector2 K(int i) => new Vector2(knots[i * 2], knots[i * 2 + 1]); float Gap(int i) => Mathf.Max(1e-5f, Vector2.Distance(K(i), K(i + 1)));
            Vector2 Way(int i) { int lo = Mathf.Max(0, i - 1), hi = Mathf.Min(n - 1, i + 1); float far = 0; for (int k = lo; k < hi; k++) far += Gap(k); return (K(hi) - K(lo)) / far; }
            var line = new List<Vector2>(); for (int i = 0; i < n - 1; i++) for (int j = 0; j < 6; j++) { float q = j / 6f, q2 = q * q, q3 = q2 * q, gap = Gap(i); line.Add((2 * q3 - 3 * q2 + 1) * K(i) + (q3 - 2 * q2 + q) * gap * Way(i) + (3 * q2 - 2 * q3) * K(i + 1) + (q3 - q2) * gap * Way(i + 1)); } line.Add(K(n - 1)); float gone = 0;
            for (int i = 0; i < line.Count; i++)
            {
                if (i > 0) gone += Vector2.Distance(line[i], line[i - 1]); var d = line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]; float r = Mathf.Max(0.0001f, line[i].y);
                for (int k = 0; k <= sides; k++) { float a = k * Mathf.PI * 2 / sides, x = Mathf.Cos(a), y = Mathf.Sin(a); s.Point(V(x * r, y * r, line[i].x), V(-d.x * x, -d.x * y, d.y).normalized, new Vector2(k * around / sides, gone * along)); if (i > 0 && k < sides) { int at = s.P.Count - 1, was = at - sides - 1; s.Tri(was, at, was + 1); s.Tri(was + 1, at, at + 1); } }
            }
            return s;
        }

        /// <summary>Pressed flat, and bent along its length: spoons and blades.</summary>
        static Shape Flat(Shape s, float thick, System.Func<float, float> bend) { for (int i = 0; i < s.P.Count; i++) { var p = s.P[i]; var n = s.N[i]; float slope = (bend(p.z + 0.0005f) - bend(p.z - 0.0005f)) / 0.001f; n = V(n.x, n.y / thick, n.z); n.z -= slope * n.y; s.P[i] = V(p.x, p.y * thick + bend(p.z), p.z); s.N[i] = n.normalized; } return s; }

        static Shape Upright(Shape s) { for (int i = 0; i < s.P.Count; i++) { var p = s.P[i]; var n = s.N[i]; s.P[i] = V(p.x, p.z, -p.y); s.N[i] = V(n.x, n.z, -n.y); } return s; }

        static GameObject Add(string name, Shape s, Material m, Transform to) => Landscape.Still(name, s.Make(name, true), m, to, false);

        static Material Skin(string kind, float rough, float metal, float bump) { var m = Art.Thing(Tiles(kind, false), Tiles(kind, true), rough); m.SetFloat("_Paint", 1); m.SetFloat("_Vary", 0); m.SetFloat("_Metal", metal); m.SetFloat("_Bump", bump); return m; }

        /// <summary>A small tile, as colour or as normals: scales of foil, hammer marks, or glitter in rubber.</summary>
        static Texture2D Tiles(string kind, bool slopes)
        {
            string name = kind + (slopes ? " slopes" : ""); if (tiles.TryGetValue(name, out var made) && made != null) return made; const int n = 128; var h = new float[n * n]; var shine = new float[n * n]; var r = new Core.Rand(7);
            if (kind == "scales") for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                // Rows of round scales, each lying over the next.
                float best = 0, light = 0; for (int row = -1; row <= 5; row++) for (int col = -1; col <= 4; col++) { float dx = x / 32f - col - (row & 1) * 0.5f, dy = y / 32f - row; float d = Mathf.Sqrt(dx * dx + dy * dy * 0.7f); if (d < 0.72f && dy > -0.35f) { float v = 1 + dy * 0.8f - 0.8f * d * d; if (v > best) { best = v; int id = (col & 3) * 7 + (row & 3) * 13; light = Mathf.Repeat(Mathf.Sin(id * 12.9f) * 437.5f, 1); } } }
                h[y * n + x] = best; shine[y * n + x] = 0.80f + 0.24f * light;
            }
            else
            {
                int spots = kind == "hammer" ? 46 : 420; for (int i = 0; i < shine.Length; i++) shine[i] = kind == "hammer" ? 0.95f : 0.80f;
                for (int k = 0; k < spots; k++) { float cx = r.Range(0, n), cy = r.Range(0, n), size = kind == "hammer" ? r.Range(9f, 15f) : r.Range(0.8f, 1.7f), light = r.Range(0.4f, 1.9f); for (int y = (int)(cy - size) - 1; y <= cy + size + 1; y++) for (int x = (int)(cx - size) - 1; x <= cx + size + 1; x++) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / size; if (d > 1) continue; int at = (y + n) % n * n + (x + n) % n; if (kind == "hammer") h[at] = Mathf.Min(h[at], d * d - 1); else shine[at] = light; } }
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, slopes) { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { if (slopes) { float k = kind == "hammer" ? 1.6f : kind == "scales" ? 2.2f : 0; var v = new Vector3((h[y * n + (x + n - 1) % n] - h[y * n + (x + 1) % n]) * k, (h[(y + n - 1) % n * n + x] - h[(y + 1) % n * n + x]) * k, 1).normalized; px[y * n + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1); } else { float v = shine[y * n + x]; px[y * n + x] = new Color(v, v, v, 1); } }
            t.SetPixels(px); t.Apply(true, true); return tiles[name] = t;
        }
        static readonly Dictionary<string, Texture2D> tiles = new Dictionary<string, Texture2D>();

        /// <summary>A small ring of wire around x, y or z.</summary>
        static void Ring(Shape s, Vector3 mid, Quaternion turn, float wide, float wire) { var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 14; i++) { float q = i * Mathf.PI / 7; a.Add(mid + turn * V(Mathf.Cos(q) * wide, Mathf.Sin(q) * wide, 0)); w.Add(wire); } s.Tube(a, w, 6); }

        /// <summary>Three hooks on one shaft, on a split ring.</summary>
        static void Treble(Transform to, Vector3 at, float size)
        {
            var s = new Shape(); Ring(s, at, Quaternion.Euler(0, 90, 0), 0.0021f, 0.0004f); at.z -= 0.0018f; s.Tube(new[] { at, at + V(0, -0.1f * size, -0.5f * size) }, new[] { 0.0007f, 0.0007f }, 7); var low = at + V(0, -0.1f * size, -0.5f * size);
            for (int k = 0; k < 3; k++) { var turn = Quaternion.Euler(0, 0, 120 * k + 30); var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 12; i++) { float q = Mathf.PI * 1.15f * i / 12; a.Add(low + turn * V(0, 0.22f * size * (1 - Mathf.Cos(q)), -0.24f * size * Mathf.Sin(q))); w.Add(i == 12 ? 0.0001f : i == 11 ? 0.0004f : 0.0005f); } s.Tube(a, w, 6); }
            Add("treble", s, Metal(steel, 0.3f), to);
        }

        static void Eyes(Transform to, float x, float y, float z, float r)
        {
            var white = new Shape(); var black = new Shape(); foreach (int q in new[] { -1, 1 }) { white.Tube(new[] { V(q * (x - 0.0010f), y, z), V(q * x, y, z), V(q * (x + 0.0003f), y, z) }, new[] { r, r * 0.96f, r * 0.75f }, 18, 1, 1, true); black.Tube(new[] { V(q * x, y, z), V(q * (x + 0.0005f), y, z) }, new[] { r * 0.55f, r * 0.50f }, 14, 1, 1, true); }
            Add("white", white, Metal(new Color(0.90f, 0.72f, 0.22f), 0.2f), to); Add("pupil", black, Art.Plain(new Color(0.01f, 0.01f, 0.01f), 0.1f), to);
        }

        static Color Mix(Color a, Color b, float q) => Color.Lerp(a, b, Mathf.Clamp01(q));

        /// <summary>A fly from the tying box behind a small clear bubble, which gives it the weight to be thrown. In truth the leader between them is as long as an arm.</summary>
        static Transform Fly(bool dry, Transform parent)
        {
            var g = new GameObject(dry ? "sedge" : "nymph").transform; g.SetParent(parent, false); const float back = 0.13f; var r = new Core.Rand(dry ? 11u : 12u);
            var bubble = Turned(28, 1, 1, 0.0010f, 0.0009f, -0.0015f, 0.0014f, -0.0030f, 0.0050f, -0.0080f, 0.0092f, -0.0150f, 0.0108f, -0.0220f, 0.0092f, -0.0270f, 0.0050f, -0.0285f, 0.0014f, -0.0310f, 0.0009f); Add("bubble", bubble, Art.Plain(new Color(0.50f, 0.58f, 0.60f), 0.05f), g);
            var gut = new Shape(); gut.Tube(new[] { V(0, 0, -0.031f), V(0, -0.0015f, -0.08f), V(0, 0, -back) }, new[] { 0.00016f, 0.00016f, 0.00016f }, 5); Add("leader", gut, Art.Plain(new Color(0.45f, 0.47f, 0.46f), 0.2f), g);
            var b = new GameObject("blade").transform; b.SetParent(g, false); b.localPosition = V(0, 0, -back); var hook = new Shape(); var a = new List<Vector3>(); var w = new List<float>(); a.Add(V(0, 0, 0)); w.Add(0.0004f); a.Add(V(0, 0, -0.011f)); w.Add(0.0004f); for (int i = 1; i <= 10; i++) { float q = Mathf.PI * i / 10; a.Add(V(0, -0.0032f * (1 - Mathf.Cos(q)), -0.011f - 0.0036f * Mathf.Sin(q))); w.Add(0.0004f); } a.Add(V(0, -0.0064f, -0.0085f)); w.Add(0.0001f); hook.Tube(a, w, 6); Ring(hook, V(0, 0, 0.0008f), Quaternion.Euler(0, 90, 0), 0.0009f, 0.0003f); Add("hook", hook, Metal(steel, 0.3f), b);
            void Hairs(string name, int many, Vector3 root, System.Func<int, Vector3> way, float thick, Color light, Color dark) { var s = new Shape(); for (int i = 0; i < many; i++) { var d = way(i); int first = s.P.Count; s.Tube(new[] { root, root + d * 0.55f + V(0, d.magnitude * 0.03f, 0), root + d }, new[] { thick, thick, 0.00005f }, 4); float tone = r.Next(); s.Paint(first, (p, n) => Mix(dark, light, tone)); } var m = Art.Plain(Color.white, 0.9f); m.SetFloat("_Paint", 1); Add(name, s, m, b); }
            var fur = dry ? Turned(16, 1, 1, -0.0012f, 0.0006f, -0.0025f, 0.0014f, -0.0070f, 0.0015f, -0.0110f, 0.0009f, -0.0118f, 0.0003f) : Turned(16, 1, 1, -0.0008f, 0.0006f, -0.0020f, 0.0020f, -0.0045f, 0.0025f, -0.0070f, 0.0015f, -0.0110f, 0.0009f, -0.0118f, 0.0003f); var tan = dry ? new Color(0.34f, 0.25f, 0.13f) : new Color(0.13f, 0.14f, 0.055f); fur.Paint(0, (p, n) => tan * (0.8f + 0.35f * Mathf.Repeat(p.z * 900, 1))); var wool = Art.Plain(Color.white, 0.95f); wool.SetFloat("_Paint", 1); Add("body", fur, wool, b);
            if (dry)
            {
                // Elk hair lies back over the body like a small roof, and a hackle carries the fly on the water.
                Hairs("wing", 60, V(0, 0.0012f, -0.0022f), i => V(r.Range(-0.0042f, 0.0042f), r.Range(0.0008f, 0.0052f), -r.Range(0.0125f, 0.0165f)), 0.00022f, new Color(0.74f, 0.62f, 0.42f), new Color(0.50f, 0.38f, 0.22f)); Hairs("hackle", 44, V(0, 0, -0.0045f), i => Quaternion.Euler(0, 0, i * 137.5f) * V(r.Range(0.0044f, 0.0056f), 0, r.Range(-0.0035f, 0.0025f)), 0.00012f, new Color(0.52f, 0.27f, 0.10f), new Color(0.30f, 0.14f, 0.05f)); Hairs("butts", 24, V(0, 0.0012f, -0.0022f), i => V(r.Range(-0.0014f, 0.0014f), r.Range(0.0006f, 0.0022f), r.Range(0.0016f, 0.0028f)), 0.00024f, new Color(0.66f, 0.54f, 0.36f), new Color(0.44f, 0.33f, 0.19f));
            }
            else
            {
                var bead = Turned(18, 1, 1, 0.0006f, 0.0004f, 0.0002f, 0.0013f, -0.0010f, 0.0018f, -0.0022f, 0.0013f, -0.0026f, 0.0006f); Add("bead", bead, Metal(new Color(0.72f, 0.38f, 0.22f), 0.2f), b); Hairs("legs", 36, V(0, 0, -0.0042f), i => Quaternion.Euler(0, 0, i * 137.5f) * V(r.Range(0.0024f, 0.0044f), 0, -r.Range(0.001f, 0.0048f)), 0.00012f, new Color(0.44f, 0.43f, 0.20f), new Color(0.13f, 0.14f, 0.06f)); Hairs("tail", 9, V(0, 0.0002f, -0.0112f), i => V(r.Range(-0.0016f, 0.0016f), r.Range(-0.0004f, 0.0012f), -r.Range(0.0050f, 0.0075f)), 0.00014f, new Color(0.36f, 0.26f, 0.15f), new Color(0.16f, 0.11f, 0.07f));
            }
            return g;
        }

        /// <summary>Builds a lure. The part named "blade" turns or flutters as it runs.</summary>
        public static Transform Lure(Lure one, Transform parent)
        {
            if (one.Tied != null) return Fly(one.Sink <= 0, parent); var kind = one.Kind; var g = new GameObject("lure " + kind).transform; g.SetParent(parent, false); var s = new Shape(); Transform b;
            switch (kind)
            {
                case Bait.Spinner:
                    s.Tube(new[] { V(0, 0, 0), V(0, 0, -0.036f) }, new[] { 0.0005f, 0.0005f }, 6); Ring(s, V(0, 0, 0), Quaternion.Euler(0, 90, 0), 0.0014f, 0.0004f); Add("wire", s, Metal(silver), g); Add("brass", Turned(20, 1, 1, -0.018f, 0.0010f, -0.0195f, 0.0021f, -0.023f, 0.0024f, -0.024f, 0.0019f, -0.025f, 0.0027f, -0.030f, 0.0030f, -0.034f, 0.0016f, -0.0345f, 0.0005f), Metal(brass), g); Add("bead", Turned(16, 1, 1, -0.0135f, 0.0003f, -0.0141f, 0.0014f, -0.0158f, 0.0023f, -0.0175f, 0.0014f, -0.018f, 0.0003f), Art.Plain(new Color(0.55f, 0.03f, 0.03f), 0.12f), g);
                    { b = new GameObject("blade").transform; b.SetParent(g, false); b.localPosition = V(0, 0, -0.008f); var leaf = Flat(Turned(26, 3, 90, 0, 0.0006f, -0.0015f, 0.0022f, -0.006f, 0.0044f, -0.013f, 0.0060f, -0.019f, 0.0044f, -0.0215f, 0.0010f), 0.10f, z => 0.0016f * Mathf.Sin(Mathf.PI * z / 0.0215f)); leaf.Paint(0, (p, n) => silver); var o = Add("leaf", leaf, Skin("hammer", 0.16f, 0.92f, 0.5f), b); o.transform.localPosition = V(0, 0.0012f, 0); o.transform.localRotation = Quaternion.Euler(28, 0, 0); }
                    Treble(g, V(0, 0, -0.036f), 0.020f); { var hair = new Shape(); var r = new Core.Rand(3); for (int i = 0; i < 26; i++) { float a = i * 0.7f, w = r.Range(0.0014f, 0.0046f), l = r.Range(0.054f, 0.064f); hair.Tube(new[] { V(0, 0, -0.0395f), V(Mathf.Cos(a) * w * 0.7f, Mathf.Sin(a) * w * 0.7f, -0.047f), V(Mathf.Cos(a) * w, Mathf.Sin(a) * w, -l) }, new[] { 0.0004f, 0.0004f, 0.0001f }, 4); } hair.Paint(0, (p, n) => Mix(new Color(0.10f, 0.05f, 0.02f), new Color(0.42f, 0.31f, 0.18f), (-p.z - 0.042f) / 0.018f)); var skin = Art.Plain(Color.white, 0.8f); skin.SetFloat("_Paint", 1); Add("hair", hair, skin, g); s = new Shape(); s.Tube(new[] { V(0, 0, -0.0385f), V(0, 0, -0.0415f) }, new[] { 0.0010f, 0.0010f }, 10, 1, 1, true); Add("thread", s, Art.Plain(new Color(0.45f, 0.03f, 0.03f), 0.4f), g); } break;
                case Bait.Spoon:
                    { b = new GameObject("blade").transform; b.SetParent(g, false); var leaf = Flat(Turned(34, 4, 70, -0.001f, 0.0010f, -0.003f, 0.0032f, -0.012f, 0.0062f, -0.028f, 0.0092f, -0.042f, 0.0104f, -0.052f, 0.0076f, -0.057f, 0.0030f, -0.058f, 0.0008f), 0.075f, z => 0.0019f * Mathf.Sin(2 * Mathf.PI * z / 0.058f)); leaf.Paint(0, (p, n) => Mix(new Color(0.82f, 0.34f, 0.14f), silver, n.y > 0 ? (0.24f - Mathf.Abs(p.x / 0.0104f + 0.35f * Mathf.Sin(-p.z * 90))) * 9 : 0)); Add("spoon", leaf, Skin("hammer", 0.16f, 0.92f, 0.35f), b); Ring(s, V(0, 0, 0.0004f), Quaternion.Euler(0, 90, 0), 0.0024f, 0.0005f); Add("ring", s, Metal(steel), b); } Treble(g, V(0, 0, -0.0595f), 0.024f); break;
                case Bait.Plug:
                    {
                        b = new GameObject("blade").transform; b.SetParent(g, false); var body = Turned(32, 5, 150, 0, 0.0005f, -0.0012f, 0.0026f, -0.006f, 0.0050f, -0.016f, 0.0071f, -0.030f, 0.0074f, -0.046f, 0.0055f, -0.058f, 0.0030f, -0.0645f, 0.0016f, -0.066f, 0.0003f);
                        for (int i = 0; i < body.P.Count; i++) { var p = body.P[i]; var n = body.N[i]; body.P[i] = V(p.x * 0.72f, p.y, p.z); body.N[i] = V(n.x / 0.72f, n.y, n.z).normalized; }
                        body.Paint(0, (p, n) =>
                        {
                            float up = p.y / 0.0074f, bar = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(-p.z * 1150), 3) * Mathf.Clamp01(1 - Mathf.Abs(up - 0.25f) * 1.8f); var c = Mix(new Color(0.93f, 0.92f, 0.86f), new Color(0.74f, 0.79f, 0.74f), (up + 0.62f) * 4); c = Mix(c, new Color(0.10f, 0.20f, 0.16f), (up - 0.30f) * 3.2f); c = Mix(c, new Color(0.12f, 0.20f, 0.15f), bar * 0.55f);
                            return Mix(c, new Color(0.60f, 0.07f, 0.05f), (0.0020f - Mathf.Abs(-p.z - 0.0132f - 0.0011f * up * up)) * 900 * Mathf.Clamp01(0.45f - up) * 1.4f);
                        });
                        Add("body", body, Skin("scales", 0.16f, 0.42f, 0.7f), b); Eyes(b, 0.0042f, 0.0014f, -0.0085f, 0.0022f);
                        var lip = new Shape(); lip.Tube(new[] { V(0, 0.0004f, 0), V(0, 0, 0), V(0, -0.0004f, 0) }, new[] { 0.0056f, 0.0062f, 0.0056f }, 22, 1, 1, true); var l = Add("lip", lip, Art.Plain(new Color(0.55f, 0.62f, 0.64f), 0.05f), b); l.transform.localRotation = Quaternion.Euler(38, 0, 0); l.transform.localPosition = V(0, -0.0042f, 0.0012f); l.transform.localScale = V(0.92f, 1, 1.15f);
                        Ring(s, V(0, 0.0002f, 0.0014f), Quaternion.Euler(0, 90, 0), 0.0017f, 0.0004f); Add("ring", s, Metal(steel), b); Treble(b, V(0, -0.0080f, -0.026f), 0.017f); Treble(b, V(0, 0, -0.0675f), 0.017f);
                    } break;
                case Bait.Jig: case Bait.Midge:
                    {
                        bool big = kind == Bait.Jig; float k = big ? 1 : 0.5f; var top = big ? new Color(0.20f, 0.25f, 0.07f) : new Color(0.62f, 0.10f, 0.20f); var under = big ? new Color(0.46f, 0.50f, 0.15f) : new Color(0.85f, 0.30f, 0.38f); Shape Head(params float[] at) { for (int i = 0; i < at.Length; i++) at[i] *= k; return Turned(26, 4, 160, at); }
                        var head = Head(0.0012f, 0.0006f, 0.0002f, 0.0026f, -0.0030f, 0.0054f, -0.0065f, 0.0060f, -0.0095f, 0.0050f, -0.0112f, 0.0036f, -0.0150f, 0.0030f, -0.0165f, 0.0020f); head.Paint(0, (p, n) => Mix(under, top, 0.5f + n.y * 1.3f)); Add("head", head, Skin("glitter", 0.16f, 0.10f, 0), g); Eyes(g, 0.0053f * k, 0.0010f * k, -0.0045f * k, 0.0018f * k); Ring(s, V(0, 0.0062f, -0.0038f) * k, Quaternion.Euler(0, 90, 0), 0.0013f, 0.0004f); var hook = s; s = new Shape(); var a = new List<Vector3>(); var w = new List<float>(); a.Add(V(0, 0, -0.008f * k)); w.Add(0.0006f); for (int i = 0; i <= 12; i++) { float q = Mathf.PI * i / 12; a.Add(V(0, 0.0055f * k * (1 - Mathf.Cos(q)), (-0.030f - 0.0065f * Mathf.Sin(q)) * k)); w.Add(0.0006f); } a.Add(V(0, 0.0115f * k, -0.023f * k)); w.Add(0.0001f); hook.Tube(a, w, 7); Add("hook", hook, Metal(steel, 0.3f), g);
                        var tail = new GameObject("blade").transform; tail.SetParent(g, false); tail.localPosition = V(0, 0, (big ? -0.0092f : -0.0125f) * k); var r = new Core.Rand(5);
                        if (big)
                        {
                            var body = Turned(24, 4, 160, 0, 0.0040f, -0.0008f, 0.0055f, -0.006f, 0.0060f, -0.014f, 0.0057f, -0.022f, 0.0048f, -0.031f, 0.0032f, -0.040f, 0.0018f, -0.046f, 0.0014f); for (int i = 0; i < body.P.Count; i++) { var p = body.P[i]; float ring = 1 + 0.05f * Mathf.Sin(p.z * 2600); body.P[i] = V(p.x * 0.82f * ring, p.y * ring - 0.030f * Mathf.Max(0, -p.z - 0.030f) * 2, p.z); }
                            int foot = body.P.Count; body.Tube(new[] { V(0, 0.0014f, -0.0452f), V(0, -0.0010f, -0.0462f), V(0, -0.0048f, -0.0490f), V(0, -0.0085f, -0.0515f), V(0, -0.0100f, -0.0520f) }, new[] { 0.0011f, 0.0022f, 0.0042f, 0.0036f, 0.0012f }, 16, 3, 160, true); for (int i = foot; i < body.P.Count; i++) { var p = body.P[i]; body.P[i] = V(p.x, p.y, -0.0485f + (p.z + 0.0485f) * 0.55f); }
                            body.Paint(0, (p, n) => Mix(new Color(0.48f, 0.46f, 0.26f), new Color(0.14f, 0.16f, 0.06f), 0.5f + p.y * 330)); Add("tail", body, Skin("glitter", 0.22f, 0.12f, 0), tail);
                        }
                        else { for (int i = 0; i < 34; i++) { float q = i * 2.4f, wide = r.Range(0.0008f, 0.0026f), l = r.Range(0.018f, 0.027f); s.Tube(new[] { V(0, 0, 0.0005f), V(Mathf.Cos(q) * wide, Mathf.Sin(q) * wide, -l * 0.45f), V(Mathf.Cos(q) * wide * 0.6f, Mathf.Sin(q) * wide * 0.6f, -l) }, new[] { 0.0004f, 0.0005f, 0.0001f }, 4); } s.Paint(0, (p, n) => Mix(new Color(0.88f, 0.86f, 0.80f), new Color(0.70f, 0.62f, 0.52f), 0.5f + p.y * 200)); var skin = Art.Plain(Color.white, 0.85f); skin.SetFloat("_Paint", 1); Add("tail", s, skin, tail); }
                    } break;
                default:
                    {
                        b = new GameObject("blade").transform; b.SetParent(g, false); var body = Turned(32, 6, 150, 0, 0.0086f, -0.0006f, 0.0092f, -0.006f, 0.0091f, -0.016f, 0.0088f, -0.028f, 0.0082f, -0.040f, 0.0066f, -0.052f, 0.0040f, -0.059f, 0.0020f, -0.0605f, 0.0004f);
                        body.Paint(0, (p, n) => { var c = Mix(new Color(0.93f, 0.90f, 0.82f), new Color(0.45f, 0.42f, 0.36f), (p.y / 0.009f - 0.35f) * 2); for (int i = 0; i < 4; i++) c = Mix(c, new Color(0.05f, 0.05f, 0.05f), (0.0016f - new Vector2(-p.z - 0.027f - 0.007f * i, p.y - 0.0012f).magnitude) * 1400); return Mix(new Color(0.62f, 0.05f, 0.04f), c, (-p.z - 0.0175f) * 320); }); Add("body", body, Skin("scales", 0.14f, 0.18f, 0.5f), b);
                        // The hollow face that spits water.
                        var cup = Turned(32, 1, 1, -0.0042f, 0.0002f, -0.0040f, 0.0030f, -0.0030f, 0.0060f, -0.0004f, 0.0084f, 0, 0.0086f); Add("cup", cup, Art.Plain(new Color(0.40f, 0.03f, 0.03f), 0.25f), b);
                        s.Tube(new[] { V(0, 0, -0.004f), V(0, 0, 0.0012f) }, new[] { 0.0005f, 0.0005f }, 6); Ring(s, V(0, 0, 0.0022f), Quaternion.Euler(0, 90, 0), 0.0014f, 0.0004f); Add("ring", s, Metal(steel), b); Eyes(b, 0.0087f, 0.0024f, -0.0105f, 0.0024f); Treble(b, V(0, -0.0098f, -0.022f), 0.019f); Treble(b, V(0, 0, -0.0620f), 0.019f);
                        var plume = new Shape(); var r = new Core.Rand(9); for (int i = 0; i < 22; i++) { float q = i * 2.4f, wide = r.Range(0.001f, 0.0042f), l = r.Range(0.016f, 0.026f); plume.Tube(new[] { V(0, 0, -0.064f), V(Mathf.Cos(q) * wide, Mathf.Sin(q) * wide, -0.064f - l * 0.5f), V(Mathf.Cos(q) * wide * 0.8f, Mathf.Sin(q) * wide * 0.8f, -0.064f - l) }, new[] { 0.0004f, 0.0006f, 0.0001f }, 4); } plume.Paint(0, (p, n) => Mix(new Color(0.88f, 0.86f, 0.80f), new Color(0.60f, 0.08f, 0.06f), r.Range(-0.6f, 0.9f))); var skin = Art.Plain(Color.white, 0.85f); skin.SetFloat("_Paint", 1); Add("plume", plume, skin, b);
                    } break;
            }
            return g;
        }

        /// <summary>A feeder cage or a lead, hanging down from the origin.</summary>
        public static void Sinker(Sinker k, Transform to)
        {
            float big = Mathf.Pow(k.Grams / 30, 0.33f); var lead = Art.Plain(new Color(0.17f, 0.18f, 0.19f), 0.5f); lead.SetFloat("_Metal", 0.18f); var s = new Shape(); s.Tube(new[] { V(0, 0, 0), V(0, -0.014f, 0) }, new[] { 0.0007f, 0.0007f }, 6); Ring(s, V(0, 0.002f, 0), Quaternion.identity, 0.0022f, 0.0006f); Add("wire", s, Metal(silver), to); s = new Shape();
            if (!k.Feeds) { Add("lead", Upright(Turned(26, 1, 1, -0.010f, 0.0014f, -0.012f, 0.0030f, -0.022f * big, 0.0058f * big, -0.036f * big, 0.0102f * big, -0.046f * big, 0.0126f * big, -0.055f * big, 0.0112f * big, -0.061f * big, 0.0062f * big, -0.063f * big, 0.0006f)), lead, to); return; }
            float r = 0.0125f * big, top = -0.014f, low = top - 0.044f * big; var cage = new Shape(); for (int i = 0; i < 12; i++) { float a = i * 0.5236f; cage.Tube(new[] { V(Mathf.Cos(a) * r, top, Mathf.Sin(a) * r), V(Mathf.Cos(a) * r, low, Mathf.Sin(a) * r) }, new[] { 0.0008f, 0.0008f }, 5); } for (int k2 = 0; k2 < 7; k2++) { var ring = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 20; i++) { float a = i * 0.31416f; ring.Add(V(Mathf.Cos(a) * r, Mathf.Lerp(top, low, k2 / 6f), Mathf.Sin(a) * r)); w.Add(k2 % 6 == 0 ? 0.0013f : 0.0007f); } cage.Tube(ring, w, 6); } for (int i = 0; i < 4; i++) { float a = i * 1.5708f; cage.Tube(new[] { V(0, -0.013f, 0), V(Mathf.Cos(a) * r, top, Mathf.Sin(a) * r) }, new[] { 0.0008f, 0.0008f }, 5); } Add("cage", cage, Art.Plain(new Color(0.05f, 0.09f, 0.05f), 0.45f), to);
            // Crumbs are pressed in, and here and there they stick out between the wires.
            var crumb = Upright(Turned(22, 1, 1, top - 0.001f, r * 0.55f, top - 0.004f, r * 0.90f, (top + low) / 2, r * 0.95f, low + 0.003f, r * 0.90f, low, r * 0.5f)); var dice = new Core.Rand(4); for (int i = 0; i < crumb.P.Count; i++) { float q = dice.Range(0.86f, 1.05f); crumb.P[i] = V(crumb.P[i].x * q, crumb.P[i].y, crumb.P[i].z * q); } for (int i = 0; i < 90; i++) { float a = dice.Range(0, 6.283f), y = Mathf.Lerp(top - 0.003f, low + 0.002f, dice.Range(0f, 1f)), q = dice.Range(0.0006f, 0.0014f), at = r * dice.Range(0.90f, 1.02f); crumb.Tube(new[] { V(Mathf.Cos(a) * at, y - q, Mathf.Sin(a) * at), V(Mathf.Cos(a) * at, y, Mathf.Sin(a) * at), V(Mathf.Cos(a) * at, y + q, Mathf.Sin(a) * at) }, new[] { q * 0.5f, q, q * 0.4f }, 5, 1, 1, true); }
            crumb.Paint(0, (p, n) => Mix(new Color(0.025f, 0.012f, 0.005f), new Color(0.15f, 0.085f, 0.035f), dice.Range(0f, 1f))); var bread = Art.Plain(Color.white, 0.95f); bread.SetFloat("_Paint", 1); Add("crumb", crumb, bread, to); s.Box(V(r + 0.0015f, (top + low) / 2, 0), V(0.0035f * big, 0.040f * big, 0.011f * big), Quaternion.identity); Add("lead", s, lead, to);
        }

        /// <summary>A rod rest of two sticks with forks, and the way to stand it under a rod.</summary>
        public static Transform Rest(Transform parent) { var g = new GameObject("rest").transform; g.SetParent(parent, false); for (int i = 0; i < 2; i++) { Stick(g); Fork(g); } return g; }
        public static void Stand(Transform rest, Vector3 grip, Quaternion turn)
        {
            for (int i = 0; i < 2; i++) { var at = grip + turn * new Vector3(0, -0.012f, i == 0 ? -0.30f : 0.95f); float tall = at.y - Mathf.Min(at.y - 0.1f, Landscape.Floor(at.x, at.z)); var stick = rest.GetChild(i * 2); stick.SetPositionAndRotation(at - Vector3.up * 0.022f, Quaternion.identity); stick.localScale = new Vector3(1, tall, 1); rest.GetChild(i * 2 + 1).SetPositionAndRotation(at, Quaternion.Euler(0, turn.eulerAngles.y, 0)); }
        }
        static Transform Stick(Transform parent) { var g = new GameObject("stick").transform; g.SetParent(parent, false); var s = new Shape(); s.Tube(new[] { V(0, -1, 0), V(0, 0, 0) }, new[] { 0.0055f, 0.0055f }, 8, 1, 1, true); Add("pole", s, Art.Plain(new Color(0.16f, 0.17f, 0.17f), 0.45f), g); return g; }
        static Transform Fork(Transform parent) { var g = new GameObject("fork").transform; g.SetParent(parent, false); var s = new Shape(); s.Tube(new[] { V(-0.034f, 0.026f, 0), V(-0.026f, -0.006f, 0), V(0, -0.024f, 0), V(0.026f, -0.006f, 0), V(0.034f, 0.026f, 0) }, new[] { 0.0050f, 0.0056f, 0.0066f, 0.0056f, 0.0050f }, 8, 1, 1, true); Add("fork", s, Art.Plain(new Color(0.03f, 0.03f, 0.03f), 0.6f), g); return g; }
        /// <summary>The head of a bite alarm, which takes the place of a fork: a small dark box with two ears, and a lamp in its face towards the angler.</summary>
        public static (Transform, Material) Alarm(Transform parent)
        {
            var g = new GameObject("alarm").transform; g.SetParent(parent, false); var s = new Shape(); s.Box(V(0, -0.043f, 0), V(0.050f, 0.046f, 0.026f), Quaternion.identity); s.Box(V(-0.030f, -0.006f, 0), V(0.010f, 0.052f, 0.018f), Quaternion.Euler(0, 0, 14)); s.Box(V(0.030f, -0.006f, 0), V(0.010f, 0.052f, 0.018f), Quaternion.Euler(0, 0, -14)); Add("box", s, Art.Plain(new Color(0.028f, 0.030f, 0.032f), 0.5f), g);
            var lamp = Art.Plain(new Color(0.30f, 0.03f, 0.02f), 0.3f); s = new Shape(); s.Box(V(0, -0.036f, -0.0135f), V(0.012f, 0.008f, 0.004f), Quaternion.identity); Add("lamp", s, lamp, g); return (g, lamp);
        }
        /// <summary>The light weight on the line that shows how it runs.</summary>
        public static Transform Bobbin(Transform parent) { var g = new GameObject("bobbin").transform; g.SetParent(parent, false); var s = new Shape(); s.Tube(new[] { V(0, 0, 0), V(0, -0.004f, 0), V(0, -0.026f, 0), V(0, -0.030f, 0) }, new[] { 0.003f, 0.010f, 0.010f, 0.004f }, 12, 1, 1, true); Add("bobbin", s, Art.Plain(new Color(1.5f, 0.42f, 0.05f), 0.5f), g); return g; }
        /// <summary>The small brass bell near the tip of a bottom rod.</summary>
        public static Transform Bell(Transform parent) { var g = new GameObject("bell").transform; g.SetParent(parent, false); Add("bell", Upright(Turned(26, 1, 1, 0.002f, 0.0006f, 0.001f, 0.0022f, -0.002f, 0.0046f, -0.008f, 0.0058f, -0.014f, 0.0068f, -0.018f, 0.0088f, -0.0195f, 0.0094f, -0.0202f, 0.0088f, -0.0190f, 0.0070f, -0.010f, 0.0050f)), Metal(brass, 0.2f), g); var s = new Shape(); s.Tube(new[] { V(0, -0.016f, 0), V(0, -0.019f, 0), V(0, -0.022f, 0), V(0, -0.0245f, 0) }, new[] { 0.0008f, 0.0022f, 0.0024f, 0.0006f }, 10, 1, 1, true); s.Box(V(0, 0.006f, 0), V(0.006f, 0.010f, 0.009f), Quaternion.identity); Add("clapper", s, Metal(steel, 0.35f), g); return g; }
    }
}
