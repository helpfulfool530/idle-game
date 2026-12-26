using System.Collections.Generic;
using System.Threading.Tasks;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>
    /// Brings the osprey, the deer and the otter into the picture: moulds their bodies while the game starts, shows whichever
    /// is here, and adds what one hears of them and what they do to the water.
    /// </summary>
    public sealed class Wildlife
    {
        readonly Game g; readonly Queue<(string What, Task<Mould> Made)> making = new Queue<(string, Task<Mould>)>(); Animals animals; Landscape on; OspreyView osprey; DeerView doe, buck; OtterView otter; readonly List<System.Numerics.Vector2> people = new List<System.Numerics.Vector2>(); readonly Rand r = new Rand(5);
        float callIn = 4, flapIn, wetIn, bubbleIn, told = -999, dripIn; bool ran; int drawn;

        public Wildlife(Game game)
        {
            g = game; void Make(string what, System.Func<Mould> how) => making.Enqueue((what, Task.Run(how))); Make("osprey", OspreyView.Shape); Make("doe", () => DeerView.Shape(false)); Make("buck", () => DeerView.Shape(true)); Make("otter", OtterView.Shape);
        }

        // ---- the coat ----

        static Texture3D hair; static Shader coat;
        /// <summary>A cube of fine grain that repeats itself: the shader draws it out into hairs.</summary>
        static Texture3D Grain()
        {
            const int n = 64; var q = new Rand(41); var raw = new float[n * n * n]; for (int i = 0; i < raw.Length; i++) raw[i] = q.Next(); var px = new byte[raw.Length]; int At(int x, int y, int z) => ((z & 63) * n + (y & 63)) * n + (x & 63);
            for (int z = 0; z < n; z++) for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float near = raw[At(x + 1, y, z)] + raw[At(x - 1, y, z)] + raw[At(x, y + 1, z)] + raw[At(x, y - 1, z)] + raw[At(x, y, z + 1)] + raw[At(x, y, z - 1)]; px[At(x, y, z)] = (byte)Mathf.Clamp(255 * (0.5f + 1.25f * ((raw[At(x, y, z)] * 2 + near) / 8 - 0.5f)), 0, 255); }
            var t = new Texture3D(n, n, n, TextureFormat.R8, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "hair" }; t.SetPixelData(px, 0); t.Apply(true, true); return t;
        }
        public static Material Coat() { if (hair == null) hair = Grain(); if (coat == null) coat = Art.Shader("Animal"); var m = new Material(coat); m.SetTexture("_Hair", hair); return m; }

        // ---- each frame ----

        public void Show(float dt)
        {
            if (making.Count > 0 && making.Peek().Made.IsCompleted) Finish(); if (animals == null || animals.Of != g.World || on != g.Land) { on = g.Land; animals = new Animals(g.World, Push); osprey?.Hide(); doe?.Hide(); buck?.Hide(); otter?.Hide(); }
            people.Clear(); if (!Alone) { people.Add(new System.Numerics.Vector2(g.Walker.Feet.x, g.Walker.Feet.z)); g.Company.Stand(people); } animals.Step(dt, people); float time = Time.time; Watch();
            if (osprey != null) Fly(dt, time); if (doe != null && buck != null) Walk(dt, time); if (otter != null) Swim(dt, time);
            if (making.Count == 0 && drawn < 5) { drawn++; osprey?.Rehearse(g.Eye); doe?.Rehearse(g.Eye); buck?.Rehearse(g.Eye); otter?.Rehearse(g.Eye); }
        }

        System.Numerics.Vector2 Push(System.Numerics.Vector2 from, System.Numerics.Vector2 to) { var p = on.Push(new Vector3(from.X, 0, from.Y), new Vector3(to.X, 0, to.Y), Lake.Boots); return new System.Numerics.Vector2(p.x, p.z); }

        void Finish()
        {
            var (what, made) = making.Dequeue(); if (made.IsFaulted) { Debug.LogException(made.Exception); return; } var m = made.Result; if (g.Tour != null) Debug.Log($"TOUR moulded {what}: {m.Triangles} triangles");
            switch (what) { case "osprey": osprey = new OspreyView(m); break; case "doe": doe = new DeerView(m); break; case "buck": buck = new DeerView(m); break; default: otter = new OtterView(m); break; }
        }

        float Far(Vector3 at) => Vector3.Distance(at, g.Eye.transform.position);
        /// <summary>Drops look larger from afar than they are, or nobody would see them.</summary>
        float Large(Vector3 at) => Mathf.Clamp(Far(at) / 16, 1, 4);

        void Fly(float dt, float time)
        {
            var o = animals.Osprey; if (!o.Here) { osprey.Hide(); callIn = 4; return; } osprey.Show(o, dt, g.Eye, time); var at = osprey.At; var on0 = new Vector3(at.x, 0, at.z);
            if (o.Struck) { var hit = new Vector3(o.Dive.X, 0, o.Dive.Z); g.Water.Ring(hit, 2.2f); g.Plunge(hit, Large(hit)); g.Sound.Splash(hit, 1); wetIn = 0.3f; }
            else if (o.Now.Wet > 0.5f && (wetIn -= dt) < 0) { wetIn = r.Range(0.28f, 0.42f); g.Water.Ring(on0 + new Vector3(r.Range(-0.5f, 0.5f), 0, r.Range(-0.5f, 0.5f)), 0.7f); g.Spray(on0 + new Vector3(r.Range(-0.5f, 0.5f), 0, r.Range(-0.5f, 0.5f)), 14, 1.6f, Large(at)); if (Far(at) < 90) g.Sound.Flap(at, 0.5f); }
            if (o.Now.Shake > 0.3f && (dripIn -= dt) < 0) { dripIn = 0.09f; g.Spray(at, 3, 0.9f, Mathf.Min(Large(at), 1.5f)); } if (o.Now.Beat > 0.6f && o.Now.Wet < 0.5f && Far(at) < 30 && (flapIn -= dt) < 0) { flapIn = 0.36f; g.Sound.Flap(at, 0.25f); }
            // It calls while it circles, and when it leaves with a fish.
            bool talks = o.Time < o.DiveAt - 8 || o.Lucky && o.Time > o.DiveAt + 9; if (talks && Far(at) < 150 && (callIn -= dt) < 0) { callIn = r.Range(9, 21); g.Sound.Whistle(at); }
        }

        void Walk(float dt, float time)
        {
            var d = animals.Deer; bool stag = (d.Seed / 64 + d.Seed % 64 * 5) % 4 == 0; var view = stag ? buck : doe; (stag ? doe : buck).Hide(); if (!d.Here) { view.Hide(); ran = false; return; }
            view.Show(d, dt, g.Eye, time); if (d.Runs && !ran) { ran = true; g.Sound.Snort(view.At); } float far = Far(view.At); if (view.Stepped is Vector3 s && far < 28) { g.Sound.Hoof(s, 0.22f); Wet(s, 0.35f); } if (view.Landed is Vector3 l && far < 90) { g.Sound.Hoof(l, 0.8f); Wet(l, 1); }
        }
        void Wet(Vector3 at, float how) { if (Lake.Ground(at.x, at.z) < -0.01f) { at.y = 0; g.Water.Ring(at, how); g.Spray(at, (int)(12 * how), 1.4f * how); } }

        void Swim(float dt, float time)
        {
            var o = animals.Otter; if (!o.Here) { otter.Hide(); return; } otter.Show(o, dt, g.Eye, time); var at = new Vector3(o.Now.At.X, 0, o.Now.At.Z); float far = Far(at); bool up = o.Now.At.Y > -0.05f; g.Water.Wake(at, up ? Mathf.Clamp01(o.Now.Speed) : 0); if (up && far < 40) g.Water.Float(at);
            if (o.Rose) { g.Water.Ring(at, 0.8f); g.Spray(at, 6, 0.8f, Large(at)); if (far < 45) g.Sound.Huff(at); } if (o.Dived) { g.Water.Ring(at, 0.9f); g.Spray(at, 8, 0.9f, Large(at)); g.Sound.Splash(at, 0.12f); }
            if (up && o.Now.Speed < 0.4f && (bubbleIn -= dt) < 0) { bubbleIn = 0.9f; g.Water.Ring(at, 0.25f); } if (!up && (bubbleIn -= dt) < 0) { bubbleIn = r.Range(0.25f, 0.6f); g.Water.Ring(at + new Vector3(r.Range(-0.15f, 0.15f), 0, r.Range(-0.15f, 0.15f)), 0.16f); }   // Its breath comes up as a row of bubbles.
            for (int i = 0; i < otter.Crunches; i++) if (far < 25) g.Sound.Crunch(at);
            if (up && far < 45 && time - told > 600 && Helps.Thoughts.On && !g.Lesson.On && Vector3.Angle(g.Eye.transform.forward, at - g.Eye.transform.position) < 25) { told = time; g.Hud.Think("An otter is fishing here. The fish around it will keep away for a few minutes.", 5); }
        }

        // ---- for tests ----

        /// <summary>The animals notice nobody, so that a camera can stand beside them.</summary>
        public bool Alone; string watched; Vector3 from; float wide; bool turns; public bool Watched => watched != null && !turns;
        public Visit Next(Beast kind, int skip) => animals.Next(kind, skip);
        /// <summary>Looks at an animal from a place beside it: right, up and ahead of it in metres. Or, from where the angler stands, turns to it.</summary>
        public void Look(string name, Vector3 off, float angle, bool only) { watched = name; from = off; wide = angle; turns = only; g.Eye.cullingMask = Watched ? ~(1 << WaterView.HandLayer) : ~0; }

        /// <summary>Puts the angler beside an animal: so many metres to its right and ahead of it.</summary>
        public void Stand(string name, float right, float ahead) { Where(name, out var at, out float yaw); var p = at + Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * new Vector3(right, 0, ahead); g.Walker.Put(p.x, p.z, 0); }

        void Where(string name, out Vector3 at, out float yaw)
        {
            if (name == "boat") { at = g.Boat != null ? new Vector3(g.Boat.At.X, 0.3f, g.Boat.At.Y) : g.Walker.Feet; yaw = g.Boat != null ? g.Boat.Head : 0; } else if (name == "sounder") { at = RodView.U(g.Boat.Out(new System.Numerics.Vector3(-0.475f, 0.535f, 0.90f))); yaw = g.Boat.Head; } else if (name == "mate" && g.Company.Boats.Count > 1) { var b = g.Company.Boats; var o = b[b.Count - 1]; at = new Vector3(o.At.X, 0.55f, o.At.Y); yaw = o.Head; } else if (name == "osprey") { var m = animals.Osprey.Now; at = new Vector3(m.At.X, m.At.Y, m.At.Z); yaw = m.Yaw; } else if (name == "deer") { var m = animals.Deer.Now; at = new Vector3(m.At.X, Mathf.Max(0, Lake.Ground(m.At.X, m.At.Y)) + 0.75f, m.At.Y); yaw = m.Yaw; } else { var m = animals.Otter.Now; at = new Vector3(m.At.X, m.At.Y, m.At.Z); yaw = m.Yaw; }
        }

        void Watch()
        {
            if (watched == null) return; Where(watched, out var at, out float yaw);
            var e = g.Eye.transform; if (turns) { var w = at - e.position; g.Walker.Yaw = Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg; g.Walker.Pitch = -Mathf.Atan2(w.y, new Vector2(w.x, w.z).magnitude) * Mathf.Rad2Deg; e.rotation = Quaternion.LookRotation(w); } else { e.position = at + Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * from; e.LookAt(at); if (e.position.y < 0.05f && at.y > -0.2f) e.position = new Vector3(e.position.x, 0.05f, e.position.z); }
            if (wide > 0) g.Eye.fieldOfView = wide;
        }

        public string State() { var o = animals.Osprey; var d = animals.Deer; var t = animals.Otter; string s = ""; if (o.Here) s += $"osprey {o.Time:0.0} of {o.DiveAt:0.0} to its dive, at {o.Now.At.X:0} {o.Now.At.Y:0} {o.Now.At.Z:0}, {Far(osprey.At):0} m away{(o.Lucky ? ", lucky" : "")}; "; if (d.Here) s += $"deer {d.Now.Does}{(d.Stares ? " stares" : d.Runs ? " runs" : "")} at {d.Now.At.X:0.0} {d.Now.At.Y:0.0}, {Far(new Vector3(d.Now.At.X, 0.8f, d.Now.At.Y)):0} m away, drinks {d.DrinksAt:0} s after it comes; "; if (t.Here) s += $"otter {t.Time:0.0}, at {t.Now.At.X:0.0} {t.Now.At.Y:0.00} {t.Now.At.Z:0.0}, eats {t.Now.Eats:0.0}, {Far(new Vector3(t.Now.At.X, 0, t.Now.At.Z)):0} m away; "; return s == "" ? "none" : s; }
    }
}
