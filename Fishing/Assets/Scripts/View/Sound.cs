using System;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>All sounds are made from noise and tones when the game starts.</summary>
    public sealed class Sound
    {
        const int Rate = 44100; readonly Rand r = new Rand(77); readonly Transform ear; readonly AudioSource wind, water, rain, night, once, brake; readonly AudioSource[] far = new AudioSource[4]; int next; float bird = 3, frog = 2, tick, lap = 1;
        readonly AudioClip[] steps, planks, wades, birds, plops, ticks; readonly AudioClip splash, whoosh, snap, click, coin, croak, thud, zip, bell, whistle, snort, huff, crunch, hoof, flap;

        public Sound(Transform ear)
        {
            this.ear = ear; AudioSource Loop(AudioClip c) { var s = ear.gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.spatialBlend = 0; s.Play(); return s; }
            wind = Loop(Seamless(6, 420, 0.985f, 1.6f)); water = Loop(Lapping()); rain = Loop(Seamless(4, 5200, 0.55f, 0.7f)); night = Loop(Crickets()); brake = Loop(Clicks(1).row); once = ear.gameObject.AddComponent<AudioSource>(); once.spatialBlend = 0;
            for (int i = 0; i < far.Length; i++) { var g = new GameObject("voice"); far[i] = g.AddComponent<AudioSource>(); far[i].spatialBlend = 1; far[i].minDistance = 5; far[i].maxDistance = 120; far[i].rolloffMode = AudioRolloffMode.Logarithmic; }
            steps = Many(4, i => Burst(0.13f, 900 + 160 * i, 26, 0.5f)); planks = Many(4, i => Knock(0.16f, 118 + 13 * i, 30, 0.7f)); wades = Many(3, i => Water(0.35f, 0.5f, 700 + 200 * i)); birds = Many(7, Bird); plops = Many(3, i => Plop(0.16f, 420 + 90 * i)); ticks = Many(3, i => Knock(0.025f, 1700 + 300 * i, 240, 0.35f));
            splash = Water(1.1f, 1, 1500); whoosh = Whoosh(); snap = Knock(0.12f, 820, 60, 1); click = Knock(0.03f, 900, 190, 0.4f); coin = Ring(); bell = Bell(); croak = Frog(); thud = Burst(0.22f, 300, 18, 0.9f); zip = Burst(0.3f, 2600, 12, 0.4f);
            whistle = Whistle(); snort = Breath(0.42f, 1500, 7, 34); huff = Breath(0.24f, 900, 13, 0); crunch = Crunch(); hoof = Burst(0.09f, 420, 42, 0.6f); flap = Breath(0.30f, 520, 9, 0);
        }

        // ---- making ----

        static AudioClip Clip(string n, float[] d) { float m = 1e-4f; foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v)); for (int i = 0; i < d.Length; i++) d[i] *= 0.9f / m; var c = AudioClip.Create(n, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }
        static AudioClip[] Many(int n, Func<int, AudioClip> make) { var a = new AudioClip[n]; for (int i = 0; i < n; i++) a[i] = make(i); return a; }
        float N() => r.Next() * 2 - 1;

        AudioClip Seamless(float seconds, float cut, float _, float slow)
        {
            int n = (int)(seconds * Rate), over = Rate / 2; var d = new float[n + over]; float a = Mathf.Exp(-6.283f * cut / Rate), lo = 0, lo2 = 0; for (int i = 0; i < d.Length; i++) { lo = lo * a + N() * (1 - a); lo2 = lo2 * a + lo * (1 - a); float t = i / (float)n; d[i] = lo2 * (0.7f + 0.3f * Mathf.Sin(6.283f * (slow > 1 ? 2 : 1) * t)); }
            var o = new float[n]; for (int i = 0; i < n; i++) o[i] = i < over ? d[i] * (i / (float)over) + d[n + i] * (1 - i / (float)over) : d[i]; return Clip("air", o);
        }

        AudioClip Lapping()
        {
            int n = 9 * Rate; var d = new float[n]; float lo = 0, hi = 0; for (int k = 0; k < 17; k++) { int at = r.Pick(n); float len = r.Range(0.25f, 0.8f), tone = r.Range(260, 700), loud = r.Range(0.3f, 1); lo = hi = 0; for (int i = 0; i < len * Rate; i++) { float t = i / (float)Rate, e = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len)); float a = Mathf.Exp(-6.283f * tone * (1 + 0.5f * Mathf.Sin(t * 23 + k)) / Rate); lo = lo * a + N() * (1 - a); hi += (lo - hi) * 0.012f; d[(at + i) % n] += (lo - hi) * e * e * loud; } } return Clip("lapping", d);
        }

        // ---- the river ----

        /// <summary>Running water is the ring of its bubbles: thousands of short tones, each a little higher at its end, over a soft hiss.</summary>
        AudioClip Babble(float seconds, float low, float high, int bubbles, float hiss)
        {
            int n = (int)(seconds * Rate); var d = new float[n]; float lo = 0, lo2 = 0, a = Mathf.Exp(-6.283f * high * 0.8f / Rate), b = Mathf.Exp(-6.283f * low * 0.8f / Rate); for (int i = -Rate; i < n; i++) { lo = lo * a + N() * (1 - a); lo2 = lo2 * b + lo * (1 - b); if (i >= 0) d[i] = (lo - lo2) * hiss; }
            for (int i = 0; i < Rate / 3; i++) { float k = i / (Rate / 3f); d[i] = d[i] * k + d[n - Rate / 3 + i] * (1 - k); } int keep = n - Rate / 3; var o = new float[keep]; System.Array.Copy(d, o, keep);   // the end runs over into the beginning
            for (int k = 0; k < bubbles; k++) { float f = low * Mathf.Pow(high / low, r.Next()), fall = f * r.Range(0.035f, 0.10f), loud = Mathf.Pow(r.Next(), 3) * 0.5f * Mathf.Pow(low / f, 0.35f), rise = r.Range(0, 0.25f), ph = 0; int at = r.Pick(keep), len = Mathf.Min(keep, (int)(5 / fall * Rate)); for (int i = 0; i < len; i++) { float t = i / (float)Rate; ph += 6.283f * f * (1 + rise * t * fall) / Rate; o[(at + i) % keep] += Mathf.Sin(ph) * Mathf.Exp(-t * fall) * Mathf.Min(1, i / 30f) * loud; } }
            return Clip("babble", o);
        }

        AudioSource rush; readonly AudioSource[] riffles = new AudioSource[2]; Vector2[] calls;
        /// <summary>The river is heard from where it is fast and shallow: what lies up the river from one side, what lies down it from the other, the louder the nearer. Under both lies the deep sound of all the water that goes by.</summary>
        void River(Vector3 p, float ease)
        {
            if (rush == null)
            {
                rush = ear.gameObject.AddComponent<AudioSource>(); rush.clip = Seamless(7, 330, 0, 2); rush.loop = true; rush.volume = 0; rush.spatialBlend = 0; rush.Play();
                for (int i = 0; i < 2; i++) { var g = new GameObject("riffle"); var s = riffles[i] = g.AddComponent<AudioSource>(); s.clip = i == 0 ? Babble(8.3f, 320, 2600, 2600, 0.5f) : Babble(7.1f, 380, 3100, 2600, 0.6f); s.loop = true; s.volume = 0; s.spatialBlend = 0.85f; s.spread = 60; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 900; s.maxDistance = 1000; s.Play(); }
                calls = new Vector2[101]; for (int i = 0; i <= 100; i++) for (float n = -12; n <= 12; n += 3) { var q = Core.River.At(-200 + 4 * i, n); float deep = Lake.Depth(q), fast = Core.River.Flow(q.X, q.Y, 0).Length(); if (deep <= 0) continue; calls[i] += new Vector2(Mathf.Clamp01((fast * fast / (9.81f * Mathf.Max(0.15f, deep)) - 0.08f) / 0.4f) * fast, fast * fast * 0.2f); }
            }
            float all = 0; Vector2 loud = default; Vector3 up = default, down = default; if (Lake.Runs) for (int i = 0; i <= 100; i++)
            {
                var q = Core.River.At(-200 + 4 * i, 0); float dx = q.X - p.x, dz = Mathf.Sign(q.Y - p.z) * Mathf.Max(0, Mathf.Abs(q.Y - p.z) - 9), near = 1 / (dx * dx + dz * dz + p.y * p.y + 30); all += calls[i].y * near; float c = calls[i].x * near; if (dx < 0) { loud.x += c; up += new Vector3(q.X, 0, q.Y) * c; } else { loud.y += c; down += new Vector3(q.X, 0, q.Y) * c; }
            }
            void To(AudioSource s, float v) => s.volume = Mathf.Lerp(s.volume, v, ease); To(rush, Mathf.Min(0.42f, 0.30f * Mathf.Sqrt(all))); To(riffles[0], Mathf.Min(0.36f, 0.34f * Mathf.Sqrt(loud.x))); To(riffles[1], Mathf.Min(0.36f, 0.34f * Mathf.Sqrt(loud.y)));
            if (loud.x > 0) riffles[0].transform.position = Vector3.Lerp(riffles[0].transform.position, up / loud.x, ease); if (loud.y > 0) riffles[1].transform.position = Vector3.Lerp(riffles[1].transform.position, down / loud.y, ease);
        }
        /// <summary>How loud the river is, for tests: the deep sound, and the two riffles.</summary>
        public string Heard => rush == null ? "no river" : $"rush {rush.volume:0.00}, riffle up {riffles[0].volume:0.00}, down {riffles[1].volume:0.00}";

        AudioClip Crickets()
        {
            int n = 6 * Rate; var d = new float[n]; for (int c = 0; c < 5; c++) { float f = 3900 + 260 * c, gap = 6f / (9 + c), loud = 1f / (1 + c * 0.8f), start = r.Next() * gap; for (int k = 0; k * gap + 0.2f + start < 6; k++) for (int q = 0; q < 3; q++) { int at = (int)((start + k * gap + q * 0.045f) * Rate); for (int i = 0; i < 0.03f * Rate && at + i < n; i++) { float t = i / (float)Rate; d[at + i] += Mathf.Sin(6.283f * f * t) * Mathf.Sin(Mathf.PI * t / 0.03f) * loud; } } } return Clip("crickets", d);
        }

        /// <summary>The click of a spool that turns against its brake, in the tone of one reel: once, and as many in a row as <see cref="Ratchet.Loop"/> says.</summary>
        (AudioClip one, AudioClip row) Clicks(float tone)
        {
            void Put(float[] d, int at, float loud) { for (int i = 0; i < 420; i++) d[(at + i) % d.Length] += loud * (N() * 0.45f * Mathf.Exp(-i * tone / 34f) + Mathf.Sin(i * 0.33f * tone) * Mathf.Exp(-i * tone / 62f)); }
            var one = new float[900]; Put(one, 0, 1); int n = Rate / 2, k = (int)(Ratchet.Loop / 2); var row = new float[n]; for (int i = 0; i < k; i++) Put(row, i * n / k, i % 2 == 0 ? 1 : 0.86f); return (Clip("brake click", one), Clip("brake", row));
        }
        readonly System.Collections.Generic.Dictionary<string, (AudioClip one, AudioClip row)> reels = new System.Collections.Generic.Dictionary<string, (AudioClip, AudioClip)>(); readonly Ratchet ratchet = new Ratchet(); AudioClip oneClick; string ofReel;
        void Gives(float dt, Reel reel, float speed)
        {
            clickIn -= dt; if (clicks > 0 && clickIn <= 0) { clicks--; clickIn = 0.028f; Click(); }
            if (ofReel != reel.Id) { ofReel = reel.Id; if (!reels.TryGetValue(reel.Id, out var q)) reels[reel.Id] = q = Clicks(reel.Tone); oneClick = q.one; brake.clip = q.row; brake.Play(); }
            for (int i = ratchet.Step(dt, speed); i > 0; i--) once.PlayOneShot(oneClick, 0.55f * reel.Loud * ratchet.Single); brake.pitch = ratchet.Pitch; brake.volume = ratchet.Loud * reel.Loud;
        }
        AudioClip Burst(float s, float cut, float fall, float loud) { int n = (int)(s * Rate); var d = new float[n]; float a = Mathf.Exp(-6.283f * cut / Rate), lo = 0; for (int i = 0; i < n; i++) { float t = i / (float)Rate; lo = lo * a + N() * (1 - a); d[i] = lo * Mathf.Exp(-t * fall) * Mathf.Min(1, t * 260); } return Clip("burst", d); }
        AudioClip Knock(float s, float f, float fall, float loud) { int n = (int)(s * Rate); var d = new float[n]; for (int i = 0; i < n; i++) { float t = i / (float)Rate; d[i] = (Mathf.Sin(6.283f * f * t) + 0.5f * Mathf.Sin(6.283f * f * 2.37f * t) + 0.35f * N()) * Mathf.Exp(-t * fall) * loud; } return Clip("knock", d); }
        AudioClip Plop(float s, float f) { int n = (int)(s * Rate); var d = new float[n]; float ph = 0; for (int i = 0; i < n; i++) { float t = i / (float)n; ph += 6.283f * f * (1 + 1.6f * t * t) / Rate; d[i] = Mathf.Sin(ph) * Mathf.Exp(-t * 5) * Mathf.Min(1, t * 40); } return Clip("plop", d); }
        AudioClip Water(float s, float loud, float cut) { int n = (int)(s * Rate); var d = new float[n]; float lo = 0, hi = 0; for (int i = 0; i < n; i++) { float t = i / (float)n, a = Mathf.Exp(-6.283f * cut * (1.5f - t) / Rate); lo = lo * a + N() * (1 - a); hi += (lo - hi) * 0.03f; d[i] = (lo - hi) * Mathf.Exp(-t * 5) * Mathf.Min(1, t * 60); } for (int k = 0; k < 12; k++) { int at = (int)(n * r.Range(0.05f, 0.7f)); float f = r.Range(500, 1500), ph = 0; for (int i = 0; i < 2600 && at + i < n; i++) { float t = i / 2600f; ph += 6.283f * f * (1 + t) / Rate; d[at + i] += Mathf.Sin(ph) * Mathf.Exp(-t * 6) * 0.09f * (1 - at / (float)n); } } return Clip("water", d); }
        AudioClip Whoosh() { int n = (int)(0.5f * Rate); var d = new float[n]; float lo = 0, hi = 0; for (int i = 0; i < n; i++) { float t = i / (float)n, e = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)), a = Mathf.Exp(-6.283f * (500 + 2600 * e) / Rate); lo = lo * a + N() * (1 - a); hi += (lo - hi) * 0.05f; d[i] = (lo - hi) * e * e; } return Clip("whoosh", d); }
        AudioClip Ring() { int n = Rate / 2; var d = new float[n]; foreach (var (f, at) in new[] { (2450f, 0f), (3270f, 0.07f) }) for (int i = (int)(at * Rate); i < n; i++) { float t = i / (float)Rate - at; d[i] += (Mathf.Sin(6.283f * f * t) + 0.4f * Mathf.Sin(6.283f * f * 2.76f * t)) * Mathf.Exp(-t * 14); } return Clip("coin", d); }
        AudioClip Bell() { int n = (int)(0.9f * Rate); var d = new float[n]; foreach (float at in new[] { 0, 0.09f, 0.17f, 0.27f, 0.34f }) for (int i = (int)(at * Rate); i < n; i++) { float t = i / (float)Rate - at; d[i] += (Mathf.Sin(6.283f * 3120 * t) + 0.6f * Mathf.Sin(6.283f * 5230 * t) + 0.3f * Mathf.Sin(6.283f * 7940 * t)) * Mathf.Exp(-t * 9) * (1 - at); } return Clip("bell", d); }
        AudioClip Frog() { int n = (int)(0.55f * Rate); var d = new float[n]; for (int i = 0; i < n; i++) { float t = i / (float)Rate, pulse = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(6.283f * 31 * t), 3); d[i] = (Mathf.Sin(6.283f * 640 * t + 2 * Mathf.Sin(6.283f * 105 * t)) + 0.5f * Mathf.Sin(6.283f * 1290 * t)) * pulse * Mathf.Sin(Mathf.PI * t / 0.55f); } return Clip("frog", d); }

        /// <summary>The call of an osprey: a row of short clear whistles, each one slurred, that swells and dies away.</summary>
        AudioClip Whistle()
        {
            const int notes = 9; int n = (int)(2.6f * Rate); var d = new float[n]; float at = 0.02f; for (int k = 0; k < notes; k++) { float len = k < 2 ? 0.15f : 0.105f, loud = Mathf.Sin(Mathf.PI * (k + 0.8f) / (notes + 0.6f)), top = 3150 + 260 * loud, ph = 0; for (int i = 0; i < len * Rate; i++) { float t = i / (len * Rate), f = top * (t < 0.35f ? Mathf.Lerp(0.80f, 1, t / 0.35f) : Mathf.Lerp(1, 0.70f, (t - 0.35f) / 0.65f)); ph += 6.283f * f / Rate; int j = (int)(at * Rate) + i; if (j < n) d[j] += (Mathf.Sin(ph) + 0.16f * Mathf.Sin(2 * ph) + 0.05f * N()) * Mathf.Pow(Mathf.Sin(Mathf.PI * t), 0.7f) * loud; } at += len + (k < 2 ? 0.13f : 0.085f + 0.012f * k); }
            for (int i = 0; i + 5200 < n; i++) d[n - 1 - i] += 0.22f * d[n - 1 - i - 5200]; return Clip("whistle", d);
        }
        /// <summary>Air blown out: the alarm of a deer, with a flutter, or the breath of an otter that comes up.</summary>
        AudioClip Breath(float s, float tone, float fall, float flutter) { int n = (int)(s * Rate); var d = new float[n]; float lo = 0, hi = 0, lo2 = 0, a = Mathf.Exp(-6.283f * tone * 1.9f / Rate); for (int i = 0; i < n; i++) { float t = i / (float)Rate; lo = lo * a + N() * (1 - a); lo2 = lo2 * a + lo * (1 - a); hi += (lo2 - hi) * (6.283f * tone * 0.45f / Rate); d[i] = (lo2 - hi) * Mathf.Exp(-t * fall) * Mathf.Min(1, t * 90) * (flutter > 0 ? 0.75f + 0.25f * Mathf.Sin(6.283f * flutter * t) : 1) * Mathf.Min(1, (n - i) / 900f); } return Clip("breath", d); }
        AudioClip Crunch() { int n = (int)(0.16f * Rate); var d = new float[n]; for (int k = 0; k < 7; k++) { int at = (int)(n * 0.7f * r.Next()); float f = r.Range(900, 2600); for (int i = 0; i < 420 && at + i < n; i++) d[at + i] += (N() * 0.8f + Mathf.Sin(6.283f * f * i / Rate)) * Mathf.Exp(-i / 75f) * r.Range(0.5f, 1); } return Clip("crunch", d); }

        /// <summary>Seven small birds, each with a phrase of whistles or trills of its own.</summary>
        AudioClip Bird(int kind)
        {
            var q = new Rand((ulong)(kind * 91 + 5)); int notes = 2 + q.Pick(5); float len = 0; var parts = new (float from, float to, float s, float gap, float trill)[notes]; float home = q.Range(2300, 4800);
            for (int i = 0; i < notes; i++) { parts[i] = (home * q.Range(0.75f, 1.3f), home * q.Range(0.75f, 1.3f), q.Range(0.06f, 0.34f), q.Range(0.03f, 0.14f), q.Next() < 0.35f ? q.Range(18, 42) : 0); len += parts[i].s + parts[i].gap; }
            var d = new float[(int)((len + 0.1f) * Rate)]; int at = 0; foreach (var p in parts) { float ph = 0; int n = (int)(p.s * Rate); for (int i = 0; i < n; i++) { float t = i / (float)n; ph += 6.283f * (Mathf.Lerp(p.from, p.to, t) + (p.trill > 0 ? 340 * Mathf.Sin(6.283f * p.trill * i / Rate) : 0)) / Rate; d[at + i] = (Mathf.Sin(ph) + 0.12f * Mathf.Sin(2 * ph)) * Mathf.Pow(Mathf.Sin(Mathf.PI * t), 0.6f); } at += n + (int)(p.gap * Rate); }
            return Clip("bird", d);
        }

        // ---- playing ----

        /// <param name="reach">Up to so many metres away it is as loud as it can be.</param>
        void At(AudioClip c, Vector3 where, float loud, float pitch = 1, float reach = 5) { var s = far[next = (next + 1) % far.Length]; s.minDistance = reach; s.transform.position = where; s.pitch = pitch; s.PlayOneShot(c, loud); }
        public void Click() => once.PlayOneShot(click, 0.35f); int clicks; float clickIn; /* One for each step of the wheel, however fast it is turned. */ public void Notches(int n) => clicks = Mathf.Min(8, clicks + n); public void Coin() { if (Fishing.Core.Prices.On) once.PlayOneShot(coin, 0.3f); else Click(); } public void Whip() { once.PlayOneShot(whoosh, 0.45f); once.PlayOneShot(zip, 0.16f); } public void Snap() { once.PlayOneShot(snap, 0.8f); once.PlayOneShot(zip, 0.3f); } public void Strike() => once.PlayOneShot(whoosh, 0.25f); public void Thud(Vector3 at) => At(thud, at, 0.6f);
        AudioClip Beeper() { int n = (int)(0.16f * Rate); var d = new float[n]; for (int i = 0; i < n; i++) { float t = i / (float)Rate, s = Mathf.Sin(6.283f * 1480 * t); d[i] = (float)System.Math.Tanh(2.2f * s) * Mathf.Min(1, t * 900) * Mathf.Clamp01((0.16f - t) * 60); } return Clip("beep", d); } AudioClip beep;
        /// <summary>An alarm calls at the water, and softly from the receiver in the pocket, however far one has gone.</summary>
        public void Call(Vector3 at, float loud) { beep ??= Beeper(); At(beep, at, loud * 0.5f, 1, 4); once.PlayOneShot(beep, loud * 0.10f); }
        public void Bell(Vector3 at, float loud) => At(bell, at, loud, r.Range(0.97f, 1.03f));
        public void Splash(Vector3 at, float size) => At(splash, at, Mathf.Clamp(0.12f + size * 0.6f, 0.1f, 1), Mathf.Clamp(1.5f - size * 0.5f, 0.7f, 1.6f)); public void Plop(Vector3 at, float loud) => At(plops[r.Pick(3)], at, loud, r.Range(0.9f, 1.15f));
        public void Whistle(Vector3 at) => At(whistle, at, 0.75f, r.Range(0.96f, 1.04f), 16); public void Flap(Vector3 at, float loud) => At(flap, at, loud, r.Range(0.8f, 1), 8);
        public void Snort(Vector3 at) => At(snort, at, 1, r.Range(0.92f, 1.05f), 12); public void Hoof(Vector3 at, float loud) => At(loud > 0.6f ? thud : hoof, at, loud, r.Range(0.9f, 1.2f), 4); public void Huff(Vector3 at) => At(huff, at, 0.8f, r.Range(0.9f, 1.1f), 5); public void Crunch(Vector3 at) => At(crunch, at, 0.45f, r.Range(0.85f, 1.15f), 3);
        public void Blade(Vector3 at, float loud) => At(wades[r.Pick(wades.Length)], at, loud, r.Range(1.05f, 1.35f), 4); public void Lock(Vector3 at, float loud) => At(planks[r.Pick(planks.Length)], at, loud, r.Range(1.5f, 1.9f), 2.5f); public void Knock(Vector3 at, float loud) => At(planks[r.Pick(planks.Length)], at, loud, r.Range(0.62f, 0.75f), 5);
        public void Step(int on) { var set = on == 2 ? planks : on == 3 ? wades : steps; once.PlayOneShot(set[r.Pick(set.Length)], on == 2 ? 0.28f : on == 3 ? 0.3f : 0.2f); }

        public void Show(Game g, SkyView sky, float dt, float winding)
        {
            var p = ear.position; float shore = Mathf.Clamp01(1 - Mathf.Max(0, Lake.FromShore(p.x, p.z)) / 22), ease = 1 - Mathf.Exp(-dt * 2); void To(AudioSource s, float v) => s.volume = Mathf.Lerp(s.volume, v, ease);
            To(wind, 0.05f + 0.34f * sky.Wind); To(water, shore * (0.07f + 0.16f * sky.Wind) * (Lake.Runs ? 0.4f : 1)); if (Lake.Runs || rush != null) River(p, ease); To(rain, Mathf.Clamp01(sky.Rain * 1.4f) * 0.4f); To(night, sky.Night * 0.07f * (1 - Mathf.Clamp01(sky.Rain * 3))); wind.pitch = 0.9f + 0.25f * sky.Wind;
            float hour = (float)Sky.HourOfDay(g.World.Hours), dawn = Mathf.Exp(-Mathf.Pow((hour - 5.6f) / 1.7f, 2)) + 0.35f * Mathf.Exp(-Mathf.Pow((hour - 19.8f) / 1.5f, 2)); bird -= dt; if (bird < 0) { bird = r.Range(1.5f, 9) / (0.4f + 2.2f * dawn); if (sky.Night < 0.7f && sky.Rain < 0.2f) At(birds[r.Pick(birds.Length)], p + new Vector3(r.Range(-40, 40), r.Range(6, 18), r.Range(-40, 40)), r.Range(0.25f, 0.6f), r.Range(0.94f, 1.06f)); }
            frog -= dt; if (frog < 0) { frog = r.Range(0.7f, 5); if (sky.Night > 0.35f && !Lake.High) { var b = Lake.ShorePoint(3.14f + r.Range(-0.5f, 0.5f)); At(croak, new Vector3(b.X, 0.2f, b.Y), 0.7f, r.Range(0.85f, 1.15f)); } }
            Gives(dt, g.Trip.Reel.Kind, g.Trip.Doing == Doing.Fighting && g.Trip.Fight != null ? g.Trip.Fight.Slip : 0); tick -= dt * winding; if (winding > 0 && tick <= 0) { tick = 0.075f; once.PlayOneShot(ticks[r.Pick(3)], 0.10f); } lap -= dt;
        }
    }
}
