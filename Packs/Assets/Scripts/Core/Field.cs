using System;
using System.Collections.Generic;

namespace LiberSeminum
{
    [Serializable]
    public sealed class Plot
    {
        public int card = -1, stage, rings;
        public double grown, hp, strike, asleep;
        public bool gilt, first, old, threads;
        public int helper = -1, helperRank;
        public bool helperGilt;
        public double helperStrike;
        public string name = "";
        public bool Empty => card < 0;
    }

    [Serializable]
    public sealed class Beast
    {
        public int id, kind, side;   // side: -1 came from the left margin, 1 from the right
        public int row;              // where it came out of the margin
        public double x, y, hp, max, slow, special, still;
        public double away;          // seconds left of a dive, a rest on its knees, or a charge
        public int turns;            // how often it has done its trick
        public bool leapt;
        public BeastKind Kind => BeastKind.All[kind];

        /// <summary>How far it has come in from its own margin, in plots: 0 is the outermost tree, 3 the First Pine.</summary>
        public double In => side < 0 ? x : Field.Cols - 1 - x;

        /// <summary>
        /// Where the picture of a great beast stands, in plots from its margin. The beast bites the outermost tree from beyond the frame, where it
        /// could not be seen whole. So its picture goes ahead of it: in from the edge while the beast walks to its first bite, then a little slower,
        /// until after two plots more they are one. As long as the beast walks the picture walks too, and never waits for it.
        /// </summary>
        /// <param name="from">where the beast set out</param> <param name="edge">the frame</param> <param name="half">half the picture's width</param>
        public double Seen(double from, double edge, double half)
        {
            const double bite = -0.5;
            double ahead = Math.Max(0, edge + half - bite);
            if (In >= bite) return In + ahead * Math.Max(0, 1 - (In - bite) / 2);
            double way = Math.Max(0, Math.Min(1, (In - from) / (bite - from)));
            return edge - half + (bite + ahead - edge + half) * way;
        }
    }

    [Serializable]
    public sealed class Held { public int card; public bool gilt; }

    [Serializable]
    public sealed class YearState
    {
        public int trial = -1;       // 0 in the very first year, then the year of the book: how hard the creatures are
        public int chapter = 1, season, felled, opened, nextId = 1, waves, drops;
        public double time, seasonTime, sugar, breath, sugarMade, nextWave = 8, bossTime;
        public bool bossOut, over, won;
        public uint dice = 1;
        public Plot[] plots = new Plot[Field.Plots];
        public List<Beast> beasts = new List<Beast>();
        public List<Held> hand = new List<Held>();
        public List<int> waiting = new List<int>();   // sealed packets on the desk
        public int[] bought = new int[Packet.All.Length];
        public int newCards;

        // Which wood of the valley this is, how many were grown before it, and the nature the land has this year.
        public int wood, deep, nature;
        public bool last;            // the year that closes the wood: the old trees stand, and the great beasts come crowned
        public double calm;          // the season's time until which the wind sleeps
        public double overtime;      // seconds that great beasts have been let stand, over the year
        public double hush;          // seconds for which the animals in the trees listen to the Siren

        // What the abbot wished for, and what is counted for it.
        public string wish = "";
        public bool wishKept, wishLost;
        public int eaten, axed;
        public double pineLow = 1, swiftest;

        public double store;         // what the trees called home out of their leaves, and live on through the winter
        public int everBought;       // packets bought this year; bought forgets half of them when a season ends
        public int mercy;            // years lost one after another before this one: the creatures come weaker for each
        public int[] dry = new int[Packet.All.Length];   // packets of each kind opened since one held a card never found before
        // What the closing page tells of a lost year: which kind felled the First Pine, and from where.
        public int slayer = -1, slainRow, slainSide;
        public int[] gone = new int[Field.Rows * 2];     // trees eaten this season, by row, on the left of the First Pine and on the right
    }

    public enum FxKind { Sugar, Shot, Burst, Row, Bite, Felled, Planted, Grew, Ring, Mended, Lost, Leaves, Boss, Season, Scorch, Horn, Cold, Packet, Weather, Sown, Fire, Honey, Drive, Calm, Wish, Note, Dive, Gnaw, Stone, Kneel, Burn, Rise, Hop, Song, Gale, Charge, Heal, Climb, Freeze }

    /// <summary>Something that happened, for the page to show.</summary>
    public struct Fx { public FxKind Kind; public double X, Y, X2, Y2; public int Amount, Card; }

    /// <summary>
    /// One year in the forest: a page of three rows and seven columns with the First Pine in the middle. Trees make sugar
    /// from light, sugar buys packets, and creatures come out of both margins. Knows nothing of Unity.
    /// </summary>
    public sealed class Field
    {
        public const int Cols = 7, Rows = 3, Plots = Cols * Rows, First = 10;
        public const double Breath = 4, SeasonLength = 130, WaveEvery = 9, WeatherFor = 25;
        public const int HandSize = 10, DropEvery = 40, LongDayBreaths = 5;
        public static readonly string[] SeasonNames = { "Spring", "Summer", "Autumn", "Winter" };
        public static readonly string[] WeatherNames = { "Late Frost", "Drought", "The Great Wind", "Deep Snow" };
        /// <summary>What befalls a tree with fewer than two trees beside it.</summary>
        public static readonly string[] WeatherHarm = { "do not grow", "make no sugar", "lose life", "do not strike" };

        public readonly YearState S;
        public readonly Gifts G;
        public readonly List<Fx> Happened = new List<Fx>();
        readonly bool[] packetsOpen;
        /// <summary>Set by the chronicle: told of each card drawn, each boss beaten and each creature that comes.</summary>
        public Action<int> Drew, Beat, Came;
        /// <summary>Set by the chronicle: told what a card did, once for every creature driven off, tree grown or time used.</summary>
        public Action<int> Did;
        /// <summary>Which cards are in the packets yet.</summary>
        public readonly bool[] Known = new bool[Card.All.Count];
        /// <summary>The kinds of tree that the old growth still lacks.</summary>
        public readonly bool[] Wanted = new bool[Card.All.Count];
        /// <summary>Set by the chronicle: whether a card has ever been found.</summary>
        public Func<int, bool> Seen = c => true;

        public Field(YearState s, Gifts g, bool[] packetsOpen)
        {
            S = s; G = g; this.packetsOpen = packetsOpen;
            for (int c = 0; c < Known.Length; c++) Known[c] = Card.All[c].From == null;
            if (s.dry == null || s.dry.Length < Packet.All.Length) s.dry = new int[Packet.All.Length];
            int all = 0; foreach (int b in s.bought) all += b;
            // A year saved when packets grew dearer slowly: with as many bought, none could be paid for now.
            if (s.everBought < all) { s.everBought = all; for (int i = 0; i < s.bought.Length; i++) s.bought[i] = Math.Min(s.bought[i], 1); }
            if (s.gone == null || s.gone.Length < Rows * 2) s.gone = new int[Rows * 2];
        }

