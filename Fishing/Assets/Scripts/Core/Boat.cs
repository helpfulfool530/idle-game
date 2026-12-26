using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>What the rower asks for: ahead (1) or back (-1), to the right (1) or the left (-1), and whether to put the back into it.</summary>
    public struct Row { public float Ahead, Turn; public bool Hard; /* where somebody with fins wants to go, in radians to the right of the bow */ public float Aside; }
    /// <summary>Tied up at the lodge's dock, out on the lake with the angler in it, or left somewhere along the bank.</summary>
    public enum Berth : byte { Moored, Afloat, Landed }
    public enum Anchor : byte { Up, Sinking, Down, Rising }

    /// <summary>
    /// A wooden rowing boat of 3.9 metres with one angler in it. Oars push it in strokes, water holds it back, the wind and a strong fish carry it off, and
    /// an anchor on ten metres of rope keeps it in its place. Land, wood, the dock and thick lilies stop it. Metres, seconds and newtons; in the boat's own space
    /// x is to the right, y up from the water that it floats in, and z ahead. The angler sits facing the bow and pushes the oars, as people do in the drift boats of the rivers here.
    /// </summary>
    public sealed partial class Boat
    {
        // ---- the hull ----

        public const float Long = 3.9f, Wide = 1.42f;
        /// <summary>Where the angler sits, where the thole pins stand, how long an oar is outside of them and inside, and where the anchor's rope leaves the bow.</summary>
        public static readonly Vector3 Seat = new Vector3(0, 0.17f, -0.14f), Pin = new Vector3(0.69f, 0.43f, 0.34f), Cleat = new Vector3(0, 0.50f, 1.72f);
        public const float Outside = 1.62f, Inside = 0.63f;
        /// <summary>Metres of rope on the anchor.</summary>
        public const float RopeLong = 10;

        /// <summary>Half the width at the rail, and the heights of keel and rail, at a place between the stern (-1.95) and the bow (1.95). The water's shader knows the same three lines.</summary>
        public static float Half(float z) { float t = M.Clamp01(z / Long + 0.5f); return Wide / 2 * (t < 0.42f ? 1 - 0.27f * Sq((0.42f - t) / 0.42f) : 1 - (float)Math.Pow((t - 0.42f) / 0.58f, 2.5)); }
        public static float Keel(float z) { float t = M.Clamp01(z / Long + 0.5f); return -0.17f + (t > 0.78f ? 0.62f * (float)Math.Pow((t - 0.78f) / 0.22f, 2.6) : t < 0.25f ? 0.09f * Sq((0.25f - t) / 0.25f) : 0); }
        public static float Rail(float z) { float t = M.Clamp01(z / Long + 0.5f); return t > 0.42f ? 0.37f + 0.19f * Sq((t - 0.42f) / 0.58f) : 0.37f + 0.06f * Sq((0.42f - t) / 0.42f); }
        /// <summary>Half the width at a height.</summary>
        public static float Half(float z, float y) { float top = Rail(z), q = M.Clamp01((top - y) / Math.Max(0.01f, top - Keel(z))); return Half(z) * (1 - 0.16f * q) * (float)Math.Pow(1 - Math.Pow(q, 2.4), 0.55); }
        static float Sq(float x) => x * x;

        // ---- where it is ----

        public World World { get; private set; }
        public Berth Lies = Berth.Moored;
        /// <summary>The middle of the boat, x and z, how it moves, the bearing of its bow in radians from north to east, and how it turns.</summary>
        public Vector2 At, Speed; public float Head, Spin;
        /// <summary>Right side down, bow up (both in radians), and metres above the calm water.</summary>
        public float Roll, Pitch, Heave; float rolls, pitches, heaves;
        /// <summary>For each oar, left and right: how far the blade is ahead of the pin (radians), and how deep it is in the water, from 0 (out) to 1.</summary>
        public readonly float[] Swing = new float[2], Dip = new float[2];
        /// <summary>The rower has the oars in the hands and is at a stroke.</summary>
        public bool Rowing => stage != Stage.Rest;
        /// <summary>How hard the oars pull at this moment, from 0 to about 1.</summary>
        public float Effort { get; private set; }
        /// <summary>Which place at the dock is its own.</summary>
        public int Number;

        public Anchor Anchor; public Vector3 AnchorAt; public float Rope;
        /// <summary>The anchor lies on the bed, or hangs in deep water at the end of its rope; and it is dragged along.</summary>
        public bool Bites, Drags;
        /// <summary>Newtons on the rope.</summary>
        public float Strain { get; private set; }

        /// <summary>What just happened, for the sounds and the rings: a blade went in, came out, the boat ran into something (0 to 1), the anchor went in, and came to the bed.</summary>
        public bool Caught, Freed, Plunged, Touched; public float Bumped;

        /// <summary>The other boats on the lake: their middle and their bearing.</summary>
        public readonly List<Vector3> Others = new List<Vector3>();

        const float Mass = 215, Inertia = 350, Tick = 1 / 60f;
        enum Stage { Rest, Reach, Drive } Stage stage; float time, lasts, much; readonly float[] power = new float[2], from = new float[2]; bool hard; float left;

        public Boat(World world, int number = 0) { World = world; Number = number; Moor(); }

        // ---- directions ----

        public Vector2 Bow => new Vector2((float)Math.Sin(Head), (float)Math.Cos(Head)); public Vector2 Right => new Vector2((float)Math.Cos(Head), -(float)Math.Sin(Head));

        /// <summary>From the boat's space to the lake's, with all its rocking, and the same for a direction.</summary>
        public Vector3 Out(Vector3 p) { var v = Way(p); return new Vector3(At.X + v.X, Heave + v.Y, At.Y + v.Z); }
        public Vector3 Way(Vector3 p)
        {
            float cq = (float)Math.Cos(Roll), sq = (float)Math.Sin(Roll), cp = (float)Math.Cos(Pitch), sp = (float)Math.Sin(Pitch); float x = p.X * cq + p.Y * sq, y = p.Y * cq - p.X * sq, z = p.Z * cp - y * sp; y = y * cp + p.Z * sp; var f = Bow; var r = Right;
            return new Vector3(r.X * x + f.X * z, y, r.Y * x + f.Y * z);
        }
        /// <summary>From the lake to the boat's space.</summary>
        public Vector3 In(Vector3 p)
        {
            var d = new Vector2(p.X, p.Z) - At; float x = Vector2.Dot(d, Right), z = Vector2.Dot(d, Bow), y = p.Y - Heave, cq = (float)Math.Cos(Roll), sq = (float)Math.Sin(Roll), cp = (float)Math.Cos(Pitch), sp = (float)Math.Sin(Pitch);
            float y1 = y * cp - z * sp; z = z * cp + y * sp; return new Vector3(x * cq - y1 * sq, y1 * cq + x * sq, z);
        }
        /// <summary>True where the boat is, seen from above.</summary>
        public bool Over(Vector2 p, float margin = 0) { var d = p - At; float x = Math.Abs(Vector2.Dot(d, Right)), z = Vector2.Dot(d, Bow); return Math.Abs(z) < End + margin && x < Side(M.Clamp(z, -End, End)) + margin; }
        /// <summary>Puts something that floats beside the boat, if it is where the boat is. True if it had to be moved.</summary>
        public bool Aside(ref Vector3 p, float margin = 0.06f)
        {
            var d = new Vector2(p.X, p.Z) - At; float x = Vector2.Dot(d, Right), z = Vector2.Dot(d, Bow); if (Math.Abs(z) > End + margin) return false; float half = Side(M.Clamp(z, -End, End)) + margin; if (Math.Abs(x) >= half) return false;
            var to = At + Bow * z + Right * (x < 0 ? -half : half); p.X = to.X; p.Z = to.Y; return true;
        }
        /// <summary>Metres from a place to the boat's side.</summary>
        public float Beside(Vector2 p) { var d = p - At; float z = Vector2.Dot(d, Bow), on = M.Clamp(z, -End, End), x = Math.Abs(Vector2.Dot(d, Right)); return new Vector2(Math.Max(0, x - Side(on)), z - on).Length(); }

        // ---- the dock ----

        /// <summary>The four places at the lodge's dock, two on each side, the bow toward the lake.</summary>
        public static Vector2 Place(int number, out float head)
        {
            var d = Lake.DockDir; var side = new Vector2(d.Y, -d.X); head = (float)Math.Atan2(d.X, d.Y); number = Math.Abs(number) % 4; return Lake.DockStart + d * (number < 2 ? 11.9f : 7.5f) + side * ((number % 2 == 0 ? -1 : 1) * (Lake.DockWidth / 2 + 0.98f));
        }

        /// <summary>Brings it back to its place at the dock, however far away it was.</summary>
        public void Moor() { At = Tube ? Edge(Number, out Head) : Place(Number, out Head); Lies = Berth.Moored; Still(); }
        void Still() { Speed = Vector2.Zero; Spin = 0; Anchor = Anchor.Up; Bites = Drags = false; Strain = 0; Rope = 0; stage = Stage.Rest; Effort = 0; Swing[0] = Swing[1] = Dip[0] = Dip[1] = 0; }

        /// <summary>Close enough to step in: from the dock over its whole width, beside the boat and two metres before its bow or behind its stern; from the bank within two metres.</summary>
        public bool Reachable(Vector2 feet)
        {
            if (Lies == Berth.Afloat) return false; if (Tube || !Lake.OnDock(feet.X, feet.Y, 0.1f)) return Beside(feet) < 2; var d = feet - At; return Math.Abs(Vector2.Dot(d, Bow)) < Long / 2 + 2 && Math.Abs(Vector2.Dot(d, Right)) < Lake.DockWidth + 1.2f;
        }

        /// <summary>The angler steps in, and pushes off from whatever is near.</summary>
        public void Board() { Lies = Berth.Afloat; var n = Room(At, out _, 2.6f); Speed = n * 0.55f; rolls += 0.25f; heaves -= 0.12f; }

        /// <summary>A place where the angler can step out: the dock, or ground under no more than knee-deep water.</summary>
        public bool Ashore(out Vector2 to)
        {
            to = At; if (Tube) return Stands(out to); if (Speed.Length() > 0.8f || Lake.High) return false; var sits = At + Bow * Seat.Z; var d = Lake.DockDir; var side = new Vector2(d.Y, -d.X); var p = sits - Lake.DockStart;
            var on = Lake.DockStart + d * M.Clamp(Vector2.Dot(p, d), 0.4f, Lake.DockLength - 0.4f) + side * M.Clamp(Vector2.Dot(p, side), -0.7f, 0.7f); if (Beside(on) < 1.9f) { to = on; return true; }
            for (float r = 0.6f; r < 3.6f; r += 0.3f) for (int i = 0; i < 24; i++) { float a = i * 0.2618f; var q = sits + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r; if (Lake.Ground(q.X, q.Y) > -0.42f && Beside(q) is > 0.15f and < 1.5f && !Lake.OnDock(q.X, q.Y, 0.3f)) { to = q; return true; } }
            return false;
        }
        /// <summary>The angler has stepped out: the boat is tied up where it is. If that is at the dock, near its own place, it is drawn along to it.</summary>
        public void Leave() { Still(); Lies = Berth.Landed; if (Tube) return; rolls -= 0.2f; var place = Place(Number, out _); var side = new Vector2(Lake.DockDir.Y, -Lake.DockDir.X); drawn = Vector2.Distance(place, At) < 6 && Vector2.Dot(place - Lake.DockStart, side) * Vector2.Dot(At - Lake.DockStart, side) > 0; }
        bool drawn;
        void Draw(float dt)
        {
            var to = Place(Number, out float head); var way = to - At; float turn = (float)Math.IEEERemainder(head - Head, 2 * Math.PI), step = 0.7f * dt; if (way.Length() < step && Math.Abs(turn) < 0.02f) { drawn = false; At = to; Head = head; Lies = Berth.Moored; return; }
            if (way.Length() > step) At += Vector2.Normalize(way) * step; else At = to; Head += M.Clamp(turn, -0.5f * dt, 0.5f * dt);
        }

        // ---- the anchor ----

        /// <summary>Lets the anchor go, or begins to haul it in.</summary>
        public void Weigh() { if (Tube) return; if (Anchor == Anchor.Up) { Anchor = Anchor.Sinking; AnchorAt = Out(Cleat); Rope = 0; Bites = Drags = false; Plunged = true; Scare(6, 0.35f); } else if (Anchor != Anchor.Rising) Anchor = Anchor.Rising; else { Anchor = Anchor.Sinking; } }
        /// <summary>It keeps the boat in its place.</summary>
        public bool Held => Anchor == Anchor.Down && Bites;

        Vector2 Hang(float dt)
        {
            Strain = 0; Drags = false; if (Anchor == Anchor.Up) return Vector2.Zero; var bow = Out(Cleat); float bed = Lake.Depth(AnchorAt.X, AnchorAt.Z), down = bow.Y + bed;
            if (Anchor == Anchor.Sinking)
            {
                Rope = Math.Min(RopeLong, Rope + 1.5f * dt); AnchorAt = new Vector3(bow.X, Math.Max(bow.Y - Rope, -bed), bow.Z);
                if (AnchorAt.Y <= -bed + 0.001f) { Bites = true; Touched = true; Anchor = Anchor.Down; Rope = Math.Min(RopeLong, down * 1.22f + 0.6f); } else if (Rope >= RopeLong) { Bites = false; Anchor = Anchor.Down; }
                return Vector2.Zero;
            }
            if (Anchor == Anchor.Rising)
            {
                // Hand over hand. The boat comes to its anchor first, then the anchor leaves the bed.
                Rope -= 0.75f * dt; if (Rope <= Math.Max(0.3f, down * 1.01f)) Bites = false; if (Rope < 0.3f) { Anchor = Anchor.Up; Rope = 0; return Vector2.Zero; }
            }
            if (!Bites) { AnchorAt = new Vector3(bow.X, Math.Max(bow.Y - Rope, -bed), bow.Z); if (Anchor == Anchor.Down && bow.Y - Rope <= -bed) { Bites = true; Touched = true; } return Vector2.Zero; }
            var to = AnchorAt - bow; float far = to.Length(); if (far <= Rope) return Vector2.Zero; to /= far; var flat = new Vector2(to.X, to.Z); float across = flat.Length(); var tip = At + Bow * Cleat.Z; var moves = Speed + new Vector2(Bow.Y, -Bow.X) * (Cleat.Z * Spin);
            Strain = M.Clamp(240 * (far - Rope) - 170 * Vector2.Dot(moves, flat), 0, 420); var pull = flat * Strain;
            // How much it holds: a flat rope pulls it into the ground, a steep one lifts it out.
            float holds = Lake.BottomAt(AnchorAt.X, AnchorAt.Z) switch { Bottom.Silt => 150, Bottom.Sand => 135, Bottom.Gravel => 110, _ => 95 } * (0.45f + 0.55f * M.Clamp01(across * 1.6f)); if (Anchor == Anchor.Down && pull.Length() > holds) { Drags = true; float slide = Math.Min(0.5f, (pull.Length() - holds) / 200) * dt; var a = new Vector2(AnchorAt.X, AnchorAt.Z) - flat / Math.Max(0.01f, across) * slide; AnchorAt = new Vector3(a.X, -Lake.Depth(a), a.Y); pull *= holds / pull.Length(); }
            return pull;
        }

        // ---- the oars ----

        /// <summary>How far a blade swings to each side, and the newtons of one oar at the height of a stroke.</summary>
        public const float Reach = 0.62f; const float Push = 112;

        void Pull(float dt, in Row row)
        {
            Caught = Freed = false; float ahead = M.Clamp(row.Ahead, -1, 1), turn = M.Clamp(row.Turn, -1, 1); float l = M.Clamp(ahead + turn, -1, 1), r = M.Clamp(ahead - turn, -1, 1); bool any = Math.Abs(l) + Math.Abs(r) > 0.1f && Lies == Berth.Afloat; time += dt; Effort = 0;
            switch (stage)
            {
                case Stage.Rest: for (int i = 0; i < 2; i++) { Swing[i] += (0 - Swing[i]) * Math.Min(1, dt * 4); Dip[i] = Math.Max(0, Dip[i] - dt * 7); } if (any) Begin(l, r, row.Hard, false); break;
                case Stage.Reach:
                    float t = M.Clamp01(time / lasts), e = t * t * (3 - 2 * t); for (int i = 0; i < 2; i++) { Dip[i] = Math.Max(0, Dip[i] - dt * 7); Swing[i] = from[i] + (Math.Sign(power[i]) * Reach * Math.Min(1, 0.4f + Math.Abs(power[i])) - from[i]) * e; } if (t < 1) break;
                    if (!any) { stage = Stage.Rest; break; } if (Math.Sign(l) != Math.Sign(power[0]) && Math.Abs(l) > 0.1f || Math.Sign(r) != Math.Sign(power[1]) && Math.Abs(r) > 0.1f) { Begin(l, r, row.Hard, false); break; }
                    power[0] = l; power[1] = r; hard = row.Hard; stage = Stage.Drive; time = 0; lasts = hard ? 0.66f : 0.86f; from[0] = Swing[0]; from[1] = Swing[1]; Caught = true; much = Math.Max(Math.Abs(l), Math.Abs(r)); Splash(); break;
                default:
                    float s = M.Clamp01(time / lasts), wave = (float)Math.Sin(Math.PI * s), way = s * s * (3 - 2 * s); Effort = wave * much * (hard ? 1.45f : 1);
                    for (int i = 0; i < 2; i++) if (Math.Abs(power[i]) > 0.1f) { Dip[i] = M.Smooth(0, 0.13f, s) * (1 - M.Smooth(0.86f, 1, s)); Swing[i] = from[i] - 2 * from[i] * way; }
                    if (s < 1 && (any || s < 0.12f || s > 0.6f)) break; Freed = true; Effort = 0; if (any) Begin(l, r, row.Hard, true); else stage = Stage.Rest; break;
            }
        }
        void Begin(float l, float r, bool hurry, bool again) { stage = Stage.Reach; time = 0; hard = hurry; lasts = again ? hurry ? 0.72f : 1.02f : 0.34f; power[0] = l; power[1] = r; from[0] = Swing[0]; from[1] = Swing[1]; }

        /// <summary>The middle of a blade, on the lake.</summary>
        public Vector3 Blade(int side) { var (_, to) = Oar(side); return Out(to); }
        /// <summary>The two ends of an oar in the boat's space: the end of its handle and the tip of its blade.</summary>
        public (Vector3 Handle, Vector3 Tip) Oar(int side) => Oar(side, Swing[side], Dip[side]);
        public static (Vector3 Handle, Vector3 Tip) Oar(int side, float swing, float dip)
        {
            float s = side == 0 ? -1 : 1, down = 0.045f + 0.315f * dip; var way = new Vector3(s * (float)(Math.Cos(swing) * Math.Cos(down)), -(float)Math.Sin(down), (float)(Math.Sin(swing) * Math.Cos(down))); var pin = new Vector3(Pin.X * s, Pin.Y, Pin.Z); return (pin - way * Inside, pin + way * Outside);
        }

        /// <summary>Fish hear a blade go in, and the better the less water there is between.</summary>
        void Splash() => Scare(hard ? 8 : 6, hard ? 0.34f : 0.15f);
        void Scare(float radius, float how) { if (World == null) return; float shallow = 1 - M.Smooth(1.5f, 5.5f, Lake.Depth(At)); World.Do(new Deed { What = Deed.Kind.Scare, Shoal = -1, At = At, A = radius, B = how * (0.2f + 0.8f * shallow) }); }

        /// <summary>How much of its hunger a fish loses because a boat lies over it, from 1 (nothing) down. In deep water it hardly minds.</summary>
        public float Quiet(Species k, Vector2 hook, float deep) => 1 - (0.35f + 0.5f * k.Wary) * M.Bell(Beside(hook), 0, 3.6f) * (1 - M.Smooth(1.5f, 6, deep));

        // ---- what stops it ----

        static readonly Vector3[] ring = MakeRing();
        static Vector3[] MakeRing() { var list = new List<Vector3>(); foreach (float z in new[] { -1.95f, -1.2f, -0.4f, 0.4f, 1.1f, 1.6f }) foreach (int s in new[] { -1, 1 }) list.Add(new Vector3(Half(z) * s, 0, z)); list.Add(new Vector3(0, 0, 1.95f)); foreach (float z in new[] { -1.4f, 0, 1.2f }) list.Add(new Vector3(0, 1, z)); return list.ToArray(); }

        /// <summary>Metres of free water around a place, below 0 where the boat may not be. <paramref name="keel"/> is 1 for the deep middle of the boat and 0 for its sides.</summary>
        float Free(Vector2 p, float keel, out bool soft)
        {
            float room = Math.Min((-Lake.Ground(p.X, p.Y) - (0.09f + 0.13f * keel)) * 3, -Lake.FromShore(p.X, p.Y) - 0.15f); soft = false; var d = p - Lake.DockStart; var side = new Vector2(Lake.DockDir.Y, -Lake.DockDir.X); float along = Vector2.Dot(d, Lake.DockDir), across = Math.Abs(Vector2.Dot(d, side));
            float ax = across - Lake.DockWidth / 2 - 0.19f, az = Math.Max(-3 - along, along - Lake.DockLength - 0.12f); room = Math.Min(room, ax > 0 && az > 0 ? (float)Math.Sqrt(ax * ax + az * az) : Math.Max(ax, az));
            foreach (var o in Others) { var a = new Vector2(o.X, o.Y); var f = new Vector2((float)Math.Sin(o.Z), (float)Math.Cos(o.Z)); float t = M.Clamp(Vector2.Dot(p - a, f), -1.35f, 1.35f); room = Math.Min(room, Vector2.Distance(p, a + f * t) - 0.66f); }
            float pads = (0.74f - Lake.Lilies(p.X, p.Y)) * 1.4f; if (pads < room && room > 0) { room = pads; soft = pads < 0; } return room;
        }

        /// <summary>The way out of whatever is nearest, as long as it is closer than <paramref name="within"/>; and how deep the boat is in it.</summary>
        Vector2 Room(Vector2 p, out float room, float within = 0, float keel = 0) { room = Free(p, keel, out _); return room < within ? Outward(p, keel) : Vector2.Zero; }
        Vector2 Outward(Vector2 p, float keel) { const float e = 0.07f; var g = new Vector2(Free(p + new Vector2(e, 0), keel, out _) - Free(p - new Vector2(e, 0), keel, out _), Free(p + new Vector2(0, e), keel, out _) - Free(p - new Vector2(0, e), keel, out _)); return g.Length() > 1e-5f ? Vector2.Normalize(g) : -Vector2.Normalize(p + new Vector2(0.001f, 0)); }

        void Collide()
        {
            Bumped = 0; var f = Bow; var r = Right; foreach (var q in ring) { var arm = r * q.X + f * q.Z; float room = Free(At + arm, q.Y, out bool soft); if (room < 0) Bump(arm, Outward(At + arm, q.Y), -room, soft); }
            // Branches are thin: here the boat is felt by the wood, and not the wood by the boat.
            foreach (var p in Lake.Wood)
            {
                var d = p - At; if (Math.Abs(d.X) > 2.2f || Math.Abs(d.Y) > 2.2f) continue; float x = Vector2.Dot(d, Right), z = Vector2.Dot(d, Bow), end = Long / 2 + 0.08f - Math.Abs(z); if (end <= 0) continue; float side = Half(M.Clamp(z, -Long / 2, Long / 2)) + 0.08f - Math.Abs(x); if (side <= 0) continue;
                if (z > 0 ? side < 0.35f : side < end) Bump(d, Right * (x > 0 ? -1 : 1), side, false); else Bump(d, Bow * (z > 0 ? -1 : 1), z > 0 ? Math.Min(end, 0.1f) : end, false);
            }
        }

        /// <summary>Something pushes against the hull at a place, seen from the boat's middle.</summary>
        void Bump(Vector2 arm, Vector2 n, float deep, bool soft)
        {
            At += n * Math.Min(deep, soft ? 0.03f : 0.06f); var v = Speed + new Vector2(arm.Y, -arm.X) * Spin; float into = Vector2.Dot(v, n); if (into >= 0) return; float lever = arm.Y * n.X - arm.X * n.Y, j = -(soft ? 0.6f : 1.12f) * into / (1 / Mass + lever * lever / Inertia); Speed += n * (j / Mass); Spin += lever * j / Inertia;
            var along = new Vector2(n.Y, -n.X); float slip = Vector2.Dot(v, along), rub = -Math.Sign(slip) * Math.Min(Math.Abs(slip) * Mass * 0.2f, j * 0.25f); lever = arm.Y * along.X - arm.X * along.Y; Speed += along * (rub / Mass); Spin += lever * rub / Inertia; if (!soft) Bumped = Math.Max(Bumped, M.Clamp01(-into / 1.1f));
        }

        // ---- each frame ----

        /// <summary>Moves the boat on. <paramref name="line"/> is the pull of a fish on the rod, in newtons.</summary>
        public void Step(float dt, in Swell sea, in Row row = default, Vector3 line = default)
        {
            Plunged = Touched = false; Bumped = 0; var w = World.Weather; if (Tube) Fins(dt, row); else Pull(dt, row); if (Lies == Berth.Afloat) { float bump = 0; left += Math.Min(dt, 0.25f); while (left >= Tick) { left -= Tick; if (Tube) Paddle(Tick, w, new Vector2(line.X, line.Z)); else Move(Tick, w, new Vector2(line.X, line.Z)); bump = Math.Max(bump, Bumped); } Bumped = bump; } else { Speed = Vector2.Zero; Spin = 0; line = Vector3.Zero; if (Lies == Berth.Landed && drawn) Draw(dt); } Rock(dt, sea, line);
        }

        void Move(float dt, in Weather w, Vector2 line)
        {
            var f = Bow; var r = Right; var blow = new Vector2((float)Math.Cos(w.WindAngle), (float)Math.Sin(w.WindAngle)); var flow = Speed - blow * (w.Wind * 0.012f); float u = Vector2.Dot(flow, f), v = Vector2.Dot(flow, r), lilies = Math.Max(Lake.Lilies(At.X, At.Y), Math.Max(Lake.Lilies(At.X + 1.5f * f.X, At.Y + 1.5f * f.Y), Lake.Lilies(At.X - 1.5f * f.X, At.Y - 1.5f * f.Y)));
            // The water: easy to go ahead, hard to go sideways.
            float thick = 1 + 16 * lilies * lilies, ahead = -(10 * u + 22 * u * Math.Abs(u)) * thick, across = -(42 * v + 300 * v * Math.Abs(v)) * thick, turns = -(115 * Spin + 430 * Spin * Math.Abs(Spin)) * thick + 70 * u * v;
            // The wind: it catches the side more than the bow, and turns the boat across.
            var air = blow * w.Wind - Speed; float af = Vector2.Dot(air, f), ar = Vector2.Dot(air, r), quick = air.Length(); ahead += 0.40f * quick * af; across += 0.82f * quick * ar; turns += -0.55f * af * ar;
            if (stage == Stage.Drive) for (int i = 0; i < 2; i++) if (Math.Abs(power[i]) > 0.1f)
            {
                // A blade that hardly moves faster than the boat pushes little.
                float at = (i == 0 ? -1 : 1) * 1.8f, passes = (u - at * Spin) * Math.Sign(power[i]), F = power[i] * (power[i] < 0 ? 0.8f : 1) * Push * (hard ? 1.5f : 1) * (float)Math.Sin(Math.PI * M.Clamp01(time / lasts)) * M.Clamp(1.25f - passes / (hard ? 2.9f : 2.3f), 0, 1.3f); ahead += F; turns -= at * F;
            }
            var force = f * ahead + r * across; var rope = Hang(dt); force += rope; turns += Cleat.Z * Vector2.Dot(rope, r);
            // A fish on the line. The angler turns with it, and the bow follows slowly.
            force += line; turns += 0.14f * Vector2.Dot(line, r);
            Speed += force / Mass * dt; Spin += turns / Inertia * dt; At += Speed * dt; Head += Spin * dt; Collide();
            // Wedged between two branches, or with its nose in the thickest lilies, it stays where it last was free.
            if (Caged()) { At = freeAt; Head = freeHead; Speed *= -0.1f; Spin *= -0.1f; } else { freeAt = At; freeHead = Head; }
        }
        Vector2 freeAt; float freeHead;
        bool Caged()
        {
            if (freeAt == default || Vector2.Distance(freeAt, At) > 0.5f) return false; foreach (var p in Lake.Wood) if (Math.Abs(p.X - At.X) < 2.2f && Math.Abs(p.Y - At.Y) < 2.2f && Over(p, 0.02f)) return true;
            foreach (var q in ring) if (Lake.Lilies(At.X + Right.X * q.X + Bow.X * q.Z, At.Y + Right.Y * q.X + Bow.Y * q.Z) > 0.82f) return true; return false;
        }

        /// <summary>The boat gives way under somebody who casts, strikes or shifts: radians a second.</summary>
        public void Jolt(float right, float ahead) { rolls += M.Clamp(right, -0.4f, 0.4f); pitches -= M.Clamp(ahead, -0.2f, 0.2f); }

        /// <summary>Lies on the waves: they lift the hull, tilt it, and it swings on for a while.</summary>
        public void Rock(float dt, in Swell sea, Vector3 line = default)
        {
            var f = Bow; var r = Right; var waves = sea; float High(float x, float z) { if (Tube) { x *= 0.4f; z *= 0.35f; } var p = At + r * x + f * z; return waves.At(p.X, p.Y); } float bow = High(0, 1.5f), stern = High(0, -1.5f), side = High(0.6f, 0) - High(-0.6f, 0) + High(0.45f, 0.9f) - High(-0.45f, 0.9f), mid = High(0, 0), calm = Lies == Berth.Afloat ? 1 : Lies == Berth.Moored ? 0.75f : 0.5f;
            var pull = new Vector2(line.X, line.Z); float lean = Vector2.Dot(pull, r) * 0.0011f, nod = -Vector2.Dot(pull, f) * 0.0003f + Effort * 0.007f - (stage == Stage.Reach ? 0.004f : 0);
            float wantRoll = M.Clamp(-side / 2.1f * 1.7f * calm + lean, -0.14f, 0.14f), wantPitch = M.Clamp((bow - stern) / 3 * 1.5f * calm + nod, -0.09f, 0.09f), wantHeave = (bow + stern + 2 * mid) / 4 * calm; left2 += Math.Min(dt, 0.25f);
            while (left2 >= Tick) { left2 -= Tick; rolls += (-11 * (Roll - wantRoll) - 1.05f * rolls) * Tick; Roll += rolls * Tick; pitches += (-25 * (Pitch - wantPitch) - 3 * pitches) * Tick; Pitch += pitches * Tick; heaves += (-30 * (Heave - wantHeave) - 5 * heaves) * Tick; Heave += heaves * Tick; }
        }
        float left2;

        /// <summary>Goes where a friend's boat is between the last two things that were heard of it. A little behind, and so without a jump.</summary>
        public void Follow(Mate m)
        {
            var a = m.Before; var b = m.Now; float t = Vector2.Distance(a.BoatAt, b.BoatAt) > 8 || a.Boat != b.Boat ? 1 : M.Clamp(m.Since * 15, 0, 1.25f); var o = a.Oars + (b.Oars - a.Oars) * Math.Min(1, t);
            Set(a.BoatAt + (b.BoatAt - a.BoatAt) * t, a.BoatHead + (float)Math.IEEERemainder(b.BoatHead - a.BoatHead, 2 * Math.PI) * t, o.X, o.Y, o.Z, o.W, b.Boat); Anchor = b.Anchored ? Anchor.Down : Anchor.Up; if (b.Anchored) AnchorAt = b.AnchorAt;
        }

        /// <summary>Where a friend's boat is, as told by the friend's computer. It rocks on the waves of this one.</summary>
        public void Set(Vector2 at, float head, float swingLeft, float dipLeft, float swingRight, float dipRight, Berth lies) { At = at; Head = head; Swing[0] = swingLeft; Swing[1] = swingRight; Dip[0] = dipLeft; Dip[1] = dipRight; Lies = lies; }
    }
}
