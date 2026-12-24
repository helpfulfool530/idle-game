using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.Rendering;
using V2 = System.Numerics.Vector2;

namespace Fishing.View
{
    /// <summary>The land, the lake bed, the forest, the dock and the hut.</summary>
    public sealed class Landscape
    {
        readonly Transform root = new GameObject("Landscape").transform;
        readonly List<Crowd> crowds = new List<Crowd>();
        readonly Dictionary<Vector2Int, List<Vector3>> trunks = new Dictionary<Vector2Int, List<Vector3>>();
        readonly Dictionary<string, List<Prop>> kit = new Dictionary<string, List<Prop>>();

        public Vector3 Door, Hut; public Quaternion HutTurn;
        static readonly Vector3 dock = new Vector3(Lake.DockStart.X, 0, Lake.DockStart.Y), dockDir = new Vector3(Lake.DockDir.X, 0, Lake.DockDir.Y), dockSide = new Vector3(Lake.DockDir.Y, 0, -Lake.DockDir.X);

        public Landscape()
        {
            foreach (var p in Art.Kit.Props) { if (!kit.TryGetValue(p.Use, out var l)) kit[p.Use] = l = new List<Prop>(); l.Add(p); }
            Hut = dock - dockDir * 13 + dockSide * 8; Hut.y = Lake.Ground(Hut.x, Hut.z) + 0.25f; HutTurn = Quaternion.LookRotation(dock - dockDir * 4 - new Vector3(Hut.x, 0, Hut.z));
            Door = Hut + HutTurn * new Vector3(0, 0, 2.6f);
            Land(); Mountains(); Forest(); Undergrowth(); InTheWater(); Dock(); House();
        }

        static float Clearing(float x, float z) => Mathf.Clamp01(1.25f - Vector2.Distance(new Vector2(x, z), new Vector2(dock.x - dockDir.x * 7 + dockSide.x * 4, dock.z - dockDir.z * 7 + dockSide.z * 4)) / 17);

        public static GameObject Still(string name, Mesh mesh, Material m, Transform parent, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return g;
        }

        // ---- ground ----

        void Land()
        {
            var m = Art.Ground();
            if (Art.Kit.GroundColour != null) { m.SetTexture("_Albedo", Art.Kit.GroundColour); m.SetTexture("_Normals", Art.Kit.GroundNormal); }
            else { m.SetTexture("_Albedo", Flat(false)); m.SetTexture("_Normals", Flat(true)); }
            for (int x = -3; x < 3; x++) for (int z = -2; z < 2; z++) Tile(m, x * 50, z * 55, 50, 55, 0.5f, 0);
            // Wider squares behind, tucked a little under the fine ones.
            for (int x = -4; x < 4; x++) for (int z = -4; z < 4; z++) Tile(m, x * 200, z * 200, 200, 200, 4, 0.5f);
        }

        void Tile(Material m, float x0, float z0, float w, float d, float step, float under)
        {
            int nx = Mathf.RoundToInt(w / step), nz = Mathf.RoundToInt(d / step), row = nx + 3;
            var h = new float[row * (nz + 3)];
            for (int j = 0; j < nz + 3; j++) for (int i = 0; i < row; i++) h[j * row + i] = Lake.Ground(x0 + (i - 1) * step, z0 + (j - 1) * step);
            var p = new Vector3[(nx + 1) * (nz + 1)]; var n = new Vector3[p.Length]; var c = new Color[p.Length]; var u = new Vector2[p.Length]; var t = new List<int>(nx * nz * 6);
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                int k = (j + 1) * row + i + 1, v = j * (nx + 1) + i; float x = x0 + i * step, z = z0 + j * step, y = h[k];
                bool inside = under > 0 && x > -148 && x < 148 && z > -108 && z < 108;
                n[v] = new Vector3(h[k - 1] - h[k + 1], 2 * step, h[k - row] - h[k + row]).normalized; p[v] = new Vector3(x, y - (inside ? 6 : 0), z); Weights(x, z, y, n[v].y, out c[v], out u[v]);
                if (i < nx && j < nz && !(inside && x + step < 148 && z + step < 108)) { t.Add(v); t.Add(v + nx + 1); t.Add(v + 1); t.Add(v + 1); t.Add(v + nx + 1); t.Add(v + nx + 2); }
            }
            if (t.Count == 0) return;
            var mesh = new Mesh { name = "land", indexFormat = p.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = p; mesh.normals = n; mesh.colors = c; mesh.uv = u; mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            Still("land", mesh, m, root, under == 0);
        }

