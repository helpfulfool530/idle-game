using System;

namespace Fishing.Core
{
    /// <summary>
    /// A cast as the arms do it. While the button is held the rod is drawn back a little. Let go, it goes the rest of the way back and whips ahead, and in the middle of that
    /// stroke, where its tip is fastest, the line leaves. A full throw takes longer than a lob under the dock.
    /// </summary>
    public sealed class Swing
    {
        /// <summary>How far the rod is behind the angler, how far it is swung ahead (see <see cref="Arms.RodAt"/>), and how hard the stroke bends it: each 0 to 1.</summary>
        public float Back, Forward, Bends;
        /// <summary>Let go, and the line is still on the reel. With which power.</summary>
        public bool Under { get; private set; } public float Power { get; private set; }
        /// <summary>Seconds since the line left.</summary>
        public float Gone { get; private set; } = 99;
        float since = -1, from;

        /// <summary>Seconds from letting go until the line leaves, and how long the stroke ahead lasts.</summary>
        public static float Wait(float power) => 0.6f + 0.7f * M.Clamp01((power - 0.1f) / 0.9f); static float Stroke(float power) => 0.34f - 0.08f * power;
        static float Far(float power) => 0.62f + 0.38f * power;

        /// <summary>The button is let go.</summary>
        public void Let(float power) { Power = M.Clamp(power, 0.1f, 1); Under = true; since = 0; from = Back; }
        /// <summary>Something came between: the rod sinks back.</summary>
        public void Drop() { Under = false; if (since >= 0 && since < Wait(Power)) since = -1; }

        /// <summary>Goes on by a moment, while the button is held with so much power, or not (0). True in the moment in which the line leaves.</summary>
        public bool Step(float dt, float drawn)
        {
            Gone += dt;
            if (since < 0) { float to = drawn > 0 ? 0.10f + 0.22f * M.Smooth(0, 1, drawn) : 0; Back += (to - Back) * (1 - (float)Math.Exp(-dt * 7)); if (Back < 0.001f) Back = 0; Forward = Bends = 0; return false; }
            float before = since; since += dt; float leaves = Wait(Power), stroke = Stroke(Power), starts = leaves - stroke / 2, far = Far(Power);
            if (since < starts) { Back = from + (far - from) * M.Smooth(0, 1, since / starts); Forward = 0; Bends = 0; }
            else
            {
                float x = (since - starts) / stroke; Back = far * (1 - M.Smooth(0, 1, x)); Bends = x < 1 ? (float)Math.Sin(Math.PI * M.Clamp01(x)) * (0.35f + 0.65f * Power) : 0;
                // It follows through, and comes up again.
                float throws = x < 1 ? M.Smooth(0.35f, 1, x) : 1 - M.Smooth(0, 1, (since - starts - stroke) / 0.55f); Forward = (float)(Math.Asin(M.Clamp01(throws)) / Math.PI);
                if (since > starts + stroke + 0.55f) { since = -1; Back = Forward = 0; }
            }
            if (!Under || before >= leaves || leaves > (since < 0 ? 99 : since)) return false;
            Under = false; Gone = 0; return true;
        }
    }
}
