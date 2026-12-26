using System;

namespace Fishing.Core
{
    public enum Bait { RedWorm, Nightcrawler, Maggot, Corn, Bread, Cricket, SalmonEgg, Boilie, Spinner, Spoon, Plug, Jig, Midge, Popper, Roe, Shrimp, Smelt }
    public enum Layer { Bottom, Middle, Top }
    /// <summary>What a bite looks like on the float.</summary>
    public enum Style { Peck, Sharp, Lift, Run, Slow }
    /// <summary>What a hooked fish likes to do.</summary>
    [Flags] public enum Fights { Plain = 0, Jumps = 1, Dives = 2, Bores = 4, Shakes = 8, Rolls = 16, /* it lies down on the bed, and the angler has to move it */ Sulks = 32 }

    /// <summary>
    /// A kind of fish. Sizes, temperatures and habits follow what is published about the real species, rounded; the
    /// length and weight formula is weight in grams = A x length in cm ^ B.
    /// </summary>
    public sealed class Species
    {
        public string Id, Name, Latin, Fact;
        public bool Native;
        /// <summary>The water it lives in: 0 is the lake, 1 the tarn, 2 the river. And how many shoals of it live in the river as well, if it is at home elsewhere.</summary>
        public int Water, Guests;
        public bool LivesAt(int water) => Water == water || Guests > 0 && water == 2;
        /// <summary>The speed of the water that it likes to stand in, in metres a second, and how much it minds another.</summary>
        public float Flow = 0.35f, FlowWidth = 0.35f;
        /// <summary>It comes up from the sea in waves, see <see cref="Fishing.Core.Runs"/>. And: it always goes back into the water, whoever catches it.</summary>
        public bool Runs, Back;
        /// <summary>The kind whose pictures it borrows until there are some of its own.</summary>
        public string Looks; public string Picture => Looks ?? Id;
        public float A, B;
        /// <summary>Kilograms: the middle of the range, how widely it spreads, the largest there is, and what counts as a trophy. Shoals hold nothing that large: only the old ones are.</summary>
        public float Usual, Spread, Largest, Trophy;
        /// <summary>Celsius.</summary>
        public float Temp, TempWidth;
        /// <summary>The power of ten of the light it feeds best in: 0 is noon, -1.7 dusk, -3.2 night.</summary>
        public float Light, LightWidth;
        /// <summary>Metres of water it likes to live in.</summary>
        public float Shallow, Deep;
        public Layer Layer;
        /// <summary>From -1 (keeps away from plants) to 1 (lives in them).</summary>
        public float Plants;
        /// <summary>Width of the open mouth, as a share of the length.</summary>
        public float Mouth;
        /// <summary>Kilograms at which the hook tears out of the mouth of a fish of one kilogram.</summary>
        public float Lips;
        /// <summary>Newtons of pull from a fish of one kilogram, and seconds at full power until it is spent.</summary>
        public float Power, Wind;
        /// <summary>By which power of the weight the pull grows.</summary>
        public float Grows = 0.75f;
        /// <summary>How much thick line and careless steps put it off, from 0 to 1.</summary>
        public float Wary;
        public Style Style;
        public Fights Fights;
        public int Shoals, ShoalMin, ShoalMax;
        /// <summary>How many old, very large ones live in the lake, each alone at a place of its own.</summary>
        public int Olds;
        /// <summary>Dollars a kilogram.</summary>
        public float Price;
        /// <summary>From 0 to 1, in the order of <see cref="Bait"/>.</summary>
        public float[] Likes;

        /// <summary>Centimetres. A fat fish is shorter than a lean one of the same weight.</summary>
        public float Length(float kg) => (float)Math.Pow(kg * 1000 / (A * Plump(kg)), 1 / B);

        /// <summary>How heavy a fish is for its length: 1 is normal, 0.82 lean, 1.22 fat. It is read from the last digits of the weight, so that it stays with the fish and is the same for everyone at the lake.</summary>
        public static float Plump(float kg)
        {
            uint h = (uint)BitConverter.ToInt32(BitConverter.GetBytes(kg), 0) * 2654435761u; h = (h ^ (h >> 15)) * 2246822519u; h ^= h >> 13;
            float a = (h & 0xffff) / 65535f, b = (h >> 16) / 65535f; return (float)Math.Exp((a + b - 1) * 0.2f);
        }
        public float MouthMm(float kg) => Length(kg) * 10 * Mouth;

