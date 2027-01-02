using System.Diagnostics;
using UnityEngine;

namespace LiberSeminum
{
    /// <summary>
    /// The time between two pictures. Unity reckons it from what the graphics driver reports, and on Windows with a driver that reports
    /// nonsense (seen with Wine) it stood still, and with it the whole year. So the program asks the computer's own clock.
    /// </summary>
    public static class Clock
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static float Now => Time.unscaledTime;
        public static float Delta => Time.unscaledDeltaTime;
#else
        static readonly Stopwatch watch = Stopwatch.StartNew();
        static int frame = -1;
        static double now, before;

        static void Look()
        {
            if (Time.frameCount == frame) return;
            frame = Time.frameCount;
            before = now;
            now = watch.Elapsed.TotalSeconds;
        }

        /// <summary>Seconds since the program began, the same all through one picture.</summary>
        public static float Now { get { Look(); return (float)now; } }
        /// <summary>Seconds since the picture before.</summary>
        public static float Delta { get { Look(); return (float)(now - before); } }
#endif
    }
}
