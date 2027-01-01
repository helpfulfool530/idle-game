using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// Spinning: a lure that has to be kept alive with the reel and the rod. A fish that sees it swims after it, and takes it, or turns away.
    /// How deep a lure runs follows from how long it was left to sink and how fast it is wound in.
    /// </summary>
    public sealed partial class Trip
    {
        /// <summary>Metres a second at which the lure moves through the water, how alive it looks (from 0 to 1), and whether it drags weed along.</summary>
        public float Speed, Life; public bool Fouled;
        /// <summary>A fish is behind the lure.</summary>
        public bool Followed => Way == Way.Spin && Doing == Doing.Waiting && Visitors.Exists(v => v.Now == Visitor.Step.Looking);
        float stir, ran, paced = 0.5f, deep = 1;

        void Swim(float dt, in Hands h)
        {
            var lure = Rig.Lure; float bed = Lake.Depth(Hook.X, Hook.Z), pulled = 0;
            if (h.Wind > 0) { LineOut = Math.Max(1, LineOut - Reel.Speed * 2.1f * h.Wind * dt); Fight.WearByTurning(Reel, h.Wind * dt); }
            float was = Speed; var to = h.Tip - Hook; float far = to.Length(); to.Y = 0; float flat = to.Length(); if (Lake.Runs) Swing(dt, h, to, far, flat); else {
            if (far > LineOut && flat > 0.01f) { float move = Math.Min(far - LineOut, 3.2f * dt); Float += to / flat * move; pulled = move / dt; }
            // A quick start or stop catches the eye for a second or two.
            Speed += (pulled - Speed) * Math.Min(1, dt * 4); } stir = M.Clamp01(stir + Math.Abs(Speed - was) * 0.9f - stir * dt / 1.8f);
            Life = Fouled ? 0 : M.Clamp01((Speed > 0.08f ? lure.Swims * M.Bell(Speed, lure.Pace, lure.Pace * 0.42f) : 0) + lure.Jerks * stir);
            if (lure.Dive > 0) sunk += (lure.Dive * M.Clamp01(Speed / lure.Pace) - sunk) * (Speed > 0.15f ? 0.9f : 0.3f) * dt; else if (lure.Sink > 0) sunk += (lure.Sink - lure.Lift * Speed) * dt; else sunk = 0.02f;
            HookRests = sunk >= bed - 0.04f; sunk = M.Clamp(Math.Min(sunk, (Afloat ? 1.2f : 0.45f) * flat), 0.02f, Math.Max(0.03f, bed - 0.03f)); Float.Y = 0; if (sunk < 0.5f) Boat?.Aside(ref Float); Hook = new Vector3(Float.X, -sunk, Float.Z);
            if (flat < 1.2f || LineOut < Math.Abs(h.Tip.Y) + 0.6f || !Lake.Runs && Lake.FromShore(Float.X, Float.Z) > -0.3f) { BackIn(); return; }
            if (!Fouled && Speed > 0.1f && bed - sunk < 0.45f && lure.Sink > 0 && Lake.Weed(Hook.X, Hook.Z) > 0.5f && r.Chance(0.06f, dt)) { Fouled = true; Say(What.Weed, "Weed hangs on the lure. Wind it in to clean it.", Float); }

            float tau = Math.Min(1, dt / 12); ran += (Life - ran) * tau; if (h.Wind > 0) paced += (Speed - paced) * tau; deep += (sunk - deep) * tau; Quiet += dt;
            Chase(dt); float dip = 0; for (int i = Visitors.Count - 1; i >= 0; i--) { dip = Math.Max(dip, Hunt(Visitors[i], dt, h)); if (Doing != Doing.Waiting) return; } Dip = dip;
            if (h.Strike) StrikeNow(h);
        }

        /// <summary>How well a lure's depth suits hunters, from 0 to 1. They come up for it more readily than they go down.</summary>
        public float Sees(Shoal s) { float off = s.Depth - sunk; return M.Bell(off, 0, off > 0 ? 1.9f : 1); }

        /// <summary>Hunters near the lure notice it, the sooner the more alive it looks.</summary>
        void Chase(float dt)
        {
            if (Visitors.Count >= 2 || Life < 0.1f) return; float alive = Rig.Lure.True; var here = new Vector2(Hook.X, Hook.Z); var w = Sky.At(Hours);
            foreach (var s in Shoals.All)
            {
                float far = Vector2.Distance(s.At, here); if (far > 14 || s.Fish.Count == 0) continue;
                // The larger ones push ahead, and most of all where something looks like food and not like iron.
                int i = OneOf(s); for (int k = 0; k < (alive > 0 ? 5 : 2); k++) { int other = r.Pick(s.Fish.Count); if (s.Fish[other] > s.Fish[i]) i = other; }
                float rate = 0.55f * Shy(s) * (float)Math.Pow(s.Fish.Count, 0.4) * s.Keen * (1 - s.Alarm) * M.Bell(far, 0, 5) * Sees(s) * Tempts(s.Kind, s.Fish[i], s) * Life * (1 + alive);
                if (s.Old) rate *= 0.5f * Core.Shoals.Willing(s, Hours, w);
                if (!r.Chance(rate, dt)) continue;
                float a = r.Range(0, 6.283f); var at = Hook + new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)) * r.Range(2, 3.5f); at.Y = M.Clamp(-(s.Depth + sunk) / 2, -Lake.Depth(at.X, at.Z) + 0.05f, -0.1f);
                Visitors.Add(new Visitor { Kind = s.Kind, From = s, Index = i, Weight = s.Fish[i], At = at, Now = Visitor.Step.Coming, Left = 5, Side = a }); return;
            }
        }

        /// <summary>Moves one hunter on. Returns how far it pulls the tip of the rod, in metres.</summary>
        float Hunt(Visitor v, float dt, in Hands h)
        {
            if (carried != Vector3.Zero && v.Now != Visitor.Step.Leaving) v.At += carried; var to = Hook - v.At; float far = to.Length(), nose = v.Kind.Length(v.Weight) * 0.005f; v.Left -= dt; v.Swim += dt; if (far > 0.05f && v.Now != Visitor.Step.Leaving) v.Heading = Vector3.Normalize(Vector3.Lerp(v.Heading, to / far, Math.Min(1, dt * 6)));
            switch (v.Now)
            {
                case Visitor.Step.Coming:
                    v.At += (far > 0.01f ? to / far : v.Heading) * Math.Min(far, (Speed + 1.3f) * dt); if (far < nose + 0.45f) { v.Now = Visitor.Step.Looking; v.Left = r.Range(1, 3); Quiet = 0; } else if (v.Left < 0) Leave(v); return 0;
                case Visitor.Step.Looking:
                    // Right behind the lure. A change of its pace is often what decides it.
                    float gap = far - nose - 0.22f; v.At += v.Heading * M.Clamp(gap * 5, 0, 2.6f) * dt; bool near = Vector3.Distance(Hook, h.Feet) < 4.5f; float likes = Tempts(v.Kind, v.Weight, v.From);
                    if (Life > 0.12f && r.Chance(((v.From.Old ? 0.05f : 0.25f) + 0.9f * likes) * (0.35f * Life + 1.3f * stir) * (near ? 0.5f : 1), dt)) { v.Now = Visitor.Step.Holding; v.Swim = 0; v.Left = r.Range(0.7f, 1.5f); Say(What.Taken, null, Float, v.Weight); return 0.1f; }
                    if (v.Left < 0 || Life < 0.05f || near && r.Chance(0.8f, dt)) { Leave(v); Alarm(v.From, 0.25f * v.Kind.Wary); Say(What.Turned, null, v.At, v.Weight); }
                    return 0;
                case Visitor.Step.Holding:
                    v.At = Hook; if (v.Left < 0) { Leave(v); Say(What.Missed, "It spat the lure out. Strike sooner, or keep winding when it bites.", Float, v.Weight); return 0; }
                    // On a tight line that keeps coming in, many hook themselves.
                    if (h.Wind > 0 && LineOut <= Vector3.Distance(h.Tip, Hook) + 0.05f && r.Chance(1.1f, dt)) { Set(v, h); return 0; }
                    return 0.12f + 0.3f * M.Clamp01(v.Weight);
                default:
                    v.At += v.Heading * 1.1f * dt; if (v.Left < 0) Visitors.Remove(v); return 0;
            }
        }

        /// <summary>What a watchful angler would say of a lure that nothing takes.</summary>
        string LureClue()
        {
            var lure = Rig.Lure; if (Fouled) return "The lure drags weed along. Wind it in to clean it.";
            if (ran < 0.3f)
            {
                if (lure.Jerks > lure.Swims) return "This lure lives from stops and jerks. Wind a little, let it fall, lift the rod, and again.";
                return paced > lure.Pace * 1.45f ? "It comes in so fast that it hardly turns. Wind more slowly." : paced < lure.Pace * 0.6f ? "It comes in so slowly that it hangs like dead. Wind a little faster." : "It hardly moves. Keep the line tight and wind steadily.";
            }
            var here = new Vector2(Float.X, Float.Z); Shoal best = null; float most = 0; foreach (var s in Shoals.All) { float all = 0; for (int i = Shop.Naturals; i < Shop.Olders; i++) all = Math.Max(all, s.Kind.Likes[i]); float v = M.Bell(Vector2.Distance(s.At, here), 0, 7) * (0.2f + s.Keen) * all; if (v > most) { most = v; best = s; } }
            if (best == null || most < 0.04f) return "Nothing that hunts seems to be near. Try along plants, by drowned trees, or where the bottom falls away.";
            if (best.Alarm > 0.4f) return "The fish here have been frightened. Cast somewhere else for a while."; float off = best.Depth - deep;
            if (off > 1.8f) return "Something moved deep below the lure. Let it sink longer before winding."; if (off < -1.2f) return "The fish are above the lure. Start winding sooner after the cast.";
            if (best.Kind.Likes[Offer] < 0.3f) return "Something follows, and turns away. Another lure might please it better."; return Hunger(best) ?? "There are hunters here. Now and then stop winding for a moment while something follows.";
        }
    }
}
