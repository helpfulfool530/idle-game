using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    public struct Pt
    {
        public float X, Y;
        public Pt(float x, float y) { X = x; Y = y; }
        public static Pt operator +(Pt a, Pt b) => new Pt(a.X + b.X, a.Y + b.Y);
        public static Pt operator -(Pt a, Pt b) => new Pt(a.X - b.X, a.Y - b.Y);
        public static Pt operator *(Pt a, float s) => new Pt(a.X * s, a.Y * s);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public Pt Unit { get { float l = Length; return l < 1e-6f ? new Pt(0, 1) : new Pt(X / l, Y / l); } }
        /// <summary>Quarter turn anticlockwise.</summary>
        public Pt Left => new Pt(-Y, X);
        public Pt Turned(float radians)
        {
            float c = (float)Math.Cos(radians), s = (float)Math.Sin(radians);
            return new Pt(X * c - Y * s, X * s + Y * c);
        }
        public static Pt Lerp(Pt a, Pt b, float t) => a + (b - a) * t;
    }

    public struct Ink
    {
        public byte R, G, B, A;
        public Ink(int rgb, float alpha = 1)
        {
            R = (byte)(rgb >> 16); G = (byte)(rgb >> 8); B = (byte)rgb; A = (byte)(alpha * 255);
        }
        public Ink Fade(float k) { var c = this; c.A = (byte)(A * k); return c; }
        public static Ink Blend(Ink a, Ink b, float t)
        {
            a.R = (byte)(a.R + (b.R - a.R) * t); a.G = (byte)(a.G + (b.G - a.G) * t); a.B = (byte)(a.B + (b.B - a.B) * t);
            return a;
        }
        public Ink Shade(float k)
        {
            var c = this;
            c.R = (byte)Math.Min(255, R * k); c.G = (byte)Math.Min(255, G * k); c.B = (byte)Math.Min(255, B * k);
            return c;
        }
    }

    /// <summary>
    /// Flat pen-and-pigment shapes as coloured triangles. Each edge carries a thin transparent fringe,
    /// so lines stay smooth without relying on multisampling.
    /// </summary>
    public sealed class InkMesh
    {
        public static readonly Ink Outline = new Ink(0x2A1A10);

        public readonly List<Pt> Points = new List<Pt>();
        public readonly List<Ink> Colours = new List<Ink>();
        public readonly List<int> Triangles = new List<int>();

        /// <summary>Width of the soft edge, in drawing units. About one screen pixel looks best.</summary>
        public float Fringe = 0.9f;
        /// <summary>Default pen width.</summary>
        public float Pen = 1.5f;

        // Placement applied to every point added.
        public Pt Origin;
        public float Scale = 1;

        public void Clear() { Points.Clear(); Colours.Clear(); Triangles.Clear(); }

        int Add(Pt p, Ink c)
        {
            Points.Add(new Pt(Origin.X + p.X * Scale, Origin.Y + p.Y * Scale));
            Colours.Add(c);
            return Points.Count - 1;
        }

        void Tri(int a, int b, int c) { Triangles.Add(a); Triangles.Add(b); Triangles.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Fills all that lies between two lines of equally many points, from one colour to the other.</summary>
        public void Band(IReadOnlyList<Pt> above, IReadOnlyList<Pt> below, Ink top, Ink bottom)
        {
            int first = Points.Count;
            for (int i = 0; i < above.Count; i++) { Add(above[i], top); Add(below[i], bottom); }
            for (int i = 0; i + 1 < above.Count; i++) Quad(first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
        }

        /// <summary>Fills a shape every point of which can be seen from <paramref name="centre"/>.</summary>
        public void Fill(IReadOnlyList<Pt> shape, Pt centre, Ink colour, float grow = 0)
        {
            int n = shape.Count;
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                Pt a = shape[i], b = shape[(i + 1) % n];
                area += a.X * b.Y - b.X * a.Y;
            }
            float outward = area > 0 ? -1 : 1;
            float fringe = Fringe / Scale;
            int c = Add(centre, colour), first = Points.Count;
            var clear = colour.Fade(0);
            for (int i = 0; i < n; i++)
            {
                Pt before = shape[(i + n - 1) % n], p = shape[i], after = shape[(i + 1) % n];
                Pt n1 = (p - before).Unit.Left * outward, n2 = (after - p).Unit.Left * outward;
                Pt normal = (n1 + n2).Unit;
                // Lengthen at corners so the outline keeps its width, within reason at sharp tips.
                float cos = normal.X * n1.X + normal.Y * n1.Y;
                normal = normal * (1 / Math.Max(0.45f, cos));
                Add(p + normal * grow, colour);
                Add(p + normal * (grow + fringe), clear);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                Tri(c, a, b);
                Quad(a, a + 1, b + 1, b);
            }
        }

        public void Outlined(IReadOnlyList<Pt> shape, Pt centre, Ink colour, float pen = -1)
        {
            Fill(shape, centre, Outline, pen < 0 ? Pen : pen);
            Fill(shape, centre, colour);
        }

        /// <summary>A brush stroke whose half-width varies along the path.</summary>
        public void Stroke(IReadOnlyList<Pt> path, Func<float, float> halfWidth, Ink colour, float grow = 0, float from = -1, float to = 1)
        {
            int n = path.Count, first = Points.Count;
            float fringe = Fringe / Scale;
            var clear = colour.Fade(0);
            for (int i = 0; i < n; i++)
            {
                Pt dir = (path[Math.Min(n - 1, i + 1)] - path[Math.Max(0, i - 1)]).Unit, side = dir.Left;
                float w = halfWidth(i / (float)(n - 1)) + grow;
                Add(path[i] + side * (w * from - fringe), clear);
                Add(path[i] + side * (w * from), colour);
                Add(path[i] + side * (w * to), colour);
                Add(path[i] + side * (w * to + fringe), clear);
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < 3; k++)
                {
                    int a = first + i * 4 + k;
                    Quad(a, a + 1, a + 5, a + 4);
                }
        }

        public void Line(Pt a, Pt b, float width, Ink colour) => Stroke(new[] { a, b }, _ => width / 2, colour);

        public static Pt[] Ellipse(Pt c, float rx, float ry, int n = 14, float turn = 0)
        {
            var p = new Pt[n];
            for (int i = 0; i < n; i++)
            {
                double a = i * 2 * Math.PI / n;
                p[i] = c + new Pt((float)Math.Cos(a) * rx, (float)Math.Sin(a) * ry).Turned(turn);
            }
            return p;
        }

        public void Dot(Pt c, float r, Ink colour, bool outlined = true, int n = 10)
        {
            var e = Ellipse(c, r, r, n);
            if (outlined) Outlined(e, c, colour); else Fill(e, c, colour);
        }

        public static Pt[] Curve(Pt a, Pt b, Pt c, Pt d, int n)
        {
            var p = new Pt[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1), u = 1 - t;
                p[i] = a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t);
            }
            return p;
        }
    }
}
