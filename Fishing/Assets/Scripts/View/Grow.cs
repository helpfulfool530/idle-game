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

        static Mesh ConiferMesh(int seed, float tall, int level)
        {
            var r = new Rand((ulong)seed); var wood = new Shape(); var leaf = new Shape();
            float girth = tall * 0.0135f; var path = new List<Vector3>(); var radius = new List<float>();
            int rings = level == 0 ? 12 : level == 1 ? 5 : 3;
            for (int i = 0; i <= rings; i++) { float t = i / (float)rings; path.Add(new Vector3(0, t * tall, 0)); radius.Add(Mathf.Lerp(girth, 0.01f, Mathf.Pow(t, 0.8f)) * (i == 0 ? 1.35f : 1)); }
            wood.Tube(path, radius, level == 0 ? 10 : level == 1 ? 6 : 3, 2, 0.7f);
            float bare = r.Range(0.12f, 0.24f), spread = tall * r.Range(0.17f, 0.21f), turn = r.Range(0, 6);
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
                    int parts = level == 0 ? 3 : level == 1 ? 2 : 1; Vector3 At(float s) => root + outward * (len * s) + Vector3.up * (len * (rise * s - 0.42f * s * s * left - 0.05f * s));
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
