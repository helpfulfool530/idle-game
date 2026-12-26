using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;
using N3 = System.Numerics.Vector3;

namespace Fishing.View
{
    /// <summary>One of the other anglers: the body, the rod, the line, the float and the name above.</summary>
    public sealed class MateView
    {
        public readonly Mate Who; readonly GameObject root = new GameObject("mate"), handle, blank; readonly Transform float_, crank, rotor; readonly Person person; Transform sticks;
        readonly Shape rodShape = new Shape(); readonly Mesh rod = new Mesh { name = "mate rod" }, line = new Mesh { name = "mate line" }; readonly Text name; FishBody fish; readonly List<Vector3> p = new List<Vector3>(), path = new List<Vector3>(), nodes = new List<Vector3>(); readonly List<float> thick = new List<float>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>(); float thrown, stride, yaw, bend, height, lean, turned, winding, weighs; Vector3 feet; bool begun; Doing before;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>The boat of this angler, and how it looks.</summary>
        public Boat Boat { get; private set; } BoatView rows; float oars, legs; BankView second; int other = -1;

        public MateView(Mate who, Transform labels)
        {
            Who = who; person = new Person(Person.Folk[(who.Id + Shift) % Person.Folk.Length], root.transform); handle = new GameObject("handle"); handle.transform.SetParent(root.transform, false); (crank, rotor) = RodView.Handle(handle.transform);
            Transform Part(string n, Shape s, Material m, Transform to) { var g = Landscape.Still(n, s.Make(n), m, to); return g.transform; }
            rod.MarkDynamic(); line.MarkDynamic(); blank = Landscape.Still("rod", rod, Art.Plain(new Color(0.04f, 0.05f, 0.055f), 0.3f), root.transform); Landscape.Still("line", line, Art.Line(new Color(0.8f, 0.84f, 0.8f, 1)), root.transform, false);
            var f = new Shape(); f.Tube(new[] { V(0, -0.12f, 0), V(0, -0.05f, 0), V(0, 0.01f, 0) }, new[] { 0.002f, 0.006f, 0.003f }, 8, 1, 1, true); float_ = Part("float", f, Art.Plain(new Color(0.13f, 0.17f, 0.11f), 0.4f), root.transform); f = new Shape(); f.Tube(new[] { V(0, 0.01f, 0), V(0, 0.075f, 0) }, new[] { 0.003f, 0.0028f }, 8, 1, 1, true); Part("tip", f, Art.Plain(new Color(1.6f, 0.34f, 0.05f), 0.5f), float_);
            name = Ui.Shadowed(Ui.Label(labels, new Vector2(0, 0), 0, 0, 260, 30, who.Name, 20, Ui.Paper, TextAnchor.LowerCenter, Ui.Bold)); name.rectTransform.pivot = new Vector2(0.5f, 0);
        }

        /// <summary>Gives the friends other bodies than their own, for tests.</summary>
        public static int Shift;

        void Rows(float dt, Game g)
        {
            if ((Lake.High || Lake.Runs) && Who.Now.BoatAt == default) { rows?.Gone(); rows = null; Boat = null; return; } if (Boat == null || Boat.World != g.World) { rows?.Gone(); Boat = new Boat(g.World, Who.Id, Lake.High); rows = new BoatView(Boat, 2); }
            Boat.Number = Who.Id; var was = Boat.At; if (Who.Now.BoatAt != default) Boat.Follow(Who); if (dt > 0) Boat.Speed = (Boat.At - was) / dt; if (Boat.Speed.Length() > 4) Boat.Speed = default; Boat.Rock(dt, new Swell(g.World.Weather, g.Sky.Seconds), Who.Now.Doing == Doing.Fighting ? System.Numerics.Vector3.Normalize(Who.Now.Fish - Who.Now.Feet + new System.Numerics.Vector3(0, 0.01f, 0)) * Who.Now.Pull : default);
            oars = Mathf.MoveTowards(oars, Who.Now.Aboard && Who.Now.AtOars ? 1 : 0, dt / 0.95f); rows.Show(dt, oars > 0.35f, g.Water, g.Sound, g.Eye, (at, n, v) => g.Spray(at, n, v));
        }

