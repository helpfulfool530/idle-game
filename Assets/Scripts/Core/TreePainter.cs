using System;
using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>
    /// Draws a tree from the size of its parts, so growth shows in the picture as it happens.
    /// The root sits at (0,0); a full-grown tree is about 500 units tall.
    /// </summary>
    public enum Cover { Grass, Frost, Snow }

    public static class TreePainter
    {
        // Beyond these the picture is full, and more would only make it slower to draw.
        const int MostBranches = 26, MostSprigs = 125;
        const float Golden = 0.61803399f;

        sealed class Look
        {
            public float Height, Width, TopWidth, Lean;
            /// <summary>Lowest and highest place a branch may grow, as a share of the trunk.</summary>
            public float Low, High;
            /// <summary>Branch length by place on the trunk (0 low, 1 high), as a share of trunk height.</summary>
            public Func<float, float> Reach;
            /// <summary>Branch angle above the horizon, in radians.</summary>
            public Func<float, float> Angle;
            /// <summary>How far the branch tip bends down (positive) or up.</summary>
            public float Droop;
            public int Bark, BarkDark;
            public int[] Leaf;
            public float LeafSize;
        }

        static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["pine"] = new Look
            {
                Height = 490, Width = 21, TopWidth = 2.5f, Lean = 8, Low = 0.2f, High = 0.98f,
                Reach = h => 0.42f * (1 - h) + 0.05f, Angle = h => 0.05f + 0.75f * h, Droop = 0.10f,
                Bark = 0xA2623A, BarkDark = 0x7A4326, Leaf = new[] { 0x2F6B3C, 0x3F8048, 0x24563A }, LeafSize = 27,
            },
            ["birch"] = new Look
            {
                Height = 480, Width = 14, TopWidth = 2, Lean = 20, Low = 0.32f, High = 0.97f,
                Reach = h => 0.32f * (float)Math.Sin(Math.PI * (0.22 + 0.7 * h)), Angle = h => 0.65f + 0.4f * h, Droop = 0.12f,
                Bark = 0xF1E9D6, BarkDark = 0xC9BFA8, Leaf = new[] { 0x9DB53A, 0x8CAB3C, 0x7E9C36, 0xAABD52 }, LeafSize = 20,
            },
            ["oak"] = new Look
            {
                Height = 335, Width = 40, TopWidth = 4, Lean = -14, Low = 0.36f, High = 0.98f,
                Reach = h => 0.62f - 0.27f * h, Angle = h => 0.12f + 1.0f * h, Droop = -0.10f,
                Bark = 0x8B6B48, BarkDark = 0x66492F, Leaf = new[] { 0x5E8C3A, 0x4B7A35, 0x7BA045 }, LeafSize = 29,
            },
            ["willow"] = new Look
            {
                Height = 370, Width = 28, TopWidth = 3, Lean = 26, Low = 0.55f, High = 1f,
                Reach = h => 0.60f - 0.22f * h, Angle = h => 0.75f + 0.45f * h, Droop = 0.34f,
                Bark = 0x9A8258, BarkDark = 0x705A3A, Leaf = new[] { 0x8FAF5A, 0xA9BF6C, 0x76994E }, LeafSize = 17,
            },
            ["yew"] = new Look
            {
                Height = 375, Width = 56, TopWidth = 7, Lean = 6, Low = 0.26f, High = 1f,
                Reach = h => 0.66f * (float)Math.Sqrt(Math.Max(0, 1 - h * h * 0.72)), Angle = h => 0.08f + 0.95f * h, Droop = 0.04f,
                Bark = 0x9B4F3A, BarkDark = 0x6E3227, Leaf = new[] { 0x1F4D3A, 0x2B5E43, 0x183E33 }, LeafSize = 27,
            },
        };

        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
            }
        }

        static float Spread(int i, float start = 0.5f) { float v = start + i * Golden; return v - (float)Math.Floor(v); }

        /// <summary>0 to 1: how much of its full height a trunk of this level has.</summary>
        static float Stature(int trunk) => trunk <= 0 ? 0 : 0.10f + 0.90f * (1 - (float)Math.Exp(-(trunk - 1) / 13f));

        /// <summary>How tall the picture of this tree stands.</summary>
        public static float HeightOf(int species, Shape t) => Looks[Species.All[species].Id].Height * Stature(t.Trunk);

        /// <summary>Half the breadth of the trunk where it meets the ground.</summary>
        public static float FootOf(int species, Shape t) => Looks[Species.All[species].Id].Width * (0.09f + 0.91f * Math.Min(1.15f, t.Trunk / 40f)) * 1.75f;

        /// <summary>What the picture shows, in whole steps, so it is only redrawn when a step is passed.</summary>
        public struct Shape
        {
            public int Trunk, Branches, Leaves, Roots, Fruit;
            /// <summary>0 in summer to 10 when the leaves have turned and mostly fallen.</summary>
            public int Autumn;

            public Shape(double[] size, double seeds, double autumn)
            {
                Trunk = 1 + (int)(39 * (1 - Math.Exp(-size[1] / 70)));
                Branches = 1 + (int)(36 * (1 - Math.Exp(-size[2] / 60)));
                Leaves = 1 + (int)(86 * (1 - Math.Exp(-size[3] / 90)));
                Roots = 3 + (int)(15 * (1 - Math.Exp(-size[0] / 55)));
                Fruit = Math.Min(26, (int)Math.Ceiling(seeds / 2));
                Autumn = (int)Math.Round(10 * Math.Max(0, Math.Min(1, autumn)));
            }
        }

        public static void Tree(InkMesh m, int species, Shape t)
        {
            var sp = Species.All[species];
            var look = Looks[sp.Id];

            float grown = Stature(t.Trunk);
            float height = look.Height * grown;
            float girth = look.Width * (0.09f + 0.91f * Math.Min(1.15f, t.Trunk / 40f));
            float top = Math.Min(girth * 0.6f, look.TopWidth * (0.4f + 0.6f * grown));

            var trunk = InkMesh.Curve(new Pt(0, -4), new Pt(look.Lean * grown, height * 0.35f),
                new Pt(-look.Lean * grown, height * 0.7f), new Pt(look.Lean * 0.4f * grown, height), 22);
            // Flared at the root, then a slow taper.
            float Girth(float s) => top + (girth - top) * (float)Math.Pow(1 - s, 0.85) + girth * 0.75f * (float)Math.Pow(Math.Max(0, 1 - s * 7), 2);

            // One for one while the tree is young, then every other one.
            int branches = Math.Min(t.Branches <= 14 ? t.Branches : 14 + (t.Branches - 14) / 2, MostBranches);
            int sprigs = Math.Min(t.Leaves + t.Leaves / 2, MostSprigs);
            var paths = new List<Pt[]>();
            Ink bark = new Ink(look.Bark), dark = new Ink(look.BarkDark);

            for (int i = 0; i < branches; i++)
            {
                float h = Spread(i, 0.62f), place = look.Low + (look.High - look.Low) * h;
                Pt at = Along(trunk, place);
                int side = i % 2 == 0 ? 1 : -1;
                float length = height * look.Reach(h) * (0.85f + 0.3f * Hash(i, species));
                length = Math.Max(length, 16 * Math.Min(1, height / 50));
                float angle = look.Angle(h) + 0.3f * (Hash(i, species + 9) - 0.5f);
                Pt dir = new Pt((float)Math.Cos(angle) * side, (float)Math.Sin(angle));
                Pt end = at + dir * length + new Pt(0, -look.Droop * length);
                var path = InkMesh.Curve(at, at + dir * (length * 0.4f), at + dir * (length * 0.8f), end, 9);
                paths.Add(path);
                float thick = Math.Max(1.1f, Math.Min(Girth(place) * 0.5f, 0.9f + length * 0.032f));
                Func<float, float> w = s => thick * (1 - 0.78f * s);
                m.Stroke(path, w, InkMesh.Outline, m.Pen);
                m.Stroke(path, w, bark);
            }

            m.Stroke(trunk, Girth, InkMesh.Outline, m.Pen * 1.25f);
            m.Dot(trunk[trunk.Length - 1], top * 0.95f, bark);
            m.Stroke(trunk, Girth, bark);
            m.Stroke(trunk, Girth, dark.Fade(0.55f), 0, -1, -0.35f);
            Bark(m, sp.Id, trunk, Girth, girth, height, dark);

            if (sp.Autumn != 0) sprigs = (int)(sprigs * (1 - 0.95 * Math.Max(0, t.Autumn - 5) / 5.0)); // a few hang on into winter
            if (sprigs > 0) Leaves(m, sp, look, paths, trunk, sprigs, grown, species, t.Autumn / 10f);
            Fruit(m, sp.Id, t.Fruit, paths, grown);
        }

        static Pt Along(Pt[] path, float s)
        {
            float f = Math.Max(0, Math.Min(1, s)) * (path.Length - 1);
            int i = Math.Min(path.Length - 2, (int)f);
            return Pt.Lerp(path[i], path[i + 1], f - i);
        }

        static void Bark(InkMesh m, string id, Pt[] trunk, Func<float, float> width, float girth, float height, Ink dark)
        {
            if (girth < 3.5f) return;
            if (id == "birch")
            {
                int n = (int)(height / 13);
                for (int i = 0; i < n; i++)
                {
                    float s = (i + 0.3f + 0.5f * Hash(i, 3)) / n, w = width(s);
                    Pt p = Along(trunk, s);
                    float a = -0.95f + 1.1f * Hash(i, 4), b = Math.Min(0.95f, a + 0.45f + 0.5f * Hash(i, 5));
                    m.Line(p + new Pt(a * w, 0), p + new Pt(b * w, 0.8f), 1.2f + 1.5f * Hash(i, 6), new Ink(0x3A2C22));
                }
                return;
            }
            // Long broken pen strokes that follow the trunk.
            int lines = Math.Max(2, (int)(girth / (id == "yew" ? 6.5f : 5f)));
            for (int i = 0; i < lines; i++)
            {
                float across = -0.75f + 1.5f * (i + 0.5f) / lines;
                for (float s = 0.02f + 0.05f * Hash(i, 1); s < 0.88f;)
                {
                    float len = (id == "pine" ? 0.035f : id == "yew" ? 0.2f : 0.09f) * (0.6f + 0.8f * Hash(i, (int)(s * 997)));
                    var stroke = new Pt[5];
                    for (int k = 0; k < 5; k++)
                    {
                        float q = s + len * k / 4f;
                        float wobble = id == "pine" ? 0 : 0.10f * (float)Math.Sin(q * 40 + i * 2);
                        stroke[k] = Along(trunk, q) + new Pt((across + wobble) * width(q), 0);
                    }
                    m.Stroke(stroke, q => 0.9f * (float)Math.Sin(Math.PI * (0.1 + 0.8 * q)), dark.Shade(0.75f));
                    s += len + 0.035f + 0.04f * Hash(i, (int)(s * 991) + 7);
                }
            }
        }

        static void Leaves(InkMesh m, Species sp, Look look, List<Pt[]> paths, Pt[] trunk, int sprigs, float grown, int seed, float autumn)
        {
            string id = sp.Id;
            float size = look.LeafSize * (0.5f + 0.5f * grown);
            int crown = Math.Min(id == "willow" ? 7 : 5, sprigs / 5);
            if (id == "willow") sprigs = sprigs * 3 / 4; // each of hers is a whole strand
            for (int j = -crown; j < sprigs; j++)
            {
                Pt at, dir;
                if (j < 0) // the crown at the very top of the trunk
                {
                    at = trunk[trunk.Length - 1];
                    dir = new Pt(0, 1).Turned(j == -1 ? 0 : (j % 2 == 0 ? 0.45f : -0.45f) * ((1 - j) / 2));
                }
                else if (paths.Count == 0) { at = trunk[trunk.Length - 1]; dir = new Pt(0, 1).Turned((Hash(j, 2) - 0.5f) * 2); }
                else
                {
                    var path = paths[j % paths.Count];
                    // The first sprig on a branch sits at its tip; later ones fill in toward the trunk.
                    int turn = j / paths.Count;
                    float s = turn == 0 ? 1 : 0.26f + 0.68f * Spread(turn, 0.1f + 0.3f * Hash(j % paths.Count, 8));
                    at = Along(path, s);
                    dir = (Along(path, s) - Along(path, s - 0.15f)).Unit;
                }
                var tint = new Ink(look.Leaf[(int)(Hash(j, seed + 20) * look.Leaf.Length)]);
                if (sp.Autumn != 0) // each leaf turns in its own time
                    tint = Ink.Blend(tint, new Ink(sp.Autumn).Shade(0.85f + 0.3f * Hash(j, 52)), Math.Max(0, Math.Min(1, autumn * 2.4f - Hash(j, 51))));
                float lean = (Hash(j, 11) - 0.5f) * 0.9f, k = size * (0.85f + 0.3f * Hash(j, 12));
                switch (id)
                {
                    case "pine": PineTuft(m, at, dir.Turned(lean), k, tint); break;
                    case "yew":
                        YewFrond(m, at, dir.Turned(lean + 0.85f), k * 0.9f, tint.Shade(0.88f));
                        YewFrond(m, at, dir.Turned(lean - 0.85f), k * 0.9f, tint);
                        YewFrond(m, at, dir.Turned(lean), k, tint.Shade(1.1f));
                        break;
                    case "willow": WillowStrand(m, j < 0 ? at + new Pt(9 * grown * (j % 2 == 0 ? 1 : -1) * ((-j) / 2), -2) : at, k, tint, j, grown); break;
                    case "oak":
                        OakLeaf(m, at, dir.Turned(lean + 1.0f), k, tint.Shade(0.88f));
                        OakLeaf(m, at, dir.Turned(lean - 1.0f), k, tint);
                        OakLeaf(m, at, dir.Turned(lean), k, tint.Shade(1.08f));
                        break;
                    default:
                        BirchLeaf(m, at, dir.Turned(lean + 1.15f), k, tint.Shade(0.9f));
                        BirchLeaf(m, at, dir.Turned(lean - 1.15f), k, tint);
                        BirchLeaf(m, at, dir.Turned(lean), k, tint.Shade(1.08f));
                        break;
                }
            }
        }

        static void PineTuft(InkMesh m, Pt at, Pt dir, float size, Ink tint)
        {
            const int needles = 7;
            var p = new List<Pt> { at - dir * (size * 0.12f) };
            for (int i = 0; i < needles; i++)
            {
                float a = -1.35f + 2.7f * i / (needles - 1);
                if (i > 0) p.Add(at + dir.Turned(a - 1.35f / (needles - 1)) * (size * 0.52f));
                p.Add(at + dir.Turned(a) * (size * (1f - 0.12f * Math.Abs(a))));
            }
            Pt c = at + dir * (size * 0.15f);
            m.Outlined(p, c, tint, m.Pen * 0.75f);
            for (int i = 1; i < needles; i += 2)
            {
                float a = -1.35f + 2.7f * i / (needles - 1);
                m.Line(at + dir.Turned(a) * (size * 0.2f), at + dir.Turned(a) * (size * 0.8f), 1f, tint.Shade(1.55f));
            }
        }

        static void YewFrond(InkMesh m, Pt at, Pt dir, float size, Ink tint)
        {
            const int pairs = 4;
            var left = new List<Pt>(); var right = new List<Pt>();
            for (int i = 0; i < pairs; i++)
            {
                float s = -0.25f + i * 0.3f, w = 0.46f - 0.07f * i;
                Pt spine = at + dir * (size * s), next = at + dir * (size * (s + 0.24f));
                left.Add(spine + dir.Left * (size * 0.13f)); left.Add(next + dir.Left * (size * w));
                right.Add(spine - dir.Left * (size * 0.13f)); right.Add(next - dir.Left * (size * w));
            }
            left.Add(at + dir * (size * 1.12f));
            right.Reverse();
            left.AddRange(right);
            Pt c = at + dir * (size * 0.3f);
            m.Outlined(left, c, tint, m.Pen * 0.75f);
            m.Line(at - dir * (size * 0.2f), at + dir * (size * 0.95f), 1.1f, tint.Shade(1.8f));
        }

        static void BirchLeaf(InkMesh m, Pt at, Pt dir, float size, Ink tint)
        {
            Pt n = dir.Left, b = at + dir * (size * 0.15f);
            var p = new[]
            {
                b, b + dir * (size * 0.12f) + n * (size * 0.27f), b + dir * (size * 0.4f) + n * (size * 0.29f), b + dir * (size * 0.72f) + n * (size * 0.13f),
                b + dir * size,
                b + dir * (size * 0.72f) - n * (size * 0.13f), b + dir * (size * 0.4f) - n * (size * 0.29f), b + dir * (size * 0.12f) - n * (size * 0.27f),
            };
            m.Outlined(p, b + dir * (size * 0.35f), tint, m.Pen * 0.75f);
            m.Line(b, b + dir * (size * 0.8f), 1f, tint.Shade(0.6f));
        }

        static void OakLeaf(InkMesh m, Pt at, Pt dir, float size, Ink tint)
        {
            Pt n = dir.Left;
            // Along and across, one side; mirrored for the other.
            float[] a = { 0.12f, 0.26f, 0.38f, 0.44f, 0.60f, 0.68f, 0.84f, 0.94f }, w = { 0.05f, 0.19f, 0.17f, 0.10f, 0.29f, 0.15f, 0.25f, 0.13f };
            var p = new List<Pt> { at };
            for (int i = 0; i < a.Length; i++) p.Add(at + dir * (size * a[i]) + n * (size * w[i]));
            p.Add(at + dir * size);
            for (int i = a.Length - 1; i >= 0; i--) p.Add(at + dir * (size * a[i]) - n * (size * w[i]));
            m.Outlined(p, at + dir * (size * 0.55f), tint, m.Pen * 0.75f);
            m.Line(at, at + dir * (size * 0.85f), 1f, tint.Shade(1.5f));
        }

        static void WillowStrand(InkMesh m, Pt at, float size, Ink tint, int j, float grown)
        {
            float length = (70 + 95 * Hash(j, 31)) * grown;
            length = Math.Min(length, at.Y - 12);
            if (length < 10) length = 10;
            float sway = (Hash(j, 32) - 0.5f) * 26 * grown;
            var strand = InkMesh.Curve(at, at + new Pt(sway * 0.6f, 5), at + new Pt(sway, -length * 0.5f), at + new Pt(sway * 0.8f, -length), 6);
            m.Stroke(strand, _ => 0.8f, new Ink(0x5C5A2C));
            int leaves = Math.Max(2, (int)(length / 15));
            for (int i = 0; i < leaves; i++)
            {
                Pt p = Along(strand, (i + 0.6f) / leaves);
                Pt dir = new Pt(i % 2 == 0 ? 0.55f : -0.55f, -1).Unit, n = dir.Left;
                float s = size * (0.8f + 0.3f * Hash(i, j));
                var leaf = new[] { p, p + dir * (s * 0.4f) + n * (s * 0.15f), p + dir * s, p + dir * (s * 0.4f) - n * (s * 0.15f) };
                m.Outlined(leaf, p + dir * (s * 0.4f), i % 3 == 0 ? tint.Shade(1.12f) : tint, m.Pen * 0.55f);
            }
        }

        /// <summary>Cones, acorns, berries and catkins show the sugar laid up in seeds.</summary>
        static void Fruit(InkMesh m, string id, int n, List<Pt[]> paths, float grown)
        {
            if (paths.Count == 0) return;
            for (int i = 0; i < n; i++)
            {
                var path = paths[(i * 7 + 3) % paths.Count];
                Pt p = Along(path, 0.45f + 0.5f * Spread(i, 0.3f)) + new Pt(0, -7 * grown);
                float r = 5.5f * (0.5f + 0.5f * grown);
                switch (id)
                {
                    case "pine":
                        var cone = InkMesh.Ellipse(p, r * 0.95f, r * 1.7f, 10);
                        m.Outlined(cone, p, new Ink(0xC98A3C));
                        m.Line(p + new Pt(-r * 0.7f, r * 0.5f), p + new Pt(r * 0.7f, r * 0.9f), 1, InkMesh.Outline);
                        m.Line(p + new Pt(-r * 0.8f, -r * 0.5f), p + new Pt(r * 0.8f, 0), 1, InkMesh.Outline);
                        break;
                    case "oak":
                        m.Outlined(InkMesh.Ellipse(p, r * 0.85f, r * 1.3f, 10), p, new Ink(0xD9A441));
                        m.Outlined(InkMesh.Ellipse(p + new Pt(0, r * 0.9f), r * 1.1f, r * 0.55f, 10), p + new Pt(0, r * 0.9f), new Ink(0x7A5530));
                        break;
                    case "yew":
                        m.Dot(p, r * 1.05f, new Ink(0xC8322B));
                        m.Dot(p + new Pt(-r * 0.3f, r * 0.3f), r * 0.25f, new Ink(0xFFE9D0), false, 6);
                        break;
                    case "willow":
                        m.Outlined(InkMesh.Ellipse(p, r * 0.6f, r * 1.5f, 10), p, new Ink(0xE8D27A));
                        break;
                    default: // birch catkins hang in pairs
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Pt c = p + new Pt(side * r * 0.65f, -r * 1.5f - side * r * 0.3f);
                            m.Outlined(InkMesh.Ellipse(c, r * 0.5f, r * 1.7f, 10), c, new Ink(0xC59A45));
                            for (int k = -1; k <= 1; k++) m.Line(c + new Pt(-r * 0.4f, k * r * 0.8f - r * 0.2f), c + new Pt(r * 0.4f, k * r * 0.8f), 0.9f, new Ink(0x7A5530));
                        }
                        break;
                }
            }
        }

        /// <summary>Roots in the earth below. Threads of fungus join them once the gift is had.</summary>
        public static void Roots(InkMesh m, int count, int fungus, int species)
        {
            var look = Looks[Species.All[species].Id];
            Ink bark = Ink.Blend(new Ink(look.Bark), new Ink(0xD9B98A), 0.45f);
            float grown = (count - 2) / 16f;
            for (int pass = 0; pass < 2; pass++)
                for (int i = count - 1; i >= 0; i--)
                {
                    float side = i == 0 ? 0.08f : (i % 2 == 0 ? 1 : -1) * (0.25f + 0.75f * Spread(i, 0.2f));
                    float reach = (26 + 230 * grown) * Math.Abs(side) * (0.75f + 0.4f * Hash(i, 61));
                    float deep = -(34 + (30 + 62 * grown) * (1.15f - 0.75f * Math.Abs(side)) * (0.8f + 0.3f * Hash(i, 62)));
                    deep = Math.Max(deep, -124);
                    Pt end = new Pt(Math.Sign(side) * reach, deep);
                    var path = InkMesh.Curve(new Pt(side * 5, -2), new Pt(end.X * 0.22f, deep * 0.45f), new Pt(end.X * 0.6f, deep * 0.62f), end, 12);
                    float thick = 1.3f + 5.5f * grown * (1 - 0.35f * Hash(i, 63));
                    Func<float, float> w = s => thick * (1 - 0.86f * s);
                    if (pass == 0)
                    {
                        for (int k = 0; k < 4; k++) // fine roots
                        {
                            Pt at = Along(path, 0.45f + 0.14f * k);
                            Pt tip = at + new Pt((Hash(i, 70 + k) - 0.5f) * 26, -6 - 12 * Hash(i, 80 + k)) * (0.5f + 0.5f * grown);
                            m.Line(at, tip, 1.6f, bark);
                            if (fungus > 0) m.Line(tip, tip + new Pt((Hash(i, 90 + k) - 0.5f) * 34, -4 - 10 * Hash(i, 95 + k)), 0.9f + 0.1f * fungus, new Ink(0xF6E7B0, 0.85f));
                        }
                        m.Stroke(path, w, InkMesh.Outline, m.Pen);
                    }
                    else m.Stroke(path, w, bark);
                }
        }

        /// <summary>The knoll it grows on, with the seed in the earth beneath and flowers that come with age.</summary>
        public static void Ground(InkMesh m, int stage, bool showSeed, float halfWidth, float depth, Cover cover = Cover.Grass)
        {
            var knoll = new List<Pt>();
            const int n = 28;
            for (int i = 0; i <= n; i++)
            {
                float x = -halfWidth + 2 * halfWidth * i / n;
                knoll.Add(new Pt(x, -46 * (float)Math.Pow(Math.Abs(x) / halfWidth, 1.7) + 2.5f * (float)Math.Sin(x * 0.045)));
            }
            var body = new List<Pt>(knoll) { new Pt(halfWidth, -depth), new Pt(-halfWidth, -depth) };
            m.Outlined(body, new Pt(0, -depth * 0.8f), new Ink(cover == Cover.Snow ? 0xEEF2F6 : cover == Cover.Frost ? 0xB4C8B4 : 0x6F8F3E), m.Pen * 1.3f);

            // Earth under the turf, with a scalloped edge.
            var earth = new List<Pt>();
            for (int i = 0; i <= n; i++) earth.Add(knoll[i] + new Pt(0, -30 - 5 * (float)Math.Abs(Math.Sin(i * 1.3))));
            earth.Add(new Pt(halfWidth + 3, -depth)); earth.Add(new Pt(-halfWidth - 3, -depth));
            m.Outlined(earth, new Pt(0, -depth * 0.9f), new Ink(0x7A4E2E));
            for (int i = 0; i < 46; i++)
            {
                float x = -halfWidth + 2 * halfWidth * Spread(i), y = -92 - (depth - 96) * Hash(i, 40);
                if (showSeed && Math.Abs(x) < 34 && y > -110) continue;
                m.Line(new Pt(x, y), new Pt(x + 7, y + 1), 1.6f, new Ink(0x5A3620));
            }

            for (int i = 0; i < 70; i++) // blades of grass
            {
                float x = -halfWidth * 0.98f + 1.96f * halfWidth * Spread(i, 0.2f);
                Pt p = new Pt(x, -46 * (float)Math.Pow(Math.Abs(x) / halfWidth, 1.7) - 3 - 20 * Hash(i, 41));
                m.Line(p, p + new Pt(3 * (Hash(i, 42) - 0.5f) * 3, 8), 1.4f, new Ink(0x3F6328));
            }

            if (cover != Cover.Grass) return; // the flowers sleep
            int[] petals = { 0xC8322B, 0x2F4E9E, 0xF3EBD8, 0xE2B33C };
            for (int i = 0; i < stage * 9; i++)
            {
                float x = -halfWidth * 0.95f + 1.9f * halfWidth * Spread(i, 0.37f);
                Pt root = new Pt(x, -46 * (float)Math.Pow(Math.Abs(x) / halfWidth, 1.7) - 6 - 18 * Hash(i, 43));
                Pt head = root + new Pt(0, 11 + 9 * Hash(i, 44));
                m.Line(root, head, 1.5f, new Ink(0x35551F));
                for (int k = 0; k < 5; k++)
                    m.Dot(head + new Pt(0, 3.3f).Turned(k * 1.2566f), 2.1f, new Ink(petals[i % 4]), true, 6);
                m.Dot(head, 1.7f, new Ink(petals[(i + 3) % 4]), false, 6);
            }

            if (showSeed)
            {
                Pt c = new Pt(0, -66);
                for (int i = 0; i < 12; i++) // it shines a little, waiting
                {
                    Pt d = new Pt(0, 1).Turned(i * 0.5236f);
                    m.Line(c + d * 27, c + d * (i % 2 == 0 ? 41 : 35), 2, new Ink(0xE2B33C));
                }
                var seed = new List<Pt>();
                for (int i = 0; i < 18; i++)
                {
                    double a = i * Math.PI / 9;
                    float r = 13 + 6 * (float)Math.Max(0, Math.Sin(a));
                    seed.Add(c + new Pt((float)Math.Cos(a) * 11, (float)Math.Sin(a) * r));
                }
                m.Outlined(seed, c, new Ink(0xC98A3C), 2);
                m.Stroke(InkMesh.Curve(c + new Pt(-5, -5), c + new Pt(-7, 3), c + new Pt(-4, 9), c + new Pt(-1, 13), 6), _ => 1.3f, new Ink(0xF6D79A));
            }
        }
    }
}
