using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    public enum Doing { Ready, Casting, Waiting, Fighting, Landed }

    public enum What { Splash, Settled, Touch, Taken, Missed, Hooked, Jump, Broke, Lost, Landed, BaitGone, BackIn, Feed, OnLand, Scared, Turned, Weed }

    /// <summary>Something that happened, for the sound, the picture and the messages on the screen.</summary>
    public struct News { public What What; public string Text; public Vector3 At; public float Size; }

    /// <summary>What the angler does during one frame.</summary>
    public struct Hands
    {
        /// <summary>The rod's tip, the way the rod points, and where the angler stands.</summary>
        public Vector3 Tip, Axis, Feet;
        /// <summary>From 0 to 1.</summary>
        public float Wind, Brake;
        public bool Strike, Net;
        /// <summary>In a current: lifts the line off the water and lays it down against the bow that the current has made in it.</summary>
        public bool Mend;
    }

    /// <summary>The rig as it is tied.</summary>
    [Serializable]
    public sealed class Rig
    {
        public string FloatId = "float_quill", LeaderId = "line_12", HookId = "hook_12", LureId = "lure_spinner", SinkerId = "sink_30";
        public int Bait;
        /// <summary>Metres from the float to the hook.</summary>
        public float Depth = 1.2f;
        public Bobber Float => Shop.Find(Shop.Floats, FloatId);
        public Mono Leader => Shop.Find(Shop.Lines, LeaderId);
        public Hook Hook => Shop.Find(Shop.Hooks, HookId);
        public Lure Lure => Shop.Find(Shop.Lures, LureId);
        public Sinker Sinker => Shop.Find(Shop.Sinkers, SinkerId);
        /// <summary>The hook that holds the fish: a lure has its own.</summary>
        public Hook Barb(Way way) => way == Way.Spin ? Lure.Hook : Hook;
        public Rig Copy() => (Rig)MemberwiseClone();
    }

    /// <summary>A rod with its reel, by their places in the angler's lists, and what is tied on.</summary>
    [Serializable]
    public sealed class Spare { public int Rod = -1, Reel = -1; public Rig Rig = new Rig(); }

    /// <summary>A fish that has noticed the bait.</summary>
    public sealed class Visitor
    {
        public Species Kind; public Shoal From; public int Index; public float Weight;
        public Vector3 At, Heading;
        public enum Step { Coming, Looking, Tasting, Holding, Leaving }
        public Step Now; public float Left;
        internal int Pecks; internal float Pulse, Side, Swim;
        internal bool Convinced;
    }

    /// <summary>A fish in the hand.</summary>
    [Serializable]
    public sealed class Catch
    {
        public string Kind; public float Weight, Length; public double Hours; public int Bait; public float Depth, X, Z;
        /// <summary>The name of an old fish. And of a marked one: what it weighed when it was let go, and when that was.</summary>
        public string Called; public float Was; public double Since;
        public Species Species => Fishing.Core.Species.Find(Kind);
        /// <summary>0 young, 1 good, 2 fine, 3 trophy.</summary>
        public int Class { get { var s = Species; return Weight >= s.Trophy ? 3 : Weight >= (s.Usual + s.Trophy) / 2 ? 2 : Weight >= s.Usual * 0.6f ? 1 : 0; } }
        public float Price { get { var s = Species; return s.Price * Weight * Worth[Class] * Name; } }
        /// <summary>What the angler's name adds to the price of a fish. The first steps count for more than the last ones: a tenth more after one, a third after three, two thirds at the top.</summary>
        float Name => 1 + 0.16f * (float)Math.Pow(Fame, 0.63);
        /// <summary>A kilogram of a young, a good, a fine fish and of a trophy, as a share of what the kind is worth.</summary>
        public static readonly float[] Worth = { 0.4f, 1, 3, 12 };
        /// <summary>The angler's step at the lodge when it was landed. The market pays more for each step: people ask whose fish it is.</summary>
        public int Fame;
        public static readonly string[] Classes = { "Young", "Good", "Fine", "Trophy" };
    }

    /// <summary>One thing that an angler did to the lake: a splash, a frightened shoal, a fish taken out, a ball of feed, a bait whose scent spreads, a fish that got away, was kept, or was let go.</summary>
    public struct Deed { public enum Kind : byte { Scare, Alarm, Take, Feed, Smell, Back, Kept, Freed } public Kind What; public int Shoal; public Vector2 At; public float A, B; }

    /// <summary>
    /// What all the anglers on a lake share: the time, the weather and the fish. In co-op the host's copy leads, and the
    /// others follow it.
    /// </summary>
    public sealed class World
    {
        /// <summary>The number of the summer in the lower 16 bits, and above them which water this is.</summary>
        public readonly int Seed; public readonly Sky Sky; public readonly Shoals Shoals;
        public int Water => WaterOf(Seed);
        public static int WaterOf(int seed) => seed >> 16 is 1 or 2 ? seed >> 16 : 0;
        public double Hours;

        public World(int seed, double hours)
        {
            Seed = seed; Lake.Go(Water); Sky = new Sky(seed & 0xFFFF, Water == 1, Water == 2); Shoals = new Shoals(seed, Sky); Hours = hours; Shoals.Settle(hours);
        }

        public Weather Weather => Sky.At(Hours);
        public float Light => Sky.Light(Hours, Sky.At(Hours));

        /// <summary>How fast the days go by: 1 is a day in an hour.</summary>
        public float Pace = 1;
        /// <summary>True on a guest's computer: the fish go where the host says.</summary>
        public bool Follows;
        /// <summary>Hears of everything that anglers on this computer do to the lake.</summary>
        public Action<Deed> Told;

        /// <summary>Everything an angler does to the shared lake goes through here, so that the others hear of it.</summary>
        public void Do(in Deed d) { Apply(d); Told?.Invoke(d); }

        public void Apply(in Deed d)
        {
            var s = d.Shoal >= 0 && d.Shoal < Shoals.All.Count ? Shoals.All[d.Shoal] : null;
            switch (d.What)
            {
                case Deed.Kind.Scare: Shoals.Scare(d.At, d.A, d.B); break;
                case Deed.Kind.Alarm: if (s != null) s.Alarm = Math.Max(s.Alarm, M.Clamp01(d.A)); break;
                case Deed.Kind.Take:
                    if (s == null || s.Fish.Count == 0) break;
                    int best = 0; for (int i = 1; i < s.Fish.Count; i++) if (Math.Abs(s.Fish[i] - d.A) < Math.Abs(s.Fish[best] - d.A)) best = i;
                    s.Fish.RemoveAt(best); s.Alarm = Math.Min(1, s.Alarm + 0.25f); Shoals.Hooked(s, true); break;
                case Deed.Kind.Back:
                    // An old fish that got away goes home. It will not feed again for a while.
                    if (s == null || !s.Old || s.Fish.Count > 0) break;
                    s.Fish.Add(M.Clamp(d.A, 0.001f, 60)); s.Alarm = 1; s.Fed = 1; Shoals.Hooked(s, false); break;
                case Deed.Kind.Kept: if (s != null) Shoals.Kept(s); break;
                case Deed.Kind.Freed: if (s != null && !s.Old && s.Fish.Count < 200) s.Fish.Add(M.Clamp(d.A, 0.001f, 60)); break;
                case Deed.Kind.Feed:
                    float much = M.Clamp(d.A, 0, 1);
                    var at = d.At; var near = Shoals.Feeds.Find(f => Vector2.Distance(f.At, at) < 2.5f);
                    if (near != null) near.Left = Math.Min(1.5f, near.Left + (much > 0 ? much : 0.35f)); else if (Shoals.Feeds.Count < 40) Shoals.Feeds.Add(new Feed { At = at, Left = much > 0 ? much : 0.5f });
                    Shoals.Scare(at, 4, 0.3f); break;
                case Deed.Kind.Smell: if (!Follows) Shoals.Call(d.At, (int)d.A, Hours); break;
            }
        }

        public void Step(float dt)
        {
            double pass = dt * Sky.HoursPerSecond * Pace; Hours += pass;
            if (Follows) { Shoals.Drift(dt); return; }
            Shoals.Renew(pass);
            Shoals.Step(Hours, dt);
        }

        /// <summary>Lets hours go by at once, as when everybody sleeps in the hut.</summary>
        public void Pass(double hours)
        {
            Hours += hours; Shoals.Feeds.Clear(); Shoals.Renew(hours); Shoals.Settle(Hours);
        }
    }

    /// <summary>
    /// One angler's fishing, from the cast to the net, with a float or on the bottom. Spinning is in the other half, <c>Spin.cs</c>. Knows nothing of Unity: it is given the hands of the angler and
    /// says where the float, the hook and the fish are, so that a simulated angler can fish exactly the same lake.
    /// </summary>
    public sealed partial class Trip
    {
        public readonly World World;
        Sky Sky => World.Sky; Shoals Shoals => World.Shoals; double Hours => World.Hours;
        public Doing Doing;
        public Rig Rig; public OwnRod Rod; public OwnReel Reel;
        /// <summary>What the rod in the hand is made for, what hangs on the hook, the hook itself, and the grams that are cast.</summary>
        public Way Way => Rod == null ? Way.Float : Rod.Kind.Way; public int Offer => Way == Way.Spin ? (int)Rig.Lure.Kind : Rig.Bait; public Hook Barb => Rig.Barb(Way); public float Grams => Way == Way.Spin ? Rig.Lure.Grams : Way == Way.Bottom ? Rig.Sinker.Grams + 2 : Rig.Float.Shot + 1;
        /// <summary>The feeder is full.</summary>
        public bool Filled;

        /// <summary>The float: where it is, metres it is pulled under, and how flat it lies (0 upright, 1 flat).</summary>
        public Vector3 Float; public float Dip, Tilt;
        public Vector3 Hook;
        /// <summary>Metres that the hook or the lure is below the surface.</summary>
        public float Down => sunk;
        public float LineOut, SetClip;
        public bool Baited, HookRests;
        public Vector3 CastFrom, CastTo; public float Flight, FlightTime;
        public Fight Fight; public Catch InHand;
        public readonly List<Visitor> Visitors = new List<Visitor>();
        public readonly Queue<News> News = new Queue<News>();
        /// <summary>Real seconds since the hook came to rest without a touch.</summary>
        public float Quiet;

        /// <summary>The shoal that the hooked fish came from.</summary>
        public Shoal From { get; private set; }
        /// <summary>How the last fish was lost, for whoever wants to learn from it.</summary>
        public Loss LastLoss;
        /// <summary>This angler's boat, wherever it lies, or nothing.</summary>
        public Boat Boat; public bool Afloat => Boat != null && Boat.Lies == Berth.Afloat;
        /// <summary>What a fish on the line pulls the rod with, in newtons, and with it a boat.</summary>
        public Vector3 Haul => Doing == Doing.Fighting && Fight != null ? Vector3.Normalize(Fight.At - soft) * Fight.Pull : Vector3.Zero;
        /// <summary>During the first lesson a fish of the right size comes soon, and the hook holds.</summary>
        public bool Teach;
        readonly Rand r; float tilt, dip, sunk, rush, scent, beside; bool settled; Vector3 soft;

        /// <summary>A fish has the bait in its mouth: the moment to strike.</summary>
        public bool Biting => Doing == Doing.Waiting && Visitors.Exists(v => v.Now == Visitor.Step.Holding);
        /// <summary>The float has come to rest, and shows how the depth is set.</summary>
        public bool Settled => Doing == Doing.Waiting && settled;

        /// <param name="luck">Different for each angler, so that two of them do not get the same bites.</param>
        public Trip(World world, int luck) { World = world; r = new Rand((ulong)luck * 7 + 3); }

        /// <summary>The rod lies on a rest with an alarm and its line runs free, so a fish carries the bait about for longer before it grows suspicious.</summary>
        public bool Runs;
        /// <summary>From this weight on, in kilograms, a fish takes the bait of such a rod.</summary>
        public const float Heavy = 1.5f;
        /// <summary>Takes over what the other rods of this angler have lost, but not what has become of this one.</summary>
        public void Heed(Trip o) { for (int i = 0; i < lost.Length; i++) if (i % 3 != (int)Way) lost[i] = o.lost[i]; }
        /// <summary>Takes over what is on the hook and what is lost, when an angler comes from another lake.</summary>
        public void Like(Trip o) { Baited = o.Baited; Filled = o.Filled; Array.Copy(o.lost, lost, lost.Length); }

        void Say(What w, string text = null, Vector3 at = default, float size = 0) => News.Enqueue(new News { What = w, Text = text, At = at, Size = size });

        /// <summary>Metres the rig can be cast with full power. The spool sets an end to it as well.</summary>
        public float Reach
        {
            get
            {
                float g = Grams, right = M.Within(g, Rod.Kind.CastMin, Rod.Kind.CastMax, Rod.Kind.CastMax * 0.35f);
                float thin = 1.12f - 0.7f * Reel.Line.Thick;
                return (7 + 7.5f * (float)Math.Sqrt(g)) * (0.55f + 0.12f * Rod.Kind.Length) * thin * (0.6f + 0.4f * right) * (Way == Way.Spin ? 1.2f : 1);
            }
        }

        /// <summary>Throws from the tip of the rod. The distance counts from where the angler stands, if that is told: a rod that is swung far ahead throws no further for it.</summary>
        public void Cast(Vector3 tip, Vector2 way, float power, Vector2? stands = null)
        {
            if (Doing != Doing.Ready) return;
            var w = Sky.At(Hours);
            float far = Math.Max(2, Reach * M.Clamp(power, 0.1f, 1) * r.Range(0.96f, 1.03f));
            if (SetClip > 0) far = Math.Min(far, SetClip); far = Math.Min(far, Math.Max(5, Reel.LineLeft - 8));
            var blow = new Vector2((float)Math.Cos(w.WindAngle), (float)Math.Sin(w.WindAngle)) * w.Wind * far * 0.012f * (3 / Grams);
            var to = (stands ?? new Vector2(tip.X, tip.Z)) + Vector2.Normalize(way) * far + blow;
            CastFrom = tip; CastTo = new Vector3(to.X, 0, to.Y); Flight = 0; FlightTime = 0.45f + far * 0.045f;
            Float = tip; Hook = tip; Doing = Doing.Casting; Visitors.Clear();
        }

        /// <summary>Winds everything in at once, as when the angler starts over.</summary>
        public void BackIn()
        {
            Doing = Doing.Ready; Fight = null; InHand = null; Visitors.Clear(); Dip = 0; dip = 0; Say(What.BackIn);
        }

        public void ThrowFeed(Vector2 at)
        {
            if (Lake.Depth(at) < 0.2f) return;
            World.Do(new Deed { What = Deed.Kind.Feed, Shoal = -1, At = at });
            Say(What.Feed, null, new Vector3(at.X, 0, at.Y));
        }

        /// <summary>Moves this angler's tackle on. The world is stepped separately, once for everybody.</summary>
        public void Step(float dt, in Hands h)
        {
            low = Afloat && Boat.Tube ? 1.6f : M.Smooth(0.7f, 1, -h.Feet.Y); switch (Doing)
            {
                case Doing.Casting: Fly(dt, h); break;
                case Doing.Waiting: if (Way == Way.Spin) Swim(dt, h); else if (Lake.Runs) Drift(dt, h); else Wait(dt, h); break;
                case Doing.Fighting: Play(dt, h); break;
            }
        }

        void Fly(float dt, in Hands h)
        {
            Flight += dt;
            float t = M.Clamp01(Flight / FlightTime);
            Float = Vector3.Lerp(CastFrom, CastTo, t) + new Vector3(0, 4 * t * (1 - t) * (1.2f + 0.06f * Vector3.Distance(CastFrom, CastTo)), 0);
            Hook = Float - new Vector3(0, 0.3f, 0);
            LineOut = Vector3.Distance(h.Tip, Float);
            if (t < 1) return;
            float bed = Lake.Depth(Float.X, Float.Z);
            if (bed < 0.15f || Lake.OnDock(Float.X, Float.Z)) { Say(What.OnLand, "That landed out of the water.", Float); BackIn(); return; }
            if (Boat != null && Boat.Over(new Vector2(Float.X, Float.Z))) { Say(What.OnLand, "That landed in the boat.", Float); BackIn(); return; }
            Doing = Doing.Waiting; Float.Y = 0; Hook = Float; sunk = 0; settled = false; tilt = Way == Way.Float ? 1 : 0; if (Way != Way.Spin) Quiet = 0; rush = 0; scent = 6; LineOut += 0.3f; Speed = 0; stir = 0.2f; Fouled = false; if (Lake.Runs) Lay(h);
            Say(What.Splash, null, Float, Math.Min(2, Grams / 10));
            World.Do(new Deed { What = Deed.Kind.Scare, Shoal = -1, At = new Vector2(Float.X, Float.Z), A = Math.Min(7, 2.7f + Grams * 0.35f), B = Way == Way.Spin ? 0.08f + Grams * 0.008f : Math.Min(0.45f, 0.12f + Grams * 0.03f) });
        }

        void Wait(float dt, in Hands h)
        {
            var w = Sky.At(Hours);
            // Wind pushes the surface along at about a fiftieth of its speed, until the line comes tight.
            var push = new Vector3((float)Math.Cos(w.WindAngle), 0, (float)Math.Sin(w.WindAngle)) * w.Wind * 0.012f;
            // On a bottom rig the weight lies on the lake bed, and the hook beside it.
            bool low = Way == Way.Bottom; float bed = Lake.Depth(Float.X, Float.Z), set = low ? bed : Rig.Depth;
            HookRests = low || Rig.Depth > bed;
            Float += push * dt * (low ? 0 : HookRests ? 0.2f : 1);
            // A short turn of the reel moves the float a little. Winding on without a stop brings it in quickly.
            rush = h.Wind > 0 ? Math.Min(1, rush + dt / 1.4f) : 0;
            if (h.Wind > 0)
            {
                LineOut = Math.Max(1, LineOut - Reel.Speed * 2.1f * h.Wind * (1 + 3 * rush * rush) * dt);
                Fight.WearByTurning(Reel, h.Wind * dt);
            }
            var toTip = h.Tip - Float; float far = toTip.Length();
            if (far > LineOut)
            {
                toTip.Y = 0; float flat = Math.Max(0.01f, toTip.Length());
                float move = Math.Min(far - LineOut, (2.5f + 4 * rush) * dt);
                Float += toTip / flat * move;
                if (move / dt > 0.25f && settled) { settled = false; Leave(0.5f); }
                if (h.Wind > 0 && sunk > 0.3f) sunk = Math.Max(0.3f, sunk - move * 0.6f);
            }
            // The hand on the reel quietly takes up what a strike or the wind has left loose.
            else if (LineOut - far > 0.3f) LineOut -= Math.Min(LineOut - far - 0.3f, 0.8f * dt);
            Float.Y = 0; if (!low) Boat?.Aside(ref Float);
            // Wound in as far as it goes, the rig hangs from the tip again and is ready for the next cast.
            if (h.Wind > 0 && (Vector2.Distance(new Vector2(Float.X, Float.Z), new Vector2(h.Tip.X, h.Tip.Z)) < 1 || LineOut < Math.Abs(h.Tip.Y) + 0.5f)) { BackIn(); return; }
            var feet = h.Feet; feet.Y = 0;
            if (Vector3.Distance(Float, h.Tip) < 2.05f || Lake.FromShore(Float.X, Float.Z) > -0.3f || Vector3.Distance(Float, feet) < 1.4f) { BackIn(); return; }

            // The hook sinks under the shot; the float stands up once it hangs.
            float target = Math.Min(set, bed - 0.02f);
            if (sunk < target && h.Wind <= 0) sunk = Math.Min(target, sunk + (low ? 1.3f : 0.16f + 0.05f * Rig.Float.Shot) * dt);
            else if (sunk > target) sunk = target;
            if (!settled && Math.Abs(sunk - target) < 0.02f) { settled = true; Quiet = 0; Say(What.Settled, null, Float); if (low && Filled && Rig.Sinker.Feeds) { Filled = false; World.Do(new Deed { What = Deed.Kind.Feed, Shoal = -1, At = new Vector2(Float.X, Float.Z), A = 0.25f + Rig.Sinker.Grams * 0.002f }); } }
            Hook = new Vector3(Float.X, -sunk, Float.Z);
            // Set more than a hand's breadth too deep, the shot lies on the bottom and the float lies down: the way to find the depth.
            float flatness = low ? 0 : !settled ? M.Clamp01(1 - sunk / Math.Max(0.4f, target * 0.8f)) : M.Smooth(0.12f, 0.35f, Rig.Depth - bed);
            tilt += (flatness - tilt) * Math.Min(1, dt * 4); Tilt = tilt;

            float pulled = 0;
            if (settled && Baited) { Quiet += dt; Invite(dt, w, bed); if ((scent -= dt) < 0) { scent = r.Range(14, 24); World.Do(new Deed { What = Deed.Kind.Smell, Shoal = -1, At = new Vector2(Hook.X, Hook.Z), A = Rig.Bait }); } }
            for (int i = Visitors.Count - 1; i >= 0; i--) pulled = Math.Max(pulled, Visit(Visitors[i], dt));
            dip += (pulled - dip) * Math.Min(1, dt * 14); Dip = dip;

            if (h.Strike) StrikeNow(h);
        }

        /// <summary>How well the bait, hook and line suit a fish, from 0 to 1.</summary>
        public float Tempts(Species k, float kg, Shoal of = null)
        {
            int offer = Offer; float alive = Way == Way.Spin ? Rig.Lure.True : 0, mouth = k.MouthMm(kg), size = Math.Max(Shop.BaitSize[offer] * 0.8f, Barb.Gape);
            float fits = 1 - M.Smooth(0.75f, 1.25f, size / mouth);
            float seen = M.Clamp01((Rig.Leader.Thick - 0.1f) / 0.2f) * k.Wary * (0.35f + 0.65f * M.Clamp01(Sky.Light(Hours, Sky.At(Hours)) * 2)) * (Way == Way.Spin ? 0.4f * (1 - 0.7f * alive) : 1);
            // A large mouth is not opened for a crumb, unless the crumb is alive.
            float worth = kg < k.Trophy * 0.9f ? 1 : M.Lerp(0.12f + 0.88f * M.Smooth(0.08f, 0.2f, size / mouth), 1, 0.6f * alive);
            // Every old fish has one food that it cannot leave alone, and looks twice at everything else.
            float likes = of != null && of.Old ? ((int)of.Loves == offer ? 1 : 0.35f * (1 + alive) * k.Likes[offer]) : Shoals.Taste(k, offer, Hours);
            return likes * fits * worth * (1 - 0.85f * seen);
        }

        /// <summary>How well the hook's depth suits a shoal, from 0 to 1.</summary>
        public float Finds(Shoal s) => Lake.Runs ? Passes(s) : 0.85f * M.Bell(sunk, s.Depth, s.Kind.Layer == Layer.Bottom ? 0.35f : 0.75f) + 0.15f * M.Bell(sunk, s.Depth, s.Kind.Layer == Layer.Bottom ? 0.9f : 1.8f);

        /// <summary>The lesson's fish: large enough for the net, small enough for the first tackle.</summary>
        void Pupil()
        {
            if (Quiet < 7 || Visitors.Count > 0) return; Shoal best = null; int which = 0; float far = float.MaxValue;
            foreach (var s in Shoals.All) { if (s.Old) continue; int i = s.Fish.FindIndex(kg => kg > 0.36f && kg < 0.75f); if (i < 0 || (s.Kind.Fights & Fights.Bores) != 0) continue; float d = Vector2.Distance(s.At, new Vector2(Hook.X, Hook.Z)); if (d < far) { far = d; best = s; which = i; } }
            if (best == null) return; float a = r.Range(0, 6.283f); Visitors.Add(new Visitor { Kind = best.Kind, From = best, Index = which, Weight = best.Fish[which], At = Hook + new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)) * 2.4f, Now = Visitor.Step.Coming, Left = 20, Side = a });
        }

        /// <summary>Which fish of a shoal comes for the bait. What looks like the food of the hour is not left to the small ones: the largest of a few takes it.</summary>
        int OneOf(Shoal s)
        {
            int i = r.Pick(s.Fish.Count); if (Runs) for (int more = 0; more < 3; more++) { int o = r.Pick(s.Fish.Count); if (s.Fish[o] > s.Fish[i]) i = o; } for (float more = low; more > 0 && r.Next() < more; more--) { int o = r.Pick(s.Fish.Count); if (s.Fish[o] > s.Fish[i]) i = o; } var now = s.Old ? null : Shoals.Now(Hours); if (now == null || Array.IndexOf(now.Like, (Bait)Offer) < 0 || !now.Feeds(s.Kind)) return i;
            for (int more = 0; more < 3; more++) { int o = r.Pick(s.Fish.Count); if (s.Fish[o] > s.Fish[i]) i = o; } return i;
        }

        /// <summary>Somebody on the bank stands against the sky. One who stands in the water up to the chest is noticed late: 0 on land and in boots, 1 there, and more in the float tube.</summary>
        float low;
        /// <summary>A boat overhead makes fish careful, most of all in shallow water. Low in the water one is hardly seen, and the shyest kinds make most of that.</summary>
        float Shy(Shoal s) => Boat == null || Boat.Lies == Berth.Moored || Boat.Tube ? 1 + low * (0.6f + 1.4f * s.Kind.Wary) : Boat.Quiet(s.Kind, new Vector2(Hook.X, Hook.Z), Lake.Depth(Hook.X, Hook.Z));

        void Invite(float dt, in Weather w, float bed)
        {
            if (Teach) { Pupil(); return; }
            if (Visitors.Count >= 2) return;
            var here = new Vector2(Hook.X, Hook.Z);
            float feed = 0;
            foreach (var f in Shoals.Feeds) feed = Math.Max(feed, f.Left * M.Bell(Vector2.Distance(f.At, here), 0, 2));
            foreach (var s in Shoals.All)
            {
                float far = Vector2.Distance(s.At, here);
                if (far > 20 || s.Fish.Count == 0) continue;
                int i = OneOf(s);
                // One that was let go before knows no fear of hooks yet, and is met again more often than chance would have it.
                if (Shoals.Marked.Count > 0 && r.Next() < 0.3f) { int m = s.Fish.FindIndex(Shoals.Marked.Contains); if (m >= 0) i = m; }
                float rate = 0.15f * Shy(s) * (float)Math.Pow(s.Fish.Count, 0.55) * s.Keen * (1 - s.Alarm) * M.Bell(far, 0, 6) * Finds(s) * Tempts(s.Kind, s.Fish[i], s) * (1 + 1.5f * feed); if (Lake.Runs) rate *= Natural * (Holds && s.Kind.Runs ? 0.15f : 1);
                // The hard bait of a rod on its rest is too much for a small mouth. What comes for it is large, and the old ones trust what lies still for long.
                if (Runs) rate *= s.Old ? 1.6f : s.Fish[i] < Heavy ? 0 : 0.3f;
                // An old fish has grown old by taking its time, and hardly feeds outside its hours.
                if (s.Old) rate *= 0.22f * Core.Shoals.Willing(s, Hours, w);
                if (!r.Chance(rate, dt)) continue;
                float a = r.Range(0, 6.283f);
                var at = Hook + new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)) * r.Range(1.8f, 3.2f);
                at.Y = M.Clamp(-s.Depth, -Lake.Depth(at.X, at.Z) + 0.05f, -0.1f);
                Visitors.Add(new Visitor { Kind = s.Kind, From = s, Index = i, Weight = s.Fish[i], At = at, Now = Visitor.Step.Coming, Left = 8, Side = a });
                return;
            }
        }

        /// <summary>Moves one visitor on, and says how far it pulls the float under, in metres.</summary>
        float Visit(Visitor v, float dt)
        {
            if (carried != Vector3.Zero && v.Now != Visitor.Step.Leaving) v.At += carried;
            var to = Hook - v.At; float far = to.Length(), nose = v.Kind.Length(v.Weight) * 0.005f;
            v.Left -= dt; v.Swim += dt;
            switch (v.Now)
            {
                case Visitor.Step.Coming:
                    v.Heading = to / Math.Max(0.01f, far);
                    v.At += v.Heading * Math.Min(far, 0.55f * dt);
                    if (far < nose + 0.12f)
                    {
                        v.Now = Visitor.Step.Looking; v.Left = r.Range(0.5f, 1.5f) + 5 * v.Kind.Wary * r.Next();
                        // The closer it looks, the more it sees: a cautious fish may still turn away.
                        v.Convinced = r.Next() < 0.55f + 0.45f * Tempts(v.Kind, v.Weight, v.From);
                    }
                    else if (v.Left < 0) Leave(v);
                    return 0;
                case Visitor.Step.Looking:
                    if (v.Left > 0) return 0;
                    if (!v.Convinced && !Teach) { Leave(v); return 0; }
                    v.Pecks = v.Kind.Style == Style.Peck ? 2 + r.Pick(5) : v.Kind.Style == Style.Sharp ? r.Pick(2) : 1 + r.Pick(3);
                    v.Now = Visitor.Step.Tasting; v.Left = r.Range(0.2f, 0.7f); Quiet = 0;
                    return 0;
                case Visitor.Step.Tasting:
                    v.Pulse = Math.Max(0, v.Pulse - dt * 4);
                    if (v.Left <= 0)
                    {
                        if (v.Pecks-- <= 0)
                        {
                            v.Now = Visitor.Step.Holding; v.Swim = 0;
                            v.Left = v.Kind.Style switch { Style.Peck => r.Range(1.3f, 2.6f), Style.Sharp => r.Range(1.6f, 3.2f), Style.Lift => r.Range(2, 4), Style.Run => r.Range(3, 6), _ => r.Range(4, 9) }; if (Teach) v.Left = 9; else if (Way == Way.Bottom) v.Left *= Runs ? 4.4f : 2.2f;
                            Say(What.Taken, null, Float, v.Weight);
                        }
                        else
                        {
                            v.Pulse = 1; v.Left = r.Range(0.25f, 1.3f); Say(What.Touch, null, Float, v.Weight);
                            // Small mouths pick a soft bait to pieces.
                            if (!Teach && r.Next() < 0.05f + (Rig.Bait == (int)Bait.Bread ? 0.12f : 0)) { Baited = false; Say(What.BaitGone, null, Float); Leave(v); }
                        }
                    }
                    return v.Pulse * (0.012f + 0.03f * (float)Math.Sqrt(v.Weight)) * (Way == Way.Bottom ? 0.8f : 0.5f + Rig.Float.Fine);
                case Visitor.Step.Holding:
                    if (v.Left <= 0) { if (r.Next() < 0.45f) { Baited = false; Say(What.BaitGone, null, Float); } Leave(v); return 0; }
                    var way = new Vector3((float)Math.Cos(v.Side), 0, (float)Math.Sin(v.Side));
                    float speed = v.Kind.Style switch { Style.Sharp => 0.7f, Style.Run => 0.45f, Style.Slow => 0.12f, Style.Lift => 0.05f, _ => 0.25f };
                    // A weight on the bottom stays where it is, and only the tip of the rod nods.
                    if (Way == Way.Float) Float += way * speed * dt * M.Smooth(0.2f, 0.8f, v.Swim); v.At = Hook; v.Heading = way;
                    // A lifting bite takes the weight off, and the float rises instead of sinking.
                    if (v.Kind.Style == Style.Lift) return -0.05f * M.Smooth(0, 0.6f, v.Swim);
                    return M.Smooth(0, 0.5f, v.Swim) * (0.06f + 0.22f * M.Clamp01(v.Weight * 2)) * (v.Kind.Style == Style.Slow ? 0.6f : 1);
                default:
                    v.At += v.Heading * 0.9f * dt;
                    if (v.Left < 0) Visitors.Remove(v);
                    return 0;
            }
        }

        void Leave(Visitor v)
        {
            v.Now = Visitor.Step.Leaving; v.Left = 3; float a = r.Range(0, 6.283f);
            v.Heading = new Vector3((float)Math.Cos(a), -0.05f, (float)Math.Sin(a));
        }

        void Leave(float alarm) { foreach (var v in Visitors) if (v.Now != Visitor.Step.Leaving) { Alarm(v.From, alarm * v.Kind.Wary); Leave(v); } }

        void Alarm(Shoal s, float to) { if (to > s.Alarm) World.Do(new Deed { What = Deed.Kind.Alarm, Shoal = Shoals.All.IndexOf(s), A = to }); }

        void StrikeNow(in Hands h)
        {
            var v = Visitors.Find(x => x.Now == Visitor.Step.Holding) ?? Visitors.Find(x => x.Now == Visitor.Step.Tasting); bool spin = Way == Way.Spin;
            // Without a fish on it, a strike is only a jerk of the lure.
            if (v == null && spin) return; if (v == null) { if (settled) { Leave(1); if (r.Next() < 0.25f && Rig.Bait != (int)Bait.Nightcrawler) Baited = r.Next() < 0.7f; } return; }
            float ratio = Barb.Gape / v.Kind.MouthMm(v.Weight);
            float bites = M.Smooth(0.06f, 0.28f, ratio) * (1 - M.Smooth(0.7f, 1.1f, ratio));
            float slack = M.Clamp01(1.25f - (Lake.Runs ? 0.13f : 0.3f) * Math.Max(0, LineOut - Vector3.Distance(h.Tip, Way == Way.Float ? Float : Hook)));
            float chance = (v.Now == Visitor.Step.Holding ? 0.55f + 0.42f * M.Smooth(spin ? 0 : 0.1f, spin ? 0.25f : 0.6f, v.Swim) : 0.25f) * (0.35f + 0.65f * bites) * slack;
            if (r.Next() > chance && !(Teach && v.Now == Visitor.Step.Holding))
            {
                Say(What.Missed, v.Now == Visitor.Step.Tasting ? "Too soon. It had only nibbled." : bites < 0.35f ? (ratio > 0.7f ? "The hook is too large for that mouth." : "The hook is too small to hold in that mouth.") : "It felt the hook and let go.", Float, v.Weight);
                Alarm(v.From, Math.Min(1, v.From.Alarm + 0.15f + 0.3f * v.Kind.Wary)); if (!spin) Baited = r.Next() < 0.6f; Leave(0.4f);
                return;
            }
            Set(v, h);
        }

        /// <summary>The hook is in, and the fight begins.</summary>
        void Set(Visitor v, in Hands h)
        {
            World.Do(new Deed { What = Deed.Kind.Take, Shoal = Shoals.All.IndexOf(v.From), A = v.Weight });
            From = v.From; Visitors.Clear(); Doing = Doing.Fighting; Baited = false; Dip = 0; dip = 0;
            soft = h.Tip; Fight = new Fight(v.Kind, v.Weight, Hook, Vector3.Distance(h.Tip, Hook) - 0.15f, Rod, Reel, Rig.Leader, Barb, r);
            Say(What.Hooked, null, Hook, v.Weight);
        }

        /// <summary>The hand takes the rod to a place at once, for tests that begin in the middle of a fight.</summary>
        public void Tight(Vector3 tip) => soft = tip;

        void Play(float dt, in Hands h)
        {
            // Wrist and blank give: however quickly the hand goes up, the line never feels more than a firm lift.
            var lift = h.Tip - soft; float way = lift.Length(), most = 3.2f * dt; soft = way > most && way < 12 ? soft + lift / way * most : h.Tip;
            var before = Fight.Mood;
            Fight.Afloat = Afloat; Fight.Step(dt, soft, h.Axis, h.Feet, h.Wind, h.Brake);
            // A fish near the surface swims around the boat, not through it.
            if (Boat != null && Fight.At.Y > -0.5f && Fight.At.Y < 0.1f) Boat.Aside(ref Fight.At, 0.12f);
            LineOut = Fight.LineOut; Hook = Fight.At;
            // The float slides up the line behind the fish.
            var up = Vector3.Normalize(h.Tip - Fight.At);
            Float = Fight.At + up * (Way == Way.Spin ? 0 : Way == Way.Bottom ? 0.5f : Math.Min(Rig.Depth, Math.Max(0.4f, LineOut - 0.5f)));
            if (Float.Y > 0 && Fight.At.Y < 0) { float k = -Fight.At.Y / (Float.Y - Fight.At.Y); Float = Vector3.Lerp(Fight.At, Float, Math.Max(k, 0.5f)); }
            if (Fight.Mood == Mood.Jump && before != Mood.Jump) Say(What.Jump, null, Fight.At, Fight.Weight);
            if (Fight.Over != Fight.End.None) { Lose(); return; }
            bool close = Fight.LineOut < Rod.Kind.Length * 1.1f && Fight.Liftable;
            // Wound in as far as it goes, a tired fish is netted without another key.
            beside = h.Wind > 0 && Fight.Nettable(h.Feet) && Fight.LineOut < Fight.Least(soft) + 0.35f ? beside + dt : 0;
            if (close || beside > 0.5f || h.Net && Fight.Nettable(h.Feet)) Land();
            else if (h.Net) Say(What.Missed, !Fight.Tired ? "It is still too strong for the net." : "Bring it closer to the net.");
        }

        /// <summary>A friend holds a net under the fish. True if it is in.</summary>
        public bool Helped(Vector3 friend) { if (Doing != Doing.Fighting || !Fight.NettedBy(friend)) return false; Land(); return true; }

        void Land()
        {
            InHand = new Catch { Kind = Fight.Kind.Id, Weight = Fight.Weight, Length = Fight.Kind.Length(Fight.Weight), Hours = Hours, Bait = Offer, Depth = Way == Way.Float ? Math.Min(Rig.Depth, Lake.Depth(CastTo.X, CastTo.Z)) : sunk, X = CastTo.X, Z = CastTo.Z };
            Doing = Doing.Landed; Say(What.Landed, null, Fight.At, Fight.Weight);
        }

        /// <summary>What the last loss took along, for the angler to replace.</summary>
        public bool LostHook { get => lost[(int)Way]; set => lost[(int)Way] = value; } public bool LostFloat { get => lost[3 + (int)Way]; set => lost[3 + (int)Way] = value; }
        readonly bool[] lost = new bool[6];

        void Lose()
        {
            var f = Fight; string text; if (From != null && From.Old) World.Do(new Deed { What = Deed.Kind.Back, Shoal = Shoals.All.IndexOf(From), A = f.Weight }); LastLoss = Loss.Of(f, Rod, Reel, Rig.Leader, Barb, Hours); bool spin = Way == Way.Spin; 
            // Whatever gives way, a lost fish costs a hook and a leader at most, or the lure: the main line parts at the knot above the leader, where it is weakest.
            switch (f.Over)
            {
                case Fight.End.ThrewHook: text = "The line went slack and it shook the hook out."; break;
                case Fight.End.ToreOut: text = $"The hook tore out. {(f.Kind.Lips < 2 ? "This kind has a thin mouth." : "The pull was too hard for its mouth.")}"; break;
                case Fight.End.Spooled: text = $"It took all the line, and then the leader broke{(spin ? ", and the lure is gone" : "")}."; LostHook = true; break;
                default:
                    switch (f.BrokePart)
                    {
                        case Part.Leader: text = spin ? "The leader broke, and the lure is gone." : "The leader broke."; LostHook = true; break;
                        case Part.Hook: text = spin ? "The hook of the lure bent open. It is spoiled." : "The hook bent open."; LostHook = true; break;
                        case Part.Line: text = $"The main line broke at the knot{(spin ? ", and the lure is gone" : "")}."; LostHook = true; break;
                        case Part.Reel: text = "The reel's gears broke."; Reel.Broken = true; break;
                        default: text = "The rod broke."; Rod.Broken = true; break;
                    }
                    break;
            }
            Say(f.Over == Fight.End.Broke || f.Over == Fight.End.Spooled ? What.Broke : What.Lost, text, f.At, f.Weight);
            Fight = null; Doing = Doing.Ready; Dip = 0; dip = 0;
        }

        /// <summary>
        /// What a watchful angler would notice about a quiet float. It names the largest of the reasons, never the numbers.
        /// </summary>
        public string Clue()
        {
            if (Way == Way.Spin) return LureClue();
            var here = new Vector2(Float.X, Float.Z); float bed = Lake.Depth(here); bool low = Way == Way.Bottom;
            if (!Baited) return "The bait is probably gone. Wind in and look at the hook.";
            Shoal best = null; float most = 0;
            foreach (var s in Shoals.All)
            {
                float v = M.Bell(Vector2.Distance(s.At, here), 0, 6) * (0.2f + s.Keen);
                if (v > most) { most = v; best = s; }
            }
            if (best == null || most < 0.03f) return bed < 1 ? "Nothing moves here. The water may be too shallow at this hour." : "No sign of fish near the hook. Another place, or some groundbait, might help.";
            if (best.Alarm > 0.4f) return "The fish here have been frightened. Give them a few minutes.";
            if (Finds(best) < 0.3f)
            {
                float off = best.Depth - sunk; if (low) return "The fish here swim well above the bottom. A float would bring the bait to them.";
                if (off < 0) return best.Depth < 1 ? "There are rings on the surface. Fish are feeding high up." : "Small bubbles and a shadow well above the hook. The bait hangs too deep.";
                return best.Kind.Layer == Layer.Bottom ? "Bubbles rise from the bottom. The fish are down there, below the bait." : "Something turned deep down, below the bait.";
            }
            if (Shoals.Now(Hours) is Rise now && now.Feeds(best.Kind) && Array.IndexOf(now.Like, (Bait)Offer) < 0) return $"{now.Name}. The fish here have eyes for little else.";
            if (best.Kind.Likes[Offer] < 0.3f) return "Fish come close and turn away. They want another bait.";
            float mouth = best.Kind.MouthMm(best.Fish.Count > 0 ? best.Fish[0] : best.Kind.Usual);
            if (Math.Max(Shop.BaitSize[Offer] * 0.8f, Barb.Gape) / mouth > 0.95f) return $"The {(low ? "tip" : "float")} trembles now and then. The fish here have small mouths.";
            if (Rig.Leader.Thick > 0.2f && best.Kind.Wary > 0.4f) return "A fish came close and shied away. The leader may be too easy to see.";
            return Hunger(best) ?? "There are fish here. Give them time.";
        }

        /// <summary>Why fish that are there do not feed, or nothing.</summary>
        string Hunger(Shoal best)
        {
            if (best.Keen < 0.25f)
            {
                float hour = (float)Sky.HourOfDay(Hours);
                return best.Kind.Light < -1.1f && hour > 8 && hour < 18 ? "There are fish here, but they are not feeding in this bright light." : best.Kind.Light > -0.8f && (hour > 21 || hour < 5) ? "There are fish here, but they are resting in the dark." : "There are fish here, but they are not hungry now.";
            }
            return null;
        }
    }
}
