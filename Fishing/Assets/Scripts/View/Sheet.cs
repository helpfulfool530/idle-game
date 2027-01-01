using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fishing.View
{
    /// <summary>Whole plants side by side on one picture, cut out by Tools/art/trees.py.</summary>
    [System.Serializable]
    public sealed class Sheet
    {
        /// <summary>One plant: its place on the picture, and its width as a share of its height.</summary>
        [System.Serializable] public sealed class Plant { public string name, use; public float x, y, w, h, aspect; }
        public Plant[] plants = new Plant[0]; [System.NonSerialized] public string Name;

        public static Sheet Load(string name)
        {
            var f = Resources.Load<TextAsset>("Art/" + name + "_places"); var s = f != null ? JsonUtility.FromJson<Sheet>(f.text) : new Sheet(); s.Name = name; return s;
        }

        public Plant[] Of(params string[] uses) => plants.Where(p => uses.Contains(p.use)).ToArray();
    }

    /// <summary>
    /// Plants that stand too far away to be shapes, all in one mesh: each a picture that turns to the eye (Tree.shader).
    /// The nearest to the lake come first, because they hide what stands behind them.
    /// </summary>
    public sealed class Stand
    {
        struct One { public Vector3 At; public float Tall, Wide, Open, Off; public Sheet.Plant Plant; }
        readonly List<One> all = new List<One>();
        public int Count => all.Count;

        /// <param name="open">1 where it stands in the open and has the light down to its foot, 0 deep in the forest.</param>
        public void Add(Vector3 at, float tall, float wider, Sheet.Plant plant, float open, float off) => all.Add(new One { At = at, Tall = tall, Wide = tall * plant.aspect * wider, Open = open, Off = off, Plant = plant });

        public void Show(string name, Material m, Transform parent)
        {
            if (all.Count == 0) return; all.Sort((a, b) => a.Off.CompareTo(b.Off));
            var p = new Vector3[all.Count * 4]; var uv = new Vector2[p.Length]; var at = new Vector4[p.Length]; var rel = new Vector2[p.Length]; var t = new int[all.Count * 6]; var b = new Bounds(all[0].At, Vector3.zero);
            for (int i = 0; i < all.Count; i++)
            {
                var o = all[i]; b.Encapsulate(new Bounds(o.At + Vector3.up * o.Tall / 2, new Vector3(o.Wide, o.Tall, o.Wide) * 1.1f));
                for (int k = 0; k < 4; k++) { int x = k & 1, y = k >> 1, v = i * 4 + k; p[v] = o.At; uv[v] = new Vector2(o.Plant.x + x * o.Plant.w, o.Plant.y + y * o.Plant.h); at[v] = new Vector4((x - 0.5f) * o.Wide, y * o.Tall, 0, o.Open); rel[v] = new Vector2(x * 2 - 1, y); }
                int q = i * 6, f = i * 4; t[q] = f; t[q + 1] = f + 2; t[q + 2] = f + 1; t[q + 3] = f + 1; t[q + 4] = f + 2; t[q + 5] = f + 3;
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; mesh.vertices = p; mesh.uv = uv; mesh.SetUVs(1, at); mesh.SetUVs(2, rel); mesh.triangles = t; mesh.bounds = b;
            Landscape.Still(name, mesh, m, parent, false);
        }
    }
}
