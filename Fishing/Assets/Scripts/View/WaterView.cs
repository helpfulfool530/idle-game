using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using M = Fishing.Core.M;

namespace Fishing.View
{
    /// <summary>The lake's surface, its mirror picture and the rings that spread on it.</summary>
    public sealed class WaterView
    {
        /// <summary>The surface is left out of its own mirror, and so are the angler's rod and hands.</summary>
        public const int WaterLayer = 4, HandLayer = 8;

        readonly Camera eye, mirror; readonly Material water; readonly MeshFilter sheet; int of = -1; Texture2D flow, signs; readonly List<Vector4> rings = new List<Vector4>(); readonly Vector4[] sent = new Vector4[24], floats = new Vector4[4]; int floating; RenderTexture picture;

        public WaterView(Camera eye)
        {
            this.eye = eye; water = Art.Water(); var g = Landscape.Still("water", null, water, null, false); g.layer = WaterLayer; sheet = g.GetComponent<MeshFilter>(); Lay();

            var m = new GameObject("mirror"); mirror = m.AddComponent<Camera>(); mirror.depth = eye.depth - 5; mirror.cullingMask = ~((1 << WaterLayer) | (1 << HandLayer)); mirror.clearFlags = CameraClearFlags.SolidColor; mirror.backgroundColor = Color.black; mirror.allowMSAA = false;
            var more = m.AddComponent<UniversalAdditionalCameraData>(); more.renderPostProcessing = false; more.renderShadows = false; more.requiresColorOption = CameraOverrideOption.Off; more.requiresDepthOption = CameraOverrideOption.Off;
        }

        /// <summary>Lays out the surface of the water that the angler is at. A river has a picture of its current: x and y how fast the water goes, in metres a second, z how much of it wells up from below, w how deep it is.</summary>
        void Lay()
        {
            of = Core.Lake.Water; float w = Core.Lake.Runs ? 520 : 150, d = Core.Lake.Runs ? 60 : 112; var s = new Shape(); s.Quad(new Vector3(-w, 0, -d), new Vector3(w, 0, -d), new Vector3(w, 0, d), new Vector3(-w, 0, d), Vector3.up, Vector2.zero, Vector2.one); if (sheet.sharedMesh != null) Object.Destroy(sheet.sharedMesh); sheet.sharedMesh = s.Make("water");
            if (flow != null) Object.Destroy(flow); flow = null; Shader.SetGlobalVector("_FlowBox", Vector4.zero); if (!Core.Lake.Runs) return;
            const int nx = 1024, nz = 240; const float cell = 0.5f, x0 = -nx * cell / 2, z0 = -nz * cell / 2; var px = new Color[nx * nz]; flow = new Texture2D(nx, nz, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "flow" };
            System.Threading.Tasks.Parallel.For(0, nz, j =>
            {
                for (int i = 0; i < nx; i++)
                {
                    float x = x0 + (i + 0.5f) * cell, z = z0 + (j + 0.5f) * cell, deep = Core.Lake.Depth(x, z); var v = deep > 0 ? Core.River.Flow(x, z, 0) : default; px[j * nx + i] = new Color(v.X, v.Y, deep > 0 ? Boils(x, z, deep, v.Length()) : 0, deep);
                }
            });
            flow.SetPixels(px); flow.Apply(false, true); Shader.SetGlobalTexture("_Flow", flow); Shader.SetGlobalVector("_FlowBox", new Vector4(x0, z0, 1 / (nx * cell), 1 / (nz * cell))); Signs(x0, z0, nx * cell, nz * cell);
        }

        /// <summary>Where water from below wells up in slow smooth domes: where a fast shallow stream falls into a deep place, and in deep fast water.</summary>
        static float Boils(float x, float z, float deep, float fast)
        {
            var a = Core.River.Along(x); float up = Core.Lake.Depth(x - a.X * 7, z - a.Y * 7), before = Core.River.Flow(x - a.X * 7, z - a.Y * 7, 0).Length(); return Mathf.Clamp01(Mathf.Clamp01((deep - 0.9f) / 1.2f) * Mathf.Clamp01(fast / 0.5f) * (0.35f + Mathf.Clamp01((deep - up) * 0.7f) * Mathf.Clamp01(before)));
        }

