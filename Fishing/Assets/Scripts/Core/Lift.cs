using System;

namespace Fishing.Core
{
    /// <summary>
    /// The rod going up and down, as arms with a rod and a fish in them do it: it starts softly and ends softly, a heavy fish makes it slow, and only the strike starts at once.
    /// It goes down no faster than the fish takes up the line, so that the line stays tight.
    /// </summary>
    public sealed class Lift
    {
        /// <summary>Seconds all the way up and all the way down, without weight. With as much as the rod bears, up takes 1.8 times as long and down 1.4 times.</summary>
        public const float Up = 0.65f, Down = 1f; const float Tick = 1 / 240f, Strikes = 4.5f;
        /// <summary>0 low, 1 raised.</summary>
        public float At { get; private set; }
        float speed, bears, left;

        /// <param name="load">How much of what the rod bears hangs on it.</param>
        /// <param name="loose">Metres of line that hang loose.</param>
        /// <param name="strikes">It is a strike: the first half goes at once.</param>
        public float Step(float dt, bool raise, float load = 0, float loose = 0, bool strikes = false)
        {
            left = Math.Min(left + dt, 0.25f);
            while (left >= Tick)
            {
                left -= Tick; bears += (M.Clamp01(load) - bears) * Tick * 6; float time = raise ? Up * (1 + 0.8f * bears) : Down * (1 + 0.4f * bears), gains = 4 / (time * time), way = (raise ? 1 : 0) - At;
                // As fast as it may be here, so that it still comes to rest softly at the end.
                float to = Math.Sign(way) * MathF.Sqrt(2 * gains * Math.Abs(way)); if (!raise) to *= M.Clamp01(1 - loose / 0.25f); bool slows = to * speed < 0 || Math.Abs(to) < Math.Abs(speed);
                if (raise && strikes && At < 0.45f) speed = Math.Max(speed, Strikes); else { float by = gains * (slows ? 2.5f : 1) * Tick; speed += M.Clamp(to - speed, -by, by); }
                At += speed * Tick; if (At <= 0 && speed < 0 || At >= 1 && speed > 0) { At = M.Clamp01(At); speed = 0; }
            }
            return At;
        }
    }
}