        /// <summary>Two ridges far behind the forest, and one snowy peak. They stand closer than they would, and the haze makes up for it.</summary>
        void Mountains()
        {
            const int w = 1024, h = 128, around = 720, up = 26; var px = new Color[w * h]; var forest = new Color(0.055f, 0.085f, 0.055f); var rock = new Color(0.20f, 0.19f, 0.18f); var snow = new Color(0.80f, 0.83f, 0.88f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float v = y / (float)h, a = M.Fractal(x * 0.05f + 9, y * 0.09f + 4, 4), b = M.Fractal(x * 0.075f + 70, y * 0.13f + 40, 4); var c = Color.Lerp(forest * (0.75f + 0.6f * b), rock * (0.6f + 0.8f * a), M.Smooth(0.50f, 0.62f, v + (a - 0.5f) * 0.5f)); c = Color.Lerp(c, snow, M.Smooth(0.60f, 0.70f, v + (b - 0.5f) * 0.9f)); c.a = 1; px[y * w + x] = c; }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "mountains", wrapMode = TextureWrapMode.Clamp, wrapModeU = TextureWrapMode.Repeat }; t.SetPixels(px); t.Apply(true, true); var m = Art.Thing(t, null, 1); m.SetFloat("_Vary", 0);
            foreach (var (far, tall, seed, deep) in new[] { (780f, 338f, 3, 200f), (1150f, 330f, 31, 330f) })
            {
                var s = new Shape(); float High(float a) { float x = Mathf.Cos(a) * 3.1f + seed, z = Mathf.Sin(a) * 3.1f + seed; float ridge = 0.45f + 0.55f * M.Fractal(x + 20, z + 20, 5) + 0.10f * (1 - Mathf.Abs(2 * M.Noise(x * 7 + 50, z * 7 + 50) - 1)); if (seed < 9) return tall * ridge; float off = Mathf.DeltaAngle(a * Mathf.Rad2Deg, 68), side = Mathf.Abs(off) / (off < 0 ? 15 : 19); return tall * (ridge + 1.45f * Mathf.Pow(Mathf.Max(0, 1 - side), 1.35f) + 0.16f * Mathf.Exp(-side * side * 6) * (M.Fractal(off * 0.9f + 80, 7, 3) - 0.5f)); }
                for (int i = 0; i <= around; i++) for (int j = 0; j <= up; j++)
                {
                    float a = i * Mathf.PI * 2 / around, v = j / (float)up, top = High(a), y = top * v, rough = M.Fractal(Mathf.Cos(a) * 22 + 40, Mathf.Sin(a) * 22 + 40 + v * 3, 4) - 0.5f, r = far + deep * v + rough * 190 * v * (1.2f - v); s.Point(new Vector3(Mathf.Cos(a) * r, y - 20, Mathf.Sin(a) * r), Vector3.up, new Vector2(i * 6f / around, Mathf.Clamp(y / (seed > 9 ? 680 : 1000), 0.01f, 0.98f)));
                }
                for (int i = 0; i < around; i++) for (int j = 0; j < up; j++) { int a = i * (up + 1) + j; s.Tri(a, a + 1, a + up + 1); s.Tri(a + 1, a + up + 2, a + up + 1); }
                var mesh = s.Make("ridge"); mesh.RecalculateNormals(); if (Vector3.Dot(mesh.normals[up / 2], new Vector3(-1, 0.3f, 0)) < 0) { var tri = mesh.triangles; for (int i = 0; i < tri.Length; i += 3) (tri[i], tri[i + 1]) = (tri[i + 1], tri[i]); mesh.triangles = tri; mesh.RecalculateNormals(); } Still("mountains", mesh, m, root, false);
            }
        }

