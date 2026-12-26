using System;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// Fishing in water that moves. A float goes with the river, and the line behind it runs off the reel. But that line lies on water that is faster or slower than the water under the float: it
    /// makes a bow, and the bow drags the float off its way. Fish see that. The angler mends the line: lifts it and lays it down against the bow. A weight on the bed holds as long as it is heavy enough
    /// for the current, and else is swept round toward the bank; a lure on a tight line swings across the river by itself.
    /// </summary>
    public sealed partial class Trip
    {
        /// <summary>The line as it lies on the water: from the place where it comes down to the float.</summary>
        public const int Knots = 9; public readonly Vector2[] Bow = new Vector2[Knots];
        /// <summary>Metres a second by which the float, the weight or the bait goes other than the water around it, and how natural that looks to a fish, from 0 to 1.</summary>
        public float Drag; public float Natural => 0.1f + 0.9f * (float)Math.Exp(-(Drag * Drag) / (0.1f * 0.1f));
        /// <summary>Metres that the line lies beside the straight way to the float: above 0 downstream of it, below 0 upstream.</summary>
        public float Bowed; /* 1 where the line goes down the river faster than the float, and -1 where it stays behind */ float trend;
        /// <summary>Metres of the bow that pull at the float now. One that was laid against the current is loose, and does not pull until it has come round.</summary>
        public float Tugs => Math.Max(0, Bowed * trend);
        /* the weight lies still on the bed */ public bool Holds;
        /// <summary>The way in which the current has carried the rig in this moment. What looks at the bait swims along.</summary>
        Vector3 carried; float mended; bool hung;

        /// <summary>The line has just come down on the water, straight.</summary>
        void Lay(in Hands h) { var a = Lands(h); var b = new Vector2(Float.X, Float.Z); for (int i = 0; i < Knots; i++) Bow[i] = Vector2.Lerp(a, b, i / (Knots - 1f)); Drag = 0; Bowed = trend = 0; carried = default; mended = 0; hung = false; Holds = false; }

        /// <summary>Where the line comes down from the tip of the rod. The higher and the longer the rod, the more of it stays off the water.</summary>
        Vector2 Lands(in Hands h) { var tip = new Vector2(h.Tip.X, h.Tip.Z); var d = new Vector2(Float.X, Float.Z) - tip; float far = d.Length(); return far < 0.1f ? tip : tip + d / far * Math.Min(0.75f * far, 1.7f * Math.Max(0, h.Tip.Y)); }

        void Drift(float dt, in Hands h)
        {
            var w = Sky.At(Hours); bool low = Way == Way.Bottom; float bed = Lake.Depth(Float.X, Float.Z), set = low ? bed : Rig.Depth; var from = Hook; var was = new Vector2(Float.X, Float.Z); mended = Math.Max(0, mended - dt);
            HookRests = low || Rig.Depth > bed; rush = h.Wind > 0 ? Math.Min(1, rush + dt / 1.4f) : 0;
            if (h.Wind > 0) { LineOut = Math.Max(1, LineOut - Reel.Speed * 2.1f * h.Wind * (1 + 3 * rush * rush) * dt); Fight.WearByTurning(Reel, h.Wind * dt); }
            Vector2 water; if (low) { water = Lake.Flow(Float.X, Float.Z, bed - 0.05f); Sweep(dt, h, water); } else { water = Rides(bed); Trot(dt, h, w, water); }

            // The banks and the stones at the edge hold it back, and it slides along them.
            var at = new Vector2(Float.X, Float.Z); for (int i = 0; i < 4 && Lake.FromShore(at.X, at.Y) > -0.35f; i++) at += Lake.Inward(at.X, at.Y) * (0.1f + Lake.FromShore(at.X, at.Y) + 0.35f); Float = new Vector3(at.X, 0, at.Y); Bow[Knots - 1] = at;
            var moved = (at - was) / Math.Max(1e-4f, dt); float off = low ? (Holds ? 0 : 0.5f * (moved - water).Length()) : (moved - water).Length(); Drag += (Math.Min(3, off) - Drag) * Math.Min(1, dt * 1.6f);

            float far = Vector2.Distance(at, new Vector2(h.Tip.X, h.Tip.Z)); if (h.Wind > 0 && (far < 1 || LineOut < Math.Abs(h.Tip.Y) + 0.5f) || Vector3.Distance(Float, h.Tip) < 2.05f || Math.Abs(at.X) > River.End + 14 || Lake.Depth(at) < 0.1f) { carried = default; BackIn(); return; }
            float target = Math.Max(0.02f, Math.Min(set, bed - 0.02f)); if (sunk < target && (h.Wind <= 0 || hung)) sunk = Math.Min(target, sunk + (low ? 1.3f : 0.2f + 0.055f * Rig.Float.Shot) * dt); else if (sunk > target) sunk = target;
            // Once down it stays fishing, over deeper and shallower water, until it is wound in.
            if (!hung && Math.Abs(sunk - target) < 0.02f) { hung = true; Quiet = 0; Say(What.Settled, null, Float); if (low && Filled && Rig.Sinker.Feeds) { Filled = false; World.Do(new Deed { What = Deed.Kind.Feed, Shoal = -1, At = at, A = 0.25f + Rig.Sinker.Grams * 0.002f }); } }
            if (h.Wind > 0.05f && rush > 0.35f && settled) Leave(0.5f); settled = hung && (h.Wind <= 0.05f || rush <= 0.35f); Hook = new Vector3(at.X, -sunk, at.Y); carried = settled ? Hook - from : default;
            float flat = low ? 0 : !hung ? M.Clamp01(1 - sunk / Math.Max(0.4f, target * 0.8f)) : M.Smooth(0.12f, 0.35f, Rig.Depth - bed); tilt += (flat - tilt) * Math.Min(1, dt * 4); Tilt = tilt;

            float pulled = 0; if (settled && Baited) { Quiet += dt; Invite(dt, w, bed); if ((scent -= dt) < 0) { scent = r.Range(14, 24); if (Holds || moved.Length() < 0.12f) World.Do(new Deed { What = Deed.Kind.Smell, Shoal = -1, At = at, A = Rig.Bait }); } }
            for (int i = Visitors.Count - 1; i >= 0; i--) pulled = Math.Max(pulled, Visit(Visitors[i], dt)); dip += (pulled - dip) * Math.Min(1, dt * 14); Dip = dip;
            if (h.Strike) StrikeNow(h);
        }

        /// <summary>The water that carries the float: mostly that at the surface, a little of that around the shot below.</summary>
        Vector2 Rides(float bed) => (0.85f * Lake.Flow(Float.X, Float.Z, 0) + 0.15f * Lake.Flow(Float.X, Float.Z, Math.Min(sunk, bed))) * (HookRests && hung ? 0.55f : 1);

        /// <summary>Metres of line a second that a reel gives when it is only just asked to: a fixed spool sheds it in jerks, a centre-pin turns by itself.</summary>
        float Yields => Reel.Kind.Free ? 0.97f : 0.9f;

        void Trot(float dt, in Hands h, in Weather w, Vector2 water)
        {
            var blow = new Vector2((float)Math.Cos(w.WindAngle), (float)Math.Sin(w.WindAngle)) * (w.Wind * 0.012f); int n = Knots - 1; Bow[0] = Lands(h);
            for (int i = 1; i < n; i++) Bow[i] += (Lake.Flow(Bow[i].X, Bow[i].Y, 0) + blow) * dt; Bow[n] += (water + blow * 0.5f) * dt;
            float air = Vector3.Distance(h.Tip, new Vector3(Bow[0].X, 0, Bow[0].Y)), path = air; for (int i = 0; i < n; i++) path += Vector2.Distance(Bow[i], Bow[i + 1]);
            // The river asks for line. The reel gives most of it, and the rest is taken from the float.
            if (path > LineOut && h.Wind <= 0) { float most = Math.Max(5, Reel.LineLeft - 8); if (SetClip > 0) most = Math.Min(most, SetClip); LineOut = Math.Min(most, LineOut + (path - LineOut) * Yields); }
            // What hangs loose the hand on the reel takes up, but not the bow that lies on the water.
            else if (path < LineOut) LineOut -= Math.Min(LineOut - path, 0.8f * dt);
            if (h.Mend && mended <= 0) Mend(h);
            float link = Math.Max(0.02f, (LineOut - air) / n), heavy = 1 / (1 + 0.6f * Rig.Float.Shot); for (int turn = 0; turn < 10; turn++) for (int k = 0; k < n; k++)
            {
                int i = turn % 2 == 0 ? k : n - 1 - k; var d = Bow[i + 1] - Bow[i]; float far = d.Length(); if (far <= link) continue; float a = i == 0 ? 0 : 1, b = i + 1 == n ? heavy : 1; d *= (far - link) / far / (a + b); Bow[i] += d * a; Bow[i + 1] -= d * b;
            }
            // The bow is a sail in the current: the further it lies out, the harder it pulls the float after it. A thin line pulls less, and a reel that turns by itself gives way to it.
            float sail = Math.Max(0, Tugs - 0.35f); if (sail > 0) { var after = Bow[n - 1] - Bow[n]; if (after.LengthSquared() > 1e-4f) Bow[n] += Vector2.Normalize(after) * (Math.Min(0.6f, 0.3f * sail * (Lake.Flow((Bow[0].X + Bow[n].X) / 2, (Bow[0].Y + Bow[n].Y) / 2, 0).Length() / 0.7f) * (0.5f + 2.5f * Reel.Line.Thick) * (Reel.Kind.Free ? 0.6f : 1) * (float)Math.Pow(8 / (float)Math.Max(2, Rig.Float.Shot), 0.3)) * dt); }
            Float.X = Bow[n].X; Float.Z = Bow[n].Y; Bowed = Bows(out var down); var lies = Vector2.Zero; for (int i = 1; i < n; i++) lies += Lake.Flow(Bow[i].X, Bow[i].Y, 0) / (n - 1); trend = M.Clamp(Vector2.Dot(lies - water, down) / 0.08f, -1, 1);
        }

        /// <summary>How far the middle of the line lies downstream of the straight way to the float, and which way that is.</summary>
        float Bows(out Vector2 down)
        {
            int n = Knots - 1; var mid = (Bow[0] + Bow[n]) / 2; down = River.Along(mid.X); float sum = 0; for (int i = 1; i < n; i++) sum += Vector2.Dot(Bow[i] - Vector2.Lerp(Bow[0], Bow[n], i / (float)n), down); return sum / (n - 1);
        }

        /// <summary>The rod lifts the line and throws it in an arc against its bow, and a little beyond, so that it lasts. A long rod lays it further.</summary>
        void Mend(in Hands h)
        {
            mended = 0.9f; int n = Knots - 1; float bow = Bows(out var down), far = Vector2.Distance(Bow[0], Bow[n]); if (far < 1.5f) return; float over = Math.Min(0.24f * far, 0.55f * Rod.Kind.Length) * (trend == 0 ? bow >= -0.05f ? -1 : 1 : trend > 0 ? -1 : 1);
            var across = Vector2.Normalize(Bow[n] - Bow[0]); var side = down - across * Vector2.Dot(down, across); if (side.Length() > 0.3f) down = Vector2.Normalize(side); float air = Vector3.Distance(h.Tip, new Vector3(Bow[0].X, 0, Bow[0].Y)), path = air;
            for (int i = 1; i < n; i++) Bow[i] = Vector2.Lerp(Bow[0], Bow[n], i / (float)n) + down * (over * (float)Math.Sin(Math.PI * Math.Pow(i / (double)n, 0.9))); for (int i = 0; i < n; i++) path += Vector2.Distance(Bow[i], Bow[i + 1]); LineOut = Math.Min(Math.Max(5, Reel.LineLeft - 8), path); Mended?.Invoke();
        }
        /// <summary>Somebody wants to hear and see it.</summary>
        public Action Mended;

        /// <summary>Grams of lead that lie still in a current: the push on the weight itself, and that on the line, which grows with its thickness and with how much of it is out.</summary>
        public static float Needs(float speed, float thick, float lineOut) { float v = speed * speed; return 95 * v * (0.35f + 2.2f * thick * (0.4f + lineOut / 30)); }

        void Sweep(float dt, in Hands h, Vector2 water)
        {
            // It rolls the slower the nearer its weight comes to what would hold.
            float speed = water.Length(), need = Needs(speed / 0.5f, Reel.Line.Thick, LineOut), grams = Rig.Sinker.Grams; Holds = grams >= need && sunk > 0; float goes = Holds ? 0 : 1 - (float)Math.Sqrt(grams / need); var at = new Vector2(Float.X, Float.Z) + water * (goes * dt);
            var tip = new Vector2(h.Tip.X, h.Tip.Z); var d = tip - at; float flat = d.Length(), most = (float)Math.Sqrt(Math.Max(0.25f, LineOut * LineOut - h.Tip.Y * h.Tip.Y)); if (flat > most) { at += d / flat * Math.Min(flat - most, (2.5f + 4 * rush) * dt); if (h.Wind > 0) Holds = false; } else if (most - flat > 0.4f && h.Wind <= 0 && LineOut > 2) LineOut -= Math.Min(most - flat - 0.4f, 0.8f * dt);
            Float.X = at.X; Float.Z = at.Y; for (int i = 0; i < Knots; i++) Bow[i] = Vector2.Lerp(tip, at, i / (Knots - 1f)); Bowed = 0;
        }

        /// <summary>A lure in the river: carried along on a loose line, and on a tight one swung across toward the bank below the angler. Its own speed is the one through the water.</summary>
        void Swing(float dt, in Hands h, Vector3 to, float far, float flat)
        {
            var at = new Vector2(Float.X, Float.Z); var was = at; var from = Hook; var water = Lake.Flow(at.X, at.Y, sunk); at += water * dt; var tip = new Vector2(h.Tip.X, h.Tip.Z); var d = tip - at; float now = d.Length(), most = (float)Math.Sqrt(Math.Max(0.25f, LineOut * LineOut - (h.Tip.Y + sunk) * (h.Tip.Y + sunk)));
            // The bow in the line pulls it along, so that it goes across faster than the water alone would push it.
            if (now > most && now > 0.01f) { var line = d / now; var half = (at + tip) / 2; var sail = 0.5f * (water + Lake.Flow(half.X, half.Y, 0)); var slides = sail - line * Vector2.Dot(sail, line); at += line * Math.Min(now - most, 3.6f * dt) + slides * (0.55f * dt); } else if (h.Wind <= 0 && most - now > 0.5f) LineOut -= Math.Min(most - now - 0.5f, 0.6f * dt);
            // In the slack at the bank it hangs and waits.
            for (int i = 0; i < 4 && Lake.FromShore(at.X, at.Y) > -0.5f; i++) at += Lake.Inward(at.X, at.Y) * (0.1f + Lake.FromShore(at.X, at.Y) + 0.5f);
            Float = new Vector3(at.X, 0, at.Y); float through = ((at - was) / Math.Max(1e-4f, dt) - water).Length(); Speed += (Math.Min(3, through) - Speed) * Math.Min(1, dt * 4); carried = Vector3.Zero; if (Math.Abs(at.X) > River.End + 14) LineOut = 0; Drag = 0;
        }

        /// <summary>In a river fish are met as the bait goes by, and all depths change on its way. What counts is how high above the bed it is, or for those near the top how deep.</summary>
        float Passes(Shoal s)
        {
            float bed = Lake.Depth(Hook.X, Hook.Z), theirs = Math.Max(0.3f, Lake.Depth(s.At)), off = s.Kind.Layer == Layer.Bottom || s.Depth > 0.6f * theirs ? Math.Max(0, bed - sunk) - Math.Max(0, theirs - s.Depth) : sunk - s.Depth; return 0.85f * M.Bell(off, 0, 0.45f) + 0.15f * M.Bell(off, 0, 1.2f);
        }
    }
}
