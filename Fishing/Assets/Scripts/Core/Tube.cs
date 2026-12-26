using System;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// The float tube for the tarn: a ring of air with a seat in it and a back to lean on. The angler hangs in the water to the belly and kicks with fins, so the hands stay on the
    /// rod. It is slow, a little faster backwards than ahead, the wind carries it off and turns its back to itself, and there is no anchor. In most ways it is a boat: it has a place, it is stepped
    /// into and out of, a fish pulls it about, and friends see it.
    /// </summary>
    public sealed partial class Boat
    {
        /// <summary>It is a float tube, and no boat of planks.</summary>
        public readonly bool Tube;
        /// <summary>Half of its length, and of its width, in metres.</summary>
        public const float TubeLong = 0.62f, TubeWide = 0.56f;
        /// <summary>Where the angler sits in it, just under the water.</summary>
        public static readonly Vector3 Sling = new Vector3(0, -0.10f, -0.06f);
        /// <summary>Where the angler sits, in either of them.</summary>
        public Vector3 Sits => Tube ? Sling : Seat;

        public Boat(World world, int number, bool tube) { World = world; Number = number; Tube = tube; Moor(); }

        /// <summary>Half its length, and half its width at a place along it.</summary>
        public float End => Tube ? TubeLong : Long / 2;
        public float Side(float z) => Tube ? TubeWide * (float)Math.Sqrt(Math.Max(0, 1 - Sq(z / TubeLong))) : Half(z);

        /// <summary>Where it lies when nobody uses it: at the edge of the water beside the granite, each angler's in its own place.</summary>
        static Vector2 Edge(int number, out float head)
        {
            var d = Lake.DockStart; float a = (float)Math.Atan2(d.Y, d.X) + 0.13f + 0.045f * (Math.Abs(number) % 4); var p = Lake.ShorePoint(a); var in_ = -Vector2.Normalize(p); while (Lake.Depth(p) < 0.22f && Vector2.Dot(p, in_) < -4) p += in_ * 0.05f; head = (float)Math.Atan2(in_.X, in_.Y); return p;
        }

        // ---- the fins ----

        /// <summary>The newtons that two fins push with, ahead and back, and how much more in a hurry.</summary>
        const float Kicks = 17, Backs = 29; const double Beat = 5.2; double beat; float kick, twist, aside;

        void Fins(float dt, in Row row)
        {
            Caught = Freed = false; float ahead = M.Clamp(row.Ahead, -1, 1), turn = M.Clamp(row.Turn, -1, 1), more = row.Hard ? 1.45f : 1; bool any = Lies == Berth.Afloat && Math.Abs(ahead) + Math.Abs(turn) > 0.1f; float soft = Math.Min(1, dt * 3);
            kick += ((any ? ahead * (ahead > 0 ? Kicks : Backs) * more : 0) - kick) * soft; aside += (M.Clamp(row.Aside, -1.1f, 1.1f) - aside) * soft; twist += ((any ? turn * 2.6f * more : 0) - twist) * soft; Effort += ((any ? row.Hard ? 1 : 0.6f : 0) - Effort) * soft;
            // One fin after the other. Now and then a heel comes out of the water, and that is all that fish hear.
            if (any) { double was = beat; beat += dt * Beat * more; Swing[0] = 0.5f * (float)Math.Sin(beat); Swing[1] = -Swing[0]; if (Math.Floor(beat / (2 * Math.PI)) > Math.Floor(was / (2 * Math.PI))) { Caught = true; if (row.Hard) Scare(3.5f, 0.10f); } } else Swing[0] = Swing[1] = 0;
        }

        void Paddle(float dt, in Weather w, Vector2 line)
        {
            var f = Bow; var blow = new Vector2((float)Math.Cos(w.WindAngle), (float)Math.Sin(w.WindAngle)); var flow = Speed - blow * (w.Wind * 0.012f); float u = flow.Length(); var force = -flow * (16 + 46 * u); var air = blow * w.Wind - Speed; force += air * (0.17f * air.Length()); force += new Vector2((float)Math.Sin(Head + aside), (float)Math.Cos(Head + aside)) * kick + line;
            // The back is the highest part of it, and what the wind pushes away from itself.
            float cross = f.X * blow.Y - f.Y * blow.X, turns = -cross * 0.020f * w.Wind * w.Wind - (3.2f * Spin + 5 * Spin * Math.Abs(Spin)) + twist + 0.10f * Vector2.Dot(line, Right);
            Speed += force / 104 * dt; Spin += turns / 9 * dt; At += Speed * dt; Head += Spin * dt; Bumped = 0;
            foreach (var q in round) { float room = Free(At + q * TubeLong, 0, out bool soft); if (room < 0) Nudge(Outward(At + q * TubeLong, 0), -room, soft); } foreach (var p in Lake.Wood) { var d = p - At; float room = d.Length() - TubeLong - 0.05f; if (room < 0 && d.Length() > 0.01f) Nudge(-d / d.Length(), -room, false); }
        }
        void Nudge(Vector2 n, float deep, bool soft) { At += n * Math.Min(deep, 0.04f); float into = Vector2.Dot(Speed, n); if (into >= 0) return; Speed -= n * (into * 1.05f); if (!soft) Bumped = Math.Max(Bumped, M.Clamp01(-into / 1.5f)); }
        static readonly Vector2[] round = Array.ConvertAll(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, i => new Vector2((float)Math.Cos(i * Math.PI / 4), (float)Math.Sin(i * Math.PI / 4)));

        /// <summary>What of the bottom lets one stand up out of it: a place under no more than hip-deep water.</summary>
        bool Stands(out Vector2 to)
        {
            to = At; for (float r = 0.2f; r < 3.4f; r += 0.2f) for (int i = 0; i < 24; i++) { float a = i * 0.2618f; var q = At + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r; if (Lake.Ground(q.X, q.Y) > -0.55f && Lake.Walks(q.X, q.Y, Lake.Boots)) { to = q; return true; } } return false;
        }
    }
}