        // ---------- the page ----------

        public static int Col(int p) => p % Cols;
        public static int Row(int p) => p / Cols;
        static readonly int[][] beside = MakeBeside();
        public static int[] Beside(int p) => beside[p];

        static int[][] MakeBeside()
        {
            var all = new int[Plots][];
            for (int p = 0; p < Plots; p++)
            {
                var near = new List<int>();
                if (Col(p) > 0) near.Add(p - 1);
                if (Col(p) < Cols - 1) near.Add(p + 1);
                if (Row(p) > 0) near.Add(p - Cols);
                if (Row(p) < Rows - 1) near.Add(p + Cols);
                all[p] = near.ToArray();
            }
            return all;
        }

        // ---------- the land ----------

        public bool Is(Rule r) => (S.nature & (int)r) != 0;

        /// <summary>How long a season lasts before its great beast comes.</summary>
        public double Length(int season) => !Is(Rule.Frost) ? SeasonLength : season == 0 ? 80 : season == 3 ? 220 : SeasonLength;

        /// <summary>When bad weather begins, first and second time; a second below 0 means there is only one.</summary>
        public (double first, double second) Storms(int season)
        {
            double all = Length(season);
            return Is(Rule.Windy) ? (all * 0.28, all * 0.72) : (all / 2, -1);
        }

        bool Stormy(double at)
        {
            var (first, second) = Storms(S.season);
            return at >= first && at < first + WeatherFor || second > 0 && at >= second && at < second + WeatherFor;
        }

        public bool Weather => S.seasonTime >= S.calm && !(Is(Rule.Fire) && S.season == 1) && Stormy(S.seasonTime);

        /// <summary>Whether this place is wet ground.</summary>
        public bool Wet(int p) => Is(Rule.Wet) && Row(p) == Rows - 1;
        public static bool LikesWet(Card c) => c.Id == "alder" || c.Id == "willow";

        /// <summary>On stony ground a tree grows by itself only with an alder or threads to feed it.</summary>
        public bool Fed(int p)
        {
            if (!Is(Rule.Stony) || Card.All[S.plots[p].card].Id == "juniper" || Mends(p)) return true;
            foreach (int q in Beside(p)) if (!S.plots[q].Empty && Card.All[S.plots[q].card].Feeds != null) return true;
            return false;
        }

        /// <summary>A holly in berry here or beside: the helpers strike twice as often.</summary>
        bool Berries(int p)
        {
            if (InBerry(p)) return true;
            foreach (int q in Beside(p)) if (InBerry(q)) return true;
            return false;
        }
        bool InBerry(int p) => !S.plots[p].Empty && S.plots[p].stage >= 2 && Card.All[S.plots[p].card].Id == "holly";

        /// <summary>Midsummer on the heath.</summary>
        void Burn()
        {
            Say(FxKind.Fire, 3, 1, 0);
            for (int p = 0; p < Plots; p++)
            {
                var t = S.plots[p];
                if (t.Empty) continue;
                if (t.stage < 2 && !t.first && !t.old) { Lose(p); continue; }
                Grow(p);
                t.hp = MaxHealth(p) / 2.0;
            }
        }

        /// <summary>Two trees beside it, or fungus threads at its roots, see a tree through any weather.</summary>
        public bool Sheltered(int p)
        {
            int trees = 0;
            foreach (int q in Beside(p)) if (!S.plots[q].Empty) { trees++; if (S.plots[q].threads) return true; }
            return trees >= 2 || S.plots[p].threads;
        }

        /// <summary>A tree is in shade when one beside it stands at least two stages taller, or is a grown beech.</summary>
        public bool Shaded(int p)
        {
            if (Is(Rule.Dark) && Row(p) > 0 && p != First) return true;
            foreach (int q in Beside(p))
            {
                var o = S.plots[q];
                if (o.Empty) continue;
                if (o.stage >= S.plots[p].stage + 2 && !(G.TwoMakes && Card.All[o.card].Id == "beech") || o.stage >= 2 && !G.TwoMakes && Card.All[o.card].Id == "beech" && Card.All[S.plots[p].card].Id != "beech") return true;
            }
            return false;
        }

        public int Kinds(int p)
        {
            int kinds = 0, seen = 1 << S.plots[p].card;
            foreach (int q in Beside(p))
            {
                int c = S.plots[q].card;
                if (c < 0 || (seen >> c & 1) == 1) continue;
                seen |= 1 << c;
                kinds++;
            }
            return kinds;
        }

        /// <summary>The boughs a tree has grown, and for an old tree those that the Elders lend it.</summary>
        int Boughs(Plot t) => t.rings + (t.old ? G.OldBoughs : 0);

        /// <summary>Leaves at work: its own, those its neighbours help it to, and what the shade does to them.</summary>
        public int Leaves(int p)
        {
            var t = S.plots[p];
            if (t.Empty) return 0;
            var c = Card.All[t.card];
            int boughs = Boughs(t);
            int n = c.Leaves[t.stage] + (t.first ? 2 : 0) + G.Leaves[t.card] + boughs * (c.Leaves[3] / 2 + 1);
            if (Shaded(p)) n = c.LovesShade ? n + t.stage + 1 : Math.Max(1, n / 2);
            if (t.stage > 1) n += Kinds(p) * G.MixedWood;
            foreach (int q in Beside(p))
            {
                var o = S.plots[q];
                if (!o.Empty && Card.All[o.card].Feeds != null) n += Card.All[o.card].Feeds[o.stage] + G.AlderFeeds + o.rings / 2;
            }
            if (Wet(p)) n = LikesWet(c) ? n * 2 : Math.Max(1, n / 2);
            return t.gilt ? n * 2 : n;
        }

        /// <summary>Sugar each leaf makes in a breath.</summary>
        public int Sun(int p)
        {
            if (S.season == 3 && !Card.All[S.plots[p].card].Evergreen) return 0;
            return S.season == 1 ? 2 : 1;
        }

        public int Sugar(int p) => S.plots[p].Empty || Weather && S.season == 1 && !Sheltered(p) ? 0 : Leaves(p) * Sun(p);

        public int SugarABreath { get { int n = 0; for (int p = 0; p < Plots; p++) n += Sugar(p) + Honey(p); return n; } }

        /// <summary>What the bare trees give out of their winter store at every breath, so that it lasts until the great beast is beaten.</summary>
        public int FromStore => S.season != 3 || S.store < 1 ? 0 : (int)Math.Ceiling(S.store / Math.Max(5, (Length(3) + 50 - S.seasonTime - S.bossTime) / Breath));

        /// <summary>What the bees in a tree bring at every breath.</summary>
        public int Honey(int p)
        {
            var t = S.plots[p];
            if (t.Empty || t.helper < 0 || S.season == 3 || Card.All[t.helper].Strike != Strike.Honey) return 0;
            return (Sugar(p) + G.Power[t.helper] * 10) * (t.helperRank + 1) * (t.helperGilt ? 2 : 1);
        }

