using System;

namespace Fishing.Core
{
    public class Ware
    {
        public string Id, Name, Note;
        public float Price;
    }

    public sealed class Rod : Ware
    {
        /// <summary>Metres, the kilograms at which it breaks when new, and the grams it casts well.</summary>
        public float Length, Load, CastMin, CastMax;
        /// <summary>How far the tip gives way at full load, as a share of the length.</summary>
        public float Give;
    }

    public sealed class Reel : Ware
    {
        /// <summary>Kilograms of friction with the brake fully closed, and centimetres of line wound in with one turn.</summary>
        public float Brake, Turn;
        /// <summary>The line that it is sold with.</summary>
        public string LineId = "line_18";
        /// <summary>Metres of 0.20 mm line that fit on it.</summary>
        public float Holds;
    }

    public sealed class Mono : Ware
    {
        /// <summary>Millimetres, and kilograms when new.</summary>
        public float Thick, Strength;
        /// <summary>A leader is sold as a short spool, a main line by 150 metres.</summary>
        public float LeaderPrice => Price * 0.3f;
    }

    public sealed class Hook : Ware
    {
        /// <summary>The number anglers know it by, its gape in millimetres, and the kilograms that bend it open.</summary>
        public int Size;
        public float Gape, Strength;
    }

    public sealed class Bobber : Ware
    {
        /// <summary>Grams of shot that make it stand up straight.</summary>
        public float Shot;
        /// <summary>From 0 to 1: how much of a bite can be seen on it.</summary>
        public float Fine;
    }

    public sealed class BaitTin : Ware
    {
        public Bait Bait;
        public int Pieces;
    }

    /// <summary>Everything in the shop. The makers are invented; lengths, strengths and prices are like those of real tackle.</summary>
    public static class Shop
    {
        public static readonly Rod[] Rods =
        {
            new Rod { Id = "rod_alder", Name = "Alder 360", Price = 0, Length = 3.6f, Load = 2.2f, CastMin = 1, CastMax = 8, Give = 0.34f, Note = "A worn glass rod from the shed. Soft and forgiving." },
            new Rod { Id = "rod_heron", Name = "Heron Float 400", Price = 58, Length = 4, Load = 3.2f, CastMin = 2, CastMax = 12, Give = 0.32f, Note = "A light float rod for trout and panfish." },
            new Rod { Id = "rod_tamarack", Name = "Tamarack Match 420", Price = 135, Length = 4.2f, Load = 4.4f, CastMin = 3, CastMax = 18, Give = 0.28f, Note = "Carbon. Casts far and picks up slack line quickly." },
            new Rod { Id = "rod_kodiak", Name = "Kodiak Float Power 390", Price = 260, Length = 3.9f, Load = 8, CastMin = 5, CastMax = 30, Give = 0.26f, Note = "A strong rod for carp among the plants." },
        };

        public static readonly Reel[] Reels =
        {
            new Reel { Id = "reel_pebble", Name = "Pebble 1000", Price = 0, Brake = 2.5f, Turn = 58, Holds = 45, Note = "Plastic, and the brake sticks a little." },
            new Reel { Id = "reel_creek", Name = "Creek 2000", Price = 45, Brake = 4, Turn = 66, Holds = 80, Note = "An honest small reel." },
            new Reel { Id = "reel_osprey", Name = "Osprey 2500", Price = 120, Brake = 6, Turn = 75, Holds = 140, LineId = "line_22", Note = "Smooth brake, sealed bearings." },
            new Reel { Id = "reel_granite", Name = "Granite 4000", Price = 240, Brake = 10, Turn = 86, Holds = 230, LineId = "line_28", Note = "Metal body and gears for long fights." },
        };

        public static readonly Mono[] Lines =
        {
            Line(0.10f, 0.95f, 5), Line(0.12f, 1.35f, 5), Line(0.14f, 1.75f, 6), Line(0.16f, 2.2f, 6), Line(0.18f, 2.75f, 7), Line(0.20f, 3.35f, 7),
            Line(0.22f, 4, 8), Line(0.25f, 5.1f, 9), Line(0.28f, 6.3f, 10), Line(0.32f, 8.1f, 11),
        };

        public static readonly Hook[] Hooks =
        {
            NewHook(18, 4.2f, 1.7f), NewHook(16, 5, 2.3f), NewHook(14, 6, 3.1f), NewHook(12, 7, 4.2f), NewHook(10, 8.5f, 5.6f),
            NewHook(8, 10, 7.2f), NewHook(6, 12, 9.5f), NewHook(4, 14, 12), NewHook(2, 17, 16),
        };

        public static readonly Bobber[] Floats =
        {
            new Bobber { Id = "float_reed", Name = "Reed 1.5 g", Price = 3, Shot = 1.5f, Fine = 1, Note = "Shows the smallest touch. Hard to cast far." },
            new Bobber { Id = "float_quill", Name = "Quill 3 g", Price = 3.5f, Shot = 3, Fine = 0.85f, Note = "Good for most days." },
            new Bobber { Id = "float_waggler", Name = "Waggler 6 g", Price = 5, Shot = 6, Fine = 0.65f, Note = "For distance, and for wind." },
            new Bobber { Id = "float_cork", Name = "Cork 10 g", Price = 6, Shot = 10, Fine = 0.4f, Note = "Carries big baits to big fish." },
        };

