using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>The angler's body: walks, looks, and breathes a little.</summary>
    public sealed class Walker
    {
        public readonly Camera Eye; Landscape land; public Vector3 Feet; public float Yaw, Pitch, /* the look goes up a little with the rod behind, in degrees */ Tilt, /* so many metres above the angler's eyes, for pictures of the land */ Above; Vector3 speed; float height, stride, fov = Wide, breath, settling, turned; Vector3 from;
        /// <summary>The boat the angler sits in, or nothing. How far the oars are in the hands, from 0 to 1, and how far the back leans ahead with them, in degrees.</summary>
        public Boat Boat { get; private set; } public float Oars, Lean;
        public const float Wide = 58, Narrow = 17;
        /// <summary>How deep the water may be in which the angler stands.</summary>
        public float Deep = Lake.Boots;
        /// <summary>One footstep was just taken, and on what: 0 for none, 1 ground, 2 planks, 3 water.</summary>
        public int Step;

        public Walker(Camera eye, Landscape land)
        {
            Eye = eye; Arrive(land);
        }

        /// <summary>Stands at the beginning of the dock, or of the granite, of this land.</summary>
        public void Arrive(Landscape land)
        {
            this.land = land; var d = Lake.DockStart + Lake.DockDir * 2; Put(d.X, d.Y, Mathf.Atan2(Lake.DockDir.X, Lake.DockDir.Y) * Mathf.Rad2Deg);
        }

        public void Put(float x, float z, float yaw, float pitch = 4) { Feet = new Vector3(x, Landscape.Floor(x, z), z); height = Feet.y; Yaw = yaw; Pitch = pitch; speed = Vector3.zero; Boat = null; settling = 0; }

        /// <summary>Sits down in a boat.</summary>
        public void Sit(Boat boat) { Boat = boat; turned = boat.Head * Mathf.Rad2Deg; settling = 1; from = Eye.transform.position; Lean = 0; }
        /// <summary>Gets up out of the boat, onto a place beside it.</summary>
        public void Rise(float x, float z) { var eye = Eye.transform.position; Put(x, z, Yaw, Pitch); settling = 1; from = eye; }
        /// <summary>The eyes move from one place to the other instead of jumping.</summary>
        Vector3 Settled(Vector3 to, float dt) { if (settling <= 0) return to; settling = Mathf.Max(0, settling - dt / 0.8f); float q = Mathf.SmoothStep(0, 1, 1 - settling); return Vector3.Lerp(from, to, q) + Vector3.up * (0.10f * Mathf.Sin(q * Mathf.PI)); }

        void Seated(in Keys k, float dt)
        {
            // Who rows turns with the boat. Who fishes keeps looking at the float while the boat swings. A float tube turns its angler with it.
            float now = Boat.Head * Mathf.Rad2Deg; Yaw += Mathf.DeltaAngle(turned, now) * (Boat.Tube ? 1 : Oars); turned = now; Step = 0; speed = Vector3.zero; stride = 0; breath += dt; float swing = (Boat.Swing[0] + Boat.Swing[1]) / 2; Lean = Mathf.Lerp(Lean, Mathf.Lerp(3, 5 - 20 * swing, Oars), 1 - Mathf.Exp(-dt * 9));
            float a = Lean * Mathf.Deg2Rad; var seat = Boat.Sits; Feet = RodView.U(Boat.Out(seat)); height = Feet.y; var eyes = RodView.U(Boat.Out(seat + new System.Numerics.Vector3(0, 0.80f * Mathf.Cos(a), 0.80f * Mathf.Sin(a) - 0.01f))) + Vector3.up * (0.003f * Mathf.Sin(breath * 1.3f));
            // The neck takes up a part of the rocking.
            fov = Mathf.Lerp(fov, k.Zoom ? Narrow : Wide, 1 - Mathf.Exp(-dt * 10)); Eye.fieldOfView = fov; var rocks = Quaternion.Slerp(Quaternion.identity, BoatView.Turn(Boat) * Quaternion.Euler(0, -now, 0), 0.45f); Eye.transform.SetPositionAndRotation(Settled(eyes, dt), rocks * Quaternion.Euler(Pitch - Tilt, Yaw, 0));
        }

        public void Go(in Keys k, float dt, bool tied)
        {
            float zoom = fov / Wide; Yaw += k.Look.x * zoom; Pitch = Mathf.Clamp(Pitch - k.Look.y * zoom, -80, 80); if (Boat != null) { Seated(k, dt); return; }
            var ahead = Quaternion.Euler(0, Yaw, 0); float under = Lake.OnDock(Feet.x, Feet.z) ? 0 : -Lake.Ground(Feet.x, Feet.z), depth = Mathf.Clamp01(under / Lake.Boots); /* up to the hips every step is slow */ depth += 0.45f * Mathf.InverseLerp(Lake.Boots, Lake.Waders, under);
            float pace = (tied ? 1.2f : k.Run ? 4.6f : 1.9f) * (1 - 0.55f * depth); var want = ahead * new Vector3(k.Move.x, 0, k.Move.y) * pace;
            speed = Vector3.Lerp(speed, want, 1 - Mathf.Exp(-dt * 9)); var to = land.Push(Feet, Feet + speed * dt, Deep); float gone = new Vector2(to.x - Feet.x, to.z - Feet.z).magnitude;
            Feet = to; float floor = Landscape.Floor(to.x, to.z); height = Mathf.Lerp(height, floor, 1 - Mathf.Exp(-dt * 12)); Feet.y = floor;
            Step = 0; float before = stride; stride += gone / (0.72f + 0.12f * speed.magnitude); if (Mathf.Floor(stride) > Mathf.Floor(before)) Step = Lake.OnDock(to.x, to.z) ? 2 : floor < 0.02f ? 3 : 1;
            breath += dt; float swing = Mathf.Clamp01(speed.magnitude / 2) * 0.028f;
            fov = Mathf.Lerp(fov, k.Zoom ? Narrow : Wide, 1 - Mathf.Exp(-dt * 10)); Eye.fieldOfView = fov;
            Eye.transform.SetPositionAndRotation(Settled(new Vector3(to.x, height + 1.68f + Mathf.Abs(Mathf.Sin(stride * Mathf.PI)) * swing + 0.004f * Mathf.Sin(breath * 1.3f) + Above, to.z), dt), Quaternion.Euler(Pitch - Tilt, Yaw, 0));
        }
    }
}