        public int MaxHealth(int p)
        {
            var t = S.plots[p];
            var c = Card.All[t.card];
            int h = c.Health[t.stage] + t.rings * (c.Health[3] / 2);
            if (t.gilt) h *= 2;
            if (t.first) h += G.FirstHealth;
            if (t.old) h += c.Health[3] + G.OldHealth;
            return h;
        }

        public int Power(int p)
        {
            var t = S.plots[p];
            var c = Card.All[t.card];
            if (c.Strike == Strike.None) return 0;
            int n = c.Power[t.stage] + G.Power[t.card] + Boughs(t) * (c.Power[3] * 2 / 5 + 1);
            if (t.stage > 0) n += (int)Math.Ceiling(Lent(p) * (c.Every > 0 ? c.Every : 1));
            if (G.OneWood) { int all = 0; foreach (var o in S.plots) if (!o.Empty) all++; n += all / 2; }
            if (G.WinterWood && S.season == 3 && c.Evergreen) n *= 2;
            return t.gilt ? n * 2 : n;
        }

        /// <summary>What the trees beside this one lend it for every second of fighting.</summary>
        public int Lent(int p)
        {
            int n = 0;
            foreach (int q in Beside(p))
            {
                var o = S.plots[q];
                if (o.Empty || Card.All[o.card].Lends == null) continue;
                int lends = Card.All[o.card].Lends[o.stage] * (G.TwoMakes && Card.All[o.card].Id == "beech" ? 2 : 1);
                n += o.gilt ? lends * 2 : lends;
            }
            return n;
        }

        public int HelperPower(int p)
        {
            var t = S.plots[p];
            int n = (Card.All[t.helper].Power[0] + G.Power[t.helper]) * (t.helperRank + 1);
            return t.helperGilt ? n * 2 : n;
        }

        // ---------- packets and cards ----------

        public bool Open(int packet) => packetsOpen[packet];
        /// <summary>
        /// Every packet bought makes the next of its kind much dearer, and the other kinds by a third as much. The price must run as fast
        /// as the leaves do, or sugar heaps up and it no longer matters what is bought. When a season ends, half of the packets are forgotten.
        /// </summary>
        public int Price(int packet)
        {
            if (S.everBought < G.CheapFirst) return 5;
            int all = 0, kinds = 0;
            for (int i = 0; i < S.bought.Length; i++) { all += S.bought[i]; if (Open(i)) kinds++; }
            // Whoever has one kind to buy and whoever has four to take in turn see their prices climb alike.
            double n = (S.bought[packet] + (all - S.bought[packet]) / 3.0) * 1.5 * kinds / (kinds + 2);
            return Math.Max(5, (int)Math.Min(1e9, Packet.All[packet].Price * (1 + n * (n + 5) / 20) * Math.Pow(Newcomer ? DearerAtFirst : Dearer, n)));
        }
        /// <summary>Until the first year of the book is won prices climb more slowly: a new player should not sit and wait for sugar.</summary>
        public static double Dearer = 1.8, DearerAtFirst = 1.55;

        public bool Buy(int packet)
        {
            if (S.over || !Open(packet) || S.sugar < Price(packet)) return false;
            S.sugar -= Price(packet);
            S.bought[packet]++;
            S.everBought++;
            S.waiting.Add(packet);
            return true;
        }

        /// <summary>Breaks the seal on the first packet waiting. Returns the cards, which are now in the hand; null if there is no room.</summary>
        public List<Held> Unseal()
        {
            if (S.waiting.Count == 0 || S.over || S.hand.Count + G.CardsInPacket > HandSize) return null;
            int packet = S.waiting[0];
            S.waiting.RemoveAt(0);
            S.opened++;
            var drawn = new List<Held>();
            if (S.opened == 1 && !G.Seasoned) // the very first packet teaches: leaves, a guard, and a tree for the shade
                foreach (string id in new[] { "birch", "pine", "hazel" }) drawn.Add(new Held { card = Card.Find(id) });
            bool promised = Promised(packet), fresh = false;
            foreach (var h in drawn) fresh |= !Seen(h.card);
            while (drawn.Count < G.CardsInPacket)
            {
                bool keep = promised && !fresh && drawn.Count == G.CardsInPacket - 1;
                int c = Draw(packet, drawn.Count == 0, keep); // the first card is always a tree
                fresh |= !Seen(c);
                drawn.Add(new Held { card = c, gilt = Card.All[c].Sort != Sort.Sky && Card.All[c].Sort != Sort.Root && Roll(G.GiltOneIn) == 0 });
            }
            S.dry[packet] = fresh ? 0 : S.dry[packet] + 1;
            foreach (var h in drawn) { S.hand.Add(h); Drew?.Invoke(h.card); }
            return drawn;
        }

        int Draw(int packet, bool tree, bool unseen)
        {
            bool May(int i) => Known[i] && Card.All[i].Packet == packet && (!tree || Card.All[i].IsTree) && (!unseen || !Seen(i));
            int all = 0;
            for (int i = 0; i < Card.All.Count; i++) if (May(i)) all += Card.All[i].Weight + G.Weight[i];
            int n = Roll(all);
            for (int i = 0; i < Card.All.Count; i++) if (May(i) && (n -= Card.All[i].Weight + G.Weight[i]) < 0) return i;
            return 0;
        }

        /// <summary>After so many packets of a kind with nothing new in them, the next holds a card never found before, while there is one.</summary>
        public const int Patience = 3;
        public bool Promised(int packet)
        {
            if (S.dry[packet] < Patience) return false;
            for (int i = 0; i < Card.All.Count; i++) if (Known[i] && Card.All[i].Packet == packet && Card.All[i].Weight > 0 && !Seen(i)) return true;
            return false;
        }

        public enum Use { No, Plant, Grow, Replace, Lay, Cast }

        /// <summary>What a card would do if it were let go over this plot.</summary>
        public Use Would(Held h, int p)
        {
            var c = Card.All[h.card];
            if (c.Sort == Sort.Sky) return Use.Cast;
            if (p < 0) return Use.No;
            var t = S.plots[p];
            switch (c.Sort)
            {
                case Sort.Tree: return t.Empty ? Use.Plant : t.card == h.card ? Use.Grow : t.first || t.old ? Use.No : Use.Replace;
                case Sort.Helper: return t.Empty ? Use.No : t.helper < 0 ? Use.Lay : t.helper == h.card ? Use.Grow : Use.Replace;
                default: return t.Empty || t.threads ? Use.No : Use.Lay;
            }
        }

