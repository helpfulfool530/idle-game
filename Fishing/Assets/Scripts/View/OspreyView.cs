using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>
    /// An osprey: long narrow wings with a kink at the wrist, dark above and white below, a dark band through the yellow eye.
    /// Every feather of the wings and the tail has a bone of its own, so that they fan out and close as those of a bird do.
    /// </summary>
    public sealed class OspreyView
    {
        // The bones, in the order in which Shape makes them. Pairs come as left, right.
        const int Trunk = 0, Neck = 1, Head = 2, Tail = 3, Arm = 15, Fore = 17, Hand = 19, First = 21, Second = 41, Third = 65, Thigh = 73, Shank = 75, Toes = 77, Hind = 79; const int Hands = 10, Arms = 12, Inner = 4, Fan = 12;
        static readonly Vector3 shoulder = V(.045f, .020f, .075f), nape = V(0, .012f, .100f), skull = V(0, .036f, .166f), face = V(0, .030f, .232f), rump = V(0, .006f, -.150f), hip = V(.026f, -.036f, -.030f);

        struct Spot { public Vector3 A, B, Up; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Above(Vector3 way) => Vector3.Cross(way, Vector3.right).normalized;
        static Vector3 Flat(float degrees) => V(Mathf.Cos(degrees * Mathf.Deg2Rad), 0, Mathf.Sin(degrees * Mathf.Deg2Rad));
        static Color C(int r, int g, int b, float fur = .3f) { float L(int v) => Mathf.Pow(v / 255f, 2.2f); return new Color(L(r), L(g), L(b), fur); }

        /// <summary>The right wing: arm, forearm, hand, then the feathers of the hand from the wrist outward, those of the forearm from the wrist inward, and those of the arm.</summary>
        /// <param name="fold">0 is spread wide, 1 is closed.</param><param name="e1">How high the arm is raised, and e2 the hand, in radians.</param><param name="t1">How far the hind edge turns up.</param><param name="curl">How far the air bends the tips upward.</param>
        static void Wing(Spot[] o, float fold, float e1, float e2, float t1, float t2, float curl)
        {
            var q1 = Quaternion.AngleAxis(e1 * Mathf.Rad2Deg, Vector3.forward) * Quaternion.AngleAxis(t1 * Mathf.Rad2Deg, Vector3.right); var q2 = Quaternion.AngleAxis(e2 * Mathf.Rad2Deg, Vector3.forward) * Quaternion.AngleAxis(t2 * Mathf.Rad2Deg, Vector3.right); float L(float a, float b) => a + (b - a) * fold;
            var s = shoulder; var e = s + q1 * Flat(L(-30, -78)) * .139f; var w = e + q1 * Flat(L(35, 68)) * .208f; float plan = L(-2, -85); var h = w + q2 * Flat(plan) * .120f; Vector3 u1 = q1 * Vector3.up, u2 = q2 * Vector3.up; o[0] = new Spot { A = s, B = e, Up = u1 }; o[1] = new Spot { A = e, B = w, Up = u1 }; o[2] = new Spot { A = w, B = h, Up = u2 }; int n = 3;
            for (int i = 0; i < Hands; i++) { float k = i / (Hands - 1f); var way = Flat(plan + L(Mathf.Lerp(-70, -9, Mathf.Pow(k, .9f)), Mathf.Lerp(-12, -1, k))); var d = q2 * (way + Vector3.up * (curl * k * k)).normalized; var a = Vector3.Lerp(w, h, (i + .3f) / (Hands - .4f)) + q2 * V(0, -.0007f * i, -.004f); o[n++] = new Spot { A = a, B = a + d * Long(i), Up = (u2 + q2 * Vector3.Cross(Vector3.up, way) * .10f).normalized }; }
            for (int j = 0; j < Arms; j++) { var way = Flat(Mathf.Lerp(-80, -93, j / (Arms - 1f))); var a = Vector3.Lerp(w, e, (j + .5f) / Arms) + q1 * V(0, .0006f * j, -.004f); o[n++] = new Spot { A = a, B = a + q1 * way * Mathf.Lerp(.225f, .205f, j / (Arms - 1f)), Up = (u1 + q1 * Vector3.Cross(Vector3.up, way) * .10f).normalized }; }
            for (int j = 0; j < Inner; j++) { var a = Vector3.Lerp(e, s, (j + .5f) / Inner) + q1 * V(0, .007f + .0008f * j, -.004f); o[n++] = new Spot { A = a, B = a + q1 * Flat(-93 + j) * Mathf.Lerp(.200f, .150f, j / 3f), Up = u1 }; }
        }
        /// <summary>The third from the front is the longest.</summary>
        static float Long(int i) => i < 7 ? Mathf.Lerp(.235f, .375f, Mathf.Pow(i / 7f, .85f)) : i == 7 ? .380f : i == 8 ? .372f : .330f;
        static int Bone(int spot, int side) => Arm + 2 * spot + (side < 0 ? 0 : 1);

        public static Mould Shape()
        {
            var m = new Mould(); m.Joint("trunk", V(0, 0, .100f), V(0, 0, -.120f), Vector3.up); m.Joint("neck", nape, skull, Above(skull - nape), -1); m.Joint("head", skull, face, Above(face - skull), -1);
            for (int i = 0; i < Fan; i++) { Plume(i, .35f, 0, out var a, out var b, out var up); m.Joint("tail " + i, a, b, up); }
            var wing = new Spot[3 + Hands + Arms + Inner]; Wing(wing, 0, 0, 0, 0, 0, 0); for (int i = 0; i < wing.Length; i++) for (int side = -1; side <= 1; side += 2) { var w = Of(wing[i], side); m.Joint("wing " + i, w.A, w.B, w.Up); }
            Leg(0, 0, out var knee, out var heel, out var toe); void Two(string n, Vector3 a, Vector3 b) { m.Joint(n, Mould.Other(a), Mould.Other(b), Above(b - a)); m.Joint(n, a, b, Above(b - a)); } Two("thigh", hip, knee); Two("shank", knee, heel); Two("toes", heel, heel + toe * .04f); Two("hind toes", heel, heel - toe * .03f);

            // The body: a deep breast, a straight back, the neck and the flat head.
            m.Add(Trunk, V(0, -.006f, .080f), V(0, -.008f, -.030f), .056f, .053f, .98f, .03f); m.Add(Trunk, V(0, -.004f, -.030f), V(0, .004f, -.140f), .052f, .024f, 1, .03f); m.Add(Trunk, V(0, .022f, .070f), V(0, .018f, -.080f), .042f, .034f, 1.15f, .03f); m.Pair(Trunk, Trunk, V(.030f, .018f, .080f), V(.030f, .014f, .0f), .028f, .026f, 1, .03f);
            m.Add(Neck, V(0, .010f, .100f), V(0, .034f, .158f), .046f, .036f, 1, .03f); m.Add(Head, V(0, .037f, .168f), V(0, .036f, .194f), .0330f, .0290f, .96f, .02f); m.Add(Head, V(0, .032f, .196f), V(0, .029f, .216f), .0225f, .0135f, .82f, .015f); m.Add(Neck, V(0, .048f, .150f), V(0, .052f, .138f), .020f, .010f, .8f, .02f);
            for (int k = 0; k < 3; k++) for (int side = -1; side <= 1; side += 2) { var w = Of(wing[k], side); float ra = k == 0 ? .023f : k == 1 ? .0165f : .0125f, rb = k == 0 ? .0165f : k == 1 ? .0125f : .0060f; m.Add(Bone(k, side), w.A, w.B, ra, rb, 1, .02f); }
            m.Pair(Thigh, Thigh + 1, hip, knee, .026f, .013f, 1, .02f); m.Pair(Shank, Shank + 1, knee, heel, .0085f, .0062f, 1, .008f); m.Pair(Toes, Toes + 1, heel, heel + toe * .005f, .0085f, .0085f, 1, .006f);
            m.Paint = Plumage; m.Cast(V(-.480f, -.160f, -.185f), V(.480f, .092f, .262f), .0052f);

            // The bill, bent down to a sharp hook, and the eyes.
            m.Horn(Head, new[] { V(0, .030f, .214f), V(0, .030f, .226f), V(0, .0265f, .238f), V(0, .0185f, .2465f), V(0, .0065f, .2475f) }, new[] { .0125f, .0112f, .0088f, .0052f, .0010f }, t => Color.Lerp(C(112, 122, 128, 0), C(20, 20, 22, 0), t * 3), new Vector4(.45f, 1, 0, 0), 9);
            foreach (int s in new[] { -1, 1 }) { m.Ball(Head, V(.0232f * s, .0385f, .2015f), .0068f, new Color(.72f, .42f, .02f, 0), new Vector4(1, 1, 0, 0), 10); m.Ball(Head, V(.0262f * s, .0386f, .2030f), .0046f, new Color(.004f, .004f, .004f, 0), new Vector4(1, 1, 0, 0), 8); }
            // Two toes ahead and two behind, as an osprey holds a fish, each with a long claw.
            for (int side = -1; side <= 1; side += 2) for (int k = 0; k < 4; k++) { bool back = k > 1; var d = Quaternion.AngleAxis(side * (k % 2 == 0 ? -17 : 17), Above(toe)) * toe * (back ? -1 : 1); var h = side < 0 ? Mould.Other(heel) : heel; if (side < 0) d.x = -d.x; var down = V(0, -1, 0); m.Horn((back ? Hind : Toes) + (side < 0 ? 0 : 1), new[] { h, h + d * .016f, h + d * .034f + down * .002f, h + d * .045f + down * .008f, h + d * .049f + down * .020f, h + d * .044f + down * .030f }, new[] { .0068f, .0058f, .0050f, .0038f, .0024f, .0006f }, t => t > .55f ? C(18, 17, 17, 0) : C(182, 188, 182, 0), new Vector4(.15f, 1, 0, 0), 6); }

            // The feathers, and over them three rows of short ones, above and below.
            Color dark = C(70, 55, 44), white = C(228, 223, 212), band = C(116, 104, 90), wrist = C(50, 40, 33);
            for (int i = 3; i < wing.Length; i++) for (int side = -1; side <= 1; side += 2)
            {
                var w = Of(wing[i], side); int bone = Bone(i, side), n = i - 3; bool hand = n < Hands; int arm = n - Hands; float tall = (w.B - w.A).magnitude, wide = hand ? Mathf.Lerp(.0215f, .0235f, n / 9f) : .0205f; var way = w.B - w.A; float slim = hand ? .46f * M.Smooth(3.5f, 6, n) : 0; var c = new Color(hand ? M.Smooth(1, 7, n) : 0, (n * 37 % 10) / 10f, (n * 53 % 17) / 17f, 0);
                m.Feather(bone, w.A, way, w.Up, tall, wide, c, hand ? 0 : 1, slim, hand ? .02f : .06f); var d = way.normalized; if (arm >= Arms) { m.Feather(bone, w.A - w.Up * .006f, way, -w.Up, tall * .62f, .022f, white, -1, 0, -.02f); m.Feather(bone, w.A + w.Up * .005f, way, w.Up, tall * .55f, .022f, c, 1); continue; }
                m.Feather(bone, w.A + w.Up * .005f - d * .004f, way, w.Up, hand ? Mathf.Min(.125f, tall * .40f) : .105f, wide * 1.12f, c, 1); m.Feather(bone, w.A + w.Up * .0095f - d * .010f, way, w.Up, .070f, wide * 1.12f, c, 1);
                bool patch = hand ? n < 5 : arm < 2; m.Feather(bone, w.A - w.Up * .005f, way, -w.Up, hand ? Mathf.Min(.115f, tall * .36f) : .100f, wide * 1.1f, patch ? wrist : band, -1, 0, -.02f); m.Feather(bone, w.A - w.Up * .0085f - d * .008f, way, -w.Up, .066f, wide * 1.15f, patch && !(hand && n == 0) ? wrist : white, -1, 0, -.02f);
            }
            for (int i = 0; i < Fan; i++) { Plume(i, .35f, 0, out var a, out var b, out var up); var c = new Color(0, (i * 7 % 5) / 5f, i / 12f, 0); m.Feather(Tail + i, a, b - a, up, .205f, .0170f, c, 2, 0, .02f); m.Feather(Tail + i, a + up * .005f, b - a, up, .085f, .018f, c, 1); m.Feather(Tail + i, a - up * .006f, b - a, -up, .095f, .018f, white, -1, 0, -.02f); }

            // The skin between shoulder and wrist, in front of the arm.
            for (int side = -1; side <= 1; side += 2) for (int f = -1; f <= 1; f += 2)
            {
                const int parts = 10; Spot arm = Of(wing[0], side), fore = Of(wing[1], side); var row = new int[parts + 1, 3]; for (int i = 0; i <= parts; i++)
                {
                    float t = i / (float)parts; var back = t < .5f ? Vector3.Lerp(arm.A, arm.B, t * 2) : Vector3.Lerp(fore.A, fore.B, t * 2 - 1); var front = Vector3.Lerp(arm.A + V(0, 0, .022f), fore.B + V(0, 0, .010f), t) + V(0, 0, .010f * Mathf.Sin(t * Mathf.PI));
                    for (int k = 0; k < 3; k++) { var at = Vector3.Lerp(back, front, k * .5f) + V(0, f * (k == 0 ? .015f : k == 1 ? .009f : 0), 0); var c = f > 0 ? dark : white; if (f < 0 && t > .85f) c = wrist; row[i, k] = m.Point(at, V(0, f, k == 2 ? 1 : k * .3f), V(0, 0, -1), c, new Vector4(0, 1, 0, 0), Bone(0, side)); m.Share(row[i, k], Bone(1, side), k == 0 ? M.Smooth(.4f, .6f, t) : t); }
                }
                for (int i = 0; i < parts; i++) for (int k = 0; k < 2; k++) { m.Tri(row[i, k], row[i + 1, k], row[i + 1, k + 1]); m.Tri(row[i, k], row[i + 1, k + 1], row[i, k + 1]); }
            }
            return m;
        }
        static Spot Of(Spot s, int side) => side > 0 ? s : new Spot { A = Mould.Other(s.A), B = Mould.Other(s.B), Up = Mould.Other(s.Up) };

        /// <summary>One feather of the tail.</summary>
        static void Plume(int i, float open, float down, out Vector3 a, out Vector3 b, out Vector3 up)
        {
            float k = (i - (Fan - 1) / 2f) / ((Fan - 1) / 2f); var q = Quaternion.AngleAxis(down, Vector3.left); var way = q * V(Mathf.Sin(k * open * .75f), 0, -Mathf.Cos(k * open * .75f)); a = rump + V(k * .013f, -.0035f * Mathf.Abs(k), .004f); b = a + way * .205f; up = q * V(k * .08f, 1, 0).normalized;
        }

        /// <summary>The right leg: folded back under the tail, stretched ahead to strike, or hanging with a fish.</summary>
        static void Leg(float strike, float carry, out Vector3 knee, out Vector3 heel, out Vector3 toe)
        {
            knee = Vector3.Lerp(Vector3.Lerp(V(.028f, -.052f, -.078f), V(.030f, -.078f, .010f), strike), V(.024f, -.072f, -.034f), carry); heel = Vector3.Lerp(Vector3.Lerp(V(.024f, -.036f, -.130f), V(.034f, -.110f, .066f), strike), V(.004f, -.112f, -.040f), carry); toe = Vector3.Slerp(Vector3.Slerp(V(.02f, .16f, -1).normalized, V(.05f, -.35f, 1).normalized, strike), V(0, -.15f, 1).normalized, carry);
        }

        static void Plumage(Vector3 p, Vector3 n, int bone, ref Color c, ref Vector4 more)
        {
            float S(float a, float b, float x) => M.Smooth(a, b, x); Color dark = C(70, 55, 44), white = C(230, 226, 216); float x = Mathf.Abs(p.x);
            if (bone >= Thigh) { c = bone >= Shank ? C(184, 190, 184, 0) : white; if (bone >= Shank) more.x = .1f; return; }
            if (bone >= Arm) { c = Color.Lerp(white, dark, S(-.35f, .0f, n.y)); if (bone >= Hand) c = Color.Lerp(c, dark, .7f); return; }
            if (bone == Head || bone == Neck)
            {
                // White, with the dark band from the bill through the eye to the back; the crown a little streaked.
                float mid = .0385f - .02f * S(.17f, .13f, p.z), stripe = S(.0130f, .0085f, Mathf.Abs(p.y - mid)) * S(.012f, .017f, x) * S(.220f, .214f, p.z); c = Color.Lerp(white, C(168, 150, 126), .35f * S(.050f, .064f, p.y) * M.Noise(p.x * 400, p.z * 120)); c = Color.Lerp(c, C(48, 37, 30), stripe); c = Color.Lerp(c, dark, S(.150f, .118f, p.z) * S(-.1f, .25f, n.y)); c = Color.Lerp(c, C(120, 128, 132, 0), S(.214f, .219f, p.z)); return;
            }
            c = Color.Lerp(white, dark, S(-.02f, .16f, n.y + .06f * (M.Noise(p.x * 160, p.z * 90) - .5f))); c = Color.Lerp(c, C(170, 146, 116), S(-.2f, -.5f, n.y) * S(.055f, .085f, p.z) * S(.45f, .7f, M.Noise(p.x * 240, p.z * 240)) * .55f);
        }

        // ---- moving ----

        readonly Body body; readonly Spot[] wing = new Spot[3 + Hands + Arms + Inner]; FishBody fish; string held; bool fresh = true; float phase, amp, fold, lift, droop, pitch, feet, carry, open, damp, scan, scanIn, scanTo; readonly Rand r = new Rand(17);
        public Vector3 At => body.At.position;

        public OspreyView(Mould m) { body = new Body("osprey", m, .006f, 0); }
        public void Rehearse(Camera eye) => body.Rehearse(eye);
        public void Hide() { if (body.Thing.activeSelf) body.Thing.SetActive(false); fish?.Hide(); fresh = true; }

        public void Show(OspreyWay way, float dt, Camera eye, float time)
        {
            var m = way.Now; float ease(float k) => fresh ? 1 : 1 - Mathf.Exp(-dt * k); if (fresh) { damp = way.Time > way.DiveAt ? 1 : 0; if (!body.Thing.activeSelf) body.Thing.SetActive(true); }
            var speed = V(m.Speed.X, m.Speed.Y, m.Speed.Z); float level = new Vector2(speed.x, speed.z).magnitude, climb = Mathf.Atan2(speed.y, Mathf.Max(level, .8f)) * Mathf.Rad2Deg;
            amp = Mathf.Lerp(amp, m.Beat, ease(5)); phase += dt * 6.2832f * (2.2f + .5f * amp + 1.0f * m.Hang); damp = m.Wet > .5f ? 1 : Mathf.MoveTowards(damp, 0, dt * (m.Shake > .1f ? .3f : .02f));

            // ---- the body ----
            float want = Mathf.Lerp(climb * .55f + 3, 47, m.Hang); want = Mathf.Lerp(want, Mathf.Lerp(climb, -18, m.Feet), Mathf.Clamp01(m.Tuck * 1.6f)); want = Mathf.Lerp(want, 24, m.Wet); pitch = Mathf.Lerp(pitch, want, ease(m.Tuck > .1f ? 9 : 3.5f)); var turn = Quaternion.Euler(-pitch, m.Yaw * Mathf.Rad2Deg, -m.Bank * Mathf.Rad2Deg + m.Shake * 26 * Mathf.Sin(time * 58)); float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            body.At.SetPositionAndRotation(V(m.At.X, m.At.Y, m.At.Z) + turn * V(0, -.022f * amp * s, 0), turn); void Put(int bone, Vector3 a, Vector3 b) => body.Set(bone, a, b, Above(b - a));

            // ---- the wings: down spread wide, up half closed, the hand always a little late ----
            float calm = 1 - amp, late = Mathf.Sin(phase - .95f), big = amp * Mathf.Lerp(.52f, .78f, m.Hang), f = .13f + amp * .34f * Mathf.Max(0, c); f = Mathf.Lerp(f, .76f, m.Tuck); f = Mathf.Lerp(f, .42f, m.Wet * calm); fold = Mathf.Lerp(fold, f, ease(16));
            lift = Mathf.Lerp(lift, Mathf.Lerp(.13f * calm + .10f * amp, .34f + .45f * m.Feet, m.Tuck) + .12f * m.Wet, ease(9)); droop = Mathf.Lerp(droop, Mathf.Lerp(-.27f * calm - .06f * amp, -.10f, m.Tuck), ease(9)); Wing(wing, fold, lift + big * s, lift + droop + big * (1.12f * late), -.16f * amp * c, .03f - .42f * amp * c, .10f + .13f * calm * (1 - m.Tuck) - .16f * amp * c);
            for (int i = 0; i < wing.Length; i++) { body.Set(Bone(i, 1), wing[i].A, wing[i].B, wing[i].Up); var w = Of(wing[i], -1); body.Set(Bone(i, -1), w.A, w.B, w.Up); }

            // ---- the tail and the head, which stays level and looks down for fish ----
            open = Mathf.Lerp(open, Mathf.Lerp(.42f + .9f * Mathf.Abs(m.Bank) + .75f * m.Hang + .3f * amp * (m.Speed.Y > .5f ? 1 : 0), .10f, m.Tuck), ease(5)); for (int i = 0; i < Fan; i++) { Plume(i, open, -4 + 26 * m.Hang + 8 * amp * c, out var a, out var b, out var up); body.Set(Tail + i, a, b, up); }
            scanIn -= dt; if (scanIn < 0) { scanIn = r.Range(.7f, 2); scanTo = r.Range(-32, 32); } scan = Mathf.Lerp(scan, scanTo * (1 - m.Tuck), ease(6)); bool looks = way.Time < way.DiveAt; float down = Mathf.Lerp(looks ? 34 : 12, 72, m.Hang); down = Mathf.Lerp(down, -climb, m.Tuck); var gaze = Quaternion.Inverse(turn) * (Quaternion.Euler(down, m.Yaw * Mathf.Rad2Deg + scan, 0) * Vector3.forward); gaze = Vector3.RotateTowards(Vector3.forward, gaze, 1.25f, 0); var bent = Vector3.Slerp(V(0, .35f, 1).normalized, gaze, .45f); float reach = (skull - nape).magnitude; body.Set(Neck, nape, nape + bent * reach, Above(bent)); body.Set(Head, nape + bent * reach, nape + bent * reach + gaze, Above(gaze));

            // ---- the legs, and what they hold ----
            bool holds = way.Holds; carry = Mathf.MoveTowards(carry, holds && m.Wet < .5f ? 1 : 0, dt * 1.4f); feet = Mathf.Lerp(feet, m.Feet, ease(9)); Leg(feet, carry, out var knee, out var heel, out var toe); toe = toe.normalized; for (int side = -1; side <= 1; side += 2)
            {
                // Head first through the air, so one foot holds it in front of the other.
                Vector3 K(Vector3 v) => side < 0 ? Mould.Other(v) : v; int o = side < 0 ? 0 : 1; var h = K(heel) + V(0, 0, side * .026f * carry); Put(Thigh + o, K(hip), K(knee)); Put(Shank + o, K(knee), h); float grip = 38 * carry; var t = K(toe); body.Set(Toes + o, h, h + Quaternion.AngleAxis(grip, Vector3.right) * t, Above(t)); body.Set(Hind + o, h, h - Quaternion.AngleAxis(-grip, Vector3.right) * t, Above(-t));
            }
            if (holds)
            {
                string kind = way.Seed % 3 == 0 ? "perch" : way.Seed % 3 == 1 ? "rainbow" : "cutthroat"; float kg = .22f + .2f * (way.Seed % 7) / 7f; if (fish == null || held != kind) { fish?.Hide(); fish = new FishBody(kind, kg); held = kind; } fish.Lie(body.At.position + turn * V(0, heel.y - .026f, -.040f), turn * Quaternion.Euler(-6, 0, 0), Species.Find(kind).Length(kg) / 100, time);
            }
            else fish?.Hide(); fresh = false; body.Dress(eye, M.Smooth(185, 212, new Vector2(m.At.X, m.At.Z).magnitude), damp);
        }
    }
}
