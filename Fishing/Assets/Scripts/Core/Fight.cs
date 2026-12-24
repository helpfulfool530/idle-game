using System;
using System.Numerics;

namespace Fishing.Core
{
    public enum Part { None, Rod, Reel, Line, Leader, Hook, Mouth }
    public enum Mood { Run, Dive, Bore, Shake, Jump, Roll, Rest, Follow }

    /// <summary>
    /// A hooked fish on a line. The line and the rod are springs between the rod's tip and the fish, the brake lets line
    /// out when the pull passes its setting, and the fish swims against it until its strength is spent. Newtons, metres
    /// and seconds.
    /// </summary>
    public sealed class Fight
    {
        const float G = 9.81f, Tick = 1 / 240f;

        public readonly Species Kind;
        public readonly float Weight;
        readonly OwnRod rod; readonly OwnReel reel; readonly Mono leader; readonly Hook hook;
        readonly Rand r;
        readonly float grip;

        public Vector3 At, Speed;
        /// <summary>Metres of line between the tip and the fish.</summary>
        public float LineOut;
        /// <summary>Newtons on the line.</summary>
        public float Pull;
        /// <summary>From 1 (fresh) to 0 (spent).</summary>
        public float Strength = 1;
        public Mood Mood = Mood.Run;
        public bool InPlants, Snagged, Airborne;
        /// <summary>Metres a second at which the brake is giving line.</summary>
        public float Slip;
        public float Seconds;
        /// <summary>Metres of line that hang loose between the tip and the fish, and for how many seconds they have.</summary>
        public float Loose, Slack;
        /// <summary>The largest share of its limit that any part carries, and which part that is.</summary>
        public float Load; public Part Weakest;
        /// <summary>How each part stands, as a share of its limit.</summary>
        public float RodLoad, ReelLoad, LineLoad, LeaderLoad, HookLoad;

        public enum End { None, Broke, ThrewHook, ToreOut, Spooled }
        public End Over; public Part BrokePart;

        Vector3 aim; float effort = 1, moodLeft, tick;

        public Fight(Species kind, float weight, Vector3 at, float lineOut, OwnRod rod, OwnReel reel, Mono leader, Hook hook, Rand r)
        {
            Kind = kind; Weight = weight; At = at; LineOut = lineOut; this.rod = rod; this.reel = reel; this.leader = leader; this.hook = hook; this.r = r;
            // A hook holds by the depth of its bend, up to what the skin of the mouth can bear.
            grip = kind.Lips * (float)Math.Pow(weight, 0.45) * M.Clamp(0.45f + hook.Gape / Math.Max(4, kind.MouthMm(weight)) * 1.1f, 0.45f, 1.15f) * r.Range(1.05f, 1.6f);
        }

        /// <summary>Kilograms at which each part gives way today.</summary>
        public float RodLimit => rod.Load;
        public float BrakeAt(float setting) => reel.MaxBrake * setting;

        public bool Nettable(Vector3 angler) => Strength < 0.4f && At.Y > -1 && new Vector2(At.X - angler.X, At.Z - angler.Z).Length() < 4.2f;
        /// <summary>A small fish can simply be lifted out.</summary>
        public bool Liftable => Weight < 0.35f && Weight * 2.2f < Math.Min(leader.Strength, Math.Min(reel.LineLoad, grip));

        /// <summary>The shortest that the line is wound: a fish too heavy to lift stays in the water under the tip, where the net reaches it.</summary>
        public float Least(Vector3 tip) => Liftable ? 0.6f : Math.Max(0.6f, tip.Y + 0.3f);

