using System.Collections.Generic;

namespace LiberSilvae
{
    /// <summary>Days that hurry by until there is something to do again.</summary>
    public sealed class Skip
    {
        /// <summary>How many times faster than the common pace the days go.</summary>
        public const int Pace = 8;
        /// <summary>The days hurry no further than this many days before the storm, when a last decision is due.</summary>
        public const int BeforeStorm = 2 * Wood.SeasonDays;

        readonly HashSet<int> had;

        public Skip(Wood w) => had = w.Offers();

        /// <summary>Whether the days should hurry no more, asked after each of them.</summary>
        public bool Ends(Wood w)
        {
            if (w.S.over || w.S.offer != 0 || w.S.years * Wood.YearDays - w.S.day == BeforeStorm) return true;
            if (w.CanCall) return true; // each day of autumn on the high frost is a choice of its own
            var now = w.Offers();
            foreach (int thing in now) if (!had.Contains(thing)) return true;
            // What could be bought from the start is no news. But while it waits, the days hurry no further than the next season.
            return now.Count > 0 && w.DayOfSeason == 0;
        }
    }
}