        public bool Play(int inHand, int p)
        {
            if (inHand < 0 || inHand >= S.hand.Count || S.over) return false;
            var h = S.hand[inHand];
            var c = Card.All[h.card];
            var use = Would(h, p);
            if (use == Use.No) return false;
            S.hand.RemoveAt(inHand);
            if (use == Use.Cast) { Cast(c); return true; }
            var t = S.plots[p];
            if (c.Sort == Sort.Root) { t.threads = true; Did?.Invoke(h.card); Tell(FxKind.Planted, p, 0, h.card); return true; }
            if (c.Sort == Sort.Helper)
            {
                if (use == Use.Grow) t.helperRank++;
                else { t.helper = h.card; t.helperRank = G.Pairs ? 1 : 0; t.helperGilt = false; t.helperStrike = c.Every; }
                t.helperGilt |= h.gilt;
                Tell(FxKind.Planted, p, 0, h.card);
                return true;
            }
            if (use == Use.Grow)
            {
                t.gilt |= h.gilt;
                Grow(p);
                if (h.gilt && G.GoldSeed) { Grow(p); Grow(p); }
            }
            else
            {
                if (use == Use.Replace) S.axed++;
                Plant(p, h.card, G.StartStage, h.gilt);
                if (h.gilt && G.GoldSeed) { Grow(p); Grow(p); }
            }
            return true;
        }

        /// <summary>How much more sugar the whole wood would make each breath if this card were let go here.</summary>
        public int Gain(Held h, int p)
        {
            var use = Would(h, p);
            var c = Card.All[h.card];
            if (use == Use.No || !c.IsTree) return 0;
            int before = SugarABreath;
            var was = S.plots[p];
            S.plots[p] = use == Use.Grow
                ? new Plot { card = was.card, stage = Math.Min(3, was.stage + 1), rings = was.rings + (was.stage == 3 ? 1 : 0), gilt = was.gilt || h.gilt, first = was.first, old = was.old, threads = was.threads, helper = was.helper, helperRank = was.helperRank, helperGilt = was.helperGilt }
                : new Plot { card = h.card, stage = G.StartStage, gilt = h.gilt };
            int after = SugarABreath;
            S.plots[p] = was;
            return after - before;
        }

        /// <summary>Lays a card on the compost for a little sugar.</summary>
        public bool Compost(int inHand)
        {
            if (inHand < 0 || inHand >= S.hand.Count || S.over) return false;
            S.sugar += CompostWorth(S.hand[inHand].card);
            S.hand.RemoveAt(inHand);
            return true;
        }

        /// <summary>A twelfth of a breath of sugar, and up to a third for the rarest packet. Never by the price, or packets could be bought to be composted.</summary>
        public int CompostWorth(int card) => Math.Max(3, SugarABreath * (Card.All[card].Packet + 1) / 12);

        void Plant(int p, int card, int stage, bool gilt)
        {
            S.plots[p] = new Plot { card = card, stage = stage, gilt = gilt, strike = 1 };
            S.plots[p].hp = MaxHealth(p);
            Tell(FxKind.Planted, p, 0, card);
        }

        void Grow(int p)
        {
            var t = S.plots[p];
            t.grown = 0;
            if (t.stage < 3) { t.stage++; Tell(FxKind.Grew, p, t.stage, t.card); if (t.stage == 3 && Card.All[t.card].Strike == Strike.None) Did?.Invoke(t.card); }
            else { t.rings++; Tell(FxKind.Ring, p, t.rings, t.card); }
            t.hp = MaxHealth(p);
        }

        void Cast(Card c)
        {
            Did?.Invoke(Card.Find(c.Id));
            switch (c.Id)
            {
                case "longday":
                    for (int i = 0; i < LongDayBreaths + G.MoreBreaths; i++) TakeBreath(i == 0);
                    return;
                case "wind":
                    var (first, second) = Storms(S.season);
                    double off = second > 0 && S.seasonTime >= first + WeatherFor ? second : first;
                    S.calm = off + WeatherFor;
                    foreach (var b in S.beasts) b.still = 8 + G.MoreStill;
                    Say(FxKind.Calm, 3, 1, 0);
                    return;
                case "greenman":
                    for (int p = 0; p < Plots; p++) if (!S.plots[p].Empty) Grow(p);
                    return;
            }
            for (int p = 0; p < Plots; p++) // soft rain
            {
                var t = S.plots[p];
                if (t.Empty) continue;
                t.hp = MaxHealth(p);
                t.grown += 20 + G.MoreRain;
                Tell(FxKind.Mended, p, 0, t.card);
            }
        }

        // ---------- time ----------

        public void Tick(double dt)
        {
            if (S.over) return;
            S.time += dt;
            if (S.bossOut) S.bossTime += dt;
            else
            {
                bool before = Weather;
                double was = S.seasonTime;
                S.seasonTime += dt;
                if (!before && Weather) Say(FxKind.Weather, 3, 1, S.season);
                if (Is(Rule.Fire) && S.season == 1 && was < Length(1) / 2 && S.seasonTime >= Length(1) / 2) Burn();
            }
            if ((S.breath += dt) >= Breath) { S.breath -= Breath; TakeBreath(true); }
            GrowAndStrike(dt);
            if (S.over) return;
            MoveBeasts(dt);
            if (S.over) return;
            Send(dt);
            Watch(dt);
        }

        /// <summary>Whether the abbot's wish is kept yet, or can be no longer.</summary>
        void Watch(double dt)
        {
            if (S.bossOut) S.overtime += dt;
            var pine = S.plots[First];
            S.pineLow = Math.Min(S.pineLow, pine.hp / MaxHealth(First));
            if (S.wish == "" || S.wishKept || S.wishLost || (watch -= dt) > 0) return;
            watch = 0.5;
            int w = Wish.Find(S.wish);
            if (w < 0) return;
            if (Wish.All[w].Kept(this)) { S.wishKept = true; Say(FxKind.Wish, 3, 1, 1); }
            else if (Wish.All[w].Broken != null && Wish.All[w].Broken(this)) { S.wishLost = true; Say(FxKind.Wish, 3, 1, 0); }
        }
        double watch;

        void TakeBreath(bool show)
        {
            if (show && FromStore > 0) { double pay = FromStore; S.store -= pay; S.sugar += pay; }
            for (int p = 0; p < Plots; p++)
            {
                var t = S.plots[p];
                if (t.Empty) continue;
                int n = Sugar(p);
                S.sugar += n;
                S.sugarMade += n;
                int honey = Honey(p);
                if (honey > 0) { S.sugar += honey; S.sugarMade += honey; if (show) { Tell(FxKind.Honey, p, honey, t.helper); Did?.Invoke(t.helper); } }
                if (show && n > 0) Tell(FxKind.Sugar, p, n, t.card);
                if (show && Mends(p) && t.hp < MaxHealth(p)) t.hp = Math.Min(MaxHealth(p), t.hp + (t.stage + 1) * 3 + G.MoreMend);
            }
        }

        bool Mends(int p)
        {
            if (S.plots[p].threads) return true;
            foreach (int q in Beside(p)) if (!S.plots[q].Empty && S.plots[q].threads) return true;
            return false;
        }

