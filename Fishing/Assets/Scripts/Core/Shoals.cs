using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>A group of one kind that swims together, or a lone fish.</summary>
    public sealed class Shoal
    {
        public Species Kind;
        /// <summary>Kilograms of every fish in it.</summary>
        public readonly List<float> Fish = new List<float>();
        public Vector2 At, Goal;
        /// <summary>Metres below the surface.</summary>
        public float Depth;
        /// <summary>How keen it is to feed, from 0 to about 1, and how frightened, from 0 to 1.</summary>
        public float Keen, Alarm;
        /// <summary>How full it is, from 0 to 1.</summary>
        public float Fed;
        internal float Rest;
    }

    /// <summary>A ball of groundbait on the lake bed.</summary>
    public sealed class Feed
    {
        public Vector2 At;
        public float Left;
    }

    /// <summary>
    /// All the fish of the lake. They are always somewhere, whether or not anybody is fishing: each shoal looks for water
    /// of the right depth, warmth, light and cover, and swims there in real time.
    /// </summary>
    public sealed class Shoals
    {
        public readonly List<Shoal> All = new List<Shoal>();
        public readonly List<Feed> Feeds = new List<Feed>();
        readonly Rand r;
        readonly Sky sky;
        int next;

        public Shoals(int seed, Sky sky)
        {
            r = new Rand((ulong)seed + 11); this.sky = sky;
            foreach (var kind in Species.All)
                for (int i = 0; i < kind.Shoals; i++)
                {
                    var s = new Shoal { Kind = kind };
                    int n = kind.ShoalMin + r.Pick(kind.ShoalMax - kind.ShoalMin + 1);
                    // Fish of a shoal are of a size.
                    float size = kind.RandomWeight(r);
                    for (int f = 0; f < n; f++) s.Fish.Add(M.Clamp(size * (float)Math.Exp(r.Normal() * 0.22f), kind.Usual * 0.1f, kind.Largest));
                    s.At = s.Goal = RandomWater();
                    All.Add(s);
                }
        }

        Vector2 RandomWater()
        {
            float a = r.Range(0, 6.2832f);
            return Lake.ShorePoint(a) * (0.97f * (float)Math.Sqrt(r.Next()));
        }

        /// <summary>A place beside wood in the water, not too far away.</summary>
        Vector2 Beside(Vector2 from)
        {
            int i = r.Pick(Lake.Snags.Length + 3);
            var p = i < Lake.Snags.Length ? new Vector2(Lake.Snags[i].X, Lake.Snags[i].Z) : Lake.DockStart + Lake.DockDir * (Lake.DockLength + 2);
            return Vector2.Distance(p, from) < 90 ? p + new Vector2(r.Normal(), r.Normal()) * 3 : RandomWater();
        }

        /// <summary>Lets the shoals find their places for a moment of the day, as when a trip begins or time is skipped.</summary>
        public void Settle(double hours)
        {
            var w = sky.At(hours);
            foreach (var s in All)
            {
                Choose(s, hours, w, 40);
                s.At = s.Goal; s.Alarm = 0; s.Fed = r.Range(0, 0.4f);
                Feel(s, hours, w);
            }
        }

        /// <summary>Whether a kind likes a depth of water at a place: temperature and light, from 0 to 1.</summary>
        public float Comfort(Species k, float bed, float depth, double hours, in Weather w, float light)
        {
            float warm = M.Bell(sky.Water(hours, bed, depth, w), k.Temp, k.TempWidth);
            float dim = (float)Math.Log10(Math.Max(1e-6f, light * Sky.Dim(depth)));
            return warm * (0.12f + 0.88f * M.Bell(dim, k.Light, k.LightWidth));
        }

        /// <summary>The depth at which a kind swims over a bed: the bottom, the top, or where the water in between suits it best.</summary>
        public float SwimDepth(Species k, float bed, double hours, in Weather w, float light)
        {
            if (k.Layer == Layer.Bottom) return Math.Max(0.1f, bed - 0.06f);
            float best = 0, at = 0.3f, deepest = k.Layer == Layer.Top ? Math.Min(1.6f, bed) : bed;
            for (int i = 0; i < 7; i++)
            {
                float d = Math.Max(0.2f, 0.25f + (deepest - 0.45f) * i / 6);
                float c = Comfort(k, bed, d, hours, w, light);
                if (c > best) { best = c; at = d; }
            }
            return at;
        }

        float Worth(Species k, Vector2 p, double hours, in Weather w, float light)
        {
            float bed = Lake.Depth(p);
            if (bed < 0.35f) return 0;
            float fits = M.Within(bed, k.Shallow, k.Deep, 0.8f);
            float cover = 1 + k.Plants * (Lake.Weed(p.X, p.Y) * 1.6f - (k.Plants > 0 ? 0.35f : 0));
            cover += (0.5f + 0.5f * k.Plants) * Lake.Shelter(p);
            float worth = fits * Math.Max(0.05f, cover) * (0.15f + Comfort(k, bed, SwimDepth(k, bed, hours, w, light), hours, w, light));
            foreach (var f in Feeds) worth *= 1 + 5 * f.Left * TasteForFeed(k) * M.Bell(Vector2.Distance(p, f.At), 0, 5);
            return worth;
        }

        /// <summary>Crumb, corn and chopped worm draw some kinds more than others.</summary>
        public static float TasteForFeed(Species k) =>
            Math.Min(1, 0.5f * k.Likes[(int)Bait.Bread] + 0.4f * k.Likes[(int)Bait.Corn] + 0.35f * k.Likes[(int)Bait.RedWorm]);

        void Choose(Shoal s, double hours, in Weather w, int tries)
        {
            float light = sky.Light(hours, w), best = -1;
            // The nearest feed is always worth a thought to those who can smell it.
            Vector2 smelled = Feeds.Count > 0 ? Feeds[r.Pick(Feeds.Count)].At : s.At;
            bool smells = Feeds.Count > 0 && Vector2.Distance(smelled, s.At) < 45;
            for (int i = 0; i < tries; i++)
            {
                Vector2 p = i == 0 ? s.At : i == 1 && smells ? smelled + new Vector2(r.Normal(), r.Normal()) * 1.5f : tries > 20 || i % 4 == 0 ? RandomWater() : i % 4 == 1 ? Beside(s.At) : s.At + new Vector2(r.Normal(), r.Normal()) * 18;
                if (Lake.FromShore(p.X, p.Y) > -1) continue;
                float v = Worth(s.Kind, p, hours, w, light) * r.Range(0.7f, 1.15f);
                if (v > best) { best = v; s.Goal = p; }
            }
            s.Rest = r.Range(30, 110);
        }

        void Feel(Shoal s, double hours, in Weather w)
        {
            float bed = Lake.Depth(s.At), light = sky.Light(hours, w);
            s.Depth = SwimDepth(s.Kind, Math.Max(0.35f, bed), hours, w, light);
            float mood = 1 + 0.03f * M.Clamp(-w.Trend * 3, -5, 5);
            s.Keen = Comfort(s.Kind, bed, s.Depth, hours, w, light) * mood * (1 - 0.8f * s.Fed);
        }

        /// <summary>Moves everything on by real seconds.</summary>
        public void Step(double hours, float dt)
        {
            var w = sky.At(hours);
            for (int i = Feeds.Count - 1; i >= 0; i--) if ((Feeds[i].Left -= dt / 900) <= 0) Feeds.RemoveAt(i);
            foreach (var s in All)
            {
                s.Alarm = Math.Max(0, s.Alarm - dt / 90);
                s.Fed = Math.Max(0, s.Fed - dt / 1200);
                var to = s.Goal - s.At; float far = to.Length();
                float speed = Pace(s);
                if (far > 0.4f)
                {
                    var step = s.At + to / far * Math.Min(far, speed * dt);
                    // Fish follow the shore around a headland instead of crossing it.
                    if (Lake.FromShore(step.X, step.Y) > -0.8f) step *= 0.97f;
                    s.At = step;
                }
                else s.Rest -= dt;
                if (s.Rest <= 0) Choose(s, hours, w, 9);
            }
            // The slow part takes turns.
            for (int i = 0; i < 6; i++) Feel(All[next = (next + 1) % All.Count], hours, w);
        }

        static float Pace(Shoal s) => (0.22f + 0.05f * s.Kind.Power * (float)Math.Pow(s.Fish.Count > 0 ? s.Fish[0] : 1, 0.2)) * (1 + 2 * s.Alarm);

        /// <summary>Only lets the shoals swim on to where they are going. A guest's lake does this between the host's messages.</summary>
        public void Drift(float dt)
        {
            for (int i = Feeds.Count - 1; i >= 0; i--) if ((Feeds[i].Left -= dt / 900) <= 0) Feeds.RemoveAt(i);
            foreach (var s in All) { s.Alarm = Math.Max(0, s.Alarm - dt / 90); var to = s.Goal - s.At; float far = to.Length(); if (far > 0.4f) s.At += to / far * Math.Min(far, Pace(s) * dt); }
        }

        /// <summary>
        /// The scent of a bait spreads. One shoal from farther off that likes it, and would feel at home there, swims over.
        /// So a good place is worth waiting at, and a wrong bait or a wrong place still calls nobody.
        /// </summary>
        public void Call(Vector2 at, int bait, double hours)
        {
            var w = sky.At(hours); float light = sky.Light(hours, w), most = 0.06f; Shoal come = null; if (bait < 0) return;
            foreach (var s in All)
            {
                float far = Vector2.Distance(s.At, at); if (s.Fish.Count == 0 || s.Alarm > 0.4f || bait >= s.Kind.Likes.Length) continue;
                if (far < 5 || Vector2.Distance(s.Goal, at) < 4) { if (s.Keen * s.Kind.Likes[bait] > 0.3f) { s.Rest = Math.Max(s.Rest, 20); return; } continue; }
                if (far > 60) continue; float home = Math.Min(1, Worth(s.Kind, at, hours, w, light)), v = home * s.Kind.Likes[bait] * (1 - 0.6f * s.Fed) * M.Bell(far, 0, 30) * r.Range(0.4f, 1);
                if (v > most) { most = v; come = s; }
            }
            if (come == null) return; come.Goal = at + new Vector2(r.Normal(), r.Normal()) * 1.6f; come.Rest = r.Range(50, 110);
            if (Lake.FromShore(come.Goal.X, come.Goal.Y) > -1) come.Goal = at;
        }

        public void Scare(Vector2 at, float radius, float how)
        {
            foreach (var s in All)
            {
                float near = 1 - Vector2.Distance(s.At, at) / radius;
                if (near <= 0) continue;
                s.Alarm = M.Clamp01(s.Alarm + how * near * (0.3f + s.Kind.Wary));
                if (s.Alarm > 0.6f) { s.Goal = s.At + Vector2.Normalize(s.At - at + new Vector2(0.01f, 0)) * 14; s.Rest = 30; }
            }
        }

        /// <summary>A caught or lost fish's place is filled within a day by another, so the lake is never fished empty.</summary>
        public void Renew(double hoursPassed)
        {
            foreach (var s in All)
                if (s.Fish.Count < s.Kind.ShoalMin && r.Next() < hoursPassed / 12) s.Fish.Add(s.Kind.RandomWeight(r));
        }
    }
}
