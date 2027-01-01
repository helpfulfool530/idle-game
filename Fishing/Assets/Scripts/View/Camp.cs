using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>The packer's camp at the tarn: a wall tent of canvas with a stove, his boxes, and a ring of stones for the fire.</summary>
    public sealed partial class Landscape
    {
        /// <summary>A wall tent on peeled poles, with an iron stove in it, whose front is open. The packer's has his boxes beside the way in, an angler's own is a little smaller and has a cot.</summary>
        Material Tent(Vector3 place, Quaternion turn, bool packer, Transform on)
        {
            var r = new Rand(packer ? 41u : 43u); float half = packer ? 1.75f : 1.45f, l = packer ? 3.3f : 2.7f; const float wall = 1.15f, ridge = 2.35f, eave = 0.22f; var cloth = new Shape(); var wood = new Shape(); var iron = new Shape(); var stuff = packer ? new Color(0.80f, 0.74f, 0.60f) : new Color(0.66f, 0.68f, 0.60f);
            // A piece of canvas between four corners. Where it is held it is tight, in between it hangs a little and has folds.
            void Piece(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float hang, float dirt)
            {
                const int nx = 14, ny = 10; int first = cloth.P.Count; var flat = Vector3.Cross(b - a, d - a).normalized; float wide = Vector3.Distance(a, b), tall = Vector3.Distance(a, d), seed = r.Range(0, 50);
                Vector3 At(float u, float v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v) + Vector3.down * (hang * 16 * u * (1 - u) * v * (1 - v)) + flat * (0.035f * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v) * (M.Noise(u * wide * 2.2f + seed, v * tall * 1.1f) - 0.5f) * 2);
                for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++) { float u = x / (float)nx, v = y / (float)ny; const float e = 0.01f; cloth.Point(At(u, v), Vector3.Cross(At(u + e, v) - At(u - e, v), At(u, v + e) - At(u, v - e)).normalized, new Vector2(u * wide, v * tall) * 38); }
                for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int k = first + y * (nx + 1) + x; cloth.Tri(k, k + nx + 1, k + 1); cloth.Tri(k + 1, k + nx + 1, k + nx + 2); }
                cloth.Paint(first, (p, n) => stuff * (1 - dirt * M.Smooth(0.55f, 0, p.y)) * (0.92f + 0.12f * M.Noise(p.x * 1.7f + seed, p.z * 1.7f + p.y * 2)));
            }
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z); float f = l / 2, slope = (ridge - wall) / half;
            foreach (int k in new[] { -1, 1 })
            {
                Piece(V(k * half, 0, -k * f), V(k * half, 0, k * f), V(k * half, wall, k * f), V(k * half, wall, -k * f), 0, 0.35f); float ex = half + eave, ey = wall - eave * slope;
                Piece(V(k * ex, ey, -k * (f + 0.12f)), V(k * ex, ey, k * (f + 0.12f)), V(0, ridge, k * (f + 0.12f)), V(0, ridge, -k * (f + 0.12f)), 0.05f, 0);
                // The front is open, its two halves tied back. The rear is closed.
                Piece(V(k * half, 0, f), V(k * 0.62f, 0, f + 0.10f), V(k * 0.16f, ridge - 0.2f, f + 0.03f), V(k * half, wall, f), 0, 0.35f); Piece(V(k * half, wall, f), V(k * 0.16f, ridge - 0.2f, f + 0.03f), V(0, ridge, f), V(k * half * 0.5f, (ridge + wall) / 2, f), 0, 0);
                Piece(V(0, 0, -f), V(-k * half, 0, -f), V(-k * half, wall, -f), V(0, ridge, -f), 0, 0.35f);
                // Ropes from the eaves to pegs.
                for (int i = 0; i < 4; i++) { float z = -f + 0.1f + i * (l - 0.2f) / 3; var peg = V(k * (ex + 1.25f), 0.02f, z + r.Range(-0.1f, 0.1f)); int rope = wood.P.Count; wood.Tube(new[] { V(k * ex, ey, z), Vector3.Lerp(V(k * ex, ey, z), peg, 0.5f) + Vector3.down * 0.03f, peg }, new[] { 0.004f, 0.004f, 0.004f }, 5, 0.03f, 3); wood.Paint(rope, (p, n) => new Color(1.0f, 0.9f, 0.7f)); int stake = wood.Pole(new[] { peg + V(-k * 0.03f, -0.15f, 0), peg + V(k * 0.05f, 0.12f, 0) }, new[] { 0.014f, 0.016f }, 7, r, 1); wood.Paint(stake, (p, n) => new Color(0.9f, 0.8f, 0.62f)); }
            }
            // Peeled poles: two at the front, two behind, crossed at the top, and the ridge that lies in them.
            void Stick(Vector3 a, Vector3 b, float thick) { int first = wood.Pole(new[] { a, (a + b) / 2 + V(r.Range(-0.02f, 0.02f), 0, r.Range(-0.02f, 0.02f)), b }, new[] { thick, thick * 0.92f, thick * 0.8f }, 10, r, 3); wood.Paint(first, (p, n) => new Color(0.95f, 0.84f, 0.66f)); }
            foreach (int k in new[] { -1, 1 }) { Stick(V(-1.15f, -0.1f, k * (f + 0.24f)), V(0.16f, ridge + 0.32f, k * (f + 0.24f)), 0.04f); Stick(V(1.15f, -0.1f, k * (f + 0.30f)), V(-0.16f, ridge + 0.30f, k * (f + 0.30f)), 0.04f); } Stick(V(0, ridge + 0.045f, -f - 0.6f), V(0, ridge + 0.045f, f + 0.7f), 0.045f);
            iron.Tube(new[] { V(-0.8f, wall + 0.3f, -1.0f), V(-0.8f, ridge + 0.45f, -1.0f), V(-0.8f, ridge + 0.46f, -1.0f), V(-0.8f, ridge + 0.52f, -1.0f) }, new[] { 0.06f, 0.06f, 0.10f, 0.02f }, 14, 1, 1, true); iron.Box(V(-0.8f, 0.36f, -1.0f), V(0.42f, 0.4f, 0.62f), Quaternion.identity); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) iron.Box(V(-0.8f + a * 0.17f, 0.08f, -1.0f + b * 0.26f), V(0.03f, 0.2f, 0.03f), Quaternion.identity);
            // Pack boxes, as they hang in pairs on a mule: two beside the way in, and two that make a counter with a board on them.
            void Crate(Vector3 at, float turn) { var q = Quaternion.Euler(0, turn, 0); for (int k = 0; k < 3; k++) foreach (int s in new[] { -1, 1 }) { var tone = new Color(0.86f, 0.74f, 0.56f) * r.Range(0.85f, 1.05f); wood.Board(at + q * V(0, 0.075f + k * 0.145f, s * 0.17f), q * Quaternion.LookRotation(Vector3.up, Vector3.forward * s), 0.6f, 0.14f, 0.018f, r, tone); wood.Board(at + q * V(s * 0.3f, 0.075f + k * 0.145f, 0), q * Quaternion.LookRotation(Vector3.up, Vector3.right * s), 0.34f, 0.14f, 0.018f, r, tone); } for (int k = 0; k < 2; k++) wood.Board(at + q * V(0, 0.445f, -0.09f + k * 0.18f), q, 0.62f, 0.175f, 0.018f, r, new Color(0.86f, 0.74f, 0.56f) * r.Range(0.85f, 1.05f)); }
