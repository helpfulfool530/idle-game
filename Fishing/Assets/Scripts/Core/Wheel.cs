using System;

namespace Fishing.Core
{
    /// <summary>
    /// The thirty steps of the friction brake. Steps 1 to 29 go evenly from almost free to a little above what the weakest part of the tackle holds, and at 30 the reel is locked: it
    /// holds with all the force it has. A reel that is weaker than the leader spreads its own force over the steps.
    /// </summary>
    public static class Wheel
    {
        public const int Steps = 30; const float Above = 1.16f;
        /// <summary>What a locked reel is written down as.</summary>
        public const float Locked = 9;
        /// <summary>The share of what the weakest part bears at step 29, for a reel that holds so many times that at most.</summary>
        static float Top(float most) => Math.Min(Above, most);
        public static float Share(int step, float most) => step >= Steps ? Locked : Top(most) * Math.Max(1, step) / (Steps - 1);
        public static int Step(float share, float most) => share >= Locked ? Steps : Math.Clamp((int)Math.Round(share / Top(most) * (Steps - 1)), 1, Steps - 1);
    }
}
