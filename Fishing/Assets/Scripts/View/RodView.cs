using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;

namespace Fishing.View
{
    /// <summary>The rod in the angler's hands with its reel, the line, the float and the hook.</summary>
    public sealed class RodView
    {
        public static Vector3 U(N3 v) => new Vector3(v.X, v.Y, v.Z); public static N3 N(Vector3 v) => new N3(v.x, v.y, v.z);
        const int Nodes = 32;

        /// <summary>Where the tip would be if the rod did not bend, and where it is.</summary>
        public Vector3 Tip, BentTip, Axis = Vector3.forward;
        /// <summary>From 0 (held low) to 1 (raised), and how far it is drawn back for a cast.</summary>
        public float Raised, Back;
        /// <summary>The spot where the line meets the water, if it does.</summary>
        public Vector3 Entry; public bool InWater;

        readonly GameObject blank, grip, crank, rotor, left; readonly Mesh blankMesh, line; readonly Transform bobber, hook; readonly GameObject[] baits; readonly Material lineSkin;
        Vector3[] rest, restN, bent, bentN; readonly Vector3[] nodes = new Vector3[Nodes + 1]; readonly Vector3[] ways = new Vector3[Nodes + 1]; readonly List<float> rings = new List<float>();
        readonly List<Vector3> path = new List<Vector3>(), p = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        string madeRod, madeFloat; float length, yaw, pitch, turned, pull, cranking, forward; Vector3 hang, hangSpeed, up, gripAt, force; bool begun;

        static void Hand(GameObject g) { g.layer = WaterView.HandLayer; foreach (Transform x in g.transform) Hand(x.gameObject); }