        public void Show(float dt, Game g)
        {
            var eye = g.Eye; var water = g.Water; var sound = g.Sound; Rows(dt, g);
            var a = Who.Before; var b = Who.Now; float q = Mathf.Clamp01(Who.Since * 15); Vector3 L(System.Numerics.Vector3 x, System.Numerics.Vector3 y) => Vector3.Lerp(RodView.U(x), RodView.U(y), q);
            var to = L(a.Feet, b.Feet); if (!begun || Vector3.Distance(to, feet) > 6) { feet = to; yaw = b.Yaw; height = to.y; begun = true; } var moved = to - feet; moved.y = 0; feet = to; height = Mathf.Lerp(height, to.y, 1 - Mathf.Exp(-dt * 12)); yaw = Mathf.LerpAngle(yaw, Mathf.LerpAngle(a.Yaw, b.Yaw, q), 1 - Mathf.Exp(-dt * 12)); var turn = Quaternion.Euler(0, yaw, 0); var on = V(feet.x, height, feet.z); float pace = moved.magnitude / Mathf.Max(dt, 1e-4f), walk = Mathf.Clamp01(pace / 1.6f); stride += moved.magnitude * 3.6f; bool fights = b.Doing == Doing.Fighting, holds = b.Doing == Doing.Landed && b.Kind != 255;
            lean = Mathf.Lerp(lean, 4 + 5 * walk - (fights ? 9 + 6 * b.Raised : 0) - 8 * b.Back, 1 - Mathf.Exp(-dt * 7)); /* A fish too heavy to lift lies in the shallows, and its angler kneels and bends down to it. */ bool down = holds && Arms.Lies(Species.All[b.Kind], b.Weight); if (down) lean = 42; bool sits = b.Aboard && Boat != null; float look = holds ? 18 : b.Pitch * 0.8f, rowing = sits ? M.Smooth(0.4f, 1, oars) : 0;
            if (!sits) { person.Root.SetPositionAndRotation(on, turn); person.Bones.Stand(stride, walk, down ? 0.40f : fights ? 0.05f : 0, lean, Mathf.Clamp(look, -40, 45) - lean); }
            else
            {
                // On the thwart: the back turns as far as it can, and the head does the rest.
                on = RodView.U(Boat.Out(Boat.Sits)); height = on.y; float swing = (Boat.Swing[0] + Boat.Swing[1]) / 2, bends = Mathf.Lerp(fights ? -6 - 5 * b.Raised : 5 - 6 * b.Back, 5 - 20 * swing, rowing), rel = Mathf.DeltaAngle(Boat.Head * Mathf.Rad2Deg, yaw); var (feet_, back, planted, reach) = BoatView.Seated(ref legs, rowing > 0.3f ? 0 : rel, dt); if (rowing > 0) back *= 1 - rowing;
                person.Root.SetPositionAndRotation(on, BoatView.Turn(Boat) * Quaternion.Euler(0, feet_, 0)); person.Bones.Sit(bends, back, Mathf.Clamp(look, -30, 45) - bends, Mathf.Clamp(Mathf.DeltaAngle(feet_ + back, rel), -55, 55), Boat.Tube ? 0.52f : 0.268f, Boat.Tube ? 0.24f : reach, Boat.Tube ? 0 : planted);
            }

            // The rod, held in the right hand at the hip and bent by what is on the line. With a big fish in both hands it lies aside.
            var kind = Shop.Rods[b.Rod]; float metres = holds ? Species.All[b.Kind].Length(b.Weight) / 100 : 0; bool aside = holds && metres >= 0.24f; float angle = Mathf.Min(80, Arms.Up(b.Pitch, b.Raised, kind.Length) + (fights ? 25 * b.Raised * Mathf.Clamp01(bend / kind.Load) : 0)); angle = Mathf.Lerp(angle, 128, Mathf.SmoothStep(0, 1, b.Back)); if (holds) angle = 62;
            // The butt points past the right hip, so that the left hand gets to the reel and to the grip above it.
            thrown = Mathf.MoveTowards(thrown, b.Doing == Doing.Casting ? 1 : 0, dt * 5); var right = turn * Vector3.right; var grip = holds ? person.FromHips(0.34f, -0.02f, 0.14f) : person.FromHips(0.15f - 0.02f * b.Raised + 0.02f * b.Back, 0.16f + 0.10f * b.Raised + 0.28f * b.Back + 0.12f * thrown, 0.27f + 0.03f * b.Raised - 0.12f * b.Back + 0.13f * thrown); if (!holds && b.Back < 0.1f) { var at_ = grip + turn * Vector3.forward * kind.Length; angle = Mathf.Max(angle, Mathf.Asin(Mathf.Clamp((Mathf.Max(0, Landscape.Floor(at_.x, at_.z)) + (sits ? 0.55f : 0.3f) - grip.y) / kind.Length, -0.95f, 0.6f)) * Mathf.Rad2Deg); } var axis = turn * Quaternion.Euler(-angle, holds ? -2 : -13, 0) * Vector3.forward; if (b.Rests) { grip = L(a.Rests ? a.Stand : b.Stand, b.Stand); axis = Quaternion.Euler(-21, b.StandYaw, 0) * Vector3.forward; right = Quaternion.Euler(0, b.StandYaw, 0) * Vector3.right; } if (sits && oars > 0) { float q2 = M.Smooth(0, 0.55f, oars); var tilt = BoatView.Turn(Boat); grip = Vector3.Lerp(grip, RodView.U(Boat.Out(RodView.N(BoatView.Holder(1)))), q2); axis = Vector3.Slerp(axis, tilt * BoatView.Stowed * Vector3.forward, q2); right = Vector3.Slerp(right, tilt * BoatView.Stowed * Vector3.right, q2); rows.Holds = q2 > 0.5f ? 1 : -1; rows.Held = BoatView.Stowed; } else if (rows != null) { rows.Holds = sits && b.Rests ? Boat.In(b.Stand).X < 0 ? 0 : 1 : -1; if (rows.Holds >= 0) rows.Held = Quaternion.Inverse(BoatView.Turn(Boat)) * Quaternion.LookRotation(axis); }
            var over = Vector3.Cross(axis, right).normalized; bool onland = b.Rests && !sits; if (onland && sticks == null) sticks = Rigs.Rest(root.transform); if (sticks != null) { sticks.gameObject.SetActive(onland); if (onland) Rigs.Stand(sticks, grip, Quaternion.LookRotation(axis)); }
            Vector3 end = b.Doing == Doing.Ready || b.Doing == Doing.Landed ? grip + axis * kind.Length + Vector3.down : fights ? L(a.Fish, b.Fish) : L(a.Float, b.Float), tip = grip + axis * kind.Length, way = (end - tip).normalized;
            float want = fights ? b.Pull / 9.81f : 0.05f; bend = Mathf.Lerp(bend, want, 1 - Mathf.Exp(-dt * 12)); float k = 0.88f * kind.Give / 0.34f * Mathf.Min(1.7f, bend / kind.Load) + 0.012f; var side = way - axis * Vector3.Dot(way, axis); nodes.Clear(); thick.Clear(); var at = grip + axis * 0.26f; const int n = 14; float step = (kind.Length - 0.26f) / n;
            for (int i = 0; i <= n; i++) { float u = i / (float)n; nodes.Add(at); thick.Add(Mathf.Lerp(0.0075f, 0.0016f, u)); at += (axis + side * (k * 1.25f * Mathf.Pow(u, 1.6f))).normalized * step; } tip = nodes[nodes.Count - 1];
            handle.SetActive(!aside); blank.SetActive(!aside); handle.transform.SetPositionAndRotation(grip, Quaternion.LookRotation(axis, over)); rodShape.P.Clear(); rodShape.N.Clear(); rodShape.U.Clear(); rodShape.T.Clear(); rodShape.Tube(nodes, thick, 7); rod.Clear(); rod.SetVertices(rodShape.P); rod.SetNormals(rodShape.N); rod.SetUVs(0, rodShape.U); rod.SetTriangles(rodShape.T, 0);

            // The reel turns while line comes in. The left hand is on its knob in a fight, at the butt for a cast, on the fore grip at rest.
            winding = Mathf.MoveTowards(winding, b.LineOut < a.LineOut - 0.004f && b.Doing != Doing.Ready ? 1 : 0, dt * 4); turned += dt * 420 * winding; crank.localRotation = Quaternion.Euler(turned, 0, 0); rotor.localRotation = Quaternion.Euler(0, 0, turned * 5.1f); var mouth = person.FromHips(0, 0.30f, 0.40f + 0.12f * metres); if (down) mouth = L(a.Fish, b.Fish);
            var top = down ? Quaternion.AngleAxis(50, right) * Vector3.up : aside || !holds ? Vector3.up : Quaternion.AngleAxis(24, right) * Vector3.up; if (holds) person.Carry(Species.All[b.Kind].Id, mouth, -right, top, metres, Mathf.Sqrt(Species.Plump(b.Weight)), true); if (!aside && !b.Rests) person.Rod(grip, axis, over);
            if (!holds && !b.Rests) { if (fights || winding > 0.05f) person.Crank(crank.TransformPoint(V(-0.043f, -0.05f, 0)), axis, over); else if (b.Back > 0.05f || b.Doing == Doing.Casting) person.Fore(grip - axis * 0.31f, axis, over); else person.Fore(grip + axis * 0.16f, axis, over); }
            if (rowing > 0) for (int s = 0; s < 2; s++) { var (at_, end_) = rows.Grip(s); var hold = Bones.Oar(person.In(at_), person.Way(end_), N3.UnitY, N3.UnitZ); person.Bones.Grasp(s, s == 1 ? Bones.Seat(person.In(grip), person.Way(axis), person.Way(over)) : Bones.Knob(person.In(person.FromHips(-0.2f, 0.12f, 0.3f)), new N3(0, 0.2f, 1), N3.UnitY), hold, rowing, new N3(s == 0 ? -0.5f : 0.5f, -1, -0.3f)); }
            person.Show();

            var bob = L(a.Float, b.Float); if (b.Doing == Doing.Waiting && kind.Way == Way.Float) water.Float(bob); Line(b, tip, end, eye, bob, Vector2.Lerp(new Vector2(a.Bow.X, a.Bow.Y), new Vector2(b.Bow.X, b.Bow.Y), q)); bool has = b.Kind != 255 && (fights || holds); // How it swims through the water: in a river it holds its head against the current even when it stays where it is.
            var past = b.Fish - a.Fish; var runs = Lake.Flow(b.Fish.X, b.Fish.Z, Mathf.Max(0, -b.Fish.Y)); var swims = new Vector3(past.X * 15 - runs.X, past.Y * 15, past.Z * 15 - runs.Y);
             if (has) { var sp = Species.All[b.Kind]; if (fish == null || fish.Kind != sp.Id) { Drop(); fish = new FishBody(sp.Id, b.Weight); weighs = b.Weight; } if (weighs != b.Weight) { fish.Be(b.Weight); weighs = b.Weight; } float m = sp.Length(b.Weight) / 100; if (holds) fish.Lie(mouth, Quaternion.LookRotation(-right, top), m, Time.time); else fish.Show(end, swims.sqrMagnitude > 0.03f ? swims : Vector3.zero, m, Mathf.Clamp(swims.magnitude, 0.4f, 2.4f), dt); } else fish?.Hide();
            if (before == Doing.Casting && b.Doing == Doing.Waiting) { var w = RodView.U(b.Float); water.Ring(w, 0.7f); sound.Splash(w, 0.2f); } if (before != Doing.Landed && b.Doing == Doing.Landed) { var w = RodView.U(b.Fish); w.y = 0; water.Ring(w, 1); sound.Splash(w, 0.4f); } before = b.Doing;

            if (b.Second) { if (second == null || other != b.Other) { second?.Gone(); second = new BankView(Shop.Rods[b.Other].Id, null); other = b.Other; } second.Show(dt, eye, sound, Shop.Rods[b.Other], RodView.U(b.Lies), Quaternion.Euler(-21, b.LiesYaw, 0), RodView.U(b.Out), b.Nods, b.Calls); } else if (second != null) { second.Gone(); second = null; }
            var up = eye.WorldToScreenPoint(on + Vector3.up * (sits ? 1.22f : 2.02f)); float far = Vector3.Distance(eye.transform.position, on); bool see = up.z > 0 && far < 90; name.enabled = see; var canvas = name.canvas; if (see && canvas != null) { name.rectTransform.anchoredPosition = new Vector2(up.x, up.y) / canvas.scaleFactor; var col = name.color; col.a = Mathf.Clamp01(1.6f - far / 60); name.color = col; }
        }