        public static readonly BaitTin[] Baits =
        {
            Tin(Bait.RedWorm, "Red worms", 3, 25), Tin(Bait.Nightcrawler, "Nightcrawlers", 4, 15), Tin(Bait.Maggot, "Maggots", 3, 40), Tin(Bait.Corn, "Sweet corn", 2, 40),
            Tin(Bait.Bread, "Bread", 1.5f, 30), Tin(Bait.Cricket, "Crickets", 4, 20), Tin(Bait.SalmonEgg, "Salmon eggs", 5, 25),
        };

        /// <summary>Four balls of crumb, corn and chopped worm.</summary>
        public const float FeedPrice = 4;
        public const int FeedBalls = 4;

        /// <summary>Millimetres: how much of the hook's gape and the fish's mouth a bait fills.</summary>
        public static readonly float[] BaitSize = { 5, 9, 3, 7, 8, 8, 6 };

        static Mono Line(float mm, float kg, float price) => new Mono { Id = "line_" + (int)Math.Round(mm * 100), Name = $"Mono {mm:0.00} mm", Thick = mm, Strength = kg, Price = price };
        static Hook NewHook(int size, float gape, float kg) => new Hook { Id = "hook_" + size, Name = "Hook #" + size, Size = size, Gape = gape, Strength = kg, Price = 0.4f };
        static BaitTin Tin(Bait b, string name, float price, int pieces) => new BaitTin { Id = "bait_" + b, Name = name, Bait = b, Price = price, Pieces = pieces };

        /// <summary>
        /// Kilograms of the largest fish that a set of tackle holds in steady hands: one whose first run, with the brake a little below what the weakest part
        /// bears, leaves a good part of the line on the spool. A skilled angler, who turns its head and never rests, lands about twice that.
        /// </summary>
        public static float Holds(OwnRod rod, OwnReel reel, Mono leader, Hook hook)
        {
            float weakest = Math.Min(Math.Min(Math.Min(leader.Strength * 0.92f, hook.Strength), Math.Min(rod.Load, reel.Load)), Math.Min(reel.LineLoad, reel.MaxBrake)), pull = 0.76f * weakest * 9.81f, room = Math.Max(10, reel.LineLeft - 18), kg = 0.1f;
            for (; kg < 20; kg *= 1.03f)
            {
                float full = 12 * (float)Math.Pow(kg, 0.75), spare = full * 0.95f - pull; if (spare <= 0) continue;
                float speed = (float)Math.Sqrt(spare / (1.35 * Math.Pow(kg, 0.667))), lasts = 9.6f * (float)Math.Pow(kg, 0.45) / (0.45f + 0.55f * Math.Min(1, pull / (0.5f * full))); if (speed * lasts > 0.7f * room) break;
            }
            return kg;
        }

        public static T Find<T>(T[] list, string id) where T : Ware => Array.Find(list, w => w.Id == id) ?? list[0];
    }

    /// <summary>A rod somebody owns. Wear runs from 0 (new) to 1 (finished). A worn blank cannot be mended.</summary>
    [Serializable]
    public sealed class OwnRod
    {
        public string Id;
        public float Blank, Guides;
        public bool Broken;
        public Rod Kind => Shop.Find(Shop.Rods, Id);
        public float Load => Kind.Load * (1 - 0.5f * Blank);
        public float MendPrice => (6 + Kind.Price * 0.25f) * Guides;
    }

    /// <summary>A reel somebody owns, with the line that is on it.</summary>
    [Serializable]
    public sealed class OwnReel
    {
        public string Id, LineId;
        public float Gears, Bearings, Brake, Grease;
        public float LineLeft, LineWear;
        public bool Broken;
        public Reel Kind => Shop.Find(Shop.Reels, Id);
        public Mono Line => Shop.Find(Shop.Lines, LineId);
        public float MaxBrake => Kind.Brake * (1 - 0.5f * Brake);
        /// <summary>Worn gears slip and break under loads that a new reel carries easily.</summary>
        public float Load => Kind.Brake * 1.5f * (1 - 0.6f * Gears);
        public float Speed => Kind.Turn / 100 * (1 - 0.4f * Bearings);
        public float LineLoad => Line.Strength * 0.9f * (1 - 0.6f * LineWear);
        public float MendPrice => (5 + Kind.Price * 0.35f) * (0.4f * Gears + 0.25f * Bearings + 0.25f * Brake) + 2 * Grease + (Broken ? 5 + Kind.Price * 0.3f : 0);
        public void FillLine(Mono m) { LineId = m.Id; LineWear = 0; LineLeft = Full; }
        /// <summary>Metres of the line in use that fit on the spool. Thin line gives a running fish more room, thick line holds it better.</summary>
        public float Full => Math.Min(200, Kind.Holds * 0.04f / (Line.Thick * Line.Thick));
    }
}
