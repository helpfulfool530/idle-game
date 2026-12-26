using System;

namespace Fishing.Core
{
    /// <summary>The three kinds of fishing. The rod decides which one it is.</summary>
    public enum Way { Float, Spin, Bottom }

    public class Ware
    {
        public string Id, Name, Note;
        /// <summary>Who makes it. Three houses, each with its own looks and its own way to name things: Wrenfield (cork, green and brown, brass; length and purpose),
        /// Mizunara (light and exact, one colour as an accent; model codes), Coldiron (black and steel; length and test curve). All three are invented.</summary>
        public string Maker = "";
        public float Price;
        /// <summary>The standing at the lodge from which on it is for sale. Tackle asks for none: the lodge opens boats, orders and talk.</summary>
        public int Rank;
        /// <summary>
        /// Every water has a shop of two parts. On the common shelf lies what its ordinary fish need, at prices that a day or two bring in. In the case lie a few dear
        /// things, to be seen from the first day on, each of which opens another way to fish or a fish that was out of reach.
        /// </summary>
        public bool Case;
        /// <summary>In a few words what a thing of the case opens.</summary>
        public string Opens;
        /// <summary>Who sells it: the hut at the lake (1), the packer at the tarn (2), the landing at the river (4), or several of them added up.</summary>
        public int Sold = 7;
        public bool SoldAt(int water) => (Sold >> water & 1) == 1;
    }

    public sealed class Rod : Ware
    {
        /// <summary>Metres, the kilograms at which it breaks when new, and the grams it casts well.</summary>
        public float Length, Load, CastMin, CastMax;
        /// <summary>How far the tip gives way at full load, as a share of the length.</summary>
        public float Give;
        /// <summary>What it is made for.</summary>
        public Way Way;
    }

    public sealed class Reel : Ware
    {
        /// <summary>Kilograms of friction with the brake fully closed, and centimetres of line wound in with one turn.</summary>
        public float Brake, Turn;
        /// <summary>The line that it is sold with.</summary>
        public string LineId = "line_18";
        /// <summary>Metres of 0.20 mm line that fit on it.</summary>
        public float Holds;
        /// <summary>How its brake sounds: how high its clicks are, and how loud.</summary>
        public float Tone = 1, Loud = 1;
        /// <summary>A centre-pin: a drum on a needle that the river itself turns, so that a float drags less line behind it.</summary>
        public bool Free;
    }

    public sealed class Mono : Ware
    {
        /// <summary>Millimetres, and kilograms when new.</summary>
        public float Thick, Strength;
        /// <summary>A leader is sold as a short spool, a main line by 150 metres.</summary>
        public float LeaderPrice => Price * 0.15f;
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

    /// <summary>A lure for spinning. It lives only while it moves, and every kind wants to be moved in its own way.</summary>
    public sealed class Lure : Ware
    {
        public Bait Kind; public string Many;
        /// <summary>Grams; metres a second that it sinks on a loose line; metres a second that it rises for each metre a second it is pulled; and metres that a plug dives.</summary>
        public float Grams, Sink, Lift, Dive;
        /// <summary>Metres a second at which it runs best, and how much a steady run and stops and jerks are worth to it, from 0 to 1.</summary>
        public float Pace, Swims, Jerks;
        public Hook Hook;
        /// <summary>From 0 to 1: how much it looks like something that lives. Shy fish look at the leader less then, and an old one takes it although it is not the one thing it loves.</summary>
        public float True;
        /// <summary>The box out of which its owner ties it. It is not for sale by the piece.</summary>
        public string Tied;
    }

    /// <summary>What is no tackle, but changes how or where one fishes. It is bought once.</summary>
    public sealed class Gear : Ware { }

