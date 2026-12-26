using System;
using System.Collections.Generic;

namespace Fishing.Core
{
    /// <summary>
    /// What a day brings to eat: a hatch of mayflies, a run of small fish, worms washed in by the rain. For some hours the fish want that and
    /// care less for anything else, so that the best bait of yesterday need not be the best one today. It follows from the lake, the day and
    /// the weather, and is the same for all who fish there.
    /// </summary>
    public sealed class Rise
    {
        /// <summary>A name for the clock's corner, what the angler notices when it begins, and what people say of it in the morning.</summary>
        public string Name, Begins, Told;
        /// <summary>Hours of the day.</summary>
        public float From, To;
        /// <summary>The baits that look like the food, and the kinds that eat it. None means all that like such a bait.</summary>
        public Bait[] Like; public string[] Kinds;
        /// <summary>The fish come up for it.</summary>
        public bool Up;
        public bool AtLake = true, AtTarn = true;
        /// <summary>Only on these days of the year.</summary>
        public int First, Last = 999;

        /// <summary>What a bait is worth more during it, and what all others are worth.</summary>
        public const float More = 1.8f, Less = 0.5f;

        static readonly Rise rain = new Rise { Name = "Worms in the water", From = 6, To = 13, Like = new[] { Bait.RedWorm, Bait.Nightcrawler }, Begins = "The rain has washed worms into the water. The fish look for them.", Told = "It rained in the night. All morning they will look for worms." };
        static readonly Rise[] others =
        {
            new Rise { Name = "Mayflies hatch", From = 17, To = 22, Up = true, Like = new[] { Bait.Cricket, Bait.Midge, Bait.Popper, Bait.Maggot }, Begins = "Mayflies are hatching. Rings spread everywhere: the fish look up.", Told = "The mayflies will hatch this evening. Something small, high in the water." },
            new Rise { Name = "Flying ants", From = 10.5f, To = 15.5f, Up = true, Like = new[] { Bait.Cricket, Bait.Midge }, Begins = "Flying ants fall on the water, and the fish come up for them.", Told = "Warm and still: the ants will fly around noon. Crickets near the top." },
            new Rise { Name = "Small fish at the shore", From = 4.5f, To = 10, Like = new[] { Bait.Spinner, Bait.Spoon, Bait.Plug, Bait.Popper }, Begins = "Small fish crowd along the shore, and larger ones hunt them.", Told = "Small fish crowd the shore these mornings. Take something that swims." },
            new Rise { Name = "Crayfish are out", From = 18.5f, To = 24, Like = new[] { Bait.Jig, Bait.Nightcrawler, Bait.Boilie }, Begins = "Crayfish have left their holes. The large fish search the bottom.", Told = "The crayfish shed their shells, and are soft. After sunset, keep to the bottom." },
            new Rise { Name = "Cottonwood fluff", From = 12, To = 18, Up = true, AtTarn = false, Like = new[] { Bait.Bread, Bait.Corn }, Kinds = new[] { "carp", "bullhead", "bluegill" }, Begins = "Cottonwood fluff drifts on the lake. Carp cruise at the top and suck it in.", Told = "The cottonwoods shed their fluff. In the afternoon carp take bread from the top. Use a large hook, or the small ones get it." },
        };

        /// <summary>The river has food of its own.</summary>
        static readonly Rise[] river =
        {
            new Rise { Name = "Stoneflies hatch", From = 10, To = 19, Up = true, First = -60, Last = 75, Like = new[] { Bait.Cricket, Bait.Midge, Bait.Popper }, Kinds = new[] { "cutthroat", "whitefish", "smallmouth", "steelhead" }, Begins = "Large stoneflies crawl out on the rocks and fall on the water. Trout wait for them along the banks.", Told = "The stoneflies are hatching. Float a cricket along the bank, high in the water." },
            new Rise { Name = "Eggs in the current", From = 7, To = 20, First = 85, Last = 200, Like = new[] { Bait.Roe, Bait.SalmonEgg }, Begins = "Salmon dig in the gravel, and loose eggs roll down the river. Everything below them feeds on that.", Told = "Salmon are on their gravel. Let roe drift just over the bed, below the riffles." },
            new Rise { Name = "Smelt run", From = 16, To = 24, Like = new[] { Bait.Smelt, Bait.Spoon, Bait.Spinner, Bait.Shrimp }, Kinds = new[] { "sturgeon", "chinook", "coho", "smallmouth", "steelhead" }, Begins = "A silver band of smelt pushes up along the bank, and large fish follow it.", Told = "Smelt are coming up this evening. Sturgeon and salmon follow them." },
            new Rise { Name = "Crayfish are out", From = 18.5f, To = 24, Like = new[] { Bait.Jig, Bait.Nightcrawler, Bait.Shrimp }, Kinds = new[] { "smallmouth", "sturgeon", "sculpin" }, Begins = "Crayfish have left their holes between the rocks. Bass search the bottom.", Told = "The crayfish are soft these days. In the evening, keep a jig among the rocks." },
        };

        /// <summary>The rise of a day, or none: about one day in four is an ordinary one.</summary>
        public static Rise Of(int seed, int day, Sky sky)
        {
            for (int h = 0; h < 6; h++) if (sky.At(day * 24 + h).Rain > 0.35f) return rain;
            var r = new Rand((ulong)((seed & 0xFFFF) * 401 + day * 97 + 13)); r.Next(); if (World.WaterOf(seed) == 2) { int n = r.Pick(river.Length + 2), y = day % 365; if (n >= river.Length) return null; var it = river[n]; return y >= it.First && y <= it.Last || y - 365 >= it.First ? it : null; }
            bool tarn = World.WaterOf(seed) == 1; int k = r.Pick(others.Length + 2); if (k >= others.Length) return null; var one = others[k]; return tarn ? one.AtTarn ? one : null : one.AtLake ? one : null;
        }

        public bool On(double hours) { double h = Sky.HourOfDay(hours); return h >= From && h < To; }
        public bool Feeds(Species k) { if (Kinds != null) return Array.IndexOf(Kinds, k.Id) >= 0; foreach (var b in Like) if (k.Likes[(int)b] >= 0.5f) return true; return false; }
        /// <summary>By how much a bait gains or loses with a kind of fish while it lasts.</summary>
        public float Worth(Species k, int bait) => !Feeds(k) ? 1 : Array.IndexOf(Like, (Bait)bait) >= 0 ? More : Less;
    }
}
