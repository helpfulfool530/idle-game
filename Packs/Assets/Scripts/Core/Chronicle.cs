using System;
using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>What the carved boons add up to, in the form the field uses.</summary>
    public sealed class Gifts
    {
        public int StartSugar = 25, CardsInPacket = 3, GiltOneIn = 25, StartStage, FirstStage, FirstHealth = 30, Forgets = 2, MixedWood = 1, AlderFeeds, LeafWorth = 50;
        public bool QuickHelpers, Seasoned, GoldSeed, Pairs, OneWood, LeavesToWood, WinterWood, TwoMakes;
        public int OldHealth, OldBoughs, CheapFirst;
        public int MoreBreaths, MoreStill, MoreRain, MoreMend;
        public readonly int[] Leaves = new int[Card.All.Count], Power = new int[Card.All.Count], Weight = new int[Card.All.Count];

        /// <param name="notes">How many of the two margin notes each card has.</param>
        public Gifts(Func<string, bool> has, bool seasoned, Func<int, int> notes)
        {
            Seasoned = seasoned;
            if (has("purse")) StartSugar += 80;
            if (has("fourth")) CardsInPacket++;
            if (has("fifth")) CardsInPacket++;
            if (has("gild1")) GiltOneIn = 12;
            if (has("gild2")) GiltOneIn = 6;
            if (has("sapling")) StartStage = 1;
            if (has("start2")) FirstStage = 2;
            if (has("heart1")) FirstHealth += 80;
            if (has("heart2")) FirstHealth += 400;
            if (has("price1")) Forgets = 4;
            if (has("mixed")) MixedWood = 4;
            if (has("alder1")) AlderFeeds = 3;
            LeavesToWood = has("autumn");
            QuickHelpers = has("nests");
            GoldSeed = has("goldseed");
            Pairs = has("pairs");
            OneWood = has("sheltered");
            WinterWood = has("evergreen");
            if (has("elders")) { OldHealth = 600; OldBoughs = 4; }
            if (has("barns")) CheapFirst = 6;
            if (has("birch1")) Leaves[Card.Find("birch")] = 5;
            TwoMakes = has("beech1");
            if (has("resin1")) Power[Card.Find("pine")] = 3;
            if (has("hazel1")) Power[Card.Find("hazel")] = 3;
            if (has("willow1")) Power[Card.Find("willow")] = 25;
            if (has("oak1")) Power[Card.Find("oak")] = 15;
            if (has("yew1")) Power[Card.Find("yew")] = 80;
            if (has("rowan1")) Power[Card.Find("rowan")] = 15;
            for (int c = 0; c < Card.All.Count; c++)
            {
                int n = notes(c);
                if (n == 0) continue;
                var card = Card.All[c];
                Leaves[c] += n * card.NoteLeaves;
                Power[c] += n * card.NotePower;
                switch (card.Id)
                {
                    case "longday": MoreBreaths = n; break;
                    case "wind": MoreStill = n * 3; break;
                    case "rain": MoreRain = n * 10; break;
                    case "threads": MoreMend = n * 2; break;
                    case "squirrel": case "greenman": Weight[c] = n; break;
                }
            }
        }
    }

    [Serializable]
    public sealed class OldTree { public int plot, card; public string name; public int year; }

    /// <summary>A wood that has been grown old: it stands on the map with its trees, for as long as the book does.</summary>
    [Serializable]
    public sealed class Grown { public int wood, years, seed = -1; public double minutes; public List<OldTree> trees = new List<OldTree>(); }

    [Serializable]
    public sealed class ChronicleState
    {
        /// <summary>1 since the valley: a book from before it opens as the first wood.</summary>
        public int edition;
        public int years, chapter = 1, rings, ringsEver;
        public double played;
        /// <summary>When it was last written down, in seconds since 1970.</summary>
        public long saved;
        public bool[] boons = new bool[Boon.All.Count], packets = new bool[Packet.All.Length], seen = new bool[Card.All.Count], beaten = new bool[BeastKind.All.Length], met = new bool[BeastKind.All.Length];
        public List<OldTree> old = new List<OldTree>();
        public YearState year;
        public bool inYear, ended, mute;
        /// <summary>Sounds, but no music.</summary>
        public bool quiet;
        public int novice;           // 0 rests, 1 plants, 2 plants and buys, 3 only feeds trees that stand

        // The valley: the wood that is growing now (-1 while one is being chosen), those grown, and the boons kept from them.
        public int wood, woodYears;
        public double woodPlayed;
        public List<Grown> grown = new List<Grown>();
        public bool[] kept = new bool[Boon.All.Count];
        public bool mayKeep;         // a wood is grown, and its heartwood not yet taken
        public int[] deeds = new int[Card.All.Count];
        public string[] wishes = new string[0];
        public string wish = "";
        public int wishesKept;
        public int lost;             // years lost one after another
        public uint dice = 7;
    }

    /// <summary>What one year left behind.</summary>
    public sealed class Tally { public int Felled, FromFelled, Seasons, FromSeasons, NewCards, FromCards, FromWin, FromYear, FromWish, Rings; public bool Won, Grown; }

    /// <summary>
    /// The book: nine woods, each grown over some years from a First Pine of its own. Within a wood, old trees stay and the trunk's
    /// rings are carved into boons. From wood to wood go one boon of each, the cards found, and what has been learned of every card.
    /// </summary>
    public sealed class Chronicle
    {
        /// <summary>No more than this many old trees of one kind may stand in a wood.</summary>
        public const int OfAKind = 2;

        public readonly ChronicleState S;
        public Field Field { get; private set; }

        public Chronicle(ChronicleState s = null)
        {
            S = s ?? new ChronicleState();
            Mend();
            S.packets[0] = true;
            if (S.inYear && S.year != null) Field = Bind(S.year);
        }

        /// <summary>This book was begun before there was a valley, and is now opened for the first time since.</summary>
        public bool FromBefore { get; private set; }

        /// <summary>Makes a save from an earlier edition whole.</summary>
        void Mend()
        {
            Fit(ref S.boons, Boon.All.Count); Fit(ref S.kept, Boon.All.Count); Fit(ref S.packets, Packet.All.Length);
            Fit(ref S.seen, Card.All.Count); Fit(ref S.deeds, Card.All.Count); Fit(ref S.beaten, BeastKind.All.Length); Fit(ref S.met, BeastKind.All.Length);
            if (S.wishes == null) S.wishes = new string[0];
            if (S.edition == 0)
            {
                S.edition = 1;
                FromBefore = S.years > 0 || S.inYear;
                S.woodYears = S.years;
                S.woodPlayed = S.played;
                // Once the Clearing has its old trees, the next year is its last.
                S.ended = false;
            }
            if (S.wood >= 0 && !S.inYear && S.wishes.Length == 0) Offer();
        }

        static void Fit<T>(ref T[] a, int n) { if (a == null) a = new T[n]; else if (a.Length < n) Array.Resize(ref a, n); }

        // ---------- the valley ----------

        public Wood Wood => Wood.All[Math.Max(0, S.wood)];
        public bool IsGrown(int wood) { foreach (var g in S.grown) if (g.wood == wood) return true; return false; }

        /// <summary>The Clearing first; then any of the next few not yet grown; and the Old Heart when all others stand.</summary>
        public bool MayGo(int wood)
        {
            if (S.wood >= 0 || S.mayKeep) return false;
            if (S.ended) return true;
            if (IsGrown(wood)) return false;
            if (wood == 0) return true;
            if (!IsGrown(0)) return false;
            if (wood == Wood.Heart) return S.grown.Count >= Wood.Heart;
            int before = 0;
            for (int w = 1; w < wood; w++) if (!IsGrown(w)) before++;
            return before < Wood.OpenAtOnce;
        }

        public bool Go(int wood)
        {
            if (!MayGo(wood)) return false;
            S.wood = wood;
            S.woodYears = 0;
            S.woodPlayed = 0;
            S.chapter = 1;
            S.lost = 0;
            S.rings = 0;
            S.old.Clear();
            for (int b = 0; b < S.boons.Length; b++) S.boons[b] = S.kept[b];
            Offer();
            return true;
        }

        /// <summary>Whether the wood has the old trees it needs, so that the coming year is its last.</summary>
        public bool LastYear => S.wood >= 0 && S.old.Count >= Wood.Old;
        /// <summary>The boons of the wood just grown of which one may be taken along.</summary>
        public bool MayKeep(int boon) => S.mayKeep && S.boons[boon] && !S.kept[boon];
        public bool Keep(int boon)
        {
            if (!MayKeep(boon)) return false;
            S.kept[boon] = true;
            S.mayKeep = false;
            if (S.grown.Count > 0) S.grown[S.grown.Count - 1].seed = boon;
            return true;
        }

        /// <summary>The natures of the land in a year. Only the Old Heart changes: two different ones, told by the year.</summary>
        public int NatureOf(int wood, int year)
        {
            if (wood != Wood.Heart) return (int)Wood.All[wood].Rule;
            // Two to five steps apart, so that no pair comes twice running.
            int n = Wood.Natures.Length, a = year % n, b = (a + 2 + year / n % 4) % n;
            return (int)Wood.Natures[a] | (int)Wood.Natures[b];
        }

        // ---------- the notes in the margin ----------

        /// <summary>How many of the two further notes on a card have been earned.</summary>
        public int Notes(int card) { var a = Card.All[card].Asks; return S.deeds[card] >= a[1] ? 2 : S.deeds[card] >= a[0] ? 1 : 0; }
        void DidIt(int card)
        {
            var a = Card.All[card].Asks;
            int n = ++S.deeds[card];
            if (n == a[0] || n == a[1]) Field.Happened.Add(new Fx { Kind = FxKind.Note, X = 3, Y = 1, Card = card, Amount = n == a[0] ? 1 : 2 });
        }

        // ---------- the wishes ----------

        /// <summary>Three things the abbot would like to see, none of them the one just chosen.</summary>
        void Offer()
        {
            var may = new List<string>();
            foreach (var w in Wish.All) if (w.Chapter <= S.woodYears && w.Deep <= S.grown.Count && w.Id != S.wish) may.Add(w.Id);
            var three = new List<string>();
            while (three.Count < 3 && may.Count > 0) { int i = Roll(may.Count); three.Add(may[i]); may.RemoveAt(i); }
            S.wishes = three.ToArray();
            S.wish = "";
        }
        public static int WishRings(int chapter) => 6 + 2 * chapter;
        public void Choose(string wish) { foreach (string w in S.wishes) if (w == wish) S.wish = S.wish == wish ? "" : wish; }
        public int WishWorth => WishRings(S.chapter);

        int Roll(int n) { S.dice ^= S.dice << 13; S.dice ^= S.dice >> 17; S.dice ^= S.dice << 5; return (int)(S.dice % (uint)n); }

        // ---------- a year ----------

        public bool Has(string boon) => S.boons[Boon.Find(boon)];
        Field Bind(YearState y)
        {
            var f = new Field(y, new Gifts(Has, S.years > 0, Notes), S.packets) { Drew = Found, Beat = Beaten, Came = kind => S.met[kind] = true, Did = DidIt, Seen = card => S.seen[card] };
            for (int c = 0; c < Card.All.Count; c++)
            {
                f.Wanted[c] = Lacks(c);
                f.Known[c] = Known(c);
            }
            return f;
        }

        /// <summary>Whether a card is in its packet yet.</summary>
        public bool Known(int card) => Card.All[card].From == null || IsGrown(Wood.Find(Card.All[card].From));

        /// <summary>Whether another old tree of this kind may stay.</summary>
        public bool Lacks(int card) => Card.All[card].IsTree && OldOf(card) < OfAKind;

        void Found(int card) { if (S.seen[card]) return; S.seen[card] = true; S.year.newCards++; }
        void Beaten(int beast)
        {
            S.beaten[beast] = true;
            int season = BeastKind.All[beast].From;
            // The first two open the next packets; the last packet comes with the first wood grown.
            if (season + 1 < S.packets.Length - 1) S.packets[season + 1] = true;
        }

        public void Begin(uint seed)
        {
            var y = new YearState
            {
                chapter = S.chapter, trial = S.woodYears == 0 ? 0 : S.chapter, dice = seed == 0 ? 1 : seed,
                wood = S.wood, deep = Math.Min(S.grown.Count, Wood.Heart), nature = NatureOf(S.wood, S.woodYears), last = LastYear, wish = S.wish ?? "", mercy = S.lost,
            };
            for (int i = 0; i < y.plots.Length; i++) y.plots[i] = new Plot();
            S.year = y;
            S.inYear = true;
            Field = Bind(y);
            y.sugar = Field.G.StartSugar;
            y.plots[Field.First] = new Plot { card = Card.Find("pine"), first = true, stage = Field.G.FirstStage };
            foreach (var o in S.old) y.plots[o.plot] = new Plot { card = o.card, stage = 3, old = true, name = o.name };
            for (int p = 0; p < Field.Plots; p++) if (!y.plots[p].Empty) y.plots[p].hp = Field.MaxHealth(p);
        }

        public Tally Count()
        {
            var y = S.year;
            var t = new Tally { Won = y.won, Felled = y.felled, Seasons = y.season + (y.won ? 1 : 0), NewCards = y.newCards, Grown = y.won && y.last };
            t.FromFelled = y.felled / 25;
            t.FromSeasons = t.Seasons * (2 + y.chapter);
            t.FromCards = y.newCards;
            t.FromWin = y.won ? 5 + 5 * y.chapter : 0;
            t.FromWish = y.wishKept ? WishRings(y.chapter) : 0;
            t.FromYear = 1;
            t.Rings = t.FromYear + t.FromFelled + t.FromSeasons + t.FromCards + t.FromWin + t.FromWish;
            return t;
        }

        /// <summary>Trees that may be left standing for ever: they are Ancient, and not already old.</summary>
        public List<int> MayStay()
        {
            var can = new List<int>();
            if (S.old.Count >= Wood.Old) return can;
            for (int p = 0; p < Field.Plots; p++)
            {
                var t = S.year.plots[p];
                if (!t.Empty && !t.first && !t.old && t.stage == 3 && OldOf(t.card) < OfAKind) can.Add(p);
            }
            return can;
        }

        /// <summary>How many trees may be left standing now: one for any year, two for a year seen through, and never more than the wood still asks for.</summary>
        public int MostStay => Math.Min(S.year.won ? 2 : 1, Wood.Old - S.old.Count);

        /// <summary>Closes the year. stay: the plots whose trees remain for ever; one for any year, two for a year seen through.</summary>
        public Tally End(IEnumerable<int> stay, Func<string> name)
        {
            var t = Count();
            int left = MostStay;
            var can = MayStay();
            foreach (int p in stay)
            {
                if (left <= 0 || !can.Contains(p) || OldOf(S.year.plots[p].card) >= OfAKind) continue;
                left--;
                S.old.Add(new OldTree { plot = p, card = S.year.plots[p].card, name = name(), year = S.woodYears + 1 });
            }
            S.rings += t.Rings;
            S.ringsEver += t.Rings;
            S.years++;
            S.woodYears++;
            S.woodPlayed += S.year.time;
            if (S.year.wishKept) S.wishesKept++;
            if (t.Won) S.chapter++;
            S.lost = t.Won ? 0 : S.lost + 1;
            S.inYear = false;
            if (t.Grown) Finish();
            else Offer();
            return t;
        }

        /// <summary>The wood is an old growth forest. It stays on the map; the way lies open to the next.</summary>
        void Finish()
        {
            if (!IsGrown(S.wood))
            {
                S.grown.Add(new Grown { wood = S.wood, years = S.woodYears, minutes = S.woodPlayed / 60, trees = new List<OldTree>(S.old) });
                for (int b = 0; b < S.boons.Length; b++) if (S.boons[b] && !S.kept[b]) S.mayKeep = S.wood != Wood.Heart;
                S.packets[S.packets.Length - 1] = true;
            }
            if (S.wood == Wood.Heart) S.ended = true;
            S.wood = -1;
            S.wish = "";
            S.wishes = new string[0];
        }

        /// <summary>Every old tree of the valley, so that no name is given twice.</summary>
        public List<OldTree> EveryOld() { var all = new List<OldTree>(S.old); foreach (var g in S.grown) all.AddRange(g.trees); return all; }

        /// <summary>For play tests: a book in which every wood before this one is grown.</summary>
        public void Pretend(int wood)
        {
            string[] take = { "fourth", "purse", "gild1", "sapling", "fifth", "mixed", "heart2", "nests" };
            for (int w = 0; w < wood; w++)
            {
                var g = new Grown { wood = w, years = 6, seed = Boon.Find(take[w]) };
                for (int i = 0; i < Wood.All[w].Old; i++) g.trees.Add(new OldTree { card = Card.Find(new[] { "pine", "birch", "hazel", "alder", "willow", "oak", "yew", "rowan", "beech" }[(i + w) % 9]), plot = i, year = 1 + i / 2, name = Names.Next(EveryOld()) });
                S.grown.Add(g);
                S.kept[g.seed] = true;
            }
            for (int p = 0; p < S.packets.Length; p++) S.packets[p] = true;
            for (int c = 0; c < Card.All.Count; c++) S.seen[c] = Card.All[c].From == null;
            S.years = 6 * wood;
            S.wood = -1;
            Go(wood);
        }

        public int OldOf(int card) { int n = 0; foreach (var o in S.old) if (o.card == card) n++; return n; }

        // ---------- the rings ----------

        public int Carved { get { int n = 0; foreach (bool b in S.boons) if (b) n++; return n; } }
        public bool CircleOpen(int circle) => Carved >= Boon.Opens[circle];
        public bool CanCarve(int i) => !S.boons[i] && CircleOpen(Boon.All[i].Circle) && S.rings >= Boon.All[i].Price;
        public bool Carve(int i)
        {
            if (!CanCarve(i)) return false;
            S.rings -= Boon.All[i].Price;
            return S.boons[i] = true;
        }
    }
}
