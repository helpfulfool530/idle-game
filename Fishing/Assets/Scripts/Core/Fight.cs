using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    public enum Part { None, Rod, Reel, Line, Leader, Hook, Mouth }
    public enum Mood { Run, Dive, Bore, Shake, Jump, Roll, Rest, Follow, Sulk, Rise }

    /// <summary>
    /// A hooked fish on a line. The line and the rod are springs between the rod's tip and the fish, the brake lets line
    /// out when the pull passes its setting, and the fish swims against it until its strength is spent. Newtons, metres
    /// and seconds.
    /// </summary>
    public sealed class Fight
    {
        public const float G = 9.81f, Tick = 1 / 240f;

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
        /// <summary>From 1 (fresh) to 0 (spent). It comes back only on a loose line.</summary>
        public float Strength = 1;
        /// <summary>From 1 to 0: what is left for this run. Out of breath, a fish has to pause, and gives the angler time to win line back.</summary>
        public float Breath = 1;
        /// <summary>From 0 to 1: how firmly the rod, held to the side, turns the fish's head.</summary>
        public float Turning;
        /// <summary>Metres of line still on the spool.</summary>
        public float Spool => Math.Max(0, reel.LineLeft - LineOut);
        /// <summary>Out of breath: it pauses until it has enough for the next run.</summary>
        public bool Resting => pausing;
        public Mood Mood = Mood.Run;
        public bool InPlants, Snagged, Airborne;
        /// <summary>Metres a second at which the brake is giving line.</summary>
        public float Slip; float given;
        /// <summary>It is not the brake that gives line now, but the hand on the spool, because the brake is set beyond what the tackle bears.</summary>
        public bool Eased; bool easing;
        /// <summary>The softest that a rod becomes: raised, and across the line.</summary>
        const float Whole = 1.1f;
        /// <summary>Kilograms that an angler can hold at the tip of a rod.</summary>
        public const float Arms = 10;
        public float Seconds;
        /// <summary>Metres of line that hang loose between the tip and the fish, and for how many seconds they have.</summary>
        public float Loose, Slack;
        /// <summary>The largest share of its limit that any part carries, and which part that is.</summary>
        public float Load; public Part Weakest;
        /// <summary>How each part stands, as a share of its limit.</summary>
        public float RodLoad, ReelLoad, LineLoad, LeaderLoad, HookLoad;

        public enum End { None, Broke, ThrewHook, ToreOut, Spooled }
        public End Over; public Part BrokePart;

        /// <summary>A tenth of a second of the fight: how much of its limit the weakest part carried, the line left on the spool, the metres that hung loose, and the pull as a share of what the mouth bears.</summary>
        public struct Moment { public float Load, Spool, Loose, Mouth; public bool Snagged; }
        /// <summary>The last forty seconds.</summary>
        public readonly List<Moment> Log = new List<Moment>(); float logged; public float Grip => grip;
        /// <summary>The brake as it was set last.</summary>
        public float Brake;
        /// <summary>The angler sits in a boat: a fish may be straight below, and near although it is deep.</summary>
        public bool Afloat;
        /// <summary>Metres a second of the water around the fish.</summary>
        public float Current;

        /// <summary>It lies on the bed like a stone, and wins its breath back. What moves it is a pull from another side: the angler walks, or lays the rod over; or, slowly, a hard pull.</summary>
        public bool Sulking => Mood == Mood.Sulk && lies;
        /// <summary>From 0 to 1: how near it is to giving up its place on the bed.</summary>
        public float Bothered; Vector2 lain; bool lies; float sulks = 6; int leaps;

        Vector3 aim, course; float effort = 1, moodLeft, tick; bool pausing, inSide;
        float highest, hardest; bool sawn;
        /// <summary>Newtons of the fish when fresh, and the seconds that one run at full effort lasts it.</summary>
        readonly float full, breathes;

        public Fight(Species kind, float weight, Vector3 at, float lineOut, OwnRod rod, OwnReel reel, Mono leader, Hook hook, Rand r)
        {
            full = kind.Power * (float)Math.Pow(weight, kind.Grows); breathes = 8 * (float)(Math.Pow(weight, 0.45) * Math.Pow(kind.Wind / 18, 0.35));
            Kind = kind; Weight = weight; At = at; LineOut = lineOut; this.rod = rod; this.reel = reel; this.leader = leader; this.hook = hook; this.r = r;
            // A hook holds by the depth of its bend, up to what the skin of the mouth can bear.
            grip = kind.Lips * (float)Math.Pow(weight, 0.45) * M.Clamp(0.45f + hook.Gape / Math.Max(4, kind.MouthMm(weight)) * 1.1f, 0.45f, 1.15f) * r.Range(1.05f, 1.6f);
        }

        /// <summary>Kilograms at which each part gives way today.</summary>
        public float RodLimit => rod.Load;
        public float BrakeAt(float setting) => reel.MaxBrake * setting;

        /// <summary>Too tired to flee from the net. A large fish must be played out further.</summary>
        public bool Tired => Strength < (Weight < 1 ? 0.4f : 0.28f);
        /// <summary>The net on its long handle reaches a little beyond the rod's tip.</summary>
        /// <summary>A friend with a net gets a fish that still has some strength, if it swims right before the friend's feet.</summary>
        public bool Weak => Strength < (Weight < 1 ? 0.65f : 0.5f) && At.Y > -1;
        public const float NetReach = 3.4f;
        public bool NettedBy(Vector3 friend) => Weak && new Vector2(At.X - friend.X, At.Z - friend.Z).Length() < NetReach + 0.6f;
        public bool Nettable(Vector3 angler) => Tired && At.Y > -1 && new Vector2(At.X - angler.X, At.Z - angler.Z).Length() < rod.Kind.Length + 1.6f;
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
            Seconds += dt; tick += dt; Eased = false; given = 0; int ticks = 0;
            float peak = 0; Part part = Part.None;
            while (tick >= Tick && Over == End.None)
            {
                tick -= Tick; ticks++;
                easing = false; Move(Tick, tip, axis, angler, wind, brake); Eased |= easing;
                if (Load > peak) { peak = Load; part = Weakest; }
            }
            if (peak > 0) { Load = peak; Weakest = part; } if (ticks > 0) Slip = given / (ticks * Tick);
            Brake = brake; highest = Math.Max(highest, Load); hardest = Math.Max(hardest, Pull / G / grip); sawn |= Snagged;
            if ((logged += dt) < 0.1f && Over == End.None) return; logged = 0; if (Log.Count >= 400) Log.RemoveAt(0);
            Log.Add(new Moment { Load = highest, Spool = Spool, Loose = Loose, Mouth = hardest, Snagged = sawn }); highest = hardest = 0; sawn = false;
        }

        void Move(float dt, Vector3 tip, Vector3 axis, Vector3 angler, float wind, float brake)
        {
            var toTip = tip - At; float far = Math.Max(0.05f, toTip.Length()); var along = toTip / far;
            float bed = Lake.Depth(At.X, At.Z), weed = Lake.Weed(At.X, At.Z, bed); Snagged = false;

            // Rod and line are two springs in a row. A rod that points at the fish does not bend, and so does not cushion. Held low, some 25 degrees from the line, it gives with its upper half; raised, with all of it.
            float side = Math.Min(Whole, (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow(Vector3.Dot(axis, -along), 2))) / 0.42f);
            float line = reel.Line.Strength * G / (0.22f * Math.Max(1, LineOut));
            float bend = rod.Kind.Load * G / (rod.Kind.Give * rod.Kind.Length);
            float spring = 1 / (1 / line + side * side / bend);
            float stretch = far - LineOut;
            Pull = stretch > 0 ? spring * stretch : 0;

            // The brake holds until its setting is passed. A worn one sticks and lets go in jerks.
            float hold = reel.MaxBrake * brake * G * (1 + reel.Brake * 0.35f * (float)Math.Sin(Seconds * 31));
            // Nobody holds more than this at the end of a rod, whatever the tackle bears: the arms give way before the brake does.
            if (hold > Arms * G) { hold = Arms * G; easing = Pull > hold; }
            // Close to the angler the wheel decides as well. Only where it is set beyond what the tackle bears, a hand on the spool gives line just before something breaks: nobody hoists a fish out by the leader.
            float beside = LineOut / rod.Kind.Length; if (Afloat ? LineOut < Math.Max(7, 2.2f * rod.Kind.Length) : beside < 3 && At.Y > -2.5f) { float bears = 0.9f * G * Math.Min(Math.Min(leader.Strength * 0.92f, hook.Strength), Math.Min(Math.Min(rod.Load, reel.Load), Math.Min(reel.LineLoad, grip))); if (hold > bears) { hold = bears; easing = Pull > hold; } }
            if (Pull > hold)
            {
                float give = Math.Min((Pull - hold) / spring, 14 * dt);
                LineOut += give; given += give; Pull -= give * spring;
                reel.Brake = Math.Min(1, reel.Brake + give * (Pull / G / reel.Kind.Brake) / 9000);
                if (LineOut > reel.LineLeft) { Over = End.Spooled; return; }
            }
            else if (wind > 0)
            {
                float carry = Math.Max(0, 1 - Pull / (Math.Min(reel.Load, 1.5f * Arms) * G));
                LineOut = Math.Max(Math.Min(LineOut, Least(tip)), LineOut - reel.Speed * 2.1f * wind * carry * dt);
                reel.Gears = Math.Min(1, reel.Gears + dt * wind * (1 + 2 * reel.Grease) * (float)Math.Pow(Pull / G / reel.Kind.Brake, 2) / 5400);
                WearByTurning(reel, wind * dt);
            }

            Loads(Math.Min(1, side));
            Fray(dt, weed);
            if (Over != End.None) return;

            Think(dt, tip, angler, bed, weed);
            Steer(dt, axis, angler);

            // A sturgeon lives on open bed, and keeps clear of wood.
            if ((Kind.Fights & Fights.Sulks) != 0 && !Sulking) foreach (var s in Lake.Snags) { var d = new Vector3(At.X - s.X, 0, At.Z - s.Z); float l = d.LengthSquared(); if (l > 20 || l < 0.01f) continue; aim += d / l * 6 * dt; course += d / l * 6 * dt; }
            float power = full * effort * (0.12f + 0.88f * Strength);
            float mass = Weight * 1.15f, drag = 1.35f * (float)Math.Pow(Weight, 0.667) * (InPlants ? 5 : 1);
            var force = aim * power + along * Pull;
            Airborne = At.Y > 0.02f;
            if (Airborne) { force = along * Pull; force.Y -= Weight * G; }
            else if (Lake.Runs)
            {
                // What counts is the water that goes by. One that only hangs there offers the river its whole side, and is far heavier than the same fish in a lake.
                var flow = Lake.Flow(At.X, At.Z, -At.Y); var by = Speed - new Vector3(flow.X, 0, flow.Y); force -= by * by.Length() * drag * (1 + 3 * M.Smooth(0.45f, 0.2f, effort)); Current = flow.Length();
            }
            else force -= Speed * Speed.Length() * drag;
            Speed += force / mass * dt;
            if (Mood == Mood.Sulk && !lies && At.Y < -bed + 0.3f && !Array.Exists(Lake.Snags, q => new Vector2(q.X - At.X, q.Z - At.Z).LengthSquared() < 6)) { lies = true; effort = 0.2f; moodLeft = breathes * r.Range(0.5f, 0.8f); lain = new Vector2(tip.X - At.X, tip.Z - At.Z); }
            if (Sulking && !Airborne) { float still = (float)Math.Exp(-9 * dt * M.Smooth(1.5f * full, 0.9f * full, Pull)); Speed = new Vector3(Speed.X * still, Math.Min(Speed.Y * still, 0) - 0.1f * dt, Speed.Z * still); }
            if (Speed.Length() > 9) Speed *= 9 / Speed.Length();
            At += Speed * dt;
            if (At.Y < -bed + 0.06f) { At.Y = -bed + 0.06f; if (Speed.Y < 0) Speed.Y = 0; }
            // Only a jump, or a line that can carry its weight, takes a fish out of the water. Until it is nearly under the tip it comes along the surface: a light fish would fly past the rod, and leave the line slack.
            if (At.Y > -0.05f && Mood != Mood.Jump && !Airborne && (!Liftable || Pull * along.Y < Weight * G * 1.1f || LineOut > Math.Max(rod.Kind.Length * 1.2f, tip.Y + 0.8f) || along.Y < 0.9f)) { At.Y = -0.05f; if (Speed.Y > 0) Speed.Y = 0; }
            if (Lake.FromShore(At.X, At.Z) > -0.4f && !Airborne) { var inward = -Vector3.Normalize(new Vector3(At.X, 0, At.Z)); if (Lake.Runs) { var n = Lake.Inward(At.X, At.Z); inward = new Vector3(n.X, 0, n.Y); } At += inward * 0.6f * dt; Speed += inward * 1.5f * dt; }
            // A river is narrow, and a strong fish is over at the far bank in one run. There it turns and follows the edge: it does not swim into the land.
            if (Lake.Runs && !(Airborne && LineOut < Math.Max(rod.Kind.Length * 1.2f, tip.Y + 0.8f) + 1) && Lake.FromShore(At.X, At.Z) is var edge && edge > -0.4f)
            {
                var q = Lake.Inward(At.X, At.Z); var n = new Vector3(q.X, 0, q.Y); float hard = M.Clamp01((edge + 0.4f) / 0.3f), ashore = Vector3.Dot(Speed, n);
                if (ashore < 0) Speed -= n * (ashore * hard); if (edge > -0.1f) At += n * Math.Min(edge + 0.1f, 4 * dt);
                // Its room ends here, and so does its run: it hangs under the bank and gathers itself.
                if (Mood == Mood.Run && !pausing && Seconds > 1.2f && Vector3.Dot(course, n) < -0.3f) { pausing = true; Breath = Math.Min(Breath, 0.1f); moodLeft = 0; }
                course = Along(course, n); aim = Along(aim, n); if (edge > 0 && Mood != Mood.Jump) At.Y = Math.Min(At.Y, -0.05f);
            }

            // The river and its side channel are two waters for it: with the line behind it, it does not go around the island.
            if (Lake.Runs) { bool now = River.InSide(At.X, At.Z); if (Seconds < 0.01f || effort < 0.35f) inSide = now; else if (now != inSide) { At -= Speed * dt; var n = Lake.Inward(At.X, At.Z); Speed = new Vector3(n.X * 0.3f, 0, n.Y * 0.3f); course = aim = new Vector3(n.X, 0, n.Y); } }
            // Beyond the last bend it does not go: there the water is too thin and too fast.
            if (Lake.Runs && Math.Abs(At.X) > River.End + 2) { At.X = Math.Sign(At.X) * (River.End + 2); Speed.X = 0; course.X = -Math.Sign(At.X) * Math.Abs(course.X); aim.X = course.X; }

            // Swimming hard costs strength, and more so against a firm pull or with the head turned. On light tackle a large fish hardly feels the line, and lasts long.
            float firm = M.Clamp01(Pull / (0.5f * full)), work = effort * effort * (0.25f + 0.75f * firm) * (1 + 0.6f * Turning);
            Bother(dt, tip);
            Strength = M.Clamp01(Strength - dt * work / (1.6f * Kind.Wind * (float)Math.Pow(Weight / Kind.Usual, 0.3)) + (Pull < 0.05f * full ? dt * (1 - effort) * 0.004f : 0));
            if (effort > 0.35f) Breath -= dt * effort * effort * (0.45f + 0.55f * firm) * (1 + 0.6f * Turning) / breathes;
            else Breath += dt * (Sulking ? 0.4f : 1 - effort) / (breathes * (0.6f + 1.2f * firm));
            Breath = M.Clamp(Breath, 0, 0.3f + 0.7f * Strength);

            // Around a drowned tree the line saws on the wood.
            if (At.Y < -bed + 1.5f)
                foreach (var s in Lake.Snags)
                    if (new Vector2(s.X - At.X, s.Z - At.Z).LengthSquared() < 2)
                    {
                        Snagged = true; reel.LineWear = Math.Min(1, reel.LineWear + dt * 0.02f);
                        if (r.Chance(0.03f + 0.17f * LeaderLoad, dt)) { Over = End.Broke; BrokePart = Part.Leader; return; }
                    }

            // A line that hangs loose for more than a moment lets a fish shake the hook out. A small fish hardly pulls, but its line is not loose for that.
            Loose = Math.Max(0, LineOut - (tip - At).Length()); Slack = Loose > 0.25f ? Slack + dt : Math.Max(0, Slack - 4 * dt);
            // In the leather of a sturgeon's mouth it sits fast.
            if (Slack > 1.5f && r.Chance((Mood == Mood.Shake || Mood == Mood.Jump ? 0.12f : 0.03f) * (0.4f + Strength) * ((Kind.Fights & Fights.Sulks) != 0 ? 0.35f : 1), dt)) Over = End.ThrewHook;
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

        /// <summary>A way that leads ashore, turned along the edge; one that leads straight at it turns down the river.</summary>
        Vector3 Along(Vector3 way, Vector3 inward)
        {
            float to = Vector3.Dot(way, inward); if (to >= 0) return way; float size = way.Length(); var on = way - inward * to; on.Y = 0;
            if (on.Length() < 0.2f * size) on = Down(); return Vector3.Normalize(on + inward * 0.1f) * size;
        }

        void Think(float dt, Vector3 tip, Vector3 angler, float bed, float weed)
        {
            InPlants = weed > 0.55f && At.Y < -bed + 1.2f && Mood != Mood.Follow;
            moodLeft -= dt; sulks -= dt;
            var away = At - angler; away.Y = 0; float near = away.Length(); away /= Math.Max(0.1f, near); if (Afloat) near = Vector3.Distance(At, angler);
            // It has seen the angler, and gathers itself once more.
            bool frightened = near < 5.5f && Strength > 0.3f && Breath > 0.4f && pausing && !Sulking;
            // Up from the deep in one go, and out of the water.
            if (Mood == Mood.Rise && At.Y > -0.7f) { Set(Mood.Jump, course * 0.4f, 1, 1.1f, 1); Speed.Y = Math.Max(Speed.Y, 3 + 1.4f * r.Next()); leaps++; return; }
            if (moodLeft > 0 && !frightened) return;

            // A fresh fish runs until it is out of breath, then it pauses and can be led. Every run is shorter than the one before.
            if (frightened || Breath > 0.75f * (0.3f + 0.7f * Strength)) { if (pausing || Seconds < 0.1f) { course = Turn(away, r.Range(-0.8f, 0.8f)); if (Lake.Runs) course = Vector3.Normalize(course * 0.7f + Down() * r.Range(-0.3f, 1.3f)); } pausing = false; }
            else if (Breath < 0.12f) pausing = true;
            float x = r.Next(); var turn = Turn(course, r.Range(-0.4f, 0.4f)); float go = M.Clamp(breathes * r.Range(0.12f, 0.3f), 0.7f, 5);
            if ((Kind.Fights & Fights.Sulks) != 0 && !pausing) turn = Off(turn, away);
            if (frightened && (Kind.Fights & Fights.Sulks) != 0) Set(Mood.Run, turn, 1.5f, M.Clamp(go, 2, 5), -0.5f);
            else if (Seconds < 1.2f || frightened) Set(Mood.Run, turn, r.Range(0.9f, 1), Math.Max(1, go), -0.15f);
            else if (Strength < 0.15f) Set(Mood.Follow, turn, r.Next() < 0.2f ? 0.5f : 0.1f, r.Range(0.6f, 1.6f), 0.15f);
            else if (pausing && (Kind.Fights & Fights.Sulks) != 0 && Strength > 0.22f && sulks < 0 && bed > 1.5f && x < 0.75f) { Set(Mood.Sulk, turn * 0.3f, 1.4f, 5, -1); lies = false; Bothered = 0; sulks = 16; }
            else if (pausing)
            {
                if ((Kind.Fights & Fights.Shakes) != 0 && x < 0.3f) Set(Mood.Shake, turn, 0.34f, r.Range(0.5f, 1.2f), 0);
                else if ((Kind.Fights & Fights.Bores) != 0 && x < 0.5f) Set(Mood.Bore, turn, 0.32f, r.Range(1, 2.5f), -0.7f);
                else Set(Strength < 0.3f ? Mood.Follow : Mood.Rest, Lake.Runs ? Quiet() : turn, Lake.Runs ? 0.24f : 0.15f, r.Range(0.8f, 2), Lake.Runs ? -0.3f : 0.05f);
            }
            else if ((Kind.Fights & Fights.Sulks) != 0 && Strength is > 0.3f and < 0.93f && Seconds > 15 && leaps < 2 && x < 0.22f - 0.08f * leaps) Set(Mood.Rise, away * 0.35f, 1, 5, 1.3f);
            else if ((Kind.Fights & Fights.Sulks) != 0 && Lake.Runs && x > 0.55f) Set(Mood.Run, course = Off(turn * 0.4f + Down(), away), 1.35f, 1.6f * go, -0.1f);
            else if ((Kind.Fights & Fights.Jumps) != 0 && Strength > 0.35f && At.Y > -1.8f && x < 0.3f) { Set(Mood.Jump, turn * 0.35f, 1, 0.9f, 1); Speed.Y += 2.2f + 1.2f * r.Next(); }
            else if ((Kind.Fights & Fights.Dives) != 0 && r.Next() < 0.4f) Set(Mood.Dive, Vector3.Normalize(Cover(turn)), 0.95f, go, -0.35f);
            else if ((Kind.Fights & Fights.Bores) != 0 && r.Next() < 0.3f) Set(Mood.Bore, turn, 0.85f, go, -0.5f);
            else if ((Kind.Fights & Fights.Rolls) != 0 && r.Next() < 0.25f) Set(Mood.Roll, Turn(course, 1.2f * (r.Next() < 0.5f ? -1 : 1)), 0.75f, go, 0);
            else Set(Mood.Run, turn, r.Range(0.8f, 1), go, r.Range(-0.4f, 0.1f));
        }

        /// <summary>A fish that sulks is moved by a line that comes from another side than before: two or three metres are enough when it is near. A hard pull does it as well, but that takes its time.</summary>
        void Bother(float dt, Vector3 tip)
        {
            if (!Sulking) return; var to = new Vector2(tip.X - At.X, tip.Z - At.Z); float far = Math.Max(1, to.Length()), off = Math.Abs(lain.X * to.Y - lain.Y * to.X) / Math.Max(1, lain.Length());
            if (Pull > 0.06f * full) Bothered += dt * (1.6f * M.Smooth(0.5f, 1, off / M.Clamp(0.2f * far, 1.6f, 5)) + 0.07f * M.Clamp01(Pull / (0.8f * full)));
            if (Bothered < 1) return;
            // Surprised, it leaves before it has all of its breath back: down the pool, or along it.
            Bothered = 0; Breath = Math.Max(Breath, 0.35f * (0.3f + 0.7f * Strength)); Strength = Math.Max(0.1f, Strength - 0.05f); pausing = false; var away = At - tip; away.Y = 0; away /= Math.Max(0.1f, away.Length());
            course = Turn(away, r.Range(-0.8f, 0.8f)); if (Lake.Runs) course = Off(course * 0.4f + Down() * r.Range(0.2f, 1.2f), away); Set(Mood.Run, course, 1.35f, M.Clamp(breathes * 0.25f, 1.5f, 7), 0.1f);
        }

        /// <summary>A rod held to one side pulls the fish's head around: it swims across instead of away, and tires sooner. The few degrees to the right at which the hands hold every rod do not count.</summary>
        void Steer(float dt, Vector3 axis, Vector3 angler)
        {
            var d = At - angler; d.Y = 0; d /= Math.Max(0.1f, d.Length()); var across = axis - d * Vector3.Dot(axis, d); across.Y = 0; float side = across.Length();
            Turning = effort < 0.35f || Mood == Mood.Jump || side < 0.08f ? 0 : M.Clamp01(side / 0.5f) * M.Clamp01((side - 0.08f) / 0.06f) * M.Clamp01(Pull / (0.12f * full + 0.01f));
            if (Turning < 0.01f) return;
            var to = Vector3.Normalize(across / side - d * 0.15f); float climb = aim.Y; aim.Y = 0; course = Vector3.Normalize(course + to * 0.32f * Turning * dt);
            aim = Vector3.Normalize(aim + to * (0.42f * Turning * dt * Math.Max(0.1f, aim.Length()))); aim *= (float)Math.Sqrt(Math.Max(0.01f, 1 - climb * climb)); aim.Y = climb;
        }

        static Vector3 Turn(Vector3 v, float a)
        {
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new Vector3(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c);
        }

        /// <summary>This way, but never toward the angler: a long run leads away along the line.</summary>
        static Vector3 Off(Vector3 way, Vector3 away) { way.Y = 0; way = Vector3.Normalize(way + new Vector3(0, 0, 1e-4f)); float to = Vector3.Dot(way, away); return to > 0.25f ? way : Vector3.Normalize(way + away * (0.4f - to)); }
        /// <summary>The way that the river goes here.</summary>
        Vector3 Down() { var a = River.Along(At.X); return new Vector3(a.X, 0, a.Y); }
        /// <summary>The way to the slowest water near by: behind a stone, along the bank, or in the eddy. There a fish rests.</summary>
        Vector3 Quiet() { var best = -Down(); float least = Lake.Flow(At.X, At.Z, -At.Y).Length() * 0.9f; if (least < 0.12f) return best; for (int i = 0; i < 8; i++) { var d = Turn(new Vector3(1, 0, 0), i * 0.785f); float x = At.X + d.X * 3.5f, z = At.Z + d.Z * 3.5f; if (Lake.Depth(x, z) < 0.6f || Lake.FromShore(x, z) > -0.8f) continue; float f = Lake.Flow(x, z, -At.Y).Length(); if (f < least) { least = f; best = d; } } return best; }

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
