using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.Rendering;
using V2 = System.Numerics.Vector2;

namespace Fishing.View
{
    /// <summary>The land, the lake bed, the forest, the dock and the hut. At the tarn the same with fewer and smaller trees, more rock, and the packer's camp.</summary>
    public sealed partial class Landscape
    {
        readonly Transform root = new GameObject("Landscape").transform;
        readonly List<Crowd> crowds = new List<Crowd>();
        readonly Dictionary<Vector2Int, List<Vector3>> trunks = new Dictionary<Vector2Int, List<Vector3>>();
        readonly Dictionary<string, List<Prop>> kit = new Dictionary<string, List<Prop>>();

        public Vector3 Door, Hut; public Quaternion HutTurn;
        static Vector3 dock, dockDir, dockSide;
        /// <summary>The water that this is the land of.</summary>
        public readonly int Water = Lake.Water;

        public Landscape()
        {
            dock = new Vector3(Lake.DockStart.X, 0, Lake.DockStart.Y); dockDir = new Vector3(Lake.DockDir.X, 0, Lake.DockDir.Y); dockSide = new Vector3(Lake.DockDir.Y, 0, -Lake.DockDir.X); Shader.SetGlobalFloat("_Murk", Lake.High ? 0.55f : Lake.Runs ? 0.72f : 1);
            foreach (var p in Art.Kit.Props) { if (!kit.TryGetValue(p.Use, out var l)) kit[p.Use] = l = new List<Prop>(); l.Add(p); }
            Hut = dock - dockDir * 13 + dockSide * 8; Hut.y = Lake.Ground(Hut.x, Hut.z) + 0.25f; HutTurn = Quaternion.LookRotation(dock - dockDir * 4 - new Vector3(Hut.x, 0, Hut.z));
            Door = Hut + HutTurn * new Vector3(0, 0, 2.6f);
            Land(); Mountains(); Forest(); Shrubs(); Undergrowth(); InTheWater(); if (Lake.High || Lake.Runs) Camp(); else { Dock(); House(); } if (Lake.Runs) Stones();
        }

        /// <summary>Takes everything away, before another land is made.</summary>
        public void Drop() { crowds.Clear(); trunks.Clear(); root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }

        static float Clearing(float x, float z) => Mathf.Max(Lake.Runs ? River.Bar(x, z) : 0, Mathf.Clamp01(1.25f - Vector2.Distance(new Vector2(x, z), new Vector2(dock.x - dockDir.x * 7 + dockSide.x * 4, dock.z - dockDir.z * 7 + dockSide.z * 4)) / 17));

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
            int half = Lake.Runs ? 4 : 3; for (int x = -half; x < half; x++) for (int z = -2; z < 2; z++) Tile(m, x * 50, z * 55, 50, 55, 0.5f, 0);
            // Wider squares behind, tucked a little under the fine ones.
            for (int x = -4; x < 4; x++) for (int z = -4; z < 4; z++) Tile(m, x * 200, z * 200, 200, 200, 4, 0.5f);
        }

        void Tile(Material m, float x0, float z0, float w, float d, float step, float under)
        {
            int nx = Mathf.RoundToInt(w / step), nz = Mathf.RoundToInt(d / step), row = nx + 3; float side = Lake.Runs ? 196 : 148;
            var h = new float[row * (nz + 3)];
            for (int j = 0; j < nz + 3; j++) for (int i = 0; i < row; i++) h[j * row + i] = Lake.Ground(x0 + (i - 1) * step, z0 + (j - 1) * step);
            var p = new Vector3[(nx + 1) * (nz + 1)]; var n = new Vector3[p.Length]; var c = new Color[p.Length]; var u = new Vector2[p.Length]; var t = new List<int>(nx * nz * 6);
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                int k = (j + 1) * row + i + 1, v = j * (nx + 1) + i; float x = x0 + i * step, z = z0 + j * step, y = h[k];
                bool inside = under > 0 && x > -side && x < side && z > -108 && z < 108;
                n[v] = new Vector3(h[k - 1] - h[k + 1], 2 * step, h[k - row] - h[k + row]).normalized; p[v] = new Vector3(x, y - (inside ? 6 : 0), z); Weights(x, z, y, n[v].y, out c[v], out u[v]);
                if (i < nx && j < nz && !(inside && x + step < side && z + step < 108)) { t.Add(v); t.Add(v + nx + 1); t.Add(v + 1); t.Add(v + 1); t.Add(v + nx + 1); t.Add(v + nx + 2); }
            }
            if (t.Count == 0) return;
            var mesh = new Mesh { name = "land", indexFormat = p.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = p; mesh.normals = n; mesh.colors = c; mesh.uv = u; mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            Still("land", mesh, m, root, under == 0);
        }