        void GrowAndStrike(double dt)
        {
            if (S.hush > 0) S.hush -= dt;
            for (int p = 0; p < Plots; p++)
            {
                var t = S.plots[p];
                if (t.Empty) continue;
                if (t.asleep > 0) { t.asleep -= dt; continue; }
                var c = Card.All[t.card];
                bool caught = Weather && !Sheltered(p);
                if (t.stage < 3 && S.season < 3 && !(caught && S.season == 0) && Fed(p))
                {
                    t.grown += dt * (Shaded(p) && !c.LovesShade ? 0.5 : 1);
                    if (t.grown >= c.Seconds[t.stage]) Grow(p);
                }
                if (caught && S.season == 2 && Hurt(p, dt * MaxHealth(p) / 40)) continue;
                if (caught && S.season == 3) continue;
                if ((t.strike -= dt) <= 0 && (c.Strike == Strike.Drop || c.Strike == Strike.Burst || c.Strike == Strike.Far) && Hit(p, t.card, c, Power(p)))
                    t.strike = c.Every;
                if (c.Sows > 0 && t.stage >= 2 && t.strike <= 0) { Sow(p, 1, t.card); t.strike = c.Sows; }
                if (t.helper < 0 || S.hush > 0) continue;
                var h = Card.All[t.helper];
                if ((t.helperStrike -= dt) <= 0 && Hit(p, t.helper, h, HelperPower(p)))
                    t.helperStrike = h.Every / (G.QuickHelpers ? 2 : 1) / (Berries(p) ? 2 : 1);
            }
        }

        static double Way(Beast b) => Math.Abs(b.x - 3) + Math.Abs(b.y - 1);

        /// <summary>Under water, where nothing can strike it.</summary>
        static bool Under(Beast b) => b.away > 0 && b.Kind.Trick == Trick.Dive;
        /// <summary>How far a tree sees in the dark that the Night Mare brings.</summary>
        public const double Sight = 2.3;

        bool Hit(int p, int card, Card c, int power)
        {
            double x = Col(p), y = Row(p);
            Beast best = null;
            striker = card;
            switch (c.Strike)
            {
                case Strike.Honey: return false;
                case Strike.Heal:
                    bool any = Mend(p, power * 2);
                    foreach (int q in Beside(p)) any |= Mend(q, power * 2);
                    if (any) Did?.Invoke(card);
                    return any;
                case Strike.Sow:
                    Sow(p, power, card);
                    Did?.Invoke(card);
                    return true;
                case Strike.Row:
                case Strike.Drive:
                    foreach (var b in S.beasts) if (Math.Abs(b.y - y) < 0.5 && b.x > -0.9 && b.x < Cols - 0.1 && !Under(b)) { best = b; break; }
                    if (best == null) return false;
                    Happened.Add(new Fx { Kind = FxKind.Row, X = x, Y = y, Card = card, Amount = power });
                    for (int i = S.beasts.Count - 1; i >= 0; i--) if (Math.Abs(S.beasts[i].y - y) < 0.5 && S.beasts[i].x > -0.9 && S.beasts[i].x < Cols - 0.1)
                        {
                            var b = S.beasts[i];
                            // A great beast is not to be pushed about.
                            if (c.Strike == Strike.Drive && !b.Kind.Boss && Math.Abs(b.x - 3) > 0.01) b.x += b.side;
                            Wound(b, power);
                        }
                    return true;
            }
            foreach (var b in S.beasts)
            {
                if (b.x < -0.8 || b.x > Cols - 0.2 || Under(b)) continue;
                bool far = c.Strike == Strike.Far || c.Strike == Strike.Strongest;
                double dx = b.x - x, dy = b.y - y;
                if (b.Kind.Trick == Trick.Dark && dx * dx + dy * dy > Sight * Sight) continue;
                if (c.Strike == Strike.Spear ? Math.Abs(dy) >= 0.5 : !far && dx * dx + dy * dy > c.Reach * c.Reach) continue;
                if (best == null || (c.Strike == Strike.Strongest ? b.hp > best.hp : Way(b) < Way(best))) best = b;
            }
            if (best == null) return false;
            Happened.Add(new Fx { Kind = c.Strike == Strike.Burst ? FxKind.Burst : FxKind.Shot, X = x, Y = y, X2 = best.x, Y2 = best.y, Card = card, Amount = power });
            if (c.Sticky) best.slow = 1.6;
            if (c.Strike == Strike.Burst)
            {
                double bx = best.x, by = best.y;
                for (int i = S.beasts.Count - 1; i >= 0; i--)
                {
                    double dx = S.beasts[i].x - bx, dy = S.beasts[i].y - by;
                    if (dx * dx + dy * dy < 0.8) Wound(S.beasts[i], power);
                }
            }
            else Wound(best, best.Kind.Leaps && c.Id == "fox" ? power * 2 : power);
            return true;
        }

        bool Mend(int p, int by)
        {
            var t = S.plots[p];
            if (t.Empty || t.hp >= MaxHealth(p)) return false;
            t.hp = Math.Min(MaxHealth(p), t.hp + by);
            Tell(FxKind.Mended, p, by, t.card);
            return true;
        }

        void Sow(int from, int times, int card)
        {
            Happened.Add(new Fx { Kind = FxKind.Sown, X = Col(from), Y = Row(from), Card = card });
            for (int n = 0; n < times; n++)
            {
                var free = new List<int>();
                var trees = new List<int>();
                var thin = new List<int>();
                for (int p = 0; p < Plots; p++)
                {
                    if (S.plots[p].Empty) { free.Add(p); continue; }
                    trees.Add(p);
                    if (S.plots[p].rings < SownBoughs) thin.Add(p);
                }
                if (free.Count > 0) Plant(free[Roll(free.Count)], S.plots[trees[Roll(trees.Count)]].card, G.StartStage, false);
                else if (thin.Count > 0) Grow(thin[Roll(thin.Count)]);
                else return;
            }
        }
        /// <summary>Seeds that come up by themselves fill a wood, but only cards played by hand make its trees mighty.</summary>
        public const int SownBoughs = 3;

        /// <summary>Your own quill: scratches at a creature under it.</summary>
        public bool Scratch(double x, double y)
        {
            Beast best = null;
            double near = 0.35;
            foreach (var b in S.beasts)
            {
                double d = (b.x - x) * (b.x - x) + (b.y - y) * (b.y - y);
                if (d < near) { near = d; best = b; }
            }
            if (best == null) return false;
            striker = -1;
            // On a great beast the quill does a little of the work in every year, never most of it.
            if (best.Kind.Boss) Take(best, best.max / 400);
            else Wound(best, 1 + (int)(Hardness / 3));
            return true;
        }

        void Wound(Beast b, int by) => Take(b, Math.Max(1, by - b.Kind.Armour));

        /// <summary>The card that is striking now, or -1 for the quill.</summary>
        int striker = -1;

