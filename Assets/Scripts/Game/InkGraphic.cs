using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>Shows an <see cref="InkMesh"/> on a canvas. The origin is the rect's pivot.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkGraphic : MaskableGraphic
    {
        readonly InkMesh ink = new InkMesh();
        Action<InkMesh> painter;

        public void Paint(Action<InkMesh> paint)
        {
            painter = paint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (painter == null) return;
            ink.Clear();
            ink.Origin = default;
            ink.Scale = 1;
            painter(ink);
            for (int i = 0; i < ink.Points.Count; i++)
            {
                var p = ink.Points[i];
                var c = ink.Colours[i];
                vh.AddVert(new Vector3(p.X, p.Y), new Color32(c.R, c.G, c.B, c.A), Vector4.zero);
            }
            for (int i = 0; i < ink.Triangles.Count; i += 3)
                vh.AddTriangle(ink.Triangles[i], ink.Triangles[i + 1], ink.Triangles[i + 2]);
        }
    }
}