        public float RandomWeight(Rand r)
        {
            for (int i = 0; i < 20; i++)
            {
                float kg = Usual * (float)Math.Exp(r.Normal() * Spread);
                if (kg < Trophy * 0.9f && kg > Usual * 0.12f) return kg;
            }
            return Usual;
        }

        /// <summary>The weight of an old one: a trophy at least, and the heavier the rarer.</summary>
        public float OldWeight(Rand r) => Trophy * (float)Math.Pow(Largest * 0.95f / Trophy, Math.Pow(r.Next(), 1.5));

        public static Species Find(string id) => Array.Find(All, s => s.Id == id);

        /// <summary>What the kinds from before the river think of its baits: they take them for what they know.</summary>
        static Species()
        {
            foreach (var k in All) { if (k.Likes.Length > (int)Bait.Popper + 1) continue; var l = k.Likes; Array.Resize(ref l, (int)Bait.Smelt + 1); l[(int)Bait.Roe] = 0.9f * l[(int)Bait.SalmonEgg]; l[(int)Bait.Shrimp] = 0.6f * l[(int)Bait.Nightcrawler]; l[(int)Bait.Smelt] = 0.4f * l[(int)Bait.Spoon]; k.Likes = l; }
        }

        public static readonly Species[] All =
        {
            new Species { Id = "shiner", Name = "Redside shiner", Latin = "Richardsonius balteatus", Native = true, A = 0.008f, B = 3.1f,
                Usual = 0.012f, Spread = 0.32f, Largest = 0.035f, Trophy = 0.025f, Temp = 17, TempWidth = 6, Light = -0.4f, LightWidth = 0.8f,
                Shallow = 0.6f, Deep = 5, Layer = Layer.Top, Plants = 0.2f, Mouth = 0.07f, Lips = 1.5f, Power = 5, Wind = 5, Wary = 0.1f,
                Style = Style.Peck, Shoals = 12, ShoalMin = 15, ShoalMax = 45, Price = 2.2f, Likes = new[] { 0.6f, 0.2f, 1, 0.1f, 0.8f, 0.3f, 0.3f, 0.05f, 0, 0, 0, 0, 0.15f, 0 },
                Fact = "Shiners gather near the surface by day, and scatter toward the shore when a bigger fish comes by." },
            new Species { Id = "bluegill", Name = "Bluegill", Latin = "Lepomis macrochirus", A = 0.0148f, B = 3.11f,
                Usual = 0.09f, Spread = 0.45f, Largest = 0.6f, Trophy = 0.3f, Temp = 23, TempWidth = 5, Light = -0.3f, LightWidth = 0.8f,
                Shallow = 0.6f, Deep = 3, Layer = Layer.Middle, Plants = 0.9f, Mouth = 0.055f, Lips = 5, Power = 10, Wind = 12, Wary = 0.15f,
                Style = Style.Peck, Fights = Fights.Rolls, Olds = 1, Shoals = 9, ShoalMin = 5, ShoalMax = 14, Price = 3.8f, Likes = new[] { 1, 0.6f, 1, 0.25f, 0.5f, 0.9f, 0.2f, 0.05f, 0.35f, 0.05f, 0.05f, 0.3f, 0.9f, 0.2f },
                Fact = "A bluegill's mouth is so small that it sucks its food in. A large hook is simply out of its reach." },
            new Species { Id = "perch", Name = "Yellow perch", Latin = "Perca flavescens", A = 0.0098f, B = 3.11f,
                Usual = 0.12f, Spread = 0.5f, Largest = 0.9f, Trophy = 0.42f, Temp = 19, TempWidth = 5, Light = -0.5f, LightWidth = 0.7f,
                Shallow = 1.5f, Deep = 7, Layer = Layer.Bottom, Plants = 0.4f, Mouth = 0.085f, Lips = 3, Power = 7, Wind = 9, Wary = 0.1f,
                Style = Style.Peck, Fights = Fights.Shakes, Olds = 1, Shoals = 9, ShoalMin = 6, ShoalMax = 20, Price = 5.5f, Likes = new[] { 1, 0.9f, 0.8f, 0.05f, 0.1f, 0.4f, 0.3f, 0.05f, 0.8f, 0.4f, 0.35f, 0.9f, 0.8f, 0.1f },
                Fact = "Perch hunt by sight. They feed through the day and rest on the bottom at night." },
            new Species { Id = "crappie", Name = "Black crappie", Latin = "Pomoxis nigromaculatus", A = 0.011f, B = 3.1f,
                Usual = 0.2f, Spread = 0.42f, Largest = 1.4f, Trophy = 0.55f, Temp = 21, TempWidth = 5, Light = -1.9f, LightWidth = 0.7f,
                Shallow = 1.5f, Deep = 5, Layer = Layer.Middle, Plants = 0.6f, Mouth = 0.11f, Lips = 1.6f, Power = 6, Wind = 7, Wary = 0.2f,
                Style = Style.Lift, Olds = 1, Shoals = 6, ShoalMin = 5, ShoalMax = 15, Price = 6.5f, Likes = new[] { 0.6f, 0.4f, 0.7f, 0, 0, 0.7f, 0.2f, 0, 0.5f, 0.2f, 0.2f, 0.6f, 1, 0.05f },
                Fact = "Anglers call crappie papermouths. The skin around the jaw is thin, and a hard pull tears the hook out." },
            new Species { Id = "peamouth", Name = "Peamouth", Latin = "Mylocheilus caurinus", Native = true, A = 0.008f, B = 3.04f,
                Usual = 0.17f, Spread = 0.38f, Largest = 0.6f, Trophy = 0.38f, Temp = 15, TempWidth = 5, Light = -1.5f, LightWidth = 0.9f,
                Shallow = 2.5f, Deep = 9, Layer = Layer.Bottom, Plants = -0.1f, Mouth = 0.05f, Lips = 5, Power = 8, Wind = 10, Wary = 0.3f,
                Style = Style.Peck, Shoals = 6, ShoalMin = 8, ShoalMax = 25, Price = 3.2f, Likes = new[] { 0.9f, 0.4f, 1, 0.4f, 0.5f, 0.3f, 0.5f, 0.15f, 0.15f, 0.1f, 0.05f, 0.15f, 0.4f, 0 },
                Fact = "Peamouth keep to deeper water by day and come into the shallows after dark." },
            new Species { Id = "cutthroat", Name = "Cutthroat trout", Latin = "Oncorhynchus clarkii", Native = true, A = 0.0089f, B = 3.03f,
                Usual = 0.33f, Spread = 0.48f, Largest = 2.6f, Trophy = 1, Temp = 13.5f, TempWidth = 3.2f, Light = -1.2f, LightWidth = 0.8f,
                Shallow = 1.5f, Deep = 9, Layer = Layer.Middle, Plants = 0, Mouth = 0.1f, Lips = 4, Power = 10, Wind = 14, Wary = 0.55f,
                Style = Style.Sharp, Fights = Fights.Shakes | Fights.Jumps, Olds = 2, Shoals = 8, ShoalMin = 1, ShoalMax = 4, Price = 5, Guests = 8, Flow = 0.4f, FlowWidth = 0.3f, Likes = new[] { 0.8f, 1, 0.6f, 0.15f, 0.05f, 0.9f, 0.9f, 0.05f, 1, 0.9f, 0.7f, 0.4f, 0.5f, 0.2f },
                Fact = "The cutthroat is named for the red slash under its jaw. It is native to these lakes and likes them cold." },
            new Species { Id = "rainbow", Name = "Rainbow trout", Latin = "Oncorhynchus mykiss", Native = true, A = 0.01f, B = 3.02f,
                Usual = 0.42f, Spread = 0.5f, Largest = 4.5f, Trophy = 1.4f, Temp = 14.5f, TempWidth = 3.4f, Light = -1.0f, LightWidth = 0.8f,
                Shallow = 2, Deep = 11, Layer = Layer.Middle, Plants = -0.2f, Mouth = 0.095f, Lips = 4, Power = 12, Wind = 18, Wary = 0.5f,
                Style = Style.Sharp, Fights = Fights.Jumps | Fights.Shakes, Olds = 3, Shoals = 9, ShoalMin = 1, ShoalMax = 5, Price = 3.6f, Likes = new[] { 0.7f, 0.9f, 0.6f, 0.5f, 0.05f, 0.8f, 1, 0.15f, 0.9f, 1, 0.6f, 0.35f, 0.5f, 0.2f },
                Fact = "In summer trout sink to where the water is still cool, just above the layer where the lake turns cold." },
            new Species { Id = "bullhead", Name = "Brown bullhead", Latin = "Ameiurus nebulosus", A = 0.012f, B = 3.02f,
                Usual = 0.3f, Spread = 0.4f, Largest = 1.6f, Trophy = 0.7f, Temp = 23, TempWidth = 6, Light = -3, LightWidth = 0.9f,
                Shallow = 0.8f, Deep = 4, Layer = Layer.Bottom, Plants = 0.4f, Mouth = 0.12f, Lips = 9, Power = 7, Wind = 14, Wary = 0,
                Style = Style.Slow, Fights = Fights.Bores | Fights.Rolls, Olds = 1, Shoals = 4, ShoalMin = 3, ShoalMax = 8, Price = 2.4f, Likes = new[] { 0.9f, 1, 0.5f, 0.3f, 0.5f, 0.3f, 0.6f, 0.5f, 0, 0, 0, 0.25f, 0.1f, 0 },
                Fact = "A bullhead tastes with its whiskers and its skin. It finds food in muddy water in the middle of the night." },
            new Species { Id = "pikeminnow", Name = "Northern pikeminnow", Latin = "Ptychocheilus oregonensis", Native = true, A = 0.007f, B = 3.08f,
                Usual = 0.5f, Spread = 0.5f, Largest = 3.8f, Trophy = 1.6f, Temp = 18, TempWidth = 5, Light = -1.8f, LightWidth = 0.9f,
                Shallow = 1.5f, Deep = 8, Layer = Layer.Middle, Plants = 0, Mouth = 0.1f, Lips = 7, Power = 9, Wind = 13, Wary = 0.3f,
                Style = Style.Sharp, Fights = Fights.Bores, Olds = 1, Shoals = 6, ShoalMin = 2, ShoalMax = 7, Price = 2.7f, Likes = new[] { 0.7f, 1, 0.4f, 0.1f, 0.3f, 0.8f, 0.7f, 0.1f, 0.5f, 0.9f, 0.9f, 0.6f, 0.3f, 0.3f },
                Fact = "Pikeminnow have no teeth in their jaws. They grind their food with teeth in the throat." },
            new Species { Id = "bass", Name = "Largemouth bass", Latin = "Micropterus salmoides", A = 0.011f, B = 3.08f,
                Usual = 0.75f, Spread = 0.6f, Largest = 5, Trophy = 2.6f, Temp = 24, TempWidth = 6, Light = -1.3f, LightWidth = 0.9f,
                Shallow = 0.7f, Deep = 3.5f, Layer = Layer.Middle, Plants = 1, Mouth = 0.15f, Lips = 8, Power = 12, Wind = 14, Wary = 0.35f,
                Style = Style.Sharp, Fights = Fights.Jumps | Fights.Dives | Fights.Shakes, Olds = 3, Shoals = 9, ShoalMin = 1, ShoalMax = 2, Price = 5.3f, Likes = new[] { 0.3f, 1, 0.1f, 0, 0, 0.8f, 0.05f, 0, 0.5f, 0.35f, 1, 0.9f, 0.2f, 1 },
                Fact = "Largemouth bass wait in ambush among plants and logs, and rarely chase their food far." },
            new Species { Id = "carp", Name = "Common carp", Latin = "Cyprinus carpio", A = 0.0148f, B = 2.98f,
                Usual = 2.8f, Spread = 0.5f, Largest = 16, Trophy = 7.5f, Temp = 22, TempWidth = 6, Light = -1.7f, LightWidth = 1.1f,
                Shallow = 0.8f, Deep = 4, Layer = Layer.Bottom, Plants = 0.6f, Mouth = 0.075f, Lips = 9, Power = 12, Wind = 45, Wary = 0.7f,
                Style = Style.Run, Fights = Fights.Bores | Fights.Dives | Fights.Rolls, Olds = 4, Shoals = 7, ShoalMin = 1, ShoalMax = 5, Price = 1.1f, Likes = new[] { 0.6f, 0.7f, 0.5f, 1, 0.9f, 0, 0.1f, 1, 0, 0, 0, 0.05f, 0.05f, 0 },
                Fact = "Carp root through the mud and leave trails of small bubbles. Watch for them before you cast." },
            // The four of the tarn. New kinds always go to the end: friends' computers and the board speak of a kind by its place here.
            new Species { Id = "brook", Name = "Brook trout", Latin = "Salvelinus fontinalis", Water = 1, A = 0.0095f, B = 3.04f,
                Usual = 0.19f, Spread = 0.45f, Largest = 2.8f, Trophy = 0.85f, Temp = 12.5f, TempWidth = 3.4f, Light = -1.1f, LightWidth = 0.9f,
                Shallow = 0.7f, Deep = 6, Layer = Layer.Middle, Plants = 0.2f, Mouth = 0.115f, Lips = 4, Power = 10, Wind = 13, Wary = 0.35f,
                Style = Style.Sharp, Fights = Fights.Dives | Fights.Shakes, Olds = 2, Shoals = 4, ShoalMin = 2, ShoalMax = 6, Price = 4.2f, Likes = new[] { 0.9f, 1, 0.7f, 0.1f, 0.05f, 0.9f, 0.7f, 0.05f, 1, 0.7f, 0.45f, 0.5f, 0.6f, 0.2f },
                Fact = "The brook trout is a char from the east of the continent. It was carried to high lakes in the west more than a hundred years ago." },
            new Species { Id = "golden", Name = "Golden trout", Latin = "Oncorhynchus aguabonita", Water = 1, A = 0.0098f, B = 3.02f,
                Usual = 0.22f, Spread = 0.45f, Largest = 3.2f, Trophy = 0.9f, Temp = 11.5f, TempWidth = 3.2f, Light = -0.7f, LightWidth = 0.8f,
                Shallow = 1.2f, Deep = 7, Layer = Layer.Top, Plants = -0.1f, Mouth = 0.095f, Lips = 3.5f, Power = 12, Wind = 15, Wary = 0.75f,
                Style = Style.Sharp, Fights = Fights.Jumps | Fights.Shakes, Olds = 2, Shoals = 2, ShoalMin = 1, ShoalMax = 3, Price = 7, Likes = new[] { 0.5f, 0.5f, 0.7f, 0.05f, 0, 1, 0.8f, 0, 0.8f, 0.5f, 0.2f, 0.25f, 0.9f, 0.1f },
                Fact = "Golden trout come from a few high creeks in California. Many mountain lakes got theirs in milk cans on the backs of mules." },
            new Species { Id = "grayling", Name = "Grayling", Latin = "Thymallus arcticus", Water = 1, A = 0.0082f, B = 3.03f,
                Usual = 0.24f, Spread = 0.38f, Largest = 1.9f, Trophy = 0.75f, Temp = 11, TempWidth = 3, Light = -0.4f, LightWidth = 0.7f,
                Shallow = 0.8f, Deep = 5, Layer = Layer.Top, Plants = -0.2f, Mouth = 0.06f, Lips = 2.2f, Power = 9, Wind = 11, Wary = 0.45f,
                Style = Style.Sharp, Fights = Fights.Jumps | Fights.Rolls, Olds = 1, Shoals = 2, ShoalMin = 2, ShoalMax = 6, Price = 3.1f, Likes = new[] { 0.5f, 0.2f, 1, 0.05f, 0.05f, 0.9f, 0.5f, 0, 0.45f, 0.1f, 0.05f, 0.2f, 1, 0.05f },
                Fact = "The Latin name of the grayling comes from thyme, because a fresh one is said to smell of it. Its mouth is small and soft." },
            new Species { Id = "whitefish", Name = "Mountain whitefish", Latin = "Prosopium williamsoni", Water = 1, Native = true, A = 0.0074f, B = 3.08f,
                Usual = 0.3f, Spread = 0.38f, Largest = 2.4f, Trophy = 0.95f, Temp = 9.5f, TempWidth = 3.5f, Light = -1.3f, LightWidth = 1,
                Shallow = 1.8f, Deep = 7.5f, Layer = Layer.Bottom, Plants = -0.3f, Mouth = 0.045f, Lips = 3, Power = 9, Wind = 14, Wary = 0.25f,
                Style = Style.Peck, Fights = Fights.Bores, Olds = 1, Shoals = 2, ShoalMin = 4, ShoalMax = 9, Price = 2.6f, Guests = 7, Flow = 0.55f, FlowWidth = 0.3f, Likes = new[] { 0.7f, 0.2f, 1, 0.15f, 0.1f, 0.4f, 0.8f, 0.1f, 0.1f, 0.02f, 0, 0.1f, 0.7f, 0 },
                Fact = "Mountain whitefish pick small insects from the gravel with a little mouth under a pointed snout. Tiny hooks catch them best." },
            // The six of the river. Where their sizes, seasons and foods come from: Tools/art/river-sources.md.
            new Species { Id = "steelhead", Name = "Steelhead", Latin = "Oncorhynchus mykiss irideus", Water = 2, Native = true, A = 0.01f, B = 3.02f, Runs = true, Flow = 0.62f, FlowWidth = 0.3f,
                Usual = 4, Spread = 0.26f, Largest = 15, Trophy = 8, Temp = 12.5f, TempWidth = 4.5f, Light = -1.1f, LightWidth = 1,
                Shallow = 1, Deep = 2.6f, Layer = Layer.Bottom, Plants = -0.2f, Mouth = 0.095f, Lips = 6, Power = 14, Wind = 24, Wary = 0.5f,
                Style = Style.Sharp, Fights = Fights.Jumps | Fights.Shakes, Olds = 2, Shoals = 3, ShoalMin = 1, ShoalMax = 2, Price = 1.8f, Likes = new[] { 0.15f, 0.4f, 0.05f, 0, 0, 0.1f, 0.5f, 0, 0.42f, 0.5f, 0.3f, 0.35f, 0.15f, 0.05f, 0.85f, 0.75f, 0.2f },
                Fact = "A steelhead is a rainbow trout that went to sea. It comes back to the river where it hatched, and unlike a salmon it may do so more than once." },
            new Species { Id = "coho", Name = "Coho salmon", Latin = "Oncorhynchus kisutch", Water = 2, Native = true, A = 0.0105f, B = 3.03f, Runs = true, Flow = 0.32f, FlowWidth = 0.25f,
                Usual = 4.2f, Spread = 0.24f, Largest = 11.4f, Trophy = 7.4f, Temp = 12, TempWidth = 4.5f, Light = -1.2f, LightWidth = 0.9f,
                Shallow = 1.3f, Deep = 4, Layer = Layer.Middle, Plants = 0.1f, Mouth = 0.1f, Lips = 5, Power = 13, Wind = 20, Wary = 0.25f,
                Style = Style.Sharp, Fights = Fights.Jumps | Fights.Rolls | Fights.Shakes, Olds = 1, Shoals = 4, ShoalMin = 2, ShoalMax = 3, Price = 1.6f, Likes = new[] { 0.1f, 0.3f, 0, 0, 0, 0.1f, 0.6f, 0, 1, 0.95f, 0.75f, 0.8f, 0.3f, 0.3f, 0.95f, 0.7f, 0.4f },
                Fact = "Coho come up in the autumn, when the first rains raise the rivers. At sea they are bright silver; near their gravel the males turn red and grow a hooked jaw." },
            new Species { Id = "chinook", Name = "Chinook salmon", Latin = "Oncorhynchus tshawytscha", Water = 2, Native = true, A = 0.01047f, B = 3.04f, Runs = true, Flow = 0.3f, FlowWidth = 0.25f,
                Usual = 8.5f, Spread = 0.33f, Largest = 30, Trophy = 17, Temp = 12, TempWidth = 4.5f, Light = -1.5f, LightWidth = 0.9f,
                Shallow = 2.2f, Deep = 6, Layer = Layer.Bottom, Plants = -0.2f, Mouth = 0.095f, Lips = 8, Power = 13, Wind = 34, Wary = 0.3f,
                Style = Style.Run, Fights = Fights.Bores | Fights.Shakes | Fights.Rolls, Olds = 2, Shoals = 4, ShoalMin = 1, ShoalMax = 2, Price = 0.45f, Likes = new[] { 0.1f, 0.3f, 0, 0, 0, 0, 0.5f, 0, 0.75f, 0.8f, 1, 0.4f, 0.1f, 0.05f, 1, 0.85f, 0.6f },
                Fact = "The Chinook, or king, is the largest salmon of the Pacific. One of thirty kilograms was caught in a Washington river in 1992." },
            new Species { Id = "sturgeon", Name = "White sturgeon", Latin = "Acipenser transmontanus", Water = 2, Native = true, Back = true, A = 0.00309f, B = 3.19f, Flow = 0.18f, FlowWidth = 0.2f,
                Usual = 9, Spread = 0.45f, Largest = 58, Trophy = 26, Temp = 14, TempWidth = 5, Light = -2.4f, LightWidth = 1.4f,
                Shallow = 2.8f, Deep = 6.5f, Layer = Layer.Bottom, Plants = -0.2f, Mouth = 0.045f, Lips = 14, Power = 25, Grows = 0.6f, Wind = 165, Wary = 0,
                Style = Style.Slow, Fights = Fights.Bores | Fights.Rolls | Fights.Sulks, Olds = 3, Shoals = 3, ShoalMin = 1, ShoalMax = 2, Price = 0.33f, Likes = new[] { 0.1f, 0.22f, 0.05f, 0, 0, 0, 0.12f, 0.05f, 0, 0, 0, 0.05f, 0, 0, 0.16f, 0.5f, 0.65f },
                Fact = "White sturgeon have no teeth and no scales, only rows of bony plates. They can live for a hundred years, and every one that is caught here goes back into the water." },
            new Species { Id = "smallmouth", Name = "Smallmouth bass", Latin = "Micropterus dolomieu", Water = 2, A = 0.0108f, B = 3.04f, Flow = 0.18f, FlowWidth = 0.2f,
                Usual = 0.6f, Spread = 0.45f, Largest = 3.9f, Trophy = 1.9f, Temp = 18, TempWidth = 5, Light = -0.9f, LightWidth = 0.9f,
                Shallow = 0.8f, Deep = 3.8f, Layer = Layer.Middle, Plants = 0.6f, Mouth = 0.115f, Lips = 8, Power = 14, Wind = 14, Wary = 0.3f,
                Style = Style.Sharp, Fights = Fights.Jumps | Fights.Dives | Fights.Shakes, Olds = 2, Shoals = 8, ShoalMin = 1, ShoalMax = 4, Price = 3.7f, Likes = new[] { 0.6f, 1, 0.2f, 0, 0, 0.8f, 0.1f, 0, 0.8f, 0.5f, 0.9f, 1, 0.5f, 0.8f, 0.15f, 0.8f, 0.2f },
                Fact = "Smallmouth bass live among rocks, where they look for crayfish. They were brought here from the east, and eat young salmon as well." },
            new Species { Id = "sculpin", Name = "Prickly sculpin", Latin = "Cottus asper", Water = 2, Native = true, A = 0.0100f, B = 3.08f, Flow = 0.3f, FlowWidth = 0.5f,
                Usual = 0.022f, Spread = 0.4f, Largest = 0.25f, Trophy = 0.06f, Temp = 13, TempWidth = 6, Light = -2.6f, LightWidth = 1.6f,
                Shallow = 0.4f, Deep = 3, Layer = Layer.Bottom, Plants = 0.1f, Mouth = 0.14f, Lips = 6, Power = 5, Wind = 4, Wary = 0,
                Style = Style.Slow, Shoals = 7, ShoalMin = 3, ShoalMax = 7, Price = 2.5f, Likes = new[] { 1, 0.7f, 0.9f, 0, 0, 0.3f, 0.9f, 0, 0.05f, 0, 0, 0.15f, 0.3f, 0, 0.5f, 0.6f, 0.2f },
                Fact = "A sculpin has no swim bladder and sits on the bed between the stones. At night it comes out and looks for insects and for the eggs of salmon." },
        };
    }
}