        /// <summary>
        /// The second picture of the river, four times as fine: what stands still in the water that runs through it. Red and green are the slope of its standing waves, which follow from the current
        /// (a wave stands where it runs up the river as fast as the water comes down, so it is as long as speed times speed makes it); blue is how strongly two streams rub on each other, where foam gathers in lines; alpha is white water.
        /// </summary>
        void Signs(float x0, float z0, float wide, float high)
        {
            const int nx = 2048, nz = 480; float cell = wide / nx; var up = new float[nx * nz]; var seam = new float[nx * nz]; var white = new float[nx * nz]; const float g = 9.81f;
            // Along the middle of the river the waves of the fast places count on from each other, so that their crests run across the stream.
            var count = new float[nx]; var pace = new float[nx]; for (int i = 0; i < nx; i++) { float x = x0 + (i + 0.5f) * cell, most = 0.3f; for (float n = -8; n <= 8; n += 2) { var p = Core.River.At(x, n); most = Mathf.Max(most, Core.River.Flow(p.X, p.Y, 0).Length()); } pace[i] = most; count[i] = (i > 0 ? count[i - 1] : 0) + cell * Mathf.Min(9, g / (most * most)); }
            var stones = Core.River.Rocks; var tops = new float[stones.Length]; var ways = new Vector2[stones.Length]; var comes = new float[stones.Length];
            for (int k = 0; k < stones.Length; k++) { var r = stones[k]; var a = Core.River.Along(r.At.X); tops[k] = Core.Lake.Depth(r.At.X, r.At.Y); var q = r.At - a * (r.Wide * 2.5f); var v = Core.River.Flow(q.X, q.Y, 0); comes[k] = v.Length(); ways[k] = comes[k] > 0.05f ? new Vector2(v.X, v.Y).normalized : new Vector2(a.X, a.Y); }
            System.Threading.Tasks.Parallel.For(0, nz, j =>
            {
                for (int i = 0; i < nx; i++)
                {
                    float x = x0 + (i + 0.5f) * cell, z = z0 + (j + 0.5f) * cell, deep = Core.Lake.Depth(x, z); if (deep <= 0.01f) continue; int at = j * nx + i; var v = Core.River.Flow(x, z, 0); float fast = v.Length(), froude = fast * fast / (g * Mathf.Max(0.12f, deep)), off = -Core.Lake.FromShore(x, z);
                    // How fast the current changes to the side.
                    var w = fast > 0.05f ? v / fast : Core.River.Along(x); const float e = 0.7f; float rub = (Core.River.Flow(x - w.Y * e, z + w.X * e, 0) - Core.River.Flow(x + w.Y * e, z - w.X * e, 0)).Length() / (2 * e); seam[at] = Mathf.Clamp01((rub - 0.16f) / 0.55f) * Mathf.Clamp01((off - 0.5f) / 1.2f);
                    float patch = M.Fractal(x * 0.11f + 14, z * 0.16f + 50, 3), white1 = Mathf.Clamp01((froude - 0.17f) / 0.5f) * M.Smooth(0.12f, 0.42f, deep) * M.Smooth(0.36f, 0.62f, patch + 0.35f * Mathf.Clamp01(froude - 0.3f)), h = 0;
                    // Waves that stand across the stream, in groups, where it is fast for its depth.
                    h += 0.08f * M.Smooth(0.10f, 0.42f, froude) * Mathf.Clamp01(deep / 0.4f) * M.Smooth(0.40f, 0.60f, patch) * Mathf.Sin(count[i] + 2.5f * (M.Noise(x * 0.10f, z * 0.22f + 7) - 0.5f) * 3);
                    for (int k = 0; k < stones.Length; k++)
                    {
                        var r = stones[k]; float ox = x - r.At.X, oz = z - r.At.Y; if (ox * ox + oz * oz > r.Wide * r.Wide * 260) continue; float near = M.Smooth(0.9f, 0.05f, tops[k]) * Mathf.Clamp01(comes[k] / 0.7f); if (near <= 0) continue; float down = (ox * ways[k].x + oz * ways[k].y) / r.Wide, side = Mathf.Abs(ox * ways[k].y - oz * ways[k].x) / r.Wide, c = Mathf.Max(0.45f, comes[k]), wave = g / (c * c) * r.Wide, a = 0.07f * near * Mathf.Min(1.5f, c);
                        // In front of the stone the water is piled up. From its shoulders two rows of waves open like a V, and below its quiet water it runs together in a short tail of waves.
                        h += 1.3f * a * Mathf.Exp(-Mathf.Pow((down + 1.15f) / 0.35f, 2) - side * side / 1.1f);
                        if (down > -0.8f) { float arm = side - 0.95f - 0.42f * Mathf.Max(0, down); h += a * Mathf.Exp(-arm * arm / (0.18f + 0.05f * Mathf.Max(0, down))) * Mathf.Exp(-Mathf.Max(0, down) / 7) * Mathf.Cos(Mathf.Min(wave, 7) * 0.75f * (down * 0.8f + side * 0.6f)); }
                        if (down > 1.6f) h += 0.9f * a * M.Smooth(1.6f, 3.2f, down) * Mathf.Exp(-(down - 2.5f) / 5) * Mathf.Exp(-side * side / 1.2f) * Mathf.Cos(Mathf.Min(wave, 7) * down);
                        // White on its shoulders and where the water closes again.
                        float ring = Mathf.Sqrt(down * down + side * side), breaks = near * Mathf.Clamp01(c - 0.25f); white1 = Mathf.Max(white1, breaks * Mathf.Max(0.8f * Mathf.Exp(-Mathf.Pow((ring - 1.12f) / 0.16f, 2)) * M.Smooth(0.9f, -0.5f, down), 0.95f * M.Smooth(0.6f, 1.4f, down) * Mathf.Exp(-Mathf.Max(0, down - 1.3f) / 2.2f) * Mathf.Exp(-side * side / 0.9f)));
                        if (down > 0.5f) seam[at] = Mathf.Max(seam[at], breaks * 0.8f * Mathf.Exp(-Mathf.Pow((side - 0.9f) / 0.4f, 2)) * Mathf.Exp(-down / 12));
                    }
                    up[at] = h; white[at] = white1;
                }
            });
            var px = new Color32[nx * nz]; System.Threading.Tasks.Parallel.For(0, nz, j =>
            {
                for (int i = 0; i < nx; i++)
                {
                    int at = j * nx + i, l = i > 0 ? at - 1 : at, r = i < nx - 1 ? at + 1 : at, d = j > 0 ? at - nx : at, u = j < nz - 1 ? at + nx : at; float sx = (up[l] - up[r]) / (2 * cell), sz = (up[d] - up[u]) / (2 * cell);
                    px[at] = new Color(0.5f + sx, 0.5f + sz, seam[at], white[at]);
                }
            });
            if (signs != null) Object.Destroy(signs); signs = new Texture2D(nx, nz, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "signs of the current" }; signs.SetPixels32(px); signs.Apply(true, true); Shader.SetGlobalTexture("_Signs", signs);
        }