    /// <summary>The weight of a bottom rig. A feeder is a small cage that carries groundbait to the hook.</summary>
    public sealed class Sinker : Ware { public float Grams; public bool Feeds; }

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
            new Rod { Id = "rod_alder", Maker = "Wrenfield", Name = "Alder 12ft Float", Price = 0, Length = 3.6f, Load = 2.2f, CastMin = 1, CastMax = 8, Give = 0.34f, Note = "A worn glass rod from the shed. Soft and forgiving." },
            new Rod { Id = "rod_heron", Maker = "Wrenfield", Name = "Heron 13ft Float", Price = 55, Length = 4, Load = 3.2f, CastMin = 2, CastMax = 12, Give = 0.32f, Note = "A light float rod for trout and panfish." },
            new Rod { Id = "rod_tamarack", Maker = "Wrenfield", Name = "Tamarack 14ft Match", Sold = 1, Price = 160, Length = 4.2f, Load = 4.4f, CastMin = 3, CastMax = 18, Give = 0.28f, Note = "Carbon. Casts far and picks up slack line quickly." },
            new Rod { Id = "rod_kodiak", Maker = "Coldiron", Name = "Kodiak 13ft Power", Case = true, Sold = 1, Price = 640, Length = 3.9f, Load = 8, CastMin = 5, CastMax = 30, Give = 0.26f, Opens = "Carp among the lilies", Note = "For carp among the lilies: strong enough to turn one before it is in the stems." },
            new Rod { Id = "rod_kestrel", Maker = "Mizunara", Name = "Kestrel S611L", Price = 60, Way = Way.Spin, Length = 2.1f, Load = 3, CastMin = 2, CastMax = 12, Give = 0.30f, Note = "Light and quick, for small lures and trout." },
            new Rod { Id = "rod_cutbank", Maker = "Mizunara", Name = "Cutbank S710MH", Case = true, Sold = 1, Price = 165, Way = Way.Spin, Length = 2.4f, Load = 5.5f, CastMin = 6, CastMax = 30, Give = 0.26f, Opens = "Bass in the lilies, on plugs", Note = "A plug rod. It puts plugs and spoons into the lilies, and a bass out of them." },
            new Rod { Id = "rod_dipper", Maker = "Wrenfield", Name = "Dipper 11ft Feeder", Price = 75, Way = Way.Bottom, Length = 3.3f, Load = 4.2f, CastMin = 20, CastMax = 70, Give = 0.30f, Note = "A fine tip that shows a bite on the bottom." },
            new Rod { Id = "rod_basalt", Maker = "Coldiron", Name = "Basalt 12ft 3.00 lb", Case = true, Sold = 1, Price = 920, Way = Way.Bottom, Length = 3.6f, Load = 9, CastMin = 45, CastMax = 120, Give = 0.26f, Opens = "Carp far out, on heavy leads", Note = "The carp rod: heavy leads far out, and a blank that tires fish of ten kilos." },
            new Rod { Id = "rod_talon", Maker = "Mizunara", Name = "Talon S86H", Case = true, Sold = 1, Price = 1750, Way = Way.Spin, Length = 2.6f, Load = 8.5f, CastMin = 5, CastMax = 40, Give = 0.24f, Opens = "Old bass, from across the bay", Note = "Throws a plug across half the bay, and holds the old bass that takes it." },
            new Rod { Id = "rod_obsidian", Maker = "Coldiron", Name = "Obsidian 13ft 3.50 lb", Case = true, Sold = 1, Price = 6800, Way = Way.Bottom, Length = 3.9f, Load = 13, CastMin = 50, CastMax = 150, Give = 0.24f, Opens = "The oldest carp of the lake", Note = "Built for one fish in a lifetime: the oldest carp of the lake." },
            // New goods always go to the end: friends' computers speak of a rod by its place here.
            new Rod { Id = "rod_wisp", Maker = "Mizunara", Name = "Wisp S74UL", Case = true, Sold = 2, Price = 165, Way = Way.Spin, Length = 2.25f, Load = 2, CastMin = 1, CastMax = 6, Give = 0.36f, Opens = "Tiny jigs, thrown far", Note = "Ultralight. Throws a two-gram midge as far as others throw a spinner, on line that trout do not see." },
            // The river: one for floats on the shelf, and three long ones in the case.
            new Rod { Id = "rod_riffle", Maker = "Wrenfield", Name = "Riffle 13ft River Float", Sold = 4, Price = 135, Length = 4, Load = 5.4f, CastMin = 5, CastMax = 28, Give = 0.32f, Note = "Lifts a long line off the current, and bends to the cork under a steelhead." },
            new Rod { Id = "rod_meander", Maker = "Wrenfield", Name = "Meander 15ft Long Drift", Case = true, Sold = 4, Price = 1900, Length = 4.6f, Load = 9.5f, CastMin = 5, CastMax = 36, Give = 0.32f, Opens = "Long drifts for large steelhead", Note = "Fifteen feet of soft power. Holds the line over the fast water and lays a mend right across the run." },
            new Rod { Id = "rod_tidewater", Maker = "Mizunara", Name = "Tidewater S96XH", Case = true, Sold = 4, Price = 2400, Way = Way.Spin, Length = 2.9f, Load = 13, CastMin = 12, CastMax = 60, Give = 0.27f, Opens = "The great salmon of the autumn", Note = "The salmon rod: throws heavy spoons and plugs over the pool, and turns a Chinook that has made up its mind to go back to the sea." },
            new Rod { Id = "rod_anvil", Maker = "Coldiron", Name = "Anvil 9ft 10.00 lb", Case = true, Sold = 4, Price = 5200, Way = Way.Bottom, Length = 2.75f, Load = 27, CastMin = 80, CastMax = 320, Give = 0.26f, Opens = "Sturgeon older than the bridge", Note = "Short, thick, and made for one thing: to lift a sturgeon off the floor of the deepest pool." },
        };