        /// <param name="tip">Where the rod's tip is.</param>
        /// <param name="axis">The direction in which the rod points, from grip to tip.</param>
        /// <param name="wind">How fast the handle turns, from 0 to 1.</param>
        /// <param name="brake">The brake's setting, from 0 to 1.</param>
        public void Step(float dt, Vector3 tip, Vector3 axis, Vector3 angler, float wind, float brake)
        {
            Seconds += dt; tick += dt; Slip = 0;
            float peak = 0; Part part = Part.None;
            while (tick >= Tick && Over == End.None)
            {
                tick -= Tick;
                Move(Tick, tip, axis, angler, wind, brake);
                if (Load > peak) { peak = Load; part = Weakest; }
            }
            if (peak > 0) { Load = peak; Weakest = part; }
        }

        void Move(float dt, Vector3 tip, Vector3 axis, Vector3 angler, float wind, float brake)
        {
            var toTip = tip - At; float far = Math.Max(0.05f, toTip.Length()); var along = toTip / far;
            float bed = Lake.Depth(At.X, At.Z), weed = Lake.Weed(At.X, At.Z); Snagged = false;

            // Rod and line are two springs in a row. A rod that points at the fish does not bend, and so does not cushion.
            float side = (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow(Vector3.Dot(axis, -along), 2)));
            float line = reel.Line.Strength * G / (0.22f * Math.Max(1, LineOut));
            float bend = rod.Kind.Load * G / (rod.Kind.Give * rod.Kind.Length);
            float spring = 1 / (1 / line + side * side / bend);
            float stretch = far - LineOut;
            Pull = stretch > 0 ? spring * stretch : 0;

            // The brake holds until its setting is passed. A worn one sticks and lets go in jerks.
            float hold = reel.MaxBrake * brake * G * (1 + reel.Brake * 0.35f * (float)Math.Sin(Seconds * 31));
            // Close to the angler, a hand on the spool gives line long before anything breaks: nobody hoists a fish out by the leader.
            if (LineOut < rod.Kind.Length * 1.6f && At.Y > -1.2f) hold = Math.Min(hold, 0.5f * G * Math.Min(Math.Min(leader.Strength * 0.92f, hook.Strength), Math.Min(Math.Min(rod.Load, reel.Load), Math.Min(reel.LineLoad, grip))));
            if (Pull > hold)
            {
                float give = Math.Min((Pull - hold) / spring, 14 * dt);
                LineOut += give; Slip += give / dt * 0.02f; Pull -= give * spring;
                reel.Brake = Math.Min(1, reel.Brake + give * (Pull / G / reel.Kind.Brake) / 9000);
                if (LineOut > reel.LineLeft) { Over = End.Spooled; return; }
            }
            else if (wind > 0)
            {
                float carry = Math.Max(0, 1 - Pull / (reel.Load * G));
                LineOut = Math.Max(Math.Min(LineOut, Least(tip)), LineOut - reel.Speed * 2.1f * wind * carry * dt);
                reel.Gears = Math.Min(1, reel.Gears + dt * wind * (1 + 2 * reel.Grease) * (float)Math.Pow(Pull / G / reel.Kind.Brake, 2) / 5400);
                WearByTurning(reel, wind * dt);
            }

            Loads(side);
            Fray(dt, weed);
            if (Over != End.None) return;

            Think(dt, tip, angler, bed, weed);

            float power = Kind.Power * (float)Math.Pow(Weight, 0.75) * effort * (0.12f + 0.88f * Strength);
            float mass = Weight * 1.15f, drag = 1.35f * (float)Math.Pow(Weight, 0.667) * (InPlants ? 5 : 1);
            var force = aim * power + along * Pull;
            Airborne = At.Y > 0.02f;
            if (Airborne) { force = along * Pull; force.Y -= Weight * G; }
            else force -= Speed * Speed.Length() * drag;
            Speed += force / mass * dt;
            if (Speed.Length() > 9) Speed *= 9 / Speed.Length();
            At += Speed * dt;
            if (At.Y < -bed + 0.06f) { At.Y = -bed + 0.06f; if (Speed.Y < 0) Speed.Y = 0; }
            // Only a jump, or a line that can carry its weight, takes a fish out of the water. Until it is nearly under the tip it comes along the surface: a light fish would fly past the rod, and leave the line slack.
            if (At.Y > -0.05f && Mood != Mood.Jump && !Airborne && (!Liftable || Pull * along.Y < Weight * G * 1.1f || LineOut > Math.Max(rod.Kind.Length * 1.2f, tip.Y + 0.8f) || along.Y < 0.9f)) { At.Y = -0.05f; if (Speed.Y > 0) Speed.Y = 0; }
            if (Lake.FromShore(At.X, At.Z) > -0.4f && !Airborne) { var inward = -Vector3.Normalize(new Vector3(At.X, 0, At.Z)); At += inward * 0.6f * dt; Speed += inward * 1.5f * dt; }

