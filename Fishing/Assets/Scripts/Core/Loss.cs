using System;

namespace Fishing.Core
{
    /// <summary>Why a fish was lost, and from which moment on it went wrong. The screen draws it as a line against its limit.</summary>
    public sealed class Loss
    {
        public enum Why { TooTight, TooSudden, Wood, Slack, Spooled }
        public Why Cause; public Part Part; public string Kind; public float Weight; public double Hours;
        /// <summary>One value for each tenth of a second, the last at the end: the load as a share of the limit, or the metres of loose line, or the metres left on the spool.</summary>
        public float[] Line; public float Limit, Top;
        /// <summary>Where in the line it began.</summary>
        public int Mark; public float Before => (Line.Length - 1 - Mark) * 0.1f;
        /// <summary>Kilograms at which the brake slipped, and that the part which failed could bear; the setting that would have been right, as a share of what the tackle bears; metres that the reel holds.</summary>
        public float Slipped, Bears, Holds; /* the step of the wheel that would have been right */ public int Better;

        public static Loss Of(Fight f, OwnRod rod, OwnReel reel, Mono tied, Hook hook, double hours)
        {
            var part = f.Over == Fight.End.ToreOut ? Part.Mouth : f.BrokePart; float leader = tied.Strength * 0.92f, weakest = Math.Min(Math.Min(Math.Min(leader, hook.Strength), Math.Min(reel.LineLoad, reel.Load)), Math.Min(rod.Load, f.Grip));
            var l = new Loss { Kind = f.Kind.Id, Weight = f.Weight, Hours = hours, Part = part, Slipped = reel.MaxBrake * f.Brake, Better = Wheel.Step(0.8f * weakest / Shop.Bears(rod, reel, tied, hook), reel.MaxBrake / Shop.Bears(rod, reel, tied, hook)), Holds = reel.LineLeft };
            l.Bears = part switch { Part.Leader => leader, Part.Hook => hook.Strength, Part.Line => reel.LineLoad, Part.Reel => reel.Load, Part.Rod => rod.Load, Part.Mouth => f.Grip, _ => weakest };
            int n = f.Log.Count, last = n - 1; Func<int, bool> wrong; float span = 12;
            switch (f.Over)
            {
                case Fight.End.Spooled: l.Cause = Why.Spooled; l.Limit = 0; l.Top = 1; span = 40; wrong = i => f.Log[i].Spool < 25; l.Line = Lines(f, m => m.Spool); break;
                case Fight.End.ThrewHook: l.Cause = Why.Slack; l.Limit = 0.25f; wrong = i => f.Log[i].Loose > 0.25f; l.Line = Lines(f, m => m.Loose); break;
                case Fight.End.ToreOut: l.Cause = l.Slipped > 0.9f * f.Grip ? Why.TooTight : Why.TooSudden; l.Limit = 1; wrong = i => f.Log[i].Mouth > 0.85f; l.Line = Lines(f, m => m.Mouth); break;
                default: l.Cause = f.Snagged ? Why.Wood : l.Slipped > 0.9f * l.Bears ? Why.TooTight : Why.TooSudden; l.Limit = 1; wrong = i => f.Log[i].Load > 0.85f; if (f.Snagged) wrong = i => f.Log[i].Snagged; l.Line = Lines(f, m => m.Load); break;
            }
            // Back from the end to where it was still all right. Half a second of ease in between does not count.
            int mark = last, ease = 0; for (int i = last; i >= 0 && ease < 6; i--) if (wrong(i)) { mark = i; ease = 0; } else ease++;
            int from = Math.Max(0, Math.Min(mark - 20, last - (int)(span * 10))); var cut = new float[l.Line.Length - from]; Array.Copy(l.Line, from, cut, 0, cut.Length); l.Line = cut; l.Mark = Math.Max(0, mark - from);
            foreach (float v in l.Line) l.Top = Math.Max(l.Top, v); l.Top = Math.Max(l.Top, l.Limit * 1.2f); return l;
        }

        static float[] Lines(Fight f, Func<Fight.Moment, float> read) { var a = new float[f.Log.Count]; for (int i = 0; i < a.Length; i++) a[i] = read(f.Log[i]); return a; }
    }
}