if (packer)
            {
                Crate(V(1.32f, 0, f + 0.62f), 6); Crate(V(1.36f, 0.455f, f + 0.60f), -9); Crate(V(-1.1f, 0, f + 0.55f), 90); Crate(V(-2.0f, 0, f + 0.60f), 86); for (int k = 0; k < 2; k++) wood.Board(V(-1.55f, 0.475f, f + 0.48f + k * 0.21f), Quaternion.Euler(0, 1.5f, 0), 1.5f, 0.2f, 0.03f, r, new Color(0.92f, 0.82f, 0.66f));
            }
            else
            {
                // One box beside the way in, a cot of canvas on crossed legs along the wall, and a blanket on it.
                Crate(V(1.05f, 0, f + 0.55f), 8); const float x = 0.72f, high = 0.42f, near = 0.95f, long_ = 1.0f; Piece(V(x - 0.36f, high, -long_), V(x + 0.36f, high, -long_), V(x + 0.36f, high, near), V(x - 0.36f, high, near), 0.05f, 0); foreach (int k in new[] { -1, 1 }) Stick(V(x + k * 0.36f, high, -long_ - 0.04f), V(x + k * 0.36f, high, near + 0.04f), 0.02f); for (int i = 0; i < 3; i++) { float z = Mathf.Lerp(-long_ + 0.12f, near - 0.12f, i / 2f); Stick(V(x - 0.36f, high, z), V(x + 0.34f, 0.02f, z), 0.015f); Stick(V(x + 0.36f, high, z), V(x - 0.34f, 0.02f, z), 0.015f); }
                int wool = cloth.P.Count; Piece(V(x - 0.37f, high + 0.02f, -0.55f), V(x + 0.37f, high + 0.02f, -0.55f), V(x + 0.37f, high + 0.02f, near - 0.02f), V(x - 0.37f, high + 0.02f, near - 0.02f), 0.04f, 0); cloth.Paint(wool, (p, n) => Mathf.Abs(p.z - 0.62f) < 0.09f ? new Color(0.62f, 0.56f, 0.44f) : new Color(0.34f, 0.10f, 0.07f)); cloth.Tube(new[] { V(x - 0.27f, high + 0.07f, -0.84f), V(x - 0.25f, high + 0.07f, -0.84f), V(x + 0.25f, high + 0.07f, -0.84f), V(x + 0.27f, high + 0.07f, -0.84f) }, new[] { 0.03f, 0.075f, 0.075f, 0.03f }, 12, 1, 1, true);
            }

            var canvas = Art.Cloth(Color.white); canvas.SetFloat("_Cull", 0); canvas.SetFloat("_Rough", 0.95f); canvas.SetFloat("_Thin", 0.35f); var black = Art.Plain(new Color(0.05f, 0.05f, 0.055f), 0.7f);
            foreach (var (shape, m, name) in new[] { (cloth, canvas, "tent"), (wood, Art.Boards(), "tent poles"), (iron, black, "stove") }) { var o = Still(name, shape.Make(name, true), m, on); o.transform.SetPositionAndRotation(place, turn); }
            return canvas;
        }

        void Camp()
        {
            const float l = 3.3f, f = l / 2; Vector3 V(float x, float y, float z) => new Vector3(x, y, z); var r = new Rand(42); pane = Tent(Hut + Vector3.down * 0.25f, HutTurn, true, root);

            // The fire: a ring of stones with ash and burnt ends in it, a few steps before the tent.
            Vector3 fire = Hut + HutTurn * V(-0.6f, 0, 5.4f); fire.y = Lake.Ground(fire.x, fire.z); var stones = Some("rock", () => new[] { Grow.Rock(1), Grow.Rock(2), Grow.Rock(3) }); var ring = stones.Select(p => new Crowd(p, 20, 30, 12, 40, 90)).ToArray();
            for (int i = 0; i < 11; i++) { float a = i * Mathf.PI * 2 / 11 + r.Range(-0.1f, 0.1f), size = r.Range(0.13f, 0.2f); var at = fire + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.46f; at.y = Lake.Ground(at.x, at.z) - 0.03f; ring[r.Pick(ring.Length)].Add(at, Quaternion.Euler(r.Range(-15, 15), r.Range(0, 360), r.Range(-15, 15)), Vector3.one * size); } crowds.AddRange(ring);
            var ends = new Shape(); for (int i = 0; i < 6; i++) { float a = i * 1.05f + r.Range(-0.2f, 0.2f); var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); ends.Pole(new[] { o * 0.34f + V(0, 0.05f, 0), o * 0.05f + V(0, 0.13f, 0) }, new[] { 0.03f, 0.022f }, 8, r, 1); } ends.Paint(0, (p, n) => Color.Lerp(new Color(0.08f, 0.075f, 0.07f), new Color(0.55f, 0.47f, 0.38f), M.Smooth(0.22f, 0.34f, new Vector2(p.x, p.z).magnitude))); Still("fire", ends.Make("fire", true), Art.Boards(), root).transform.position = fire; Block(fire, 0.5f);

            // What an angler has left on the granite.
            void On(string use, float along, float across, float turn) { var at = dock + dockDir * along + dockSide * across; Set(use, new Vector3(at.x, Lake.Ground(at.x, at.z) + 0.005f, at.z), turn); }
            On("stool", Lake.DockLength - 1.9f, 0.9f, 200); On("bucket", Lake.DockLength - 2.2f, -1.0f, 20); Set("lantern", Hut + HutTurn * V(-1.7f, 0.245f, f + 0.55f), 0);
        }

        /// <summary>Where the angler's own tent stands, if there is one: on the other side of the way down to the water.</summary>
        public Vector3 Own; public Quaternion OwnTurn; public bool Camped => own != null; Transform own; Material sheet;
        /// <summary>Puts it up, or takes it down again.</summary>
        public void Pitch(bool stands)
        {
            stands &= Water == 1; if (stands == Camped) return; if (own != null) { Object.Destroy(own.gameObject); own = null; sheet = null; return; }
            own = new GameObject("own tent").transform; own.SetParent(root, false); Own = dock - dockDir * 8 - dockSide * 9; Own.y = Lake.Ground(Own.x, Own.z); var to = dock + dockDir * 3 - new Vector3(Own.x, 0, Own.z); OwnTurn = Quaternion.LookRotation(to); foreach (int k in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { var at = Own + OwnTurn * new Vector3(k * 1.3f, 0, j * 1.2f); Own.y = Mathf.Min(Own.y, Lake.Ground(at.x, at.z) + 0.03f); } sheet = Tent(Own, OwnTurn, false, own);
        }

        /// <summary>Puts one of the downloaded things down by itself.</summary>
        void Set(string use, Vector3 at, float turn)
        {
            if (!kit.TryGetValue(use, out var l)) return; var p = l[0];
            for (int i = 0; i < p.Meshes[0].subMeshCount && i < p.Materials.Length; i++) Still(use, One(p.Meshes[0], i), p.Materials[i], root).transform.SetPositionAndRotation(at, Quaternion.LookRotation(dockDir) * Quaternion.Euler(0, turn, 0));
        }
    }
}