        void Take(Beast b, double by)
        {
            if (b.hp <= 0 || Under(b)) return;
            if (b.away > 0 && b.Kind.Trick == Trick.Kneel) by /= 4;
            // A raging beast forgets to guard itself, so no fight drags on.
            b.hp -= by * (b.Kind.Boss ? (1 + Rage) / 2 : 1);
            if (b.hp > 0) return;
            if (b.Kind.Trick == Trick.Rise && b.turns == 0)
            {
                b.turns = 1; b.hp = b.max * 0.4; b.still = 2.5;
                At(FxKind.Rise, b);
                return;
            }
            S.beasts.Remove(b);
            S.felled++;
            if (striker >= 0) Did?.Invoke(striker);
            S.sugar += b.Kind.Reward;
            Happened.Add(new Fx { Kind = FxKind.Felled, X = b.x, Y = b.y, Amount = b.Kind.Reward, Card = b.kind });
            if (b.Kind.Boss) { BossBeaten(b); return; }
            if (++S.drops >= (Is(Rule.Deer) ? DropEvery / 2 : DropEvery))
            {
                S.drops = 0;
                int best = 0;
                for (int i = 0; i < packetsOpen.Length; i++) if (packetsOpen[i]) best = i;
                S.waiting.Add(best);
                Happened.Add(new Fx { Kind = FxKind.Packet, X = b.x, Y = b.y, Card = best });
            }
        }

        void BossBeaten(Beast b)
        {
            Beat?.Invoke(b.kind);
            if (S.swiftest <= 0 || S.bossTime < S.swiftest) S.swiftest = S.bossTime;
            if (S.season == 2) CallLeavesHome();
            if (S.season == 3) { S.over = S.won = true; return; }
            S.season++;
            S.seasonTime = 0;
            S.bossOut = false;
            S.bossTime = 0;
            S.waves = 0;
            S.calm = S.hush = 0;
            for (int i = 0; i < S.bought.Length; i++) S.bought[i] -= S.bought[i] * (G.Forgets - 1) / G.Forgets;
            foreach (var t in S.plots) if (t.asleep > 60) t.asleep = 0; // frozen until he was gone
            Array.Clear(S.gone, 0, S.gone.Length);
            S.nextWave = 6;
            Say(FxKind.Season, 3, 1, S.season);
        }

        /// <summary>Before the leaves fall, each tree draws what is worth keeping back out of them, and lives on it through the winter.</summary>
        void CallLeavesHome()
        {
            for (int p = 0; p < Plots; p++)
            {
                var t = S.plots[p];
                if (t.Empty || Card.All[t.card].Evergreen) continue;
                int n = Leaves(p) * G.LeafWorth;
                S.store += n;
                Tell(FxKind.Leaves, p, n, t.card);
                if (G.LeavesToWood) { Grow(p); Grow(p); }
            }
        }

        // ---------- the creatures ----------

        // How many times its written life a creature has, and how many times as hard it bites. The first row is the very first
        // year, then one for each year of the book; the columns are the seasons. Found by Tools/check tune, for fights of an even length.
        public static readonly double[,] LifeTimes =
        {
            { 0.6, 0.9, 3.4, 2 },
            { 0.6, 0.9, 3.4, 2 },
            { 0.89, 2.5, 4.2, 2.9 },
            { 1.3, 4.6, 7.4, 4.6 },
            { 1.4, 6.4, 8, 5.7 },
            { 2.4, 9.1, 9.6, 7.7 },
        };
        public static readonly double[,] BossLife =
        {
            { 0.3, 1.1, 1.9, 3 },
            { 0.3, 1.1, 1.9, 2.6 },
            { 1.1, 1.3, 3.4, 3.6 },
            { 1.7, 2.6, 5.2, 6 },
            { 1.9, 3.6, 6, 8.3 },
            { 2.4, 4, 6.7, 10 },
        };
        public static readonly double[,] BossBite =
        {
            { 6, 1.1, 6, 6 },
            { 6, 5, 3.4, 6 },
            { 6, 5.9, 6, 6 },
            { 6, 6, 6, 6 },
            { 6, 6, 6, 6 },
            { 6, 6, 6, 6 },
        };
        public static readonly double[] BiteTimes = { 1, 1.2, 1.8, 3, 4, 5 };
        /// <summary>Which row of the tables this year is played by.</summary>
        public int Page => Math.Min(S.trial >= 0 ? S.trial : S.chapter, LifeTimes.GetLength(0) - 1);
        public double Hardness => LifeTimes[Page, S.season] * DeepLife[Deep] * Mercy;
        /// <summary>Each year lost one after another makes the creatures of the next weaker, so that no wood is a wall.</summary>
        public double Mercy => Math.Pow(0.88, Math.Min(S.mercy, 8));

        // The same again for each wood already grown: what is kept from wood to wood must be met by stronger beasts.
        public static readonly double[] DeepLife = { 1.3, 2.9, 2.9, 2.9, 4.7, 5, 5, 7.6, 9.3 };
        public static readonly double[] DeepBoss = { 10, 18, 18, 25, 34, 39, 47, 47, 63 };
        public static readonly double[] DeepBite = { 6, 6, 6, 6, 6, 6, 6, 6, 6 };
        int Deep => Math.Min(S.deep, DeepLife.Length - 1);
        /// <summary>Until the first year of the book is won the great beasts are kinder still, for whoever plays it has hardly seen one.</summary>
        public static readonly double[] FirstOfAll = { 1, 0.2, 0.6, 0.36 };
        bool Newcomer => S.deep == 0 && Page <= 1;
        /// <summary>In the last year of a wood the great beasts have this many times the life.</summary>
        public const double Crowned = 1.25;

        /// <summary>A boss that is left too long grows wild, and so do all who follow it.</summary>
        public double Rage => S.bossTime <= 60 ? 1 : 1 + (S.bossTime - 60) / 15;

        void Send(double dt)
        {
            if (!S.bossOut && S.seasonTime >= Length(S.season))
            {
                S.bossOut = true;
                int great = Array.IndexOf(BeastKind.All, Closing);
                Add(great, Roll(2) == 0 ? -1 : 1, Closing.Trick == Trick.Dive ? Rows - 1 : 1);
                Say(FxKind.Boss, 3, 1, great);
                return;
            }
            if ((S.nextWave -= dt) > 0) return;
            S.nextWave = WaveEvery;
            S.waves++;
            int budget = 2 + S.waves / 2 + S.season * 5 + (Math.Min(S.chapter, 6) - 1) * 2;
            int side = Roll(2) == 0 ? -1 : 1;
            for (int tries = 0; budget > 0 && tries < 24 && S.beasts.Count < 60; tries++)
            {
                int k = Roll(BeastKind.Common);
                var kind = BeastKind.All[k];
                bool stag = kind.Id == "stag" && Is(Rule.Deer);
                int cost = stag ? 7 : kind.Cost;
                if (S.season < kind.From && !stag || S.season >= kind.Until || cost > budget) continue;
                if (S.season > 0 && Roll(3) == 0) side = -side;
                int row = Roll(Rows);
                for (int i = 0; i < kind.Flock && budget >= cost; i++) { Add(k, side, row); budget -= cost; }
            }
        }