            // Swimming hard costs strength, and being dragged costs a little more.
            float dragged = Math.Max(0, Vector3.Dot(Speed, along)) * Pull / Math.Max(0.5f, Kind.Power * (float)Math.Pow(Weight, 0.75));
            float lasts = 2.2f * Kind.Wind * (float)Math.Pow(Weight / Kind.Usual, 0.3);
            Strength = M.Clamp01(Strength - dt * (effort * effort * (0.35f + 0.65f * M.Clamp01(Pull / (0.6f * power + 0.01f))) + 0.25f * dragged) / lasts + dt * (1 - effort) * 0.006f);

            // Around a drowned tree the line saws on the wood.
            if (At.Y < -bed + 1.5f)
                foreach (var s in Lake.Snags)
                    if (new Vector2(s.X - At.X, s.Z - At.Z).LengthSquared() < 2)
                    {
                        Snagged = true; reel.LineWear = Math.Min(1, reel.LineWear + dt * 0.02f);
                        if (r.Chance(0.05f + 0.25f * LeaderLoad, dt)) { Over = End.Broke; BrokePart = Part.Leader; return; }
                    }

            // A line that hangs loose for more than a moment lets a fish shake the hook out. A small fish hardly pulls, but its line is not loose for that.
            Loose = Math.Max(0, LineOut - (tip - At).Length()); Slack = Loose > 0.25f ? Slack + dt : Math.Max(0, Slack - 4 * dt);
            if (Slack > 1.5f && r.Chance((Mood == Mood.Shake || Mood == Mood.Jump ? 0.25f : 0.07f) * (0.4f + Strength), dt)) Over = End.ThrewHook;
        }

        public static void WearByTurning(OwnReel reel, float turning)
        {
            reel.Grease = Math.Min(1, reel.Grease + turning / 14400);
            reel.Bearings = Math.Min(1, reel.Bearings + turning * (1 + 3 * reel.Grease) / 72000);
        }

        void Loads(float side)
        {
            float kg = Pull / G;
            RodLoad = kg * (0.25f + 0.75f * side) / rod.Load;
            ReelLoad = kg / reel.Load;
            LineLoad = kg / reel.LineLoad;
            LeaderLoad = kg / (leader.Strength * 0.92f);
            HookLoad = kg / hook.Strength;
            Load = RodLoad; Weakest = Part.Rod;
            if (ReelLoad > Load) { Load = ReelLoad; Weakest = Part.Reel; }
            if (LineLoad > Load) { Load = LineLoad; Weakest = Part.Line; }
            if (LeaderLoad > Load) { Load = LeaderLoad; Weakest = Part.Leader; }
            if (HookLoad > Load) { Load = HookLoad; Weakest = Part.Hook; }
        }

        void Fray(float dt, float weed)
        {
            rod.Blank = Math.Min(1, rod.Blank + dt * (float)Math.Pow(RodLoad, 4) / 9000);
            rod.Guides = Math.Min(1, rod.Guides + dt * RodLoad / 60000);
            reel.LineWear = Math.Min(1, reel.LineWear + dt * ((float)Math.Pow(LineLoad, 3) * (1 + 2 * rod.Guides) + (weed > 0.4f ? 0.4f * LineLoad : 0)) / 5400);
            if (Load > 1 && r.Chance((Load - 1) * 25 + 0.6f, dt)) { Over = End.Broke; BrokePart = Weakest; }
            else if (Pull / G > grip && r.Chance((Pull / G / grip - 1) * 4 + 0.05f, dt)) { Over = End.ToreOut; BrokePart = Part.Mouth; }
        }

