using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>
    /// A black-tailed deer, as they live between the Cascades and the sea: a doe, or now and then a young buck. She walks as
    /// deer do, one foot after the other, each foot staying where it was set down; and flees in long bounds, landing on all
    /// four feet at once.
    /// </summary>
    public sealed class DeerView
    {
        // The bones, in the order in which Shape makes them.
        const int Hips = 0, Loin = 1, Chest = 2, Neck = 3, Head = 7, EarL = 8, Tail = 10, Shoulder = 12, Fore = 14, Shin = 16, Hoof = 18, Thigh = 20, Calf = 22, Heel = 24, Back = 26;
        static readonly Vector3 poll = new Vector3(0, 1.205f, 0.585f), nose = new Vector3(0, 1.10f, 0.815f), ear = new Vector3(0.036f, 1.262f, 0.578f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Above(Vector3 way) => Vector3.Cross(way, Vector3.right);

        public static Mould Shape(bool buck)
        {
            var m = new Mould(); int J(string n, Vector3 a, Vector3 b, float hair = 1) => m.Joint(n, a, b, Above(b - a), hair); void Two(string n, Vector3 a, Vector3 b, float hair = 1) { J(n + " left", Mould.Other(a), Mould.Other(b), hair); J(n + " right", a, b, hair); }
            J("hips", V(0, .80f, -.16f), V(0, .80f, -.46f)); J("loin", V(0, .80f, .08f), V(0, .80f, -.16f)); J("chest", V(0, .79f, .36f), V(0, .79f, .08f));
            J("neck 1", V(0, .78f, .30f), V(0, .88f, .40f), -1); J("neck 2", V(0, .88f, .40f), V(0, .99f, .475f), -1); J("neck 3", V(0, .99f, .475f), V(0, 1.10f, .535f), -1); J("neck 4", V(0, 1.10f, .535f), poll, -1); J("head", poll, nose, -1);
            Two("ear", ear, ear + V(.72f, .66f, -.12f).normalized * .1f); J("tail 1", V(0, .835f, -.455f), V(0, .765f, -.505f)); J("tail 2", V(0, .765f, -.505f), V(0, .68f, -.525f));
            Two("shoulder", V(.055f, .87f, .16f), V(.074f, .56f, .265f)); Two("forearm", V(.074f, .56f, .265f), V(.066f, .325f, .292f)); Two("shin", V(.066f, .325f, .292f), V(.066f, .100f, .287f)); Two("hoof", V(.066f, .100f, .287f), V(.066f, .012f, .325f));
            Two("thigh", V(.060f, .78f, -.29f), V(.084f, .575f, -.185f)); Two("calf", V(.084f, .575f, -.185f), V(.066f, .355f, -.405f)); Two("heel", V(.066f, .355f, -.405f), V(.066f, .100f, -.365f)); Two("back hoof", V(.066f, .100f, -.365f), V(.066f, .012f, -.325f));

            // The barrel, the back, the belly, and the hollow of the flank.
            m.Add(Chest, V(0, .715f, .245f), V(0, .725f, .06f), .178f, .172f, .60f, .05f); m.Add(Loin, V(0, .715f, .06f), V(0, .728f, -.15f), .172f, .142f, .70f, .06f); m.Add(Loin, V(0, .665f, .08f), V(0, .690f, -.12f), .120f, .110f, .92f, .06f);
            m.Add(Chest, V(0, .835f, .22f), V(0, .835f, .05f), .062f, .070f, .72f, .06f); m.Add(Loin, V(0, .832f, .05f), V(0, .842f, -.18f), .070f, .078f, .85f, .06f); m.Add(Hips, V(0, .800f, -.20f), V(0, .785f, -.37f), .128f, .098f, .76f, .06f);
            m.Add(Chest, V(0, .675f, .355f), V(0, .615f, .235f), .085f, .080f, .70f, .05f);
            // The neck, thin for a doe, and the throat.
            m.Add(Neck, V(0, .765f, .325f), V(0, .875f, .405f), .128f, .098f, .60f, .06f); m.Add(Neck + 1, V(0, .875f, .405f), V(0, .985f, .475f), .097f, .077f, .66f, .04f); m.Add(Neck + 2, V(0, .985f, .475f), V(0, 1.095f, .532f), .076f, .064f, .74f, .03f); m.Add(Neck + 3, V(0, 1.095f, .532f), V(0, 1.185f, .578f), .063f, .056f, .82f, .03f);
            // The head: skull, cheeks, the long muzzle, jaw, brows.
            m.Add(Head, V(0, 1.213f, .588f), V(0, 1.190f, .660f), .053f, .048f, .94f, .03f); m.Add(Head, V(0, 1.183f, .665f), V(0, 1.112f, .795f), .041f, .0235f, .80f, .03f); m.Add(Head, V(0, 1.150f, .628f), V(0, 1.098f, .762f), .040f, .018f, .62f, .025f); m.Add(Head, V(0, 1.113f, .800f), V(0, 1.108f, .812f), .0225f, .0190f, 1.08f, .02f); m.Add(Head, V(0, 1.094f, .762f), V(0, 1.090f, .788f), .0150f, .0120f, .95f, .012f);
            m.Pair(Head, Head, V(.028f, 1.224f, .640f), V(.031f, 1.215f, .672f), .0200f, .0170f, 1, .02f); m.Pair(Head, Head, V(.030f, 1.170f, .622f), V(.024f, 1.150f, .690f), .0260f, .0180f, .7f, .02f); m.Pair(Head, Head, V(.0430f, 1.201f, .667f), V(.0440f, 1.199f, .669f), .0105f, .0105f, 1, .012f, true);
            // The tail hangs, black outside and white below.
            m.Add(Tail, V(0, .832f, -.450f), V(0, .770f, -.500f), .030f, .030f, 1.15f, .03f); m.Add(Tail + 1, V(0, .770f, -.500f), V(0, .690f, -.523f), .030f, .018f, 1.25f, .02f);
            // Fore legs.
            void Legs(int bone, Vector3 a, Vector3 b, float ra, float rb, float flat, float soft) => m.Pair(bone, bone + 1, a, b, ra, rb, flat, soft);
            Legs(Shoulder, V(.050f, .820f, .205f), V(.066f, .655f, .325f), .080f, .078f, .46f, .05f); Legs(Shoulder, V(.064f, .670f, .300f), V(.072f, .560f, .262f), .078f, .052f, .56f, .04f); Legs(Fore, V(.073f, .565f, .268f), V(.068f, .440f, .285f), .046f, .031f, .78f, .03f); Legs(Fore, V(.068f, .440f, .285f), V(.066f, .345f, .292f), .030f, .0225f, .85f, .02f);
            Legs(Shin, V(.066f, .345f, .294f), V(.066f, .300f, .292f), .0235f, .0205f, .95f, .012f); Legs(Shin, V(.066f, .300f, .290f), V(.066f, .125f, .286f), .0170f, .0145f, .88f, .010f); Legs(Shin, V(.066f, .112f, .283f), V(.066f, .097f, .284f), .0185f, .0185f, .95f, .012f); Legs(Hoof, V(.066f, .097f, .287f), V(.066f, .050f, .308f), .0160f, .0165f, 1, .010f);
            foreach (int bone in new[] { Hoof, Back }) { float z = bone == Hoof ? 0 : -.650f; foreach (float side in new[] { -.0095f, .0095f }) Legs(bone, V(.066f + side, .040f, .310f + z), V(.066f + side * 1.05f, .0110f, .338f + z), .0145f, .0085f, .80f, .004f); Legs(bone, V(.066f, .088f, .268f + z), V(.066f, .080f, .264f + z), .0070f, .0055f, 1.5f, .006f); }
            // Hind legs: the big thigh, the thin calf with its sinew, the heel high above the ground.
            Legs(Thigh, V(.046f, .775f, -.290f), V(.072f, .615f, -.205f), .125f, .072f, .52f, .05f); Legs(Thigh, V(.046f, .765f, -.365f), V(.062f, .600f, -.330f), .085f, .052f, .56f, .05f); Legs(Calf, V(.080f, .590f, -.215f), V(.070f, .450f, -.335f), .064f, .036f, .62f, .04f); Legs(Calf, V(.070f, .450f, -.335f), V(.066f, .365f, -.402f), .035f, .0235f, .78f, .02f);
            Legs(Heel, V(.066f, .385f, -.432f), V(.066f, .330f, -.410f), .0140f, .0220f, .85f, .014f); Legs(Heel, V(.066f, .325f, -.402f), V(.066f, .125f, -.369f), .0195f, .0155f, .85f, .010f); Legs(Heel, V(.066f, .112f, -.368f), V(.066f, .097f, -.367f), .0190f, .0190f, .95f, .012f); Legs(Back, V(.066f, .097f, -.364f), V(.066f, .050f, -.342f), .0165f, .0165f, 1, .010f);

            m.Paint = Coat;
            m.Cast(V(-.17f, .40f, -.58f), V(.17f, 1.05f, .50f), .0135f); m.Cast(V(-.12f, .885f, .44f), V(.12f, 1.32f, .86f), .0062f); m.Cast(V(-.12f, 0, .20f), V(.12f, .425f, .40f), .0066f); m.Cast(V(-.12f, 0, -.48f), V(.12f, .425f, -.25f), .0066f);
            Ears(m); foreach (float x in new[] { -1f, 1f }) { m.Ball(Head, V(x * .0365f, 1.2005f, .6655f), .0148f, new Color(.006f, .0045f, .0035f, 0), new Vector4(1, 1, 0, 0)); }
            if (buck) Antlers(m); return m;
        }

        static Color C(int r, int g, int b, float fur = 1) { float L(int v) => Mathf.Pow(v / 255f, 2.2f); return new Color(L(r), L(g), L(b), fur); }

        /// <summary>The coat in autumn: grey-brown, darker along the back, pale throat, belly and inner legs, a dark brow, a black tail.</summary>
        static void Coat(Vector3 p, Vector3 n, int bone, ref Color c, ref Vector4 more)
        {
            float S(float a, float b, float x) => M.Smooth(a, b, x); var back = C(96, 80, 64); var flank = C(127, 106, 84); var pale = C(196, 184, 164); var leg = C(134, 104, 76); float x = Mathf.Abs(p.x);
            if (bone >= Shoulder || p.y < .56f && bone < Neck)
            {
                bool hind = p.z < 0; float low = S(.62f, .42f, p.y); c = Color.Lerp(Color.Lerp(flank, C(120, 98, 76), .3f), leg, low); float inside = S(.1f, .8f, -n.x * Mathf.Sign(p.x)) * S(.18f, .42f, p.y); c = Color.Lerp(c, pale, inside * .8f); if (hind) c = Color.Lerp(c, C(108, 86, 64), S(.2f, .9f, -n.z) * S(.5f, .3f, p.y) * .5f); else c = Color.Lerp(c, C(98, 76, 56), S(.3f, 1, n.z) * low * .55f);
                // A tuft on the outside of the shin of the hind leg, and the dark hoofs.
                if (hind && p.y < .32f && p.y > .20f && n.x * p.x > 0) c = Color.Lerp(c, C(88, 68, 50), .5f); c.a = Mathf.Lerp(1, .38f, S(.6f, .3f, p.y)); float hoof = S(.046f, .034f, p.y - (p.z > 0 ? (.33f - p.z) : (-.32f - p.z)) * .45f); if (p.y < .06f) { c = Color.Lerp(c, C(34, 29, 25, 0), hoof); more.x = .35f * hoof; } if (p.y > .60f) c = Color.Lerp(c, Color.Lerp(flank, back, S(.7f, .86f, p.y)), S(.60f, .74f, p.y)); c.a = Mathf.Max(0, c.a * (1 - hoof * S(.06f, .05f, p.y))); return;
            }
            if (bone == Head)
            {
                float along = Vector3.Dot(p - poll, (nose - poll).normalized) / .253f; var way = (nose - poll).normalized; float up = Vector3.Dot(p - poll, Vector3.Cross(way, Vector3.right)); c = Color.Lerp(C(118, 100, 80), C(138, 124, 108), S(.35f, .75f, along)); c = Color.Lerp(c, C(72, 57, 44), S(.022f, .046f, up) * S(-.05f, .1f, along) * S(.62f, .38f, along)); c = Color.Lerp(c, pale, S(-.012f, -.034f, up) * .85f * S(-.1f, .15f, along)); c = Color.Lerp(c, C(188, 178, 162), S(.74f, .84f, along) * .85f);
                // The dark spot at the side of the lower lip, the pale ring around the eye, the nose.
                float spot = S(.030f, .012f, Vector3.Distance(new Vector3(x, p.y, p.z), V(.014f, 1.098f, .782f))); c = Color.Lerp(c, C(52, 44, 38), spot * .7f); float eye = Vector3.Distance(new Vector3(x, p.y, p.z), V(.044f, 1.2005f, .6675f)); c = Color.Lerp(c, C(186, 172, 150), S(.034f, .022f, eye) * .65f); c = Color.Lerp(c, C(40, 32, 27, 0), S(.0195f, .0165f, eye)); float wet = S(.955f, .985f, along) * S(-.030f, -.018f, up); c = Color.Lerp(c, C(24, 21, 20, 0), wet); more.x = wet * .45f; c.a = Mathf.Lerp(.55f, .25f, S(.3f, .8f, along)) * (1 - wet) * S(.018f, .026f, eye); return;
            }
            if (bone >= Neck && bone < Head)
            {
                // The front of the neck turns forward and down as it rises.
                var up2 = V(0, .82f, .57f); var front = V(0, -.57f, .82f); float throat = Vector3.Dot(n, front), high = S(.98f, 1.16f, p.y); c = Color.Lerp(flank, back, S(.2f, -.7f, throat) * .8f); c = Color.Lerp(c, pale, S(.25f, .75f, throat) * high * .95f); c = Color.Lerp(c, C(104, 86, 68), S(.3f, .9f, throat) * (1 - high) * .6f); c.a = 1.1f; return;
            }
            if (bone == Tail || bone == Tail + 1) { c = n.z < -.05f || n.y > .45f ? C(38, 31, 26) : pale; c = Color.Lerp(flank, c, S(.80f, .77f, p.y)); c.a = 1.6f; return; }
            {
                float up = n.y; c = Color.Lerp(flank, back, S(.05f, .75f, up)); c = Color.Lerp(c, C(74, 61, 49), S(.9f, .99f, up) * S(.026f, .010f, x)); c = Color.Lerp(c, C(112, 90, 70), S(.25f, .40f, p.z) * .5f); c = Color.Lerp(c, pale, S(-.45f, -.85f, up) * S(.30f, .18f, p.z)); c = Color.Lerp(c, pale, S(-.42f, -.47f, p.z) * S(.060f, .040f, x) * S(.60f, .66f, p.y) * .85f); c.a = 1;
            }
        }

        /// <summary>Large cupped ears, three quarters as long as the head: grey and dark-edged outside, with long pale hair inside.</summary>
        static void Ears(Mould m)
        {
            foreach (int side in new[] { -1, 1 })
            {
                const int rows = 13, cols = 9; var root = V(ear.x * side, ear.y, ear.z); var way = V(.72f * side, .66f, -.12f).normalized; var open = V(.28f * side, .02f, 1); open = (open - way * Vector3.Dot(open, way)).normalized; var wide = Vector3.Cross(way, open).normalized; const float tall = .192f; int bone = side < 0 ? EarL : EarL + 1; var mid = new Vector3[rows, cols]; var at = new int[2, rows, cols];
                for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) { float t = j / (rows - 1f), u = i / (cols - 1f) * 2 - 1, w = Mathf.Lerp(.017f, 0, 0) * (1 - t) + .046f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(.10f + t * .885f)), .72f) * Mathf.Lerp(.75f, 1, S(t * 3)); w = Mathf.Max(w, .002f); float cup = Mathf.Lerp(1.25f, .42f, S(t * 1.4f)), a = u * cup * 1.25f; mid[j, i] = root + way * (tall * t - .012f) + wide * (Mathf.Sin(a) / Mathf.Max(.2f, cup * 1.25f) * w) + open * ((1 - Mathf.Cos(a)) / Mathf.Max(.2f, cup * 1.25f) * w * 1.1f) - open * (.016f * t * t); }
                float S(float v) => M.Smooth(0, 1, v);
                for (int f = 0; f < 2; f++) for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++)
                {
                    var du = mid[j, Mathf.Min(i + 1, cols - 1)] - mid[j, Mathf.Max(i - 1, 0)]; var dv = mid[Mathf.Min(j + 1, rows - 1), i] - mid[Mathf.Max(j - 1, 0), i]; var n = Vector3.Cross(du, dv).normalized; if (Vector3.Dot(n, open) < 0) n = -n; float t = j / (rows - 1f), u = Mathf.Abs(i / (cols - 1f) * 2 - 1); Color c = f == 0 ? Color.Lerp(C(206, 196, 178, 1.1f), C(150, 126, 106, .5f), M.Smooth(.45f, 0, u) * M.Smooth(.15f, .4f, t)) : Color.Lerp(C(112, 96, 80, .5f), C(92, 78, 65, .5f), t); c = Color.Lerp(c, C(48, 40, 34, .3f), M.Smooth(.80f, 1, Mathf.Max(u, M.Smooth(.75f, 1, t))) * (f == 0 ? .7f : .85f)); at[f, j, i] = m.Point(mid[j, i] + n * (f == 0 ? 0 : -.0035f) , f == 0 ? n : -n, way, c, new Vector4(0, f == 0 ? Mathf.Lerp(.35f, .9f, t) : 1, .8f, 0), bone);
                }
                for (int f = 0; f < 2; f++) for (int j = 0; j < rows - 1; j++) for (int i = 0; i < cols - 1; i++) { m.Tri(at[f, j, i], at[f, j, i + 1], at[f, j + 1, i + 1]); m.Tri(at[f, j, i], at[f, j + 1, i + 1], at[f, j + 1, i]); }
            }
        }

        /// <summary>The antlers of a buck in his third year: a beam that forks once, and forks again.</summary>
        static void Antlers(Mould m)
        {
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 P(float x, float y, float z) => V(x * s, y, z); System.Func<float, Color> tone = t => Color.Lerp(C(92, 74, 56, 0), C(196, 180, 150, 0), M.Smooth(.35f, 1, t)); var bone = new Vector4(.12f, 1, 0, 0);
                void Beam(float r0, float r1, params Vector3[] path) { var p = new List<Vector3>(); var r = new List<float>(); int n = path.Length - 1; for (int i = 0; i <= n * 4; i++) { float t = i / 4f; int k = Mathf.Min((int)t, n - 1); float f = t - k; Vector3 a = path[Mathf.Max(0, k - 1)], b = path[k], c = path[k + 1], d = path[Mathf.Min(n, k + 2)]; p.Add(.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f)); r.Add(Mathf.Lerp(r0, r1, i / (n * 4f))); } m.Horn(Head, p, r, tone, bone); }
                Beam(.0125f, .0080f, P(.030f, 1.245f, .612f), P(.046f, 1.290f, .592f), P(.085f, 1.345f, .555f), P(.128f, 1.405f, .548f)); Beam(.0080f, .0022f, P(.128f, 1.405f, .548f), P(.150f, 1.470f, .580f), P(.140f, 1.545f, .620f)); Beam(.0075f, .0022f, P(.128f, 1.405f, .548f), P(.178f, 1.450f, .520f), P(.200f, 1.520f, .505f)); Beam(.0060f, .0020f, P(.052f, 1.300f, .588f), P(.050f, 1.330f, .600f), P(.046f, 1.352f, .618f));
            }
        }

        // ---- moving ----

        readonly Body body; bool fresh = true; readonly Vector3[] feet = new Vector3[4], from = new Vector3[4]; readonly float[] swing = new float[4], lasts = new float[4]; float gait, low, bow, turn, tilt, glance, glanceIn, alert, flick, flickIn, leap, height, front, hind, pace, wag, yawWas, bend; readonly Rand r = new Rand(31);
        static readonly float[] order = { 0.25f, 0.75f, 0, 0.5f };   // left fore, right fore, left hind, right hind
        /// <summary>What was heard in this frame: a step, a landing on four feet.</summary>
        public Vector3? Stepped; public Vector3? Landed; public Vector3 At { get; private set; }

        public DeerView(Mould m) { body = new Body("deer", m, 0.011f, 7); }
        public void Rehearse(Camera eye) => body.Rehearse(eye);
        public void Hide() { if (body.Thing.activeSelf) body.Thing.SetActive(false); fresh = true; }

        static Vector3 Swing(Vector3 v, float a) => V(v.x, v.y * Mathf.Cos(a) + v.z * Mathf.Sin(a), -v.y * Mathf.Sin(a) + v.z * Mathf.Cos(a));
        static Vector3 Knee(Vector3 a, Vector3 c, float l1, float l2, float pole) { var d = c - a; float far = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .001f, l1 + l2 - .0005f); d = d.normalized; float x = (l1 * l1 - l2 * l2 + far * far) / (2 * far), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x)); var side = V(0, 0, pole); side = (side - d * Vector3.Dot(side, d)).normalized; return a + d * x + side * h; }

        public void Show(DeerWay way, float dt, Camera eye, float time)
        {
            Stepped = Landed = null; var m = way.Now; float yaw = m.Yaw * Mathf.Rad2Deg; var turnTo = Quaternion.Euler(0, yaw, 0); Vector3 ahead = turnTo * Vector3.forward, right = turnTo * Vector3.right, at = V(m.At.X, 0, m.At.Y); float G(Vector3 p) => Mathf.Max(-.5f, Lake.Ground(p.x, p.z)); float ease(float k) => 1 - Mathf.Exp(-dt * k);
            float gf = G(at + ahead * .3f), gh = G(at - ahead * .34f); if (fresh) { front = gf; hind = gh; low = bow = turn = alert = leap = height = bend = 0; pace = m.Speed; yawWas = yaw; if (!body.Thing.activeSelf) body.Thing.SetActive(true); } front = Mathf.Lerp(front, gf, ease(9)); hind = Mathf.Lerp(hind, gh, ease(9)); float ground = (front + hind) / 2; at.y = ground; At = at + Vector3.up * .8f;
            pace = Mathf.Lerp(pace, m.Speed, ease(8)); bend = Mathf.Lerp(bend, Mathf.Clamp(Mathf.DeltaAngle(yawWas, yaw) / Mathf.Max(dt, .001f), -90, 90) * .22f, ease(4)); yawWas = yaw; bool runs = way.Runs && way.Run > .12f;

            // ---- the bounds of a frightened one ----
            float air = -1, press = 0, rear = 0; if (runs) { const float round = .66f, touch = .12f; float was = leap; leap += dt; if (Mathf.Floor(was / round) != Mathf.Floor(leap / round)) Landed = at; float u = Mathf.Repeat(leap, round); if (u < touch) press = Mathf.Sin(u / touch * Mathf.PI) * .09f; else { air = (u - touch) / (round - touch); height = .46f * 4 * air * (1 - air); rear = Mathf.Lerp(-9, 8, air); } if (u < touch) height = 0; } else { height = 0; leap = .58f; }

            // ---- where the body is ----
            var doing = m.Does; bool down = !runs && !way.Stares && (doing == DeerWay.Doing.Drink || doing == DeerWay.Doing.Browse); low = Mathf.MoveTowards(low, down ? 1 : 0, dt / (way.Stares || runs ? .45f : 1.25f)); bow = M.Smooth(0, 1, low); alert = Mathf.Lerp(alert, way.Stares || runs || doing == DeerWay.Doing.Look ? 1 : 0, ease(4));
            float walk = Mathf.Clamp01(pace / .8f), sway = gait * 6.2832f; float bobF = -.010f * walk * Mathf.Cos(2 * sway + 1.2f), bobH = -.012f * walk * Mathf.Cos(2 * sway - .4f), drop = .085f * bow * (doing == DeerWay.Doing.Drink || low < 1 ? 1 : .8f);
            Vector3 mid = V(0, .80f + (bobF + bobH) / 2 - drop / 2 - press + height, -.03f + .02f * bow), pivot = V(0, .80f, -.03f); float slope = Mathf.Atan2(front - hind + bobF - bobH - drop, .62f) * Mathf.Rad2Deg; var pitch = Quaternion.Euler(-slope + rear, 0, 1.6f * walk * Mathf.Sin(sway)); float breath = .0035f * Mathf.Sin(time * (runs ? 9 : 2.1f));
            Vector3 B(Vector3 p) { var q = p - pivot; float z = q.z; q = Quaternion.Euler(0, bend * z, 0) * q; return mid + pitch * q; } var right3 = pitch * Vector3.right; Vector3 Up(Vector3 w) => Vector3.Cross(w, right3).normalized; void Put(int bone, Vector3 a, Vector3 b) => body.Set(bone, a, b, Up(b - a));
            for (int i = Hips; i <= Chest; i++) Put(i, B(body.Rest(i)) + V(0, i == Chest ? 0 : 0, 0), B(body.End(i)) + V(0, breath * (i == Loin ? 1 : 0), 0));

            // ---- neck and head ----
            glanceIn -= dt; if (glanceIn < 0) { glanceIn = r.Range(1.4f, 3.4f); glance = doing == DeerWay.Doing.Look ? r.Range(-65, 65) : r.Range(-12, 12); } float want = runs ? 0 : way.Stares ? Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(way.Whom.X - m.At.X, way.Whom.Y - m.At.Y) * Mathf.Rad2Deg), -105, 105) : low > .3f ? glance * .15f : glance; turn = Mathf.Lerp(turn, want, ease(way.Stares ? 7 : 3.2f));
            float nod = walk * 3 * Mathf.Sin(2 * sway + .8f); var high = new[] { 47f, 55, 60, 64, -24 }; var level = new[] { 28f, 36, 41, 45, -31 }; var deep = new[] { -52f, -62, -66, -70, -78 }; var angle = new float[5]; for (int i = 0; i < 5; i++) angle[i] = Mathf.Lerp(level[i], high[i], alert) + (i < 4 ? nod : -nod * .5f) + (runs ? -6 : 0) - (i < 4 ? 0 : 0);
            var ends = new Vector3[6]; Vector3 Chain(float k) { ends[0] = B(body.Rest(Neck)); for (int i = 0; i < 5; i++) { float a = Mathf.LerpUnclamped(angle[i], deep[i], k) * Mathf.Deg2Rad, y = turn * Mathf.Deg2Rad * (i < 4 ? .18f + .17f * i : 1) * (i < 4 ? .8f : 1); float len = (body.End(Neck + i) - body.Rest(Neck + i)).magnitude; ends[i + 1] = ends[i] + pitch * (V(Mathf.Sin(y) * Mathf.Cos(a), Mathf.Sin(a), Mathf.Cos(y) * Mathf.Cos(a)) * len); } return ends[5]; }
            // The mouth goes just to the water, or to the plants on the ground.
            if (bow > .001f) { float a = 0, b = 1.25f; for (int i = 0; i < 7; i++) { float k = (a + b) / 2; var p = Chain(k); var w = at + turnTo * p; float goal = doing == DeerWay.Doing.Drink || w.y < .02f && Lake.Ground(w.x, w.z) < 0 ? .012f : G(w) + .05f; if (w.y > goal) a = k; else b = k; } Chain(Mathf.Lerp(0, a, bow) + .02f * Mathf.Sin(time * 5.2f) * (low >= 1 ? 1 : 0)); } else Chain(0);
            for (int i = 0; i < 5; i++) { var w = ends[i + 1] - ends[i]; float y = turn * Mathf.Deg2Rad * (i < 4 ? .18f + .17f * i : 1) * (i < 4 ? .8f : 1); var side = pitch * V(Mathf.Cos(y), 0, -Mathf.Sin(y)); body.Set(Neck + i, ends[i], ends[i + 1], Vector3.Cross(w, side).normalized); }
            var skull = body[Head].localRotation * Quaternion.Inverse(Mould.Turn(nose - poll, Above(nose - poll))); flickIn -= dt; if (flickIn < 0) { flickIn = r.Range(.8f, 3.5f); flick = r.Next() < .5f ? -1 : 1; } float beat = Mathf.Max(0, .28f - flickIn % 1) * 3.5f;
            for (int s = -1; s <= 1; s += 2) { var root = ends[4] + skull * (V(ear.x * s, ear.y, ear.z) - poll); float up = way.Stares ? 1 : alert * .75f * (1 - bow), twitch = flick == s ? beat * 22 * Mathf.Sin(time * 34) : 0; var w = Vector3.Slerp(V(.86f, .42f, -.34f), V(.52f, .84f, .16f), up).normalized; var open = Vector3.Slerp(V(.80f, .10f, .45f), V(.22f, .05f, 1), up); w = Quaternion.Euler(0, 0, twitch) * w; w.x *= s; open.x *= s; body.Set(s < 0 ? EarL : EarL + 1, root, root + skull * w * .1f, EarUp(skull * w, skull * open, s)); }
            wag = Mathf.Lerp(wag, runs ? 1 : 0, ease(6)); float shake = doing == DeerWay.Doing.Browse || low > .5f ? 16 * Mathf.Sin(time * 13) * Mathf.Clamp01(Mathf.Sin(time * .9f) * 3 - 1.8f) : 0; var t0 = B(V(0, .835f, -.455f)); var hang = pitch * (Quaternion.Euler(Mathf.Lerp(0, 78, wag), shake, 0) * (V(0, -.070f, -.050f))); Put(Tail, t0, t0 + hang); var hang2 = pitch * (Quaternion.Euler(Mathf.Lerp(0, 70, wag), shake * 1.6f, 0) * V(0, -.085f, -.020f)); Put(Tail + 1, t0 + hang, t0 + hang + hang2);

            // ---- legs ----
            float stride = .62f + .5f * pace, cycle = stride / Mathf.Max(.05f, pace); const float stance = .63f; float clock = gait; if (!runs) gait += pace * dt / stride; int lifted = 0; for (int i = 0; i < 4; i++) if (swing[i] >= 0) lifted++;
            for (int i = 0; i < 4; i++)
            {
                bool fore = i < 2; float side = i % 2 == 0 ? -1 : 1; var hoof = V(.066f * side, 0, fore ? .300f : -.350f); if (fore) hoof += V(.018f * side, 0, side < 0 ? .10f : -.02f) * bow; var home = at + turnTo * hoof; home.y = G(home); Vector3 local; float curl = 0, swung = 0;
                if (runs)
                {
                    // In the air the legs trail, gather, and reach down again.
                    if (air < 0) { if (Landed != null || swing[i] > -2) { from[i] = home + ahead * .36f; from[i].y = G(from[i]); swing[i] = -2; } feet[i] = from[i]; local = Quaternion.Inverse(turnTo) * (feet[i] - at); }
                    else { swing[i] = 0; float z = Mathf.Lerp(-.36f, .34f, M.Smooth(.05f, .92f, air)) + (fore ? .02f : .04f) * Mathf.Sin(air * Mathf.PI); local = hoof + V(0, height + .20f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(air * 1.05f)) + (fore ? .05f : 0) * Mathf.Sin(air * Mathf.PI), z); swung = .7f * Mathf.Sin(air * Mathf.PI); curl = .9f * swung; feet[i] = at + turnTo * local; }
                }
                else
                {
                    if (fresh || swing[i] == -2 || (feet[i] - home).sqrMagnitude > .8f) { feet[i] = home; swing[i] = -1; } float u = Mathf.Repeat(gait + order[i], 1), before = Mathf.Repeat(clock + order[i], 1);
                    if (swing[i] < 0) { bool turnNow = pace > .08f && u >= stance && (before < stance || before > u), settle = pace <= .08f && lifted == 0 && V(feet[i].x - home.x, 0, feet[i].z - home.z).magnitude > .055f; if (turnNow || settle) { swing[i] = 0; from[i] = feet[i]; lasts[i] = settle ? .42f : Mathf.Clamp((1 - stance) * cycle, .2f, .7f); lifted++; } }
                    if (swing[i] >= 0) { swing[i] += dt / lasts[i]; float s = Mathf.Clamp01(swing[i]); var to = home + ahead * (pace * stance * cycle * .5f * Mathf.Clamp01(pace / .15f) + pace * (1 - s) * lasts[i]); to.y = G(to); feet[i] = Vector3.Lerp(from[i], to, M.Smooth(0, 1, s)); swung = Mathf.Sin(s * Mathf.PI) * Mathf.Clamp01(.35f + pace); feet[i].y += (fore ? .105f : .085f) * swung; curl = .95f * Mathf.Sin(Mathf.Pow(s, .8f) * Mathf.PI) * Mathf.Clamp01(.35f + pace); if (s >= 1) { swing[i] = -1; feet[i] = to; if (Stepped == null) Stepped = to; } }
                    local = Quaternion.Inverse(turnTo) * (feet[i] - at);
                }
                int bone = i % 2; float lift = 0; if (fore)
                {
                    var q = B(V(.055f * side, .87f, .16f)); var rest = V(.066f * side, .87f, .300f) - V(.066f * side, 0, .160f + 0); float lean = Mathf.Atan2(local.z - q.z, q.y - local.y) - Mathf.Atan2(.140f, .87f); var ankle = local + Swing(V(0, .100f, -.013f), -curl); var elbow = q + pitch * Swing(V(.019f * side, -.31f, .105f), lean * .82f); float reach = .2366f + .2251f; var gap = ankle - elbow; if (gap.magnitude > reach * .997f) elbow += gap.normalized * Mathf.Min(.075f, gap.magnitude - reach * .997f); gap = ankle - elbow; if (gap.magnitude > reach) { lift = gap.magnitude - reach; ankle -= gap.normalized * lift; }
                    var knee = Knee(elbow, ankle, .2366f, .2251f, 1); Put(Shoulder + bone, q, elbow); Put(Fore + bone, elbow, knee); Put(Shin + bone, knee, ankle); Put(Hoof + bone, ankle, local + Swing(V(0, .012f, .025f), -curl) + V(0, 0, 0));
                }
                else
                {
                    var hip = B(V(.060f * side, .78f, -.29f)); float lean = Mathf.Atan2(local.z - hip.z, hip.y - local.y) - Mathf.Atan2(-.060f, .78f); var ankle = local + Swing(V(0, .100f, -.015f), -curl * .8f); var heel = ankle + Swing(V(0, .255f, -.040f), lean * .9f - .62f * swung); float reach = .2315f + .3120f; var gap = heel - hip; if (gap.magnitude > reach * .985f) { heel = hip + gap.normalized * reach * .985f; var d = (ankle - heel); if (d.magnitude > .2581f) ankle = heel + d.normalized * .2581f; }
                    var stifle = Knee(hip, heel, .2315f, .3120f, 1); stifle.x += .016f * side; Put(Thigh + bone, hip, stifle); Put(Calf + bone, stifle, heel); Put(Heel + bone, heel, ankle); Put(Back + bone, ankle, local + Swing(V(0, .012f, .025f), -curl * .8f));
                }
            }
            fresh = false; body.At.SetPositionAndRotation(at, turnTo); float inland = Lake.FromShore(at.x, at.z); body.Dress(eye, runs ? M.Smooth(48, 62, inland) : M.Smooth(26, 34, inland) * M.Smooth(14, 26, Vector3.Distance(eye.transform.position, at)), 0);
        }

        /// <summary>The ear is made with this as its up, so that its opening can be turned.</summary>
        static Vector3 EarUp(Vector3 way, Vector3 open, int side)
        {
            // At rest: way0, open0 and the up that Shape gave the bone. The same turn that takes the first two there takes the third along.
            var way0 = V(.72f * side, .66f, -.12f).normalized; var open0 = V(.28f * side, .02f, 1); var up0 = Above(way0); return Quaternion.LookRotation(way, open) * Quaternion.Inverse(Quaternion.LookRotation(way0, open0)) * up0;
        }
    }
}
