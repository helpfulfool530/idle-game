using System;
using System.Collections.Generic;
using System.Linq;
using LiberSeminum;

/// <summary>
/// Plays first woods and whole books with the steward, reports how long they take, and checks the rules.
///     dotnet run -c Release --project Packs/Tools/check [games] [-v]
///     dotnet run -c Release --project Packs/Tools/check rules             only the rules, in a second or two
///     dotnet run -c Release --project Packs/Tools/check bosses [games]    how every boss fight goes
///     dotnet run -c Release --project Packs/Tools/check long [books]      how long all nine woods take, for three kinds of player
///     dotnet run -c Release --project Packs/Tools/check tune [games] [rounds]    finds boss numbers for the fights we want
///     dotnet run -c Release --project Packs/Tools/check beasts [books] [rounds] [write]    how the beasts of each wood fare, and what life makes them alike
///     dotnet run -c Release --project Packs/Tools/check cards [games] [birch oak ...]    what each card is worth
///     dotnet run -c Release --project Packs/Tools/check study [books] [time first skill cards boons wishes ...]    where the play is slack: see Study.cs
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "long") return Long.Run(args);
        if (args.Length > 0 && args[0] == "rules") return AllRules();
        if (args.Length > 0 && args[0] == "study") return Study.Run(args);
        if (args.Length > 0 && args[0] == "beasts") return Beasts.Run(args);
        if (args.Length > 0 && args[0] is "bosses" or "tune" or "cards") return Bosses.Run(args);
        int games = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 40;
        bool verbose = args.Contains("-v");
        var byYear = new List<List<YearPlayed>>();
        var totals = new List<(double min, int years)>();
        for (int g = 0; g < games; g++)
        {
            var c = new Chronicle();
            double minutes = 0;
            int years = 0;
            while (c.S.grown.Count == 0 && years < 40)
            {
                var y = Player.PlayYear(c, (uint)(g * 7919 + years * 104729 + 1), Player.Steady, verbose && g == 0);
                minutes += y.Minutes;
                while (byYear.Count <= years) byYear.Add(new());
                byYear[years].Add(y);
                years++;
            }
            totals.Add((minutes, years));
            if (verbose) Console.WriteLine($"game {g}: {minutes:0} min, {years} years, chapter {c.S.chapter}, old {string.Join(" ", c.S.old.Select(o => Card.All[o.card].Id))}");
        }
        Console.WriteLine("year  n   minutes(min/med/max)  won%  ended in (sp/su/au/wi)  rings  packets  boons before");
        for (int i = 0; i < byYear.Count; i++)
        {
            var y = byYear[i];
            var m = y.Select(a => a.Minutes).OrderBy(a => a).ToList();
            Console.WriteLine($"{i + 1,3} {y.Count,4}   {m[0],5:0.0} {m[m.Count / 2],5:0.0} {m[^1],5:0.0}   {100 * y.Count(a => a.Won) / y.Count,3}   {string.Join("/", Enumerable.Range(0, 4).Select(s => y.Count(a => !a.Won && a.Season == s)))}   {y.Average(a => a.Rings),5:0}  {y.Average(a => a.Opened),5:0}  {y.Average(a => a.Carved),5:0.0}");
        }
        var t = totals.Select(a => a.min).OrderBy(a => a).ToList();
        Console.WriteLine($"the first wood is grown after {t[0]:0} to {t[^1]:0} minutes, middle {t[t.Count / 2]:0}; years {totals.Min(a => a.years)} to {totals.Max(a => a.years)}, middle {totals.Select(a => a.years).OrderBy(a => a).ElementAt(totals.Count / 2)}");
        double first = byYear[0].Select(a => a.Minutes).OrderBy(a => a).ElementAt(games / 2), whole = t[t.Count / 2];
        Must("a first year lasts 5 to 13 minutes", first >= 5 && first <= 13);
        Must($"the first wood takes 25 to 70 minutes (it is {whole:0})", whole >= 25 && whole <= 70);
        Must("a first year is not lost for everyone", byYear[0].Count(a => a.Won) >= games / 10);
        foreach (var (what, so) in Bosses.Fair(30)) Must(what, so);
        foreach (var (what, so) in Long.Fair(12)) Must(what, so);
        foreach (var (what, so) in Beasts.Fair(12)) Must(what, so);
        return AllRules();
    }

    static int AllRules()
    {
        Rules();
        Lands();
        Guests();
        Told();
        Tricks();
        Valley();
        Thrift();
        Kept();
        Console.WriteLine(failed == 0 ? "everything holds" : "something does not hold");
        return failed;
    }

    static int failed;
    static void Must(string what, bool so)
    {
        if (so) return;
        failed = 1;
        Console.WriteLine("NOT SO: " + what);
    }

    /// <summary>The rules a player is told, checked one by one on an empty page.</summary>
    static void Rules()
    {
        int birch = Card.Find("birch"), hazel = Card.Find("hazel"), pine = Card.Find("pine"), alder = Card.Find("alder"), tit = Card.Find("tit"), day = Card.Find("longday");
        Field Fresh() { var c = new Chronicle(); c.Begin(5); c.S.year.hand.Clear(); return c.Field; }
        void Set(Field f, int p, int card, int stage) => f.S.plots[p] = new Plot { card = card, stage = stage, hp = 50 };
        void Hold(Field f, int card, bool gilt = false) { f.S.hand.Clear(); f.S.hand.Add(new Held { card = card, gilt = gilt }); }

        var f = Fresh();
        Hold(f, birch); Must("a tree is planted on open ground", f.Play(0, 0) && f.S.plots[0].card == birch && f.S.plots[0].stage == 0);
        Hold(f, birch); Must("a second of its kind grows it", f.Play(0, 0) && f.S.plots[0].stage == 1);
        Hold(f, tit); Must("a helper needs a tree", !f.Play(0, 1) && f.Play(0, 0) && f.S.plots[0].helper == tit);
        Hold(f, birch); Must("the First Pine cannot be felled", !f.Play(0, Field.First));
        double had = f.S.sugar; Hold(f, day); Must("the Long Day gives five breaths of sugar", f.Play(0, 3) && Math.Abs(f.S.sugar - had - Field.LongDayBreaths * f.SugarABreath) < 0.01);

        f = Fresh(); Set(f, 0, birch, 0); int alone = f.Leaves(0); Set(f, 1, pine, 2);
        Must("a tall neighbour halves the leaves of a birch", f.Leaves(0) == Math.Max(1, alone / 2));
        f = Fresh(); Set(f, 0, hazel, 0); alone = f.Leaves(0); Set(f, 1, pine, 2);
        Must("shade helps a hazel", f.Leaves(0) > alone);
        f = Fresh(); Set(f, 0, birch, 2); alone = f.Leaves(0); Set(f, 1, hazel, 1);
        Must("a grown tree has one more leaf for a different kind beside it", f.Leaves(0) == alone + 1);
        f = Fresh(); Set(f, 0, birch, 1); alone = f.Leaves(0); Set(f, 1, alder, 1);
        Must("an alder feeds the tree beside it", f.Leaves(0) == alone + Card.All[alder].Feeds[1]);
        f = Fresh(); Set(f, 0, hazel, 2); alone = f.Power(0); Set(f, 1, birch, 2);
        Must("a birch lends strength to a hazel beside it", f.Power(0) > alone);
        f = Fresh(); Set(f, 0, birch, 2); Set(f, 1, birch, 2);
        Must("a tree that does not fight borrows no strength", f.Power(0) == 0);
        f = Fresh(); Set(f, 0, birch, 1); Set(f, 1, birch, 1);
        Must("one neighbour is no shelter", !f.Sheltered(0));
        Set(f, 7, birch, 1); Must("two neighbours are", f.Sheltered(0));
        f.S.season = 3; Must("a birch makes no sugar in winter, and the pine does", f.Sugar(0) == 0 && f.Sugar(Field.First) > 0);

        string roles = string.Join(" ", Card.All.Where(c => c.IsTree).Select(c => c.Id + ":" + c.Role));
        Must("the trees have the roles their badges show: " + roles, roles == "pine:Attack birch:Sugar hazel:Attack alder:Support willow:Defense oak:Attack yew:Defense rowan:Attack beech:Sugar juniper:Attack holly:Support");

        // A guess shown to the player must be what then happens.
        f = Fresh(); Set(f, 9, birch, 2); Set(f, 11, hazel, 2); Hold(f, alder); int before = f.SugarABreath, gain = f.Gain(f.S.hand[0], 2);
        f.Play(0, 2); Must("the sugar foretold is the sugar given", f.SugarABreath == before + gain);

        var c = new Chronicle(); c.Begin(5); f = c.Field;
        foreach (int p in new[] { 0, 1, 2 }) Set(f, p, birch, 3);
        f.S.over = f.S.won = true;
        c.End(new[] { 0, 1, 2 }, () => "Old"); Must("a whole year keeps two trees", c.S.old.Count == 2 && c.S.chapter == 2);
        c.Begin(6); Must("old trees are there, full grown, the year after", c.S.year.plots[0].old && c.S.year.plots[0].stage == 3 && c.S.year.plots[2].Empty);
        Set(c.Field, 5, birch, 3); Must("no third of a kind may stay", c.MayStay().Count == 0);
    }

    // ---------- the valley ----------

    static int Id(string card) => Card.Find(card);
    static void Put(Field f, int p, string card, int stage) { f.S.plots[p] = new Plot { card = Id(card), stage = stage }; f.S.plots[p].hp = f.MaxHealth(p); }
    static Field In(Rule nature, int season = 0)
    {
        var c = new Chronicle(); c.Begin(5); c.S.year.nature = (int)nature; c.S.year.season = season; c.S.year.nextWave = 1e9;
        return c.Field;
    }
    static void Run(Field f, double seconds) { for (double t = 0; t < seconds; t += 0.05) { f.S.nextWave = 1e9; f.Tick(0.05); } }
    static Beast Meet(Field f, string kind, double x, int row, double life = 1000)
    {
        var b = new Beast { id = 900 + f.S.beasts.Count, kind = BeastKind.Find(kind), side = x < 3 ? -1 : 1, x = x, y = row, hp = life, max = life, special = 1e9 };
        f.S.beasts.Add(b); return b;
    }

    /// <summary>Each land does what its page says.</summary>
    static void Lands()
    {
        var dry = In(Rule.None); var wet = In(Rule.Wet);
        foreach (var f in new[] { dry, wet }) { Put(f, 14, "birch", 1); Put(f, 17, "alder", 1); Put(f, 0, "birch", 1); }
        Must("on wet ground a birch has half its leaves, and an alder twice", wet.Leaves(14) == dry.Leaves(14) / 2 && wet.Leaves(17) == dry.Leaves(17) * 2 && wet.Leaves(0) == dry.Leaves(0));

        var stony = In(Rule.Stony); Put(stony, 0, "birch", 0); Put(stony, 5, "birch", 0); Put(stony, 6, "alder", 1); Put(stony, 20, "juniper", 0);
        Run(stony, 45);
        Must("on stone a birch grows only beside an alder, and a juniper anywhere", stony.S.plots[0].stage == 0 && stony.S.plots[5].stage == 1 && stony.S.plots[20].stage == 1);

        var fire = In(Rule.Fire, 1); fire.S.seasonTime = fire.Length(1) / 2 - 0.2; Put(fire, 0, "birch", 1); Put(fire, 5, "oak", 3);
        Run(fire, 0.5);
        Must("fire burns what is young, and leaves the rest half its life and a bough", fire.S.plots[0].Empty && fire.S.plots[5].rings == 1 && fire.S.plots[5].hp <= fire.MaxHealth(5) * 0.51 && !fire.S.plots[Field.First].Empty);
        Must("and what burned does not count as eaten", fire.S.eaten == 0);

        var dark = In(Rule.Dark); Put(dark, 0, "birch", 0); Put(dark, 7, "birch", 0);
        Must("in the dell only the back row and the First Pine have sun", !dark.Shaded(0) && dark.Shaded(7) && !dark.Shaded(Field.First));

        int Storm(Field f, int season) { f.S.season = season; int n = 0; bool was = false; for (double t = 0; t < f.Length(season); t += 0.5) { f.S.seasonTime = t; if (f.Weather && !was) n++; was = f.Weather; } return n; }
        Must("bad weather comes once in a season, and twice on the cliff", Storm(In(Rule.None), 2) == 1 && Storm(In(Rule.Windy), 2) == 2);

        var deer = In(Rule.Deer); bool stag = false; for (int i = 0; i < 60; i++) { deer.S.nextWave = 0; deer.Tick(0.01); stag |= deer.S.beasts.Any(b => b.Kind.Id == "stag"); deer.S.beasts.Clear(); }
        var none = In(Rule.None); bool any = false; for (int i = 0; i < 60; i++) { none.S.nextWave = 0; none.Tick(0.01); any |= none.S.beasts.Any(b => b.Kind.Id == "stag"); none.S.beasts.Clear(); }
        Must("stags come in spring to the park, and nowhere else", stag && !any);

        var frost = In(Rule.Frost);
        Must("spring is short at the pass, and winter almost twice as long", frost.Length(0) < Field.SeasonLength && frost.Length(3) > 1.6 * Field.SeasonLength && frost.Length(1) == Field.SeasonLength);

        var book = new Chronicle();
        Must("the Old Heart takes two natures every year, and not the same two again", Enumerable.Range(0, 60).All(y => System.Numerics.BitOperations.PopCount((uint)book.NatureOf(Wood.Heart, y)) == 2 && book.NatureOf(Wood.Heart, y) != book.NatureOf(Wood.Heart, y + 1)));
    }

    /// <summary>The cards that the woods give, and what use teaches.</summary>
    static void Guests()
    {
        var f = In(Rule.None); Put(f, 0, "birch", 2); Put(f, 1, "hazel", 1); f.S.plots[0].helper = Id("bees");
        int honey = f.Honey(0), leaves = f.Sugar(0); f.S.season = 3;
        Must("bees bring as much sugar as the leaves of their tree make, and none in winter", honey == leaves && honey > 0 && f.Honey(0) == 0);

        f = In(Rule.None, 1); Put(f, 0, "birch", 3); Put(f, 1, "oak", 3); f.S.plots[0].helper = Id("bees"); f.S.plots[0].helperRank = 4;
        f.S.hand.Clear(); f.S.hand.Add(new Held { card = Id("birch") });
        int said = f.Gain(f.S.hand[0], 0), had = f.SugarABreath; f.Play(0, 0);
        Must("what a card is said to bring is what it brings, bees and all", said > 0 && f.SugarABreath - had == said);

        f = In(Rule.None); Put(f, 7, "birch", 2); f.S.plots[7].helper = Id("heron"); var near = Meet(f, "stag", 5, 1); var other = Meet(f, "stag", 5, 0);
        Run(f, 3); Must("a heron strikes in its own row only", near.hp < 1000 && other.hp == 1000);

        f = In(Rule.None); Put(f, 7, "birch", 2); f.S.plots[7].helper = Id("hart"); near = Meet(f, "snail", 5, 1); var great = Meet(f, "greatsnail", 5.5, 1);
        Run(f, 0.1); Must("the White Hart drives creatures back, but no great beast", near.x > 5.5 && great.x < 5.6 && great.hp < 1000);

        f = In(Rule.None); Put(f, 14, "birch", 2); f.S.plots[14].helper = Id("fox"); near = Meet(f, "hare", 0.2, 2); near.still = 9; Run(f, 0.1); double hare = 1000 - near.hp;
        f = In(Rule.None); Put(f, 14, "birch", 2); f.S.plots[14].helper = Id("fox"); near = Meet(f, "caterpillar", 0.2, 2); near.still = 9; Run(f, 0.1);
        Must($"a fox does twice the harm to hares ({hare} and {1000 - near.hp})", hare == 2 * (1000 - near.hp) && hare > 0);

        double Struck(bool holly) { var g = In(Rule.None); Put(g, 0, "birch", 2); if (holly) Put(g, 1, "holly", 2); g.S.plots[0].helper = Id("tit"); var b = Meet(g, "stag", 6, 2, 1e6); b.still = 1e9; Run(g, 30); return 1e6 - b.hp; }
        double without = Struck(false), with = Struck(true);
        Must($"holly berries double the work of helpers ({without:0} and {with:0})", with > 1.7 * without && with < 2.2 * without);

        f = In(Rule.None, 2); f.S.seasonTime = f.Length(2) / 2 + 1; near = Meet(f, "stag", 5, 1); f.S.hand.Clear(); f.S.hand.Add(new Held { card = Id("wind") });
        bool stormy = f.Weather; f.Play(0, 3); double x = near.x; Run(f, 5);
        Must("the Sleeping Wind ends a storm, and creatures stand still", stormy && !f.Weather && near.x == x);

        f = In(Rule.None); Put(f, 0, "birch", 1); Put(f, 5, "oak", 3); f.S.hand.Clear(); f.S.hand.Add(new Held { card = Id("greenman") }); f.Play(0, 3);
        Must("the Green Man grows every tree", f.S.plots[0].stage == 2 && f.S.plots[5].rings == 1);

        var c = new Chronicle(); c.Begin(5); int hazel = Id("hazel"); Put(c.Field, 0, "hazel", 1); int weak = c.Field.Power(0);
        for (int i = 0; i < Card.All[hazel].Asks[0]; i++) c.Field.Did(hazel);
        Must("enough hazel nuts write a second note", c.Notes(hazel) == 1 && c.Field.Happened.Any(x => x.Kind == FxKind.Note));
        c.S.year.over = true; c.End(new int[0], () => ""); c.Begin(6); Put(c.Field, 0, "hazel", 1);
        Must("which makes hazels stronger from the next year on", c.Field.Power(0) == weak + Card.All[hazel].NotePower);
        Must("every card has two further notes, and says what they ask and give", Card.All.All(k => k.Second != null && k.Third != null && k.Deed != null && k.Gives != null && k.Asks[0] < k.Asks[1]));
    }

    /// <summary>What comes up by itself, what a packet promises, and what the player is told of the creatures.</summary>
    static void Told()
    {
        int Trees(Field f) => f.S.plots.Count(p => !p.Empty);
        var f = In(Rule.None); Put(f, 0, "beech", 1); f.S.plots[0].grown = -1e9; Run(f, 60); int young = Trees(f);
        Put(f, 0, "beech", 3); Run(f, 60);
        Must("a grown beech drops nuts that sprout, and a young one does not", young == 2 && Trees(f) > 2);

        f = In(Rule.None); for (int p = 0; p < Field.Plots; p++) if (p != Field.First) Put(f, p, "birch", 3);
        f.S.plots[Field.First].stage = 3; f.S.plots[0].helper = Id("squirrel"); f.S.plots[0].helperRank = 30; Run(f, 120);
        Must("hidden seeds give a tree three boughs, and no more", f.S.plots.All(p => p.rings == Field.SownBoughs));

        var c = new Chronicle(); c.S.packets[1] = true; c.S.years = 1; c.S.woodYears = 1; c.Begin(77); f = c.Field;
        for (int i = 0; i < c.S.seen.Length; i++) c.S.seen[i] = Card.All[i].Id != "rain";
        int most = 0, since = 0; bool kept = true;
        for (int i = 0; i < 300; i++)
        {
            bool promised = f.Promised(1);
            f.S.waiting.Add(1); f.S.hand.Clear(); var got = f.Unseal();
            bool has = got.Any(h => h.card == Id("rain"));
            if (promised && !has) kept = false;
            since = has ? 0 : since + 1; most = Math.Max(most, since);
            c.S.seen[Id("rain")] = false;
        }
        Must($"a card never found is kept from the hand for {Field.Patience} packets at most (it was {most})", kept && most == Field.Patience);
        c.S.seen[Id("rain")] = true; f.S.dry[1] = 50;
        Must("nothing is promised once every card of a packet is found", !f.Promised(1));

        Must("every creature has two cards that are good against it, and one great beast closes each season", BeastKind.All.All(b => b.Answers.Length >= 2 && b.Answers.All(id => Card.Find(id) >= 0)) && Enumerable.Range(0, 4).All(s => BeastKind.Closing(0, 0, s) != null));
        c = new Chronicle(); c.Begin(5); f = c.Field; var snail = BeastKind.Closing(0, 0, 0);
        string none = f.Against(snail); c.S.seen[Id("pine")] = c.S.seen[Id("oak")] = true; string pine = f.Against(snail); c.S.packets[2] = true; string both = f.Against(snail);
        Must("only cards that are known and can be found are named", none == "" && pine == "Good against it: Pine." && both == "Good against it: Oak and Pine.");

        f = In(Rule.None, 1); f.S.plots[Field.First].hp = 1; Put(f, 8, "birch", 0); f.S.plots[8].hp = 0.1; Meet(f, "stag", 0.3, 1).row = 1; Run(f, 40);
        string why = f.WhyLost();
        Must("a lost year says what broke the wood, and where: " + why, f.S.over && why.StartsWith("A stag broke through the middle row from the left and ate 1 tree there."));
        f = In(Rule.None, 1); f.S.plots[Field.First].hp = 1; Meet(f, "drake", 6, 1).row = 1; f.S.bossOut = true; f.S.bossTime = 90; Run(f, 60);
        Must("and that a great beast was left to rage: " + f.WhyLost(), f.S.over && f.WhyLost().Contains("from the right, where no tree stopped it.") && f.WhyLost().Contains("rage"));
        Must("a year that was won says nothing of it", new Func<bool>(() => { f.S.won = true; return f.WhyLost() == ""; })());

        for (int s = 0; s < 4; s++) Must("nobody who lost their first year meets a stronger " + BeastKind.Closing(0, 0, s).Name, Field.BossLife[1, s] <= Field.BossLife[0, s] && Field.LifeTimes[1, s] <= Field.LifeTimes[0, s]);
        var bare = new ChronicleState { inYear = true, year = new YearState { dry = null, gone = null } };
        Must("a year saved before any of this goes on", new Chronicle(bare).Field.S.dry.Length == Packet.All.Length && bare.year.gone.Length == 6);
    }

    /// <summary>Which great beast closes which season where, and that each does what its words say.</summary>
    static void Tricks()
    {
        var own = BeastKind.All.Where(b => b.Wood != null).ToList();
        Must("every wood but the first and the last has two great beasts of its own", Enumerable.Range(1, 7).All(w => BeastKind.Closing(w, (int)Wood.All[w].Rule, 1).Wood == Wood.All[w].Id && BeastKind.Closing(w, (int)Wood.All[w].Rule, 3).Wood == Wood.All[w].Id));
        Must("the Clearing keeps the four of old, and spring and autumn are alike everywhere", Enumerable.Range(0, 4).All(s => BeastKind.Closing(0, 0, s).Wood == null) && Enumerable.Range(1, 7).All(w => BeastKind.Closing(w, 0, 0).Id == "greatsnail" && BeastKind.Closing(w, 0, 2).Id == "hareking"));
        // The frame would cut a great beast at its first bite, so its picture goes ahead of it; yet the picture may not stand while the beast walks.
        double pace = 9; bool whole = true;
        foreach (double from in new[] { -1.2, -1.8 }) foreach (double edge in new[] { -0.88, -0.67 }) foreach (double half in new[] { 0.5, 0.75, 1.1 }) foreach (int side in new[] { -1, 1 })
        {
            double At(double way) => new Beast { side = side, x = side < 0 ? way : Field.Cols - 1 - way }.Seen(from, edge, half);
            for (double way = from; way < 3; way += 0.01) pace = Math.Min(pace, (At(way + 0.01) - At(way)) / 0.01);
            whole &= At(-0.5) >= edge + half - 0.001 && At(from) <= edge - half + 0.001 && Math.Abs(At(3) - 3) < 0.001;
        }
        Must($"the picture of a great beast walks whenever the beast does (at its slowest {pace:0.00} of the pace)", pace > 0.5);
        Must("it is seen whole at its first bite, comes from beyond the frame, and stands where the beast is at the First Pine", whole);
        int both = (int)(Rule.Stony | Rule.Deer);
        Must("the Old Heart borrows two from the woods it takes after, and ends with its own", BeastKind.Closing(Wood.Heart, both, 1).Id == "cockatrice" && BeastKind.Closing(Wood.Heart, both, 2).Id == "unicorn" && BeastKind.Closing(Wood.Heart, both, 3).Id == "sevenheads");
        Must("a winter beast in autumn is no stronger than autumn asks", BeastKind.All[BeastKind.Find("wyrm")].LifeIn(2) == 150 && BeastKind.All[BeastKind.Find("wyrm")].BiteIn(2) == 20);
        Must("each has a trick of its own, and the crowds stand first in the list", own.Select(b => b.Trick).Distinct().Count() == own.Count && Enumerable.Range(0, BeastKind.All.Length).All(i => BeastKind.All[i].Boss == i >= BeastKind.Common));

        // A great beast in the middle of the right half, with trees before, above and below it.
        (Field f, Beast b) Face(string kind, params (int p, string card, int stage)[] trees)
        {
            var g = In(Rule.None, BeastKind.All[BeastKind.Find(kind)].From);
            foreach (var (p, card, stage) in trees) Put(g, p, card, stage);
            var beast = Meet(g, kind, 5.4, 1, 1e7); beast.special = 0; g.S.bossOut = true;
            return (g, beast);
        }

        var (f, b) = Face("pike", (13, "rowan", 3)); f.Tick(0.05); double hp = b.hp; Run(f, 2); bool safe = b.hp == hp; Run(f, 4);
        Must("nothing strikes the Great Pike while it is under water", safe && b.hp < hp);
        f = In(Rule.Wet, 1); f.S.wood = 1; f.S.seasonTime = 1e3; f.Tick(0.05);
        Must("it comes by the front row", f.S.beasts.Count == 1 && f.S.beasts[0].Kind.Id == "pike" && f.S.beasts[0].y == 2 && f.Closing.Id == "pike");

        (f, b) = Face("beaver", (12, "birch", 3)); hp = f.MaxHealth(12); f.Tick(0.01);
        Must("the Beaver Abbot gnaws half through a tree", f.S.plots[12].hp <= hp * 0.55 && f.S.plots[12].hp > hp * 0.4);
        (f, b) = Face("beaver"); b.x = 3.4; hp = f.S.plots[Field.First].hp; f.Tick(0.01);
        Must("but never through the First Pine", f.S.plots[Field.First].hp > hp * 0.6);

        (f, b) = Face("cockatrice", (11, "birch", 3), (18, "rowan", 3)); f.Tick(0.05);
        Must("the Cockatrice turns the strongest tree to stone, for a while", f.S.plots[18].asleep > 5 && f.S.plots[11].asleep <= 0);
        b.special = 1e9; Run(f, 8); Must("and it wakes again", f.S.plots[18].asleep <= 0);

        double Harm(string kind, double away) { var (g, beast) = Face(kind, (0, "rowan", 3)); beast.special = 1e9; beast.away = away; Run(g, 2.5); return 1e7 - beast.hp; }
        Must("a kneeling Stone Giant takes a quarter of the harm", Harm("giant", 3) > 0 && Math.Abs(Harm("giant", 3) * 4 - Harm("giant", 0)) < 1);

        (f, b) = Face("salamander", (5, "oak", 3), (19, "oak", 3), (0, "oak", 3)); f.Tick(0.01);
        Must("the Salamander burns above and below it, and not far away", f.S.plots[5].hp < f.MaxHealth(5) && f.S.plots[19].hp < f.MaxHealth(19) && f.S.plots[0].hp == f.MaxHealth(0));

        (f, b) = Face("phoenix", (4, "oak", 3)); b.hp = 1; Run(f, 4); bool rose = f.S.beasts.Contains(b) && b.turns == 1 && b.hp > b.max * 0.3; b.hp = 1; Run(f, 4);
        Must("the Phoenix rises once, and only once", rose && !f.S.beasts.Contains(b) && f.S.won);

        (f, b) = Face("toadking", (12, "oak", 3)); f.Tick(0.05);
        Must("the Toad King hops over a tree", b.x < 5 && b.x > 4);

        double Dark(int p) { var (g, beast) = Face("nightmare", (p, "rowan", 3)); g.S.plots[Field.First].asleep = 99; Run(g, 1.5); return 1e7 - beast.hp; }
        Must("in the dark of the Night Mare only what is near can strike", Dark(0) == 0 && Dark(12) > 0);

        (f, b) = Face("siren", (0, "birch", 2)); f.S.plots[0].helper = Id("tit"); f.S.plots[Field.First].asleep = 99; f.Tick(0.01); hp = b.hp; Run(f, 4); bool still = b.hp == hp; Run(f, 3);
        Must("animals forget their work while the Siren sings, and then remember it", still && b.hp < hp);

        (f, b) = Face("griffin", (0, "oak", 3), (1, "oak", 3), (7, "oak", 3), (20, "oak", 3)); f.Tick(0.01);
        Must("the gale of the Storm Griffin hurts the trees that stand alone", f.S.plots[0].hp == f.MaxHealth(0) && f.S.plots[20].hp <= f.MaxHealth(20) * 0.76);

        double Bite(double away) { var (g, beast) = Face("boar", (12, "oak", 3)); beast.special = 1e9; beast.away = away; g.S.plots[12].hp = 1e6; g.Tick(0.05); return 1e6 - g.S.plots[12].hp; }
        Must("the King's Boar strikes hard at the end of a charge", Bite(2.5) > 20 * Bite(0));

        (f, b) = Face("unicorn"); b.hp = 5e6; Run(f, 5); hp = b.hp; f.S.bossTime = 90; Run(f, 5);
        Must("the White Unicorn heals until it rages", hp > 5e6 && b.hp <= hp);

        (f, b) = Face("ibex"); f.Tick(0.01); Must("the Great Ibex leaps to another row", b.y != 1);

        (f, b) = Face("winterking", (0, "birch", 3), (6, "yew", 3)); f.Tick(0.05); bool froze = f.S.plots[0].asleep > 60 && f.S.plots[6].asleep <= 0; f.S.season = 2; b.hp = 1; b.still = 9; f.S.plots[Field.First].stage = 3; b.x = 4; Run(f, 9);
        Must("the Winter King freezes bare trees and no evergreens, until he is gone", froze && !f.S.beasts.Contains(b) && f.S.plots[0].asleep <= 0);

        (f, b) = Face("sevenheads", (12, "oak", 3), (0, "birch", 3)); f.S.plots[Field.First].hp = 1e9;
        var did = new HashSet<FxKind>(); for (int i = 0; i < 40 * 20; i++) { f.S.nextWave = 1e9; f.S.plots[12].hp = 1e6; f.S.plots[Field.First].hp = 1e9; f.Tick(0.05); foreach (var x in f.Happened) did.Add(x.Kind); f.Happened.Clear(); }
        Must("the Seven-Headed Beast does seven things", new[] { FxKind.Gnaw, FxKind.Stone, FxKind.Burn, FxKind.Song, FxKind.Gale, FxKind.Horn, FxKind.Freeze }.All(did.Contains));
    }

    /// <summary>From wood to wood: what is asked, what stays, and what is taken along.</summary>
    static void Valley()
    {
        void Win(Chronicle c) { c.S.year.season = 3; c.S.year.over = c.S.year.won = true; c.End(c.MayStay().Take(2), () => "Old"); }
        void Grow(Chronicle c)
        {
            string[] kinds = { "birch", "hazel", "alder", "willow", "oak", "yew" };
            for (int y = 0; c.S.wood >= 0 && y < 30; y++)
            {
                c.Begin((uint)(y + 1));
                for (int k = 0, p = 0; k < 6 && p < Field.Plots; p++) if (c.Field.S.plots[p].Empty) { if (c.Lacks(Id(kinds[(k + y) % 6]))) Put(c.Field, p, kinds[(k + y) % 6], 3); k++; }
                Win(c);
            }
        }

        var b = new Chronicle();
        Must("a new book stands in the Clearing, with three wishes to choose from", b.S.wood == 0 && b.S.wishes.Length == 3 && b.S.wishes.Distinct().Count() == 3 && !b.LastYear);
        b.S.rings = 500; int first = Enumerable.Range(0, Boon.All.Count).First(i => b.Carve(i)); int second = Enumerable.Range(0, Boon.All.Count).First(i => b.Carve(i));
        Must("no other wood can be gone to before it is grown", !Enumerable.Range(0, Wood.All.Count).Any(b.MayGo));
        int four = 0;
        while (!b.LastYear) { b.Begin((uint)b.S.years + 1); b.S.year.won = true; four = b.MostStay; b.S.year.won = false; for (int p = 0, k = 0; k < 4; p++) if (b.Field.S.plots[p].Empty) Put(b.Field, p, new[] { "birch", "hazel", "oak", "yew" }[k++], 3); Win(b); }
        Must("no more trees are asked for than the wood still needs", four == 1);
        Must("its old trees alone do not finish it", b.S.wood == 0 && b.S.old.Count == Wood.All[0].Old && b.S.grown.Count == 0);
        b.Begin(9); double boss = b.Field.S.last ? 1 : 0; b.S.year.over = true; b.End(new int[0], () => "");
        Must("a last year that is lost may be tried again", boss == 1 && b.S.wood == 0 && b.LastYear);
        b.Begin(10); Win(b);
        Must("a last year that is won finishes it", b.S.wood == -1 && b.IsGrown(0) && b.S.grown[0].trees.Count == Wood.All[0].Old && b.S.packets[3] && b.Known(Id("bees")) && !b.Known(Id("heron")));
        Must("nobody goes on before choosing what to keep", b.S.mayKeep && !b.MayGo(1) && b.Keep(first) && !b.Keep(second) && b.MayGo(1));
        Must("the next two woods lie open, and no others", b.MayGo(1) && b.MayGo(2) && !b.MayGo(3) && !b.MayGo(Wood.Heart) && !b.MayGo(0));
        b.Go(2);
        Must("a new wood has the boon that was kept, and nothing else", b.S.boons[first] && b.Carved == 1 && b.S.rings == 0 && b.S.old.Count == 0 && b.S.chapter == 1);
        Must("a year there has the nature of the hill", new Func<bool>(() => { b.Begin(3); return b.Field.Is(Rule.Stony) && b.Field.S.deep == 1; })());

        var whole = new Chronicle(); int woods = 0;
        while (!whole.S.ended && woods < 12)
        {
            if (whole.S.wood < 0)
            {
                int keep = Enumerable.Range(0, Boon.All.Count).FirstOrDefault(whole.MayKeep, -1); if (keep >= 0) whole.Keep(keep); else whole.S.mayKeep = false;
                whole.Go(Enumerable.Range(0, Wood.All.Count).Last(whole.MayGo));
            }
            whole.S.rings = 1000; for (int i = 0; i < Boon.All.Count; i++) whole.Carve(i);
            Grow(whole); woods++;
        }
        Must($"nine woods make the book, whichever way they are taken ({woods})", whole.S.ended && woods == 9 && whole.S.grown.Count == 9 && whole.S.kept.Count(k => k) == 8);
        Must("and then any wood may be grown once more", whole.MayGo(4) && whole.Go(4) && whole.S.wood == 4);

        // A book from before the valley: shorter lists, no edition, seven old trees and a year half gone.
        var old = new ChronicleState { years = 6, chapter = 4, rings = 12, boons = new bool[22], packets = new[] { true, true, true, true }, seen = new bool[18], beaten = new bool[10], met = new bool[10], ended = false, wishes = null, deeds = null, kept = null };
        old.boons[3] = old.seen[17] = true;
        for (int i = 0; i < 7; i++) old.old.Add(new OldTree { plot = i, card = Id(new[] { "pine", "birch", "hazel", "alder", "willow", "oak", "yew" }[i]), name = "Old " + i, year = 1 });
        var opened = new Chronicle(old);
        Must("an older book opens as the Clearing with nothing lost", opened.FromBefore && opened.S.wood == 0 && opened.S.rings == 12 && opened.Has("fourth") && opened.S.boons.Length == Boon.All.Count && opened.S.seen[17] && opened.S.seen.Length == Card.All.Count && opened.S.old.Count == 7 && opened.LastYear && opened.S.wishes.Length == 3);
        opened.Begin(4); Win(opened);
        Must("and its next year can finish the wood", opened.S.wood == -1 && opened.S.grown[0].trees.Count == 7);
        Must("a new book is not taken for an old one", !new Chronicle().FromBefore);

        foreach (var w in Wish.All) Must("the wish '" + w.Id + "' has words for every place it is shown", !string.IsNullOrEmpty(w.Text) && !string.IsNullOrEmpty(w.Short) && w.Shows(In(Rule.None)) != "");
    }

    /// <summary>What packets cost, what is laid by for the winter, and how a lost year is made good.</summary>
    static void Thrift()
    {
        var f = In(Rule.None); f.S.sugar = 1e6; int one = f.Price(0); f.Buy(0); int two = f.Price(0); f.Buy(0); f.Buy(0);
        Must("every packet makes the next one dearer, and faster each time", two > one && f.Price(0) - two > two - one);

        f = In(Rule.None); int Twelve(params bool[] open) { var g = new Field(new YearState { plots = f.S.plots }, f.G, open); g.S.sugar = 1e9; for (int i = 0; i < 12; i++) g.Buy(i % open.Count(o => o)); return g.Price(0); }
        int alone = Twelve(true, false, false, false), turns = Twelve(true, true, true, true);
        Must($"one kind of packet climbs as fast as four taken in turn ({alone} and {turns})", Math.Abs(alone - turns) < alone / 20);

        f = In(Rule.None, 1); f = new Field(f.S, f.G, new[] { true, true, true, true }); f.G.CardsInPacket = 5; for (int p = 0; p < Field.Plots; p++) Put(f, p, p % 2 == 0 ? "birch" : "beech", 3);
        double purse = f.S.sugar = 1e7; for (int i = 0; i < 24; i++) { f.Buy(i % 4); f.S.hand.Clear(); f.Unseal(); while (f.S.hand.Count > 0) f.Compost(0); }
        Must("nobody grows rich by composting what is in the packets", f.S.sugar < purse);

        (Field f, Beast b) End(int season)
        {
            var g = In(Rule.None, season); Put(g, 5, "birch", 3); g.S.plots[Field.First].stage = 3; g.S.plots[Field.First].hp = 1e6;
            var b = Meet(g, BeastKind.Closing(0, 0, season).Id, 4, 1); b.hp = 1; b.still = 9; b.special = 1e9; g.S.bossOut = true;
            return (g, b);
        }
        (f, _) = End(0); f.S.bought[0] = 8; f.S.everBought = 8; int dear = f.Price(0); Run(f, 9); int half = f.S.bought[0];
        Must("when a season ends half of that is forgotten", f.S.season == 1 && half == 4 && f.Price(0) < dear * 0.6);
        Field Ten(int deep) { var g = In(Rule.None); g.S.deep = deep; g.S.bought[0] = g.S.everBought = 10; return g; }
        Must("prices climb more slowly until the first year of the book is won", Ten(0).Price(0) < Ten(1).Price(0) * 0.8);
        (f, _) = End(0); f.G.Forgets = 4; f.S.bought[0] = 8; f.S.everBought = 8; Run(f, 9);
        Must("and three quarters for a friend of the seedsman", f.S.season == 1 && f.S.bought[0] == 2);
        f = In(Rule.None); f.G.CheapFirst = 6; f.S.sugar = 1e6; int cheap = 0; while (f.Price(0) == 5 && cheap < 99) { f.Buy(0); cheap++; }
        Must("full barns give six packets for 5 sugar, once a year", cheap == 6);
        f.S.bought[0] = 0; Must("and not again when a season ends", f.Price(0) > 5);

        (f, _) = End(2); int leaves = f.Leaves(5); while (f.S.season == 2) Run(f, 0.05);
        Must("the bare trees keep what they call home for the winter", f.S.store == leaves * f.G.LeafWorth && f.FromStore > 0);
        double laid = f.S.store; f.S.sugar = 0; f.S.sugarMade = 0; int breaths = 0;
        while (f.S.season == 3 && !f.S.bossOut && breaths < 5000) { Run(f, 0.05); breaths++; }
        Must("and live on it all through the season", f.S.store > 0 && f.S.store < laid * 0.6 && Math.Abs(f.S.sugar - f.S.sugarMade - (laid - f.S.store)) < 1);

        var c = new Chronicle(); c.Begin(5); double full = c.Field.Hardness;
        void Lose() { c.S.year.over = true; c.End(new int[0], () => ""); c.Begin(6); }
        Lose(); double once = c.Field.Mercy; Lose();
        Must("each year lost after another makes the creatures weaker", once < 1 && c.S.lost == 2 && c.Field.Mercy < once && c.Field.Hardness < full);
        c.S.year.season = 3; c.S.year.over = c.S.year.won = true; c.End(c.MayStay().Take(1), () => "Old"); c.Begin(7);
        Must("until one is won", c.S.lost == 0 && c.Field.Mercy == 1);

        var before = new ChronicleState { inYear = true, year = new YearState { bought = new[] { 14, 11, 9, 8 }, sugar = 400 } };
        f = new Chronicle(before).Field;
        Must($"in a year saved while packets were cheaper there is still one to be paid for ({f.Price(0)})", f.Price(0) <= 400 && f.S.everBought == 42);
        int now = f.Price(0); f = new Field(f.S, f.G, Enumerable.Range(0, Packet.All.Length).Select(f.Open).ToArray());
        Must("and opening it again changes nothing", f.Price(0) == now);
    }

    /// <summary>The boons that change a rule do what their words say, and so do the wishes that count kinds.</summary>
    static void Kept()
    {
        Field f = In(Rule.None); Put(f, 0, "oak", 2); Put(f, 7, "birch", 2); Put(f, 20, "birch", 2); Put(f, 6, "birch", 2); int was = f.Power(0);
        f.G.OneWood = true; Must("One Wood: 1 harder for every two trees", f.Power(0) == was + f.S.plots.Count(p => !p.Empty) / 2);

        f = In(Rule.None); Put(f, 0, "oak", 2); Put(f, 1, "beech", 3); Put(f, 2, "birch", 2); was = f.Lent(0); bool shade = f.Shaded(2);
        f.G.TwoMakes = true; Must("Leaves of Two Makes: twice the strength, and no shade", was > 0 && f.Lent(0) == was * 2 && shade && !f.Shaded(2));

        f = In(Rule.None, 3); Put(f, 0, "juniper", 2); Put(f, 5, "oak", 2); int green = f.Power(0); was = f.Power(5);
        f.G.WinterWood = true; bool twice = f.Power(0) == green * 2 && f.Power(5) == was; f.S.season = 2;
        Must("Evergreen Wood: twice as hard in winter, and only the evergreens", twice && f.Power(0) == green);

        f = In(Rule.None, 2); f.G.LeavesToWood = true; Put(f, 5, "birch", 3); Put(f, 20, "yew", 3); f.S.plots[Field.First].stage = 3; f.S.plots[Field.First].hp = 1e6;
        var b = Meet(f, "hareking", 4, 1); b.hp = 1; b.still = 9; f.S.bossOut = true; Run(f, 9);
        Must("Calling Home: two boughs for every tree that sheds its leaves", f.S.season == 3 && f.S.plots[5].rings == 2 && f.S.plots[20].rings == 0);

        f = In(Rule.None); Put(f, 0, "oak", 3); f.S.plots[0].old = true; was = f.Power(0); int leaves = f.Leaves(0);
        f.G.OldBoughs = 4; int lent = f.Power(0), given = f.Leaves(0); f.G.OldBoughs = 0; f.S.plots[0].rings = 4;
        Must("The Elders: an old tree strikes and gives as with four more boughs", lent > was && given > leaves && lent == f.Power(0) && given == f.Leaves(0));

        f = In(Rule.None); f.G.GoldSeed = true; Put(f, 0, "birch", 0); f.S.hand.Clear(); f.S.hand.Add(new Held { card = Id("birch"), gilt = true }); f.Play(0, 0);
        Must("Golden Seed: three stages at once", f.S.plots[0].stage == 3);

        Wish Of(string id) => Wish.All.First(w => w.Id == id);
        f = In(Rule.None); string[] five = { "birch", "hazel", "alder", "oak", "yew" };
        for (int i = 0; i < 14; i++) Put(f, i < 10 ? i : i + 1, five[i % 5], 0);
        bool early = Of("kinds").Kept(f); Put(f, 20, "yew", 0);
        Must("three trees each of five kinds are fifteen trees, not fourteen", !early && Of("kinds").Kept(f));
        f = In(Rule.None); for (int p = 0; p < 3; p++) { Put(f, p, "birch", 1); f.S.plots[p].helper = Id("tit"); }
        bool fine = !Of("alone").Broken(f); Put(f, 3, "birch", 1); f.S.plots[3].helper = Id("tit");
        Must("three trees with a helper are allowed, and four are not", fine && Of("alone").Broken(f));
        f = In(Rule.None); f.S.opened = Wish.Frugal; fine = !Of("frugal").Broken(f); f.S.opened++;
        Must("a frugal year opens as many packets as its wish says", fine && Of("frugal").Broken(f) && Of("frugal").Text.Contains(Wish.Frugal.ToString()));
    }
}
