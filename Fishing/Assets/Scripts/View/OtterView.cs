using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>
    /// A river otter: a flat broad head on a neck as thick as itself, a long back and a tail that is a third of it all. The
    /// body goes where the head has gone, so that it rolls over the surface when it dives.
    /// </summary>
    public sealed class OtterView
    {
        // The bones, in the order in which Shape makes them. The spine runs from the head back to the tip of the tail; pairs come as left, right.
        const int Head = 0, Neck = 1, Chest = 3, Hips = 6, Tail = 7, Ends = 13, Upper = 13, Paw = 15, Thigh = 17, Foot = 19;
        /// <summary>Where the joints of the spine lie, in metres behind the middle of the head.</summary>
        static readonly float[] joint = { -.105f, .060f, .145f, .235f, .345f, .465f, .575f, .670f, .745f, .820f, .895f, .970f, 1.045f, 1.120f };
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(int r, int g, int b, float fur = 1) { float L(int v) => Mathf.Pow(v / 255f, 2.2f); return new Color(L(r), L(g), L(b), fur); }

        public static Mould Shape()
        {
            var m = new Mould(); m.Joint("head", V(0, 0, -joint[1]), V(0, 0, -joint[0]), Vector3.up, -1); for (int i = 1; i < Ends; i++) m.Joint("spine " + i, V(0, 0, -joint[i]), V(0, 0, -joint[i + 1]), Vector3.up);
            void Two(string n, Vector3 a, Vector3 b) { m.Joint(n, Mould.Other(a), Mould.Other(b), Vector3.forward); m.Joint(n, a, b, Vector3.forward); }
            Two("upper", V(.045f, -.030f, -.285f), V(.070f, -.090f, -.275f)); Two("paw", V(.070f, -.090f, -.275f), V(.074f, -.120f, -.225f)); Two("thigh", V(.045f, -.020f, -.610f), V(.075f, -.070f, -.590f)); Two("foot", V(.075f, -.070f, -.590f), V(.082f, -.105f, -.690f));

            // The head: broad and flat, with a short wide muzzle, full cheeks and small ears low at the sides.
            m.Add(Head, V(0, .004f, -.045f), V(0, .006f, .010f), .049f, .046f, 1.16f, .03f); m.Add(Head, V(0, .000f, .020f), V(0, -.006f, .070f), .037f, .0275f, 1.22f, .03f); m.Pair(Head, Head, V(.017f, -.010f, .068f), V(.012f, -.009f, .084f), .0215f, .0165f, 1, .015f); m.Add(Head, V(0, -.024f, .020f), V(0, -.023f, .072f), .027f, .0165f, 1.15f, .02f);
            m.Pair(Head, Head, V(.034f, -.010f, -.010f), V(.030f, -.012f, .020f), .029f, .022f, 1, .025f); m.Pair(Head, Head, V(.0265f, .0265f, .034f), V(.027f, .028f, .018f), .0095f, .0100f, 1, .014f); m.Pair(Head, Head, V(.054f, .018f, -.040f), V(.058f, .024f, -.043f), .0105f, .0090f, 1, .007f); m.Add(Head, V(0, .003f, .094f), V(0, .001f, .097f), .0115f, .0105f, 1.35f, .006f);
            // One long round body, thickest behind the ribs.
            m.Add(Neck, V(0, -.004f, -.060f), V(0, -.008f, -.145f), .051f, .056f, 1.05f, .012f); m.Add(Neck + 1, V(0, -.008f, -.145f), V(0, -.012f, -.235f), .056f, .066f, 1.02f, .012f); m.Add(Chest, V(0, -.012f, -.235f), V(0, -.012f, -.345f), .066f, .076f, 1.03f, .012f); m.Add(Chest + 1, V(0, -.012f, -.345f), V(0, -.012f, -.465f), .076f, .082f, 1.06f, .012f); m.Add(Chest + 2, V(0, -.012f, -.465f), V(0, -.006f, -.575f), .082f, .076f, 1.06f, .012f);
            m.Add(Hips, V(0, -.006f, -.575f), V(0, 0, -.670f), .076f, .052f, 1.05f, .012f); float[] thick = { .052f, .041f, .034f, .028f, .022f, .016f, .009f }; for (int i = 0; i < 6; i++) m.Add(Tail + i, V(0, 0, -joint[7 + i]), V(0, 0, -joint[8 + i] + (i == 5 ? .012f : 0)), thick[i], thick[i + 1], 1.15f, .006f);
            // Short strong legs and webbed feet.
            m.Pair(Upper, Upper + 1, V(.046f, -.030f, -.285f), V(.070f, -.090f, -.275f), .034f, .021f, 1, .025f); m.Pair(Paw, Paw + 1, V(.070f, -.090f, -.275f), V(.073f, -.112f, -.240f), .0185f, .0165f, 1, .015f); m.Pair(Thigh, Thigh + 1, V(.046f, -.020f, -.610f), V(.075f, -.070f, -.592f), .044f, .025f, 1, .03f); m.Pair(Foot, Foot + 1, V(.075f, -.070f, -.592f), V(.080f, -.098f, -.655f), .0195f, .0165f, 1, .015f);
            for (int k = -2; k <= 2; k++) { float a = k * .20f; m.Pair(Paw, Paw + 1, V(.073f, -.114f, -.236f), V(.073f + Mathf.Sin(a) * .036f, -.120f, -.236f + Mathf.Cos(a) * .036f), .0085f, .0055f, 1, .012f); m.Pair(Foot, Foot + 1, V(.080f, -.098f, -.655f), V(.081f + Mathf.Sin(a) * .066f, -.108f, -.655f - Mathf.Cos(a) * .066f), .0100f, .0060f, 1, .016f); }

            var gaze = V(.74f, .54f, .40f).normalized; var eye = m.Skin(V(.010f, .012f, .024f), gaze); m.Paint = (Vector3 p, Vector3 n, int bone, ref Color c, ref Vector4 more) => Coat(p, n, bone, eye, ref c, ref more); m.Cast(V(-.10f, -.075f, -.075f), V(.10f, .075f, .115f), .0036f); m.Cast(V(-.135f, -.145f, -1.13f), V(.135f, .085f, -.030f), .0078f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Ball(Head, V((eye.x - gaze.x * .0026f) * s, eye.y - gaze.y * .0026f, eye.z - gaze.z * .0026f), .0062f, new Color(.007f, .005f, .004f, 0), new Vector4(1, 1, 0, 0), 12);
                for (int k = 0; k < 9; k++) { float up = (k % 3 - 1) * .5f, back = k / 3 * .3f; var root = V((.0235f + .002f * (k / 3)) * s, -.010f + .006f * (k % 3 - 1), .084f - .007f * (k / 3)); var way = V(s, -.18f + up * .5f, .25f - back).normalized; float tall = .050f + .008f * (k % 4); m.Horn(Head, new[] { root, root + way * tall * .5f + V(0, -.002f, -.002f), root + way * tall + V(0, -.009f, -.010f) }, new[] { .00055f, .00045f, .00015f }, t => C(190, 178, 160, 0), new Vector4(.1f, 1, .5f, 0), 4); }
            }
            return m;
        }

        /// <summary>Dark brown above, paler and greyer on throat, cheeks and muzzle.</summary>
        static void Coat(Vector3 p, Vector3 n, int bone, Vector3 at, ref Color c, ref Vector4 more)
        {
            float S(float a, float b, float x) => M.Smooth(a, b, x); var dark = C(60, 47, 38); var pale = C(146, 131, 112); float x = Mathf.Abs(p.x), below = S(.15f, -.55f, n.y); c = Color.Lerp(dark, C(84, 67, 54), below * .8f); if (bone >= Upper) { c = Color.Lerp(c, C(58, 44, 34, .3f), S(-.09f, -.11f, p.y)); more.x = .2f * S(-.10f, -.115f, p.y); return; }
            if (bone > Neck + 2) { c.a = bone >= Tail ? .8f : 1; return; }
            float along = p.z, throat = S(-.32f, -.10f, along) * S(.35f, -.35f, n.y); c = Color.Lerp(c, pale, throat * .75f); if (bone != Head) return;
            c = Color.Lerp(c, C(118, 102, 85), S(.045f, .078f, along) * S(.030f, .010f, p.y) * .75f); c = Color.Lerp(c, pale, S(-.002f, -.018f, p.y) * S(-.05f, .02f, along) * .7f); c.a = Mathf.Lerp(.75f, .28f, S(.0f, .07f, along));
            float eye = Vector3.Distance(V(x, p.y, p.z), at); c = Color.Lerp(c, C(104, 88, 72), S(.020f, .013f, eye) * .5f); c = Color.Lerp(c, C(30, 23, 19, 0), S(.0115f, .0085f, eye)); c.a *= S(.010f, .016f, eye); float nose = S(.0895f, .0935f, along) * S(-.0105f, -.0065f, p.y - .25f * x) * S(.0145f, .0110f, x); c = Color.Lerp(c, C(26, 22, 21, 0), nose); more.x = nose * .35f; c.a *= 1 - nose;
            // The mouth: a dark line below the muzzle.
            c = Color.Lerp(c, C(40, 29, 24, .1f), S(.0032f, .0012f, Mathf.Abs(p.y + .0235f - .22f * Mathf.Max(0, .055f - along))) * S(.030f, .042f, along) * .8f);
        }

        // ---- moving ----

        readonly Body body; readonly Vector3[] spine = new Vector3[Ends + 1]; FishBody fish; string held; float stroke, chew, wave, look, lookIn, lookTo; readonly Rand r = new Rand(23);
        public Vector3 At { get; private set; } public int Crunches { get; private set; }

        public OtterView(Mould m) { body = new Body("otter", m, .008f, 4); }
        public void Rehearse(Camera eye) => body.Rehearse(eye);
        public void Hide() { if (body.Thing.activeSelf) body.Thing.SetActive(false); fish?.Hide(); }

        /// <summary>The places behind the head on the way it has come, so many metres of it apart.</summary>
        void Follow(OtterWay way, Vector3 head)
        {
            var now = way.At(way.Time); var shift = head - V(now.At.X, now.At.Y, now.At.Z); Vector3 last = head; float gone = 0; int k = 0; var back = -V(Mathf.Sin(now.Yaw), 0, Mathf.Cos(now.Yaw)); spine[0] = head - back * -joint[0]; float t = way.Time; k = 1;
            for (int i = 0; i < 260 && k <= Ends; i++)
            {
                t -= .06f; Vector3 p; if (t < 0) p = last + back * .06f; else { var o = way.At(t); p = V(o.At.X, o.At.Y, o.At.Z) + shift * Mathf.Exp(-gone * 2); } var d = p - last; float len = d.magnitude; if (len < 1e-5f) continue; if (len > .002f) back = Vector3.Slerp(back, d / len, .5f).normalized;
                while (k <= Ends && gone + len >= joint[k]) { spine[k] = Vector3.Lerp(last, p, (joint[k] - gone) / len); k++; } gone += len; last = p;
            }
            for (; k <= Ends; k++) spine[k] = last + back * (joint[k] - gone);
        }

        public void Show(OtterWay way, float dt, Camera eye, float time)
        {
            if (!body.Thing.activeSelf) body.Thing.SetActive(true); Crunches = 0; var m = way.Now; var head = V(m.At.X, m.At.Y, m.At.Z); Follow(way, head); float pace = Mathf.Max(.25f, m.Speed); stroke += dt * (1.1f + 1.3f * pace) * 6.2832f; wave += dt * (5 + 3 * pace); var ahead = V(Mathf.Sin(m.Yaw), 0, Mathf.Cos(m.Yaw)); var right = V(ahead.z, 0, -ahead.x);

            // At the surface the head looks out, the back is just awash, the tail trails below. With the neck stretched, or with a fish, it hangs down in the water and treads.
            float tread = Mathf.Max(m.Rise, m.Eats), lift = .075f * m.Rise + .035f * m.Eats; for (int k = 0; k <= Ends; k++)
            {
                float s = joint[k], top = M.Smooth(-.30f, -.02f, spine[k].y), under = 1 - top; float calm = k <= 1 ? .024f : Mathf.Lerp(.010f, -.060f, M.Smooth(.06f, .34f, s)) + .006f * M.Smooth(.55f, .95f, s) - .030f * M.Smooth(.95f, 1.12f, s) + .004f * Mathf.Sin(wave * .8f - s * 5) * M.Smooth(.2f, 1, s);
                float hang = -Mathf.Max(0, s - .02f) * .62f, pull = Mathf.Max(0, s - .02f) * .26f; spine[k].y += top * (Mathf.Lerp(calm, hang + .02f, tread) + lift * M.Smooth(.30f, 0, s)) + (.008f + .034f * s) * Mathf.Sin(wave * 1.35f - s * 5.2f) * under * Mathf.Clamp01(m.Speed); spine[k] += ahead * (pull * tread * top) + right * (.010f * s * Mathf.Sin(wave * .6f - s * 3) * top);
                spine[k].y = Mathf.Max(spine[k].y, Lake.Ground(spine[k].x, spine[k].z) + .06f);
            }
            // Every piece keeps its length.
            for (int k = 2; k <= Ends; k++) spine[k] = spine[k - 1] + (spine[k] - spine[k - 1]).normalized * (joint[k] - joint[k - 1]);

            lookIn -= dt; if (lookIn < 0) { lookIn = r.Range(.8f, 2.4f); lookTo = r.Range(-1, 1) * (m.Rise > .4f ? 48 : 14); } look = Mathf.Lerp(look, lookTo * (m.At.Y > -.1f ? 1 : 0), 1 - Mathf.Exp(-dt * 6)); chew += dt * m.Eats * 6.2832f * 2.6f; if (m.Eats > .5f && Mathf.Floor(chew / 6.2832f) != Mathf.Floor((chew - dt * m.Eats * 16.3f) / 6.2832f)) Crunches = 1;
            float up = Mathf.Lerp(m.Pitch * Mathf.Rad2Deg * (m.At.Y < -.03f || Mathf.Abs(m.Pitch) > .2f ? 1 : 0), 4, M.Smooth(-.1f, 0, m.At.Y) * (Mathf.Abs(m.Pitch) > .25f ? 0 : 1)) + 6 * m.Rise + m.Eats * (13 + 7 * Mathf.Sin(chew)); var turn = Quaternion.LookRotation(ahead) * Quaternion.Euler(-up, look + 7 * m.Eats * Mathf.Sin(chew * .5f), m.Eats * 9 * Mathf.Sin(chew * .37f));
            var origin = V(head.x, 0, head.z); body.At.SetPositionAndRotation(origin, Quaternion.identity); var nape = spine[1] - origin; body.Set(Head, nape, nape + turn * V(0, 0, 1), turn * Vector3.up); At = spine[1]; Vector3 Up(Vector3 w) => Vector3.Cross(w, right).normalized; for (int k = 1; k < Ends; k++) body.Set(k, spine[k] - origin, spine[k + 1] - origin, Up(spine[k] - spine[k + 1]));

            // The feet paddle in turn; under water the fore ones lie against the chest. With a fish they hold it to the mouth.
            float dive = M.Smooth(-.1f, -.35f, m.At.Y); var mouth = nape + turn * V(0, -.026f, .150f); for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -1 : 1, f = stroke + (side == 0 ? 0 : Mathf.PI), swing = Mathf.Sin(f) * (1 - dive); Vector3 Of(int bone, Vector3 p) => body[bone].localPosition + body[bone].localRotation * Quaternion.Inverse(Mould.Turn(Vector3.back, Vector3.up)) * (p - V(0, 0, -joint[bone]));
                var a = Of(Chest, V(.045f * x, -.030f, -.285f)); var b = Of(Chest, V(.070f * x, -.088f + .012f * swing, -.275f + .045f * swing - .055f * dive)); var c = b + (Of(Chest, V(.074f * x, -.120f, -.225f - .10f * dive)) - Of(Chest, V(.070f * x, -.090f, -.275f))).normalized * .058f; if (m.Eats > .02f) { var hold = mouth + right * (.022f * x) - V(0, .020f, 0); var elbow = Vector3.Lerp(a, hold, .5f) + right * (.040f * x) - V(0, .030f, 0); b = Vector3.Lerp(b, a + (elbow - a).normalized * .065f, m.Eats); c = Vector3.Lerp(c, b + (hold - b).normalized * .058f, m.Eats); }
                body.Set(Upper + side, a, b, ahead); body.Set(Paw + side, b, c, Vector3.Cross(c - b, right).normalized); var h = Of(Hips, V(.045f * x, -.020f, -.610f)); var j = Of(Hips, V(.075f * x, -.066f, -.590f - .030f * Mathf.Sin(f + 1.5f) - .03f * dive)); var toe = j + (Of(Hips, V(.082f * x, -.105f + .06f * Mathf.Sin(f + 2.4f), -.690f)) - Of(Hips, V(.075f * x, -.070f, -.590f))).normalized * .106f; body.Set(Thigh + side, h, j, ahead); body.Set(Foot + side, j, toe, Vector3.Cross(toe - j, right).normalized);
            }
            if (m.Eats > .05f)
            {
                string kind = way.Seed % 2 == 0 ? "perch" : "peamouth"; float kg = .07f + .05f * (way.Seed % 5) / 5f; if (fish == null || held != kind) { fish?.Hide(); fish = new FishBody(kind, kg); held = kind; } float len = Species.Find(kind).Length(kg) / 100; fish.Lie(origin + nape + turn * V(.018f, -.030f, .152f), turn * Quaternion.Euler(0, 78, 24), len, time);
            }
            else fish?.Hide();
            body.Dress(eye, way.Left < 1.5f ? 1 - way.Left / 1.5f : 0, 1);
        }
    }
}