        public void Ring(Vector3 at, float strength)
        {
            if (rings.Count >= sent.Length) rings.RemoveAt(0);
            rings.Add(new Vector4(at.x, at.z, 0, strength));
        }

        /// <summary>A float stands here in this frame. Its mirror picture must not come loose from it, however the water ripples.</summary>
        public void Float(Vector3 at) { if (floating < floats.Length) floats[floating++] = new Vector4(at.x, at.z, 0, 0); }

        const int Points = 16, Ways = 4; readonly Vector4[] trail = new Vector4[Points * Ways], boxes = new Vector4[Ways]; readonly int[] trails = new int[Ways];
        /// <summary>Something swims here and draws two long waves behind it, as an otter does, or a boat. Strength 0 while it is under water. Each of four swimmers has a way of its own: 0 for animals, 1 for the angler's boat, 2 for a friend's, 3 for the fish on the hook.</summary>
        public void Wake(Vector3 at, float strength, int way = 0)
        {
            if (way < 0) return; int a = way * Points; ref int n = ref trails[way]; var now = new Vector4(at.x, at.z, 0, strength); if (n < 2 || new Vector2(trail[a].x - at.x, trail[a].y - at.z).magnitude > 4) { for (int i = 0; i < 2; i++) trail[a + i] = now; n = 2; return; }
            // The first point goes with it; every half metre one is left behind.
            trail[a] = now; if (new Vector2(trail[a + 1].x - at.x, trail[a + 1].y - at.z).magnitude < 0.5f) return; for (int i = Mathf.Min(n, Points - 1); i > 0; i--) trail[a + i] = trail[a + i - 1]; n = Mathf.Min(n + 1, Points);
        }