        public static readonly Reel[] Reels =
        {
            new Reel { Id = "reel_pebble", Maker = "Wrenfield", Name = "Pebble 1000", Price = 0, Brake = 2.5f, Turn = 58, Holds = 45, Tone = 0.72f, Loud = 1.15f, Note = "Plastic, and the brake sticks a little." },
            new Reel { Id = "reel_creek", Maker = "Wrenfield", Name = "Millrace 2000", Price = 28, Brake = 4, Turn = 66, Holds = 80, Tone = 0.95f, Note = "An honest small reel." },
            new Reel { Id = "reel_osprey", Maker = "Mizunara", Name = "Kinglet C2500", Price = 155, Brake = 6, Turn = 75, Holds = 140, Tone = 1.35f, Loud = 0.8f, LineId = "line_22", Note = "Smooth brake, sealed bearings." },
            new Reel { Id = "reel_granite", Maker = "Coldiron", Name = "Granite 4000", Case = true, Sold = 1, Price = 820, Brake = 10, Turn = 86, Holds = 230, Tone = 1.12f, Loud = 1.05f, LineId = "line_28", Opens = "The first run of a big carp", Note = "Metal body and gears, and line enough for the first run of a big carp." },
            new Reel { Id = "reel_glacier", Maker = "Mizunara", Name = "Glacier 6000PG", Case = true, Sold = 1, Price = 3300, Brake = 14, Turn = 94, Holds = 340, Tone = 1.7f, Loud = 0.12f, LineId = "line_32", Opens = "Runs that no other reel stops", Note = "Room for more line than any fish here has ever taken, and a brake that gives it without a sound." },
            new Reel { Id = "reel_firefly", Maker = "Mizunara", Name = "Firefly C1000S", Case = true, Sold = 2, Price = 480, Brake = 3, Turn = 68, Holds = 90, Tone = 1.6f, Loud = 0.45f, LineId = "line_12", Opens = "Line that no trout sees", Note = "Goes with the Wisp: a shallow spool of hair-thin line, and a brake that starts at a breath." },
            new Reel { Id = "reel_millwheel", Maker = "Wrenfield", Name = "Millwheel Centre-Pin", Case = true, Sold = 4, Price = 2700, Brake = 9, Turn = 62, Holds = 230, Tone = 0.62f, Loud = 0.5f, LineId = "line_25", Free = true, Opens = "Floats that drift like leaves", Note = "A drum on a needle, and nothing else. The river turns it, and the float hardly knows that it has a line. The palm of the hand is the brake." },
            new Reel { Id = "reel_breaker", Maker = "Mizunara", Name = "Breaker 8000HG", Case = true, Sold = 4, Price = 3100, Brake = 17, Turn = 104, Holds = 480, Tone = 1.45f, Loud = 0.5f, LineId = "line_40", Opens = "A Chinook on its way to the sea", Note = "Goes with the Tidewater. Wins line back quickly from a fish that turns and comes up the river." },
            new Reel { Id = "reel_windlass", Maker = "Coldiron", Name = "Windlass 14000", Case = true, Sold = 4, Price = 6400, Brake = 30, Turn = 88, Holds = 1100, Tone = 0.8f, Loud = 1.1f, LineId = "line_60", Opens = "The longest fights there are", Note = "Goes with the Anvil. Two hundred metres of rope-thick line and a brake that could hold a boat." },
        };

