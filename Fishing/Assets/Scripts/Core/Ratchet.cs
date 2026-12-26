using System;

namespace Fishing.Core
{
    /// <summary>
    /// How a reel sounds while its brake gives line. The spool clicks so often for each metre: a creep is heard click by click, and in a hard run they flow together into a
    /// scream that rises with the speed. It counts metres, not frames, and so sounds alike on every computer.
    /// </summary>
    public sealed class Ratchet
    {
        /// <summary>Clicks for each metre of line, and how many a second the recorded row of them has.</summary>
        public const float PerMetre = 36, Loop = 40;
        /// <summary>Metres a second, evened out a little. How high and how loud the row of clicks is played, and how loud a single one.</summary>
        public float Speed, Pitch = 0.5f, Loud, Single; float due;
        public float Rate => Speed * PerMetre;

        /// <summary>Goes on by a moment in which the line ran out at some speed. Gives back how many single clicks fall into it.</summary>
        public int Step(float dt, float speed)
        {
            Speed += (speed - Speed) * (1 - (float)Math.Exp(-dt / 0.05f)); if (speed <= 0 && Speed < 0.02f) Speed = 0;
            float flow = M.Smooth(13, 21, Rate), swell = M.Clamp01(Speed / 3); Pitch = M.Clamp(Rate / Loop, 0.3f, 3); Loud = flow * (0.20f + 0.34f * swell); Single = 1 - flow;
            due += Rate * dt; int n = (int)due; due -= n; return Single > 0.02f ? n : 0;
        }
    }
}