        /// <summary>
        /// The land beyond the forest: true heights around Baker Lake in the North Cascades (Tools/art/mountains.py), in rings
        /// around our lake. It stands closer than it would and is smaller by as much, so it looks as far away as it is.
        /// </summary>
        void Mountains()
        {
            var file = Resources.Load<TextAsset>("Art/mountains"); if (file == null) return; var high = file.GetData<ushort>();
            // Over the meadow of the tarn one looks right at the foot of them. There the slope goes on down to the level of the tarn, with the picture of the first rings turned over.
            int foot = Lake.High ? 22 : 0; const float inner = 360;
            const int around = 1800, outward = 96, sector = 150; const float near = 5200, far = 19500, closer = 1 / 9.3f, steeper = 1.5f; var m = Art.Mountain(Art.Picture("mountains_colour", false, true), Art.Picture("mountains_normal", true, true));
            // From the tarn one sees another side of them, and stands higher.
            float round = Lake.High ? 2.2f : Lake.Runs ? 4.3f : 0, lift = Lake.High ? -14 : 6;
            for (int first = 0; first < around; first += sector)
            {
                int row = outward + 1 + foot; var p = new Vector3[(sector + 1) * row]; var uv = new Vector2[p.Length]; var t = new List<int>(sector * row * 6);
                for (int i = 0; i <= sector; i++) for (int j = -1 - foot; j < outward; j++)
                {
                    float a = (first + i) * Mathf.PI * 2 / around + round, r = near * Mathf.Pow(far / near, Mathf.Max(0, j) / (outward - 1f)) * closer; int v = i * row + j + 1 + foot;
                    // The inner rim goes down behind the trees.
                    float y = j < -foot ? -30 : high[Mathf.Abs(j) * around + (first + i) % around] * 0.25f * closer * steeper + lift; if (j < 0) { r = Mathf.Lerp(r, inner, Mathf.Min(-j, foot) / Mathf.Max(1f, foot)); if (j >= -foot) y = Down(Mathf.Cos(a) * r, Mathf.Sin(a) * r, y, -j / (float)foot); }
                    p[v] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); uv[v] = new Vector2((first + i) / (float)around, 1 - (Mathf.Clamp(Mathf.Abs(j), 0, j < -foot ? foot : outward) + 0.5f) / outward);
                    if (i < sector && j + 1 < outward) { int b = v + row; t.Add(v); t.Add(v + 1); t.Add(b); t.Add(v + 1); t.Add(b + 1); t.Add(b); }
                }
                var mesh = new Mesh { name = "mountains", indexFormat = IndexFormat.UInt16 }; mesh.vertices = p; mesh.uv = uv; mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); Still("mountains", mesh, m, root, false);
            }
            // The nearest slopes carry single trees, as small as the land is close.
            float At(float a, float ring) { int i = (int)a, j = Mathf.Min(outward - 2, (int)ring); float u = a - i, v = ring - j; float H(int x, int y) => high[y * around + (x % around + around) % around]; return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), u), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), u), v) * 0.25f; }
            // How high the foot is on a share of the way down to the tarn. Its lower end lies a little under the ground.
            static float Down(float x, float z, float top, float q) => Mathf.Lerp(top, Lake.Ground(x, z) - 2.5f, Mathf.Lerp(q, M.Smooth(0, 1, q), 0.5f));
            var kinds = Sheet.Load("trees").Of("fir", "hemlock", "old", "spire", "cedar"); var hills = new Stand(); var r2 = new Rand(5);
            if (kinds.Length > 0) for (float d = foot > 0 ? inner + 6 : near * closer + 4; d < 960; d += 6.2f) for (float a = 0; a < around; a += around * 6.2f / (6.2832f * d))
            {
                float a2 = (a + r2.Range(-0.8f, 0.8f) + around) % around, d2 = d + r2.Range(-3, 3), before = near * closer - d2, ring = before > 0 && foot > 0 ? before / (near * closer - inner) * foot : Mathf.Max(0, Mathf.Log(d2 / closer / near) / Mathf.Log(far / near) * (outward - 1)), h = At(a2, ring), beside = At(a2, ring + 1) - h, metres = near * Mathf.Pow(far / near, ring / (outward - 1)) * 0.0137f; var kind = kinds[r2.Pick(kinds.Length)]; float tall = r2.Range(3.6f, 7.4f);
                if (h + r2.Range(-90, 90) > 1270 || Mathf.Abs(beside) / metres > 1.05f || r2.Next() < 0.12f) continue; float angle = a2 * Mathf.PI * 2 / around + round, fx = Mathf.Cos(angle) * d2, fz = Mathf.Sin(angle) * d2, fy = h * closer * steeper + lift; if (before > 0 && foot > 0) { fy = Down(fx, fz, fy, Mathf.Min(1, ring / foot)); if (fy < Lake.Ground(fx, fz) + 0.5f) continue; }
                hills.Add(new Vector3(fx, fy - 0.4f, fz), tall, 1.25f, kind, 0.75f, d2);
            }
            // The haze lies on them as on the slopes they stand on.
            var small = Art.Pictures("trees", 0); small.SetFloat("_Clear", m.GetFloat("_Clear")); hills.Show("hill forest", small, root);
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
                if (Lake.Runs) { float bar = River.Bar(x, z) * M.Smooth(1.6f, 0.7f, y); gravel += 3 * bar; mud += 0.6f * bar * patch; open *= 1 - bar; rock = 1.2f * Lake.Stone(x, z); }
                if (Lake.High) { rock = 1.6f * Lake.Stone(x, z); open = Mathf.Max(open, 0.25f + 0.75f * M.Smooth(0.35f, 0.6f, patch)); shore *= 1 - Mathf.Min(1, rock); gravel += 0.25f * (1 - patch); }
                grass = (1 - shore) * open; moss = (1 - shore) * (1 - Mathf.Min(1, open)) * (0.12f + 0.88f * M.Smooth(0.40f, 0.60f, patch)); needles = (1 - shore) * (1 - Mathf.Min(1, open)) * (1 - 0.85f * M.Smooth(0.42f, 0.62f, patch));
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

        /// <summary>Up to here trees are shapes, beyond it pictures. The same for what grows under them.</summary>
        const float TreesUntil = 74, ShrubsUntil = 46;

        void Forest()
        {
            var firs = Some("fir", () => new[] { Grow.Conifer("own fir a", 3, 24, "bough_fir", Color.white), Grow.Conifer("own fir b", 8, 19, "bough_fir", new Color(0.92f, 1, 0.92f)), Grow.Conifer("own hemlock", 5, 21, "bough_hemlock", Color.white) });
            var pines = Some("pine", () => new Prop[0]); var young = Some("youngfir", () => new[] { Grow.Conifer("own young fir", 12, 7, "bough_fir", new Color(1.05f, 1.1f, 1)) }); var broad = Some("broadleaf", () => new Prop[0]);
            // On the wet ground of the river stand red cedars, and right at the water alders.
            var red = Lake.Runs ? new List<Prop> { Grow.Cedar("cedar a", 21, 23), Grow.Cedar("cedar b", 34, 27) } : new List<Prop>();
            foreach (var p in firs.Concat(pines).Concat(young).Concat(broad).Concat(red)) foreach (var m in p.Materials) m.SetFloat("_Far", TreesUntil);
            var sheet = Sheet.Load("trees"); Sheet.Plant[] tall = sheet.Of("fir", "hemlock", "old", "fir"), cedars = sheet.Of("cedar"), thin = sheet.Of("pine", "spire"), small = sheet.Of("young"), leafy = sheet.Of("broadleaf"), dead = sheet.Of("snag"), bent = sheet.Of("bent");
            var made = new Dictionary<Prop, Crowd>(); var r = new Rand(31); var pictures = new Stand();
            void Grid(float from, float to, float gap)
            {
                for (float x = -to; x < to; x += gap) for (float z = -to; z < to; z += gap)
                {
                    float px = x + r.Range(-0.45f, 0.45f) * gap, pz = z + r.Range(-0.45f, 0.45f) * gap, off = Lake.FromShore(px, pz), pick = r.Next(), size = r.Range(0.78f, 1.3f), turn = r.Range(0, 360), lot = r.Next(), stretch = r.Range(0.92f, 1.12f);
                    float middle = Mathf.Sqrt(px * px + pz * pz); if (off < 2.2f || middle < from || middle >= to || Clearing(px, pz) > 0.35f) continue;
                    float thick = M.Fractal(px * 0.02f + 11, pz * 0.02f + 4, 3), y = Lake.Ground(px, pz); if (lot > (Lake.High ? Sparse(px, pz, off, thick) : off < 9 ? 0.34f : 0.35f + 0.75f * thick)) continue; if (Lake.High) { size *= 0.42f + 0.16f * thick; pick = pick < 0.45f ? 0.3f : 0.5f; }
                    var at = new Vector3(px, y - 0.12f, pz); float open = Mathf.Clamp01(1.1f - off / 26) * 0.9f + 0.1f * r.Next(), rise = Mathf.Max(0.05f, open);
                    bool leaves = off < (Lake.Runs ? 9.5f : 8) && pick < (Lake.Runs ? 0.62f : 0.4f) && broad.Count > 0, sapling = !leaves && pick < 0.2f, pine = !leaves && !sapling && pick < 0.42f;
                    // Old trees stand in groups of their own height.
                    float old = M.Fractal(px * 0.013f + 70, pz * 0.013f + 21, 3); int own = (int)(turn * 97); bool cedar = !leaves && !sapling && red.Count > 0 && own % 9 < 2 + (off < 25 ? 2 : 0);
                    if (off <= Lake.Walk + TreesUntil && tall.Length > 0 || off <= Lake.Walk + TreesUntil + 60 && tall.Length == 0)
                    {
                        var from3 = leaves ? broad : cedar ? red : sapling ? young : pine && pines.Count > 0 ? pines : firs; var kind = from3[r.Pick(from3.Count)]; size *= from3 == broad ? Lake.Runs ? 2.1f : 1.6f : from3 == red ? 1 : from3 == young ? 1 : 1.25f * Mathf.Lerp(0.9f, 1.2f, M.Smooth(0.4f, 0.65f, old)) * (1 - 0.35f * Lake.Valley(px, pz));
                        if (!made.TryGetValue(kind, out var c)) made[kind] = c = new Crowd(kind, 22, 75, from3 == broad ? 22 : 26, TreesUntil + 2);
                        c.Add(at, Quaternion.Euler(r.Range(-2, 2), turn, r.Range(-2, 2)), new Vector3(size, size * stretch, size)); if (off < Lake.Walk + 3) Block(at, 0.32f * size);
                        if (tall.Length == 0) continue; var as2 = leaves ? leafy : sapling ? small : cedar ? cedars : pine ? thin : own % 9 < 2 ? cedars : own % 37 == 5 ? bent : tall; pictures.Add(at, kind.Size.y * size * stretch, leaves ? 1.25f : 1.05f, as2[own % as2.Length], rise, off);
                    }
                    else if (tall.Length > 0)
                    {
                        bool gone = pick > 0.972f; float h = Mathf.Lerp(20, 37, M.Smooth(0.35f, 0.68f, old)) * size * stretch * (sapling ? 0.45f : gone ? 0.75f : 1) * (1 - 0.42f * Lake.Valley(px, pz)); var as2 = gone ? dead : sapling ? small : pine ? thin : own % 9 < 2 ? cedars : own % 37 == 5 ? bent : tall;
                        pictures.Add(at - Vector3.up * 0.6f, h, r.Range(0.95f, 1.25f), as2[own % as2.Length], rise, off);
                    }
                }
            }
            Grid(0, 300, Lake.High ? 3.6f : 5.2f); Grid(300, Lake.High ? 460 : 640, 8.5f);
            crowds.AddRange(made.Values); pictures.Show("far forest", Art.Pictures("trees", TreesUntil), root);
        }

        /// <summary>Near the tree line the firs stand in clumps, with meadow and bare rock between them, and hardly any on the wall.</summary>
        static float Sparse(float x, float z, float off, float thick) => 0.75f * M.Smooth(0.44f, 0.62f, thick) * (1 - 0.92f * Lake.Cliff(x, z)) * (1 - 0.85f * Lake.Valley(x, z)) * M.Smooth(1, 7, off);

        /// <summary>Salal, sword ferns, huckleberry and vine maple, on this shore and on the far one.</summary>
        void Shrubs()
        {
            var sheet = Sheet.Load("shrubs"); if (sheet.plants.Length == 0) return; var r = new Rand(83); var pictures = new Stand(); var made = new Dictionary<Sheet.Plant, Crowd>(); Sheet.Plant[] salal = sheet.Of("salal"), fern = sheet.Of("fern"), huckle = sheet.Of("huckle"), maple = sheet.Of("maple");
            for (float x = -260; x < 260; x += 1.7f) for (float z = -240; z < 240; z += 1.7f)
            {
                float px = x + r.Range(-0.8f, 0.8f), pz = z + r.Range(-0.8f, 0.8f), off = Lake.FromShore(px, pz), lot = r.Next(), pick = r.Next(), size = r.Range(0.75f, 1.3f), turn = r.Range(0, 360); if (off < 1.1f || off > 75 || Clearing(px, pz) > 0.25f) continue;
                float damp = M.Fractal(px * 0.045f + 33, pz * 0.045f + 8, 3), other = M.Fractal(px * 0.03f + 90, pz * 0.03f + 60, 3), cliff = Lake.Cliff(px, pz), edge = M.Smooth(9, 2, off);
                if (lot > (0.16f + 0.75f * M.Smooth(0.40f, 0.62f, damp) + 0.30f * edge) * (1 - 0.75f * cliff)) continue;
                if (Lake.High) { if (pick > 0.3f) continue; pick = 0.3f; size *= 0.42f; } var of = pick < 0.06f + 0.10f * edge ? maple : pick < 0.20f + 0.12f * edge || Lake.High ? huckle : other + 0.25f * (pick - 0.5f) - 0.1f * edge > 0.49f ? fern : salal; if (of.Length == 0) continue; var plant = of[(int)(turn * 31) % of.Length];
                float tall = size * (of == fern ? 1.05f : of == salal ? 0.95f : of == huckle ? 1.6f : 3.0f); if (of == maple && off < 3) continue; if (off < 2.4f) tall *= 0.7f;
                var at = new Vector3(px, Lake.Ground(px, pz) - 0.05f * tall, pz); if (!made.TryGetValue(plant, out var c)) made[plant] = c = new Crowd(Grow.Shrub(sheet, plant, ShrubsUntil), 12, 26, ShrubsUntil + 1);
                if (off < Lake.Walk + ShrubsUntil) c.Add(at, Quaternion.Euler(0, turn, 0), Vector3.one * tall); pictures.Add(at, tall, 1, plant, Mathf.Clamp01(1.15f - off / 16), off);
            }
            crowds.AddRange(made.Values); pictures.Show("far shrubs", Art.Pictures("shrubs", ShrubsUntil, 1), root);
        }

        /// <summary>Cobbles, driftwood and fallen trees.</summary>
        void Shore(List<Prop> rocks)
        {
            var r = new Rand(17); var stones = rocks.Select(p => new Crowd(p, 9, 14, 0.1f, 7, 38)).ToArray();
            for (int i = 0; i < (Lake.High ? 8000 : 15000); i++)
            {
                float a = r.Range(0, 6.2832f), off = r.Range(-1, 1) + r.Range(-1.3f, 1.3f) + 0.1f, s = Mathf.Pow(r.Next(), 3); var q = Lake.Shore(a, off); float px = q.X, pz = q.Y; if (Lake.Bay(px, pz) > r.Next() || Lake.OnDock(px, pz, 0.05f)) continue;
                if (M.Fractal(px * 0.16f + 40, pz * 0.16f + 12, 3) < 0.40f + 0.16f * r.Next()) continue; float size = Mathf.Lerp(0.035f, 0.17f, s);
                stones[r.Pick(stones.Length)].Add(new Vector3(px, Lake.Ground(px, pz) - 0.12f * size, pz), Quaternion.Euler(r.Range(-20, 20), r.Range(0, 360), r.Range(-20, 20)), new Vector3(size, size * r.Range(0.8f, 1.5f), size));
            }
            crowds.AddRange(stones);
            var drift = new[] { Grow.Driftwood(3, 0.036f, true), Grow.Driftwood(9, 0.028f, false), Grow.Driftwood(14, 0.045f, true), Grow.Driftwood(22, 0.022f, false) }.Select(p => new Crowd(p, 30, 60, 260)).ToArray();
            for (int i = 0; i < (Lake.High ? 14 : 74); i++)
            {
                float a = r.Range(0, 6.2832f), off = r.Range(-1.6f, 1.5f), len = Mathf.Lerp(1.2f, 7.5f, Mathf.Pow(r.Next(), 1.7f)); var q = Lake.Shore(a, off); float px = q.X, pz = q.Y; if (Lake.Bay(px, pz) > 0.6f || Lake.Cliff(px, pz) > 0.5f || Lake.OnDock(px, pz, len * 0.5f + 0.4f) || Clearing(px, pz) > 0.85f) continue;
                // It lies along the shore as the waves have left it, its end sometimes in the water.
                float along = (Lake.Runs ? -Mathf.Atan2(River.Along(px).Y, River.Along(px).X) : -a) * Mathf.Rad2Deg + (Lake.Runs ? 0 : 90) + r.Range(-28, 28) + (r.Next() < 0.5f ? 180 : 0); var dir = Quaternion.Euler(0, along, 0) * Vector3.right; Vector3 at = new Vector3(px, 0, pz), one = at - dir * len * 0.42f, two = at + dir * len * 0.42f; one.y = Lake.Ground(one.x, one.z); two.y = Lake.Ground(two.x, two.z);
                if (Mathf.Abs(one.y - two.y) > len * 0.4f) continue; at.y = (one.y + two.y) / 2 - 0.012f * len; drift[r.Pick(drift.Length)].Add(at, Tilt(one, two), Vector3.one * len);
            }
            crowds.AddRange(drift);
            var fallen = new[] { Grow.Fallen(5, 0.030f), Grow.Fallen(6, 0.024f), Grow.Fallen(8, 0.036f) }.Select(p => new Crowd(p, 30, 50, 130)).ToArray();
            for (int i = 0; i < (Lake.High ? 34 : 260); i++)
            {
                float a = r.Range(0, 6.2832f), off = r.Range(7, Lake.Walk + 25), len = r.Range(6, 15), turn = r.Range(0, 360); var q = Lake.Shore(a, off); var at = new Vector3(q.X, 0, q.Y); if (Clearing(at.x, at.z) > 0.05f) continue; var dir = Quaternion.Euler(0, turn, 0) * Vector3.right; Vector3 one = at - dir * len * 0.4f, two = at + dir * len * 0.4f;
                if (Clearing(one.x, one.z) > 0.1f || Clearing(two.x, two.z) > 0.1f || Lake.FromShore(one.x, one.z) < 5 || Lake.FromShore(two.x, two.z) < 5) continue; one.y = Lake.Ground(one.x, one.z); two.y = Lake.Ground(two.x, two.z); if (Mathf.Abs(one.y - two.y) > len * 0.3f || Lake.Ground(at.x, at.z) - (one.y + two.y) / 2 < -0.35f) continue;
                at.y = Mathf.Max((one.y + two.y) / 2, Lake.Ground(at.x, at.z) - 0.1f) - 0.006f * len; fallen[r.Pick(fallen.Length)].Add(at, Tilt(one, two), Vector3.one * len); for (float s = -0.45f; s <= 0.451f; s += 0.6f / len) Block(at + dir * s * len, 0.028f * len);
            }
            crowds.AddRange(fallen);
        }

        /// <summary>Turns x along the way from one point to another.</summary>
        static Quaternion Tilt(Vector3 one, Vector3 two) { var x = (two - one).normalized; return Quaternion.LookRotation(Vector3.Cross(x, Vector3.up).normalized, Vector3.Cross(Vector3.Cross(x, Vector3.up), x).normalized); }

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
            float ends = Lake.Runs ? 206 : 175; for (float x = -ends; x < ends; x += 0.8f) for (float z = -160; z < 160; z += 0.8f)
            {
                float px = x + r.Range(-0.4f, 0.4f), pz = z + r.Range(-0.4f, 0.4f), a = r.Next(), b = r.Next(), off = Lake.FromShore(px, pz);
                if (off < 0.35f || off > Lake.Walk + 14 || Mathf.Abs(px - Hut.x) < 3.4f && Mathf.Abs(pz - Hut.z) < 3.4f || Lake.OnDock(px, pz, 0.3f)) continue; if (Lake.Runs && River.Bar(px, pz) > 0.3f * a + 0.35f) continue;
                float damp = M.Fractal(px * 0.06f + 9, pz * 0.06f + 70, 3), open = Clearing(px, pz), cliff = Lake.Cliff(px, pz), edge = M.Smooth(6, 1, off); if (Lake.High) { if (Lake.Stone(px, pz) > 0.35f) continue; open = Mathf.Max(open, 0.6f); }
                if (a < 0.06f + 0.55f * Mathf.Max(open * 1.2f, edge * 0.8f) * (1 - 0.8f * cliff)) Put(b < 0.72f || dry.Count == 0 ? grass : dry, px, pz, r.Range(1.0f, 1.9f), 8, 0, 0.02f, true, 9, 40);
                else if (a > 0.90f && damp > 0.5f && open < 0.2f) Put(ferns, px, pz, r.Range(1.0f, 1.9f), 10, 14, 0.03f, true, 16, 55);
                else if (a > 0.885f && a < 0.9f && open < 0.3f) Put(shrubs, px, pz, r.Range(2.2f, 4), 14, 14, 0.03f, true, 18, 60);
                else if (a > 0.88f && a < 0.885f) Put(seedlings, px, pz, r.Range(0.7f, 1.6f), 16, 16, 0.02f, false, 14, 70);
                else if (a > 0.874f && a < 0.88f && open < 0.5f) Put(branches, px, pz, r.Range(0.8f, 1.6f), 16, 10, 0.02f, true, 30, 50);
                else if (!Lake.High && a > 0.86f && a < 0.874f && damp > 0.58f && Lake.Creek(px, pz) > 0.1f) Put(nettles, px, pz, r.Range(3, 5), 14, 0, 0.02f, false, 30);
            }
            for (int i = 0; i < 2600; i++)
            {
                float a = r.Range(0, 6.2832f), off = r.Range(-3.2f, 48), n = r.Next(); var q = Lake.Shore(a, off); float px = q.X, pz = q.Y, cliff = Lake.Cliff(px, pz);
                if (Clearing(px, pz) > 0.3f || Lake.OnDock(px, pz, 2)) continue; if (Lake.High) { if (n > 0.85f && r.Next() < 0.8f || off < 1 && Lake.Stone(px, pz) > 0.35f && cliff < 0.3f) continue; n = n < 0.08f ? 0 : n; cliff = Mathf.Min(1, cliff * 1.5f); }
                if (n < 0.02f + 0.30f * cliff) { float s = r.Range(0.4f, 1.1f); Put(boulders.Count > 0 && r.Next() < 0.5f ? boulders : rocks, px, pz, s, 30, 60, 0.25f * s, true, 25, 60, 220); if (off > 0) Block(new Vector3(px, 0, pz), 0.6f * s); }
                else if (n < 0.10f + 0.3f * cliff && off < 2.5f) Put(rocks, px, pz, r.Range(0.12f, 0.4f), 24, 30, 0.04f, true, 12, 30, 90);
                else if (n > 0.96f && off > 5) { Put(stumps, px, pz, r.Range(0.8f, 1.3f), 30, 40, 0.08f, true, 20, 50, 120); Block(new Vector3(px, 0, pz), 0.5f); }
                else if (n > 0.93f && n < 0.96f && off > 3) Put(logs, px, pz, r.Range(1.0f, 2.2f), 30, 40, 0.05f, true, 20, 50, 140);
                else if (n > 0.86f && n < 0.93f && off > 0.8f && off < 8 && cliff < 0.4f) Put(bushes, px, pz, r.Range(0.9f, 1.6f), 24, 40, 0.05f, false, 18, 50, 160);
            }
            Shore(rocks);
            if (outcrops.Count > 0 && !Lake.Runs)
                for (int i = 0; i < 9; i++) { float a = 0.95f + i * 0.125f, s = r.Range(0.8f, 1.2f); var q = Lake.ShorePoint(a); q *= 1 + r.Range(4.5f, 8) * s / q.Length(); Put(outcrops, q.X, q.Y, s, 60, 120, 0.7f, false, 40, 120, 500); Block(new Vector3(q.X, 0, q.Y), 3.2f * s); }
        }

        void InTheWater()
        {
            var r = new Rand(91);
            // Two clumps of bulrush and two of cattail, each kind in stands of its own.
            var reeds = new[] { "reed1", "reed2", "reed3", "reed4" }.Select((p, i) => { var reed = Grow.Crossed(p, "reed", p, 0.98f, i < 2 ? 2.0f : 1.85f, 3, 0.35f, 0.06f, 0.004f, 0); reed.Materials[0].SetColor("_Tint", new Color(0.84f, 1.02f, 0.86f)); return new Crowd(reed, 14, 30, 160); }).ToArray();
            var sedges = Some("sedge", () => new[] { Grow.Crossed("sedge", "reed", "sedge", 0.8f, 0.9f, 3, 0.35f, 0.18f, 0.005f, 0) }).Select(p => new Crowd(p, 14, 0, 10, 90)).ToArray();
            var weed = new Crowd(Grow.Crossed("weed", "weed", "weed", 0.55f, 1, 2, 0.35f, 0.12f, 0.01f, 30), 10, 0, 32); var lily = new Crowd(Grow.LilyPad(), 20, 0, 150);
            float ends = Lake.Runs ? 206 : 130; for (float x = -ends; x < ends; x += 0.55f) for (float z = -95; z < 95; z += 0.55f)
            {
                float px = x + r.Range(-0.3f, 0.3f), pz = z + r.Range(-0.3f, 0.3f), off = Lake.FromShore(px, pz), a = r.Next(), turn = r.Range(0, 360); if (off > 1.4f || off < -60 || Lake.OnDock(px, pz, 1.2f)) continue;
                float y = Lake.Ground(px, pz); var q = Quaternion.Euler(0, turn, 0);
                float stand = Lake.Reeds(px, pz) * (1 - Mathf.Clamp01(Clearing(px, pz) * 3));
                if (!Lake.High && y > -0.7f && y < 0.12f && a < stand * 0.5f) reeds[(M.Noise(px * 0.09f + 5, pz * 0.09f + 55) + r.Range(-0.12f, 0.12f) > 0.5f ? 2 : 0) + (turn > 180 ? 1 : 0)].Add(new Vector3(px, y - 0.38f, pz), q, new Vector3(1, r.Range(0.95f, 1.4f), 1));
                else if (y > -0.03f && y < 0.35f && a < 0.12f + stand * 0.4f && (!Lake.High || Lake.Stone(px, pz) < 0.2f)) sedges[(int)(turn * 7) % sedges.Length].Add(new Vector3(px, y - 0.03f, pz), q, Vector3.one * r.Range(0.7f, 1.2f));
                else if (y < -0.35f && a < Lake.Weed(px, pz) * 0.55f) weed.Add(new Vector3(px, y - 0.03f, pz), q, new Vector3(1, Mathf.Min(-y * 0.85f, r.Range(0.5f, 1.5f)), 1));
                else if (y < -0.3f && a > 0.62f && Lake.Lilies(px, pz) > 0.5f) lily.Add(new Vector3(px, 0.012f + 0.004f * a, pz), q, Vector3.one * r.Range(0.18f, 0.34f));
            }
            crowds.AddRange(reeds); crowds.AddRange(sedges); crowds.Add(weed); crowds.Add(lily);
            // Drowned trees reach from the bank side toward the open water.
            var bark = Art.Thing(Art.Kit.Bark, Art.Kit.BarkNormal, 0.9f); bark.SetColor("_Tint", Art.Kit.Bark != null ? new Color(0.62f, 0.58f, 0.52f) : new Color(0.2f, 0.16f, 0.12f));
            foreach (var log in Lake.Trunks)
            {
                var shape = new Shape(); shape.Tube(new[] { RodView.U(log.Foot), RodView.U(log.Mid), RodView.U(log.Tip) }, new[] { 0.24f, 0.17f, 0.07f }, 9, 2, 0.8f, true);
                foreach (var (from, to) in log.Twigs) { Vector3 p = RodView.U(from), d = RodView.U(to) - p; shape.Tube(new[] { p, p + d * 0.6f, p + d + Vector3.up * 0.1f }, new[] { 0.05f, 0.03f, 0.008f }, 5, 1, 1); }
                Still("drowned tree", shape.Make("snag", true), bark, root);
            }
        }

        /// <summary>The river: boulders where <see cref="River.Rocks"/> has them, and cobbles over the bed where it is shallow or fast.</summary>
        void Stones()
        {
            var r = new Rand(63); var of = Some("boulder", () => new[] { Grow.Rock(1), Grow.Rock(2), Grow.Rock(3) }); var big = of.Select(p => new Crowd(p, 40, 70, 60, 200)).ToArray(); var rocks = Some("rock", () => new[] { Grow.Rock(1), Grow.Rock(2), Grow.Rock(3) }); var small = rocks.Select(p => new Crowd(p, 12, 0, 14, 60)).ToArray();
            foreach (var s in River.Rocks)
            {
                // Each is one large boulder with one or two at its foot. They are as wide and as high as the water knows them.
                for (int i = 0; i < 3; i++)
                {
                    int k = r.Pick(of.Count); var size = of[k].Size; float a = r.Range(0, 6.28f), wide = i == 0 ? s.Wide : s.Wide * r.Range(0.3f, 0.5f), far = i == 0 ? 0 : s.Wide * 0.8f, x = s.At.X + Mathf.Cos(a) * far, z = s.At.Y + Mathf.Sin(a) * far, high = i == 0 ? s.High : wide * 0.9f, bed = Lake.Ground(s.At.X + Mathf.Cos(a) * s.Wide * 1.2f, s.At.Y + Mathf.Sin(a) * s.Wide * 1.2f), by = 2.1f * wide / Mathf.Max(0.1f, Mathf.Max(size.x, size.z)), up = 1.25f * high / Mathf.Max(0.1f, size.y); if (i == 0 && Lake.Ground(s.At.X, s.At.Y) > -0.3f) up = (0.4f - bed) / Mathf.Max(0.1f, size.y); /* those that nearly reach the surface stand out of it */
                    big[k].Add(new Vector3(x, bed - 0.12f * high, z), Quaternion.Euler(0, r.Range(0, 360), 0), new Vector3(by, up, by)); Block(new Vector3(x, 0, z), 0.8f * wide);
                }
            }
            for (int i = 0; i < 15000; i++)
            {
                float x = r.Range(-204, 204), across = r.Range(-24, 34); var p = River.At(x, across); float y = Lake.Ground(p.X, p.Y), one = Mathf.Pow(r.Next(), 3); if (y > -0.05f || y < -2.6f || River.Eddy(p.X, p.Y) > 0.2f) continue; if (r.Next() > 0.35f + 0.6f * M.Fractal(p.X * 0.2f, p.Y * 0.2f + 9, 3)) continue;
                float size = Mathf.Lerp(0.07f, 0.34f, one); small[r.Pick(small.Length)].Add(new Vector3(p.X, y - 0.25f * size, p.Y), Quaternion.Euler(r.Range(-15, 15), r.Range(0, 360), r.Range(-15, 15)), Vector3.one * size);
            }
            // The banks: boulders that the floods have left at the edge, most of them where the river cuts into its bank and at the riffles, and cobbles between them and up on the gravel.
            var edge = of.Select(p => new Crowd(p, 30, 50, 60, 200)).ToArray(); for (int i = 0; i < 420; i++)
            {
                float x = r.Range(-204, 204), side = r.Next() < 0.5f ? 1 : -1, one = Mathf.Pow(r.Next(), 2.2f), off = r.Range(-1.6f, 1.8f); var q = River.Beside(River.At(x, side * 8), side > 0, off); float bar = River.Bar(q.X, q.Y), thick = M.Fractal(q.X * 0.07f + 3, q.Y * 0.07f + 40, 3); if (r.Next() > 2.4f * (thick - 0.36f) * (1 - 0.9f * bar) || Vector2.Distance(new Vector2(q.X, q.Y), new Vector2(dock.x, dock.z)) < 5) continue;
                float wide = Mathf.Lerp(0.28f, 1.25f, one) * (off < -0.6f ? 0.75f : 1), y = Lake.Ground(q.X, q.Y); int k = r.Pick(of.Count); var size = of[k].Size; float by = 2 * wide / Mathf.Max(0.1f, Mathf.Max(size.x, size.z)); edge[k].Add(new Vector3(q.X, y - 0.22f * wide, q.Y), Quaternion.Euler(r.Range(-9, 9), r.Range(0, 360), r.Range(-9, 9)), new Vector3(by, by * r.Range(0.75f, 1.25f), by)); if (off > -0.8f && wide > 0.4f) Block(new Vector3(q.X, 0, q.Y), 0.8f * wide);
            }
            for (int i = 0; i < 26000; i++)
            {
                float x = r.Range(-204, 204), side = r.Next() < 0.5f ? 1 : -1; var q = River.Beside(River.At(x, side * 8), side > 0, r.Range(-0.6f, 2.2f) + 9 * Mathf.Pow(r.Next(), 3)); float bar = River.Bar(q.X, q.Y), y = Lake.Ground(q.X, q.Y); if (y > 0.55f + 0.5f * bar || r.Next() > 0.25f + 1.3f * (M.Fractal(q.X * 0.13f + 17, q.Y * 0.13f, 3) - 0.3f)) continue; float size = Mathf.Lerp(0.05f, 0.30f, Mathf.Pow(r.Next(), 4));
                small[r.Pick(small.Length)].Add(new Vector3(q.X, y - 0.3f * size, q.Y), Quaternion.Euler(r.Range(-15, 15), r.Range(0, 360), r.Range(-15, 15)), new Vector3(size, size * r.Range(0.6f, 1), size));
            }
            crowds.AddRange(big); crowds.AddRange(edge); crowds.AddRange(small); Jam(r);
        }

        /// <summary>The log jam at the head of the island: what the floods of many winters have piled up. The lowest logs lie on the bed across the stream, the others on them, most with their roots up the river, and the gaps are full of branches.</summary>
        void Jam(Rand r)
        {
            Color wet = new Color(0.52f, 0.46f, 0.40f), old = new Color(0.72f, 0.69f, 0.65f); var logs = new[] { Grow.Driftwood(41, 0.030f, true, wet), Grow.Driftwood(42, 0.024f, false, old), Grow.Fallen(47, 0.034f), Grow.Driftwood(44, 0.021f, false, wet), Grow.Fallen(48, 0.026f), Grow.Driftwood(43, 0.034f, true, old) }.Select(p => new Crowd(p, 40, 70, 260)).ToArray(); var twigs = new[] { Grow.Driftwood(45, 0.014f, false, wet), Grow.Driftwood(46, 0.018f, false, old) }.Select(p => new Crowd(p, 22, 30, 90)).ToArray();
            for (int i = 0; i < 74; i++)
            {
                bool log = i < 24; float x = 59.5f + r.Range(-5.5f, 5.5f), n = 7.2f + r.Range(-2.4f, 2.6f), len = log ? r.Range(4.5f, 11) : r.Range(1, 2.8f), layer = log ? i / 24f : r.Range(0.1f, 1); var q = River.At(x, n); var a = River.Along(x);
                // The middle of the pile is its highest place.
                float heap = Mathf.Clamp01(1.15f - Mathf.Abs(x - 59.5f) / 7 - Mathf.Abs(n - 7.2f) / 6), y = Mathf.Lerp(-0.45f, 0.95f, layer) * (0.35f + 0.65f * heap), yaw = -Mathf.Atan2(a.Y, a.X) * Mathf.Rad2Deg + (log ? i % 3 == 0 ? r.Range(55, 115) : r.Range(-32, 32) : r.Range(0, 360));
                (log ? logs : twigs)[r.Pick(log ? 6 : 2)].Add(new Vector3(q.X, y, q.Y), Quaternion.Euler(0, yaw, r.Range(-9, 9) + (log ? 0 : r.Range(-20, 20))), Vector3.one * len); if (log) for (float s = -0.4f; s <= 0.41f; s += 0.2f) { var d = Quaternion.Euler(0, yaw, 0) * Vector3.right * (s * len); Block(new Vector3(q.X, 0, q.Y) + d, 0.45f); }
            }
            crowds.AddRange(logs); crowds.AddRange(twigs);
        }

        // ---- wood ----

        void Dock()
        {
            var r = new Rand(4); var s = new Shape(); var turn = Quaternion.LookRotation(dockDir); var alongDock = Quaternion.LookRotation(Vector3.Cross(dockDir, Vector3.up)); const float half = Lake.DockWidth / 2; float top = Lake.DockHeight, a = 0.02f;
            Vector3 At(float along, float across, float y) => dock + dockDir * along + dockSide * across + Vector3.up * y;
            while (a < Lake.DockLength - 0.05f)
            {
                // Single boards, no two alike: some grey, some brown, one now and then newer than the rest.
                float wide = r.Range(0.128f, 0.150f), grey = r.Range(0.62f, 0.92f), warm = r.Range(-0.05f, 0.07f), y = top - 0.02f + r.Range(-0.004f, 0.004f), off = r.Range(-0.025f, 0.025f); var paint = new Color(grey + warm, grey, grey - warm); if (r.Next() < 0.07f) paint = new Color(1.18f, 0.98f, 0.72f);
                if (a + wide > Lake.DockLength) wide = Lake.DockLength - a; var q = turn * Quaternion.Euler(r.Range(-0.5f, 0.5f), r.Range(-0.5f, 0.5f), r.Range(-0.15f, 0.15f)); s.Board(At(a + wide / 2, off, y), q, Lake.DockWidth + r.Range(-0.03f, 0.05f), wide, 0.04f, r, paint);
                foreach (float at in new[] { -0.88f, 0, 0.88f }) foreach (float side in new[] { -0.3f, 0.3f }) Nail(s, At(a + wide / 2 + side * wide + r.Range(-0.008f, 0.008f), at + r.Range(-0.012f, 0.012f), y + 0.0202f), turn, r);
                a += wide + r.Range(0.006f, 0.016f);
            }
            foreach (float at in new[] { -0.88f, 0, 0.88f }) for (float b = 0; b < Lake.DockLength - 0.1f; b += 5) s.Board(At(b + 2.5f, at + r.Range(-0.01f, 0.01f), top - 0.135f), alongDock, 5.02f, 0.075f, 0.19f, r, new Color(0.62f, 0.58f, 0.52f), true, 0);
            for (a = 0.6f; a < Lake.DockLength + 0.1f; a += 2.86f)
            {
                s.Board(At(a, 0, top - 0.32f), turn, Lake.DockWidth + 0.42f, 0.09f, 0.17f, r, new Color(0.55f, 0.52f, 0.46f), true, 0);
                foreach (int k in new[] { -1, 1 })
                {
                    var p = At(a + 0.13f, k * (half + 0.07f), 0); float bed = Lake.Ground(p.x, p.z) - 0.4f, high = top + r.Range(0.10f, 0.42f), thick = r.Range(0.082f, 0.100f); var lean = new Vector3(r.Range(-0.02f, 0.02f), 0, r.Range(-0.02f, 0.02f));
                    int first = s.Pole(new[] { new Vector3(p.x, bed, p.z), new Vector3(p.x, -0.05f, p.z), new Vector3(p.x, 0.22f, p.z), new Vector3(p.x, 0.45f, p.z) + lean * 0.5f, new Vector3(p.x, high - 0.02f, p.z) + lean, new Vector3(p.x, high, p.z) + lean }, new[] { thick * 1.06f, thick * 1.02f, thick, thick * 0.98f, thick * 0.96f, thick * 0.80f }, 14, r, 4);
                    // Green and dark where the lake reaches, bleached above, the cut end cracked and dark in its heart.
                    float tone = r.Range(0.75f, 0.95f); s.Paint(first, (v, n) => n.y > 0.9f ? new Color(0.62f, 0.58f, 0.52f) * tone : Color.Lerp(new Color(0.22f, 0.25f, 0.13f), new Color(1, 0.97f, 0.92f) * tone, M.Smooth(0.04f, 0.42f, v.y)));
                }
            }
            // A mooring rope around the last post on the left.
            var post = At(0.6f + 2.86f * 5 + 0.13f, -(half + 0.07f), 0); var rope = new List<Vector3>(); var thin = new List<float>();
            for (int i = 0; i <= 84; i++) { float t = i * Mathf.PI / 7; rope.Add(post + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * 0.108f + Vector3.up * (top + 0.025f + 0.0026f * i % 0.05f + i * 0.0006f)); thin.Add(0.011f); }
            for (int i = 0; i <= 12; i++) { float t = i / 12f; rope.Add(post + dockDir * (0.11f - 0.5f * t) + dockSide * (0.14f + 0.30f * Mathf.Sin(t * 2.6f)) + Vector3.up * Mathf.Max(top + 0.012f, top + 0.07f - t * 0.25f)); thin.Add(0.011f); }
            int start = s.P.Count; s.Tube(rope, thin, 7, 0.05f, 3, true); s.Paint(start, (v, n) => new Color(1.05f, 0.88f, 0.60f));
            Still("dock", s.Make("dock", true), Art.Boards(), root);
            void Set(string use, float along, float across, float turnBy) => this.Set(use, At(along, across, Lake.DockHeight + 0.005f), turnBy);
            Set("crate", 11.2f, 0.72f, 84); Set("bucket", 12.4f, -0.78f, 20); Set("stool", 12.6f, 0.55f, 200); Set("lantern", 14.4f, -0.86f, 0);
        }

        /// <summary>The rusty head of a nail, and the dark stain around it.</summary>
        static void Nail(Shape s, Vector3 at, Quaternion turn, Rand r)
        {
            int first = s.P.Count; float size = r.Range(0.0042f, 0.0052f); var up = turn * Vector3.up; var uv = new Vector2(r.Next(), r.Next()); s.Point(at + up * 0.0012f, up, uv);
            for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 7; i++) { float a = i * 6.2832f / 7, f = ring == 0 ? size : size * 1.25f; var o = turn * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); s.Point(at + o * f + up * (ring == 0 ? 0.0010f : -0.0006f), ring == 0 ? up : (up + o).normalized, uv + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.002f); }
            for (int i = 0; i < 7; i++) { int j = (i + 1) % 7; s.Tri(first, first + 1 + j, first + 1 + i); s.Tri(first + 1 + i, first + 1 + j, first + 8 + i); s.Tri(first + 1 + j, first + 8 + j, first + 8 + i); }
            var rust = Color.Lerp(new Color(0.20f, 0.17f, 0.16f), new Color(0.42f, 0.22f, 0.12f), r.Next()); s.Paint(first, (p, n) => rust);
        }

        static Mesh One(Mesh m, int part)
        {
            if (m.subMeshCount == 1) return m;
            var c = new Mesh { name = m.name + part }; c.CombineMeshes(new[] { new CombineInstance { mesh = m, subMeshIndex = part } }, true, false); return c;
        }

        Material pane;

        void House()
        {
            var r = new Rand(77); var s = new Shape(); var g = new Shape(); const float w = 4.4f, l = 3.6f, h = 2.4f, ridge = h + 1.32f, lap = 0.165f; Color Cedar() { float k = r.Range(0.80f, 1.02f); return new Color(1.12f * k, 0.86f * k, 0.60f * k); }
            // Walls of boards that overlap, front and back, then the sides. The boards of the gables grow shorter upward.
            for (int i = 0; i * lap < ridge - 0.1f; i++)
            {
                float y = (i + 0.5f) * lap, wide = y < h ? w : 2 * (ridge - 0.12f - y) / Mathf.Tan(30 * Mathf.Deg2Rad); if (wide < 0.2f) break;
                foreach (int k in new[] { -1, 1 })
                {
                    s.Board(new Vector3(0, y, k * l / 2), Quaternion.LookRotation(Vector3.up, Vector3.forward * k) * Quaternion.Euler(-4, 0, 0), Mathf.Min(wide, w), lap + 0.03f, 0.022f, r, Cedar(), false, 0.002f);
                    if (y < h - 0.05f) s.Board(new Vector3(k * w / 2, y, 0), Quaternion.LookRotation(Vector3.up, Vector3.right * k) * Quaternion.Euler(-4, 0, 0), l, lap + 0.03f, 0.022f, r, Cedar(), false, 0.002f);
                }
            }
            int core = s.P.Count; s.Box(new Vector3(0, h / 2, 0), new Vector3(w - 0.03f, h, l - 0.03f), Quaternion.identity); s.Paint(core, (p, n) => new Color(0.2f, 0.15f, 0.1f));
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { s.Board(new Vector3(a * (w / 2 - 0.045f), h / 2, b * (l / 2 + 0.028f)), Quaternion.LookRotation(Vector3.right, Vector3.forward * b), h + 0.1f, 0.13f, 0.028f, r, new Color(0.72f, 0.60f, 0.46f)); s.Board(new Vector3(a * (w / 2 + 0.028f), h / 2, b * (l / 2 - 0.045f)), Quaternion.LookRotation(Vector3.forward, Vector3.right * a), h + 0.1f, 0.13f, 0.028f, r, new Color(0.72f, 0.60f, 0.46f)); }
            // The roof: hand-split shakes in rows, a little moss on the side away from the sun.
            const float slope = 30 * Mathf.Deg2Rad, eave = w / 2 + 0.45f, deep = l + 0.9f, row = 0.215f;
            foreach (int k in new[] { -1, 1 })
            {
                var down = new Vector3(k * Mathf.Cos(slope), -Mathf.Sin(slope), 0); var up = new Vector3(k * Mathf.Sin(slope), Mathf.Cos(slope), 0); var face = Quaternion.LookRotation(Vector3.Cross(down, up), up); float length = eave / Mathf.Cos(slope);
                s.Box(new Vector3(0, ridge, 0) + down * length / 2 - up * 0.03f, new Vector3(length, 0.03f, deep - 0.06f), Quaternion.LookRotation(Vector3.Cross(down, up), up), 0.4f); s.Paint(s.P.Count - 24, (p, n) => new Color(0.42f, 0.33f, 0.24f));
                for (float d = length + 0.02f; d > 0.05f; d -= row)
                    for (float z = -deep / 2; z < deep / 2 - 0.03f;)
                    {
                        float wide = Mathf.Min(r.Range(0.09f, 0.21f), deep / 2 - z), k2 = r.Range(0.55f, 0.95f), moss = M.Smooth(0.52f, 0.75f, M.Fractal(z * 1.3f + 20 + k * 7, d * 1.5f + 5, 3) + 0.05f * k) * r.Range(0.3f, 1), lay = r.Range(0.42f, 0.47f); var paint = Color.Lerp(new Color(k2 * 1.05f, k2 * 0.98f, k2 * 0.88f), new Color(0.50f, 0.72f, 0.24f) * 0.85f, moss);
                        s.Board(new Vector3(0, ridge, z + wide / 2) + down * (d - lay / 2 + r.Range(-0.012f, 0.012f)) + up * 0.024f, face * Quaternion.Euler(0, r.Range(-0.8f, 0.8f), 2.6f), lay, wide - 0.006f, r.Range(0.014f, 0.022f), r, paint, true, 0.001f); z += wide;
                    }
                s.Board(new Vector3(0, ridge + 0.045f, 0) + down * 0.07f, Quaternion.LookRotation(down, up), deep + 0.02f, 0.17f, 0.022f, r, new Color(0.72f, 0.66f, 0.58f));
                foreach (int b in new[] { -1, 1 }) s.Board(new Vector3(0, ridge - 0.06f, b * (deep / 2 - 0.015f)) + down * length / 2, Quaternion.LookRotation(-up, Vector3.forward * b), length, 0.14f, 0.024f, r, new Color(0.70f, 0.58f, 0.44f));
                foreach (int b in new[] { -1, 1 }) s.Board(new Vector3(0, ridge - 0.155f, b * (l / 2 + 0.03f)) + down * length * 0.46f, Quaternion.LookRotation(-up, Vector3.forward * b), length * 0.93f, 0.24f, 0.05f, r, new Color(0.72f, 0.60f, 0.46f));
                for (float z = -deep / 2 + 0.12f; z < deep / 2; z += 0.56f) s.Board(new Vector3(0, ridge - 0.09f, z) + down * (length - 0.42f), face, 0.8f, 0.05f, 0.09f, r, new Color(0.60f, 0.48f, 0.36f), true);
            }
            // The door, faded green, and the window with its cross.
            float front = l / 2 + 0.02f; var green = new Color(0.30f, 0.46f, 0.34f); for (int i = 0; i < 6; i++) s.Board(new Vector3(-1.10f + i * 0.158f, 1.0f, front + 0.025f), Quaternion.LookRotation(Vector3.right, Vector3.forward), 1.98f, 0.155f, 0.03f, r, green * r.Range(0.85f, 1.1f));
            foreach (float y in new[] { 0.35f, 1.65f }) s.Board(new Vector3(-0.705f, y, front + 0.05f), Quaternion.LookRotation(Vector3.up, Vector3.forward), 0.88f, 0.12f, 0.022f, r, green * 0.9f);
            var trim = new Color(0.98f, 0.92f, 0.80f); void Trim(float x, float y, float long_, float wide, bool upright, float at = 0.035f) => s.Board(new Vector3(x, y, front + at), Quaternion.LookRotation(upright ? Vector3.right : Vector3.up, Vector3.forward), long_, wide, 0.04f, r, trim);
            Trim(-1.24f, 1.02f, 2.08f, 0.10f, true); Trim(-0.17f, 1.02f, 2.08f, 0.10f, true); Trim(-0.705f, 2.08f, 1.26f, 0.11f, false); Trim(0.53f, 1.35f, 0.90f, 0.09f, true); Trim(1.57f, 1.35f, 0.90f, 0.09f, true); Trim(1.05f, 1.80f, 1.20f, 0.10f, false); Trim(1.05f, 0.90f, 1.24f, 0.09f, false, 0.055f); Trim(1.05f, 1.35f, 0.86f, 0.035f, true); Trim(1.05f, 1.35f, 0.98f, 0.035f, false);
            g.Box(new Vector3(1.05f, 1.35f, front + 0.012f), new Vector3(0.98f, 0.86f, 0.02f), Quaternion.identity); int knob = s.P.Count; s.Tube(new[] { new Vector3(-0.36f, 0.98f, front + 0.04f), new Vector3(-0.36f, 0.98f, front + 0.09f), new Vector3(-0.36f, 0.98f, front + 0.115f) }, new[] { 0.012f, 0.028f, 0.018f }, 10, 1, 1, true); s.Paint(knob, (p, n) => new Color(0.16f, 0.14f, 0.12f));
            // The porch, a step before it, the stove pipe, and firewood under the eave.
            for (float z = l / 2 + 0.08f; z < 3.2f; z += 0.148f) s.Board(new Vector3(0, -0.035f, z), Quaternion.identity, w + 0.25f, 0.14f, 0.035f, r, new Color(0.80f, 0.75f, 0.68f) * r.Range(0.8f, 1.05f));
            s.Board(new Vector3(0, -0.14f, 3.22f), Quaternion.LookRotation(Vector3.up, Vector3.forward), w + 0.2f, 0.18f, 0.04f, r, new Color(0.62f, 0.56f, 0.5f)); s.Board(new Vector3(-0.7f, -0.17f, 3.42f), Quaternion.identity, 1.3f, 0.3f, 0.05f, r, new Color(0.75f, 0.70f, 0.62f));
            int under = s.P.Count; s.Box(new Vector3(0, -0.62f, 0), new Vector3(w - 0.06f, 1.2f, l - 0.06f), Quaternion.identity, 0.5f); s.Paint(under, (p, n) => new Color(0.30f, 0.29f, 0.27f));
            int pipe = s.P.Count; s.Tube(new[] { new Vector3(-1.2f, h + 0.3f, -0.7f), new Vector3(-1.2f, ridge + 0.35f, -0.7f), new Vector3(-1.2f, ridge + 0.36f, -0.7f), new Vector3(-1.2f, ridge + 0.44f, -0.7f), new Vector3(-1.2f, ridge + 0.50f, -0.7f) }, new[] { 0.075f, 0.075f, 0.12f, 0.12f, 0.02f }, 14, 0.06f, 0.3f, true); s.Paint(pipe, (p, n) => new Color(0.17f, 0.15f, 0.14f));
            for (int y = 0; y < 8; y++) for (int i = 0; i < 17 - y % 2; i++)
            {
                if (y > 5 && i > 9 + y) continue; float size = r.Range(0.048f, 0.064f), z = -1.25f + y % 2 * 0.06f + i * 0.122f, at = r.Range(-0.03f, 0.03f); int first = s.Pole(new[] { new Vector3(w / 2 + 0.06f + at, 0, z), new Vector3(w / 2 + 0.44f + at, 0, z) }.Select(v => v + Vector3.up * (-0.05f + y * 0.106f + r.Range(-0.004f, 0.004f))).ToArray(), new[] { size, size * r.Range(0.9f, 1.05f) }, 8, r, 2);
                s.Paint(first, (p, n) => n.x > 0.9f ? new Color(1.45f, 1.12f, 0.72f) : new Color(0.42f, 0.33f, 0.26f));
            }
            pane = Art.Plain(new Color(0.045f, 0.055f, 0.06f), 0.05f); foreach (var (shape, m) in new[] { (s, Art.Boards()), (g, pane) }) { var o = Still("hut", shape.Make("hut", true), m, root); o.transform.SetPositionAndRotation(Hut, HutTurn); }
        }

        // ---- for the walker ----

        public static float Floor(float x, float z) => Lake.OnDock(x, z) ? Lake.DockHeight : Lake.Ground(x, z);

        /// <summary>How hard the river may push at the legs of whoever stands in it: more with a wading staff.</summary>
        public float Steady = River.Steady;

        /// <summary>Keeps somebody out of trunks, walls and deep water.</summary>
        public Vector3 Push(Vector3 from, Vector3 to, float deep)
        {
            const float body = 0.28f; var k = new Vector2Int(Mathf.FloorToInt(to.x / 4), Mathf.FloorToInt(to.z / 4));
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                if (trunks.TryGetValue(k + new Vector2Int(i, j), out var l))
                    foreach (var t in l) { float dx = to.x - t.x, dz = to.z - t.z, far = Mathf.Sqrt(dx * dx + dz * dz), min = t.y + body; if (far < min && far > 0.001f) { to.x = t.x + dx / far * min; to.z = t.z + dz / far * min; } }
            var q = Quaternion.Inverse(HutTurn) * (to - Hut); const float hw = 2.2f + body, hl = 1.8f + body;
            if (Mathf.Abs(q.x) < hw && Mathf.Abs(q.z) < hl) { if (hw - Mathf.Abs(q.x) < hl - Mathf.Abs(q.z)) q.x = Mathf.Sign(q.x) * hw; else q.z = Mathf.Sign(q.z) * hl; to = Hut + HutTurn * q; }
            if (own != null) { q = Quaternion.Inverse(OwnTurn) * (to - Own); const float ow = 1.55f + body, ol = 1.45f + body; if (Mathf.Abs(q.x) < ow && Mathf.Abs(q.z) < ol) { if (ow - Mathf.Abs(q.x) < ol - Mathf.Abs(q.z)) q.x = Mathf.Sign(q.x) * ow; else q.z = Mathf.Sign(q.z) * ol; to = Own + OwnTurn * q; } }
            if (!Lake.Walks(to.x, to.z, deep, Steady)) { if (Lake.Walks(to.x, from.z, deep, Steady)) to.z = from.z; else if (Lake.Walks(from.x, to.z, deep, Steady)) to.x = from.x; else to = from; }
            return to;
        }

        /// <summary>Leaves something out, to find out what it costs.</summary>
        /// <summary>Stones, wood and trees within so many metres of a place, that an arm or a fish could run into.</summary>
        public List<Bounds> Hard(Vector3 at, float within) { var l = new List<Bounds>(); foreach (var c in crowds) if (c.Use is "rock" or "boulder" or "outcrop" or "log" or "stump" or "branch") c.Near(at, within, l); foreach (var some in trunks.Values) foreach (var t in some) if (new Vector2(t.x - at.x, t.z - at.z).sqrMagnitude < within * within) l.Add(new Bounds(new Vector3(t.x, 1, t.z), new Vector3(2 * t.y, 2, 2 * t.y))); return l; }
        public void Without(string what) { foreach (Transform c in root) if (c.name.Contains(what)) c.gameObject.SetActive(false); crowds.RemoveAll(c => c.Use.Contains(what)); }

        /// <param name="night">How dark it is, 0 to 1.</param>
        public void Draw(Vector3 eye, float night)
        {
            foreach (var c in crowds) c.Draw(eye);
            // Somebody has left a lamp on in the hut. The packer has one in his tent, and it shines through the canvas.
            if (Water == 1) { pane.SetColor("_Glow", new Color(1, 0.55f, 0.22f) * (night * 0.42f)); if (sheet != null) sheet.SetColor("_Glow", new Color(1, 0.48f, 0.16f) * (night * 0.30f)); return; }
            pane.SetColor("_Glow", new Color(1, 0.52f, 0.18f) * (night * 30) + new Color(1.0f, 1.25f, 1.45f) * (1.1f * (1 - night)));
        }
    }
}