        static void Weights(float x, float z, float y, float up, out Color c, out Vector2 more)
        {
            float needles = 0, moss = 0, gravel = 0, mud = 0, rock = 0, grass = 0, patch = M.Fractal(x * 0.11f + 60, z * 0.11f + 30, 3);
            if (y < 0.05f)
            {
                switch (Lake.BottomAt(x, z)) { case Bottom.Silt: mud = 1; break; case Bottom.Sand: mud = 0.55f; gravel = 0.45f; break; case Bottom.Gravel: gravel = 1; break; default: rock = 0.7f; gravel = 0.3f; break; }
                gravel += Mathf.Clamp01(1 + y / 0.7f) * (1 - Lake.Bay(x, z)) * 1.5f;
            }
            else
            {
                float shore = 1 - M.Smooth(0.15f, 0.55f + 0.4f * patch, y);
                gravel = shore * (1 - 0.8f * Lake.Bay(x, z)); mud = shore * Lake.Bay(x, z);
                float open = Mathf.Clamp01(Clearing(x, z) * 1.6f) + 0.35f * M.Smooth(9, 2, Lake.FromShore(x, z));
                grass = (1 - shore) * open; moss = (1 - shore) * (1 - Mathf.Min(1, open)) * M.Smooth(0.45f, 0.62f, patch); needles = (1 - shore) * (1 - Mathf.Min(1, open)) * (1 - 0.85f * M.Smooth(0.45f, 0.62f, patch));
            }
            float steep = M.Smooth(0.82f, 0.62f, up); rock += steep * 2; needles *= 1 - steep; moss *= 1 - 0.6f * steep; grass *= 1 - steep;
            float sum = needles + moss + gravel + mud + rock + grass + 1e-4f;
            c = new Color(needles / sum, moss / sum, gravel / sum, mud / sum); more = new Vector2(rock / sum, grass / sum);
        }

        /// <summary>Plain ground, for when nothing has been downloaded.</summary>
        static Texture2DArray Flat(bool normals)
        {
            var colours = new[] { new Color(0.24f, 0.18f, 0.12f), new Color(0.20f, 0.25f, 0.10f), new Color(0.40f, 0.37f, 0.33f), new Color(0.27f, 0.23f, 0.17f), new Color(0.36f, 0.35f, 0.33f), new Color(0.26f, 0.32f, 0.13f) };
            const int s = 128; var a = new Texture2DArray(s, s, 6, TextureFormat.RGBA32, true, normals) { wrapMode = TextureWrapMode.Repeat }; var px = new Color[s * s];
            for (int l = 0; l < 6; l++) { for (int i = 0; i < px.Length; i++) px[i] = normals ? new Color(0.5f, 0.5f, 1, 0.5f) : colours[l] * (0.8f + 0.4f * M.Noise(i % s * 0.4f, i / s * 0.4f + l * 60)); a.SetPixels(px, l); }
            a.Apply(true, true); return a;
        }

        // ---- plants ----

        List<Prop> Some(string use, System.Func<Prop[]> own) => kit.TryGetValue(use, out var l) && l.Count > 0 ? l : own().ToList();

        void Forest()
        {
            var pointed = new List<Prop> { Grow.Conifer("far fir a", 3, 24, "bough_fir", new Color(0.86f, 0.92f, 0.86f)), Grow.Conifer("far fir b", 8, 19, "bough_fir", new Color(0.78f, 0.88f, 0.80f)), Grow.Conifer("far hemlock", 5, 21, "bough_hemlock", new Color(0.88f, 0.92f, 0.86f)) }; var firs = Some("fir", () => new[] { Grow.Conifer("own fir a", 3, 24, "bough_fir", Color.white), Grow.Conifer("own fir b", 8, 19, "bough_fir", new Color(0.92f, 1, 0.92f)), Grow.Conifer("own hemlock", 5, 21, "bough_hemlock", Color.white) });
            var pines = Some("pine", () => new Prop[0]); var young = Some("youngfir", () => new[] { Grow.Conifer("own young fir", 12, 7, "bough_fir", new Color(1.05f, 1.1f, 1)) }); var broad = Some("broadleaf", () => new Prop[0]);
            var dynamic = new Dictionary<Prop, Crowd>(); var still = new Dictionary<Prop, List<Matrix4x4>>(); var r = new Rand(31);
            const float gap = 5.2f;
            for (float x = -430; x < 430; x += gap) for (float z = -430; z < 430; z += gap)
            {
                float px = x + r.Range(-0.45f, 0.45f) * gap, pz = z + r.Range(-0.45f, 0.45f) * gap, off = Lake.FromShore(px, pz), pick = r.Next(), size = r.Range(0.78f, 1.3f), turn = r.Range(0, 360), lot = r.Next();
                if (off < 2.2f || off > 300 || Clearing(px, pz) > 0.35f) continue;
                float thick = M.Fractal(px * 0.02f + 11, pz * 0.02f + 4, 3), y = Lake.Ground(px, pz);
                if (lot > (off < 9 ? 0.34f : 0.35f + 0.75f * thick) * (off > 130 ? 0.75f : 1)) continue;
                List<Prop> from = off < 8 && pick < 0.4f && broad.Count > 0 ? broad : pick < 0.2f ? young : pick < 0.42f && pines.Count > 0 ? pines : firs;
                if (from.Count == 0) from = firs; if (off > Lake.Walk + 12 && lot * 7 % 1 < 0.75f) from = pointed;
                var kind = from[r.Pick(from.Count)]; if (from == firs || from == pines || from == pointed) size *= 1.25f; if (from == broad) size *= 1.6f;
                var at = new Vector3(px, y - 0.12f, pz); var q = Quaternion.Euler(r.Range(-2, 2), turn, r.Range(-2, 2)); var scale = new Vector3(size, size * r.Range(0.92f, 1.12f), size);
                if (off > 120) { if (!still.TryGetValue(kind, out var l)) still[kind] = l = new List<Matrix4x4>(); l.Add(Matrix4x4.TRS(at, q, scale)); }
                else { if (!dynamic.TryGetValue(kind, out var c)) dynamic[kind] = c = new Crowd(kind, 22, 75, from == broad ? 22 : 26, 85, 900); c.Add(at, q, scale); if (off < Lake.Walk + 3) Block(at, 0.32f * size); }
            }
            crowds.AddRange(dynamic.Values); foreach (var s in still) Crowd.Bake(s.Key, s.Value, root);
        }

