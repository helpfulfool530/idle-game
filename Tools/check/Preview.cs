using System;
using System.IO;
using LiberSilvae;

/// <summary>Paints trees at several ages to a PPM picture, to look at them without Unity.</summary>
static class Preview
{
    const int W = 420, H = 460;

    public static void Run(string file)
    {
        // roots, trunk, branches, leaves, stage, seeds, autumn (tenths)
        double[][] ages = { new[] { 1.5, 1.5, 1.5, 1.5, 1, 0, 0 }, new[] { 8.0, 6, 7, 10, 2, 0, 0 }, new[] { 30.0, 22, 28, 40, 3, 6, 0 }, new[] { 90.0, 70, 80, 130, 5, 30, 0 }, new[] { 90.0, 70, 80, 130, 5, 60, 6 } };
        int cols = ages.Length, rows = Species.All.Count, most = 0;
        var px = new float[W * cols * H * rows * 3];
        for (int i = 0; i < px.Length; i += 3)
        {
            int row = i / 3 / (W * cols) / H;
            int c = new[] { 0x2B4A8C, 0xA8322A, 0xD8B04A, 0x35607A, 0x7A2F4A }[row];
            px[i] = c >> 16; px[i + 1] = c >> 8 & 255; px[i + 2] = c & 255;
        }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var a = ages[c];
                var t = new TreePainter.Shape(a, a[5], a[6] / 10);
                var m = new InkMesh { Scale = 0.7f, Origin = new Pt(W / 2, 95) };
                TreePainter.Ground(m, (int)a[4], false, 305, 136);
                TreePainter.Roots(m, t.Roots, c > 2 ? 3 : 0, r);
                TreePainter.Tree(m, r, t);
                most = Math.Max(most, m.Points.Count);
                Raster(px, W * cols, c * W, r * H, m);
            }
        using var o = File.Create(file);
        var head = System.Text.Encoding.ASCII.GetBytes($"P6 {W * cols} {H * rows} 255\n");
        o.Write(head, 0, head.Length);
        foreach (var v in px) o.WriteByte((byte)Math.Clamp(v, 0, 255));
        Console.WriteLine("most vertices in one picture: " + most);
    }

    static void Raster(float[] px, int stride, int ox, int oy, InkMesh m)
    {
        for (int i = 0; i < m.Triangles.Count; i += 3)
        {
            int ia = m.Triangles[i], ib = m.Triangles[i + 1], ic = m.Triangles[i + 2];
            Pt a = m.Points[ia], b = m.Points[ib], c = m.Points[ic];
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (Math.Abs(area) < 1e-6f) continue;
            int x0 = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))), x1 = Math.Min(W - 1, (int)Math.Max(a.X, Math.Max(b.X, c.X)) + 1);
            int y0 = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))), y1 = Math.Min(H - 1, (int)Math.Max(a.Y, Math.Max(b.Y, c.Y)) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float X = x + 0.5f, Y = y + 0.5f;
                    float u = ((b.X - X) * (c.Y - Y) - (b.Y - Y) * (c.X - X)) / area, v = ((c.X - X) * (a.Y - Y) - (c.Y - Y) * (a.X - X)) / area, w = 1 - u - v;
                    if (u < 0 || v < 0 || w < 0) continue;
                    Ink p = m.Colours[ia], q = m.Colours[ib], s = m.Colours[ic];
                    float al = (p.A * u + q.A * v + s.A * w) / 255;
                    int k = ((oy + H - 1 - y) * stride + ox + x) * 3;
                    px[k] += (p.R * u + q.R * v + s.R * w - px[k]) * al;
                    px[k + 1] += (p.G * u + q.G * v + s.G * w - px[k + 1]) * al;
                    px[k + 2] += (p.B * u + q.B * v + s.B * w - px[k + 2]) * al;
                }
        }
    }
}