        void Think(float dt, Vector3 tip, Vector3 angler, float bed, float weed)
        {
            InPlants = weed > 0.55f && At.Y < -bed + 1.2f && Mood != Mood.Follow;
            moodLeft -= dt;
            var away = At - angler; away.Y = 0; float near = away.Length(); away /= Math.Max(0.1f, near);
            bool frightened = near < 5 && Strength > 0.15f && Mood == Mood.Rest;
            if (moodLeft > 0 && !frightened) return;

            // What it does next depends on its kind and on what is left of its strength.
            float x = r.Next();
            var turn = Turn(away, r.Range(-1.3f, 1.3f));
            if (Seconds < 1.2f || frightened) Set(Mood.Run, Turn(away, r.Range(-0.6f, 0.6f)), r.Range(0.85f, 1), r.Range(1, 2.6f), -0.15f);
            else if (x > 0.25f + 0.75f * Strength) Set(Strength < 0.3f ? Mood.Follow : Mood.Rest, turn, 0.12f, r.Range(0.8f, 2.2f), 0.05f);
            else if ((Kind.Fights & Fights.Jumps) != 0 && Strength > 0.35f && At.Y > -1.8f && r.Next() < 0.35f) { Set(Mood.Jump, turn * 0.35f, 1, 0.9f, 1); Speed.Y += 2.2f + 1.2f * r.Next(); }
            else if ((Kind.Fights & Fights.Dives) != 0 && r.Next() < 0.45f) Set(Mood.Dive, Vector3.Normalize(Cover(turn)), 0.95f, r.Range(1.2f, 3), -0.35f);
            else if ((Kind.Fights & Fights.Bores) != 0 && r.Next() < 0.5f) Set(Mood.Bore, turn, 0.75f, r.Range(2, 5), -0.6f);
            else if ((Kind.Fights & Fights.Shakes) != 0 && r.Next() < 0.45f) Set(Mood.Shake, turn, 0.7f, r.Range(0.5f, 1.4f), 0);
            else if ((Kind.Fights & Fights.Rolls) != 0 && r.Next() < 0.4f) Set(Mood.Roll, Turn(away, 1.5f * (r.Next() < 0.5f ? -1 : 1)), 0.65f, r.Range(1, 2.5f), 0);
            else Set(Mood.Run, turn, r.Range(0.6f, 1), r.Range(0.8f, 2.8f), r.Range(-0.4f, 0.1f));
        }

        static Vector3 Turn(Vector3 v, float a)
        {
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new Vector3(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c);
        }

        /// <summary>The way to the nearest drowned tree or bed of plants, if there is one close enough to know of.</summary>
        Vector3 Cover(Vector3 otherwise)
        {
            float best = 16; var way = otherwise;
            foreach (var s in Lake.Snags) { var d = s - At; d.Y = 0; float l = d.Length(); if (l < best && l > 0.5f) { best = l; way = d / l; } }
            if (best == 16)
                for (int i = 0; i < 8; i++)
                {
                    var d = Turn(new Vector3(1, 0, 0), i * 0.785f);
                    if (Lake.Weed(At.X + d.X * 6, At.Z + d.Z * 6) > 0.6f) return d;
                }
            return way;
        }

        void Set(Mood m, Vector3 way, float effort, float seconds, float climb)
        {
            Mood = m; this.effort = effort; moodLeft = seconds;
            way.Y = climb; aim = Vector3.Normalize(way + new Vector3(0, 0, 1e-4f));
        }
    }
}