        /// <summary>The great beast that is on the page, or that will close this season.</summary>
        public BeastKind Closing
        {
            get
            {
                if (S.bossOut) foreach (var b in S.beasts) if (b.Kind.Boss) return b.Kind;
                return BeastKind.Closing(S.wood < 0 ? 0 : S.wood, S.nature, S.season);
            }
        }

        void Add(int kind, int side, int row)
        {
            bool boss = BeastKind.All[kind].Boss;
            double life = Math.Ceiling((boss ? BeastKind.All[kind].LifeIn(S.season) : BeastKind.All[kind].Life) * (boss ? BossLife[Page, S.season] * DeepBoss[Deep] * Mercy * (S.last ? Crowned : 1) * (Newcomer ? FirstOfAll[S.season] : 1) : Hardness));
            S.beasts.Add(new Beast { id = S.nextId++, kind = kind, side = side, row = row, y = row, x = (side < 0 ? -1.2 : Cols + 0.2) + side * Roll(100) * 0.006, hp = life, max = life, special = 5 });
            Came?.Invoke(kind);
        }

        void MoveBeasts(double dt)
        {
            for (int i = S.beasts.Count - 1; i >= 0; i--)
            {
                if (i >= S.beasts.Count) continue; // one bite can fell several
                var b = S.beasts[i];
                var k = b.Kind;
                if (b.slow > 0) b.slow -= dt;
                if (b.still > 0) { b.still -= dt; continue; }
                if (b.away > 0)
                {
                    b.away -= dt;
                    if (k.Trick != Trick.Charge) continue; // under water or on his knees
                }
                if (k.Boss && (b.special -= dt) <= 0) Special(b);
                int p = InTheWay(b);
                if (p >= 0)
                {
                    if (k.Leaps && !b.leapt && !S.plots[p].first) { b.leapt = true; Leap(b, p); continue; }
                    b.leapt = true;
                    var t = S.plots[p];
                    if (t.card >= 0 && Card.All[t.card].Strike == Strike.Bitten && t.asleep <= 0)
                    {
                        // Bitten trees answer once a second, whoever is biting.
                        if ((t.strike -= dt) <= 0) { t.strike = 1; striker = t.card; WoundBiters(p); if (!S.beasts.Contains(b)) continue; }
                    }
                    double bites = dt;
                    if (b.away > 0) { b.away = 0; bites = 4; Tell(FxKind.Bite, p, 0, S.plots[p].card); } // the end of a charge
                    if (Hurt(p, k.BiteIn(S.season) * (k.Boss ? BossBiteHardness : BiteHardness) * bites, b) && S.over) return;
                    continue;
                }
                double step = k.Speed * dt * (b.slow > 0 ? 0.5 : 1) * (b.away > 0 ? 5 : 1);
                if (Math.Abs(b.x - 3) <= step && Math.Abs(b.y - 1) > 0.01) { b.x = 3; b.y += Math.Sign(1 - b.y) * step; }
                else b.x -= b.side * step;
            }
        }

        double BiteHardness => Math.Min(12, BiteTimes[Page] * DeepBite[Deep]) * Mercy * Rage;
        double BossBiteHardness => Math.Min(MostBite[S.season], BossBite[Page, S.season] * DeepBite[Deep]) * Mercy * Rage;
        /// <summary>However strong a great beast grows, an Ancient tree stands in its way for some seconds.</summary>
        static readonly double[] MostBite = { 14, 7, 6, 4.5 };

        void Leap(Beast b, int p)
        {
            if (Math.Abs(b.x - 3) < 0.01) b.y = 1 + Math.Sign(b.y - 1) * 0.55;
            else b.x = Col(p) - b.side * 0.55;
            if (Col(p) == 3) b.x = 3;
        }

        /// <summary>The tree a creature has come up against, or -1.</summary>
        int InTheWay(Beast b)
        {
            if (Math.Abs(b.x - 3) < 0.01) return Math.Abs(b.y - 1) <= 0.56 ? First : -1;
            double dir = -b.side;
            int row = (int)Math.Round(b.y);
            for (int c = 0; c < Cols; c++)
            {
                double ahead = (c - b.x) * dir;
                if (ahead > 0 && ahead <= 0.5 && !S.plots[row * Cols + c].Empty) return row * Cols + c;
            }
            return -1;
        }

        /// <summary>The tree that a creature is biting now, or -1 while it walks or rests.</summary>
        public int Bites(Beast b) => b.still > 0 || b.away > 0 ? -1 : InTheWay(b);

        void WoundBiters(int p)
        {
            int by = Power(p);
            for (int i = S.beasts.Count - 1; i >= 0; i--)
                if (i < S.beasts.Count && InTheWay(S.beasts[i]) == p) Wound(S.beasts[i], by);
            Tell(FxKind.Bite, p, by, S.plots[p].card);
        }

        /// <summary>Takes life from a tree. True if that was the end of it.</summary>
        bool Hurt(int p, double by, Beast who = null)
        {
            var t = S.plots[p];
            if (t.Empty || (t.hp -= by) > 0) return false;
            if (!t.first)
            {
                S.eaten++;
                if (Col(p) <= 3) S.gone[Row(p) * 2]++;
                if (Col(p) >= 3) S.gone[Row(p) * 2 + 1]++;
            }
            else if (who != null) { S.slayer = who.kind; S.slainRow = who.row; S.slainSide = who.side; }
            Lose(p);
            return true;
        }

        void Lose(int p)
        {
            Tell(FxKind.Lost, p, 0, S.plots[p].card);
            if (S.plots[p].first) { S.over = true; return; }
            S.plots[p] = new Plot();
        }

        // ---------- what the player is told of the creatures ----------

        static readonly string[] RowNames = { "back", "middle", "front" };

        /// <summary>Two cards the player knows and can find this year that are good against a creature, or "" if there are none yet.</summary>
        public string Against(BeastKind b)
        {
            string one = "";
            foreach (string id in b.Answers)
            {
                int c = Card.Find(id);
                if (!Known[c] || !Seen(c) || !Open(Card.All[c].Packet)) continue;
                if (one != "") return "Good against it: " + one + " and " + Card.All[c].Name + ".";
                one = Card.All[c].Name;
            }
            return one == "" ? "" : "Good against it: " + one + ".";
        }

        /// <summary>For the closing page of a lost year: where the wood broke, what broke it, and one thing that would have helped.</summary>
        public string WhyLost()
        {
            if (S.won) return "";
            if (S.slayer < 0) return S.season == 2 ? "The Great Wind tore it down. Two trees beside it would have sheltered it." : "";
            var k = BeastKind.All[S.slayer];
            int eaten = S.gone[S.slainRow * 2 + (S.slainSide < 0 ? 0 : 1)];
            string words = (k.Boss ? k.Name : "A " + k.Name.ToLowerInvariant()) + " broke through the " + RowNames[S.slainRow] + " row from the " + (S.slainSide < 0 ? "left" : "right")
                + (eaten > 0 ? " and ate " + Scribe.Count(eaten, "tree") + " there. " : ", where no tree stopped it. ");
            if (k.Boss && Rage > 1) return words + "After a minute it began to rage: more trees that attack would have driven it off before that.";
            return words + (eaten == 0 ? "Trees in that row would have held it up." : Against(k));
        }

