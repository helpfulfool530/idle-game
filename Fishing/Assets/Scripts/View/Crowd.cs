using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fishing.View
{
    /// <summary>
    /// Draws many copies of one prop. They are sorted into squares, and each square is drawn at once, in finer or coarser
    /// shape by its distance from the eye.
    /// </summary>
    public sealed class Crowd
    {
        sealed class Square { public readonly List<Matrix4x4> All = new List<Matrix4x4>(); public Matrix4x4[] Ready; public Bounds Bounds; public bool Any; }

        readonly Prop prop; readonly float[] until; readonly float side; readonly ShadowCastingMode shadows; readonly float shadowsUntil;
        readonly Dictionary<Vector2Int, Square> squares = new Dictionary<Vector2Int, Square>();
        readonly RenderParams[] paint;

        /// <param name="until">For each level, the distance up to which it is drawn. Beyond the last, nothing is.</param>
        public Crowd(Prop prop, float side, float shadowsUntil, params float[] until)
        {
            this.prop = prop; this.side = side; this.until = until; this.shadowsUntil = shadowsUntil; shadows = shadowsUntil > 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            paint = new RenderParams[prop.Materials.Length];
            for (int i = 0; i < paint.Length; i++) { prop.Materials[i].enableInstancing = true; paint[i] = new RenderParams(prop.Materials[i]) { receiveShadows = true }; }
        }

        public int Count { get; private set; }

        public void Add(Vector3 at, Quaternion turn, Vector3 scale)
        {
            var key = new Vector2Int(Mathf.FloorToInt(at.x / side), Mathf.FloorToInt(at.z / side));
            if (!squares.TryGetValue(key, out var s)) squares[key] = s = new Square();
            var m = Matrix4x4.TRS(at, turn, scale); s.All.Add(m); Count++;
            float r = prop.Size.magnitude * Mathf.Max(scale.x, scale.y, scale.z) * 0.6f; var b = new Bounds(at + Vector3.up * prop.Size.y * scale.y * 0.5f, Vector3.one * 2 * r);
            if (s.Any) s.Bounds.Encapsulate(b); else { s.Bounds = b; s.Any = true; }
        }

        public void Draw(Vector3 eye)
        {
            foreach (var s in squares.Values)
            {
                float far = Mathf.Sqrt(s.Bounds.SqrDistance(eye)); int level = 0;
                while (level < until.Length && far > until[level]) level++;
                if (level == until.Length) continue;
                var mesh = prop.Meshes[Mathf.Min(level, prop.Meshes.Length - 1)];
                if (s.Ready == null) { s.Ready = s.All.ToArray(); s.All.Clear(); s.All.TrimExcess(); }
                for (int part = 0; part < mesh.subMeshCount && part < paint.Length; part++)
                {
                    if (mesh.GetIndexCount(part) == 0) continue;
                    var p = paint[part]; p.worldBounds = s.Bounds; p.shadowCastingMode = far < shadowsUntil ? shadows : ShadowCastingMode.Off;
                    for (int i = 0; i < s.Ready.Length; i += 511) Graphics.RenderMeshInstanced(p, mesh, part, s.Ready, Mathf.Min(511, s.Ready.Length - i), i);
                }
            }
        }

        /// <summary>Copies that are always far away, made into one still mesh for each material.</summary>
        public static void Bake(Prop prop, List<Matrix4x4> places, Transform parent)
        {
            if (places.Count == 0) return;
            var mesh = prop.Meshes[prop.Meshes.Length - 1];
            for (int part = 0; part < mesh.subMeshCount && part < prop.Materials.Length; part++)
            {
                if (mesh.GetIndexCount(part) == 0) continue;
                var c = new CombineInstance[places.Count]; for (int i = 0; i < c.Length; i++) c[i] = new CombineInstance { mesh = mesh, subMeshIndex = part, transform = places[i] };
                var all = new Mesh { name = "far " + prop.Id, indexFormat = IndexFormat.UInt32 }; all.CombineMeshes(c, true, true);
                var m = new Material(prop.Materials[part]); m.SetFloat("_Sway", 0); m.SetFloat("_Flutter", 0); m.SetFloat("_Round", 0); m.SetFloat("_Vary", 0);
                Landscape.Still("far " + prop.Id, all, m, parent, false);
            }
        }
    }
}
