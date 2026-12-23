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
        public double x, y, hp, max, slow, special;
        public bool leapt;
        public BeastKind Kind => BeastKind.All[kind];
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
    }

    public enum FxKind { Sugar, Shot, Burst, Row, Bite, Felled, Planted, Grew, Ring, Mended, Lost, Leaves, Boss, Season, Scorch, Horn, Cold, Packet, Weather, Sown }

    /// <summary>Something that happened, for the page to show.</summary>
    public struct Fx { public FxKind Kind; public double X, Y, X2, Y2; public int Amount, Card; }

    /// <summary>
    /// One year in the forest: a page of three rows and seven columns with the First Pine in the middle. Trees make sugar
    /// from light, sugar buys packets, and creatures come out of both margins. Knows nothing of Unity.
    /// </summary>
    public sealed class Field
    {
        public const int Cols = 7, Rows = 3, Plots = Cols * Rows, First = 10;
        public const double Breath = 4, SeasonLength = 130, WaveEvery = 9, WeatherFrom = 65, WeatherFor = 25;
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
        /// <summary>The kinds of tree that the old growth still lacks.</summary>
        public readonly bool[] Wanted = new bool[Card.All.Count];

        public Field(YearState s, Gifts g, bool[] packetsOpen) { S = s; G = g; this.packetsOpen = packetsOpen; }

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

        public bool Weather => S.seasonTime >= WeatherFrom && S.seasonTime < WeatherFrom + WeatherFor;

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
            foreach (int q in Beside(p))
            {
                var o = S.plots[q];
                if (o.Empty) continue;
                if (o.stage >= S.plots[p].stage + 2 || o.stage >= 2 && Card.All[o.card].Id == "beech" && Card.All[S.plots[p].card].Id != "beech") return true;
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

        /// <summary>Leaves at work: its own, those its neighbours help it to, and what the shade does to them.</summary>
        public int Leaves(int p)
        {
            var t = S.plots[p];
            if (t.Empty) return 0;
            var c = Card.All[t.card];
            int n = c.Leaves[t.stage] + (t.first ? 2 : 0) + G.Leaves[t.card] + t.rings * (c.Leaves[3] / 4 + 1);
            if (Shaded(p)) n = c.LovesShade ? n + t.stage + 1 : Math.Max(1, n / 2);
            if (t.stage > 1) n += Kinds(p) * G.MixedWood;
            foreach (int q in Beside(p))
            {
                var o = S.plots[q];
                if (!o.Empty && Card.All[o.card].Feeds != null) n += Card.All[o.card].Feeds[o.stage] + G.AlderFeeds + o.rings / 2;
            }
            return t.gilt ? n * 2 : n;
        }

        /// <summary>Sugar each leaf makes in a breath.</summary>
        public int Sun(int p)
        {
            if (S.season == 3 && !Card.All[S.plots[p].card].Evergreen) return 0;
            return S.season == 1 ? 2 : 1;
        }

        public int Sugar(int p) => S.plots[p].Empty || Weather && S.season == 1 && !Sheltered(p) ? 0 : Leaves(p) * Sun(p);

        public int SugarABreath { get { int n = 0; for (int p = 0; p < Plots; p++) n += Sugar(p); return n; } }

        public int MaxHealth(int p)
        {
            var t = S.plots[p];
            var c = Card.All[t.card];
            int h = c.Health[t.stage] + t.rings * (c.Health[3] / 4);
            if (t.gilt) h *= 2;
            if (t.first) h += G.FirstHealth;
            if (t.old) h += c.Health[3];
            return h;
        }

        public int Power(int p)
        {
            var t = S.plots[p];
            var c = Card.All[t.card];
            if (c.Strike == Strike.None) return 0;
            int n = c.Power[t.stage] + G.Power[t.card] + t.rings * (c.Power[3] / 5 + 1);
            if (t.stage > 0) n += (int)Math.Ceiling(Lent(p) * (c.Every > 0 ? c.Every : 1));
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
                int lends = Card.All[o.card].Lends[o.stage];
                n += o.gilt ? lends * 2 : lends;
            }
            return n;
        }

        public int HelperPower(int p)
        {
            var t = S.plots[p];
            int n = Card.All[t.helper].Power[0] * (t.helperRank + 1);
            return t.helperGilt ? n * 2 : n;
        }

        // ---------- packets and cards ----------

        public bool Open(int packet) => packetsOpen[packet];
        public static double Dearer = 0.25;
        public int Price(int packet)
        {
            int n = 0;
            foreach (int b in S.bought) n += b;
            return Math.Max(5, (int)(Packet.All[packet].Price * (20L + n * (n + 5) + (long)(n * n * n * Dearer)) / 20) - G.Cheaper);
        }

        public bool Buy(int packet)
        {
            if (S.over || !Open(packet) || S.sugar < Price(packet)) return false;
            S.sugar -= Price(packet);
            S.bought[packet]++;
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
            while (drawn.Count < G.CardsInPacket)
            {
                int c = Draw(packet, drawn.Count == 0); // the first card is always a tree
                drawn.Add(new Held { card = c, gilt = Card.All[c].Sort != Sort.Sky && Card.All[c].Sort != Sort.Root && Roll(G.GiltOneIn) == 0 });
            }
            foreach (var h in drawn) { S.hand.Add(h); Drew?.Invoke(h.card); }
            return drawn;
        }

        int Draw(int packet, bool tree)
        {
            int all = 0;
            foreach (var c in Card.All) if (c.Packet == packet && (!tree || c.IsTree)) all += c.Weight;
            int n = Roll(all);
            for (int i = 0; i < Card.All.Count; i++)
            {
                var c = Card.All[i];
                if (c.Packet != packet || tree && !c.IsTree) continue;
                if ((n -= c.Weight) < 0) return i;
            }
            return 0;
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
            if (c.Sort == Sort.Root) { t.threads = true; Tell(FxKind.Planted, p, 0, h.card); return true; }
            if (c.Sort == Sort.Helper)
            {
                if (use == Use.Grow) t.helperRank++;
                else { t.helper = h.card; t.helperRank = 0; t.helperGilt = false; t.helperStrike = c.Every; }
                t.helperGilt |= h.gilt;
                Tell(FxKind.Planted, p, 0, h.card);
                return true;
            }
            if (use == Use.Grow)
            {
                t.gilt |= h.gilt;
                Grow(p);
            }
            else Plant(p, h.card, G.StartStage, h.gilt);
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
                ? new Plot { card = was.card, stage = Math.Min(3, was.stage + 1), rings = was.rings + (was.stage == 3 ? 1 : 0), gilt = was.gilt || h.gilt, first = was.first, threads = was.threads }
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

        public int CompostWorth(int card) => Math.Max(3, Price(Card.All[card].Packet) / 6);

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
            if (t.stage < 3) { t.stage++; Tell(FxKind.Grew, p, t.stage, t.card); }
            else { t.rings++; Tell(FxKind.Ring, p, t.rings, t.card); }
            t.hp = MaxHealth(p);
        }

        void Cast(Card c)
        {
            if (c.Id == "longday")
            {
                for (int i = 0; i < LongDayBreaths; i++) TakeBreath(i == 0);
                return;
            }
            for (int p = 0; p < Plots; p++) // soft rain
            {
                var t = S.plots[p];
                if (t.Empty) continue;
                t.hp = MaxHealth(p);
                t.grown += 20;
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
                S.seasonTime += dt;
                if (!before && Weather) Say(FxKind.Weather, 3, 1, S.season);
            }
            if ((S.breath += dt) >= Breath) { S.breath -= Breath; TakeBreath(true); }
            GrowAndStrike(dt);
            if (S.over) return;
            MoveBeasts(dt);
            if (S.over) return;
            Send(dt);
        }

        void TakeBreath(bool show)
        {
            for (int p = 0; p < Plots; p++)
            {
                var t = S.plots[p];
                if (t.Empty) continue;
                int n = Sugar(p);
                S.sugar += n;
                S.sugarMade += n;
                if (show && n > 0) Tell(FxKind.Sugar, p, n, t.card);
                if (show && Mends(p) && t.hp < MaxHealth(p)) t.hp = Math.Min(MaxHealth(p), t.hp + (t.stage + 1) * 3);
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
            for (int p = 0; p < Plots; p++)
            {
                var t = S.plots[p];
                if (t.Empty) continue;
                if (t.asleep > 0) { t.asleep -= dt; continue; }
                var c = Card.All[t.card];
                bool caught = Weather && !Sheltered(p);
                if (t.stage < 3 && S.season < 3 && !(caught && S.season == 0))
                {
                    t.grown += dt * (Shaded(p) && !c.LovesShade ? 0.5 : 1);
                    if (t.grown >= c.Seconds[t.stage]) Grow(p);
                }
                if (caught && S.season == 2 && Hurt(p, dt * MaxHealth(p) / 40)) continue;
                if (caught && S.season == 3) continue;
                if ((t.strike -= dt) <= 0 && (c.Strike == Strike.Drop || c.Strike == Strike.Burst || c.Strike == Strike.Far) && Hit(p, t.card, c, Power(p)))
                    t.strike = c.Every;
                if (t.helper < 0) continue;
                var h = Card.All[t.helper];
                if ((t.helperStrike -= dt) <= 0 && Hit(p, t.helper, h, HelperPower(p)))
                    t.helperStrike = h.Every / (G.QuickHelpers ? 2 : 1);
            }
        }

        static double Way(Beast b) => Math.Abs(b.x - 3) + Math.Abs(b.y - 1);

        bool Hit(int p, int card, Card c, int power)
        {
            double x = Col(p), y = Row(p);
            Beast best = null;
            switch (c.Strike)
            {
                case Strike.Heal:
                    bool any = Mend(p, power * 2);
                    foreach (int q in Beside(p)) any |= Mend(q, power * 2);
                    return any;
                case Strike.Sow:
                    Sow(p, power);
                    return true;
                case Strike.Row:
                    foreach (var b in S.beasts) if (Math.Abs(b.y - y) < 0.5 && b.x > -0.9 && b.x < Cols - 0.1) { best = b; break; }
                    if (best == null) return false;
                    Happened.Add(new Fx { Kind = FxKind.Row, X = x, Y = y, Card = card, Amount = power });
                    for (int i = S.beasts.Count - 1; i >= 0; i--) if (Math.Abs(S.beasts[i].y - y) < 0.5 && S.beasts[i].x > -0.9 && S.beasts[i].x < Cols - 0.1) Wound(S.beasts[i], power);
                    return true;
            }
            foreach (var b in S.beasts)
            {
                if (b.x < -0.8 || b.x > Cols - 0.2) continue;
                bool far = c.Strike == Strike.Far || c.Strike == Strike.Strongest;
                double dx = b.x - x, dy = b.y - y;
                if (!far && dx * dx + dy * dy > c.Reach * c.Reach) continue;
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
            else Wound(best, power);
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

        void Sow(int from, int times)
        {
            for (int n = 0; n < times; n++)
            {
                var free = new List<int>();
                var trees = new List<int>();
                for (int p = 0; p < Plots; p++) if (S.plots[p].Empty) free.Add(p); else trees.Add(p);
                Happened.Add(new Fx { Kind = FxKind.Sown, X = Col(from), Y = Row(from) });
                if (free.Count == 0) { Grow(trees[Roll(trees.Count)]); continue; }
                Plant(free[Roll(free.Count)], S.plots[trees[Roll(trees.Count)]].card, G.StartStage, false);
            }
        }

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
            // On a great beast the quill does a little of the work in every year, never most of it.
            if (best.Kind.Boss) Take(best, best.max / 400);
            else Wound(best, 1 + (int)(Hardness / 3));
            return true;
        }

        void Wound(Beast b, int by) => Take(b, Math.Max(1, by - b.Kind.Armour));

        void Take(Beast b, double by)
        {
            if (b.hp <= 0) return;
            // A raging beast forgets to guard itself, so no fight drags on.
            b.hp -= by * (b.Kind.Boss ? (1 + Rage) / 2 : 1);
            if (b.hp > 0) return;
            S.beasts.Remove(b);
            S.felled++;
            S.sugar += b.Kind.Reward;
            Happened.Add(new Fx { Kind = FxKind.Felled, X = b.x, Y = b.y, Amount = b.Kind.Reward, Card = b.kind });
            if (b.Kind.Boss) { BossBeaten(b); return; }
            if (++S.drops >= DropEvery)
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
            if (S.season == 2) CallLeavesHome();
            if (S.season == 3) { S.over = S.won = true; return; }
            S.season++;
            S.seasonTime = 0;
            S.bossOut = false;
            S.bossTime = 0;
            S.waves = 0;
            S.nextWave = 6;
            Say(FxKind.Season, 3, 1, S.season);
        }

        /// <summary>Before the leaves fall, each tree draws what is worth keeping back out of them.</summary>
        void CallLeavesHome()
        {
            for (int p = 0; p < Plots; p++)
            {
                var t = S.plots[p];
                if (t.Empty || Card.All[t.card].Evergreen) continue;
                int n = Leaves(p) * G.LeafWorth;
                S.sugar += n;
                Tell(FxKind.Leaves, p, n, t.card);
            }
        }

        // ---------- the creatures ----------

        // How many times its written life a creature has, and how many times as hard it bites. The first row is the very first
        // year, then one for each year of the book; the columns are the seasons. Found by Tools/check tune, for fights of an even length.
        public static readonly double[,] LifeTimes =
        {
            { 1.2, 3.3, 2.6, 1.6 },
            { 1.2, 3.3, 2.9, 5.9 },
            { 2.1, 43, 28, 8.9 },
            { 3.7, 44, 33, 15 },
            { 5.1, 44, 33, 15 },
            { 14, 44, 33, 15 },
        };
        public static readonly double[,] BossLife =
        {
            { 1.8, 3, 7.1, 6.7 },
            { 2.6, 9, 16, 24 },
            { 31, 69, 92, 97 },
            { 47, 87, 130, 140 },
            { 50, 91, 130, 140 },
            { 50, 91, 130, 140 },
        };
        public static readonly double[,] BossBite =
        {
            { 6, 3.9, 6, 6 },
            { 5.2, 1.5, 1.3, 1.2 },
            { 5.4, 5.4, 5.4, 5.4 },
            { 9, 8.8, 9, 9 },
            { 12, 6.5, 7.4, 12 },
            { 15, 6.8, 5, 5 },
        };
        public static readonly double[] BiteTimes = { 1, 1.2, 1.8, 3, 4, 5 };
        /// <summary>Which row of the tables this year is played by.</summary>
        public int Page => Math.Min(S.trial >= 0 ? S.trial : S.chapter, LifeTimes.GetLength(0) - 1);
        public double Hardness => LifeTimes[Page, S.season];

        /// <summary>A boss that is left too long grows wild, and so do all who follow it.</summary>
        public double Rage => S.bossTime <= 60 ? 1 : 1 + (S.bossTime - 60) / 15;

        void Send(double dt)
        {
            if (!S.bossOut && S.seasonTime >= SeasonLength)
            {
                S.bossOut = true;
                for (int i = 0; i < BeastKind.All.Length; i++)
                    if (BeastKind.All[i].Boss && BeastKind.All[i].From == S.season) { Add(i, Roll(2) == 0 ? -1 : 1, 1); Say(FxKind.Boss, 3, 1, i); }
                return;
            }
            if ((S.nextWave -= dt) > 0) return;
            S.nextWave = WaveEvery;
            S.waves++;
            int budget = 2 + S.waves / 2 + S.season * 5 + (S.chapter - 1) * 2;
            int side = Roll(2) == 0 ? -1 : 1;
            for (int tries = 0; budget > 0 && tries < 40 && S.beasts.Count < 60; tries++)
            {
                int k = Roll(BeastKind.All.Length);
                var kind = BeastKind.All[k];
                if (kind.Boss || S.season < kind.From || S.season >= kind.Until || kind.Cost > budget) continue;
                if (S.season > 0 && Roll(3) == 0) side = -side;
                int row = Roll(Rows);
                for (int i = 0; i < kind.Flock && budget >= kind.Cost; i++) { Add(k, side, row); budget -= kind.Cost; }
            }
        }

        void Add(int kind, int side, int row)
        {
            double life = Math.Ceiling(BeastKind.All[kind].Life * (BeastKind.All[kind].Boss ? BossLife[Page, S.season] : Hardness));
            S.beasts.Add(new Beast { id = S.nextId++, kind = kind, side = side, y = row, x = (side < 0 ? -1.2 : Cols + 0.2) + side * Roll(100) * 0.006, hp = life, max = life, special = 5 });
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
                        if ((t.strike -= dt) <= 0) { t.strike = 1; WoundBiters(p); if (!S.beasts.Contains(b)) continue; }
                    }
                    if (Hurt(p, k.Bite * (k.Boss ? BossBiteHardness : BiteHardness) * dt) && S.over) return;
                    continue;
                }
                double step = k.Speed * dt * (b.slow > 0 ? 0.5 : 1);
                if (Math.Abs(b.x - 3) <= step && Math.Abs(b.y - 1) > 0.01) { b.x = 3; b.y += Math.Sign(1 - b.y) * step; }
                else b.x -= b.side * step;
            }
        }

        double BiteHardness => BiteTimes[Page] * Rage;
        double BossBiteHardness => BossBite[Page, S.season] * Rage;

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

        void WoundBiters(int p)
        {
            int by = Power(p);
            for (int i = S.beasts.Count - 1; i >= 0; i--)
                if (i < S.beasts.Count && InTheWay(S.beasts[i]) == p) Wound(S.beasts[i], by);
            Tell(FxKind.Bite, p, by, S.plots[p].card);
        }

        /// <summary>Takes life from a tree. True if that was the end of it.</summary>
        bool Hurt(int p, double by)
        {
            var t = S.plots[p];
            if (t.Empty || (t.hp -= by) > 0) return false;
            Tell(FxKind.Lost, p, 0, t.card);
            if (t.first) { S.over = true; return true; }
            S.plots[p] = new Plot();
            return true;
        }

        void Special(Beast b)
        {
            switch (b.Kind.Id)
            {
                case "drake":
                    b.special = 6;
                    Happened.Add(new Fx { Kind = FxKind.Scorch, X = b.x, Y = b.y, Amount = -b.side });
                    for (int c = 0; c < Cols; c++) if ((c - b.x) * -b.side > 0 && (c - b.x) * -b.side < 3) Hurt((int)Math.Round(b.y) * Cols + c, 10 * BossBiteHardness);
                    break;
                case "hareking":
                    b.special = 7;
                    Happened.Add(new Fx { Kind = FxKind.Horn, X = b.x, Y = b.y });
                    for (int r = 0; r < Rows; r++) Add(BeastKind.Find("hare"), b.side, r);
                    break;
                case "wyrm":
                    b.special = 6;
                    Happened.Add(new Fx { Kind = FxKind.Cold, X = b.x, Y = b.y });
                    for (int p = 0; p < Plots; p++) if (!S.plots[p].Empty && Math.Abs(Col(p) - b.x) < 2 && Math.Abs(Row(p) - b.y) < 1.2) S.plots[p].asleep = 2.5;
                    break;
                default: b.special = 1e9; break;
            }
        }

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