        public RodView()
        {
            blankMesh = new Mesh { name = "blank" }; blankMesh.MarkDynamic(); blank = Landscape.Still("blank", blankMesh, Art.Plain(new Color(0.035f, 0.045f, 0.05f), 0.28f), null);
            var metal = Art.Plain(new Color(0.42f, 0.43f, 0.45f), 0.3f); var dark = Art.Plain(new Color(0.05f, 0.055f, 0.06f), 0.4f); var cork = Art.Thing(Speckled(new Color(0.47f, 0.35f, 0.23f), new Color(0.22f, 0.14f, 0.09f)), null, 0.9f); cork.SetFloat("_Vary", 0); var glove = Art.Plain(new Color(0.115f, 0.13f, 0.095f), 0.95f); var sleeve = Art.Plain(new Color(0.10f, 0.115f, 0.14f), 0.95f); var skin = Art.Plain(new Color(0.60f, 0.38f, 0.28f), 0.6f);
            grip = new GameObject("grip"); var g = grip.transform;

            var s = new Shape(); s.Tube(new[] { V(0, 0, -0.40f), V(0, 0, -0.39f), V(0, 0, -0.18f), V(0, 0, -0.06f) }, new[] { 0.014f, 0.0165f, 0.0145f, 0.0145f }, 14, 1, 10, true); s.Tube(new[] { V(0, 0, 0.085f), V(0, 0, 0.12f), V(0, 0, 0.26f), V(0, 0, 0.275f) }, new[] { 0.0145f, 0.0155f, 0.0125f, 0.009f }, 14, 1, 10, true); Landscape.Still("cork", s.Make("cork"), cork, g);
            s = new Shape(); s.Tube(new[] { V(0, 0, -0.06f), V(0, 0, 0.085f) }, new[] { 0.0125f, 0.0125f }, 12); s.Tube(new[] { V(0, -0.012f, 0.012f), V(0, -0.045f, 0.018f), V(0, -0.075f, 0.03f) }, new[] { 0.008f, 0.007f, 0.011f }, 8); s.Tube(new[] { V(0, -0.085f, -0.022f), V(0, -0.085f, -0.012f), V(0, -0.085f, 0.030f), V(0, -0.085f, 0.038f) }, new[] { 0.012f, 0.023f, 0.026f, 0.02f }, 16, 1, 1, true); s.Tube(new[] { V(0, -0.012f, -0.035f), V(0, -0.012f, 0.06f) }, new[] { 0.005f, 0.005f }, 6); Landscape.Still("seat", s.Make("seat"), dark, g);
            rotor = new GameObject("rotor"); rotor.transform.SetParent(g, false); rotor.transform.localPosition = V(0, -0.085f, 0.04f); s = new Shape(); s.Tube(new[] { V(0, 0, 0), V(0, 0, 0.018f) }, new[] { 0.027f, 0.029f }, 18, 1, 1, true); foreach (int q in new[] { -1, 1 }) s.Tube(new[] { V(q * 0.027f, 0, 0.01f), V(q * 0.033f, 0, 0.03f), V(q * 0.031f, 0, 0.052f) }, new[] { 0.005f, 0.005f, 0.004f }, 7); var arc = new List<Vector3>(); var thin = new List<float>(); for (int i = 0; i <= 10; i++) { float a = Mathf.PI * i / 10; arc.Add(V(Mathf.Cos(a) * 0.032f, Mathf.Sin(a) * 0.035f, 0.052f + 0.012f * Mathf.Sin(a))); thin.Add(0.0011f); } s.Tube(arc, thin, 5); Landscape.Still("rotor", s.Make("rotor"), metal, rotor.transform);
            s = new Shape(); s.Tube(new[] { V(0, -0.085f, 0.056f), V(0, -0.085f, 0.061f), V(0, -0.085f, 0.062f), V(0, -0.085f, 0.084f), V(0, -0.085f, 0.085f), V(0, -0.085f, 0.092f) }, new[] { 0.022f, 0.022f, 0.0185f, 0.0185f, 0.0215f, 0.018f }, 20, 1, 1, true); Landscape.Still("spool", s.Make("spool"), Art.Plain(new Color(0.34f, 0.36f, 0.35f), 0.45f), g);
            crank = new GameObject("crank"); crank.transform.SetParent(g, false); crank.transform.localPosition = V(-0.026f, -0.085f, 0.004f); s = new Shape(); s.Tube(new[] { V(0.01f, 0, 0), V(-0.026f, 0, 0) }, new[] { 0.004f, 0.004f }, 7); s.Tube(new[] { V(-0.024f, 0, 0), V(-0.027f, -0.05f, 0) }, new[] { 0.0045f, 0.0035f }, 7); s.Tube(new[] { V(-0.024f, -0.05f, 0), V(-0.030f, -0.05f, 0), V(-0.052f, -0.05f, 0), V(-0.056f, -0.05f, 0) }, new[] { 0.004f, 0.008f, 0.009f, 0.005f }, 10, 1, 1, true); Landscape.Still("crank", s.Make("crank"), metal, crank.transform);

            // The right hand holds the seat, with the reel's foot between its fingers; the left one turns the handle.
            var h = new Shape(); var cuff = new Shape(); var tips = new Shape(); Fist(h, tips, cuff, 0.0125f, 1, V(0.07f, -0.20f, -0.36f)); Landscape.Still("glove", h.Make("glove"), glove, g); Landscape.Still("fingers", tips.Make("fingers"), skin, g); Landscape.Still("sleeve", cuff.Make("sleeve"), sleeve, g);
            left = new GameObject("left hand"); h = new Shape(); cuff = new Shape(); tips = new Shape(); Fist(h, tips, cuff, 0.009f, -1, V(-0.04f, 0.25f, -0.28f)); Landscape.Still("glove", h.Make("glove"), glove, left.transform); Landscape.Still("fingers", tips.Make("fingers"), skin, left.transform); Landscape.Still("sleeve", cuff.Make("sleeve"), sleeve, left.transform);

            line = new Mesh { name = "line" }; line.MarkDynamic(); lineSkin = Art.Line(new Color(0.80f, 0.84f, 0.80f, 1)); var l = Landscape.Still("line", line, lineSkin, null, false);
            bobber = new GameObject("float").transform; hook = new GameObject("hook").transform;
            s = new Shape(); var j = new List<Vector3> { V(0, 0.012f, 0), V(0, 0, 0) }; for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8; j.Add(V(0.004f - 0.004f * Mathf.Cos(a), -0.004f - 0.004f * Mathf.Sin(a), 0)); } j.Add(V(0.008f, 0.001f, 0)); var jr = new List<float>(); for (int i = 0; i < j.Count; i++) jr.Add(i == j.Count - 1 ? 0.0001f : 0.0007f); s.Tube(j, jr, 6); s.Tube(new[] { V(0, 0.12f, 0), V(0, 0.122f, 0), V(0, 0.127f, 0), V(0, 0.129f, 0) }, new[] { 0.0008f, 0.0028f, 0.0028f, 0.0008f }, 8); Landscape.Still("hook", s.Make("hook"), metal, hook, false);
            baits = new GameObject[Shop.BaitSize.Length]; for (int i = 0; i < baits.Length; i++) baits[i] = MakeBait((Bait)i, hook);
            Hand(blank); Hand(grip); Hand(left); Hand(hook.gameObject);
        }

