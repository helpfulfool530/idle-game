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
        /// <summary>Where the float is drawn during a fight.</summary>
        public Vector3 Bob;
        /// <summary>From 0 (held low) to 1 (raised), and how far it is drawn back for a cast.</summary>
        public float Raised, Back;
        /// <summary>The spot where the line meets the water, if it does.</summary>
        public Vector3 Entry; public bool InWater;

        readonly GameObject blank, grip, drawn; readonly Transform crank, rotor; readonly ArmsView arms; readonly Mesh blankMesh, line; readonly Transform bobber, hook, lure, sticks, bell; readonly Transform[] lures; readonly GameObject[] baits; readonly Material lineSkin;
        Vector3[] rest, restN, bent, bentN; readonly Vector3[] nodes = new Vector3[Nodes + 1]; readonly Vector3[] ways = new Vector3[Nodes + 1]; readonly List<float> rings = new List<float>();
        readonly List<Vector3> path = new List<Vector3>(), p = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        string painted = "", madeRod, madeFloat; float length, yaw, pitch, turned, pull, cranking, forward, whips, gone = 99, idling, sweep, least = -90, more, withRod = 1; bool fought; Vector3 hang, hangSpeed, up, gripAt, force; Quaternion turn = Quaternion.identity; bool begun; readonly Lift lift = new();

        /// <summary>A bottom rod that stands on its rest: where the angler stood who put it there.</summary>
        public bool Rested { get; private set; } public Vector3 Stand { get; private set; } public Vector3 RestAt { get; private set; } public Quaternion RestTurn { get; private set; } = Quaternion.identity; float resting, spun;
        /// <summary>The boat its angler sits in, or nothing. There the rod stands in a holder on the rail: which one (0 left, 1 right), and its turn in the boat's space.</summary>
        public BoatView Aboard; int rail = 1; Quaternion stands = BoatView.Stowed; float rowing; Arms.Thing? idle;
        /// <summary>The rod is in the hands, and nothing else is.</summary>
        public bool InHands => rowing <= 0 && resting <= 0;
        /// <summary>Puts the rod on its rest, pointing to where the line goes.</summary>
        public void Put(Walker who, Vector3 to)
        {
            if (Aboard != null) { var d = Aboard.Of.In(N(to)) - Boat.Seat; rail = d.X < 0 ? 0 : 1; float yaw = Mathf.Atan2(d.X, d.Z) * Mathf.Rad2Deg; stands = Quaternion.Euler(-24, rail == 1 ? Mathf.Clamp(yaw, 4, 172) : Mathf.Clamp(yaw, -172, -4), 0); Rested = true; Carried(who); return; }
            var way = to - who.Feet; way.y = 0; Rested = true; Stand = who.Feet; RestTurn = Quaternion.LookRotation(way.normalized) * Quaternion.Euler(-21, 0, 0); RestAt = who.Feet + RestTurn * Vector3.right * 0.34f + way.normalized * 0.42f + Vector3.up * 0.62f;
        }
        /// <summary>A rod in a holder goes where the boat goes.</summary>
        void Carried(Walker who) { var turn = BoatView.Turn(Aboard.Of); Stand = who.Feet; RestAt = U(Aboard.Of.Out(N(BoatView.Holder(rail * 2 - 1)))); RestTurn = turn * stands; }
        public void Take() => Rested = false;
        /// <summary>It lies there, and the hands are free.</summary>
        public bool Lies => Rested && resting >= 1;
        /// <summary>Another rod is in the hands now, and comes up from below, as after a catch.</summary>
        public void Fresh() { Rested = false; resting = 0; withRod = 0; }
        /// <summary>Takes up the rod that lies on that rest.</summary>
        public void From(Vector3 at, Quaternion turn) { RestAt = at; RestTurn = turn; resting = 1; withRod = 1; Rested = false; }

        static void Hand(GameObject g) { g.layer = WaterView.HandLayer; foreach (Transform x in g.transform) Hand(x.gameObject); }

        public RodView()
        {
            blankMesh = new Mesh { name = "blank" }; blankMesh.MarkDynamic(); blank = Landscape.Still("blank", blankMesh, Art.Plain(new Color(0.035f, 0.045f, 0.05f), 0.28f), null);
            grip = new GameObject("grip"); (crank, rotor) = Handle(grip.transform); var metal = Metal();
            arms = new ArmsView(WaterView.HandLayer); Shape s;

            line = new Mesh { name = "line" }; line.MarkDynamic(); lineSkin = Art.Line(new Color(0.80f, 0.84f, 0.80f, 1)); drawn = Landscape.Still("line", line, lineSkin, null, false);
            bobber = new GameObject("float").transform; hook = new GameObject("hook").transform;
            s = new Shape(); var j = new List<Vector3> { V(0, 0.012f, 0), V(0, 0, 0) }; for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8; j.Add(V(0.004f - 0.004f * Mathf.Cos(a), -0.004f - 0.004f * Mathf.Sin(a), 0)); } j.Add(V(0.008f, 0.001f, 0)); var jr = new List<float>(); for (int i = 0; i < j.Count; i++) jr.Add(i == j.Count - 1 ? 0.0001f : 0.0007f); s.Tube(j, jr, 6); s.Tube(new[] { V(0, 0.12f, 0), V(0, 0.122f, 0), V(0, 0.127f, 0), V(0, 0.129f, 0) }, new[] { 0.0008f, 0.0028f, 0.0028f, 0.0008f }, 8); Landscape.Still("hook", s.Make("hook"), metal, hook, false);
            baits = new GameObject[System.Enum.GetValues(typeof(Bait)).Length]; for (int i = 0; i < baits.Length; i++) if (!Shop.IsLure(i)) baits[i] = MakeBait((Bait)i, hook);
            Hand(blank); Hand(grip); Hand(hook.gameObject);
            lure = new GameObject("lure").transform; lures = new Transform[Shop.Lures.Length]; for (int i = 0; i < lures.Length; i++) lures[i] = Rigs.Lure(Shop.Lures[i], lure);
            sticks = Rigs.Rest(null); bell = Rigs.Bell(null);
        }

        static Material Metal() => Art.Plain(new Color(0.42f, 0.43f, 0.45f), 0.3f);

        /// <summary>The handle of a rod with its reel, along z, held at the origin. Gives back the parts that turn.</summary>
        public static (Transform crank, Transform rotor) Handle(Transform g)
        {
            var metal = Metal(); var dark = Art.Plain(new Color(0.05f, 0.055f, 0.06f), 0.4f); var cork = Art.Thing(Speckled(new Color(0.47f, 0.35f, 0.23f), new Color(0.22f, 0.14f, 0.09f)), null, 0.9f); cork.SetFloat("_Vary", 0);
            var s = new Shape(); s.Tube(new[] { V(0, 0, -0.40f), V(0, 0, -0.39f), V(0, 0, -0.18f), V(0, 0, -0.06f) }, new[] { 0.014f, 0.0165f, 0.0145f, 0.0145f }, 30, 1, 10, true); s.Tube(new[] { V(0, 0, 0.085f), V(0, 0, 0.12f), V(0, 0, 0.26f), V(0, 0, 0.275f) }, new[] { 0.0145f, 0.0155f, 0.0125f, 0.009f }, 30, 1, 10, true); Landscape.Still("cork", s.Make("cork"), cork, g);
            s = new Shape(); s.Tube(new[] { V(0, 0, -0.06f), V(0, 0, 0.085f) }, new[] { 0.0125f, 0.0125f }, 30); Landscape.Still("holder", s.Make("holder"), dark, g); s = new Shape(); foreach (float q in new[] { -0.006f, -0.002f, 0.002f, 0.006f }) s.Tube(new[] { V(0, -0.012f, 0.012f + q), V(0, -0.045f, 0.018f + q), V(0, -0.075f, 0.03f + q * 0.8f) }, new[] { 0.0036f, 0.0033f, 0.0050f }, 12); s.Tube(new[] { V(0, -0.085f, -0.022f), V(0, -0.085f, -0.012f), V(0, -0.085f, 0.030f), V(0, -0.085f, 0.038f) }, new[] { 0.012f, 0.023f, 0.026f, 0.02f }, 16, 1, 1, true); s.Tube(new[] { V(0, -0.012f, -0.035f), V(0, -0.012f, 0.06f) }, new[] { 0.005f, 0.005f }, 12); Landscape.Still("seat", s.Make("seat"), dark, g);
            var rotor = new GameObject("rotor"); rotor.transform.SetParent(g, false); rotor.transform.localPosition = V(0, -0.085f, 0.04f); s = new Shape(); s.Tube(new[] { V(0, 0, 0), V(0, 0, 0.018f) }, new[] { 0.027f, 0.029f }, 18, 1, 1, true); foreach (int q in new[] { -1, 1 }) s.Tube(new[] { V(q * 0.027f, 0, 0.01f), V(q * 0.033f, 0, 0.03f), V(q * 0.031f, 0, 0.052f) }, new[] { 0.005f, 0.005f, 0.004f }, 7); var arc = new List<Vector3>(); var thin = new List<float>(); for (int i = 0; i <= 10; i++) { float a = Mathf.PI * i / 10; arc.Add(V(Mathf.Cos(a) * 0.032f, Mathf.Sin(a) * 0.035f, 0.052f + 0.012f * Mathf.Sin(a))); thin.Add(0.0011f); } s.Tube(arc, thin, 5); Landscape.Still("rotor", s.Make("rotor"), metal, rotor.transform);
            s = new Shape(); s.Tube(new[] { V(0, -0.085f, 0.056f), V(0, -0.085f, 0.061f), V(0, -0.085f, 0.062f), V(0, -0.085f, 0.084f), V(0, -0.085f, 0.085f), V(0, -0.085f, 0.092f) }, new[] { 0.022f, 0.022f, 0.0185f, 0.0185f, 0.0215f, 0.018f }, 20, 1, 1, true); Landscape.Still("spool", s.Make("spool"), Art.Plain(new Color(0.34f, 0.36f, 0.35f), 0.45f), g);
            var crank = new GameObject("crank"); crank.transform.SetParent(g, false); crank.transform.localPosition = V(-0.026f, -0.085f, 0.004f); s = new Shape(); s.Tube(new[] { V(0.01f, 0, 0), V(-0.018f, 0, 0), V(-0.0225f, -0.0015f, 0), V(-0.0245f, -0.006f, 0), V(-0.027f, -0.05f, 0) }, new[] { 0.004f, 0.004f, 0.0042f, 0.0042f, 0.0036f }, 12); s.Tube(new[] { V(-0.024f, -0.05f, 0), V(-0.029f, -0.05f, 0), V(-0.032f, -0.05f, 0), V(-0.044f, -0.05f, 0), V(-0.056f, -0.05f, 0), V(-0.060f, -0.05f, 0) }, new[] { 0.004f, 0.0075f, 0.0092f, 0.0092f, 0.0096f, 0.0065f }, 28, 1, 1, true); Landscape.Still("crank", s.Make("crank"), metal, crank.transform);
            return (crank.transform, rotor.transform);
        }

        /// <summary>Cork: pale, with dark pores.</summary>
        static Texture2D Speckled(Color pale, Color pore)
        {
            const int n = 128; var px = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float a = M.Fractal(x * 0.09f + 3, y * 0.09f, 3), b = M.Noise(x * 0.42f + 60, y * 0.27f + 9); px[y * n + x] = Color.Lerp(pale * (0.82f + 0.36f * a), pore, M.Smooth(0.70f, 0.84f, b) * 0.8f); px[y * n + x].a = 1; }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "cork" }; t.SetPixels(px); t.Apply(true, true); return t;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Holds up a fish that was landed: its middle, the way of its head and of its back. Comes after <see cref="Show"/>.</summary>
        /// <summary>The angler bends down to a fish that lies in the shallows: the shoulders go with the head, so that the arms reach it as they reach one that is held up.</summary>
        public void Stoop(Transform eye) => arms.Root.SetPositionAndRotation(eye.position - eye.rotation * U(Arms.Eyes), eye.rotation);
        public void Present(string kind, Vector3 middle, Vector3 ahead, Vector3 back, float metres, float plump) { arms.Arms.Carry(laid.Result, arms.In(middle), arms.Way(ahead), arms.Way(back)); arms.Arms.Tense(1, firm); arms.Arms.Tense(0, turns); arms.Show(); }

        // How the hands will lie on the fish is worked out beside the game while it is still on the line.
        System.Threading.Tasks.Task<Arms.Cradle> laid; (string, float, float) of;
        /// <summary>Whether that is known already. A fish that is landed within a moment is taken into the hands a moment later.</summary>
        public bool Knows(string kind, float metres, float plump) { Lay(kind, metres, plump); return laid.IsCompleted; }
        /// <summary>How the hands lie on a fish, and how its fins lie in them.</summary>
        public Arms.Cradle Cradle(string kind, float metres, float plump) { Lay(kind, metres, plump); return laid.Result; }
        void Lay(string kind, float metres, float plump)
        {
            if (of == (kind, metres, plump)) return; of = (kind, metres, plump); var f = FishPicture.Find(kind); var m = ArmsView.Model; var body = f != null ? new Arms.Body(metres, plump, f.Drawn) : new Arms.Body(metres, t => (-0.32f + 0.80f * t, 0, 0.05f + 0.07f * Mathf.Sin(t * 2.4f), 0.02f + 0.04f * Mathf.Sin(t * 2.4f))); laid = System.Threading.Tasks.Task.Run(() => Arms.Lay(m, body));
        }

        static GameObject MakeBait(Bait b, Transform parent)
        {
            var s = new Shape(); Color c; void Worm(float r, int coils, float len) { var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 22; i++) { float q = i / 22f; a.Add(V(0.004f + Mathf.Sin(q * coils * 6.28f) * 0.006f, 0.004f - q * len, Mathf.Cos(q * coils * 5) * 0.006f)); w.Add(r * Mathf.Sin(Mathf.Clamp01(q * 1.05f + 0.06f) * Mathf.PI) + 0.0004f); } s.Tube(a, w, 8); }
            void Ball(Vector3 at, float r, float flat = 1) { var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 8; i++) { float q = Mathf.PI * i / 8; a.Add(at - Vector3.up * Mathf.Cos(q) * r * flat); w.Add(Mathf.Sin(q) * r + 0.0001f); } s.Tube(a, w, 10); }
            switch (b)
            {
                case Bait.RedWorm: Worm(0.0018f, 2, 0.032f); c = new Color(0.42f, 0.12f, 0.10f); break; case Bait.Nightcrawler: Worm(0.003f, 2, 0.055f); c = new Color(0.36f, 0.17f, 0.15f); break; case Bait.Maggot: Worm(0.0016f, 1, 0.011f); Ball(V(0.008f, -0.006f, 0.002f), 0.0019f, 2.6f); c = new Color(0.86f, 0.80f, 0.66f); break;
                case Bait.Corn: Ball(V(0.004f, -0.008f, 0), 0.0042f, 0.8f); Ball(V(0.0075f, -0.002f, 0.001f), 0.004f, 0.8f); c = new Color(0.90f, 0.65f, 0.12f); break; case Bait.Bread: Ball(V(0.004f, -0.006f, 0), 0.0065f, 0.9f); c = new Color(0.90f, 0.86f, 0.76f); break; case Bait.Cricket: Ball(V(0.004f, -0.004f, 0), 0.0032f, 2.6f); foreach (int q in new[] { -1, 1 }) s.Tube(new[] { V(0.004f, -0.004f, 0), V(0.004f + q * 0.008f, 0.003f, 0.003f), V(0.004f + q * 0.010f, -0.012f, 0.002f) }, new[] { 0.0008f, 0.0006f, 0.0003f }, 4); c = new Color(0.16f, 0.11f, 0.06f); break;
                default: Ball(V(0.004f, -0.007f, 0), 0.0033f); Ball(V(0.008f, -0.003f, 0.001f), 0.0031f); c = new Color(0.90f, 0.32f, 0.12f); break; case Bait.Boilie: Ball(V(0.004f, -0.016f, 0), 0.0070f); s.Tube(new[] { V(0.004f, -0.010f, 0), V(0.004f, -0.004f, 0) }, new[] { 0.0004f, 0.0004f }, 4); c = new Color(0.55f, 0.25f, 0.10f); break;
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
        public void Hold(float dt, Walker who, Trip trip, bool raise, Swing swing)
        {
            if (Aboard != null) { if (!Rested && resting <= 0) { rail = 1; stands = BoatView.Stowed; } Carried(who); } rowing = Aboard != null ? who.Oars : 0;
            if (trip.Rod.Id != madeRod) Build(trip.Rod.Kind); if (trip.Rod.Id + trip.Reel.Id != painted) { painted = trip.Rod.Id + trip.Reel.Id; Goods.Paint(grip.transform, blank, trip.Rod.Id, trip.Reel.Id); } if (trip.Way == Way.Bottom) { if (trip.Rig.SinkerId != madeFloat) { madeFloat = trip.Rig.SinkerId; foreach (Transform x in bobber) Object.Destroy(x.gameObject); Rigs.Sinker(trip.Rig.Sinker, bobber); } } else if (trip.Rig.FloatId != madeFloat) BuildFloat(trip.Rig.Float);
            if (!begun) { yaw = who.Yaw; pitch = who.Pitch; }
            yaw = Mathf.LerpAngle(yaw, who.Yaw, 1 - Mathf.Exp(-dt * 11)); pitch = Mathf.Lerp(pitch, who.Pitch, 1 - Mathf.Exp(-dt * 11));
            // A strike goes through to its end, however short the button is pressed. With a fish on, the rod comes down only as fast as the line comes in or the fish takes it, so that the line stays tight.
            bool fights = trip.Doing == Doing.Fighting; if (fights && !fought) sweep = 0.35f; fought = fights; sweep -= dt; if (fights && sweep > 0) raise = true;
            Raised = lift.Step(dt, raise, fights ? trip.Fight.Pull / Fight.G / trip.Rod.Load : 0, fights ? trip.Fight.Loose : 0, fights ? sweep > 0 : trip.Doing == Doing.Waiting); Back = swing.Back; forward = swing.Forward; whips = swing.Bends; gone = swing.Gone;
            // It goes with the gaze, but never into the water or the planks. The more a fish bends it, the higher it can be lifted before its tip leaves the picture.
            withRod = Mathf.MoveTowards(withRod, trip.Doing == Doing.Landed ? 0 : 1, dt * 4); float long_ = trip.Rod.Kind.Length;
            if (begun) { float under = Mathf.Max(0, Landscape.Floor(Tip.x, Tip.z)) + (trip.Doing == Doing.Ready ? 0.5f : 0.3f) + (Aboard != null ? 0.25f : 0); least = Mathf.Lerp(least, Mathf.Asin(Mathf.Clamp((under - gripAt.y) / long_, -0.95f, 0.6f)) * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * 9)); var eye = who.Eye.transform; float High(Vector3 at) { var q = eye.InverseTransformPoint(at); return Mathf.Atan2(q.y, Mathf.Max(0.3f, q.z)) * Mathf.Rad2Deg; } more = Mathf.Lerp(more, fights ? Raised * Mathf.Clamp(more + 25 - High(BentTip), 0, 32) : 0, 1 - Mathf.Exp(-dt * 4)); }
            var body = Quaternion.Euler(Arms.Trunk(pitch, withRod), yaw, 0); var (seat, way) = Arms.RodAt(pitch, Raised, Back, forward, long_, least, more, (1 - Mathf.SmoothStep(0, 1, cranking)) * (1 - Back)); gripAt = who.Eye.transform.position + body * U(seat - Arms.Eyes);
            turn = body * new Quaternion(way.X, way.Y, way.Z, way.W); resting = Mathf.MoveTowards(resting, Rested ? 1 : 0, dt * 2.6f); float stowed = Mathf.Max(resting, M.Smooth(0, 0.55f, rowing)); if (stowed > 0) { float q = Mathf.SmoothStep(0, 1, stowed); gripAt = Vector3.Lerp(gripAt, RestAt, q); turn = Quaternion.Slerp(turn, RestTurn, q); } Axis = turn * Vector3.forward; up = turn * Vector3.up; Tip = gripAt + Axis * trip.Rod.Kind.Length;
            // The body stands behind the eyes; only its arms are drawn.
            var trunk = body; if (rowing > 0) trunk = Quaternion.Slerp(body, BoatView.Turn(Aboard.Of) * Quaternion.Euler(who.Lean, 0, 0), M.Smooth(0.2f, 0.9f, rowing)); arms.Root.SetPositionAndRotation(who.Eye.transform.position - trunk * U(Arms.Eyes), trunk); grip.transform.SetPositionAndRotation(gripAt, turn); if (!begun) { begun = true; BentTip = Tip; hang = Tip + Vector3.down * 0.9f; }
        }

        /// <summary>Draws everything where the model has put it.</summary>
        public void Show(float dt, Trip trip, Camera eye, float wind)
        {
            // With a fish in the hands the rod lies aside, and so do the line and the hook.
            if (trip.Doing == Doing.Fighting && trip.Fight != null) Lay(trip.Fight.Kind.Id, trip.Fight.Kind.Length(trip.Fight.Weight) / 100, Mathf.Sqrt(Species.Plump(trip.Fight.Weight)));
            bool aside = trip.Doing == Doing.Landed; blank.SetActive(!aside); grip.SetActive(!aside); drawn.SetActive(!aside); if (aside) { bobber.gameObject.SetActive(false); hook.gameObject.SetActive(false); lure.gameObject.SetActive(false); bell.gameObject.SetActive(false); sticks.gameObject.SetActive(false); arms.Seen = true; hang = BentTip + Vector3.down; hangSpeed = Vector3.zero; InWater = false; return; }

            // How hard the line pulls the tip, and from where.
            Vector3 end = trip.Doing == Doing.Ready || trip.Doing == Doing.Landed ? hang : trip.Doing == Doing.Fighting ? U(trip.Fight.At) : trip.Doing == Doing.Waiting && trip.Way != Way.Float ? U(trip.Hook) : U(trip.Float); float want;
            switch (trip.Doing) { case Doing.Fighting: want = trip.Fight.Pull / 9.81f; break; case Doing.Casting: want = 0.35f * Mathf.Clamp01(1 - trip.Flight * 2); break; case Doing.Waiting: want = trip.Way == Way.Spin ? 0.05f + trip.Speed * trip.Grams * 0.018f + trip.Dip * 3.2f : trip.Way == Way.Bottom ? 0.16f + Mathf.Clamp(trip.Dip * 9, -0.14f, 1.9f) + (wind > 0 ? 0.35f : 0) : 0.05f + (wind > 0 ? 0.12f : 0); break; default: want = Mathf.Min(0.16f, trip.Grams * 0.006f) + Back * 0.25f; break; } want += whips * trip.Rod.Kind.Load * 0.9f;
            pull = Mathf.Lerp(pull, want, 1 - Mathf.Exp(-dt * 16)); var way = (end - BentTip).normalized; if (Back > 0.3f || whips > 0) way = -Axis * 0.3f + up; force = Vector3.Slerp(force == Vector3.zero ? way : force, way, 1 - Mathf.Exp(-dt * 12));
            float k = 0.88f * trip.Rod.Kind.Give / 0.34f * Mathf.Min(1.7f, pull / trip.Rod.Kind.Load) + 0.012f, step = (length - 0.26f) / Nodes; var side = force - Axis * Vector3.Dot(force, Axis); float across = side.magnitude, most = across > 0.05f && Vector3.Dot(force, Axis) > 0 ? across / Vector3.Dot(force, Axis) : 9; side = side / Mathf.Max(0.42f, across) + Vector3.down * 0.02f;
            // It bends towards the fish, and no further than until its tip points there.
            nodes[0] = gripAt + Axis * 0.26f; for (int i = 0; i <= Nodes; i++) { float q = i / (float)Nodes, by = k * 1.25f * Mathf.Pow(q, 1.6f); if (most < 9) by = most * (float)System.Math.Tanh(by / most); ways[i] = (Axis + (side + (most < 9 ? Vector3.zero : force * 0.3f * Mathf.Min(1, k))) * by).normalized; if (i > 0) nodes[i] = nodes[i - 1] + (ways[i - 1] + ways[i]).normalized * step; }
            for (int i = 0; i < rest.Length; i++)
            {
                float f = Mathf.Clamp((rest[i].z - 0.26f) / step, 0, Nodes - 0.001f); int a = (int)f; f -= a; var z = Vector3.Lerp(ways[a], ways[a + 1], f).normalized; var x = Vector3.Cross(up, z).normalized; var y = Vector3.Cross(z, x);
                float over = rest[i].z - 0.26f - (a + f) * step; bent[i] = Vector3.Lerp(nodes[a], nodes[a + 1], f) + x * rest[i].x + y * rest[i].y + z * over; bentN[i] = x * restN[i].x + y * restN[i].y + z * restN[i].z;
            }
            blankMesh.vertices = bent; blankMesh.normals = bentN; blankMesh.bounds = new Bounds(gripAt, Vector3.one * 14); BentTip = nodes[Nodes];

            // The reel turns, and the left hand with it.
            float slip = trip.Fight?.Slip ?? 0; turned += dt * wind * 640; crank.localRotation = Quaternion.Euler(turned, 0, 0); rotor.localRotation = Quaternion.Euler(0, 0, turned * 5.1f);
            idling = wind > 0 || Raised > 0.02f || trip.Doing != Doing.Waiting || gone < 2 ? 0 : idling + dt; bool reel_ = trip.Doing == Doing.Fighting || trip.Doing == Doing.Casting || trip.Doing == Doing.Waiting && idling < 0.8f; cranking = Mathf.MoveTowards(cranking, reel_ ? 1 : 0, dt * (reel_ ? 5 : 1.6f)); float reach = Mathf.SmoothStep(0, 1, cranking); var knob = crank.TransformPoint(new Vector3(-0.043f, -0.05f, 0));
            // It hangs beside the body until there is something to wind, and for a cast it takes the end of the rod.
            var root = arms.Root; var away = root.TransformPoint(new Vector3(-0.20f, 1.02f, 0.30f)); var b = arms.Arms; float oar = M.Smooth(0.4f, 1, rowing); bool free = resting > 0.45f; arms.Seen = !free; Sticks(trip); var hold = arms.In(turn); var seat = Arms.Seat(arms.In(gripAt), hold); var left = Arms.Knob(arms.In(Vector3.Lerp(away, knob, reach)), hold); if (rowing <= 0 || idle == null) idle = left; else left = idle.Value;   // On the way to the oars the left hand comes from where it hung, not from the reel, which goes behind.
            if (oar <= 0) { b.Grasp(1, seat, Arms.Elbow(Back)); b.Grasp(0, left, Arms.Butt(arms.In(gripAt), hold), Mathf.SmoothStep(0, 1, Mathf.Clamp01(Back * 3.5f)), Arms.LeftElbow); }
            else
            {
                // Both hands go to the oars, and the rod stands in its holder behind.
                Arms.Thing Handle(int s) { var (at, end) = Aboard.Grip(s); return b.Oar(s, arms.In(at), -arms.Way(end)); }
                b.Grasp(1, seat, Handle(1), oar, N3.Lerp(Arms.RightElbow, Arms.RightRows, oar)); b.Grasp(0, left, Handle(0), oar, N3.Lerp(Arms.LeftElbow, Arms.LeftRows, oar));
            }
            Firm(dt, trip, wind, oar); arms.Show(); if (Aboard != null) { Aboard.Holds = resting > 0 || rowing > 0 ? rail : -1; Aboard.Held = stands; }

            Line(dt, trip, eye); lineSkin.renderQueue = 3100;
        }

        float firm, turns; // how hard each hand works, 0 to 1
        /// <summary>The muscles of the forearms and the tendons at the wrists tighten with the load and only with it: a strike, a fish that pulls, a cast, winding, rowing, the weight of a fish in the hands. A rod at rest or a shiner on the palm asks for next to nothing.</summary>
        void Firm(float dt, Trip trip, float wind, float oar)
        {
            float load = Mathf.Clamp01(pull / Mathf.Max(0.05f, trip.Rod.Kind.Load)), cast = Mathf.Max(Back, Mathf.Sin(forward * Mathf.PI)); bool fights = trip.Doing == Doing.Fighting;
            float right = Mathf.Max(0.03f + 0.92f * load + (fights ? 0.05f : 0) + (sweep > 0 && Raised > 0.05f ? 0.3f : 0), cast * 0.55f), left = Mathf.Max(wind > 0 ? 0.10f + 0.65f * load : 0.02f, Back * 0.4f); if (trip.InHand != null) { float bears = Mathf.Pow(trip.InHand.Weight / 11, 0.8f); right = left = bears; } if (oar > 0) { float rows = Aboard != null && Aboard.Of.Rowing ? 0.65f : 0.12f; right = Mathf.Lerp(right, rows, oar); left = Mathf.Lerp(left, rows, oar); }
            firm = Mathf.MoveTowards(firm, Mathf.Clamp01(right), dt * 5); turns = Mathf.MoveTowards(turns, Mathf.Clamp01(left), dt * 5); arms.Arms.Tense(1, firm); arms.Arms.Tense(0, turns);
        }

        /// <summary>The two sticks under a rod on its rest, and the bell at its tip.</summary>
        void Sticks(Trip trip)
        {
            bool on = resting > 0 && Aboard == null; if (sticks.gameObject.activeSelf != on) sticks.gameObject.SetActive(on); bool rings_ = trip.Way == Way.Bottom; if (bell.gameObject.activeSelf != rings_) bell.gameObject.SetActive(rings_); if (rings_) { int i = Nodes - 3; bell.SetPositionAndRotation(nodes[i] + Vector3.down * 0.006f, Quaternion.Euler(8 * Mathf.Sin(Time.time * 31) * Mathf.Clamp01(Mathf.Abs(trip.Dip) * 12), 0, 0)); }
            if (on) Rigs.Stand(sticks, RestAt, RestTurn);
        }

        /// <summary>Shows the lure that is tied on, pulled toward a point. Under water it sways and turns the more, the better it runs.</summary>
        void Lure(Trip trip, Vector3 at, Vector3 way, float size, float dt)
        {
            bool on = trip.Way == Way.Spin && !trip.LostHook; if (lure.gameObject.activeSelf != on) lure.gameObject.SetActive(on); if (!on) return; int k = System.Array.IndexOf(Shop.Lures, trip.Rig.Lure); for (int i = 0; i < lures.Length; i++) if (lures[i].gameObject.activeSelf != (i == k)) lures[i].gameObject.SetActive(i == k);
            int layer = trip.Doing == Doing.Ready ? WaterView.HandLayer : 0; if (lure.gameObject.layer != layer) foreach (var x in lure.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = layer;
            spun += dt * trip.Speed * 9; lure.SetPositionAndRotation(at, Quaternion.LookRotation(way.sqrMagnitude < 1e-6f ? Vector3.up : way, Mathf.Abs(way.normalized.y) > 0.98f ? Axis : Vector3.up)); lure.localScale = Vector3.one * size; var blade = lures[k].Find("blade"); bool wet = trip.Doing == Doing.Waiting; float run = wet ? Mathf.Clamp01(trip.Speed / 0.3f) : 0;
            if (trip.Rig.Lure.Kind == Bait.Spinner) blade.localRotation = Quaternion.Euler(0, 0, spun * 170 % 360); else blade.localRotation = Quaternion.Euler(0, 9 * run * Mathf.Sin(spun * 2.6f), (trip.Rig.Lure.Kind == Bait.Spoon ? 38 : 13) * run * Mathf.Sin(spun * 2.6f + 0.6f));
        }

        void Line(float dt, Trip trip, Camera eye)
        {
            path.Clear(); path.Add(grip.transform.TransformPoint(new Vector3(0, -0.063f, 0.075f))); float step = (length - 0.26f) / Nodes;
            for (int i = 0; i < rings.Count; i += 2) { float f = Mathf.Clamp((rings[i] - 0.26f) / step, 0, Nodes); int a = Mathf.Min((int)f, Nodes - 1); var z = ways[a]; var x = Vector3.Cross(up, z).normalized; path.Add(Vector3.Lerp(nodes[a], nodes[a + 1], f - a) + Vector3.Cross(z, x) * rings[i + 1]); }
            var from = path[path.Count - 1]; float view = eye.fieldOfView / Walker.Wide, far; InWater = false; bool idle = trip.Doing == Doing.Ready || trip.Doing == Doing.Landed; for (int i = 0; i < baits.Length; i++) if (baits[i] != null) baits[i].SetActive(i == trip.Rig.Bait && trip.Baited); bool spin = trip.Way == Way.Spin, low_ = trip.Way == Way.Bottom;
            if (idle)
            {
                // The rig hangs from the tip and swings.
                float len = Mathf.Min(spin ? 0.55f : low_ ? 0.7f : 1.0f, Mathf.Max(0.25f, from.y - Mathf.Max(0, Landscape.Floor(from.x, from.z)) - 0.1f)); hangSpeed += Vector3.down * 9.8f * dt; hangSpeed *= Mathf.Exp(-dt * 0.9f); var next = hang + hangSpeed * dt; var off = next - from; if (off.magnitude > 6) off = Vector3.down * len; next = from + off.normalized * len; hangSpeed = Vector3.ClampMagnitude((next - hang) / Mathf.Max(dt, 1e-4f), 8); hang = next;
                path.Add(hang); if (spin) { bobber.gameObject.SetActive(false); hook.gameObject.SetActive(false); Lure(trip, hang, from - hang, 1.5f, dt); Ribbon(eye, trip.Reel.Line.Thick / 1000); return; } Lure(trip, hang, Vector3.up, 1, dt);
                Float(hang, Quaternion.FromToRotation(Vector3.up, (from - hang).normalized), 1); float low = low_ ? 0.45f : Mathf.Min(1.0f, trip.Rig.Depth); var h = hang + ((hang - from).normalized * 0.6f + Vector3.down * 0.4f).normalized * low; float ground = Landscape.Floor(h.x, h.z) + 0.03f; if (h.y < ground) h.y = ground; path.Add(h); hook.gameObject.SetActive(!trip.LostHook); bobber.gameObject.SetActive(!trip.LostFloat); hook.SetPositionAndRotation(h, Quaternion.Euler(0, eye.transform.eulerAngles.y, 0)); hook.localScale = Vector3.one * 1.6f;
            }
            else if (trip.Doing == Doing.Casting) { var f = U(trip.Float); Sag(from, f, 0.6f + 0.05f * Vector3.Distance(from, f), -10); Lure(trip, f, f - from, 1.6f, dt); bobber.gameObject.SetActive(!spin); Float(f, Quaternion.FromToRotation(Vector3.up, (from - f).normalized), 1.3f); hook.gameObject.SetActive(false); hang = f; hangSpeed = Vector3.zero; }
            else if (trip.Doing == Doing.Waiting && trip.Way != Way.Float)
            {
                // The line goes into the water and straight on to the lure or the weight.
                var f = U(trip.Hook); float top = spin && trip.Rig.Lure.Sink <= 0 && !trip.LostHook ? Mathf.Clamp01(1.4f + f.y / 0.05f) : 0, size_ = Mathf.Clamp(Vector3.Distance(f, eye.transform.position) / Mathf.Lerp(4, 2.6f, top) * view, 1.2f, Mathf.Lerp(3, 4.5f, top));
                // A lure that floats lies on the water with its tail down, and comes level when it is drawn along.
                f.y = Mathf.Lerp(f.y, (0.015f - 0.007f * Mathf.Clamp01(trip.Speed / 0.4f)) * size_ + 0.003f * Mathf.Sin(Time.time * 2.3f), top); InWater = f.y < 0 && from.y > 0; Entry = InWater ? Vector3.Lerp(from, f, from.y / (from.y - f.y)) : f; Sag(from, Entry, 0.004f + Mathf.Max(0, trip.LineOut - Vector3.Distance(from, f)), 0.004f); bobber.gameObject.SetActive(false); hook.gameObject.SetActive(false); far = Vector3.Distance(f, eye.transform.position);
                float flat = new Vector2(from.x - f.x, from.z - f.z).magnitude; Lure(trip, f, new Vector3(from.x - f.x, Mathf.Lerp(Mathf.Clamp(from.y - f.y, 0, 0.12f * flat + 0.1f), flat * Mathf.Lerp(0.32f, 0.06f, trip.Speed / 0.4f), top), from.z - f.z), size_, dt); hang = f; hangSpeed = Vector3.zero;
            }
            else if (trip.Doing == Doing.Waiting)
            {
                Lure(trip, Vector3.zero, Vector3.up, 1, dt);
                var f = U(trip.Float); far = Vector3.Distance(f, eye.transform.position); float size = Mathf.Clamp(far / 4 * view, 1, 5), bob = 0.004f * Mathf.Sin(Time.time * 2.1f) + 0.003f * Mathf.Sin(Time.time * 3.7f + 1); Entry = f; InWater = true;
                var lean = new Vector3(from.x - f.x, 0, from.z - f.z).normalized; var q = Quaternion.AngleAxis(trip.Tilt * 84 + 4 * Mathf.Sin(Time.time * 1.7f), Vector3.Cross(Vector3.up, -lean)); bobber.gameObject.SetActive(true); Float(f + Vector3.up * (bob - trip.Dip * Mathf.Max(1, size * 0.6f)), q, size); hook.gameObject.SetActive(false);
                int first = path.Count; Sag(from, f + Vector3.up * 0.004f, Mathf.Max(0.02f, trip.LineOut - Vector3.Distance(from, f)), 0.006f); hang = f;
                // In a river the current has bent it: each piece lies as far beside the straight way as the water has taken it.
                if (Lake.Runs) for (int i = first; i < path.Count; i++) { float at = (i - first + 1f) / (path.Count - first) * (Trip.Knots - 1), low = Mathf.Clamp01((from.y - path[i].y) / Mathf.Max(0.1f, from.y)); int k = Mathf.Min((int)at, Trip.Knots - 2); var o = (System.Numerics.Vector2.Lerp(trip.Bow[k], trip.Bow[k + 1], at - k) - System.Numerics.Vector2.Lerp(trip.Bow[0], trip.Bow[Trip.Knots - 1], at / (Trip.Knots - 1))) * (low * low); path[i] += new Vector3(o.X, 0, o.Y); } hangSpeed = Vector3.zero;
            }
            else
            {
                var f = U(trip.Fight.At); InWater = f.y < 0 && from.y > 0; Entry = InWater ? Vector3.Lerp(from, f, from.y / (from.y - f.y)) : f; float free = Mathf.Exp(-trip.Fight.Pull / 1.5f); /* a loaded line is straight */ Sag(from, InWater ? Entry : f, 0.004f * free + trip.Fight.Loose, 0.004f, free);
                Lure(trip, f, from - f, 1.3f, dt); var b = U(trip.Float); bool over = b.y > 0 && !spin; bobber.gameObject.SetActive(over);
                // On a loose line the float sinks back to the water, to where the line goes in.
                if (over && InWater) { b = Vector3.Lerp(b, Entry, Mathf.Clamp01(trip.Fight.Loose / 0.25f)); b.y = Mathf.Max(b.y, 0.004f); } Bob = b; if (over) Float(b, Quaternion.FromToRotation(Vector3.up, (from - b).normalized), Mathf.Clamp(Vector3.Distance(b, eye.transform.position) / 6 * view, 1, 2.5f)); hook.gameObject.SetActive(false); hang = f; hangSpeed = Vector3.zero;
            }
            Ribbon(eye, trip.Reel.Line.Thick / 1000);
        }

        void Float(Vector3 at, Quaternion q, float size) { bobber.SetPositionAndRotation(at, q); bobber.localScale = Vector3.one * size; }

        /// <summary>Line that is longer than the way hangs through, and lies down on the water.</summary>
        void Sag(Vector3 a, Vector3 b, float slack, float floor, float free = 1)
        {
            float span = Vector3.Distance(a, b), deep = Mathf.Min(span * 0.45f, Mathf.Sqrt(0.375f * span * slack)) + span * 0.004f * free; const int n = 28; float high = a.y - floor, flat = Mathf.Max(0.01f, new Vector2(b.x - a.x, b.z - a.z).magnitude);
            // Too long to hang free, it comes down in a soft curve that lies on the water from "touch" on, and floats straight to its end from there.
            if (b.y < floor + 0.02f && high > 0.2f && deep > high / 4)
            {
                float touch = Mathf.Clamp(2 * high * high / (3 * (slack + high * high / (2 * flat))), flat * 0.12f, flat);
                for (int i = 1; i <= n; i++) { float q = Mathf.Pow(i / (float)n, 1.4f), up = Mathf.Max(0, 1 - q * flat / touch); var v = Vector3.Lerp(a, b, q); v.y = floor + high * up * up; path.Add(v); }
                return;
            }
            for (int i = 1; i <= n; i++) { float q = i / (float)n; var v = Vector3.Lerp(a, b, q) + Vector3.down * (4 * q * (1 - q) * deep); if (v.y < floor) v.y = floor; path.Add(v); }
        }

        /// <summary>A line that would go through the boat lies over its rail instead.</summary>
        void Clear()
        {
            if (Hulls == null) return; foreach (var h in Hulls)
            {
                if (h.Tube) continue; for (int i = rings.Count / 2 + 2; i < path.Count; i++) { if (path[i].y > 0.9f) continue; var q = h.In(N(path[i])); if (Mathf.Abs(q.Z) > Boat.Long / 2 + 0.02f) continue; float z = Mathf.Clamp(q.Z, -Boat.Long / 2, Boat.Long / 2); if (Mathf.Abs(q.X) > Boat.Half(z) + 0.035f) continue; float over = Boat.Rail(z) + 0.03f; if (q.Y < over) { q.Y = over; path[i] = U(h.Out(q)); } }
            }
        }
        /// <summary>The boats that lie here, whose planks no line goes through.</summary>
        public List<Boat> Hulls;

        void Ribbon(Camera eye, float thick)
        {
            Clear();
            p.Clear(); c.Clear(); t.Clear(); var at = eye.transform.position; float pixel = 2 * Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Max(200, eye.pixelHeight) * Mathf.Max(1, eye.pixelHeight / 1080f);
            for (int i = 0; i < path.Count; i++)
            {
                var dir = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]; var to = path[i] - at; float d = Mathf.Max(0.05f, to.magnitude), w = Mathf.Max(thick * 2, pixel * d * 0.9f); var side = Vector3.Cross(dir, to).normalized * w * 0.5f;
                p.Add(path[i] - side); p.Add(path[i] + side); var colour = new Color(1, 1, 1, Mathf.Clamp(0.30f + thick * 2.2f / w, 0.34f, 0.85f)); c.Add(colour); c.Add(colour); if (i > 0) { int b = i * 2; t.Add(b - 2); t.Add(b - 1); t.Add(b); t.Add(b); t.Add(b - 1); t.Add(b + 1); }
            }
            line.Clear(); line.SetVertices(p); line.SetColors(c); line.SetTriangles(t, 0); line.bounds = new Bounds(at, Vector3.one * 200);
        }
    }
}
