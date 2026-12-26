using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fishing.Core
{
    /// <summary>
    /// The echo sounder at the stern. Every ping tells how deep it is under the boat, how hard the bottom is, and that something swims in the cone of its sound: at which depth, and
    /// roughly how large. It never tells which kind. A fish that the boat glides over draws an arch, because it is farther away at the edge of the cone than in its middle.
    /// </summary>
    public sealed class Sounder
    {
        public struct Mark { public float Deep, Strong; }
        public struct Echo { public float Deep, Hard, Plants; public List<Mark> Marks; }

        /// <summary>Seconds between two pings, and how far the cone opens for every metre of water.</summary>
        public const float Every = 0.14f, Cone = 0.33f;
        /// <summary>The last echo.</summary>
        public Echo Last { get; private set; } public int Pings { get; private set; }
        readonly World world; readonly Rand r = new Rand(71); float wait; double time;

        public Sounder(World world) { this.world = world; }

        static float Hash(int a, int b, int c) { unchecked { uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2246822519u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF; } }

        /// <summary>True when there is a new echo.</summary>
        public bool Step(float dt, Boat boat)
        {
            time += dt; if ((wait -= dt) > 0) return false; wait = Math.Max(0, wait + Every); Pings++; var under = boat.At - boat.Bow * 1.6f; float bed = Lake.Depth(under); var marks = new List<Mark>();
            for (int i = 0; i < world.Shoals.All.Count && bed > 0.5f; i++)
            {
                var s = world.Shoals.All[i]; float reach = 0.4f + Cone * bed; if (s.Fish.Count == 0 || Vector2.Distance(s.At, under) > reach + 4) continue; float wide = s.Fish.Count == 1 ? 0.2f : 0.5f + 0.24f * (float)Math.Sqrt(s.Fish.Count);
                for (int f = 0; f < s.Fish.Count && marks.Count < 40; f++)
                {
                    // Each fish keeps a place of its own in the shoal, and wanders around it.
                    float a = 6.283f * Hash(i, f, 1) + (float)time * (0.05f + 0.1f * Hash(i, f, 2)), out_ = wide * (float)Math.Sqrt(Hash(i, f, 3)); var at = s.At + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * out_; float up = (Hash(i, f, 4) - 0.5f) * Math.Min(1.4f, 0.3f + 0.2f * wide) * (s.Kind.Layer == Layer.Bottom ? 0.5f : 1), deep = M.Clamp(s.Depth + up, 0.2f, bed - 0.05f);
                    float off = Vector2.Distance(at, under), cone = 0.35f + Cone * deep; if (off > cone || deep < 0.45f) continue;
                    // How strong the echo is says little about the size: a fish that turns its side sounds large.
                    marks.Add(new Mark { Deep = (float)Math.Sqrt(deep * deep + off * off), Strong = M.Clamp01((0.25f + 0.32f * (float)Math.Pow(s.Fish[f], 0.4)) * (0.65f + 0.7f * Hash(i, f, 5)) * (1 - 0.6f * Sq(off / cone)) * r.Range(0.8f, 1.15f)) });
                }
            }
            // Bubbles and drifting leaves.
            if (r.Next() < 0.02f && bed > 1) marks.Add(new Mark { Deep = r.Range(0.4f, bed), Strong = r.Range(0.1f, 0.3f) });
            Last = new Echo { Deep = bed, Hard = Lake.BottomAt(under.X, under.Y) switch { Bottom.Silt => 0.25f, Bottom.Sand => 0.55f, Bottom.Gravel => 0.8f, _ => 1 }, Plants = Lake.Weed(under.X, under.Y), Marks = marks }; return true;
        }
        static float Sq(float x) => x * x;

        public static string Ground(float hard) => hard < 0.4f ? "soft" : hard < 0.7f ? "firm" : "hard";
    }
}
