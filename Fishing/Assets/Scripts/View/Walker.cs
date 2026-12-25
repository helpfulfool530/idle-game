using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>The angler's body: walks, looks, and breathes a little.</summary>
    public sealed class Walker
    {
        public readonly Camera Eye; Landscape land; public Vector3 Feet; public float Yaw, Pitch; Vector3 speed; float height, stride, fov = Wide, breath;
        public const float Wide = 58, Narrow = 17;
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

        public void Put(float x, float z, float yaw, float pitch = 4) { Feet = new Vector3(x, Landscape.Floor(x, z), z); height = Feet.y; Yaw = yaw; Pitch = pitch; speed = Vector3.zero; }

        public void Go(in Keys k, float dt, bool tied)
        {
            float zoom = fov / Wide; Yaw += k.Look.x * zoom; Pitch = Mathf.Clamp(Pitch - k.Look.y * zoom, -80, 80);
            var ahead = Quaternion.Euler(0, Yaw, 0); float depth = Mathf.Clamp01(-Lake.Ground(Feet.x, Feet.z) / 0.65f); if (Lake.OnDock(Feet.x, Feet.z)) depth = 0;
            float pace = (tied ? 1.2f : k.Run ? 4.6f : 1.9f) * (1 - 0.55f * depth); var want = ahead * new Vector3(k.Move.x, 0, k.Move.y) * pace;
            speed = Vector3.Lerp(speed, want, 1 - Mathf.Exp(-dt * 9)); var to = land.Push(Feet, Feet + speed * dt); float gone = new Vector2(to.x - Feet.x, to.z - Feet.z).magnitude;
            Feet = to; float floor = Landscape.Floor(to.x, to.z); height = Mathf.Lerp(height, floor, 1 - Mathf.Exp(-dt * 12)); Feet.y = floor;
            Step = 0; float before = stride; stride += gone / (0.72f + 0.12f * speed.magnitude); if (Mathf.Floor(stride) > Mathf.Floor(before)) Step = Lake.OnDock(to.x, to.z) ? 2 : floor < 0.02f ? 3 : 1;
            breath += dt; float swing = Mathf.Clamp01(speed.magnitude / 2) * 0.028f;
            fov = Mathf.Lerp(fov, k.Zoom ? Narrow : Wide, 1 - Mathf.Exp(-dt * 10)); Eye.fieldOfView = fov;
            Eye.transform.SetPositionAndRotation(new Vector3(to.x, height + 1.68f + Mathf.Abs(Mathf.Sin(stride * Mathf.PI)) * swing + 0.004f * Mathf.Sin(breath * 1.3f), to.z), Quaternion.Euler(Pitch, Yaw, 0));
        }
    }
}
