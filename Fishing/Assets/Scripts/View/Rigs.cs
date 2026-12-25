using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>The small things at the end of the line for spinning and bottom fishing, and the rest that a bottom rod stands on. A lure points along z, with its eye at the origin.</summary>
    public static class Rigs
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material Metal(Color c, float rough = 0.22f) => Art.Plain(c, rough);

        /// <summary>A smooth body along z, thick in the middle.</summary>
        static Shape Body(float from, float to, float thick, float nose = 0.35f, int sides = 14)
        {
            var s = new Shape(); var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 14; i++) { float q = i / 14f; a.Add(V(0, 0, Mathf.Lerp(from, to, q))); w.Add(thick * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp(q, 0.012f, 0.988f), nose < 0.5f ? 0.75f : 1.3f)), 0.62f) + 0.0002f); } s.Tube(a, w, sides, 1, 1, true); return s;
        }

        static GameObject Add(string name, Shape s, Material m, Transform to) => Landscape.Still(name, s.Make(name), m, to, false);

        /// <summary>Three hooks on one shaft.</summary>
        static void Treble(Transform to, Vector3 at, float size)
        {
            var s = new Shape(); s.Tube(new[] { at, at + V(0, -0.1f * size, -0.5f * size) }, new[] { 0.0005f, 0.0005f }, 5); var low = at + V(0, -0.1f * size, -0.5f * size);
            for (int k = 0; k < 3; k++) { var turn = Quaternion.Euler(0, 0, 120 * k + 30); var a = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 7; i++) { float q = Mathf.PI * 1.15f * i / 7; a.Add(low + turn * V(0, 0.22f * size * (1 - Mathf.Cos(q)), -0.24f * size * Mathf.Sin(q))); w.Add(i == 7 ? 0.0001f : 0.0005f); } s.Tube(a, w, 5); }
            Add("treble", s, Metal(new Color(0.20f, 0.20f, 0.21f)), to);
        }

        static void Eyes(Transform to, float x, float y, float z, float r) { var white = new Shape(); var black = new Shape(); foreach (int q in new[] { -1, 1 }) { white.Tube(new[] { V(q * (x - 0.0008f), y, z), V(q * (x + 0.0003f), y, z) }, new[] { r, r * 0.9f }, 10, 1, 1, true); black.Tube(new[] { V(q * x, y, z), V(q * (x + 0.0005f), y, z) }, new[] { r * 0.5f, r * 0.45f }, 8, 1, 1, true); } Add("white", white, Art.Plain(new Color(0.85f, 0.78f, 0.35f), 0.3f), to); Add("pupil", black, Art.Plain(new Color(0.01f, 0.01f, 0.01f), 0.2f), to); }

        /// <summary>Builds a lure. The part named "blade" turns or flutters as it runs.</summary>
        public static Transform Lure(Bait kind, Transform parent)
        {
            var g = new GameObject("lure " + kind).transform; g.SetParent(parent, false); var silver = Metal(new Color(0.72f, 0.73f, 0.74f), 0.16f); var s = new Shape();
            switch (kind)
            {
                case Bait.Spinner:
                    s.Tube(new[] { V(0, 0, 0), V(0, 0, -0.036f) }, new[] { 0.0005f, 0.0005f }, 5); Add("wire", s, silver, g); Add("brass", Body(-0.034f, -0.018f, 0.0028f), Metal(new Color(0.62f, 0.45f, 0.16f)), g); Add("bead", Body(-0.018f, -0.0135f, 0.0023f), Art.Plain(new Color(0.62f, 0.05f, 0.04f), 0.25f), g);
                    { var b = new GameObject("blade").transform; b.SetParent(g, false); b.localPosition = V(0, 0, -0.008f); var leaf = Add("leaf", Body(-0.021f, 0, 0.0058f, 0.8f), silver, b); leaf.transform.localPosition = V(0, 0.0065f, 0); leaf.transform.localRotation = Quaternion.Euler(-24, 0, 0); leaf.transform.localScale = V(1, 0.16f, 1); }
                    Treble(g, V(0, 0, -0.036f), 0.020f); { var hair = new Shape(); for (int i = 0; i < 9; i++) { float a = i * 0.7f; hair.Tube(new[] { V(0, 0, -0.040f), V(Mathf.Cos(a) * 0.004f, Mathf.Sin(a) * 0.004f, -0.060f) }, new[] { 0.0007f, 0.0002f }, 4); } Add("hair", hair, Art.Plain(new Color(0.30f, 0.20f, 0.11f), 0.9f), g); } break;
                case Bait.Spoon:
                    { var b = new GameObject("blade").transform; b.SetParent(g, false); var leaf = Add("spoon", Body(-0.058f, -0.002f, 0.0105f, 0.8f, 20), Metal(new Color(0.66f, 0.30f, 0.12f), 0.18f), b); leaf.transform.localScale = V(1, 0.15f, 1); var bar = Add("bar", Body(-0.050f, -0.020f, 0.0030f), Art.Plain(new Color(0.75f, 0.74f, 0.68f), 0.3f), b); bar.transform.localPosition = V(0, 0.0013f, 0); bar.transform.localScale = V(1, 0.2f, 1); } Treble(g, V(0, 0, -0.058f), 0.024f); break;
                case Bait.Plug:
                    { var b = new GameObject("blade").transform; b.SetParent(g, false); var back = Add("back", Body(-0.066f, 0, 0.0072f), Metal(new Color(0.10f, 0.20f, 0.22f), 0.2f), b); back.transform.localScale = V(0.74f, 1, 1); var belly = Add("belly", Body(-0.0655f, -0.0008f, 0.0072f), Metal(new Color(0.74f, 0.75f, 0.70f), 0.2f), b); belly.transform.localPosition = V(0, -0.0013f, 0); belly.transform.localScale = V(0.77f, 0.93f, 1); Eyes(b, 0.0040f, 0.0012f, -0.0085f, 0.0021f); var lip = new Shape(); lip.Tube(new[] { V(0, -0.004f, -0.004f), V(0, -0.0045f, -0.0036f) }, new[] { 0.0062f, 0.0062f }, 14, 1, 1, true); var l = Add("lip", lip, Art.Plain(new Color(0.75f, 0.78f, 0.80f), 0.1f), b); l.transform.localRotation = Quaternion.Euler(38, 0, 0); l.transform.localPosition = V(0, -0.001f, 0.004f); Treble(b, V(0, -0.0075f, -0.030f), 0.017f); Treble(b, V(0, 0, -0.066f), 0.017f); } break;
                case Bait.Jig: case Bait.Midge:
                    { bool big = kind == Bait.Jig; float k = big ? 1 : 0.5f; Add("head", Body(-0.0115f * k, 0.0015f * k, 0.0062f * k), Art.Plain(big ? new Color(0.42f, 0.60f, 0.08f) : new Color(0.80f, 0.20f, 0.30f), 0.35f), g); Eyes(g, 0.0053f * k, 0.0010f * k, -0.004f * k, 0.0019f * k); var hook = new Shape(); var a = new List<Vector3>(); var w = new List<float>(); a.Add(V(0, 0, -0.008f * k)); w.Add(0.0006f); for (int i = 0; i <= 8; i++) { float q = Mathf.PI * i / 8; a.Add(V(0, 0.0055f * k * (1 - Mathf.Cos(q)), (-0.030f - 0.0065f * Mathf.Sin(q)) * k)); w.Add(0.0006f); } a.Add(V(0, 0.0115f * k, -0.023f * k)); w.Add(0.0001f); hook.Tube(a, w, 6); Add("hook", hook, Metal(new Color(0.20f, 0.20f, 0.21f)), g);
                        var tail = new GameObject("blade").transform; tail.SetParent(g, false); tail.localPosition = V(0, 0, -0.011f * k); if (big) { s.Tube(new[] { V(0, 0, 0), V(0, 0, -0.012f), V(0, 0, -0.030f), V(0, -0.001f, -0.044f), V(0, -0.002f, -0.050f) }, new[] { 0.0052f, 0.0055f, 0.0040f, 0.0018f, 0.0016f }, 12, 1, 1, true); s.Tube(new[] { V(0, -0.001f, -0.050f), V(0, -0.007f, -0.054f), V(0, -0.010f, -0.053f) }, new[] { 0.0018f, 0.0040f, 0.0022f }, 10, 1, 1, true); Add("tail", s, Art.Plain(new Color(0.30f, 0.34f, 0.16f), 0.3f), tail); } else { for (int i = 0; i < 12; i++) { float q = i * 0.52f; s.Tube(new[] { V(0, 0, 0), V(Mathf.Cos(q) * 0.0022f, Mathf.Sin(q) * 0.0022f, -0.010f), V(Mathf.Cos(q) * 0.0012f, Mathf.Sin(q) * 0.0012f, -0.022f) }, new[] { 0.0006f, 0.0008f, 0.0002f }, 4); } Add("tail", s, Art.Plain(new Color(0.85f, 0.83f, 0.76f), 0.9f), tail); } } break;
                default:
                    { var b = new GameObject("blade").transform; b.SetParent(g, false); s.Tube(new[] { V(0, 0, -0.0035f), V(0, 0, 0), V(0, 0, 0.0002f), V(0, 0, -0.012f), V(0, 0, -0.024f) }, new[] { 0.0050f, 0.0086f, 0.0092f, 0.0092f, 0.0080f }, 16, 1, 1, true); Add("face", s, Art.Plain(new Color(0.62f, 0.06f, 0.05f), 0.3f), b); var rear = new Shape(); rear.Tube(new[] { V(0, 0, -0.0235f), V(0, 0, -0.040f), V(0, 0, -0.054f), V(0, 0, -0.060f) }, new[] { 0.0081f, 0.0066f, 0.0036f, 0.0010f }, 16, 1, 1, true); Add("rear", rear, Art.Plain(new Color(0.82f, 0.80f, 0.72f), 0.3f), b); Eyes(b, 0.0088f, 0.0018f, -0.012f, 0.0024f); Treble(b, V(0, -0.0080f, -0.022f), 0.019f); Treble(b, V(0, 0, -0.060f), 0.019f); } break;
            }
            return g;
        }

        /// <summary>A feeder cage or a lead, hanging down from the origin.</summary>
        public static void Sinker(Sinker k, Transform to)
        {
            float big = Mathf.Pow(k.Grams / 30, 0.33f); var lead = Art.Plain(new Color(0.20f, 0.21f, 0.22f), 0.6f); var s = new Shape(); s.Tube(new[] { V(0, 0, 0), V(0, -0.014f, 0) }, new[] { 0.0007f, 0.0007f }, 5); Add("wire", s, Metal(new Color(0.5f, 0.5f, 0.5f)), to); s = new Shape();
            if (!k.Feeds) { s.Tube(new[] { V(0, -0.010f, 0), V(0, -0.020f, 0) * big, V(0, -0.045f, 0) * big, V(0, -0.058f, 0) * big, V(0, -0.063f, 0) * big }, new[] { 0.0015f, 0.005f * big, 0.0125f * big, 0.0110f * big, 0.004f * big }, 14, 1, 1, true); Add("lead", s, lead, to); return; }
            float r = 0.0125f * big, top = -0.014f, low = top - 0.044f * big; var cage = new Shape(); for (int i = 0; i < 10; i++) { float a = i * 0.6283f; cage.Tube(new[] { V(Mathf.Cos(a) * r, top, Mathf.Sin(a) * r), V(Mathf.Cos(a) * r, low, Mathf.Sin(a) * r) }, new[] { 0.0008f, 0.0008f }, 4); } for (int k2 = 0; k2 < 5; k2++) { var ring = new List<Vector3>(); var w = new List<float>(); for (int i = 0; i <= 16; i++) { float a = i * 0.3927f; ring.Add(V(Mathf.Cos(a) * r, Mathf.Lerp(top, low, k2 / 4f), Mathf.Sin(a) * r)); w.Add(k2 % 4 == 0 ? 0.0013f : 0.0008f); } cage.Tube(ring, w, 5); } Add("cage", cage, Art.Plain(new Color(0.06f, 0.12f, 0.07f), 0.5f), to);
            var crumb = new Shape(); crumb.Tube(new[] { V(0, top - 0.002f, 0), V(0, top - 0.004f, 0), V(0, low + 0.002f, 0), V(0, low, 0) }, new[] { r * 0.6f, r * 0.9f, r * 0.9f, r * 0.6f }, 10, 1, 1, true); Add("crumb", crumb, Art.Plain(new Color(0.38f, 0.26f, 0.14f), 0.95f), to); s.Box(V(r + 0.002f, (top + low) / 2, 0), V(0.004f * big, 0.038f * big, 0.012f * big), Quaternion.identity); Add("lead", s, lead, to);
        }

        /// <summary>One stick of the rod rest, from the ground up to a fork.</summary>
        public static Transform Stick(Transform parent) { var g = new GameObject("stick").transform; g.SetParent(parent, false); var s = new Shape(); s.Tube(new[] { V(0, -1, 0), V(0, 0, 0) }, new[] { 0.0055f, 0.0055f }, 8, 1, 1, true); Add("pole", s, Art.Plain(new Color(0.16f, 0.17f, 0.17f), 0.45f), g); return g; }
        public static Transform Fork(Transform parent) { var g = new GameObject("fork").transform; g.SetParent(parent, false); var s = new Shape(); s.Tube(new[] { V(-0.034f, 0.026f, 0), V(-0.026f, -0.006f, 0), V(0, -0.024f, 0), V(0.026f, -0.006f, 0), V(0.034f, 0.026f, 0) }, new[] { 0.0050f, 0.0056f, 0.0066f, 0.0056f, 0.0050f }, 8, 1, 1, true); Add("fork", s, Art.Plain(new Color(0.03f, 0.03f, 0.03f), 0.6f), g); return g; }
        /// <summary>The small brass bell near the tip of a bottom rod.</summary>
        public static Transform Bell(Transform parent) { var g = new GameObject("bell").transform; g.SetParent(parent, false); var s = new Shape(); s.Tube(new[] { V(0, 0.002f, 0), V(0, -0.004f, 0), V(0, -0.010f, 0), V(0, -0.018f, 0), V(0, -0.020f, 0) }, new[] { 0.0015f, 0.0050f, 0.0062f, 0.0085f, 0.0090f }, 12, 1, 1, true); Add("bell", s, Metal(new Color(0.62f, 0.45f, 0.14f), 0.2f), g); return g; }
    }
}
