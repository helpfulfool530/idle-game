using System;

namespace LiberSeminum
{
    /// <summary>
    /// A novice who can plant for the player, and who plays whole games in Tools/check to measure their length.
    /// Sensible, not clever: a person who thinks about shade and neighbours should do better.
    /// </summary>
    public static class Steward
    {
        /// <summary>Plays the first card in the hand where it does most good. False if the hand is empty.</summary>
        public static bool PlayOne(Field f)
        {
            if (f.S.hand.Count == 0) return false;
            int best = Place(f, f.S.hand[0]);
            if (best < 0 || !f.Play(0, best)) f.Compost(0);
            return true;
        }

        /// <summary>The place where a card does most good, or -1 for the compost.</summary>
        public static int Place(Field f, Held h)
        {
            if (Card.All[h.card].Sort == Sort.Sky) return 0;
            int best = -1;
            double bestScore = 0.01;
            for (int p = 0; p < Field.Plots; p++)
            {
                double s = Score(f, h, p);
                if (s > bestScore) { bestScore = s; best = p; }
            }
            return best;
        }

        /// <summary>
        /// The packet to buy now, or -1 to go on saving: the one that gives most for its price, as kinds bought often grow dear;
        /// but first one that holds kinds the old growth still lacks. It saves up if that one is near.
        /// </summary>
        public static int Packet(Field f)
        {
            int all = LiberSeminum.Packet.All.Length, best = -1;
            double most = 0;
            for (int p = all - 1; p >= 0; p--)
            {
                if (!f.Open(p)) continue;
                double worth = Math.Pow(LiberSeminum.Packet.All[p].Price, 1.25) / f.Price(p) * (Lacking(f, p) > 0 ? 1.6 : 1);
                if (worth > most * 1.0001) { most = worth; best = p; }
            }
            if (best < 0) return -1;
            if (f.S.sugar >= f.Price(best)) return best;
            if (f.Price(best) < f.S.sugar + (f.SugarABreath + f.FromStore) * 6) return -1;
            for (int p = all - 1; p >= 0; p--) if (f.Open(p) && f.S.sugar >= f.Price(p)) return p;
            return -1;
        }

        /// <summary>More sugar than the next two packets cost.</summary>
        static bool Rich(Field f)
        {
            int top = LiberSeminum.Packet.All.Length - 1;
            while (top > 0 && !f.Open(top)) top--;
            return f.S.sugar > 2 * f.Price(top);
        }

        /// <summary>How many kinds in a packet the old growth lacks, and has no Ancient tree of on the page to choose from.</summary>
        static int Lacking(Field f, int packet)
        {
            int n = 0;
            for (int c = 0; c < Card.All.Count; c++)
            {
                if (Card.All[c].Packet != packet || !f.Wanted[c]) continue;
                bool ready = false;
                foreach (var t in f.S.plots) if (t.card == c && t.stage == 3 && !t.old && !t.first) ready = true;
                if (!ready) n++;
            }
            return n;
        }

        public static double Score(Field f, Held h, int p)
        {
            var c = Card.All[h.card];
            var t = f.S.plots[p];
            var use = f.Would(h, p);
            if (use == Field.Use.No) return 0;
            int col = Field.Col(p);
            double edge = Math.Abs(col - 3);        // 1 beside the First Pine, 3 at the margin
            if (c.Sort == Sort.Root) return t.stage + 1 + Field.Beside(p).Length;
            if (c.Sort == Sort.Helper) return use == Field.Use.Grow ? 10 : use == Field.Use.Replace ? 0 : 4 - edge + (t.first ? 3 : 0) + (c.Strike == Strike.Row && Field.Row(p) != 1 ? 0.5 : 0) + (c.Strike == Strike.Honey ? f.Leaves(p) * 0.2 : 0);
            if (use == Field.Use.Grow)
            {
                // Bring young trees on first; after that, thicken the old.
                double gain = t.stage < 3 ? (c.Leaves[t.stage + 1] - c.Leaves[t.stage]) + (c.Strike != Strike.None ? c.Power[t.stage + 1] - c.Power[t.stage] : 0) : c.Leaves[3] / 4 + 1 + c.Power[3] / 5 + 1;
                return gain + (t.first ? 3 : 0) + (f.Wanted[h.card] && t.stage < 3 ? 3 : 0);
            }
            bool guard = c.Strike != Strike.None;
            double score = (f.Wanted[h.card] ? 1 : 0) + (guard ? 6 - Math.Abs(edge - 2) * 1.5 : 7 - edge * 1.5);
            if (f.Is(Rule.Wet)) score += Field.Row(p) == Field.Rows - 1 ? c.Id == "alder" || c.Id == "willow" ? 4 : -1.5 : 0;
            if (f.Is(Rule.Dark)) score += Field.Row(p) == 0 ? c.LovesShade ? -2 : 2 : c.LovesShade ? 2 : -1;
            if (f.Is(Rule.Stony)) foreach (int q in Field.Beside(p)) if (!f.S.plots[q].Empty && (c.Feeds != null || Card.All[f.S.plots[q].card].Feeds != null)) score += 1;
            foreach (int q in Field.Beside(p))
            {
                var o = f.S.plots[q];
                if (o.Empty) continue;
                score += o.card != h.card ? 1 : 0.3;
                if (c.Feeds != null || Card.All[o.card].Feeds != null && o.card != h.card) score += 1;
                if (c.Lends != null && Card.All[o.card].Strike != Strike.None || guard && Card.All[o.card].Lends != null) score += 1;
                if (o.stage >= 2) score += c.LovesShade ? 1 : -1;
            }
            if (use == Field.Use.Replace)
            {
                var was = Card.All[t.card];
                // With sugar to spare, more leaves are worth little beside a tree that fights.
                double leaf = Rich(f) ? 0.3 : 1;
                double worth = was.Leaves[t.stage] * leaf + was.Power[t.stage] + t.rings * 6, would = c.Leaves[2] * leaf + c.Power[2];
                // Many kinds together do best, so only a common tree makes way, and best of all for a kind the wood lacks.
                int same = 0, mine = 0;
                foreach (var o in f.S.plots) { if (o.card == h.card) mine++; if (o.card == t.card) same++; }
                // A kind that the old growth still lacks is worth a place of its own.
                if (f.Wanted[h.card] && mine == 0 && (same > 1 || !f.Wanted[t.card])) return 2 - worth * 0.001;
                if (same < 3 || mine >= 4) return 0;
                return would > worth * 1.5 + 3 ? 2 - worth * 0.001 : mine == 0 ? 1 - worth * 0.001 : 0;
            }
            return score + 4;
        }
    }
}
