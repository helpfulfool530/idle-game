using System;
using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>Makes the bodies of the fish, one shape and one painted skin for each kind.</summary>
    public static class FishMaker
    {
        /// <summary>How a kind is built and coloured. Depth and width are shares of the length.</summary>
        sealed class Look { public float Deep, Wide, Nose = 0.5f, Dorsal = 0.5f, DorsalTall = 0.1f, Fork = 0.5f; public Color Back, Flank, Belly, Fin; public string Marks; }

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>
        {
            ["shiner"] = new Look { Deep = 0.25f, Wide = 0.11f, Back = C(0.25f, 0.29f, 0.24f), Flank = C(0.72f, 0.74f, 0.72f), Belly = C(0.88f, 0.88f, 0.86f), Fin = C(0.6f, 0.58f, 0.45f), Marks = "red band", Fork = 0.9f },
            ["bluegill"] = new Look { Deep = 0.45f, Wide = 0.15f, Nose = 0.35f, Dorsal = 0.52f, DorsalTall = 0.13f, Fork = 0.3f, Back = C(0.20f, 0.25f, 0.14f), Flank = C(0.40f, 0.42f, 0.27f), Belly = C(0.80f, 0.50f, 0.20f), Fin = C(0.28f, 0.29f, 0.18f), Marks = "soft bars, ear" },
            ["perch"] = new Look { Deep = 0.27f, Wide = 0.15f, Dorsal = 0.56f, DorsalTall = 0.13f, Fork = 0.5f, Back = C(0.25f, 0.29f, 0.10f), Flank = C(0.72f, 0.66f, 0.24f), Belly = C(0.90f, 0.87f, 0.72f), Fin = C(0.80f, 0.40f, 0.12f), Marks = "bars" },
            ["crappie"] = new Look { Deep = 0.41f, Wide = 0.13f, Nose = 0.4f, Dorsal = 0.46f, DorsalTall = 0.17f, Fork = 0.35f, Back = C(0.20f, 0.23f, 0.18f), Flank = C(0.68f, 0.71f, 0.64f), Belly = C(0.86f, 0.87f, 0.82f), Fin = C(0.40f, 0.42f, 0.34f), Marks = "blotches" },
            ["peamouth"] = new Look { Deep = 0.22f, Wide = 0.12f, Fork = 0.95f, Back = C(0.27f, 0.29f, 0.25f), Flank = C(0.66f, 0.67f, 0.64f), Belly = C(0.86f, 0.84f, 0.76f), Fin = C(0.55f, 0.50f, 0.38f), Marks = "two lines" },
            ["cutthroat"] = new Look { Deep = 0.23f, Wide = 0.13f, Dorsal = 0.52f, Fork = 0.4f, Back = C(0.28f, 0.31f, 0.18f), Flank = C(0.66f, 0.60f, 0.36f), Belly = C(0.86f, 0.80f, 0.62f), Fin = C(0.60f, 0.45f, 0.26f), Marks = "spots, slash" },
            ["rainbow"] = new Look { Deep = 0.24f, Wide = 0.13f, Dorsal = 0.52f, Fork = 0.45f, Back = C(0.24f, 0.32f, 0.26f), Flank = C(0.70f, 0.72f, 0.68f), Belly = C(0.90f, 0.90f, 0.87f), Fin = C(0.50f, 0.48f, 0.38f), Marks = "spots, pink band" },
            ["bullhead"] = new Look { Deep = 0.22f, Wide = 0.21f, Nose = 0.75f, Dorsal = 0.66f, DorsalTall = 0.11f, Fork = 0.1f, Back = C(0.20f, 0.16f, 0.09f), Flank = C(0.36f, 0.29f, 0.16f), Belly = C(0.80f, 0.74f, 0.54f), Fin = C(0.17f, 0.14f, 0.10f), Marks = "mottled, whiskers, smooth" },
            ["pikeminnow"] = new Look { Deep = 0.20f, Wide = 0.12f, Nose = 0.6f, Dorsal = 0.44f, Fork = 0.95f, Back = C(0.27f, 0.30f, 0.21f), Flank = C(0.68f, 0.69f, 0.60f), Belly = C(0.88f, 0.87f, 0.80f), Fin = C(0.62f, 0.48f, 0.30f), Marks = "" },
            ["bass"] = new Look { Deep = 0.30f, Wide = 0.17f, Nose = 0.65f, Dorsal = 0.5f, DorsalTall = 0.11f, Fork = 0.35f, Back = C(0.18f, 0.24f, 0.10f), Flank = C(0.50f, 0.54f, 0.30f), Belly = C(0.86f, 0.86f, 0.74f), Fin = C(0.30f, 0.33f, 0.18f), Marks = "dark band" },
            ["carp"] = new Look { Deep = 0.32f, Wide = 0.18f, Nose = 0.6f, Dorsal = 0.52f, DorsalTall = 0.11f, Fork = 0.7f, Back = C(0.24f, 0.19f, 0.09f), Flank = C(0.58f, 0.44f, 0.20f), Belly = C(0.82f, 0.68f, 0.42f), Fin = C(0.42f, 0.27f, 0.13f), Marks = "large scales, whiskers" },
        };

        static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>(); static readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();

        /// <summary>Makes every kind before the game begins: unpacking the pictures of a fish takes a tenth of a second, which would show in the middle of a bite.</summary>
        public static void Ready() { foreach (var id in looks.Keys) { Shape(id); Skin(id); } }

        public static Mesh Shape(string id)
        {
            if (shapes.TryGetValue(id, out var m)) return m; if (FishPicture.Find(id) is FishPicture picture) return shapes[id] = picture.Body();
            var k = looks[id]; var s = new Shape(); const int rings = 26, around = 16;
            // Along the body from the tail's root (0) to the snout (1).
            float Tall(float t) => k.Deep * (0.17f + 0.83f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t * 0.93f + 0.045f), 0.78f)), 1.15f)) * Mathf.Lerp(1, Mathf.Pow(Mathf.Clamp01((1 - t) / 0.2f), k.Nose), t > 0.8f ? 1 : 0);
            float Thick(float t) => k.Wide * (0.12f + 0.88f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t * 0.92f + 0.05f), 1.15f)), 0.9f)) * Mathf.Lerp(1, Mathf.Pow(Mathf.Clamp01((1 - t) / 0.16f), 0.45f), t > 0.84f ? 1 : 0);
            float Z(float t) => Mathf.Lerp(-0.34f, 0.5f, t);
            for (int i = 0; i <= rings; i++)
            {
                float t = i / (float)rings, h = Tall(t) / 2, w = Thick(t) / 2, lift = -0.1f * h;
                for (int j = 0; j <= around; j++)
                {
                    float a = j * Mathf.PI * 2 / around; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); float v = 0.03f + 0.69f * (0.5f + 0.5f * d.y);
                    s.Point(new Vector3(d.x * w, d.y * h + lift, Z(t)), new Vector3(d.x * h, d.y * w, (Tall(Mathf.Max(0, t - 0.03f)) - Tall(Mathf.Min(1, t + 0.03f))) * 0.6f * w * 10).normalized, new Vector2(Mathf.Lerp(0.02f, 0.98f, t), v));
                }
            }
            for (int i = 0; i < rings; i++) for (int j = 0; j < around; j++) { int a = i * (around + 1) + j; s.Tri(a, a + around + 1, a + 1); s.Tri(a + 1, a + around + 1, a + around + 2); }

            // Fins are flat, and wear the strip along the top of the skin.
            void Fin(Vector3 a, Vector3 b, Vector3 bTip, Vector3 aTip) { var n = Vector3.Cross(b - a, aTip - a).normalized; int i = s.Point(a, n, new Vector2(0.02f, 0.78f)); s.Point(b, n, new Vector2(0.98f, 0.78f)); s.Point(bTip, n, new Vector2(0.98f, 0.98f)); s.Point(aTip, n, new Vector2(0.02f, 0.98f)); s.Tri(i, i + 1, i + 2); s.Tri(i, i + 2, i + 3); }
            float Up(float t) => Tall(t) * 0.45f - 0.006f; float Down(float t) => -Tall(t) * 0.55f + 0.006f; Vector3 P(float t, float y, float x = 0) => new Vector3(x, y, Z(t));
            float root = Tall(0) * 0.45f, tail = k.Deep * 0.55f + 0.05f;
            Fin(new Vector3(0, 0, -0.325f), new Vector3(0, root, -0.33f), new Vector3(0, tail, -0.5f), new Vector3(0, tail * 0.1f, -0.5f + 0.085f * k.Fork)); Fin(new Vector3(0, 0, -0.325f), new Vector3(0, -root * 1.2f, -0.33f), new Vector3(0, -tail, -0.5f), new Vector3(0, -tail * 0.1f, -0.5f + 0.085f * k.Fork));
            bool longBack = k.Deep > 0.26f; float d0 = k.Dorsal - (longBack ? 0.24f : 0.08f), d1 = k.Dorsal + (longBack ? 0.17f : 0.07f);
            Fin(P(d0, Up(d0)), P((d0 + d1) / 2, Up((d0 + d1) / 2)), P((d0 + d1) / 2 - 0.03f, Up((d0 + d1) / 2) + k.DorsalTall * 0.8f), P(d0 - 0.05f, Up(d0) + k.DorsalTall * 0.6f)); Fin(P((d0 + d1) / 2, Up((d0 + d1) / 2)), P(d1, Up(d1)), P(d1 - 0.05f, Up(d1) + k.DorsalTall), P((d0 + d1) / 2 - 0.03f, Up((d0 + d1) / 2) + k.DorsalTall * 0.8f));
            Fin(P(0.12f, Down(0.12f)), P(0.27f, Down(0.27f)), P(0.20f, Down(0.24f) - 0.07f), P(0.08f, Down(0.12f) - 0.03f)); Fin(P(0.44f, Down(0.44f), 0.01f), P(0.52f, Down(0.52f), 0.01f), P(0.44f, Down(0.5f) - 0.05f, 0.035f), P(0.38f, Down(0.44f) - 0.03f, 0.03f)); Fin(P(0.44f, Down(0.44f), -0.01f), P(0.52f, Down(0.52f), -0.01f), P(0.44f, Down(0.5f) - 0.05f, -0.035f), P(0.38f, Down(0.44f) - 0.03f, -0.03f));
            foreach (int q in new[] { -1, 1 }) { float x = q * (Thick(0.72f) / 2 - 0.004f), y = -Tall(0.72f) * 0.22f; Fin(P(0.72f, y - 0.018f, x), P(0.72f, y + 0.018f, x), P(0.58f, y + 0.03f, x + q * 0.05f), P(0.58f, y - 0.045f, x + q * 0.045f)); }
            if (k.Marks.Contains("whiskers")) foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 2; i++) s.Tube(new[] { P(0.965f, -0.015f - 0.01f * i, q * 0.02f), P(0.96f, -0.03f - 0.02f * i, q * 0.055f), P(0.90f, -0.05f - 0.02f * i, q * 0.085f) }, new[] { 0.004f, 0.003f, 0.001f }, 4, 0.01f, 0.01f);
            return shapes[id] = s.Make(id);
        }

        public static Material Skin(string id)
        {
            if (skins.TryGetValue(id, out var m)) return m; if (FishPicture.Find(id) is FishPicture picture) return skins[id] = picture.Skin();
            var k = looks[id]; const int w = 512, h = 256; var px = new Color[w * h]; bool Has(string x) => k.Marks.Contains(x); var r = new Rand(17); var spots = new List<Vector3>();
            if (Has("spots")) for (int i = 0; i < 190; i++) { float u = r.Next(); spots.Add(new Vector3(0.03f + 0.95f * u, r.Range(0.34f, 0.71f) + 0.05f * (1 - u), r.Range(0.0035f, 0.0075f))); }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h; Color c;
                if (v > 0.75f)
                {
                    // Rays with thin skin between them.
                    float q = (v - 0.77f) / 0.22f, ray = 0.5f + 0.5f * Mathf.Cos(u * 6.283f * 15); c = k.Fin * (0.72f + 0.45f * ray) * (1.1f - 0.3f * q); c.a = Mathf.Lerp(0.62f, 0.86f, ray) - 0.3f * Mathf.Clamp01((q - 0.9f) * 6) * (1 - ray) - (u < 0.015f || u > 0.985f || q > 1 ? 0.6f : 0);
                    px[y * w + x] = c; continue;
                }
                float up = Mathf.Clamp01((v - 0.03f) / 0.69f), n = M.Fractal(u * 14, v * 9 + 7, 4) - 0.5f;
                c = Color.Lerp(k.Belly, k.Flank, M.Smooth(0.12f, 0.38f, up + n * 0.1f)); c = Color.Lerp(c, k.Back, M.Smooth(0.56f, 0.88f, up + n * 0.14f)); float dark = 0;
                if (Has("bars") && !Has("soft")) dark = 0.62f * M.Smooth(0.35f, 0.75f, Mathf.Sin(u * 6.283f * 7.4f + n * 2)) * M.Smooth(0.22f, 0.5f, up) * (u < 0.86f ? 1 : 0);
                if (Has("soft bars")) dark = 0.35f * M.Smooth(0.1f, 0.8f, Mathf.Sin(u * 6.283f * 7 + n * 2.5f)) * M.Smooth(0.3f, 0.55f, up) * (u < 0.8f ? 1 : 0);
                if (Has("blotches")) dark = 0.62f * M.Smooth(0.52f, 0.63f, M.Fractal(u * 42, v * 24, 3)) * M.Smooth(0.12f, 0.4f, up);
                if (Has("mottled")) dark = 0.35f * M.Smooth(0.45f, 0.65f, M.Fractal(u * 24, v * 13, 3)) * M.Smooth(0.25f, 0.5f, up);
                if (Has("dark band")) dark = 0.62f * M.Smooth(0.085f, 0.03f, Mathf.Abs(up - 0.56f - n * 0.07f) - 0.02f * Mathf.Sin(u * 70)) * (u < 0.92f ? 1 : 0) + 0.25f * M.Smooth(0.55f, 0.65f, M.Fractal(u * 36, v * 22, 2)) * M.Smooth(0.6f, 0.75f, up);
                if (Has("two lines")) dark = 0.5f * (M.Smooth(0.045f, 0.015f, Mathf.Abs(up - 0.62f)) + M.Smooth(0.03f, 0.01f, Mathf.Abs(up - 0.42f)) * (u > 0.45f ? 1 : 0));
                foreach (var s in spots) { float dx = (u - s.x) * 1.9f, dy = v - s.y; if (dx * dx + dy * dy < s.z * s.z) { dark = 0.82f; break; } }
                if (Has("pink band")) c = Color.Lerp(c, C(0.80f, 0.36f, 0.38f), 0.62f * M.Smooth(0.17f, 0.04f, Mathf.Abs(up - 0.5f)) * (0.8f + n)); if (Has("red band")) { c = Color.Lerp(c, C(0.76f, 0.30f, 0.24f), 0.6f * M.Smooth(0.09f, 0.03f, Mathf.Abs(up - 0.40f)) * M.Smooth(0.3f, 0.5f, u)); dark = Mathf.Max(dark, 0.5f * M.Smooth(0.08f, 0.03f, Mathf.Abs(up - 0.6f))); }
                c *= 1 - dark;
                if (!Has("smooth"))
                {
                    // Scales, larger on carp.
                    float n1 = Has("large scales") ? 34 : 74, sx = u * n1, sy = up * n1 * 0.36f; int row = Mathf.FloorToInt(sy); sx += row % 2 * 0.5f; float ex = sx - Mathf.Floor(sx) - 0.5f, ey = sy - row; float rim = ex * ex * 1.8f + (1 - ey) * (1 - ey) * 0.6f; if (u < 0.78f) c *= 1.08f - (Has("large scales") ? 0.42f : 0.22f) * M.Smooth(0.35f, 0.75f, rim);
                }
                // Gill cover, mouth and eye.
                float gx = (u - 0.80f) - 0.05f * (1 - Mathf.Pow((up - 0.42f) / 0.42f, 2)); if (up < 0.84f && Mathf.Abs(gx + 0.045f) < 0.004f) c *= 0.5f;
                if (u > 0.945f && Mathf.Abs(up - 0.40f + (0.98f - u) * 1.5f) < 0.022f) c *= 0.35f; if (Has("slash") && u > 0.84f && u < 0.92f && Mathf.Abs(up - 0.13f - (u - 0.84f) * 0.6f) < 0.04f) c = C(0.80f, 0.16f, 0.08f);
                if (Has("ear")) { float ax = (u - 0.755f) * 1.9f, ay = v - 0.41f; if (ax * ax + ay * ay < 0.0011f) c = C(0.05f, 0.05f, 0.07f); if (u > 0.8f && up < 0.5f) c = Color.Lerp(c, C(0.24f, 0.36f, 0.42f), 0.5f); }
                float size = id == "bullhead" ? 0.014f : id == "carp" ? 0.018f : 0.027f, edx = (u - 0.915f) * 1.9f, edy = v - 0.455f, e = Mathf.Sqrt(edx * edx + edy * edy); if (e < size) c = e < size * 0.55f ? C(0.02f, 0.02f, 0.02f) : C(0.72f, 0.58f, 0.26f) * (0.8f + 0.4f * edy / size);
                c.a = 1; px[y * w + x] = c;
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = id, wrapMode = TextureWrapMode.Clamp, anisoLevel = 6 }; t.SetPixels(px); t.Apply(true, true);
            m = Art.Fish(); m.SetTexture("_MainTex", t); m.SetFloat("_Shine", Has("smooth") ? 0.5f : 1); return skins[id] = m;
        }
    }

    /// <summary>
    /// A fish made from a picture of its side, with its outline traced: Resources/Fish/perch (the tracing), perch_colour,
    /// perch_mask and perch_bump. Tools/art/fish.py makes them. Pixels count from the upper left; the head points right.
    /// </summary>
    [Serializable]
    public sealed class FishPicture
    {
        public int w, h;
        /// <summary>The ends of the whole fish, tail to snout, and of its body, from the root of the tail to the snout.</summary>
        public float x0, x1, body0, body1;
        /// <summary>The outline of the body without its fins, at even steps from body0 to body1.</summary>
        public float[] top, bottom;
        /// <summary>The greatest width, as a share of the greatest depth.</summary>
        public float wide = 0.55f;
        /// <summary>The fin behind the gills: x, y, x, y and so on. The first two points are its root.</summary>
        public float[] pectoral;
        /// <summary>The fin under the belly in the same way, where the picture shows one of the pair.</summary>
        public float[] pelvic;
        /// <summary>Where the same fin, cut out alone, lies in the picture: so much further right and down.</summary>
        public float[] pectoralAt, pelvicAt;
        /// <summary>How far down the picture the whole fish reaches; the loose fins lie below. 0: to its end.</summary>
        public float deep;
        /// <summary>The eye: its middle and its size.</summary>
        public float[] eye;

        static readonly Dictionary<string, FishPicture> all = new Dictionary<string, FishPicture>(); string id;


        public static FishPicture Find(string id)
        {
            if (all.TryGetValue(id, out var f)) return f; var t = Resources.Load<TextAsset>("Fish/" + id); f = t == null ? null : JsonUtility.FromJson<FishPicture>(t.text); if (f != null) f.id = id; if (f?.top == null || f.top.Length < 4 || f.bottom.Length != f.top.Length) f = null; return all[id] = f;
        }

        /// <summary>The body at one place between the root of the tail (0) and the snout (1), as shares of the whole length: how far ahead of the middle, how high its axis lies, half its depth and half its width.</summary>
        public (float ahead, float axis, float deep, float wide) Girth(float t, float plump = 1)
        {
            int n = top.Length; float whole = x1 - x0, mid = 0, most = 0; for (int i = 0; i < n; i++) { most = Mathf.Max(most, bottom[i] - top[i]); mid += (top[i] + bottom[i]) / 2 / n; }
            int k = Mathf.Clamp(Mathf.RoundToInt(t * (n - 1)), 0, n - 1); float deep = bottom[k] - top[k], ahead = (Mathf.Lerp(body0, body1, t) - x0) / whole - 0.5f, fat = FishBody.Fat(ahead, plump), high = (mid - top[k]) / whole * fat, low = (mid - bottom[k]) / whole * (1 + (fat - 1) * 1.35f); return (ahead, (high + low) / 2, (high - low) / 2, wide * most / whole / 2 * Mathf.Pow(deep / most, 0.72f) * fat);
        }

        /// <summary>The same as the body is really built and drawn (see <see cref="Body"/>), for the hands that hold it.</summary>
        public (float ahead, float axis, float deep, float wide) Ring(float t, float plump) => Arms.Ring(t, top, bottom, x0, x1, body0, body1, wide, z => FishBody.Fat(z, plump));

        public Mesh Body()
        {
            int n = top.Length; float whole = x1 - x0, mid = 0, most = 0; for (int i = 0; i < n; i++) { most = Mathf.Max(most, bottom[i] - top[i]); mid += (top[i] + bottom[i]) / 2 / n; }
            float Z(float px) => (px - x0) / whole - 0.5f; float Y(float py) => (mid - py) / whole; Vector2 At(float px, float py) => new Vector2(px / w, 1 - py / h);
            float Read(float[] a, float t) { t = Mathf.Clamp01(t) * (n - 1); int i = Mathf.Min((int)t, n - 2); return Mathf.Lerp(a[i], a[i + 1], t - i); } float Half(float t) { float deep = (Read(bottom, t) - Read(top, t)) / most; return wide * most / whole / 2 * Mathf.Pow(Mathf.Max(0, deep), 0.72f) * Mathf.Lerp(0.45f, 1, M.Smooth(0, 0.55f, t)) * Mathf.Lerp(0.2f, 1, M.Smooth(0, 0.09f, t)); }
            var s = new Shape(); var fin = new List<Vector4>(); var fold = new List<Vector3>(); const int rings = 56, around = 32, ends = 6; float gill = pectoral != null && pectoral.Length > 3 ? (pectoral[0] + pectoral[2]) / 2 + w * 0.012f : Mathf.Lerp(body0, body1, 0.76f), lips = (top[n - 1] + bottom[n - 1]) / 2, root = whole * 0.032f;
            // How much of a fin the root of the tail is: scales run out onto it, and only behind them it is thin.
            float Thin(float px) => px >= body0 ? 1 : M.Smooth(body0, body0 - root * 1.5f, px);
            for (int i = -ends; i <= rings; i++)
            {
                // More rings toward the head, where the shape turns quickly. Behind its last ring the body runs out flat into the fin of the tail.
                float t = i < 0 ? 0 : 1 - Mathf.Pow(1 - i / (float)rings, 1.35f), beyond = i < 0 ? -i / (float)ends : 0, px = Mathf.Lerp(body0, body1, t) - root * beyond, a0 = Read(top, t), b0 = Read(bottom, t), c = (a0 + b0) / 2, tall = (b0 - a0) / 2 * (1 - 0.3f * beyond), half = Half(t) * Mathf.Pow(1 - beyond, 0.8f), flat = M.Smooth(0.10f, 0, t);
                for (int j = 0; j <= around; j++)
                {
                    float a = j * Mathf.PI * 2 / around, x = Mathf.Sin(a), y = Mathf.Cos(a), py = c - y * tall * 1.015f;
                    // Seen from the side the skin is the picture. Over the back and under the belly the picture would be drawn out sideways: there it is laid around, at its true size, from the ridge outward.
                    float level = Mathf.Min(1, Mathf.Abs(x) * half * whole / Mathf.Max(tall, 1) + 0.06f), side = 1 - Mathf.Abs(y) * Mathf.Lerp(0.95f, 1.015f, flat), laid = M.Smooth(0.45f, 0.92f, Mathf.Abs(y)) * (1 - flat); s.Point(new Vector3(x * half, Y(py), Z(px)), Vector3.up, At(px, c - Mathf.Sign(y) * tall * (1 - Mathf.Lerp(side, level, laid))));
                    // The gill cover lifts at its hind edge, which is round, and the lower jaw sinks.
                    float edge = gill - w * 0.05f * Mathf.Pow(Mathf.Abs(y), 2.5f), lift = px >= edge ? M.Smooth(edge + w * 0.10f, edge, px) * M.Smooth(1, 0.55f, Mathf.Abs(y)) : 0, jaw = M.Smooth(body1 - w * 0.075f, body1, px) * M.Smooth(lips - tall * 0.05f, lips + tall * 0.25f, py); fin.Add(new Vector4(i < 0 ? Thin(px) : 0, 0, lift * Mathf.Sign(x), jaw));
                }
            }
            int row = around + 1, all = rings + ends; for (int i = 0; i < all; i++) for (int j = 0; j < around; j++) { int a = i * row + j; s.Tri(a, a + row, a + 1); s.Tri(a + 1, a + row, a + row + 1); }
            for (int i = 0; i <= all; i++) for (int j = 0; j <= around; j++) { int up = Mathf.Min(i + 1, all), dn = Mathf.Max(i - 1, 0), jn = (j + 1) % around, jp = (j + around - 1) % around; var along = s.P[up * row + j] - s.P[dn * row + j]; var over = s.P[i * row + jn] - s.P[i * row + jp]; var q = Vector3.Cross(over, along); s.N[i * row + j] = q.sqrMagnitude > 1e-12f ? q.normalized : i == all ? Vector3.forward : Vector3.back; if (Vector3.Dot(s.N[i * row + j], new Vector3(s.P[i * row + j].x, 0, 0)) < 0) s.N[i * row + j] = -s.N[i * row + j]; }
            // Where the body has run out it faces the same way as the fin that goes on from it.
            for (int i = 0; i <= ends + 5; i++) for (int j = 0; j <= around; j++) { int a = i * row + j; float k = i <= ends ? M.Smooth(ends, 0, i) * 0.6f + 0.4f : 0.4f * (1 - (i - ends) / 6f), to = j % (around / 2) == 0 ? 0 : Mathf.Sin(j * Mathf.PI * 2 / around); s.N[a] = Vector3.Lerp(s.N[a], j == around / 2 ? Vector3.down : new Vector3(j > around / 2 ? -1 : 1, 0, 0), k * (i <= ends ? 1 : Mathf.Abs(to))).normalized; }
            // How far the skin is from the middle at a place of the picture.
            float Skin(Vector2 q) { float t = Mathf.InverseLerp(body0, body1, q.x), a0 = Read(top, t), b0 = Read(bottom, t), y = Mathf.Clamp((q.y - (a0 + b0) / 2) / Mathf.Max(1, (b0 - a0) / 2), -1, 1); return Half(t) * Mathf.Max(0.3f, Mathf.Sqrt(1 - y * y)); }
            // The fins that are single stand in the middle: one sheet with the whole picture, of which the body hides its own part.
            var columns = new List<float>(); const int steps = 40; for (int i = 0; i <= steps; i++) columns.Add(w * i / (float)steps); for (int i = 0; i <= 6; i++) columns.Add(body0 - root * i / 4f); columns.Add(body0 - 0.1f); columns.Sort(); int first = s.P.Count, last = columns.Count - 1; float low = deep > 0 ? deep : h;
            foreach (float px in columns) foreach (float py in new[] { low, mid, 0 }) { s.Point(new Vector3(0, Y(py), Z(px)), Vector3.right, At(px, py)); fin.Add(new Vector4(Thin(px), 0)); }   // The middle row lets the sheet grow fat and lean exactly as the body does.
            for (int i = 0; i < last; i++) for (int j = 0; j < 2; j++) { int a = first + i * 3 + j; s.Tri(a, a + 1, a + 3); s.Tri(a + 3, a + 1, a + 4); }
            // The fins that are pairs grow out of the skin on both sides and point outward a little. In the hands they lie folded back along the body, as they do out of the water: closed like a fan and swung toward the tail.
            void Pair(float[] f, float[] cell, float outward)
            {
                if (f == null || f.Length < 6) return; int k = f.Length / 2; const int wide = 14, far = 6; var a = new Vector2(f[0], f[1]); var b = new Vector2(f[2], f[3]); var hinge = (b - a).normalized; float along = Mathf.Sqrt(1 - outward * outward); var put = cell != null && cell.Length > 1 ? new Vector2(cell[0], cell[1]) : Vector2.zero;
                Vector2 Rim(float u) { float g = u * (k - 1); int i = Mathf.Min((int)g, k - 2); Vector2 O(int q) => q == 0 ? a : new Vector2(f[2 * (k - q)], f[2 * (k - q) + 1]); return Vector2.Lerp(O(i), O(i + 1), g - i); }
                var grid = new Vector2[(wide + 1) * (far + 1)]; var middle = Vector2.zero; for (int i = 0; i <= wide; i++) { float u = i / (float)wide; var from = Vector2.Lerp(a, b, u); var to = from + (Rim(u) - from) * 1.04f; middle += (to - from) / (wide + 1); for (int j = 0; j <= far; j++) grid[i * (far + 1) + j] = Vector2.Lerp(from, to, j / (float)far); }
                float Belly(float px) => Read(bottom, Mathf.InverseLerp(body0, body1, px)); float Angle(Vector2 d) => Mathf.Atan2(d.y, -d.x);   // 0 points to the tail, positive down
                float axis = Angle(middle), slope = Mathf.Atan2(Belly(a.x - w * 0.08f) - Belly(a.x), w * 0.08f), swung = Mathf.Abs(axis - slope) < 0.5f ? axis : slope, close = Mathf.Abs(axis - slope) < 0.5f ? 0.8f : 0.5f;
                Vector2 Folded(int i, int j) { var from = grid[i * (far + 1)]; var d = grid[i * (far + 1) + j] - from; float len = d.magnitude; if (len < 0.01f) return from; float turn = swung + Mathf.DeltaAngle(axis * Mathf.Rad2Deg, Angle(d) * Mathf.Rad2Deg) * Mathf.Deg2Rad * close; return from + new Vector2(-Mathf.Cos(turn), Mathf.Sin(turn)) * len; }
                // Its lowest ray stays above the edge of the belly: it turns up a little, and what is still missing the whole fin moves up.
                float Under() { float worst = -1e9f; for (int i = 0; i <= wide; i++) for (int j = 0; j <= far; j++) { var q = Folded(i, j); worst = Mathf.Max(worst, q.y - Belly(q.x) + most * 0.03f); } return worst; }
                for (int tries = 0; tries < 5 && Under() > 0; tries++) swung -= 0.035f; float up = Mathf.Max(0, Under());
                foreach (int side in new[] { -1, 1 })
                {
                    int start = s.P.Count; while (fold.Count < start) fold.Add(Vector3.zero);
                    for (int i = 0; i <= wide; i++) for (int j = 0; j <= far; j++)
                    {
                        var q = grid[i * (far + 1) + j]; var on = a + hinge * Mathf.Clamp(Vector2.Dot(q - a, hinge), 0, (b - a).magnitude); var off = q - on; var p = on + off * along; var place = new Vector3(side * (Skin(on) * 0.94f + off.magnitude / whole * outward), Y(p.y), Z(p.x)); s.Point(place, new Vector3(side, 0.2f, 0.3f).normalized, At(q.x + put.x, q.y + put.y)); fin.Add(new Vector4(1, 0));
                        var z = Folded(i, j); z.y -= up; float t = Mathf.InverseLerp(body0, body1, z.x), a0 = Read(top, t), b0 = Read(bottom, t), v = Mathf.Clamp((z.y - (a0 + b0) / 2) / Mathf.Max(1, (b0 - a0) / 2 * 1.015f), -1, 1), rise = j / (float)far; fold.Add(new Vector3(side * (Half(t) * Mathf.Sqrt(1 - v * v) + (j == 0 ? -0.001f : 0.0022f + 0.0015f * rise)), Y(z.y), Z(z.x)) - place);
                    }
                    for (int i = 0; i < wide; i++) for (int j = 0; j < far; j++) { int q = start + i * (far + 1) + j, z = q + far + 1; if (side > 0 == Vector3.Cross(s.P[q + 1] - s.P[q], s.P[z + 1] - s.P[q]).x > 0) { s.Tri(q, q + 1, z + 1); s.Tri(q, z + 1, z); } else { s.Tri(q, z + 1, q + 1); s.Tri(q, z, z + 1); } }
                }
            }
            Pair(pectoral, pectoralAt, 0.45f); Pair(pelvic, pelvicAt, 0.3f);
            // The eyes are balls that stand out of the skin a little.
            if (eye != null && eye.Length == 3) foreach (int side in new[] { -1, 1 })
            {
                int start = s.P.Count; const int circles = 6, points = 20; float size = eye[2] * 1.12f; float On(Vector2 q) { float u = Mathf.InverseLerp(body0, body1, q.x), a0 = Read(top, u), b0 = Read(bottom, u), v = Mathf.Clamp((q.y - (a0 + b0) / 2) / Mathf.Max(1, (b0 - a0) / 2), -1, 1); return Half(u) * Mathf.Sqrt(1 - v * v); }
                for (int i = 0; i <= circles; i++) for (int j = 0; j <= points; j++)
                {
                    float f = i / (float)circles, a = j * Mathf.PI * 2 / points; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * f; var q = new Vector2(eye[0], eye[1]) + d * size; float up = Mathf.Sqrt(Mathf.Max(0, 1 - f * f * 0.92f)) - 0.32f;
                    s.Point(new Vector3(side * (Mathf.Lerp(On(new Vector2(eye[0], eye[1])), On(q), 0.6f) + up * size / whole * 0.52f), Y(q.y), Z(q.x)), new Vector3(side * Mathf.Sqrt(1 - 0.72f * f * f), -d.y * 0.85f, d.x * 0.85f).normalized, At(q.x, q.y)); fin.Add(new Vector4(0, 1, 0, 0));
                }
                for (int i = 0; i < circles; i++) for (int j = 0; j < points; j++) { int a = start + i * (points + 1) + j, b = a + points + 1; if (side > 0) { s.Tri(a, b, a + 1); s.Tri(a + 1, b, b + 1); } else { s.Tri(a, a + 1, b); s.Tri(a + 1, b + 1, b); } }
            }
            while (fold.Count < s.P.Count) fold.Add(Vector3.zero); var m = s.Make(id); m.SetUVs(1, fin); m.SetUVs(2, fold); return m;
        }

        static Texture2D Load(string name) { var f = Resources.Load<TextAsset>("Fish/" + name); if (f == null) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(f.bytes); return t; }

        public Material Skin()
        {
            var colour = Load(id + "_colour"); var mask = Load(id + "_mask"); var bump = Load(id + "_bump"); var px = colour.GetPixels32(); if (mask != null && mask.width == colour.width && mask.height == colour.height) { var a = mask.GetPixels32(); for (int i = 0; i < px.Length; i++) px[i].a = a[i].r; }
            var t = new Texture2D(colour.width, colour.height, TextureFormat.RGBA32, true) { name = id, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 }; t.SetPixels32(px); t.Apply(true, false); t.Compress(true); t.Apply(false, true); var m = Art.Fish(); m.SetTexture("_MainTex", t); m.SetFloat("_Shine", 1);
            if (bump != null) { var b = new Texture2D(bump.width, bump.height, TextureFormat.RGBA32, true, true) { name = id + " bump", wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 }; b.SetPixels32(bump.GetPixels32()); b.Apply(true, true); m.SetTexture("_BumpMap", b); m.SetFloat("_Bump", 1); UnityEngine.Object.Destroy(bump); }
            UnityEngine.Object.Destroy(colour); if (mask != null) UnityEngine.Object.Destroy(mask); return m;
        }
    }

    /// <summary>One fish that can be seen.</summary>
    public sealed class FishBody
    {
        public readonly GameObject Thing; public readonly string Kind; readonly Material skin; readonly Transform t; float phase, bend; Vector3 facing = Vector3.forward; static readonly int beat = Shader.PropertyToID("_Beat"), own = Shader.PropertyToID("_Own"), held = Shader.PropertyToID("_Held");

        /// <summary>How wide and deep this one is for its length: 1 is normal.</summary>
        public float Plump { get; private set; } = 1;

        public FishBody(string kind, float kg)
        {
            Kind = kind; skin = new Material(FishMaker.Skin(kind)); Thing = Landscape.Still("fish", FishMaker.Shape(kind), skin, null); t = Thing.transform; phase = UnityEngine.Random.value * 6; Be(kg);
        }

        /// <summary>Gives it the looks of the fish with this weight. No two weigh the same, so no two look alike, and one looks the same to everybody.</summary>
        public FishBody Be(float kg)
        {
            Plump = Mathf.Sqrt(Species.Plump(kg)); var r = new Rand((ulong)(uint)BitConverter.ToInt32(BitConverter.GetBytes(kg), 0)); r.Next(); r.Next(); skin.SetVector(own, new Vector4(Plump, r.Range(0.84f, 1.12f), r.Range(-0.055f, 0.065f), r.Next())); return this;
        }

        /// <summary>How much of its fatness a fish shows at a place between its tail (-0.5) and its snout (0.5): the belly and the back all of it, the head and the tail little. Fish.shader does the same.</summary>
        public static float Fat(float ahead, float plump) => 1 + (plump - 1) * Mathf.Lerp(0.30f, 1.25f, M.Smooth(-0.38f, -0.12f, ahead) * M.Smooth(0.42f, 0.16f, ahead));

        /// <param name="breath">How far the gills and the mouth open.</param>
        public void Show(Vector3 at, Vector3 way, float metres, float speed, float dt, float roll = 0, float breath = 0.35f)
        {
            if (!Thing.activeSelf) Thing.SetActive(true);
            if (way.sqrMagnitude > 1e-5f) { var now = Vector3.Slerp(facing, way.normalized, Mathf.Min(1, dt * 5)); bend = Mathf.Lerp(bend, Mathf.Clamp(Vector3.SignedAngle(facing, way, Vector3.up) / 90, -1, 1) * -0.35f, dt * 6); facing = now; } skin.SetFloat(held, 1);
            phase += dt * (4 + 15 * Mathf.Min(2.2f, speed / Mathf.Max(0.12f, metres * 1.6f))); t.position = at; t.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0, 0, roll); t.localScale = Vector3.one * metres; skin.SetVector(beat, new Vector4(-phase, 0.05f + 0.05f * Mathf.Min(2, speed), bend, breath));
        }

        /// <summary>Turns it at once, without swimming around.</summary>
        public void Face(Vector3 way) => facing = way;

        /// <summary>In the hands: it lies where it is held, and only stirs its tail now and then.</summary>
        /// <param name="hold">How far toward the tail (-0.5) the hands hold it still.</param>
        public void Lie(Vector3 at, Quaternion turn, float metres, float time, float hold = 1)
        {
            if (!Thing.activeSelf) Thing.SetActive(true); float stir = Mathf.Pow(Mathf.Max(0, Mathf.Sin(time * 0.9f) * Mathf.Sin(time * 0.37f + 1)), 3); phase = time * 7; facing = turn * Vector3.forward; t.SetPositionAndRotation(at, turn); t.localScale = Vector3.one * metres; skin.SetFloat(held, hold); skin.SetVector(beat, new Vector4(-phase, 0.012f + 0.09f * stir, 0.03f * Mathf.Sin(time * 0.6f), 1));
        }

        public void Hide() { if (Thing.activeSelf) Thing.SetActive(false); }
    }

    /// <summary>All the fish near enough to be seen: those that look at the bait, the hooked one, and the shoals that pass by.</summary>
    public sealed class FishView
    {
        readonly Dictionary<object, FishBody> shown = new Dictionary<object, FishBody>(); readonly HashSet<object> now = new HashSet<object>(); readonly Dictionary<string, Stack<FishBody>> spare = new Dictionary<string, Stack<FishBody>>(); readonly Dictionary<(Shoal, int), object> names = new Dictionary<(Shoal, int), object>(); float time;

        FishBody Body(object key, string kind, float kg)
        {
            now.Add(key); if (shown.TryGetValue(key, out var b)) return b;
            return shown[key] = spare.TryGetValue(kind, out var s) && s.Count > 0 ? s.Pop().Be(kg) : new FishBody(kind, kg);
        }

        static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        const float Rolls = 1.15f; readonly object roller = new object(); Shoal rolling; float rolled; Vector3 rollAt, rollWay;
        /// <summary>An old fish comes up, shows its back, and goes down again.</summary>
        public void Roll(Shoal s, Vector3 at) { rolling = s; rolled = 0; rollAt = at; float a = UnityEngine.Random.value * 6.28f; rollWay = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }

        public void Show(Trip trip, Vector3 eye, float dt)
        {
            time += dt; now.Clear();
            foreach (var v in trip.Visitors) Body(v, v.Kind.Id, v.Weight).Show(U(v.At) - U(v.Heading).normalized * v.Kind.Length(v.Weight) * 0.005f, U(v.Heading), v.Kind.Length(v.Weight) / 100, v.Now == Visitor.Step.Coming || v.Now == Visitor.Step.Leaving ? 0.5f : 0.08f, dt);
            var f = trip.Fight;
            if (f != null) { var pull = U(f.Speed); float cm = f.Kind.Length(f.Weight); Body(f, f.Kind.Id, f.Weight).Show(U(f.At), pull.magnitude > 0.1f ? pull : Vector3.zero, cm / 100, pull.magnitude * (0.4f + f.Strength), dt, f.Strength < 0.15f ? 65 : 0); }
            if (rolling != null)
            {
                rolled += dt; if (rolled > Rolls || rolling.Fish.Count == 0) rolling = null;
                else { float kg = rolling.Fish[0], m = rolling.Kind.Length(kg) / 100, u = rolled / Rolls; var up = Vector3.up * m; var way = rollWay * 1.5f * m + up * 1.35f * Mathf.Cos(Mathf.PI * u); var b = Body(roller, rolling.Kind.Id, kg); if (rolled <= dt) b.Face(way.normalized); b.Show(rollAt + rollWay * (u - 0.5f) * 1.5f * m + up * (0.43f * Mathf.Sin(Mathf.PI * u) - 0.34f), way, m, 1, dt, 12); }
            }
            foreach (var s in trip.World.Shoals.All)
            {
                if (s == rolling) continue;
                var at = new Vector3(s.At.X, -s.Depth, s.At.Y); if ((at - eye).sqrMagnitude > 18 * 18) continue; var goal = new Vector3(s.Goal.X - s.At.X, 0, s.Goal.Y - s.At.Y);
                for (int i = 0; i < s.Fish.Count && i < 16; i++)
                {
                    if (!names.TryGetValue((s, i), out var key)) names[(s, i)] = key = new object();
                    float cm = s.Kind.Length(s.Fish[i]), loose = 0.25f + cm * 0.022f * Mathf.Sqrt(s.Fish.Count), a = i * 2.4f + time * (0.10f + 0.05f * (i % 3)); var off = new Vector3(Mathf.Cos(a) * loose, 0.35f * Mathf.Sin(time * 0.3f + i) * Mathf.Min(0.6f, s.Depth), Mathf.Sin(a * 1.13f + i) * loose) * (0.5f + 0.13f * (i % 5));
                    var p = at + off; float bed = -Lake.Depth(p.x, p.z); if (bed > -0.12f) continue; p.y = Mathf.Clamp(p.y, bed + cm * 0.0022f, -0.06f - cm * 0.002f);
                    var way = goal.sqrMagnitude > 0.2f ? goal.normalized + off * 0.2f : new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a * 1.13f + i)); way.y = 0; Body(key, s.Kind.Id, s.Fish[i]).Show(p, way, cm / 100, goal.sqrMagnitude > 0.2f ? 0.35f + s.Alarm : 0.12f, dt);
                }
            }
            List<object> gone = null; foreach (var k in shown) if (!now.Contains(k.Key)) (gone ??= new List<object>()).Add(k.Key);
            if (gone != null) foreach (var k in gone) { var b = shown[k]; b.Hide(); shown.Remove(k); if (!spare.TryGetValue(b.Kind, out var s)) spare[b.Kind] = s = new Stack<FishBody>(); s.Push(b); }
        }
    }
}