        public static readonly Mono[] Lines =
        {
            Line(0.10f, 0.95f, 5), Line(0.12f, 1.35f, 5), Line(0.14f, 1.75f, 6), Line(0.16f, 2.2f, 6), Line(0.18f, 2.75f, 7), Line(0.20f, 3.35f, 7),
            Line(0.22f, 4, 8), Line(0.25f, 5.1f, 9), Line(0.28f, 6.3f, 10), Line(0.32f, 8.1f, 11), Line(0.36f, 10.2f, 13), Line(0.40f, 12.4f, 15),
            Line(0.50f, 18.5f, 19), Line(0.60f, 26, 24),
        };

        public static readonly Hook[] Hooks =
        {
            NewHook(18, 4.2f, 1.7f), NewHook(16, 5, 2.3f), NewHook(14, 6, 3.1f), NewHook(12, 7, 4.2f), NewHook(10, 8.5f, 5.6f),
            NewHook(8, 10, 7.2f), NewHook(6, 12, 9.5f), NewHook(4, 14, 12), NewHook(2, 17, 16),
            Forged(-1, "2/0", 22, 24), Forged(-6, "7/0", 34, 40),
        };

        public static readonly Bobber[] Floats =
        {
            new Bobber { Id = "float_reed", Maker = "Wrenfield", Name = "Reed Stick 1.5 g", Price = 3, Shot = 1.5f, Fine = 1, Note = "Shows the smallest touch. Hard to cast far." },
            new Bobber { Id = "float_quill", Maker = "Wrenfield", Name = "Quill Avon 3 g", Price = 3.5f, Shot = 3, Fine = 0.85f, Note = "Good for most days." },
            new Bobber { Id = "float_waggler", Maker = "Wrenfield", Name = "Loaded Waggler 6 g", Price = 5, Shot = 6, Fine = 0.65f, Note = "For distance, and for wind." },
            new Bobber { Id = "float_cork", Maker = "Wrenfield", Name = "Cork Loafer 10 g", Price = 6, Shot = 10, Fine = 0.4f, Note = "Carries big baits to big fish." },
            new Bobber { Id = "float_drift", Maker = "Wrenfield", Name = "Drift Float 8 g", Sold = 4, Price = 5, Shot = 8, Fine = 0.6f, Note = "Fat above and thin below, so that a current cannot pull it down. For runs up to two metres." },
            new Bobber { Id = "float_steel", Maker = "Wrenfield", Name = "Steelhead Float 16 g", Sold = 4, Price = 7, Shot = 16, Fine = 0.45f, Note = "Takes a heavy bait down quickly, for deep and fast water." },
        };