        void Block(Vector3 at, float radius)
        {
            var k = new Vector2Int(Mathf.FloorToInt(at.x / 4), Mathf.FloorToInt(at.z / 4));
            if (!trunks.TryGetValue(k, out var l)) trunks[k] = l = new List<Vector3>(); l.Add(new Vector3(at.x, radius, at.z));
        }

        void Undergrowth()
        {
            var r = new Rand(57);
            var ferns = Some("fern", () => new[] { Grow.Fern() }); var grass = Some("grass", () => new[] { Grow.Crossed("own grass", "grass", "grass", 0.75f, 0.5f, 3, 0.35f, 0.3f, 0.006f, 42) });
            var dry = Some("drygrass", () => new Prop[0]); var bushes = Some("bush", () => new Prop[0]); var shrubs = Some("shrub", () => new Prop[0]); var nettles = Some("nettle", () => new Prop[0]); var seedlings = Some("seedling", () => new Prop[0]);
            var rocks = Some("rock", () => new[] { Grow.Rock(1), Grow.Rock(2), Grow.Rock(3) }); var boulders = Some("boulder", () => new Prop[0]); var outcrops = Some("outcrop", () => new Prop[0]);
            var stumps = Some("stump", () => new Prop[0]); var logs = Some("log", () => new Prop[0]); var branches = Some("branch", () => new Prop[0]);
            var made = new Dictionary<Prop, Crowd>();
            void Put(List<Prop> of, float x, float z, float size, float side, float shadow, float sink, bool lean, params float[] until)
            {
                if (of.Count == 0) return; var p = of[r.Pick(of.Count)];
                if (!made.TryGetValue(p, out var c)) { made[p] = c = new Crowd(p, side, shadow, until); crowds.Add(c); }
                float y = Lake.Ground(x, z), e = 0.4f; var up = lean ? new Vector3(Lake.Ground(x - e, z) - Lake.Ground(x + e, z), 2 * e, Lake.Ground(x, z - e) - Lake.Ground(x, z + e)).normalized : Vector3.up;
                c.Add(new Vector3(x, y - sink, z), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, r.Range(0, 360), 0), Vector3.one * size);
            }
            // Small things stand thickly where one can walk.
            for (float x = -175; x < 175; x += 0.8f) for (float z = -160; z < 160; z += 0.8f)
            {
                float px = x + r.Range(-0.4f, 0.4f), pz = z + r.Range(-0.4f, 0.4f), a = r.Next(), b = r.Next(), off = Lake.FromShore(px, pz);
                if (off < 0.35f || off > Lake.Walk + 14 || Mathf.Abs(px - Hut.x) < 3.4f && Mathf.Abs(pz - Hut.z) < 3.4f || Lake.OnDock(px, pz, 0.3f)) continue;
                float damp = M.Fractal(px * 0.06f + 9, pz * 0.06f + 70, 3), open = Clearing(px, pz), cliff = Lake.Cliff(px, pz), edge = M.Smooth(6, 1, off);
                if (a < 0.06f + 0.55f * Mathf.Max(open * 1.2f, edge * 0.8f) * (1 - 0.8f * cliff)) Put(b < 0.72f || dry.Count == 0 ? grass : dry, px, pz, r.Range(1.0f, 1.9f), 8, 0, 0.02f, true, 9, 40);
                else if (a > 0.90f && damp > 0.5f && open < 0.2f) Put(ferns, px, pz, r.Range(1.0f, 1.9f), 10, 14, 0.03f, true, 16, 55);
                else if (a > 0.885f && a < 0.9f && open < 0.3f) Put(shrubs, px, pz, r.Range(2.2f, 4), 14, 14, 0.03f, true, 18, 60);
                else if (a > 0.88f && a < 0.885f) Put(seedlings, px, pz, r.Range(0.7f, 1.6f), 16, 16, 0.02f, false, 14, 70);
                else if (a > 0.874f && a < 0.88f && open < 0.5f) Put(branches, px, pz, r.Range(0.8f, 1.6f), 16, 10, 0.02f, true, 30, 50);
                else if (a > 0.86f && a < 0.874f && damp > 0.58f && Lake.Creek(px, pz) > 0.1f) Put(nettles, px, pz, r.Range(3, 5), 14, 0, 0.02f, false, 30);
            }
            for (int i = 0; i < 2600; i++)
            {
                float a = r.Range(0, 6.2832f), off = r.Range(-3.2f, 48), n = r.Next(); var q = Lake.ShorePoint(a); float f = 1 + off / q.Length(), px = q.X * f, pz = q.Y * f, cliff = Lake.Cliff(px, pz);
                if (Clearing(px, pz) > 0.3f || Lake.OnDock(px, pz, 2)) continue;
                if (n < 0.02f + 0.30f * cliff) { float s = r.Range(0.4f, 1.1f); Put(boulders.Count > 0 && r.Next() < 0.5f ? boulders : rocks, px, pz, s, 30, 60, 0.25f * s, true, 25, 60, 220); if (off > 0) Block(new Vector3(px, 0, pz), 0.6f * s); }
                else if (n < 0.10f + 0.3f * cliff && off < 2.5f) Put(rocks, px, pz, r.Range(0.12f, 0.4f), 24, 30, 0.04f, true, 12, 30, 90);
                else if (n > 0.96f && off > 5) { Put(stumps, px, pz, r.Range(0.8f, 1.3f), 30, 40, 0.08f, true, 20, 50, 120); Block(new Vector3(px, 0, pz), 0.5f); }
                else if (n > 0.93f && n < 0.96f && off > 3) Put(logs, px, pz, r.Range(1.0f, 2.2f), 30, 40, 0.05f, true, 20, 50, 140);
                else if (n > 0.86f && n < 0.93f && off > 0.8f && off < 8 && cliff < 0.4f) Put(bushes, px, pz, r.Range(0.9f, 1.6f), 24, 40, 0.05f, false, 18, 50, 160);
            }
            if (outcrops.Count > 0)
                for (int i = 0; i < 9; i++) { float a = 0.95f + i * 0.125f, s = r.Range(0.8f, 1.2f); var q = Lake.ShorePoint(a); q *= 1 + r.Range(4.5f, 8) * s / q.Length(); Put(outcrops, q.X, q.Y, s, 60, 120, 0.7f, false, 40, 120, 500); Block(new Vector3(q.X, 0, q.Y), 3.2f * s); }
        }

        void InTheWater()
        {
            var r = new Rand(91);
            // Two clumps of bulrush and two of cattail, each kind in stands of its own.
            var reeds = new[] { "reed1", "reed2", "reed3", "reed4" }.Select((p, i) => new Crowd(Grow.Crossed(p, "reed", p, 0.98f, i < 2 ? 2.0f : 1.85f, 3, 0.35f, 0.06f, 0.004f, 0), 14, 30, 160)).ToArray();
            var sedges = Some("sedge", () => new[] { Grow.Crossed("sedge", "reed", "sedge", 0.8f, 0.9f, 3, 0.35f, 0.18f, 0.005f, 0) }).Select(p => new Crowd(p, 14, 0, 10, 90)).ToArray();
            var weed = new Crowd(Grow.Crossed("weed", "weed", "weed", 0.55f, 1, 2, 0.35f, 0.12f, 0.01f, 30), 10, 0, 32); var lily = new Crowd(Grow.LilyPad(), 20, 0, 150);
            for (float x = -130; x < 130; x += 0.55f) for (float z = -95; z < 95; z += 0.55f)
            {
                float px = x + r.Range(-0.3f, 0.3f), pz = z + r.Range(-0.3f, 0.3f), off = Lake.FromShore(px, pz), a = r.Next(), turn = r.Range(0, 360); if (off > 1.4f || off < -60 || Lake.OnDock(px, pz, 1.2f)) continue;
                float y = Lake.Ground(px, pz), bay = Lake.Bay(px, pz); var q = Quaternion.Euler(0, turn, 0);
                float stand = M.Smooth(0.5f, 0.62f, M.Fractal(px * 0.07f + 15, pz * 0.07f + 25, 3) + 0.14f * bay) * (1 - Lake.Cliff(px, pz)) * (1 - Mathf.Clamp01(Clearing(px, pz) * 3));
                if (y > -0.7f && y < 0.12f && a < stand * 0.5f) reeds[(M.Noise(px * 0.09f + 5, pz * 0.09f + 55) + r.Range(-0.12f, 0.12f) > 0.5f ? 2 : 0) + (turn > 180 ? 1 : 0)].Add(new Vector3(px, y - 0.05f, pz), q, new Vector3(1, r.Range(0.8f, 1.25f), 1));
                else if (y > -0.03f && y < 0.35f && a < 0.12f + stand * 0.4f) sedges[(int)(turn * 7) % sedges.Length].Add(new Vector3(px, y - 0.03f, pz), q, Vector3.one * r.Range(0.7f, 1.2f));
                else if (y < -0.35f && a < Lake.Weed(px, pz) * 0.55f) weed.Add(new Vector3(px, y - 0.03f, pz), q, new Vector3(1, Mathf.Min(-y * 0.85f, r.Range(0.5f, 1.5f)), 1));
                else if (y < -0.3f && a > 0.62f && Lake.Lilies(px, pz) > 0.5f) lily.Add(new Vector3(px, 0.012f + 0.004f * a, pz), q, Vector3.one * r.Range(0.18f, 0.34f));
            }
            crowds.AddRange(reeds); crowds.AddRange(sedges); crowds.Add(weed); crowds.Add(lily);
            // Drowned trees reach from the bank side toward the open water.
            var bark = Art.Thing(Art.Kit.Bark, Art.Kit.BarkNormal, 0.9f); bark.SetColor("_Tint", Art.Kit.Bark != null ? new Color(0.62f, 0.58f, 0.52f) : new Color(0.2f, 0.16f, 0.12f));
            foreach (var s in Lake.Snags)
            {
                var o = new Vector3(-s.X, 0, -s.Z).normalized; var side = new Vector3(-o.z, 0, o.x); var foot = new Vector3(s.X, s.Y, s.Z) - o * 3; foot.y = Lake.Ground(foot.x, foot.z) + 0.1f;
                var tip = new Vector3(s.X, 0, s.Z) + o * 3.4f; tip.y = Lake.Ground(tip.x, tip.z) + r.Range(0.4f, 1.6f); var shape = new Shape(); Vector3 mid = (foot + tip) / 2 + side * r.Range(-0.4f, 0.4f);
                shape.Tube(new[] { foot, mid, tip }, new[] { 0.24f, 0.17f, 0.07f }, 9, 2, 0.8f, true);
                for (int i = 0; i < 7; i++) { float t = r.Range(0.25f, 0.95f); var p = Vector3.Lerp(foot, tip, t); var d = (side * r.Range(-1, 1) + Vector3.up * r.Range(0.1f, 1) + o * 0.5f).normalized; float l = r.Range(0.5f, 1.5f); shape.Tube(new[] { p, p + d * l * 0.6f, p + d * l + Vector3.up * 0.1f }, new[] { 0.05f, 0.03f, 0.008f }, 5, 1, 1); }
                Still("drowned tree", shape.Make("snag", true), bark, root);
            }
        }

        // ---- wood ----

        void Dock()
        {
            var wood = Art.Thing(Art.Kit.Planks, Art.Kit.PlanksNormal, 0.9f); if (Art.Kit.Planks == null) wood.SetColor("_Tint", new Color(0.42f, 0.38f, 0.33f)); wood.SetFloat("_Vary", 0);
            var post = Art.Thing(Art.Kit.Bark, Art.Kit.BarkNormal, 0.95f); if (Art.Kit.Bark == null) post.SetColor("_Tint", new Color(0.25f, 0.2f, 0.16f));
            var r = new Rand(4); var boards = new Shape(); var posts = new Shape(); var turn = Quaternion.LookRotation(dockDir); float step = 0.17f;
            for (float a = 0.1f; a < Lake.DockLength; a += step)
            {
                int first = boards.U.Count; boards.Box(dock + dockDir * a + dockSide * r.Range(-0.03f, 0.03f) + Vector3.up * (Lake.DockHeight - 0.02f + r.Range(-0.006f, 0.006f)), new Vector3(Lake.DockWidth, 0.04f, step - 0.012f), turn * Quaternion.Euler(0, r.Range(-0.8f, 0.8f), 0), 0.66f);
                var shift = new Vector2(r.Next(), Mathf.Floor(r.Next() * 8) / 8); for (int i = first; i < boards.U.Count; i++) boards.U[i] += shift;
            }
            foreach (int s in new[] { -1, 1 })
            {
                boards.Box(dock + dockDir * Lake.DockLength / 2 + dockSide * (s * (Lake.DockWidth / 2 - 0.12f)) + Vector3.up * (Lake.DockHeight - 0.13f), new Vector3(0.09f, 0.18f, Lake.DockLength), turn, 0.66f);
                for (float a = 0.6f; a < Lake.DockLength + 0.1f; a += 2.86f) { var p = dock + dockDir * a + dockSide * (s * (Lake.DockWidth / 2 + 0.05f)); float bed = Lake.Ground(p.x, p.z), top = Lake.DockHeight + r.Range(0.12f, 0.5f); posts.Tube(new[] { new Vector3(p.x, bed - 0.3f, p.z), new Vector3(p.x, top - 0.02f, p.z), new Vector3(p.x, top, p.z) }, new[] { 0.095f, 0.085f, 0.07f }, 9, 1, 1, true); }
            }
            Still("dock", boards.Make("dock", true), wood, root); Still("posts", posts.Make("posts", true), post, root);
            void Set(string use, float along, float across, float turnBy) { if (!kit.TryGetValue(use, out var l)) return; var p = l[0]; for (int i = 0; i < p.Meshes[0].subMeshCount && i < p.Materials.Length; i++) { var part = Still(use, One(p.Meshes[0], i), p.Materials[i], root); part.transform.SetPositionAndRotation(dock + dockDir * along + dockSide * across + Vector3.up * (Lake.DockHeight + 0.005f), turn * Quaternion.Euler(0, turnBy, 0)); } }
            Set("crate", 11.2f, 0.72f, 84); Set("bucket", 12.4f, -0.78f, 20); Set("stool", 12.6f, 0.55f, 200); Set("lantern", 14.4f, -0.86f, 0);
        }

        static Mesh One(Mesh m, int part)
        {
            if (m.subMeshCount == 1) return m;
            var c = new Mesh { name = m.name + part }; c.CombineMeshes(new[] { new CombineInstance { mesh = m, subMeshIndex = part } }, true, false); return c;
        }

        void House()
        {
            var wall = Art.Thing(Art.Kit.Planks, Art.Kit.PlanksNormal, 0.9f); wall.SetColor("_Tint", Art.Kit.Planks != null ? new Color(0.62f, 0.5f, 0.4f) : new Color(0.33f, 0.25f, 0.18f)); wall.SetFloat("_Vary", 0);
            var dark = Art.Plain(new Color(0.09f, 0.075f, 0.065f), 0.9f); var glass = Art.Plain(new Color(0.05f, 0.06f, 0.07f), 0.05f);
            var s = new Shape(); var d = new Shape(); var g = new Shape(); const float w = 4.4f, l = 3.6f, h = 2.4f;
            for (int i = 0; i < 12; i++) { float y = (i + 0.5f) * h / 12; foreach (int k in new[] { -1, 1 }) { s.Box(new Vector3(0, y, k * l / 2), new Vector3(w, h / 12 - 0.008f, 0.07f), Quaternion.identity, 0.6f); s.Box(new Vector3(k * w / 2, y, 0), new Vector3(0.07f, h / 12 - 0.008f, l), Quaternion.identity, 0.6f); } }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) d.Box(new Vector3(a * w / 2, h / 2, b * l / 2), new Vector3(0.14f, h + 0.05f, 0.14f), Quaternion.identity);
            for (int i = 0; i < 8; i++) { float y = h + (i + 0.5f) * 0.16f, half = (w / 2 + 0.05f) * (1 - (i + 0.5f) / 8); foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(0, y, k * l / 2), new Vector3(2 * half, 0.152f, 0.07f), Quaternion.identity, 0.6f); }
            foreach (int k in new[] { -1, 1 }) d.Box(new Vector3(k * w * 0.27f, h + 0.66f, 0), new Vector3(w * 0.68f, 0.09f, l + 0.9f), Quaternion.Euler(0, 0, -k * 30.2f));
            d.Box(new Vector3(-0.7f, 1, l / 2 + 0.03f), new Vector3(0.95f, 2, 0.08f), Quaternion.identity); g.Box(new Vector3(1.05f, 1.35f, l / 2 + 0.03f), new Vector3(0.95f, 0.8f, 0.05f), Quaternion.identity);
            foreach (var e in new[] { new Vector4(1.05f, 1.77f, 1.1f, 0.09f), new Vector4(1.05f, 0.93f, 1.1f, 0.09f), new Vector4(0.54f, 1.35f, 0.09f, 0.9f), new Vector4(1.56f, 1.35f, 0.09f, 0.9f), new Vector4(1.05f, 1.35f, 0.05f, 0.85f) }) d.Box(new Vector3(e.x, e.y, l / 2 + 0.06f), new Vector3(e.z, e.w, 0.06f), Quaternion.identity);
            s.Box(new Vector3(0, -0.12f, 0.6f), new Vector3(w + 0.3f, 0.2f, l + 1.6f), Quaternion.identity, 0.6f); d.Box(new Vector3(0, -0.6f, 0), new Vector3(w - 0.2f, 0.9f, l - 0.2f), Quaternion.identity);
            foreach (var (shape, m) in new[] { (s, wall), (d, dark), (g, glass) }) { var o = Still("hut", shape.Make("hut", true), m, root); o.transform.SetPositionAndRotation(Hut, HutTurn); }
        }

        // ---- for the walker ----

        public static float Floor(float x, float z) => Lake.OnDock(x, z) ? Lake.DockHeight : Lake.Ground(x, z);

        /// <summary>Keeps somebody out of trunks, walls and deep water.</summary>
        public Vector3 Push(Vector3 from, Vector3 to)
        {
            const float body = 0.28f; var k = new Vector2Int(Mathf.FloorToInt(to.x / 4), Mathf.FloorToInt(to.z / 4));
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                if (trunks.TryGetValue(k + new Vector2Int(i, j), out var l))
                    foreach (var t in l) { float dx = to.x - t.x, dz = to.z - t.z, far = Mathf.Sqrt(dx * dx + dz * dz), min = t.y + body; if (far < min && far > 0.001f) { to.x = t.x + dx / far * min; to.z = t.z + dz / far * min; } }
            var q = Quaternion.Inverse(HutTurn) * (to - Hut); const float hw = 2.2f + body, hl = 1.8f + body;
            if (Mathf.Abs(q.x) < hw && Mathf.Abs(q.z) < hl) { if (hw - Mathf.Abs(q.x) < hl - Mathf.Abs(q.z)) q.x = Mathf.Sign(q.x) * hw; else q.z = Mathf.Sign(q.z) * hl; to = Hut + HutTurn * q; }
            if (!Allowed(to.x, to.z)) { if (Allowed(to.x, from.z)) to.z = from.z; else if (Allowed(from.x, to.z)) to.x = from.x; else to = from; }
            return to;
        }

        static bool Allowed(float x, float z) => Lake.OnDock(x, z, -0.12f) || Lake.Ground(x, z) > -0.65f && Lake.FromShore(x, z) < Lake.Walk && !(Lake.OnDock(x, z, 0.25f) && Lake.Ground(x, z) < 0.1f);

        public void Draw(Vector3 eye) { foreach (var c in crowds) c.Draw(eye); }
    }
}
