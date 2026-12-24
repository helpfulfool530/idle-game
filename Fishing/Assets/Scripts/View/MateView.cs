using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>One of the other anglers: the body, the rod, the line, the float and the name above.</summary>
    public sealed class MateView
    {
        public readonly Mate Who; readonly GameObject root = new GameObject("mate"); readonly Transform body, head, float_; readonly Transform[] thigh = new Transform[2], shin = new Transform[2], boot = new Transform[2], upper = new Transform[2], fore = new Transform[2], hand = new Transform[2];
        readonly Shape rodShape = new Shape(); readonly Mesh rod = new Mesh { name = "mate rod" }, line = new Mesh { name = "mate line" }; readonly Text name; FishBody fish; readonly List<Vector3> p = new List<Vector3>(), path = new List<Vector3>(), nodes = new List<Vector3>(); readonly List<float> thick = new List<float>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>(); float stride, yaw, bend, height; Vector3 feet; bool begun; Doing before;
        static readonly Color[] jackets = { new Color(0.27f, 0.11f, 0.09f), new Color(0.13f, 0.17f, 0.23f), new Color(0.30f, 0.23f, 0.12f), new Color(0.14f, 0.19f, 0.13f) };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public MateView(Mate who, Transform labels)
        {
            Who = who; var coat = Art.Plain(jackets[who.Id % 4], 0.95f); var trousers = Art.Plain(new Color(0.12f, 0.115f, 0.095f), 0.95f); var rubber = Art.Plain(new Color(0.045f, 0.05f, 0.045f), 0.55f); var skin = Art.Plain(new Color(0.55f, 0.36f, 0.27f), 0.65f); var cap = Art.Plain(new Color(0.16f, 0.17f, 0.13f), 0.95f);
            Transform Part(string n, Shape s, Material m, Transform to) { var g = Landscape.Still(n, s.Make(n), m, to); return g.transform; }
            // A limb is one metre long and gets its length from the bones.
            Shape Limb(float a, float b) { var s = new Shape(); s.Tube(new[] { V(0, -0.02f, 0), V(0, 0.03f, 0), V(0, 0.35f, 0), V(0, 0.97f, 0), V(0, 1.02f, 0) }, new[] { a * 0.6f, a, (a + b) * 0.53f, b, b * 0.6f }, 10, 1, 1, true); return s; }
            body = new GameObject("body").transform; body.SetParent(root.transform, false);
            var torso = new Shape(); torso.Tube(new[] { V(0, -0.06f, 0), V(0, 0.02f, 0), V(0, 0.18f, 0.005f), V(0, 0.36f, 0.01f), V(0, 0.48f, 0), V(0, 0.545f, -0.005f), V(0, 0.60f, 0.005f) }, new[] { 0.150f, 0.168f, 0.165f, 0.182f, 0.165f, 0.09f, 0.072f }, 16, 1, 1, true); for (int i = 0; i < torso.P.Count; i++) torso.P[i] = V(torso.P[i].x * Mathf.Lerp(1.18f, 1.30f, M.Smooth(0.2f, 0.42f, torso.P[i].y)), torso.P[i].y, torso.P[i].z * 0.78f); Part("coat", torso, coat, body);
            var vest = new Shape(); foreach (int q in new[] { -1, 1 }) for (int k = 0; k < 2; k++) vest.Box(V(q * 0.095f, 0.10f + 0.19f * k, 0.135f), V(0.115f, 0.11f, 0.05f), Quaternion.Euler(0, q * 14, 0)); Part("pockets", vest, cap, body);
            head = new GameObject("head").transform; head.SetParent(body, false); head.localPosition = V(0, 0.61f, 0.01f); Head(who.Id % 2, head);
            var hat = new Shape(); hat.Tube(new[] { V(0, 0.145f, 0), V(0, 0.15f, 0), V(0, 0.20f, 0), V(0, 0.245f, -0.003f), V(0, 0.262f, -0.005f) }, new[] { 0.088f, 0.0935f, 0.093f, 0.066f, 0.012f }, 16, 1, 1, true); hat.Box(V(0, 0.152f, 0.125f), V(0.135f, 0.006f, 0.085f), Quaternion.Euler(9, 0, 0)); Part("cap", hat, cap, head).localPosition = V(0, 0.010f, 0.002f);
            for (int i = 0; i < 2; i++)
            {
                thigh[i] = Part("thigh", Limb(0.088f, 0.066f), trousers, root.transform); shin[i] = Part("shin", Limb(0.072f, 0.064f), rubber, root.transform); var b = new Shape(); b.Box(V(0, 0.045f, 0.05f), V(0.10f, 0.09f, 0.27f), Quaternion.identity); boot[i] = Part("boot", b, rubber, root.transform);
                var arm = new Shape(); arm.Tube(new[] { V(0, -0.20f, 0), V(0, -0.17f, 0), V(0, -0.09f, 0), V(0, 0.02f, 0), V(0, 0.12f, 0), V(0, 0.45f, 0), V(0, 0.97f, 0), V(0, 1.02f, 0) }, new[] { 0.016f, 0.042f, 0.064f, 0.073f, 0.071f, 0.060f, 0.050f, 0.030f }, 14, 1, 1, true); upper[i] = Part("upper arm", arm, coat, root.transform); fore[i] = Part("forearm", Limb(0.051f, 0.038f), coat, root.transform); var h = new Shape(); h.Tube(new[] { V(0, 0, -0.05f), V(0, 0, -0.03f), V(0, 0, 0.03f), V(0, 0, 0.05f) }, new[] { 0.02f, 0.038f, 0.038f, 0.02f }, 10, 1, 1, true); hand[i] = Part("hand", h, skin, root.transform);
            }
            rod.MarkDynamic(); line.MarkDynamic(); Landscape.Still("rod", rod, Art.Plain(new Color(0.04f, 0.05f, 0.055f), 0.3f), root.transform); Landscape.Still("line", line, Art.Line(new Color(0.8f, 0.84f, 0.8f, 1)), root.transform, false);
            var f = new Shape(); f.Tube(new[] { V(0, -0.12f, 0), V(0, -0.05f, 0), V(0, 0.01f, 0) }, new[] { 0.002f, 0.006f, 0.003f }, 8, 1, 1, true); float_ = Part("float", f, Art.Plain(new Color(0.13f, 0.17f, 0.11f), 0.4f), root.transform); f = new Shape(); f.Tube(new[] { V(0, 0.01f, 0), V(0, 0.075f, 0) }, new[] { 0.003f, 0.0028f }, 8, 1, 1, true); Part("tip", f, Art.Plain(new Color(1.6f, 0.34f, 0.05f), 0.5f), float_);
            name = Ui.Shadowed(Ui.Label(labels, new Vector2(0, 0), 0, 0, 260, 30, who.Name, 20, Ui.Paper, TextAnchor.LowerCenter, Ui.Bold)); name.rectTransform.pivot = new Vector2(0.5f, 0);
        }

        /// <summary>A head that wears a portrait: the front looks through the picture, the ears lie on the sides, and hair goes around the back.</summary>
        static void Head(int which, Transform to)
        {
            // Height of each ring above the neck, half its width, and how far it reaches to the front and the back.
            float[] y = { -0.07f, -0.03f, 0.000f, 0.010f, 0.018f, 0.032f, 0.045f, 0.055f, 0.066f, 0.075f, 0.082f, 0.090f, 0.100f, 0.112f, 0.122f, 0.131f, 0.140f, 0.150f, 0.170f, 0.195f, 0.220f, 0.235f }, w = { 0.060f, 0.056f, 0.050f, 0.049f, 0.050f, 0.057f, 0.061f, 0.064f, 0.066f, 0.067f, 0.068f, 0.069f, 0.070f, 0.071f, 0.072f, 0.072f, 0.072f, 0.0725f, 0.072f, 0.066f, 0.045f, 0.018f }, f = { 0.052f, 0.046f, 0.050f, 0.072f, 0.083f, 0.087f, 0.087f, 0.089f, 0.088f, 0.087f, 0.087f, 0.086f, 0.086f, 0.085f, 0.085f, 0.086f, 0.090f, 0.092f, 0.092f, 0.082f, 0.054f, 0.020f }, bk = { 0.060f, 0.056f, 0.056f, 0.058f, 0.060f, 0.066f, 0.072f, 0.077f, 0.082f, 0.085f, 0.087f, 0.089f, 0.092f, 0.094f, 0.096f, 0.097f, 0.097f, 0.097f, 0.095f, 0.086f, 0.058f, 0.020f };
            const float point = 0.000259f, chin = 0.018f; float low = which == 0 ? 878 : 858, middle = which == 0 ? 416 : 418; float G(float d, float s) => Mathf.Exp(-d * d / (2 * s * s)); var s0 = new Shape();
            void Part(float from, float till, int around, bool hair)
            {
                int first = s0.P.Count; for (int j = 0; j < y.Length; j++) for (int i = 0; i <= around; i++)
                {
                    float a = Mathf.Lerp(from, till, i / (float)around), x = w[j] * Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad) * (Mathf.Abs(a) < 90 ? f[j] : bk[j]);
                    if (Mathf.Abs(a) < 70)
                    {
                        float nose = Mathf.Lerp(0.004f, 0.021f, Mathf.InverseLerp(0.128f, 0.086f, y[j])) * M.Smooth(0.070f, 0.080f, y[j]) * M.Smooth(0.138f, 0.122f, y[j]);
                        z += nose * G(x, Mathf.Lerp(0.0075f, 0.0115f, Mathf.InverseLerp(0.12f, 0.085f, y[j]))) - 0.007f * (G(x - 0.031f, 0.011f) + G(x + 0.031f, 0.011f)) * G(y[j] - 0.131f, 0.008f) + 0.003f * G(x, 0.02f) * G(y[j] - 0.057f, 0.008f);
                    }
                    float px = middle + x / point, py = low - (y[j] - chin) / point; float off = Mathf.Abs(a) - 72; if (off > 0) px = middle + Mathf.Sign(a) * (w[j] * Mathf.Sin(72 * Mathf.Deg2Rad) / point + off * 2.6f); if (hair) { if (y[j] > 0.04f) { px = middle + (a - 180) * 1.6f; py = 95 + 40 * (0.24f - y[j]) / 0.2f; } else { px = middle + (a - 180) * 0.8f; py = 960; } }
                    s0.Point(new Vector3(x, y[j], z), Vector3.up, new Vector2(Mathf.Clamp(px, 6, 826) / 832, 1 - Mathf.Clamp(py, 6, 1010) / 1024));
                }
                int row = around + 1; for (int j = 0; j + 1 < y.Length; j++) for (int i = 0; i < around; i++) { int k = first + j * row + i; s0.Tri(k, k + 1, k + row); s0.Tri(k + 1, k + row + 1, k + row); }
            }
            Part(-104, 104, 64, false); Part(104, 256, 16, true); var m = s0.Make("head"); m.RecalculateNormals(); if (Vector3.Dot(m.normals[15 * 65 + 32], Vector3.forward) < 0) { var tri = m.triangles; for (int i = 0; i < tri.Length; i += 3) (tri[i], tri[i + 1]) = (tri[i + 1], tri[i]); m.triangles = tri; m.RecalculateNormals(); }
            var skin = Art.Thing(Art.Picture(which == 0 ? "face1" : "face2"), null, 0.7f); skin.SetFloat("_Vary", 0); Landscape.Still("face", m, skin, to);
        }

        static void Bone(Transform b, Vector3 from, Vector3 to) { var d = to - from; b.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, d)); b.localScale = new Vector3(1, d.magnitude, 1); }

        /// <summary>Two bones from a joint to an end, with the middle joint pushed toward a side.</summary>
        static void Two(Transform a, Transform b, Vector3 from, ref Vector3 to, float la, float lb, Vector3 toward)
        {
            var d = to - from; float far = d.magnitude, most = (la + lb) * 0.995f; if (far > most) { to = from + d / far * most; far = most; d = to - from; } if (far < 0.05f) far = 0.05f; float x = (la * la - lb * lb + far * far) / (2 * far), h = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); var n = d.normalized; var side = (toward - n * Vector3.Dot(toward, n)).normalized; var mid = from + n * x + side * h; Bone(a, from, mid); Bone(b, mid, to);
        }

        public void Show(float dt, Camera eye, WaterView water, Sound sound)
        {
            var a = Who.Before; var b = Who.Now; float q = Mathf.Clamp01(Who.Since * 15); Vector3 L(System.Numerics.Vector3 x, System.Numerics.Vector3 y) => Vector3.Lerp(RodView.U(x), RodView.U(y), q);
            var to = L(a.Feet, b.Feet); if (!begun || Vector3.Distance(to, feet) > 6) { feet = to; yaw = b.Yaw; height = to.y; begun = true; } var moved = to - feet; moved.y = 0; feet = to; height = Mathf.Lerp(height, to.y, 1 - Mathf.Exp(-dt * 12)); yaw = Mathf.LerpAngle(yaw, Mathf.LerpAngle(a.Yaw, b.Yaw, q), 1 - Mathf.Exp(-dt * 12)); var turn = Quaternion.Euler(0, yaw, 0); var on = V(feet.x, height, feet.z); float pace = moved.magnitude / Mathf.Max(dt, 1e-4f), walk = Mathf.Clamp01(pace / 1.6f); stride += moved.magnitude * 3.6f; float sit = b.Doing == Doing.Fighting ? 0.05f : 0;
            var hip = on + Vector3.up * (0.94f - sit - 0.02f * walk * Mathf.Abs(Mathf.Cos(stride))); body.SetPositionAndRotation(hip, turn * Quaternion.Euler(4 + 5 * walk - (b.Doing == Doing.Fighting ? 9 : 0), 0, 0)); head.localRotation = Quaternion.Euler(Mathf.Clamp(b.Pitch, -40, 45) * 0.7f, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; float swing = Mathf.Sin(stride + i * Mathf.PI) * 0.33f * walk, lift = Mathf.Max(0, Mathf.Cos(stride + i * Mathf.PI)) * 0.13f * walk; var foot = on + turn * V(s * (0.10f + 0.05f * (1 - walk)), 0.085f + lift, swing + (1 - walk) * (i == 0 ? 0.13f : -0.10f)); var from = hip + turn * V(s * 0.095f, -0.01f, 0); Two(thigh[i], shin[i], from, ref foot, 0.44f, 0.44f, turn * V(s * 0.15f, 0, 1)); boot[i].SetPositionAndRotation(foot - Vector3.up * 0.085f, turn * Quaternion.Euler(-swing * 40, s * 9, 0));
            }

            // The rod, held in the right hand at the hip and bent by what is on the line.
            var kind = Shop.Rods[b.Rod]; float angle = Mathf.Lerp(b.Doing == Doing.Ready ? 38 : b.Doing == Doing.Fighting ? 34 : 20, 74, Mathf.SmoothStep(0, 1, b.Raised)); angle = Mathf.Lerp(angle, 128, Mathf.SmoothStep(0, 1, b.Back)); bool holds = b.Doing == Doing.Landed;
            var grip = body.TransformPoint(V(0.20f, 0.20f + 0.10f * b.Raised + 0.25f * b.Back, 0.33f - 0.2f * b.Back)); if (holds) { grip = body.TransformPoint(V(0.36f, 0.02f, 0.05f)); angle = 70; } var axis = turn * Quaternion.Euler(-angle, -2, 0) * Vector3.forward; Vector3 end = b.Doing == Doing.Ready || holds ? grip + axis * kind.Length + Vector3.down : b.Doing == Doing.Fighting ? L(a.Fish, b.Fish) : L(a.Float, b.Float), tip = grip + axis * kind.Length, way = (end - tip).normalized;
            float want = b.Doing == Doing.Fighting ? b.Pull / 9.81f : 0.05f; bend = Mathf.Lerp(bend, want, 1 - Mathf.Exp(-dt * 12)); float k = 0.88f * kind.Give / 0.34f * Mathf.Min(1.7f, bend / kind.Load) + 0.012f; var side = way - axis * Vector3.Dot(way, axis); nodes.Clear(); thick.Clear(); nodes.Add(grip - axis * 0.4f); thick.Add(0.013f); nodes.Add(grip + axis * 0.25f); thick.Add(0.012f); var at = grip + axis * 0.26f; const int n = 14; float step = (kind.Length - 0.26f) / n;
            for (int i = 0; i <= n; i++) { float u = i / (float)n; nodes.Add(at); thick.Add(Mathf.Lerp(0.0075f, 0.0016f, u)); at += (axis + side * (k * 1.25f * Mathf.Pow(u, 1.6f))).normalized * step; } tip = nodes[nodes.Count - 1];
            rodShape.P.Clear(); rodShape.N.Clear(); rodShape.U.Clear(); rodShape.T.Clear(); rodShape.Tube(nodes, thick, 7); rodShape.Box(grip + axis * 0.03f + turn * V(0, -0.075f, 0), V(0.05f, 0.05f, 0.08f), Quaternion.LookRotation(axis)); rod.Clear(); rod.SetVertices(rodShape.P); rod.SetNormals(rodShape.N); rod.SetUVs(0, rodShape.U); rod.SetTriangles(rodShape.T, 0);
            for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; var shoulder = body.TransformPoint(V(s * 0.205f, 0.47f, 0)); var palm = i == 1 ? grip : holds ? body.TransformPoint(V(-0.12f, 0.27f, 0.36f)) : b.Doing == Doing.Fighting || b.Doing == Doing.Casting ? grip + axis * 0.03f + turn * V(-0.07f, -0.10f, 0) : grip + axis * 0.27f; Two(upper[i], fore[i], shoulder, ref palm, 0.30f, 0.29f, turn * V(s * 0.8f, -1, -0.4f)); hand[i].SetPositionAndRotation(palm, Quaternion.LookRotation(i == 1 ? axis : turn * Vector3.forward)); }

            Line(b, tip, end, eye, L(a.Float, b.Float)); bool has = b.Kind != 255 && (b.Doing == Doing.Fighting || holds); if (has) { var sp = Species.All[b.Kind]; if (fish == null || fish.Kind != sp.Id) { Drop(); fish = new FishBody(sp.Id); } float m = sp.Length(b.Weight) / 100; if (holds) fish.Show(hand[0].position + turn * V(0.02f, 0.05f, 0.03f), turn * Vector3.left, m, 0.1f, dt); else fish.Show(end, moved.sqrMagnitude > 0 ? RodView.U(b.Fish) - RodView.U(a.Fish) : Vector3.zero, m, 0.8f, dt); } else fish?.Hide();
            if (before == Doing.Casting && b.Doing == Doing.Waiting) { var w = RodView.U(b.Float); water.Ring(w, 0.7f); sound.Splash(w, 0.2f); } if (before != Doing.Landed && holds) { var w = RodView.U(b.Fish); w.y = 0; water.Ring(w, 1); sound.Splash(w, 0.4f); } before = b.Doing;

            var up = eye.WorldToScreenPoint(on + Vector3.up * 1.98f); float far = Vector3.Distance(eye.transform.position, on); bool see = up.z > 0 && far < 90; name.enabled = see; if (see) { var canvas = name.canvas; name.rectTransform.anchoredPosition = new Vector2(up.x, up.y) / canvas.scaleFactor; var col = name.color; col.a = Mathf.Clamp01(1.6f - far / 60); name.color = col; }
        }

        void Line(in Stance b, Vector3 tip, Vector3 end, Camera eye, Vector3 bob)
        {
            path.Clear(); path.Add(tip); bool wet = b.Doing == Doing.Waiting; bool shown = b.Doing != Doing.Landed; float_.gameObject.SetActive(shown && (b.Doing != Doing.Fighting || bob.y > 0)); if (b.Doing == Doing.Fighting && end.y < 0 && tip.y > 0) end = Vector3.Lerp(tip, end, tip.y / (tip.y - end.y));
            float far = Vector3.Distance(eye.transform.position, bob), size = Mathf.Clamp(far / 6 * eye.fieldOfView / Walker.Wide, 1, 3.4f); if (b.Doing == Doing.Ready) { float_.SetPositionAndRotation(end, Quaternion.identity); float_.localScale = Vector3.one; } else { float_.SetPositionAndRotation(bob - Vector3.up * (wet ? b.Dip * Mathf.Max(1, size * 0.6f) : 0), Quaternion.Euler(wet ? b.Tilt * 84 : 0, 0, 0)); float_.localScale = Vector3.one * size; }
            if (!shown) { line.Clear(); return; } float span = Vector3.Distance(tip, end), slack = wet ? Mathf.Max(0.02f, b.LineOut - span) : 0.01f, deep = Mathf.Min(span * 0.45f, Mathf.Sqrt(0.375f * span * slack)); for (int i = 1; i <= 16; i++) { float u = i / 16f; var v = Vector3.Lerp(tip, end, u) + Vector3.down * (4 * u * (1 - u) * deep); if (wet && v.y < 0.006f) v.y = 0.006f; path.Add(v); }
            p.Clear(); c.Clear(); t.Clear(); var at = eye.transform.position; float pixel = 2 * Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Max(200, eye.pixelHeight);
            for (int i = 0; i < path.Count; i++) { var dir = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]; var to = path[i] - at; float w = Mathf.Max(0.0004f, pixel * to.magnitude * 0.9f); var side = Vector3.Cross(dir, to).normalized * w * 0.5f; p.Add(path[i] - side); p.Add(path[i] + side); var col = new Color(1, 1, 1, 0.34f); c.Add(col); c.Add(col); if (i > 0) { int k = i * 2; t.Add(k - 2); t.Add(k - 1); t.Add(k); t.Add(k); t.Add(k - 1); t.Add(k + 1); } }
            line.Clear(); line.SetVertices(p); line.SetColors(c); line.SetTriangles(t, 0);
        }

        void Drop() { if (fish != null) Object.Destroy(fish.Thing); fish = null; }
        public void Gone() { Drop(); Object.Destroy(root); Object.Destroy(name.gameObject); Object.Destroy(rod); Object.Destroy(line); }
    }
}