        public static readonly BaitTin[] Baits =
        {
            Tin(Bait.RedWorm, "Red worms", 3, 40, "Nearly every fish takes one."), Tin(Bait.Nightcrawler, "Nightcrawlers", 4, 25, "A big mouthful for trout, bass and bullheads."), Tin(Bait.Maggot, "Maggots", 3, 80, "For small hooks and small mouths."), Tin(Bait.Corn, "Sweet corn", 2, 50, "Sweet and bright. Carp know it well."),
            Tin(Bait.Bread, "Bread", 1.5f, 40, "Soft and white. Carp suck it in, and shiners nibble at it."), Tin(Bait.Cricket, "Crickets", 4, 35, "High in the water, for trout and bluegill."), Tin(Bait.SalmonEgg, "Salmon eggs", 5, 40, "What trout wait for behind every spawning salmon."), Tin(Bait.Boilie, "Boilies", 5, 30, "Hard and round. Small fish cannot take them, and carp can."),
            AtRiver(Tin(Bait.Roe, "Cured roe", 7, 25, "A thumb of salmon eggs in their skin, cured in borax. What everything in the river is waiting for.")), AtRiver(Tin(Bait.Shrimp, "Sand shrimp", 7, 20, "From the mud of the river mouth. For steelhead, salmon, bass and sturgeon.")), AtRiver(Tin(Bait.Smelt, "Smelt", 8, 12, "A whole small fish, on a large hook on the floor of the pool. Sturgeon smell it from far below.")),
        };

        public static readonly Lure[] Lures =
        {
            new Lure { Id = "lure_spinner", Kind = Bait.Spinner, Maker = "Mizunara", Name = "Larkspur #2 Silver", Many = "spinners", Price = 4, Grams = 5, Sink = 0.38f, Lift = 0.66f, Pace = 0.6f, Swims = 1, Jerks = 0.25f, Hook = Barb(8, 4.5f), Note = "Wind steadily, not too fast. Trout and perch chase it." },
            new Lure { Id = "lure_spoon", Kind = Bait.Spoon, Maker = "Mizunara", Name = "Ember Spoon 12 g Copper", Many = "spoons", Price = 5, Grams = 12, Sink = 0.62f, Lift = 0.8f, Pace = 0.7f, Swims = 0.75f, Jerks = 0.6f, Hook = Barb(11, 8), Note = "Let it sink, wind briskly, stop now and then. Deep water." },
            new Lure { Id = "lure_plug", Kind = Bait.Plug, Maker = "Mizunara", Name = "Shiner Minnow 7F Emerald", Many = "diving plugs", Price = 8, Grams = 9, Dive = 1.8f, Pace = 0.85f, Swims = 0.8f, Jerks = 0.55f, Hook = Barb(10, 7), Note = "Floats, and dives when wound fast. Bass and pikeminnow." },
            new Lure { Id = "lure_jig", Kind = Bait.Jig, Maker = "Mizunara", Name = "Marten Shad 10 g Chartreuse", Many = "jigs", Price = 3, Grams = 10, Sink = 0.8f, Lift = 0.9f, Pace = 0.5f, Swims = 0.2f, Jerks = 1, Hook = Barb(12, 10), Note = "Let it sink, then lift and drop it. Taken as it falls." },
            new Lure { Id = "lure_midge", Kind = Bait.Midge, Maker = "Mizunara", Name = "Midge Marabou 2 g Pink", Many = "midge jigs", Price = 2.5f, Grams = 2, Sink = 0.22f, Lift = 0.5f, Pace = 0.35f, Swims = 0.5f, Jerks = 0.7f, Hook = Barb(5, 2.6f), Note = "Very slowly, with small stops. Crappie, bluegill, perch." },
            new Lure { Id = "lure_popper", Kind = Bait.Popper, Maker = "Mizunara", Name = "Dusk Popper 6F Red Head", Many = "poppers", Price = 8, Grams = 11, Pace = 0.4f, Swims = 0.15f, Jerks = 1, Hook = Barb(11, 8), Note = "Stays on top. Jerk, then wait. Along plants at dusk." },
            // Tied by hand, and thrown with a small clear bubble half full of water, as people do at high lakes. New ones go to the end.
            new Lure { Id = "lure_nymph", Kind = Bait.Midge, Tied = Flies, True = 0.8f, Maker = "Tied by hand", Name = "Hare's Ear Nymph", Many = "nymphs", Grams = 5, Sink = 0.16f, Lift = 0.45f, Pace = 0.28f, Swims = 0.8f, Jerks = 0.5f, Hook = Barb(6, 3.4f), Note = "Behind a clear bubble. Let it sink, then wind as slowly as you can. For shy fish that have seen every spinner." },
            new Lure { Id = "lure_sedge", Kind = Bait.Cricket, Tied = Flies, True = 0.8f, Maker = "Tied by hand", Name = "Elk Hair Sedge", Many = "sedges", Grams = 5, Pace = 0.25f, Swims = 0.6f, Jerks = 0.8f, Hook = Barb(7, 3.6f), Note = "Behind a clear bubble, on top of the water. Twitch it, then let it lie. Best where rings show." },
            // Heavy enough for the river: they swing across on a tight line, and the current makes them turn.
            new Lure { Id = "lure_swing", Kind = Bait.Spinner, Maker = "Mizunara", Name = "Larkspur #5 Copper", Many = "spinners", Sold = 4, Price = 6, Grams = 14, Sink = 0.75f, Lift = 0.8f, Pace = 0.62f, Swims = 1, Jerks = 0.2f, Hook = Barb(15, 12), Note = "Cast across and a little down, hold the line tight, and let the river do the rest." },
            new Lure { Id = "lure_flutter", Kind = Bait.Spoon, Maker = "Mizunara", Name = "Ember Spoon 21 g Brass", Many = "spoons", Sold = 4, Price = 7, Grams = 21, Sink = 0.95f, Lift = 0.95f, Pace = 0.6f, Swims = 0.9f, Jerks = 0.5f, Hook = Barb(17, 15), Note = "Wobbles deep through the run, and hangs at the end of its swing, where they often take it." },
            new Lure { Id = "lure_kingplug", Kind = Bait.Plug, Maker = "Mizunara", Name = "Sardine Plug 12D Chrome", Many = "diving plugs", Sold = 4, Price = 13, Grams = 28, Dive = 3.4f, Pace = 0.6f, Swims = 1, Jerks = 0.3f, Hook = Barb(24, 24), Note = "Digs down against the current as deep as the salmon lie. Needs a strong rod." },
        };

