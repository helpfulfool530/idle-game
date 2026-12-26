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
        public string Use => prop.Use;

        public void Add(Vector3 at, Quaternion turn, Vector3 scale)
        {
            var key = new Vector2Int(Mathf.FloorToInt(at.x / side), Mathf.FloorToInt(at.z / side));
            if (!squares.TryGetValue(key, out var s)) squares[key] = s = new Square();
            var m = Matrix4x4.TRS(at, turn, scale); s.All.Add(m); Count++;
            float r = prop.Size.magnitude * Mathf.Max(scale.x, scale.y, scale.z) * 0.6f; var b = new Bounds(at + Vector3.up * prop.Size.y * scale.y * 0.5f, Vector3.one * 2 * r);
            if (s.Any) s.Bounds.Encapsulate(b); else { s.Bounds = b; s.Any = true; }
        }

        /// <summary>The boxes around everything that stands within so many metres of a place.</summary>
        public void Near(Vector3 at, float within, List<Bounds> into)
        {
            var b = prop.Meshes[0].bounds; foreach (var s in squares.Values)
            {
                if (s.Bounds.SqrDistance(new Vector3(at.x, s.Bounds.center.y, at.z)) > within * within) continue;
                foreach (var m in s.Ready ?? (IEnumerable<Matrix4x4>)s.All)
                {
                    var c = m.MultiplyPoint3x4(b.center); if ((c.x - at.x) * (c.x - at.x) + (c.z - at.z) * (c.z - at.z) > within * within) continue; var e = b.extents; Vector3 x = m.MultiplyVector(new Vector3(e.x, 0, 0)), y = m.MultiplyVector(new Vector3(0, e.y, 0)), z = m.MultiplyVector(new Vector3(0, 0, e.z));
                    into.Add(new Bounds(c, 2 * new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z))));
                }
            }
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
    }
}