        void Special(Beast b)
        {
            switch (b.Kind.Trick)
            {
                case Trick.Scorch:
                    b.special = 6;
                    Happened.Add(new Fx { Kind = FxKind.Scorch, X = b.x, Y = b.y, Amount = -b.side });
                    for (int c = 0; c < Cols; c++) if ((c - b.x) * -b.side > 0 && (c - b.x) * -b.side < 3) Hurt((int)Math.Round(b.y) * Cols + c, 10 * BossBiteHardness, b);
                    break;
                case Trick.Horn:
                    b.special = 7;
                    At(FxKind.Horn, b);
                    for (int r = 0; r < Rows; r++) Add(BeastKind.Find("hare"), b.side, r);
                    break;
                case Trick.Cold:
                    b.special = 6;
                    At(FxKind.Cold, b);
                    for (int p = 0; p < Plots; p++) if (Near(b, p, 2)) S.plots[p].asleep = Math.Max(2.5, S.plots[p].asleep);
                    break;
                case Trick.Dive: b.special = 7; b.away = 2.5; At(FxKind.Dive, b); break;
                case Trick.Kneel: b.special = 9; b.away = 3; At(FxKind.Kneel, b); break;
                case Trick.Charge: b.special = 8; b.away = 2.5; At(FxKind.Charge, b); break;
                case Trick.Gnaw: b.special = Gnaw(b) ? 6 : 0.5; break;
                case Trick.Stone: b.special = Stare(b) ? 5 : 1; break;
                case Trick.Burn: b.special = 5; Burn(b); break;
                case Trick.Hop:
                    int over = InTheWay(b);
                    if (over < 0 || over == First) { b.special = 0.5; break; }
                    b.special = 6;
                    At(FxKind.Hop, b);
                    Leap(b, over);
                    break;
                case Trick.Song: b.special = 9; Sing(b); break;
                case Trick.Gale: b.special = 6; Flap(b); break;
                case Trick.Heal:
                    b.special = 1;
                    if (Rage > 1 || b.hp >= b.max) break;
                    b.hp = Math.Min(b.max, b.hp + b.max * 0.01);
                    if (b.turns++ % 4 == 0) At(FxKind.Heal, b);
                    break;
                case Trick.Climb:
                    b.special = 5;
                    if (Math.Abs(b.x - 3) < 0.7) break;
                    At(FxKind.Climb, b);
                    b.y = ((int)Math.Round(b.y) + 1 + Roll(2)) % Rows;
                    break;
                case Trick.Freeze: b.special = 5; Freeze(1000); break;
                case Trick.Heads: // one head after another, in the order of the woods
                    b.special = 4;
                    switch (b.turns++ % 7)
                    {
                        case 0: Gnaw(b); break;
                        case 1: Stare(b); break;
                        case 2: Burn(b); break;
                        case 3: Sing(b); break;
                        case 4: Flap(b); break;
                        case 5: Happened.Add(new Fx { Kind = FxKind.Horn, X = b.x, Y = b.y, Amount = 1 }); for (int r = 0; r < Rows; r += 2) Add(BeastKind.Find("wolf"), b.side, r); break;
                        default: Freeze(8); break;
                    }
                    break;
                default: b.special = 1e9; break;
            }
        }

        bool Near(Beast b, int p, double far) => !S.plots[p].Empty && Math.Abs(Col(p) - b.x) < far && Math.Abs(Row(p) - b.y) < 1.2;

        /// <summary>Takes half the life of the tree before it, but for the First Pine.</summary>
        bool Gnaw(Beast b)
        {
            int p = InTheWay(b);
            if (p < 0 || p == First) return false;
            Tell(FxKind.Gnaw, p, 0, S.plots[p].card);
            Hurt(p, MaxHealth(p) / 2.0, b);
            return true;
        }

        /// <summary>Turns the strongest tree that it can see to stone for a while.</summary>
        bool Stare(Beast b)
        {
            int best = -1, most = 0;
            for (int p = 0; p < Plots; p++)
            {
                if (S.plots[p].Empty || S.plots[p].asleep > 0 || Math.Abs(Col(p) - b.x) > 3.5) continue;
                int strong = Power(p) + (S.plots[p].helper >= 0 ? HelperPower(p) : 0);
                if (strong > most) { most = strong; best = p; }
            }
            if (best < 0) return false;
            S.plots[best].asleep = 7;
            Tell(FxKind.Stone, best, 0, S.plots[best].card);
            return true;
        }

        void Burn(Beast b)
        {
            At(FxKind.Burn, b);
            for (int p = 0; p < Plots; p++) if (Near(b, p, 1.6)) Hurt(p, 6 * BossBiteHardness * b.Kind.BiteIn(S.season) / 12, b);
        }

        void Sing(Beast b) { S.hush = 4.5; At(FxKind.Song, b); }

        /// <summary>Beats its wings: whatever has not two trees beside it is hurt.</summary>
        void Flap(Beast b)
        {
            At(FxKind.Gale, b);
            for (int p = 0; p < Plots; p++) if (!S.plots[p].Empty && !Sheltered(p)) Hurt(p, MaxHealth(p) / 4.0, b);
        }

        /// <summary>One more tree without needles or green leaves goes still.</summary>
        void Freeze(double seconds)
        {
            var bare = new List<int>();
            for (int p = 0; p < Plots; p++) if (!S.plots[p].Empty && S.plots[p].asleep <= 0 && !Card.All[S.plots[p].card].Evergreen) bare.Add(p);
            if (bare.Count == 0) return;
            int one = bare[Roll(bare.Count)];
            S.plots[one].asleep = seconds;
            Tell(FxKind.Freeze, one, 0, S.plots[one].card);
        }

        void At(FxKind kind, Beast b) => Happened.Add(new Fx { Kind = kind, X = b.x, Y = b.y, Card = b.kind });

        // ---------- chance, and telling ----------

        /// <summary>0 up to but not including n.</summary>
        int Roll(int n)
        {
            S.dice ^= S.dice << 13; S.dice ^= S.dice >> 17; S.dice ^= S.dice << 5;
            return (int)(S.dice % (uint)n);
        }

        void Tell(FxKind kind, int p, int amount, int card) => Happened.Add(new Fx { Kind = kind, X = Col(p), Y = Row(p), Amount = amount, Card = card });
        void Say(FxKind kind, double x, double y, int amount) => Happened.Add(new Fx { Kind = kind, X = x, Y = y, Amount = amount });
    }
}
