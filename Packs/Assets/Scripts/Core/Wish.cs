using System;
using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>
    /// What the abbot wishes to see drawn this year. Three are offered before a year begins and one is chosen; keeping it gives
    /// more rings. A wish asks for a way of growing that one would not try unasked, so no two years need be alike.
    /// </summary>
    public sealed class Wish
    {
        public const int Frugal = 30;
        public string Id, Text, Short;     // the short form stands on the page of the year, beside how far it has come
        public int Chapter, Deep;              // asked from this year of a wood on, and once this many woods are grown
        public Func<Field, bool> Kept;         // looked at as the year goes on
        public Func<Field, bool> Broken;       // once true, the wish is lost for this year
        public Func<Field, string> Shows;      // how far it has come

        static int Count(Field f, Func<Plot, bool> what) { int n = 0; foreach (var p in f.S.plots) if (!p.Empty && what(p)) n++; return n; }
        static int Most(Field f) { int best = 0; foreach (var p in f.S.plots) if (!p.Empty) best = Math.Max(best, Count(f, q => q.card == p.card)); return best; }
        static int Guests(Field f) => Count(f, p => p.helper >= 0);
        static int Boughs(Field f) { int n = 0; foreach (var p in f.S.plots) if (!p.Empty) n = Math.Max(n, p.rings); return n; }
        static string Of(int n, int all) => Math.Min(n, all) + " of " + all;
        /// <summary>How many kinds of tree have at least so many standing.</summary>
        static int Some(Field f, int of, int stage = 0) { int n = 0; for (int c = 0; c < Card.All.Count; c++) if (Card.All[c].IsTree && Count(f, p => p.card == c && p.stage >= stage) >= of) n++; return n; }

        static Wish Reach(string id, string text, int all, Func<Field, int> count, int chapter = 0, int deep = 0) =>
            new Wish { Id = id, Text = text, Chapter = chapter, Deep = deep, Kept = f => count(f) >= all, Shows = f => Of(count(f), all) };
        static Wish Keep(string id, string text, Func<Field, bool> broken, Func<Field, string> shows = null) =>
            new Wish { Id = id, Text = text, Kept = f => f.S.season == 3 && !broken(f), Broken = broken, Shows = shows ?? (f => "so far, so good") };

        public static readonly IReadOnlyList<Wish> All = new List<Wish>
        {
            Reach("kinds", "Have three trees each of five kinds standing at once.", 5, f => Some(f, 3)),
            Reach("manykinds", "Have two trees each of eight kinds standing at once.", 8, f => Some(f, 2), 1, 1),
            Reach("elders", "Have all twenty-one trees Ancient at once.", 21, f => Count(f, p => p.stage == 3)),
            Reach("alike", "Have seven trees of one kind standing at once.", 7, Most),
            Reach("bough", "Grow a tree with ten extra boughs.", 10, Boughs),
            Reach("gold", "Have six gilded trees standing at once.", 6, f => Count(f, p => p.gilt)),
            Reach("guests", "Have helpers living in twelve trees at once.", 12, Guests),
            Reach("crowd", "Drive off 350 creatures.", 350, f => f.S.felled),
            new Wish { Id = "full", Text = "Fill all twenty-one places before the first great beast comes.", Kept = f => f.S.season == 0 && !f.S.bossOut && Count(f, p => true) == Field.Plots, Broken = f => f.S.season > 0 || f.S.bossOut, Shows = f => Of(Count(f, p => true), Field.Plots) },
            Reach("shade", "Have five trees standing in shade that like it.", 5, f => { int n = 0; for (int p = 0; p < Field.Plots; p++) if (!f.S.plots[p].Empty && Card.All[f.S.plots[p].card].LovesShade && f.Shaded(p)) n++; return n; }, 0, 1),
            Reach("green", "Have seven evergreen trees standing at once.", 7, f => Count(f, p => Card.All[p.card].Evergreen), 1),
            Keep("nolost", "Come to winter with no more than fourteen trees eaten.", f => f.S.eaten > 14, f => f.S.eaten + " eaten"),
            Keep("pine", "Come to winter without a single bite out of the First Pine.", f => f.S.pineLow < 0.999),
            Keep("alone", "Come to winter with helpers in no more than three trees.", f => Guests(f) > 3, f => Guests(f) + " of 3"),
            Keep("frugal", "Come to winter with no more than " + Frugal + " packets opened.", f => f.S.opened > Frugal, f => f.S.opened + " opened"),
            Keep("noaxe", "Come to winter without felling a tree to make room.", f => f.S.axed > 0),
            new Wish { Id = "swift", Text = "Drive off any great beast within 24 seconds.", Kept = f => f.S.swiftest > 0 && f.S.swiftest <= 24, Shows = f => f.S.swiftest > 0 ? "best so far " + (int)Math.Ceiling(f.S.swiftest) + " seconds" : "none yet" },
            Reach("elderkinds", "Have two Ancient trees each of seven kinds standing at once.", 7, f => Some(f, 2, 3), 1, 1),
        };

        static readonly Dictionary<string, string> shorts = new Dictionary<string, string>
        {
            ["kinds"] = "kinds, three trees of each",
            ["manykinds"] = "kinds, two trees of each",
            ["elders"] = "Ancient trees",
            ["alike"] = "trees of one kind",
            ["bough"] = "boughs on one tree",
            ["gold"] = "gilded trees",
            ["guests"] = "trees with a helper",
            ["crowd"] = "creatures driven off",
            ["full"] = "places filled",
            ["shade"] = "trees glad of shade",
            ["green"] = "evergreen trees",
            ["nolost"] = "no more than 14 trees eaten",
            ["pine"] = "no bite out of the First Pine",
            ["alone"] = "no more than 3 trees with a helper",
            ["frugal"] = "no more than " + Frugal + " packets",
            ["noaxe"] = "no tree felled",
            ["swift"] = "a great beast in 24 seconds",
            ["elderkinds"] = "kinds, two Ancient trees of each",
        };
        static Wish() { foreach (var w in All) w.Short = shorts[w.Id]; }

        public static int Find(string id) { for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i; return -1; }
    }
}
