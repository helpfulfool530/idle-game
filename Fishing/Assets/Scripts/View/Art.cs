using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fishing.View
{
    /// <summary>Pictures and materials that are made when the game starts.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        static Kit kit;

        public static Kit Kit => kit != null ? kit : kit = Resources.Load<Kit>("Kit") ?? ScriptableObject.CreateInstance<Kit>();

        public static Shader Shader(string name) => Resources.Load<Shader>("Shaders/" + name);

        public static Texture2D Picture(string name, bool linear = false, bool around = false)
        {
            if (pictures.TryGetValue(name, out var t)) return t;
            var file = Resources.Load<TextAsset>("Art/" + name);
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
            if (file != null) t.LoadImage(file.bytes); else Debug.LogWarning("No picture called " + name);
            t.wrapMode = TextureWrapMode.Clamp; if (around) t.wrapModeU = TextureWrapMode.Repeat; t.anisoLevel = 8; t.name = name;
            if (file != null) { t.Compress(true); t.Apply(false, true); }
            return pictures[name] = t;
        }

        static Material Copy(Material made, string shader) => made != null ? new Material(made) : new Material(Shader(shader));
        public static Material Water() => Copy(Kit.Water, "Water");
        public static Material Sky() => Copy(Kit.Sky, "Sky");
        public static Material Ground() => Copy(Kit.Ground, "Ground");
        public static Material Fish() => Copy(Kit.Fish, "Fish");
        public static Material Line(Color c) { var m = Copy(Kit.Line, "Line"); m.SetColor("_Tint", c); return m; }

        public static Material Thing(Texture2D colour, Texture2D normal = null, float rough = 0.85f)
        {
            var m = Copy(Kit.Thing, "Thing"); m.enableInstancing = true;
            m.SetTexture("_MainTex", colour != null ? colour : Texture2D.whiteTexture);
            m.SetFloat("_Bump", normal != null ? 1 : 0); if (normal != null) m.SetTexture("_BumpMap", normal);
            m.SetFloat("_Rough", rough);
            return m;
        }

        public static Material Plain(Color c, float rough = 0.6f) { var m = Thing(null, null, rough); m.SetColor("_Tint", c); m.SetFloat("_Vary", 0); return m; }

        public static Material Leaf(string picture, float cut, float thin, float sway, float flutter, float fade, float round = 0)
        {
            var m = Thing(Picture(picture), null, 0.8f);
            m.SetFloat("_Cut", cut); m.SetFloat("_Thin", thin); m.SetFloat("_Sway", sway); m.SetFloat("_Flutter", flutter); m.SetFloat("_Fade", fade); m.SetFloat("_Round", round);
            m.SetFloat("_Cull", (float)CullMode.Off); m.SetFloat("_Vary", 0.35f);
            return m;
        }

        public static Material Mountain(Texture2D colour, Texture2D slopes) { var m = new Material(Shader("Mountain")); m.SetTexture("_MainTex", colour); m.SetTexture("_Slopes", slopes); return m; }

        /// <summary>Pictures of whole plants that stand in for the plants from so many metres on.</summary>
        public static Material Pictures(string sheet, float from, float low = 0) { var m = new Material(Shader("Tree")); m.SetTexture("_MainTex", Picture(sheet)); m.SetFloat("_From", from); m.SetFloat("_Low", low); return m; }

        /// <summary>Old grey boards, sixteen side by side with their grain upward, each a little over two metres long: Tools/art/boards.py.</summary>
        public static Material Boards(float rough = 0.88f)
        {
            var colour = Picture("boards"); var normal = Picture("boards_normal", true); colour.wrapMode = normal.wrapMode = TextureWrapMode.Repeat;
            var m = Thing(colour, normal, rough); m.SetFloat("_Paint", 1); m.SetFloat("_Vary", 0); return m;
        }

        /// <summary>Waxed cotton: a tile of about four centimetres of twill, with thicker and thinner threads.</summary>
        public static Material Cloth(Color dye)
        {
            const int n = 256; var h = new float[n * n]; var c = new Color[n * n]; var b = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float rib = 0.5f + 0.5f * Mathf.Sin((x + y) * Mathf.PI * 2 * 24 / n), thread = 0.5f + 0.5f * Mathf.Sin((x - y * 2) * Mathf.PI * 2 * 16 / n), rough = Tile(x, y, n, 32, 2, 7) / 255f, wide = Tile(x, y, n, 4, 3, 9) / 255f; h[y * n + x] = rib * 0.7f + rib * thread * 0.35f + rough * 0.5f; float k = 0.62f + 0.36f * rib + 0.28f * (rough - 0.5f) + 0.22f * (wide - 0.5f); c[y * n + x] = new Color(dye.r * k, dye.g * k, dye.b * k, 1); }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n], dy = h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x]; var v = new Vector3(-dx * 0.55f, -dy * 0.55f, 1).normalized; b[y * n + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1); }
            Texture2D Of(Color[] px, bool linear) { var t = new Texture2D(n, n, TextureFormat.RGBA32, true, linear) { name = "cloth", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; t.SetPixels(px); t.Apply(true, true); return t; }
            var m = Thing(Of(c, false), Of(b, true), 0.80f); m.SetFloat("_Paint", 1); m.SetFloat("_Vary", 0); return m;
        }

        /// <summary>The cube out of which clouds are made, from Tools/art/clouds.py.</summary>
        public static Texture3D Cloud()
        {
            const int n = 64; var t = new Texture3D(n, n, n, TextureFormat.RG16, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "Cloud" }; var f = Resources.Load<TextAsset>("Art/clouds"); if (f != null) t.SetPixelData(f.bytes, 0); t.Apply(false, true); return t;
        }

        /// <summary>Tiling noise of four kinds, for clouds, gusts and patches.</summary>
        public static Texture2D Noise()
        {
            const int n = 256; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                px[y * n + x] = new Color32(Tile(x, y, n, 4, 5, 0), Tile(x, y, n, 6, 5, 40), Tile(x, y, n, 9, 4, 80), Tile(x, y, n, 16, 3, 120));
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, name = "Noise" };
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        static byte Tile(int x, int y, int n, int cells, int octaves, int seed)
        {
            float sum = 0, amp = 0.5f, all = 0;
            for (int o = 0; o < octaves; o++)
            {
                float fx = x * (float)cells / n, fy = y * (float)cells / n; int xi = (int)fx, yi = (int)fy; fx -= xi; fy -= yi;
                fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                float a = Dot(xi, yi, cells, seed + o), b = Dot(xi + 1, yi, cells, seed + o), c = Dot(xi, yi + 1, cells, seed + o), d = Dot(xi + 1, yi + 1, cells, seed + o);
                sum += amp * Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy); all += amp; amp *= 0.5f; cells *= 2;
            }
            return (byte)Mathf.Clamp(255 * ((sum / all - 0.5f) * 1.5f + 0.5f), 0, 255);
        }

        static float Dot(int x, int y, int cells, int seed)
        {
            unchecked
            {
                uint h = (uint)(x % cells) * 374761393u + (uint)(y % cells) * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        /// <summary>A tiling patch of water: its slopes in red and green, its height in alpha.</summary>
        public static Texture2D Waves()
        {
            const int n = 256; var r = new Core.Rand(12); var height = new float[n * n]; var px = new Color[n * n];
            for (int k = 0; k < 46; k++)
            {
                // Whole numbers of waves to a tile, so that its edges meet.
                float len = r.Range(1.5f, 13), dir = r.Range(-1.15f, 1.15f); int kx = Mathf.RoundToInt(len * Mathf.Cos(dir)), ky = Mathf.RoundToInt(len * Mathf.Sin(dir));
                if (kx == 0 && ky == 0) continue;
                float amp = 1 / Mathf.Pow(kx * kx + ky * ky, 0.55f), ph = r.Range(0, 6.283f), w = 2 * Mathf.PI / n;
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) height[y * n + x] += amp * (1 - 2 * Mathf.Abs(Mathf.Sin((kx * x + ky * y) * w * 0.5f + ph)) * 0.8f + 0.2f * Mathf.Sin((kx * x + ky * y) * w + ph));
            }
            float lo = float.MaxValue, hi = float.MinValue; foreach (var h in height) { lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = height[y * n + (x + 1) % n] - height[y * n + (x + n - 1) % n], dy = height[(y + 1) % n * n + x] - height[(y + n - 1) % n * n + x];
                px[y * n + x] = new Color(Mathf.Clamp01(0.5f - dx * 1.3f), Mathf.Clamp01(0.5f - dy * 1.3f), 0, (height[y * n + x] - lo) / (hi - lo));
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, name = "Waves" };
            t.SetPixels(px); t.Apply(true, true); return t;
        }
    }

    /// <summary>Gathers triangles into a mesh.</summary>
    public sealed class Shape
    {
        public readonly List<Vector3> P = new List<Vector3>(); public readonly List<Vector3> N = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> T = new List<int>(); public readonly List<Color> C = new List<Color>();

        public int Point(Vector3 p, Vector3 n, Vector2 u) { P.Add(p); N.Add(n); U.Add(u); return P.Count - 1; }
        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 u0, Vector2 u1)
        {
            int i = Point(a, n, new Vector2(u0.x, u0.y)); Point(b, n, new Vector2(u1.x, u0.y)); Point(c, n, new Vector2(u1.x, u1.y)); Point(d, n, new Vector2(u0.x, u1.y));
            Tri(i, i + 2, i + 1); Tri(i, i + 3, i + 2);
        }

        public void Box(Vector3 mid, Vector3 size, Quaternion turn, float tile = 1)
        {
            var h = size / 2;
            void Face(Vector3 n, Vector3 u, Vector3 v, float su, float sv)
            {
                Vector3 c = Vector3.Scale(n, h), du = Vector3.Scale(u, h), dv = Vector3.Scale(v, h);
                Quad(mid + turn * (c - du - dv), mid + turn * (c + du - dv), mid + turn * (c + du + dv), mid + turn * (c - du + dv), turn * n, Vector2.zero, new Vector2(su, sv) * tile);
            }
            Face(Vector3.up, Vector3.right, Vector3.forward, size.x, size.z); Face(Vector3.down, Vector3.left, Vector3.forward, size.x, size.z);
            Face(Vector3.forward, Vector3.left, Vector3.up, size.x, size.y); Face(Vector3.back, Vector3.right, Vector3.up, size.x, size.y);
            Face(Vector3.right, Vector3.forward, Vector3.up, size.z, size.y); Face(Vector3.left, Vector3.back, Vector3.up, size.z, size.y);
        }

        /// <summary>
        /// One sawn board: x along it, y out of its face, z across. Its edges are broken, it is a little warped, and its ends
        /// are darker. It wears one of the sixteen boards of Art.Boards.
        /// </summary>
        /// <param name="plain">Only its two ends, for boards that are small or far.</param>
        public void Board(Vector3 mid, Quaternion turn, float len, float wide, float thick, Core.Rand r, Color paint, bool plain = false, float warp = 0.003f)
        {
            const int strips = 16; const float metres = 2.15f;
            float b = Mathf.Min(0.005f, thick * 0.25f), u0 = (r.Pick(strips) + 0.06f) / strips, du = 0.88f / strips, v0 = r.Next(), l = len / 2, w = wide / 2, t = thick / 2, ph = r.Range(0, 6), twist = r.Range(-warp, warp), end = Mathf.Min(0.10f, l * 0.5f);
            var z = new[] { -w, -w, -w + b, w - b, w, w }; var y = new[] { -t, t - b, t, t, t - b, -t };
            var x = plain ? new[] { -l, l } : new[] { -l, -l + end * 0.25f, -l + end, -l * 0.33f, l * 0.33f, l - end, l - end * 0.25f, l }; var dark = plain ? new[] { 1f, 0.8f } : new[] { 0.62f, 0.80f, 1, 1, 1, 1, 0.80f, 0.62f };
            Vector3 At(int i, int k) => mid + turn * new Vector3(x[i], y[k] + warp * Mathf.Sin(ph + x[i] * 2.1f) + twist * x[i] / l * z[k] / w, z[k]);
            for (int k = 0; k < 5; k++)
            {
                bool edge = k == 0 || k == 4; var n = turn * new Vector3(0, z[k + 1] - z[k], y[k] - y[k + 1]).normalized; float side = edge ? 0.7f : k == 2 ? 1 : 0.9f; int first = P.Count;
                for (int i = 0; i < x.Length; i++) for (int e = 0; e < 2; e++)
                {
                    float across = edge ? Mathf.Clamp01((y[k + e] + t) / wide) : Mathf.InverseLerp(-w, w, z[k + e]);
                    Point(At(i, k + e), n, new Vector2(u0 + du * across, v0 + x[i] / metres)); var c = paint * (dark[i] * side); c.a = 1; C.Add(c);
                }
                for (int i = 0; i + 1 < x.Length; i++) { int a = first + i * 2; Tri(a, a + 1, a + 2); Tri(a + 1, a + 3, a + 2); }
            }
            foreach (int e in new[] { 0, x.Length - 1 })
            {
                int first = P.Count; var n = turn * new Vector3(e == 0 ? -1 : 1, 0, 0); for (int k = 0; k < 6; k++) { Point(At(e, k), n, new Vector2(u0 + du * (0.5f + z[k] / wide), v0 + y[k] / metres)); var c = paint * 0.42f; c.a = 1; C.Add(c); }
                for (int k = 1; k < 5; k++) if (e == 0) Tri(first, first + k + 1, first + k); else Tri(first, first + k, first + k + 1);
            }
        }

        /// <summary>Gives all points since the first the colour that belongs to their place.</summary>
        public void Paint(int first, System.Func<Vector3, Vector3, Color> colour) { while (C.Count < P.Count) C.Add(Color.white); for (int i = first; i < P.Count; i++) { var c = colour(P[i], N[i]); c.a = 1; C[i] = c; } }

        /// <summary>A round piece of wood that wears a few of the boards of Art.Boards around it.</summary>
        public int Pole(IList<Vector3> path, IList<float> radius, int sides, Core.Rand r, int strips = 3)
        {
            int first = P.Count; Tube(path, radius, sides, strips / 16f, 1 / 2.15f, true); var shift = new Vector2(r.Pick(16) / 16f, r.Next()); for (int i = first; i < U.Count; i++) U[i] += shift; return first;
        }

        /// <summary>A tube through points, each with its own thickness.</summary>
        public void Tube(IList<Vector3> path, IList<float> radius, int sides, float tileAround = 1, float tileAlong = 1, bool caps = false)
        {
            int first = P.Count; float along = 0; Vector3 u = Vector3.zero;
            for (int i = 0; i < path.Count; i++)
            {
                var dir = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0) u = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                u = (u - dir * Vector3.Dot(u, dir)).normalized; var v = Vector3.Cross(dir, u);
                if (i > 0) along += Vector3.Distance(path[i], path[i - 1]);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides; var n = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Point(path[i] + n * radius[i], n, new Vector2(s * tileAround / sides, along * tileAlong));
                }
            }
            int w = sides + 1;
            for (int i = 0; i + 1 < path.Count; i++) for (int s = 0; s < sides; s++) { int a = first + i * w + s; Tri(a, a + 1, a + w); Tri(a + 1, a + w + 1, a + w); }
            if (!caps) return;
            foreach (int end in new[] { 0, path.Count - 1 })
            {
                var n = (end == 0 ? path[0] - path[1] : path[end] - path[end - 1]).normalized; int m = Point(path[end], n, new Vector2(0.5f, 0.5f));
                for (int s = 0; s <= sides; s++) Point(P[first + end * w + s], n, new Vector2(0.5f + 0.5f * Mathf.Cos(s * 6.283f / sides), 0.5f + 0.5f * Mathf.Sin(s * 6.283f / sides)));
                for (int s = 0; s < sides; s++) if (end == 0) Tri(m, m + s + 2, m + s + 1); else Tri(m, m + s + 1, m + s + 2);
            }
        }

        public Mesh Make(string name, bool tangents = false)
        {
            var m = new Mesh { name = name, indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds(); if (C.Count == P.Count) m.SetColors(C); if (tangents) m.RecalculateTangents();
            return m;
        }
    }
}