        /// <summary>The marks of the things that are asked for by name.</summary>
        public const string Flies = "kit_flies", Camp = "camp", Mule = "mule", Waders = "waders", Alarms = "alarms", Tube = "tube", Staff = "staff";
        /// <summary>So many of each kind lie ready every morning, for whoever has the tying box.</summary>
        public const int FliesReady = 6;

        /// <summary>What is no tackle. New things always go to the end.</summary>
        public static readonly Gear[] Gear =
        {
            new Gear { Id = Flies, Maker = "Wrenfield", Name = "Fly tying box", Case = true, Sold = 2, Price = 880, Opens = "Large fish that shun spinners", Note = "A vise, thread, fur and feathers. Every morning six nymphs and six sedges lie ready, whatever was lost the day before. A spinning rod throws them behind a clear bubble. To shy fish they look alive." },
            new Gear { Id = Camp, Maker = "Wrenfield", Name = "Canvas camp with a stove", Case = true, Sold = 2, Price = 370, Opens = "First and last light at the tarn", Note = "A tent of your own by the water, with a cot and an iron stove. Sleep at the tarn, and be there at first and at last light, when its large fish feed." },
            new Gear { Id = Mule, Maker = "", Name = "Clementine, a pack mule", Case = true, Sold = 2, Price = 2900, Opens = "Orders of shops and a hotel", Note = "She knows the trail: one hour instead of two. She carries fish to whoever has asked for them, at the hut or at the tarn, and to a hotel in the valley, which wants one large fish from each water every day." },
            new Gear { Id = Waders, Maker = "Wrenfield", Name = "Chest waders", Case = true, Sold = 2, Price = 1450, Opens = "Water up to the chest", Note = "Five layers, wool socks and felt soles. Where boots stop at the knee, they walk out to where the water reaches the chest, at both waters. Low in the water, shy fish notice you late and large ones come sooner. Each step is slow." },
            new Gear { Id = Alarms, Maker = "Mizunara", Name = "Bite alarms", Case = true, Sold = 1, Price = 2300, Opens = "A second rod on the bank", Note = "Two heads for the rod rest and a receiver for the pocket. A bottom rod lies on its rest with a hard bait that small mouths leave alone, and you fish on with another rod and reel. When the alarm calls, something large has the bait, and now and then it is one of the old ones." },
            new Gear { Id = Tube, Maker = "Wrenfield", Name = "Float tube and fins", Case = true, Sold = 2, Price = 5600, Opens = "The deep middle of the tarn", Note = "A ring of air with a seat, a back and an apron. You hang in the water to the belly and kick, slowly, with the hands free for the rod. The wind carries you and turns you about. The great trout of the middle hardly notice." },
            new Gear { Id = Staff, Maker = "Wrenfield", Name = "Wading staff", Sold = 4, Price = 45, Opens = "The riffles, and the far bank", Note = "A hazel stick with an iron point, on a cord at the belt. A third leg in the current: with it one wades the riffles, and gets over to the other side." },
        };

