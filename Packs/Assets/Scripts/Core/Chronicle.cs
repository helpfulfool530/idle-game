using System;
using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>What the carved boons add up to, in the form the field uses.</summary>
    public sealed class Gifts
    {
        public int StartSugar = 25, CardsInPacket = 3, GiltOneIn = 25, StartStage, FirstStage, FirstHealth = 30, Cheaper, MixedWood = 1, AlderFeeds, LeafWorth = 10;
        public bool QuickHelpers, Seasoned;
        public readonly int[] Leaves = new int[Card.All.Count], Power = new int[Card.All.Count];

        public Gifts(Func<string, bool> has, bool seasoned)
        {
            Seasoned = seasoned;
            if (has("purse")) StartSugar += 40;
            if (has("fourth")) CardsInPacket++;
            if (has("fifth")) CardsInPacket++;
            if (has("gild1")) GiltOneIn = 12;
            if (has("gild2")) GiltOneIn = 6;
            if (has("sapling")) StartStage = 1;
            if (has("start2")) FirstStage = 2;
            if (has("heart1")) FirstHealth += 40;
            if (has("heart2")) FirstHealth += 150;
            if (has("price1")) Cheaper = 5;
            if (has("mixed")) MixedWood = 2;
            if (has("alder1")) AlderFeeds = 1;
            if (has("autumn")) LeafWorth = 30;
            QuickHelpers = has("nests");
            if (has("birch1")) Leaves[Card.Find("birch")] = 2;
            if (has("beech1")) Leaves[Card.Find("beech")] = 8;
            if (has("resin1")) Power[Card.Find("pine")] = 1;
            if (has("hazel1")) Power[Card.Find("hazel")] = 1;
            if (has("willow1")) Power[Card.Find("willow")] = 4;
            if (has("oak1")) Power[Card.Find("oak")] = 6;
            if (has("yew1")) Power[Card.Find("yew")] = 15;
            if (has("rowan1")) Power[Card.Find("rowan")] = 8;
        }
    }

    [Serializable]
    public sealed class OldTree { public int plot, card; public string name; public int year; }

    [Serializable]
    public sealed class ChronicleState
    {
        public int years, chapter = 1, rings, ringsEver;
        public double played;
        public bool[] boons = new bool[Boon.All.Count], packets = new bool[Packet.All.Length], seen = new bool[Card.All.Count], beaten = new bool[BeastKind.All.Length], met = new bool[BeastKind.All.Length];
        public List<OldTree> old = new List<OldTree>();
        public YearState year;
        public bool inYear, ended, mute;
        public int novice;           // 0 rests, 1 plants, 2 plants and buys
    }

    /// <summary>What one year left behind.</summary>
    public sealed class Tally { public int Felled, FromFelled, Seasons, FromSeasons, NewCards, FromCards, FromWin, FromYear, Rings; public bool Won; }

    /// <summary>The forest across the years: old trees that stay, rings carved into boons, packets and cards met.</summary>
    public sealed class Chronicle
    {
        /// <summary>This many old trees, and no more than two of a kind, are an old growth forest.</summary>
        public const int OldGrowth = 9, OfAKind = 2;

        public readonly ChronicleState S;
        public Field Field { get; private set; }

        public Chronicle(ChronicleState s = null)
        {
            S = s ?? new ChronicleState();
            S.packets[0] = true;
            if (S.inYear && S.year != null) Field = Bind(S.year);
        }

        public bool Has(string boon) => S.boons[Boon.Find(boon)];
        Field Bind(YearState y)
        {
            var f = new Field(y, new Gifts(Has, S.years > 0), S.packets) { Drew = Found, Beat = Beaten, Came = kind => S.met[kind] = true };
            for (int c = 0; c < Card.All.Count; c++) f.Wanted[c] = Lacks(c);
            return f;
        }

        /// <summary>Whether another old tree of this kind may stay.</summary>
        public bool Lacks(int card) => Card.All[card].IsTree && OldOf(card) < OfAKind;

        void Found(int card) { if (S.seen[card]) return; S.seen[card] = true; S.year.newCards++; }
        void Beaten(int beast)
        {
            S.beaten[beast] = true;
            int season = BeastKind.All[beast].From;
            if (season + 1 < S.packets.Length) S.packets[season + 1] = true;
        }

        public void Begin(uint seed)
        {
            var y = new YearState { chapter = S.chapter, trial = S.years == 0 ? 0 : S.chapter, dice = seed == 0 ? 1 : seed };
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
            var t = new Tally { Won = y.won, Felled = y.felled, Seasons = y.season + (y.won ? 1 : 0), NewCards = y.newCards };
            t.FromFelled = y.felled / 25;
            t.FromSeasons = t.Seasons * (2 + y.chapter);
            t.FromCards = y.newCards;
            t.FromWin = y.won ? 5 + 5 * y.chapter : 0;
            t.FromYear = 1;
            t.Rings = t.FromYear + t.FromFelled + t.FromSeasons + t.FromCards + t.FromWin;
            return t;
        }

        /// <summary>Trees that may be left standing for ever: they are Ancient, and not already old.</summary>
        public List<int> MayStay()
        {
            var can = new List<int>();
            for (int p = 0; p < Field.Plots; p++)
            {
                var t = S.year.plots[p];
                if (!t.Empty && !t.first && !t.old && t.stage == 3 && OldOf(t.card) < OfAKind) can.Add(p);
            }
            return can;
        }

        /// <summary>Closes the year. stay: the plots whose trees remain for ever; one for any year, two for a year seen through.</summary>
        public Tally End(IEnumerable<int> stay, Func<string> name)
        {
            var t = Count();
            int left = t.Won ? 2 : 1;
            var can = MayStay();
            foreach (int p in stay)
            {
                if (left <= 0 || !can.Contains(p) || OldOf(S.year.plots[p].card) >= OfAKind) continue;
                left--;
                S.old.Add(new OldTree { plot = p, card = S.year.plots[p].card, name = name(), year = S.years + 1 });
            }
            S.rings += t.Rings;
            S.ringsEver += t.Rings;
            S.years++;
            if (t.Won) S.chapter++;
            S.inYear = false;
            return t;
        }

        public int OldOf(int card) { int n = 0; foreach (var o in S.old) if (o.card == card) n++; return n; }
        public bool IsOldGrowth => S.old.Count >= OldGrowth;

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