        void Line(in Stance b, Vector3 tip, Vector3 end, Camera eye, Vector3 bob, Vector2 bow)
        {
            path.Clear(); path.Add(tip); bool wet = b.Doing == Doing.Waiting; bool shown = b.Doing != Doing.Landed; float_.gameObject.SetActive(shown && Shop.Rods[b.Rod].Way == Way.Float && (b.Doing != Doing.Fighting || bob.y > 0)); if (b.Doing == Doing.Fighting && end.y < 0 && tip.y > 0) end = Vector3.Lerp(tip, end, tip.y / (tip.y - end.y));
            float far = Vector3.Distance(eye.transform.position, bob), size = Mathf.Clamp(far / 6 * eye.fieldOfView / Walker.Wide, 1, 3.4f); if (b.Doing == Doing.Ready) { float_.SetPositionAndRotation(end, Quaternion.identity); float_.localScale = Vector3.one; } else { float_.SetPositionAndRotation(bob - Vector3.up * (wet ? b.Dip * Mathf.Max(1, size * 0.6f) : 0), Quaternion.Euler(wet ? b.Tilt * 84 : 0, 0, 0)); float_.localScale = Vector3.one * size; }
            if (!shown) { line.Clear(); return; } float span = Vector3.Distance(tip, end), slack = wet ? Mathf.Max(0.02f, b.LineOut - span - 2.7f * bow.sqrMagnitude / Mathf.Max(1, span)) : 0.01f, deep = Mathf.Min(span * 0.45f, Mathf.Sqrt(0.375f * span * slack)); for (int i = 1; i <= 16; i++) { float u = i / 16f; var v = Vector3.Lerp(tip, end, u) + Vector3.down * (4 * u * (1 - u) * deep); if (wet) { if (v.y < 0.006f) v.y = 0.006f; float low = Mathf.Clamp01((tip.y - v.y) / Mathf.Max(0.1f, tip.y)); v += new Vector3(bow.x, 0, bow.y) * (4 * u * (1 - u) * low * low); /* the current bows what lies on it */ } path.Add(v); }
            p.Clear(); c.Clear(); t.Clear(); var at = eye.transform.position; float pixel = 2 * Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Max(200, eye.pixelHeight);
            for (int i = 0; i < path.Count; i++) { var dir = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]; var to = path[i] - at; float w = Mathf.Max(0.0004f, pixel * to.magnitude * 0.9f); var side = Vector3.Cross(dir, to).normalized * w * 0.5f; p.Add(path[i] - side); p.Add(path[i] + side); var col = new Color(1, 1, 1, 0.34f); c.Add(col); c.Add(col); if (i > 0) { int k = i * 2; t.Add(k - 2); t.Add(k - 1); t.Add(k); t.Add(k); t.Add(k - 1); t.Add(k + 1); } }
            line.Clear(); line.SetVertices(p); line.SetColors(c); line.SetTriangles(t, 0);
        }

        void Drop() { if (fish != null) Object.Destroy(fish.Thing); fish = null; }
        public void Gone() { Drop(); rows?.Gone(); second?.Gone(); Object.Destroy(root); Object.Destroy(name.gameObject); Object.Destroy(rod); Object.Destroy(line); }
    }
}
