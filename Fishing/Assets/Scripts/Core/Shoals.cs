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
        /// <summary>For kinds that come up from the sea: this group is in the river now.</summary>
        internal bool Here = true;
        /// <summary>An old, very large fish that lives alone at one place: where that is, how people speak of it, and the hour at which it feeds best.</summary>
        public bool Old; public Vector2 Home; public string Where; public float Hour;
        /// <summary>Its name, the bait that it cannot leave alone, how many lived here before it, and by which number the lake knows it.</summary>
        public string Called; public Bait Loves; public int Life, Number; internal int Which;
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
        int next, moon = -1; readonly int seed;
        /// <summary>Old ones that were caught at some time. This list belongs to the save.</summary>
        public List<Elder> Elders = new List<Elder>();
        /// <summary>The weights of marked fish that swim in this lake.</summary>
        public readonly HashSet<float> Marked = new HashSet<float>();
        /// <summary>Hours that an old fish stays at its place before others take over.</summary>
        public const double Stay = 96;

        /// <summary>Which fish have just come up the river, as people at the landing tell it in the morning, or nothing.</summary>
        public string News(double hours) => World.WaterOf(seed) == 2 ? Runs.Told(seed, Sky.Day(hours), sky) : null;

        public Shoals(int seed, Sky sky)
        {
            r = new Rand((ulong)seed + 11); this.sky = sky; this.seed = seed;
            int water = World.WaterOf(seed); var kinds = Array.FindAll(Species.All, k => k.LivesAt(water));
            foreach (var kind in kinds)
                for (int i = 0; i < (kind.Water == water ? kind.Shoals : kind.Guests); i++)
                {
                    var s = new Shoal { Kind = kind };
                    int n = kind.ShoalMin + r.Pick(kind.ShoalMax - kind.ShoalMin + 1);
                    // Fish of a shoal are of a size.
                    float size = kind.RandomWeight(r);
                    for (int f = 0; f < n; f++) s.Fish.Add(M.Clamp(size * (float)Math.Exp(r.Normal() * 0.22f), kind.Usual * 0.1f, kind.Trophy * 0.9f));
                    s.At = s.Goal = RandomWater();
                    All.Add(s);
                }
            foreach (var kind in kinds) for (int i = 0; i < (kind.Water == water ? kind.Olds : 0); i++) All.Add(new Shoal { Kind = kind, Old = true, Number = All.Count + 1000 * water, Which = i });
        }

        /// <summary>The stretch of days in which the old ones keep their places.</summary>
        public static int MoonOf(double hours) => (int)(hours / Stay);

        Elder Of(Shoal s) => Elders.Find(e => e.Number == s.Number);

        /// <summary>
        /// Every few days the old ones change their places. Where they go, what they weigh and what they like follows from the lake's number, the date and how
        /// many were caught before them, so that it is the same after a rest, on a friend's computer, and for whoever tells of them at the lodge.
        /// </summary>
        public void Move(double hours, bool fish)
        {
            int now = MoonOf(hours); if (now == moon) return; moon = now; var taken = new List<Vector2>();
            foreach (var s in All)
            {
                if (!s.Old) continue; var e = Of(s); if (fish) s.Life = e?.Life ?? 0; float kg = Dress(s, now - (e?.Since ?? 0)), most = -1; var q = new Rand((ulong)(seed * 131 + now * 7919 + s.Number)); double then = now * Stay + 24 + s.Hour; float light = sky.Light(then, plain);
                foreach (var h in Lake.Haunts)
                {
                    float bed = Lake.Depth(h.At); if (bed < 0.6f || taken.Exists(t => Vector2.Distance(t, h.At) < 6)) continue;
                    float v = Comfort(s.Kind, bed, SwimDepth(s.Kind, bed, then, plain, light), then, plain, light) * M.Within(bed, s.Kind.Shallow, s.Kind.Deep, 0.8f) * Math.Max(0.1f, 1 + s.Kind.Plants * (Lake.Weed(h.At.X, h.At.Y) * 1.6f - 0.35f) + 0.5f * Lake.Shelter(h.At)) * q.Range(0.4f, 1);
                    if (v > most) { most = v; s.Home = h.At; s.Where = h.Where; }
                }
                taken.Add(s.Home); if (!fish) continue; s.Fish.Clear(); if (e == null || e.Away <= now) s.Fish.Add(kg); s.At = s.Goal = s.Home; s.Fed = s.Alarm = 0;
            }
        }

        static readonly Weather plain = new Weather { Air = 20 };

        /// <summary>What belongs to an old fish for all its life: its name, its hour, its favourite bait, and its weight, which grows with the days. Returns the weight.</summary>
        internal float Dress(Shoal s, int moons)
        {
            var q = new Rand((ulong)(seed * 977 + s.Number * 7919 + s.Life * 104729)); var k = s.Kind; float kg = k.OldWeight(q); s.Called = Lore.Name(k, seed, s.Which, s.Life);
            float bed = M.Lerp(k.Shallow, k.Deep, q.Range(0.25f, 0.6f)), best = -1; for (int h = 0; h < 24; h++) { float light = sky.Light(24 + h, plain), c = Comfort(k, bed, SwimDepth(k, bed, 24 + h, plain, light), 24 + h, plain, light) * q.Range(0.8f, 1); if (c > best) { best = c; s.Hour = h; } }
            // Nothing small enough for a crumb: an old mouth is large.
            var likes = new List<int>(); for (int i = 0; i < (int)Bait.Boilie; i++) if (k.Likes[i] >= 0.6f && i != (int)Bait.Maggot) likes.Add(i); if (k.Water == 2) { float most = 0; foreach (float l in k.Likes) most = Math.Max(most, l); for (int i = (int)Bait.Roe; i < k.Likes.Length; i++) if (k.Likes[i] >= 0.75f * most) likes.Add(i); }
            // The second of its kind has its mind on something that only another rod can offer.
            if (s.Which == 1) { var other = new List<int>(); for (int i = (int)Bait.Boilie; i < Shop.Olders; i++) if (k.Likes[i] >= 0.85f) other.Add(i); if (other.Count > 0) likes = other; } s.Loves = (Bait)likes[q.Pick(likes.Count)];
            return Math.Min(k.Largest * 0.97f, kg * (1 + 0.02f * M.Clamp(moons, 0, 20)));
        }

        /// <summary>How willing an old fish is to feed at an hour, from 0 to 1. It has its time of the day, which is longer under a grey sky.</summary>
        public static float Willing(Shoal s, double hours, in Weather w) => 0.04f + 0.96f * M.Bell((float)Math.IEEERemainder(hours - s.Hour, 24), 0, 1.7f + 1.3f * w.Cloud);

        /// <summary>Hears from the save which of the old ones were caught already.</summary>
        public void Know(List<Elder> elders, double hours) { Elders = elders; moon = -1; Move(hours, true); }

        /// <summary>An old fish was hooked, or got away and is back at its place. Whoever is caught stays away until the others move on.</summary>
        public void Hooked(Shoal s, bool gone) { if (!s.Old) return; var e = Of(s); if (e == null) { if (!gone) return; Elders.Add(e = new Elder { Number = s.Number, Life = s.Life }); } e.Away = gone ? moon + 1 : 0; }

        /// <summary>An old fish was kept. When the others move on, another has come of age and takes its place.</summary>
        public void Kept(Shoal s) { if (!s.Old) return; Hooked(s, true); var e = Of(s); if (e.Life == s.Life) { e.Life++; e.Since = moon + 1; } }

        /// <summary>What anglers tell each other at the lodge on a day. In each stretch of days they speak of five of the old fish: where one is, when it feeds, what it takes. Who sits at their table in the evening hears of eight, and something else than in the morning.</summary>
        public List<Hearsay> Talk(double hours, bool follows = false, int most = 3, bool evenings = false)
        {
            if (follows) Move(hours, false); int now = MoonOf(hours), day = (int)(hours / 24) % (int)(Stay / 24); var q = new Rand((ulong)(seed * 17 + now * 31)); var olds = All.FindAll(s => s.Old); var all = new List<Hearsay>(); var list = new List<Hearsay>();
            for (int i = 0; i < (evenings ? 8 : 5) && olds.Count > 0; i++) { var s = olds[q.Pick(olds.Count)]; olds.Remove(s); if (s.Where != null) foreach (Clue c in Enum.GetValues(typeof(Clue))) all.Insert(q.Pick(all.Count + 1), new Hearsay { Fish = s, Clue = c, Text = Lore.Tell(s, c, q) }); }
            int from = evenings ? (day * 2 + (Sky.HourOfDay(hours) >= 15 ? 1 : 0)) * most : day * 3; for (int i = 0; i < all.Count && list.Count < most; i++) { var h = all[(from + i) % all.Count]; if (h.Fish.Fish.Count > 0) list.Add(h); }
            return list;
        }

        /// <summary>Puts a fish into the nearest shoal of its kind.</summary>
        public Shoal Put(Species kind, float kg, Vector2 near)
        {
            Shoal best = null; float far = float.MaxValue; foreach (var s in All) if (!s.Old && s.Kind == kind) { float d = Vector2.Distance(s.At, near); if (d < far) { far = d; best = s; } }
            best?.Fish.Add(kg); return best;
        }

        /// <summary>
        /// Marked fish swim among the others and grow with the days, up to a trophy and beyond. A day has to pass before one is met again.
        /// </summary>
        public void Return(List<Tag> tags, double hours)
        {
            Marked.Clear(); foreach (var t in tags)
            {
                if (t.Lake != seed) continue; var kind = Species.Find(t.Kind); if (kind == null) continue; if (t.Now > 0) foreach (var s in All) if (s.Kind == kind && !s.Old && s.Fish.Remove(t.Now)) break;
                double days = (hours - t.Free) / 24; if (days < 1 || kind.Runs && Runs.Season(kind, Sky.Day(hours)) < 0.3f) { t.Now = 0; continue; }
                t.Now = Math.Max(t.Weight, Math.Min(t.Weight * (1 + 0.012f * (float)Math.Min(days, 60)), kind.Trophy * 1.3f)); Put(kind, t.Now, new Vector2(t.X, t.Z)); Marked.Add(t.Now);
            }
        }

        int came = -1;
        /// <summary>Salmon and steelhead come and go with the days. Which groups are here, and what they weigh, follows from the lake's number and the date.</summary>
        void Come(double hours)
        {
            int day = Sky.Day(hours); if (!Lake.Runs || day == came) return; bool first = came < 0; came = day; Species kind = null; int i = 0; float now = 0;
            foreach (var s in All)
            {
                if (s.Old || !s.Kind.Runs) continue; if (s.Kind != kind) { kind = s.Kind; i = 0; now = Runs.Of(kind, seed, day, sky); } bool here = now * kind.Shoals > i + 0.35f; i++; if (here == s.Here && !first) continue;
                s.Fish.RemoveAll(kg => !Marked.Contains(kg)); s.Here = here; if (!here) continue;
                // They come in from below, all of about a size, and fresh from the sea.
                var q = new Rand((ulong)(seed * 577 + day * 8641 + i * 31 + Array.IndexOf(Species.All, kind))); q.Next(); int n = kind.ShoalMin + q.Pick(kind.ShoalMax - kind.ShoalMin + 1); float size = kind.RandomWeight(q); for (int f = 0; f < n; f++) s.Fish.Add(M.Clamp(size * (float)Math.Exp(q.Normal() * 0.18f), kind.Usual * 0.3f, kind.Trophy * 0.9f));
                s.At = River.At(River.End - 6, q.Range(-6, 6)); s.Rest = 0; s.Goal = s.At; s.Fed = s.Alarm = 0;
            }
        }

        /// <summary>The river carries groundbait off, but for places where it stands or goes round.</summary>
        void Wash(float dt) { foreach (var f in Feeds) { float bed = Lake.Depth(f.At); var v = Lake.Flow(f.At.X, f.At.Y, 0.9f * bed); if (v.Length() < 0.07f) continue; var to = f.At + v * (0.5f * dt); if (Lake.FromShore(to.X, to.Y) < -0.4f) f.At = to; f.Left -= dt * v.Length() / 240; } }

        Vector2 RandomWater()
        {
            if (Lake.Runs) return River.Anywhere(r); float a = r.Range(0, 6.2832f);
            return Lake.ShorePoint(a) * (0.97f * (float)Math.Sqrt(r.Next()));
        }

        /// <summary>A place beside wood in the water, not too far away.</summary>
        Vector2 Beside(Vector2 from)
        {
            if (Lake.Runs) { var rocks = River.Rocks; int k = r.Pick(Lake.Snags.Length + rocks.Length); var q = k < Lake.Snags.Length ? new Vector2(Lake.Snags[k].X, Lake.Snags[k].Z) : rocks[k - Lake.Snags.Length].At + River.Along(rocks[k - Lake.Snags.Length].At.X) * 2; return Vector2.Distance(q, from) < 70 ? q + new Vector2(r.Normal(), r.Normal()) * 1.5f : RandomWater(); }
            int i = r.Pick(Lake.Snags.Length + 3);
            var p = i < Lake.Snags.Length ? new Vector2(Lake.Snags[i].X, Lake.Snags[i].Z) : Lake.DockStart + Lake.DockDir * (Lake.DockLength + 2);
            return Vector2.Distance(p, from) < 90 ? p + new Vector2(r.Normal(), r.Normal()) * 3 : RandomWater();
        }

        /// <summary>Lets the shoals find their places for a moment of the day, as when a trip begins or time is skipped.</summary>
        public void Settle(double hours)
        {
            var w = sky.At(hours); Move(hours, true); Come(hours);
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
            float cover = 1 + k.Plants * (Lake.Weed(p.X, p.Y, bed) * 1.6f - (k.Plants > 0 ? 0.35f : 0));
            cover += (0.5f + 0.5f * k.Plants) * Lake.Shelter(p);
            float worth = fits * Math.Max(0.05f, cover) * (0.15f + Comfort(k, bed, SwimDepth(k, bed, hours, w, light), hours, w, light));
            if (Lake.Runs) worth *= 0.06f + 0.94f * M.Bell(Lake.Flow(p.X, p.Y, 0.6f * bed).Length(), k.Flow, k.FlowWidth);
            foreach (var f in Feeds) worth *= 1 + 5 * f.Left * TasteForFeed(k) * M.Bell(Vector2.Distance(p, f.At), 0, 5);
            return worth;
        }

        /// <summary>Crumb, corn and chopped worm draw some kinds more than others.</summary>
        public static float TasteForFeed(Species k) =>
            Math.Min(1, 0.5f * k.Likes[(int)Bait.Bread] + 0.4f * k.Likes[(int)Bait.Corn] + 0.35f * k.Likes[(int)Bait.RedWorm]);

        int riseDay = -1; Rise rise;
        /// <summary>For the tests: every day is an ordinary one.</summary>
        public bool Ordinary;
        /// <summary>What the day brings to eat, see <see cref="Rise"/>, and the same only while it lasts.</summary>
        public Rise Today(double hours) { int day = Sky.Day(hours); if (day != riseDay) { riseDay = day; rise = Rise.Of(seed, day, sky); } return Ordinary ? null : rise; }
        public Rise Now(double hours) { var t = Today(hours); return t != null && t.On(hours) ? t : null; }

        /// <summary>How much a kind likes a bait at this hour. While something hatches or runs, what looks like it is worth more and the rest less.</summary>
        public float Taste(Species k, int bait, double hours) { var now = Now(hours); return now == null ? k.Likes[bait] : Math.Min(1.6f, k.Likes[bait] * now.Worth(k, bait)); }

        void Choose(Shoal s, double hours, in Weather w, int tries)
        {
            float light = sky.Light(hours, w), best = -1;
            if (s.Old)
            {
                // It keeps to its place, and only leaves it for food that lies close by.
                s.Goal = s.Home + new Vector2(r.Normal(), r.Normal()) * 1.6f; if (Lake.FromShore(s.Goal.X, s.Goal.Y) > -1) s.Goal = s.Home; s.Rest = r.Range(40, 120);
                foreach (var f in Feeds) if (Vector2.Distance(f.At, s.Home) < 22 && TasteForFeed(s.Kind) > 0.3f && r.Next() < 0.7f) s.Goal = f.At + new Vector2(r.Normal(), r.Normal());
                return;
            }
            // The nearest feed is always worth a thought to those who can smell it.
            Vector2 smelled = Feeds.Count > 0 ? Feeds[r.Pick(Feeds.Count)].At : s.At;
            bool smells = Feeds.Count > 0 && Vector2.Distance(smelled, s.At) < 45;
            for (int i = 0; i < tries; i++)
            {
                Vector2 p = i == 0 ? s.At : i == 1 && smells ? smelled + new Vector2(r.Normal(), r.Normal()) * 1.5f : tries > 20 || i % 4 == 0 ? RandomWater() : i % 4 == 1 ? Beside(s.At) : s.At + new Vector2(r.Normal(), r.Normal()) * 18;
                if (Lake.FromShore(p.X, p.Y) > (Lake.Runs ? -0.7f : -1) || Lake.Runs && (Math.Abs(p.X) > River.End || tries < 20 && River.InSide(p.X, p.Y) != River.InSide(s.At.X, s.At.Y))) continue;
                float v = Worth(s.Kind, p, hours, w, light) * r.Range(0.7f, 1.15f);
                if (v > best) { best = v; s.Goal = p; }
            }
            s.Rest = r.Range(30, 110);
        }

        void Feel(Shoal s, double hours, in Weather w)
        {
            float bed = Lake.Depth(s.At), light = sky.Light(hours, w);
            s.Depth = SwimDepth(s.Kind, Math.Max(0.35f, bed), hours, w, light);
            var now = s.Old ? null : Now(hours); bool eats = now != null && now.Feeds(s.Kind); if (eats && now.Up) s.Depth = Math.Min(s.Depth, 0.35f + 0.25f * Math.Min(1, bed / 4));
            float mood = 1 + 0.03f * M.Clamp(-w.Trend * 3, -5, 5);
            // At a laid table neither the light nor the warmth matter as much.
            float at = Comfort(s.Kind, bed, s.Depth, hours, w, light); if (eats) at = Math.Max(at, 0.45f + 0.55f * at); s.Keen = at * mood * (1 - 0.8f * s.Fed);
        }

        /// <summary>Moves everything on by real seconds.</summary>
        public void Step(double hours, float dt)
        {
            var w = sky.At(hours); Move(hours, true); Come(hours); float open = Lake.Open; if (Lake.Runs) Wash(dt);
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
                    if (Lake.Runs) { if (Lake.FromShore(step.X, step.Y) > -0.5f) { step += Lake.Inward(step.X, step.Y) * (speed * dt * 1.2f); s.Rest -= dt * 3; } }
                    else if (step.LengthSquared() > open * open && Lake.FromShore(step.X, step.Y) > -0.8f) step *= 0.97f;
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
                float far = Vector2.Distance(s.At, at); if (s.Fish.Count == 0 || s.Alarm > 0.4f || bait >= s.Kind.Likes.Length) continue; if (Lake.Runs && (s.At.X < at.X - 6 || River.InSide(at.X, at.Y) != River.InSide(s.At.X, s.At.Y))) continue;
                if (far < 5 || Vector2.Distance(s.Goal, at) < 4) { if (s.Keen * Taste(s.Kind, bait, hours) > 0.3f) { s.Rest = Math.Max(s.Rest, 20); return; } continue; }
                if (far > (s.Old ? 16 : 60)) continue; float home = Math.Min(1, Worth(s.Kind, at, hours, w, light)), v = home * Taste(s.Kind, bait, hours) * (1 - 0.6f * s.Fed) * M.Bell(far, 0, 30) * r.Range(0.4f, 1);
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
                if (!s.Old && s.Here && s.Fish.Count < s.Kind.ShoalMin && r.Next() < hoursPassed / 12) s.Fish.Add(s.Kind.RandomWeight(r));
        }
    }
}
