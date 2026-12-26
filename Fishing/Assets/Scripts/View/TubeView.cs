using System;
using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>The float tube, seen: a ring in a cover of green cloth, a back to lean on, two pockets, and before the belly an apron with a tape to measure fish on.</summary>
    public sealed partial class BoatView
    {
        static Mesh ring, apron, plugs; static Material cloth; float sent;

        /// <summary>A place on the ring: 0 is ahead, and it goes round to the right.</summary>
        static Vector3 Round(float a, float grow = 1) => V(Mathf.Sin(a) * 0.405f * grow, 0.045f, Mathf.Cos(a) * 0.45f * grow);

        static void Sew()
        {
            var green = new Color(0.052f, 0.066f, 0.027f); var tan = new Color(0.175f, 0.120f, 0.055f); var dark = new Color(0.018f, 0.021f, 0.013f); const int n = 72;
            var s = new Shape(); var path = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= n; i++) { float a = i * 2 * Mathf.PI / n; path.Add(Round(a)); w.Add(0.148f - 0.006f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4)), 24)); } s.Tube(path, w, 22, 2, 6);
            // Eight panels with seams between them, tan at the sides, and wet and dark at the water.
            s.Paint(0, (p, q) => { float a = Mathf.Atan2(p.x, p.z), seam = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4)), 60), side = Mathf.Abs(Mathf.Sin(a)); return Color.Lerp(Color.Lerp(side > 0.924f ? tan : green, dark, seam * 0.8f), dark * 0.7f, M.Smooth(0.03f, -0.03f, p.y) * 0.8f); });
            int first = s.P.Count; path = new List<Vector3>(); w = new List<float>(); for (int i = 0; i <= 30; i++) { float u = i / 30f, a = Mathf.PI + Mathf.Lerp(-1.05f, 1.05f, u), up = Mathf.Sin(Mathf.PI * u); path.Add(Round(a, 0.98f) + Vector3.up * (0.10f + 0.24f * Mathf.Pow(up, 0.6f))); w.Add(0.028f + 0.082f * Mathf.Pow(up, 0.45f)); } s.Tube(path, w, 18, 2, 4, true); s.Paint(first, (p, q) => Color.Lerp(dark, green * 1.08f, M.Smooth(0.12f, 0.17f, p.y)));
            // A pocket on each side, with a flap over it.
            foreach (int side in new[] { -1, 1 }) { var turn = Quaternion.Euler(0, 0, side * -16); first = s.P.Count; s.Box(V(side * 0.445f, 0.205f, 0.02f), V(0.155f, 0.075f, 0.270f), turn, 4); s.Paint(first, (p, q) => tan * 0.9f); first = s.P.Count; s.Box(V(side * 0.450f, 0.245f, 0.02f), V(0.172f, 0.012f, 0.286f), turn, 4); s.Paint(first, (p, q) => green * 0.9f); } ring = s.Make("ring", true);
            // The apron hangs from the ring to the lap. Under it nothing of the water is seen.
            s = new Shape(); const int across = 20, deep = 12; for (int j = 0; j <= deep; j++) for (int i = 0; i <= across; i++) { float u = i / (float)across * 2 - 1, v = j / (float)deep, z = Mathf.Lerp(0.50f, 0.075f, v), half = 0.40f * Mathf.Sqrt(Mathf.Max(0, 1 - z * z / 0.29f)) + 0.02f; s.Point(V(u * half, 0.178f - 0.034f * Mathf.Sin(Mathf.PI * Mathf.Min(1, v * 1.15f)) * (1 - 0.5f * u * u) - 0.02f * v, z), Vector3.up, new Vector2(u * half * 4, z * 4)); }
            for (int j = 0; j < deep; j++) for (int i = 0; i < across; i++) { int a = j * (across + 1) + i; Face(s, a, a + 1, a + across + 1); Face(s, a + 1, a + across + 2, a + across + 1); } s.Paint(0, (p, q) => new Color(0.070f, 0.077f, 0.055f));
            for (int k = 0; k <= 26; k++) { first = s.P.Count; float x = -0.26f + 0.02f * k; bool ten = k % 5 == 3; s.Box(V(x, 0.1535f, 0.315f + (ten ? 0.010f : 0)), V(0.0022f, 0.003f, ten ? 0.044f : 0.022f), Quaternion.identity); s.Paint(first, (p, q) => dark * 0.5f); }
            first = s.P.Count; int mid = s.Point(V(0, 0.060f, -0.02f), Vector3.up, Vector2.zero); for (int i = 0; i <= 40; i++) { var at = Round(i * Mathf.PI / 20, 0.95f); at.y = 0.060f; s.Point(at, Vector3.up, new Vector2(at.x * 4, at.z * 4)); } for (int i = 0; i < 40; i++) Face(s, mid, mid + 1 + i, mid + 2 + i); s.Paint(first, (p, q) => dark * 0.45f); apron = s.Make("apron", true);
            s = new Shape(); foreach (int side in new[] { -1, 1 }) { s.Tube(new[] { V(side * 0.30f, 0.176f, -0.235f), V(side * 0.303f, 0.192f, -0.238f), V(side * 0.303f, 0.196f, -0.238f) }, new[] { 0.020f, 0.019f, 0.006f }, 14, 1, 1, true); s.Tube(new[] { V(side * 0.20f, 0.176f, 0.445f), V(side * 0.205f, 0.200f, 0.452f), V(side * 0.230f, 0.200f, 0.446f), V(side * 0.232f, 0.176f, 0.440f) }, new[] { 0.0035f, 0.0035f, 0.0035f, 0.0035f }, 7); } plugs = s.Make("plugs", true); cloth = Art.Plain(Color.white, 0.72f); cloth.SetFloat("_Paint", 1); cloth.SetFloat("_Weave", 0.22f);
        }

        Transform Ring()
        {
            if (ring == null) Sew(); if (plastic == null) Build(); var root = new GameObject("float tube").transform; Landscape.Still("ring", ring, cloth, root); Landscape.Still("apron", apron, cloth, root); Landscape.Still("plugs", plugs, plastic, root); return root;
        }

        /// <summary>It lies on the water, and behind the fins the water swirls.</summary>
        void Float(float dt, WaterView water, Sound sound)
        {
            Root.SetPositionAndRotation(V(Of.At.X, Of.Heave, Of.At.Y), Turn(Of)); float speed = Of.Lies == Berth.Afloat ? Of.Speed.Length() : 0; var after = U(Of.Out(new System.Numerics.Vector3(0, 0, Vector2.Dot(new Vector2(Of.Speed.X, Of.Speed.Y), new Vector2(Of.Bow.X, Of.Bow.Y)) > 0 ? -0.7f : 0.7f))); after.y = 0; water.Wake(after, Mathf.Clamp01(speed / 0.8f) * 0.7f, slot);
            if ((sent -= dt) < 0 && speed > 0.04f) { sent = 0.55f; water.Ring(after, 0.10f + 0.35f * Mathf.Clamp01(speed)); } if (Of.Caught) { water.Ring(after, 0.4f); sound.Blade(after, 0.10f + 0.08f * Of.Effort); }
        }
    }
}