        readonly Vector4[] hulls = new Vector4[4], tilts = new Vector4[4]; int boats;
        /// <summary>A boat lies here in this frame, and there is no water in it.</summary>
        public void Hull(Core.Boat b) { if (boats >= hulls.Length) return; hulls[boats] = new Vector4(b.At.X, b.At.Y, b.Head, b.Heave); tilts[boats++] = new Vector4(Mathf.Sin(b.Roll), Mathf.Cos(b.Roll), Mathf.Sin(b.Pitch), Mathf.Cos(b.Pitch)); }

        void Trails(float dt)
        {
            var count = Vector4.zero;
            for (int k = 0; k < Ways; k++)
            {
                int a = k * Points; ref int n = ref trails[k]; for (int i = 1; i < n; i++) trail[a + i].z += dt; while (n > 0 && trail[a + n - 1].z > 7) n--; float most = 0; Vector2 lo = Vector2.one * 1e6f, hi = -lo; for (int i = a; i < a + n; i++) { most = Mathf.Max(most, trail[i].w); lo = Vector2.Min(lo, trail[i]); hi = Vector2.Max(hi, trail[i]); }
                var mid = (lo + hi) / 2; count[k] = most > 0.01f ? n : 0; boxes[k] = new Vector4(mid.x, mid.y, (hi.x - lo.x) / 2 + 3.6f, (hi.y - lo.y) / 2 + 3.6f);
            }
            water.SetVectorArray("_Trail", trail); water.SetVectorArray("_TrailBox", boxes); water.SetVector("_TrailCount", count); water.SetVectorArray("_Hulls", hulls); water.SetVectorArray("_Tilts", tilts); water.SetInt("_HullCount", boats); boats = 0;
        }

        /// <summary>Rings and wakes go down the river with the water they are in.</summary>
        void Drift(float dt)
        {
            Vector4 Down(Vector4 p) { var v = Core.River.Flow(p.x, p.y, 0); p.x += v.X * dt; p.y += v.Y * dt; return p; }
            for (int i = 0; i < rings.Count; i++) rings[i] = Down(rings[i]); for (int k = 0; k < Ways; k++) for (int i = 1; i < trails[k]; i++) trail[k * Points + i] = Down(trail[k * Points + i]);
        }

        public void Show(float dt)
        {
            if (of != Core.Lake.Water) Lay(); if (Core.Lake.Runs) Drift(dt); Trails(dt);
            water.SetVectorArray("_Floats", floats); water.SetInt("_FloatCount", floating); floating = 0;
            for (int i = rings.Count - 1; i >= 0; i--) { var r = rings[i]; r.z += dt; if (r.z > 5 * Mathf.Max(1, r.w)) rings.RemoveAt(i); else rings[i] = r; }
            for (int i = 0; i < rings.Count; i++) sent[i] = rings[i];
            water.SetVectorArray("_Rings", sent); water.SetInt("_RingCount", rings.Count);

            int w = Mathf.Max(64, eye.pixelWidth / 2), h = Mathf.Max(64, eye.pixelHeight / 2);
            if (picture == null || picture.width != w || picture.height != h)
            {
                if (picture != null) picture.Release();
                picture = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "mirror", wrapMode = TextureWrapMode.Clamp }; mirror.targetTexture = picture; water.SetTexture("_Mirror", picture);
            }
            // The world upside down, and left for right as well: turned over twice, its triangles still face the right way.
            var p = eye.transform.position; mirror.transform.position = new Vector3(p.x, -p.y, p.z);
            var view = eye.worldToCameraMatrix * Matrix4x4.Scale(new Vector3(1, -1, 1)); mirror.fieldOfView = eye.fieldOfView; mirror.nearClipPlane = eye.nearClipPlane; mirror.farClipPlane = eye.farClipPlane; mirror.aspect = eye.aspect;
            mirror.worldToCameraMatrix = view; mirror.ResetProjectionMatrix();
            Vector3 on = view.MultiplyPoint(new Vector3(0, 0.01f, 0)), up = view.MultiplyVector(Vector3.up).normalized; var plane = new Vector4(up.x, up.y, up.z, -Vector3.Dot(on, up));
            var flip = Matrix4x4.Scale(new Vector3(-1, 1, 1)); var plain = mirror.projectionMatrix;
            mirror.cullingMatrix = plain * view; mirror.projectionMatrix = flip * mirror.CalculateObliqueMatrix(plane);
        }
    }
}