        public static readonly Sinker[] Sinkers =
        {
            new Sinker { Id = "sink_30", Maker = "Wrenfield", Name = "Cage Feeder M 30 g", Price = 3, Grams = 30, Feeds = true, Note = "Carries groundbait to the hook with every cast." },
            new Sinker { Id = "sink_60", Maker = "Wrenfield", Name = "Cage Feeder L 60 g", Price = 4, Grams = 60, Feeds = true, Note = "The same, for the deep water far out." },
            new Sinker { Id = "sink_90", Maker = "Coldiron", Name = "Distance Lead 90 g", Price = 3.5f, Grams = 90, Note = "Flies farthest. Needs a strong rod." },
            new Sinker { Id = "sink_12", Maker = "Wrenfield", Name = "Split Shot 12 g", Sold = 4, Price = 1.5f, Grams = 12, Note = "Six shot pinched on a short line. The current rolls them along the bed, and the bait ahead of them. That is how roe comes to a steelhead." },
            new Sinker { Id = "sink_180", Maker = "Coldiron", Name = "Pyramid Lead 180 g", Sold = 4, Price = 6, Grams = 180, Note = "Digs itself in and stays, where any other weight goes for a walk. Needs a very strong rod." },
        };

        /// <summary>Four balls of crumb, corn and chopped worm.</summary>
        public const float FeedPrice = 4;
        public const int FeedBalls = 4;

        /// <summary>Millimetres: how much of the hook's gape and the fish's mouth a bait fills.</summary>
        public static readonly float[] BaitSize = { 5, 9, 3, 7, 8, 8, 6, 14, 11, 16, 24, 14, 5, 22, 13, 17, 26 };
        /// <summary>So many of the baits are real food. The rest are lures.</summary>
        public const int Naturals = 8;
        /// <summary>So many baits there were before the river had its own: the first are food, then come the lures. What was added after that is food again.</summary>
        public const int Olders = 14; public static bool IsLure(int bait) => bait >= Naturals && bait < Olders;

