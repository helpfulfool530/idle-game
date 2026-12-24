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
        public string Id, Text, Short;     // the short form stands on the page of the year, beside how far it has come
        public int Chapter, Deep;              // asked from this year of a wood on, and once this many woods are grown
        public Func<Field, bool> Kept;         // looked at as the year goes on
        public Func<Field, bool> Broken;       // once true, the wish is lost for this year
        public Func<Field, string> Shows;      // how far it has come

        static int Count(Field f, Func<Plot, bool> what) { int n = 0; foreach (var p in f.S.plots) if (!p.Empty && what(p)) n++; return n; }
        static int Kinds(Field f, int stage) { int seen = 0, n = 0; foreach (var p in f.S.plots) if (!p.Empty && p.stage >= stage && (seen >> p.card & 1) == 0) { seen |= 1 << p.card; n++; } return n; }
        static int Most(Field f) { int best = 0; foreach (var p in f.S.plots) if (!p.Empty) best = Math.Max(best, Count(f, q => q.card == p.card)); return best; }
        static int Boughs(Field f) { int n = 0; foreach (var p in f.S.plots) if (!p.Empty) n = Math.Max(n, p.rings); return n; }
        static string Of(int n, int all) => Math.Min(n, all) + " of " + all;
        static bool Winter(Field f) => f.S.season == 3;

        static Wish Reach(string id, string text, int all, Func<Field, int> count, int chapter = 0, int deep = 0) =>
            new Wish { Id = id, Text = text, Chapter = chapter, Deep = deep, Kept = f => count(f) >= all, Shows = f => Of(count(f), all) };
        static Wish Keep(string id, string text, Func<Field, bool> broken, Func<Field, string> shows = null, int chapter = 0) =>
            new Wish { Id = id, Text = text, Chapter = chapter, Kept = f => Winter(f) && !broken(f), Broken = broken, Shows = shows ?? (f => "so far, so good") };

        public static readonly IReadOnlyList<Wish> All = new List<Wish>
        {
            Reach("kinds", "Have seven kinds of tree standing at once.", 7, f => Kinds(f, 0)),
            Reach("manykinds", "Have nine kinds of tree standing at once.", 9, f => Kinds(f, 0), 1, 1),
            Reach("elders", "Have eighteen Ancient trees standing at once.", 18, f => Count(f, p => p.stage == 3)),
            Reach("alike", "Have six trees of one kind standing at once.", 6, Most),
            Reach("bough", "Grow a tree with eight extra boughs.", 8, Boughs),
            Reach("gold", "Have five gilded trees standing at once.", 5, f => Count(f, p => p.gilt)),
            Reach("guests", "Have helpers living in eleven trees at once.", 11, f => Count(f, p => p.helper >= 0)),
            Reach("crowd", "Drive off 350 creatures.", 350, f => f.S.felled),
            new Wish { Id = "full", Text = "Fill all twenty-one places before summer.", Kept = f => f.S.season == 0 && Count(f, p => true) == Field.Plots, Broken = f => f.S.season > 0, Shows = f => Of(Count(f, p => true), Field.Plots) },
            Reach("shade", "Have six trees standing in shade that like it.", 6, f => { int n = 0; for (int p = 0; p < Field.Plots; p++) if (!f.S.plots[p].Empty && Card.All[f.S.plots[p].card].LovesShade && f.Shaded(p)) n++; return n; }),
            Reach("green", "Have eight evergreen trees standing at once.", 8, f => Count(f, p => Card.All[p.card].Evergreen), 1),
            Keep("nolost", "Come to winter with no more than eight trees eaten.", f => f.S.eaten > 8, f => f.S.eaten + " eaten"),
            Keep("pine", "Come to winter without the First Pine falling below half its life.", f => f.S.pineLow < 0.5),
            Keep("alone", "Come to winter without laying a helper in any tree.", f => f.S.helpers > 0),
            Keep("frugal", "Come to winter with no more than 30 packets opened.", f => f.S.opened > 30, f => f.S.opened + " opened"),
            Keep("noaxe", "Come to winter without felling a tree to make room.", f => f.S.axed > 0),
            new Wish { Id = "swift", Text = "Drive off any great beast within 20 seconds.", Kept = f => f.S.swiftest > 0 && f.S.swiftest <= 20, Shows = f => f.S.swiftest > 0 ? "best so far " + (int)Math.Ceiling(f.S.swiftest) + " seconds" : "none yet" },
            Reach("elderkinds", "Have eight kinds of Ancient tree standing at once.", 8, f => Kinds(f, 3), 1, 1),
        };

        static readonly Dictionary<string, string> shorts = new Dictionary<string, string>
        {
            ["kinds"] = "kinds of tree",
            ["manykinds"] = "kinds of tree",
            ["elders"] = "Ancient trees",
            ["alike"] = "trees of one kind",
            ["bough"] = "boughs on one tree",
            ["gold"] = "gilded trees",
            ["guests"] = "trees with a helper",
            ["crowd"] = "creatures driven off",
            ["full"] = "places filled",
            ["shade"] = "trees glad of shade",
            ["green"] = "evergreen trees",
            ["nolost"] = "no more than 8 trees eaten",
            ["pine"] = "the First Pine above half its life",
            ["alone"] = "no helpers",
            ["frugal"] = "no more than 30 packets",
            ["noaxe"] = "no tree felled",
            ["swift"] = "a great beast in 20 seconds",
            ["elderkinds"] = "kinds of Ancient tree",
        };
        static Wish() { foreach (var w in All) w.Short = shorts[w.Id]; }

        public static int Find(string id) { for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i; return -1; }
    }
}
