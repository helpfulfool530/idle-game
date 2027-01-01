using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>Trees, reeds and other plants that the game makes itself, from the painted leaves in Resources/Art.</summary>
    public static class Grow
    {
        /// <summary>A conifer in three levels, from near to far. The first submesh is wood, the second needles.</summary>
        public static Prop Conifer(string id, int seed, float tall, string bough, Color tint)
        {
            var meshes = new Mesh[3];
            for (int level = 0; level < 3; level++) meshes[level] = ConiferMesh(seed, tall, level);
            var wood = Art.Thing(Art.Kit.Bark, Art.Kit.BarkNormal, 0.95f); if (Art.Kit.Bark == null) wood.SetColor("_Tint", new Color(0.30f, 0.23f, 0.17f));
            wood.SetFloat("_Sway", 0.0006f);
            var needles = Art.Leaf(bough, 0.35f, 0.5f, 0.0006f, 0.012f, 0, 0.75f); needles.SetColor("_Tint", tint);
            return new Prop { Id = id, Use = "fir", Meshes = meshes, Materials = new[] { wood, needles }, Size = meshes[0].bounds.size };
        }

        /// <summary>A western red cedar: a trunk that is broad at its foot, and boughs that hang down and turn up again at their ends, almost to the ground.</summary>
        public static Prop Cedar(string id, int seed, float tall)
        {
            var meshes = new Mesh[3]; for (int level = 0; level < 3; level++) meshes[level] = ConiferMesh(seed, tall, level, true);
            var wood = Art.Thing(Art.Kit.Bark, Art.Kit.BarkNormal, 0.95f); wood.SetColor("_Tint", Art.Kit.Bark == null ? new Color(0.34f, 0.22f, 0.15f) : new Color(1.22f, 0.90f, 0.72f)); wood.SetFloat("_Sway", 0.0005f);
            var needles = Art.Leaf("bough_cedar", 0.48f, 0.5f, 0.0005f, 0.014f, 0, 0.75f); needles.SetColor("_Tint", new Color(0.74f, 0.86f, 0.84f)); return new Prop { Id = id, Use = "fir", Meshes = meshes, Materials = new[] { wood, needles }, Size = meshes[0].bounds.size };
        }

        static Mesh ConiferMesh(int seed, float tall, int level, bool cedar = false)
        {
            var r = new Rand((ulong)seed); var wood = new Shape(); var leaf = new Shape();
            float girth = tall * (cedar ? 0.019f : 0.0135f); var path = new List<Vector3>(); var radius = new List<float>();
            int rings = level == 0 ? 12 : level == 1 ? 5 : 3;
            for (int i = 0; i <= rings; i++) { float t = i / (float)rings; path.Add(new Vector3(0, t * tall, 0)); radius.Add(Mathf.Lerp(girth, 0.01f, Mathf.Pow(t, 0.8f)) * (i == 0 ? cedar ? 1.7f : 1.35f : 1)); }
            wood.Tube(path, radius, level == 0 ? 10 : level == 1 ? 6 : 3, 2, 0.7f);
            float bare = cedar ? r.Range(0.05f, 0.10f) : r.Range(0.12f, 0.24f), spread = tall * r.Range(0.17f, 0.21f), turn = r.Range(0, 6);
            int whorls = Mathf.RoundToInt(tall * (level == 0 ? 2.1f : level == 1 ? 1.25f : 0.62f));
            for (int w = 0; w < whorls; w++)
            {
                float t = bare + (1 - bare) * Mathf.Pow((w + 0.5f) / whorls, 0.9f), left = 1 - (t - bare) / (1 - bare);
                float reach = spread * (0.10f + 0.90f * Mathf.Pow(left, 0.78f)) * (left > 0.93f ? 0.8f : 1);
                int n = level == 0 ? 6 : level == 1 ? 5 : 4;
                for (int b = 0; b < n; b++)
                {
                    turn += 2.399f + r.Range(-0.3f, 0.3f); float len = reach * r.Range(0.72f, 1.12f); if (r.Next() < 0.07f) continue;
                    var outward = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)); var side = new Vector3(-outward.z, 0, outward.x);
                    var root = new Vector3(0, t * tall + r.Range(-0.12f, 0.12f) * tall / whorls * 2, 0);
                    float rise = Mathf.Lerp(-0.18f, 0.55f, 1 - left) + r.Range(-0.08f, 0.08f), wide = len * (level == 2 ? 0.62f : 0.48f), roll = r.Range(-0.35f, 0.35f);
                    var across = (side + Vector3.up * roll).normalized;
                    int parts = level == 0 ? 3 : level == 1 ? 2 : 1; Vector3 At(float s) => root + outward * (len * s) + Vector3.up * (len * (cedar ? (0.10f - 0.95f * left) * s + 0.55f * left * s * s : rise * s - 0.42f * s * s * left - 0.05f * s));
                    if (cedar)
                    {
                        // From its branches the flat sprays hang like curtains, to both sides, shorter toward the tip.
                        int hung = level == 0 ? 4 : 2, long_ = level == 0 ? 4 : 2; float drop = Mathf.Clamp(len * r.Range(0.34f, 0.46f), 0.5f, 1.9f) * (level == 2 ? 1.5f : 1);
                        for (int q = 0; q < hung; q++)
                        {
                            float lean_ = (q % 2 == 0 ? 1 : -1) * (hung == 2 ? r.Range(0.4f, 0.8f) : q < 2 ? r.Range(0.15f, 0.45f) : r.Range(0.9f, 1.25f)), swing = r.Range(-0.12f, 0.12f), from = r.Range(0.02f, 0.12f), slide = r.Range(0, 0.3f); bool turned = r.Next() < 0.5f; var down = (side * Mathf.Sin(lean_) + Vector3.down * Mathf.Cos(lean_) + outward * 0.18f).normalized; var face = (Vector3.Cross(down, outward) * -Mathf.Sign(lean_) + Vector3.up * 0.8f + outward * 0.4f).normalized; int f0 = leaf.P.Count;
                            for (int e = 0; e <= long_; e++) { float u = e / (float)long_, s = Mathf.Lerp(from, 1.06f, u), high = drop * (0.55f + 0.9f * u - 1.05f * u * u) * (q < 2 ? 1 : 0.8f), across_ = turned ? 1 - u * (1 - slide) : u * (1 - slide); var top = At(s) + side * (swing * len * u); leaf.Point(top, face, new Vector2(across_, 0.97f)); leaf.Point(top + down * high, face, new Vector2(across_, 0.02f)); }
                            for (int e = 0; e < long_; e++) { int a = f0 + e * 2; leaf.Tri(a, a + 1, a + 2); leaf.Tri(a + 1, a + 3, a + 2); }
                        }
                        if (level == 0) wood.Tube(new[] { root, At(0.4f), At(0.85f) }, new[] { girth * 0.13f * left + 0.006f, girth * 0.08f * left + 0.004f, 0.003f }, 3); continue;
                    }
                    // A bough is a strip that droops, and hangs a little on both sides like a roof.
                    int first = leaf.P.Count;
                    for (int s = 0; s <= parts; s++)
                        for (int k = -1; k <= 1; k++)
                        {
                            float u = s / (float)parts; var p = At(u) + across * (k * wide) - Vector3.up * (Mathf.Abs(k) * wide * 0.32f);
                            leaf.Point(p, (Vector3.up * 0.8f + outward * (0.4f + u) + across * k * 0.4f).normalized, new Vector2(u, 0.5f + k * 0.5f));
                        }
                    for (int s = 0; s < parts; s++) for (int k = 0; k < 2; k++) { int a = first + s * 3 + k; leaf.Tri(a, a + 1, a + 3); leaf.Tri(a + 1, a + 4, a + 3); }
                    if (level == 0 && left > 0.15f) wood.Tube(new[] { root, At(0.35f), At(0.75f) }, new[] { girth * 0.16f * left + 0.006f, girth * 0.1f * left + 0.004f, 0.003f }, 3);
                }
            }
            return Join("conifer" + level, wood, leaf);
        }

        /// <summary>One mesh of several shapes, each a submesh of its own.</summary>
        public static Mesh Join(string name, params Shape[] shapes)
        {
            var all = new Shape(); var parts = new List<int[]>();
            foreach (var s in shapes)
            {
                int b = all.P.Count; all.P.AddRange(s.P); all.N.AddRange(s.N); all.U.AddRange(s.U);
                var t = new int[s.T.Count]; for (int i = 0; i < t.Length; i++) t[i] = s.T[i] + b; parts.Add(t);
            }
            var m = new Mesh { name = name, indexFormat = all.P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, subMeshCount = parts.Count };
            m.SetVertices(all.P); m.SetNormals(all.N); m.SetUVs(0, all.U); for (int i = 0; i < parts.Count; i++) m.SetTriangles(parts[i], i);
            m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        /// <summary>Upright pictures that cross each other: reeds, water weed, tufts of grass.</summary>
        public static Prop Crossed(string id, string use, string picture, float wide, float tall, int cards, float cut, float sway, float flutter, float fade)
        {
            var s = new Shape();
            for (int i = 0; i < cards; i++)
            {
                float a = Mathf.PI * (i + 0.15f) / cards; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * wide / 2; var shift = new Vector3(-u.z, 0, u.x) * (0.25f * ((i % 3) - 1));
                int first = s.P.Count;
                for (int y = 0; y <= 3; y++) { float t = y / 3f; s.Point(shift - u + Vector3.up * t * tall, Vector3.up, new Vector2(0.01f, t * 0.98f + 0.01f)); s.Point(shift + u + Vector3.up * t * tall, Vector3.up, new Vector2(0.99f, t * 0.98f + 0.01f)); }
                for (int y = 0; y < 3; y++) { int b = first + y * 2; s.Tri(b, b + 2, b + 1); s.Tri(b + 1, b + 2, b + 3); }
            }
            var m = s.Make(id, true);
            return new Prop { Id = id, Use = use, Meshes = new[] { m }, Materials = new[] { Art.Leaf(picture, cut, 0.6f, sway, flutter, fade) }, Size = m.bounds.size };
        }

        /// <summary>
        /// A shrub out of one picture of it: upright cards that cross each other, and shorter ones that lean outward, so that
        /// it has a body from above as well. It gives way to its picture alone (Stand) after so many metres.
        /// </summary>
        public static Prop Shrub(Sheet sheet, Sheet.Plant plant, float until)
        {
            var s = new Shape(); float wide = plant.aspect; const int upright = 3, leaning = 5;
            void Card(Vector3 foot, Vector3 across, Vector3 up, float w, float h, float u0, float u1, float v1)
            {
                int first = s.P.Count; const int rows = 3;
                for (int y = 0; y <= rows; y++) for (int x = 0; x < 2; x++) { float t = y / (float)rows; var p = foot + across * ((x - 0.5f) * w) + up * (t * h); s.Point(p, (new Vector3(p.x, 0, p.z) + Vector3.up * 0.8f).normalized, new Vector2(plant.x + plant.w * Mathf.Lerp(u0, u1, x), plant.y + plant.h * t * v1)); }
                for (int y = 0; y < rows; y++) { int b = first + y * 2; s.Tri(b, b + 2, b + 1); s.Tri(b + 1, b + 2, b + 3); }
            }
            for (int i = 0; i < upright; i++) { float a = Mathf.PI * (i + 0.2f) / upright; var across = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Card(Vector3.Cross(across, Vector3.up) * (0.06f * (i - 1)), across, Vector3.up, wide, 1, i % 2, 1 - i % 2, 1); }
            for (int i = 0; i < leaning; i++)
            {
                float a = Mathf.PI * 2 * (i + 0.5f) / leaning, lean = 0.75f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var across = new Vector3(-o.z, 0, o.x);
                Card(o * 0.04f, across, (Vector3.up * Mathf.Cos(lean) + o * Mathf.Sin(lean)).normalized, wide * 0.62f, 0.82f, i % 2 == 0 ? 0.19f : 0.81f, i % 2 == 0 ? 0.81f : 0.19f, 1);
            }
            var m = s.Make(plant.name, true); var leaf = Art.Leaf(sheet.Name, 0.42f, 0.26f, 0.05f, 0.004f, 0, 0.55f); leaf.SetFloat("_Far", until); leaf.SetFloat("_Fuller", 0.12f);
            return new Prop { Id = plant.name, Use = plant.use, Meshes = new[] { m }, Materials = new[] { leaf }, Size = m.bounds.size };
        }

        /// <summary>A trunk that has lain in the lake for years: bleached, cracked, with stubs of boughs and what is left of its root. It lies along x and is one metre long at size 1.</summary>
        public static Prop Driftwood(int seed, float girth, bool root, Color? tint = null)
        {
            var s = new Shape(); var r = new Rand((ulong)seed); const int n = 14; var path = new Vector3[n + 1]; var radius = new float[n + 1]; float bend = r.Range(-0.05f, 0.05f), ph = r.Range(0, 6);
            for (int i = 0; i <= n; i++) { float t = i / (float)n; path[i] = new Vector3(t - 0.5f, girth * 0.75f + 0.03f * Mathf.Sin(t * 5 + ph) * (1 - t), bend * Mathf.Sin(t * 3.1f + ph)); radius[i] = girth * Mathf.Lerp(1, 0.42f, t) * r.Range(0.93f, 1.07f) * (root && i < 3 ? 1.45f - 0.15f * i : 1); }
            radius[n] *= 0.55f; s.Pole(path, radius, 12, r, 5);
            for (int i = 0; i < 5; i++) { int k = 3 + r.Pick(n - 4); float a = r.Range(-0.5f, 3.6f), l = girth * r.Range(0.8f, 3.2f); var o = new Vector3(r.Range(0.1f, 0.7f), Mathf.Sin(a), Mathf.Cos(a)).normalized; s.Pole(new[] { path[k], path[k] + o * (radius[k] + l * 0.6f), path[k] + o * (radius[k] + l) + Vector3.up * girth * 0.2f }, new[] { radius[k] * 0.5f, radius[k] * 0.32f, radius[k] * 0.14f }, 6, r, 2); }
            if (root) for (int i = 0; i < 8; i++) { float a = i * 0.785f + r.Range(-0.3f, 0.3f), l = girth * r.Range(1.6f, 3.2f); var o = new Vector3(-0.35f, Mathf.Sin(a), Mathf.Cos(a)).normalized; var p = path[0] + Vector3.right * 0.02f; s.Pole(new[] { p, p + o * l * 0.6f, p + o * l + new Vector3(-0.3f, r.Range(-0.3f, 0.5f), 0) * girth }, new[] { girth * 0.62f, girth * 0.32f, girth * 0.07f }, 6, r, 2); }
            s.Paint(0, (p, nn) => new Color(0.86f, 0.84f, 0.80f) * Mathf.Lerp(0.55f, 1, M.Smooth(0, girth * 0.9f, p.y)));
            var m = s.Make("driftwood", true); var grey = Art.Boards(0.82f); if (tint is Color t2) grey.SetColor("_Tint", t2); return new Prop { Id = "driftwood" + seed, Use = "driftwood", Meshes = new[] { m }, Materials = new[] { grey }, Size = m.bounds.size };
        }

        /// <summary>A tree that fell long ago: bark, moss on what faces up. It lies along x and is one metre long at size 1.</summary>
        public static Prop Fallen(int seed, float girth)
        {
            var s = new Shape(); var r = new Rand((ulong)seed); const int n = 12; var path = new Vector3[n + 1]; var radius = new float[n + 1]; float ph = r.Range(0, 6);
            for (int i = 0; i <= n; i++) { float t = i / (float)n; path[i] = new Vector3(t - 0.5f, girth * 0.55f, 0.008f * Mathf.Sin(t * 4 + ph)); radius[i] = girth * Mathf.Lerp(1, 0.6f, t) * r.Range(0.95f, 1.05f); }
            s.Tube(path, radius, 14, 2, 6, true);
            for (int i = 0; i < 7; i++) { int k = 2 + r.Pick(n - 3); float a = r.Range(0.2f, 2.9f), l = girth * r.Range(1, 4); var o = new Vector3(0.3f, Mathf.Sin(a), Mathf.Cos(a)).normalized; s.Tube(new[] { path[k], path[k] + o * (radius[k] + l) }, new[] { girth * 0.16f, girth * 0.05f }, 5, 1, 4, true); }
            s.Paint(0, (p, nn) => { float moss = M.Smooth(0.15f, 0.75f, nn.y + 0.7f * (M.Fractal(p.x * 14 + seed, p.z * 40 + nn.x * 3 + 9, 3) - 0.5f)); return Color.Lerp(new Color(0.75f, 0.70f, 0.66f), new Color(0.85f, 1.35f, 0.32f), moss); });
            var bark = Art.Thing(Art.Kit.Bark, Art.Kit.BarkNormal, 0.95f); if (Art.Kit.Bark == null) bark.SetColor("_Tint", new Color(0.30f, 0.23f, 0.17f)); bark.SetFloat("_Paint", 1); bark.SetFloat("_Vary", 0.3f);
            var m = s.Make("fallen", true); return new Prop { Id = "fallen" + seed, Use = "fallen", Meshes = new[] { m }, Materials = new[] { bark }, Size = m.bounds.size };
        }

        /// <summary>Fronds that arch out from one root.</summary>
        public static Prop Fern()
        {
            var s = new Shape(); var r = new Rand(21);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 0.5712f * 2 + r.Range(-0.2f, 0.2f), len = r.Range(0.55f, 0.85f), wide = len * 0.23f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-o.z, 0, o.x);
                int first = s.P.Count;
                for (int k = 0; k <= 4; k++)
                {
                    float t = k / 4f; var p = o * (len * (0.12f + 0.8f * t)) + Vector3.up * (len * (1.05f * t - 0.95f * t * t));
                    var n = (Vector3.up + o * (t - 0.6f)).normalized;
                    s.Point(p - side * wide, n, new Vector2(0, t)); s.Point(p, n, new Vector2(0.5f, t)); s.Point(p + side * wide, n, new Vector2(1, t));
                }
                for (int k = 0; k < 4; k++) for (int q = 0; q < 2; q++) { int b = first + k * 3 + q; s.Tri(b, b + 3, b + 1); s.Tri(b + 1, b + 3, b + 4); }
            }
            var m = s.Make("fern", true);
            return new Prop { Id = "fern", Use = "fern", Meshes = new[] { m }, Materials = new[] { Art.Leaf("fern", 0.4f, 0.7f, 0.15f, 0.008f, 55) }, Size = m.bounds.size };
        }

        public static Prop LilyPad()
        {
            var s = new Shape(); s.Quad(new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f), Vector3.up, Vector2.zero, Vector2.one);
            return new Prop { Id = "lily", Use = "lily", Meshes = new[] { s.Make("lily", true) }, Materials = new[] { Art.Leaf("lily", 0.5f, 0.3f, 0, 0, 0) }, Size = Vector3.one };
        }

        /// <summary>A lump of rock, for when no scanned ones are there.</summary>
        public static Prop Rock(int seed)
        {
            var s = new Shape(); const int w = 20, h = 12;
            for (int y = 0; y <= h; y++) for (int x = 0; x <= w; x++)
            {
                float a = x * Mathf.PI * 2 / w, b = y * Mathf.PI / h; var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                float k = 0.6f + 0.55f * M.Fractal(d.x * 1.4f + seed * 9.1f + 20, d.y * 1.4f + d.z * 1.7f + 20, 3); s.Point(Vector3.Scale(d * k, new Vector3(1, 0.7f, 0.85f)), d, new Vector2(x * 3f / w, y * 2f / h));
            }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * (w + 1) + x; s.Tri(i, i + w + 1, i + 1); s.Tri(i + 1, i + w + 1, i + w + 2); }
            var m = s.Make("rock"); m.RecalculateNormals(); m.RecalculateTangents();
            var mat = Art.Thing(Art.Kit.Rock, Art.Kit.RockNormal, 0.9f); if (Art.Kit.Rock == null) mat.SetColor("_Tint", new Color(0.33f, 0.33f, 0.31f));
            return new Prop { Id = "rock" + seed, Use = "rock", Meshes = new[] { m }, Materials = new[] { mat }, Size = m.bounds.size };
        }
    }
}