        static Mono Line(float mm, float kg, float price) => new Mono { Id = "line_" + (int)Math.Round(mm * 100), Maker = "Mizunara", Name = $"{(mm < 0.17f ? "Mist Clear" : mm < 0.27f ? "Fern Green" : "Peat Smoke")} {mm:0.00} mm", Thick = mm, Strength = kg, Price = price, Note = mm < 0.17f ? "Hardly to be seen in clear water. For shy fish and fine leaders." : mm < 0.27f ? "The colour of the lake. For most days." : "Thick and tough, for carp and for the plants." };
        static Hook NewHook(int size, float gape, float kg) => new Hook { Id = "hook_" + size, Maker = size > 11 ? "Mizunara" : "Coldiron", Name = (size > 11 ? "Match Fine #" : "Wide Gape #") + size, Size = size, Gape = gape, Strength = kg, Price = 0.4f, Note = size > 11 ? "Thin wire and a fine point, for small baits." : "Forged, with a wide bend, for big baits and strong fish." };
        static Hook Forged(int size, string number, float gape, float kg) => new Hook { Id = "hook_" + number.Replace('/', '_'), Maker = "Coldiron", Name = "Wide Gape " + number, Sold = 4, Size = size, Gape = gape, Strength = kg, Price = 0.9f, Note = "Thick wire and a deep bend, for salmon and sturgeon." };
        static BaitTin AtRiver(BaitTin t) { t.Sold = 4; return t; }
        static Hook Barb(float gape, float kg) => new Hook { Id = "", Name = "Hook of the lure", Gape = gape, Strength = kg };
        static BaitTin Tin(Bait b, string name, float price, int pieces, string note) => new BaitTin { Id = "bait_" + b, Name = name, Note = note, Bait = b, Price = price, Pieces = pieces };

        /// <summary>
        /// Kilograms of the largest fish that a set of tackle holds in steady hands: one whose first run, with the brake a little below what the weakest part
        /// bears, leaves a good part of the line on the spool. A skilled angler, who turns its head and never rests, lands about twice that.
        /// </summary>
        public static float Holds(OwnRod rod, OwnReel reel, Mono leader, Hook hook)
        {
            float weakest = Math.Min(Math.Min(Math.Min(leader.Strength * 0.92f, hook.Strength), Math.Min(rod.Load, reel.Load)), Math.Min(reel.LineLoad, reel.MaxBrake)), pull = Math.Min(0.76f * weakest, Fight.Arms) * 9.81f, room = Math.Max(10, reel.LineLeft - 18), kg = 0.1f;
            for (; kg < 60; kg *= 1.03f)
            {
                float full = 12 * (float)Math.Pow(kg, 0.75), spare = full * 0.95f - pull; if (spare <= 0) continue;
                float speed = (float)Math.Sqrt(spare / (1.35 * Math.Pow(kg, 0.667))), lasts = 9.6f * (float)Math.Pow(kg, 0.45) / (0.45f + 0.55f * Math.Min(1, pull / (0.5f * full))); if (speed * lasts > 0.7f * room) break;
            }
            return kg;
        }

        /// <summary>Kilograms that the weakest part of a tackle bears, a tied knot included. The brake is set as a share of it.</summary>
        public static float Bears(OwnRod rod, OwnReel reel, Mono leader, Hook hook) => Math.Min(Math.Min(leader.Strength * 0.92f, hook.Strength), Math.Min(rod.Load, Math.Min(reel.Load, reel.LineLoad)));

        public static Part Weakest(OwnRod rod, OwnReel reel, Mono leader, Hook hook) { float b = Bears(rod, reel, leader, hook) * 1.0001f; return leader.Strength * 0.92f <= b ? Part.Leader : hook.Strength <= b ? Part.Hook : reel.LineLoad <= b ? Part.Line : rod.Load <= b ? Part.Rod : Part.Reel; }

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
        public float MendPrice => (5 + Kind.Price * 0.05f) * Guides;
        /// <summary>The three houses stand behind their rods: a tip that broke on a fish is replaced for next to nothing, whatever the rod has cost.</summary>
        public float SplicePrice => 1;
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
        public float MendPrice => (5 + Kind.Price * 0.07f) * (0.4f * Gears + 0.25f * Bearings + 0.25f * Brake) + 2 * Grease + (Broken ? 1 : 0);
        public void FillLine(Mono m) { LineId = m.Id; LineWear = 0; LineLeft = Full; }
        /// <summary>Metres of the line in use that fit on the spool. Thin line gives a running fish more room, thick line holds it better.</summary>
        public float Full => Math.Min(200, Kind.Holds * 0.04f / (Line.Thick * Line.Thick));
    }
}