        /// <summary>Cork: pale, with dark pores.</summary>
        static Texture2D Speckled(Color pale, Color pore)
        {
            const int n = 128; var px = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float a = M.Fractal(x * 0.09f + 3, y * 0.09f, 3), b = M.Noise(x * 0.42f + 60, y * 0.27f + 9); px[y * n + x] = Color.Lerp(pale * (0.82f + 0.36f * a), pore, M.Smooth(0.70f, 0.84f, b) * 0.8f); px[y * n + x].a = 1; }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "cork" }; t.SetPixels(px); t.Apply(true, true); return t;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Material palm;

        /// <summary>
        /// The hand that carries a fish of this kind and length at a place before the eyes: a photograph of a palm that the fish lies in, and of a thumb that lies on the fish.
        /// It belongs to the eyes (x right, y up, z ahead), where the fish is seen from its side with its head to the left.
        /// </summary>
        public static GameObject Carry(string kind, float metres, Vector3 at)
        {
            var body = FishPicture.Find(kind); if (body == null) return null; if (palm == null) { palm = Art.Leaf("hand", 0.5f, 0, 0, 0, 0); palm.SetFloat("_Vary", 0); palm.SetFloat("_Rough", 0.8f); palm.SetFloat("_Fuller", 0); }
            // The picture: 580 by 1260 points of 0.359 mm. The belly lies at row 150, the palm's middle in column 352. Small fish lie further forward, so that the thumb leaves their heads free.
            const float w = 580, h = 1260, size = 0.000359f, belly = 150, middle = 352; var g = body.Girth(0.5f); var s = new Shape(); var n = V(0, 0.45f, -1).normalized; float x0 = at.x - g.ahead * metres + Mathf.Max(0, 0.069f - 0.22f * metres), y0 = at.y + (g.axis - g.deep) * metres;
            int P(float x, float y, float near) => s.Point(V(x0 + (x - middle) * size, y0 - (y - belly) * size, at.z) * near, n, new Vector2(x / w, 1 - y / h));
            int i = P(0, 0, 1); P(w, 0, 1); P(w, h, 1); P(0, h, 1); s.Tri(i, i + 1, i + 2); s.Tri(i, i + 2, i + 3);
            // The thumb with the root of its glove, nearer to the eyes than the fish.
            float close = 1 - (g.wide * metres + 0.012f) / at.z; i = P(168, 2, close); P(258, 2, close); P(258, 124, close); P(214, 262, close); P(168, 262, close); s.Tri(i, i + 1, i + 2); s.Tri(i, i + 2, i + 3); s.Tri(i, i + 3, i + 4);
            var hand = Landscape.Still("carrying hand", s.Make("carrying hand", true), palm, null, false); hand.layer = WaterView.HandLayer; return hand;
        }

        /// <summary>A hand in a fingerless glove around a bar along z.</summary>
        static void Fist(Shape glove, Shape skin, Shape sleeve, float bar, int side, Vector3 elbow)
        {
            float f = 0.0092f;
            for (int i = 0; i < 4; i++)
            {
                float z = 0.045f - 0.0215f * i - (i > 0 ? 0.004f : 0), r = bar + f * 0.9f, start = -0.35f, end = i == 3 ? 3.7f : 4.1f; var a = new List<Vector3>(); var w = new List<float>(); var b = new List<Vector3>(); var bw = new List<float>();
                for (int k = 0; k <= 12; k++)
                {
                    float q = k / 12f, ang = Mathf.Lerp(start, end, q), rr = r + 0.006f * Mathf.Max(0, 1 - q * 4); var at = V(side * Mathf.Cos(ang) * rr * 1.08f, -Mathf.Sin(ang) * rr, z - 0.003f * q); float thick = f * (1.08f - 0.22f * q) * (i == 3 ? 0.88f : 1);
                    if (k <= 6) { a.Add(at); w.Add(thick * 1.13f); } if (k >= 5) { b.Add(at); bw.Add(k == 12 ? thick * 0.5f : thick); }
                }
                glove.Tube(a, w, 9, 1, 1, true); skin.Tube(b, bw, 9, 1, 1, true);
            }
            // Palm, thumb and wrist.
            glove.Tube(new[] { V(side * (bar + 0.012f), 0.012f, 0.058f), V(side * (bar + 0.017f), 0.008f, 0.035f), V(side * (bar + 0.019f), 0.004f, -0.005f), V(side * (bar + 0.017f), -0.002f, -0.045f), V(side * (bar + 0.012f), -0.012f, -0.075f) }, new[] { 0.007f, 0.0165f, 0.0205f, 0.0205f, 0.021f }, 12, 1, 1, true);
            glove.Tube(new[] { V(side * (bar + 0.012f), 0.012f, -0.03f), V(side * 0.010f, bar + 0.011f, 0.0f), V(side * 0.004f, bar + 0.010f, 0.018f) }, new[] { 0.0145f, 0.0115f, 0.0105f }, 9); skin.Tube(new[] { V(side * 0.004f, bar + 0.010f, 0.016f), V(-side * 0.001f, bar + 0.0095f, 0.040f), V(-side * 0.003f, bar + 0.0085f, 0.052f) }, new[] { 0.0095f, 0.009f, 0.004f }, 9, 1, 1, true);
            var wrist = V(side * (bar + 0.012f), -0.013f, -0.072f); var to = wrist + elbow; glove.Tube(new[] { wrist + elbow * -0.02f, wrist + elbow * 0.10f, wrist + elbow * 0.17f }, new[] { 0.0205f, 0.0225f, 0.027f }, 12);
            sleeve.Tube(new[] { wrist + elbow * 0.13f, wrist + elbow * 0.14f, wrist + elbow * 0.22f, wrist + elbow * 0.5f, to }, new[] { 0.024f, 0.034f, 0.0355f, 0.043f, 0.055f }, 14, 1, 1, true);
        }

        static GameObject MakeBait(Bait b, Transform parent)
        {
            var s = new Shape(); Color c; void Worm(float r, int coils, float len) { var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 22; i++) { float q = i / 22f; a.Add(V(0.004f + Mathf.Sin(q * coils * 6.28f) * 0.006f, 0.004f - q * len, Mathf.Cos(q * coils * 5) * 0.006f)); w.Add(r * Mathf.Sin(Mathf.Clamp01(q * 1.05f + 0.06f) * Mathf.PI) + 0.0004f); } s.Tube(a, w, 8); }
            void Ball(Vector3 at, float r, float flat = 1) { var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 8; i++) { float q = Mathf.PI * i / 8; a.Add(at - Vector3.up * Mathf.Cos(q) * r * flat); w.Add(Mathf.Sin(q) * r + 0.0001f); } s.Tube(a, w, 10); }
            switch (b)
            {
                case Bait.RedWorm: Worm(0.0018f, 2, 0.032f); c = new Color(0.42f, 0.12f, 0.10f); break; case Bait.Nightcrawler: Worm(0.003f, 2, 0.055f); c = new Color(0.36f, 0.17f, 0.15f); break; case Bait.Maggot: Worm(0.0016f, 1, 0.011f); Ball(V(0.008f, -0.006f, 0.002f), 0.0019f, 2.6f); c = new Color(0.86f, 0.80f, 0.66f); break;
                case Bait.Corn: Ball(V(0.004f, -0.008f, 0), 0.0042f, 0.8f); Ball(V(0.0075f, -0.002f, 0.001f), 0.004f, 0.8f); c = new Color(0.90f, 0.65f, 0.12f); break; case Bait.Bread: Ball(V(0.004f, -0.006f, 0), 0.0065f, 0.9f); c = new Color(0.90f, 0.86f, 0.76f); break; case Bait.Cricket: Ball(V(0.004f, -0.004f, 0), 0.0032f, 2.6f); foreach (int q in new[] { -1, 1 }) s.Tube(new[] { V(0.004f, -0.004f, 0), V(0.004f + q * 0.008f, 0.003f, 0.003f), V(0.004f + q * 0.010f, -0.012f, 0.002f) }, new[] { 0.0008f, 0.0006f, 0.0003f }, 4); c = new Color(0.16f, 0.11f, 0.06f); break;
                default: Ball(V(0.004f, -0.007f, 0), 0.0033f); Ball(V(0.008f, -0.003f, 0.001f), 0.0031f); c = new Color(0.90f, 0.32f, 0.12f); break;
            }
            return Landscape.Still("bait " + b, s.Make("bait"), Art.Plain(c, 0.45f), parent, false);
        }

        void Build(Rod rod)
        {
            madeRod = rod.Id; length = rod.Length; var s = new Shape(); var a = new List<Vector3>(); var w = new List<float>(); float thick = 0.0060f + 0.00035f * rod.Load;
            for (int i = 0; i <= Nodes; i++) { float q = i / (float)Nodes; a.Add(V(0, 0, Mathf.Lerp(0.26f, length, q))); w.Add(Mathf.Lerp(thick, 0.0011f, Mathf.Pow(q, 0.85f))); }
            s.Tube(a, w, 9); rings.Clear(); int count = 9;
            for (int i = 0; i < count; i++)
            {
                float q = 1 - Mathf.Pow(1 - (i + 1f) / count, 1.35f), z = i == count - 1 ? length : Mathf.Lerp(0.55f, length, q), r = Mathf.Lerp(0.013f, 0.0028f, Mathf.Sqrt(q)), low = Mathf.Lerp(0.026f, 0.0045f, Mathf.Sqrt(q)); rings.Add(z); rings.Add(-low);
                var c = new List<Vector3>(); var cw = new List<float>(); for (int k = 0; k <= 12; k++) { float g = Mathf.PI * 2 * k / 12; c.Add(V(Mathf.Cos(g) * r, -low + Mathf.Sin(g) * r, z)); cw.Add(Mathf.Lerp(0.0016f, 0.0007f, q)); } s.Tube(c, cw, 5);
                if (i < count - 1) foreach (int side in new[] { -1, 1 }) s.Tube(new[] { V(side * r * 0.7f, -low + r * 0.7f, z), V(0, -0.002f, z - 0.02f) }, new[] { 0.0009f, 0.0009f }, 4);
                s.Tube(new[] { V(0, 0, z - 0.03f), V(0, 0, z - 0.012f) }, new[] { Mathf.Lerp(thick, 0.0011f, Mathf.Pow(q, 0.85f)) * 1.18f, Mathf.Lerp(thick, 0.0011f, Mathf.Pow(q, 0.85f)) * 1.18f }, 8);
            }
            rest = s.P.ToArray(); restN = s.N.ToArray(); bent = new Vector3[rest.Length]; bentN = new Vector3[rest.Length]; blankMesh.Clear(); blankMesh.SetVertices(s.P); blankMesh.SetNormals(s.N); blankMesh.SetUVs(0, s.U); blankMesh.SetTriangles(s.T, 0);
        }

        void BuildFloat(Bobber b)
        {
            madeFloat = b.Id; foreach (Transform x in bobber) Object.Destroy(x.gameObject); float k = 0.75f + 0.035f * b.Shot; var body = new Shape(); var tip = new Shape(); var band = new Shape();
            float fat = b.Id == "float_cork" ? 0.012f : b.Id == "float_waggler" ? 0.006f : b.Id == "float_quill" ? 0.0042f : 0.0035f;
            body.Tube(new[] { V(0, -0.17f, 0) * k, V(0, -0.12f, 0) * k, V(0, -0.075f, 0) * k, V(0, -0.03f, 0) * k, V(0, 0.004f, 0) * k }, new[] { 0.0012f, 0.0018f, fat, fat * 0.9f, 0.0022f }, 12, 1, 1, true);
            band.Tube(new[] { V(0, 0.004f, 0) * k, V(0, 0.024f, 0) * k }, new[] { 0.0022f, 0.0021f }, 10, 1, 1, true); tip.Tube(new[] { V(0, 0.024f, 0) * k, V(0, 0.068f, 0) * k, V(0, 0.070f, 0) * k }, new[] { 0.0030f, 0.0030f, 0.0016f }, 10, 1, 1, true);
            Landscape.Still("body", body.Make("body"), Art.Plain(b.Id == "float_cork" ? new Color(0.50f, 0.34f, 0.19f) : new Color(0.13f, 0.17f, 0.11f), 0.35f), bobber, false); Landscape.Still("band", band.Make("band"), Art.Plain(new Color(0.02f, 0.02f, 0.02f), 0.4f), bobber, false); Landscape.Still("tip", tip.Make("tip"), Art.Plain(new Color(2.2f, 0.42f, 0.05f), 0.5f), bobber, false);
        }

        /// <summary>Holds the rod for this frame. Comes before the model moves on, because it needs the tip.</summary>
        public void Hold(float dt, Walker who, Trip trip, bool raise, float power, bool threw)
        {
            if (trip.Rod.Id != madeRod) Build(trip.Rod.Kind); if (trip.Rig.FloatId != madeFloat) BuildFloat(trip.Rig.Float);
            if (!begun) { yaw = who.Yaw; pitch = who.Pitch; }
            yaw = Mathf.LerpAngle(yaw, who.Yaw, 1 - Mathf.Exp(-dt * 11)); pitch = Mathf.Lerp(pitch, who.Pitch, 1 - Mathf.Exp(-dt * 11));
            Raised = Mathf.MoveTowards(Raised, raise ? 1 : 0, dt * (raise ? Raised < 0.45f ? 4.5f : 1.8f : 1.6f)); if (threw) forward = 1; forward = Mathf.MoveTowards(forward, 0, dt * 1.5f); Back = Mathf.MoveTowards(Back, power > 0 ? 0.35f + 0.65f * power : 0, dt * (power > 0 ? 3 : 7));
            float low = trip.Doing == Doing.Fighting ? 34 : trip.Doing == Doing.Ready ? 38 : 20, angle = Mathf.Lerp(low, 74, Mathf.SmoothStep(0, 1, Raised)); angle = Mathf.Lerp(angle, 128, Mathf.SmoothStep(0, 1, Back)); angle = Mathf.Lerp(angle, 8, Mathf.Sin(forward * Mathf.PI) * 0.9f);
            var body = Quaternion.Euler(Mathf.Clamp(pitch, -50, 60) * 0.55f, yaw, 0); var level = Quaternion.Euler(Mathf.Clamp(pitch, -40, 55) * 0.35f, yaw, 0);
            gripAt = who.Eye.transform.position + body * new Vector3(0.205f - 0.03f * Raised + 0.07f * Back, -0.315f + 0.05f * Raised + 0.20f * Back, 0.50f - 0.06f * Raised - 0.28f * Back);
            var turn = level * Quaternion.Euler(-angle, -2.4f + 4 * Back, 0); Axis = turn * Vector3.forward; up = turn * Vector3.up; Tip = gripAt + Axis * trip.Rod.Kind.Length;
            grip.transform.SetPositionAndRotation(gripAt, turn); if (!begun) { begun = true; BentTip = Tip; hang = Tip + Vector3.down * 0.9f; }
        }

        /// <summary>Draws everything where the model has put it.</summary>
        public void Show(float dt, Trip trip, Camera eye, float wind)
        {
            // How hard the line pulls the tip, and from where.
            Vector3 end = trip.Doing == Doing.Ready || trip.Doing == Doing.Landed ? hang : trip.Doing == Doing.Fighting ? U(trip.Fight.At) : U(trip.Float); float want;
            switch (trip.Doing) { case Doing.Fighting: want = trip.Fight.Pull / 9.81f; break; case Doing.Casting: want = 0.35f * Mathf.Clamp01(1 - trip.Flight * 2); break; case Doing.Waiting: want = 0.05f + (wind > 0 ? 0.12f : 0); break; default: want = trip.Rig.Float.Shot * 0.006f + Back * 0.5f; break; }
            pull = Mathf.Lerp(pull, want, 1 - Mathf.Exp(-dt * 16)); var way = (end - BentTip).normalized; if (Back > 0.3f) way = -Axis + up * 0.4f; force = Vector3.Slerp(force == Vector3.zero ? way : force, way, 1 - Mathf.Exp(-dt * 12));
            float k = 0.88f * trip.Rod.Kind.Give / 0.34f * Mathf.Min(1.7f, pull / trip.Rod.Kind.Load) + 0.012f, step = (length - 0.26f) / Nodes; var side = force - Axis * Vector3.Dot(force, Axis); side += Vector3.down * 0.02f;
            nodes[0] = gripAt + Axis * 0.26f; for (int i = 0; i <= Nodes; i++) { float q = i / (float)Nodes; ways[i] = (Axis + (side + force * 0.3f * Mathf.Min(1, k)) * (k * 1.25f * Mathf.Pow(q, 1.6f))).normalized; if (i > 0) nodes[i] = nodes[i - 1] + (ways[i - 1] + ways[i]).normalized * step; }
            for (int i = 0; i < rest.Length; i++)
            {
                float f = Mathf.Clamp((rest[i].z - 0.26f) / step, 0, Nodes - 0.001f); int a = (int)f; f -= a; var z = Vector3.Lerp(ways[a], ways[a + 1], f).normalized; var x = Vector3.Cross(up, z).normalized; var y = Vector3.Cross(z, x);
                float over = rest[i].z - 0.26f - (a + f) * step; bent[i] = Vector3.Lerp(nodes[a], nodes[a + 1], f) + x * rest[i].x + y * rest[i].y + z * over; bentN[i] = x * restN[i].x + y * restN[i].y + z * restN[i].z;
            }
            blankMesh.vertices = bent; blankMesh.normals = bentN; blankMesh.bounds = new Bounds(gripAt, Vector3.one * 14); BentTip = nodes[Nodes];

            // The reel turns, and the left hand with it.
            float slip = trip.Fight?.Slip ?? 0; turned += dt * wind * 640; crank.transform.localRotation = Quaternion.Euler(turned, 0, 0); rotor.transform.localRotation = Quaternion.Euler(0, 0, turned * 5.1f);
            cranking = Mathf.MoveTowards(cranking, wind > 0 || trip.Doing == Doing.Fighting ? 1 : 0, dt * 4); float reach = Mathf.SmoothStep(0, 1, cranking); var knob = crank.transform.TransformPoint(new Vector3(-0.043f, -0.05f, 0)); var away = grip.transform.TransformPoint(new Vector3(-0.24f, -0.42f, -0.22f));
            left.transform.SetPositionAndRotation(Vector3.Lerp(away, knob, reach), grip.transform.rotation * Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, 200)); left.SetActive(cranking > 0.02f);

            Line(dt, trip, eye); lineSkin.renderQueue = 3100;
        }

        void Line(float dt, Trip trip, Camera eye)
        {
            path.Clear(); path.Add(grip.transform.TransformPoint(new Vector3(0, -0.063f, 0.075f))); float step = (length - 0.26f) / Nodes;
            for (int i = 0; i < rings.Count; i += 2) { float f = Mathf.Clamp((rings[i] - 0.26f) / step, 0, Nodes); int a = Mathf.Min((int)f, Nodes - 1); var z = ways[a]; var x = Vector3.Cross(up, z).normalized; path.Add(Vector3.Lerp(nodes[a], nodes[a + 1], f - a) + Vector3.Cross(z, x) * rings[i + 1]); }
            var from = path[path.Count - 1]; float view = eye.fieldOfView / Walker.Wide, far; InWater = false; bool idle = trip.Doing == Doing.Ready || trip.Doing == Doing.Landed; baits[trip.Rig.Bait].SetActive(true); for (int i = 0; i < baits.Length; i++) baits[i].SetActive(i == trip.Rig.Bait && trip.Baited);
            if (idle)
            {
                // The rig hangs from the tip and swings.
                float len = trip.Doing == Doing.Landed ? 1.2f : 1.0f; hangSpeed += Vector3.down * 9.8f * dt; hangSpeed *= Mathf.Exp(-dt * 0.9f); var next = hang + hangSpeed * dt; var off = next - from; if (off.magnitude > 6) off = Vector3.down * len; next = from + off.normalized * len; hangSpeed = Vector3.ClampMagnitude((next - hang) / Mathf.Max(dt, 1e-4f), 8); hang = next;
                path.Add(hang); Float(hang, Quaternion.FromToRotation(Vector3.up, (from - hang).normalized), 1); float low = Mathf.Min(1.0f, trip.Rig.Depth); var h = hang + ((hang - from).normalized * 0.6f + Vector3.down * 0.4f).normalized * low; float ground = Landscape.Floor(h.x, h.z) + 0.03f; if (h.y < ground) h.y = ground; path.Add(h); hook.gameObject.SetActive(!trip.LostHook); bobber.gameObject.SetActive(!trip.LostFloat); hook.SetPositionAndRotation(h, Quaternion.Euler(0, eye.transform.eulerAngles.y, 0)); hook.localScale = Vector3.one * 1.6f;
            }
            else if (trip.Doing == Doing.Casting) { var f = U(trip.Float); Sag(from, f, 0.6f + 0.05f * Vector3.Distance(from, f), -10); bobber.gameObject.SetActive(true); Float(f, Quaternion.FromToRotation(Vector3.up, (from - f).normalized), 1.3f); hook.gameObject.SetActive(false); hang = f; hangSpeed = Vector3.zero; }
            else if (trip.Doing == Doing.Waiting)
            {
                var f = U(trip.Float); far = Vector3.Distance(f, eye.transform.position); float size = Mathf.Clamp(far / 4 * view, 1, 5), bob = 0.004f * Mathf.Sin(Time.time * 2.1f) + 0.003f * Mathf.Sin(Time.time * 3.7f + 1); Entry = f; InWater = true;
                var lean = new Vector3(from.x - f.x, 0, from.z - f.z).normalized; var q = Quaternion.AngleAxis(trip.Tilt * 84 + 4 * Mathf.Sin(Time.time * 1.7f), Vector3.Cross(Vector3.up, -lean)); bobber.gameObject.SetActive(true); Float(f + Vector3.up * (bob - trip.Dip * Mathf.Max(1, size * 0.6f)), q, size); hook.gameObject.SetActive(false);
                Sag(from, f + Vector3.up * 0.004f, Mathf.Max(0.02f, trip.LineOut - Vector3.Distance(from, f)), 0.006f); hang = f; hangSpeed = Vector3.zero;
            }
            else
            {
                var f = U(trip.Fight.At); InWater = f.y < 0 && from.y > 0; Entry = InWater ? Vector3.Lerp(from, f, from.y / (from.y - f.y)) : f; float slack = Mathf.Max(0, trip.Fight.LineOut - Vector3.Distance(from, f)); Sag(from, InWater ? Entry : f, 0.004f + slack, 0.004f);
                var b = U(trip.Float); bool over = b.y > 0; bobber.gameObject.SetActive(over); if (over) Float(b, Quaternion.FromToRotation(Vector3.up, (from - b).normalized), Mathf.Clamp(Vector3.Distance(b, eye.transform.position) / 6 * view, 1, 2.5f)); hook.gameObject.SetActive(false); hang = f; hangSpeed = Vector3.zero;
            }
            Ribbon(eye, trip.Reel.Line.Thick / 1000);
        }

        void Float(Vector3 at, Quaternion q, float size) { bobber.SetPositionAndRotation(at, q); bobber.localScale = Vector3.one * size; }

        /// <summary>Line that is longer than the way hangs through, and lies down on the water.</summary>
        void Sag(Vector3 a, Vector3 b, float slack, float floor)
        {
            float span = Vector3.Distance(a, b), deep = Mathf.Min(span * 0.45f, Mathf.Sqrt(0.375f * span * slack)) + span * 0.004f; const int n = 28;
            for (int i = 1; i <= n; i++) { float q = i / (float)n; var v = Vector3.Lerp(a, b, q) + Vector3.down * (4 * q * (1 - q) * deep); if (v.y < floor) v.y = floor; path.Add(v); }
        }

        void Ribbon(Camera eye, float thick)
        {
            p.Clear(); c.Clear(); t.Clear(); var at = eye.transform.position; float pixel = 2 * Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Max(200, eye.pixelHeight) * Mathf.Max(1, eye.pixelHeight / 1080f);
            for (int i = 0; i < path.Count; i++)
            {
                var dir = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]; var to = path[i] - at; float d = Mathf.Max(0.05f, to.magnitude), w = Mathf.Max(thick * 2, pixel * d * 0.9f); var side = Vector3.Cross(dir, to).normalized * w * 0.5f;
                p.Add(path[i] - side); p.Add(path[i] + side); var colour = new Color(1, 1, 1, Mathf.Clamp(0.30f + thick * 2.2f / w, 0.34f, 0.85f)); c.Add(colour); c.Add(colour); if (i > 0) { int b = i * 2; t.Add(b - 2); t.Add(b - 1); t.Add(b); t.Add(b); t.Add(b - 1); t.Add(b + 1); }
            }
            line.Clear(); line.SetVertices(p); line.SetColors(c); line.SetTriangles(t, 0); line.bounds = new Bounds(at, Vector3.one * 200);
        }

        /// <summary>Hides the hands and the rod, as when a fish is held up.</summary>
        public void Visible(bool on) { blank.SetActive(on); grip.SetActive(on); if (!on) left.SetActive(false); }
    }
}
