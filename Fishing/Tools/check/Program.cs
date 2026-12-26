using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fishing.Core;

/// <summary>
/// Fishes the lake with simulated anglers, without Unity, and checks that the numbers stay sensible.
///   dotnet run --project Tools/check -c Release            the checks
///   dotnet run --project Tools/check -c Release map        the lake in letters
///   dotnet run --project Tools/check -c Release kinds      what each kind bites on, where and when
///   dotnet run --project Tools/check -c Release party      three anglers on one lake, over real connections on this computer
///   dotnet run --project Tools/check -c Release fights     who lands how large a fish with which tackle
///   dotnet run --project Tools/check -c Release scale      only the checks of large fish, tackle and places
///   dotnet run --project Tools/check -c Release lives      only the checks of old and marked fish, of lost ones and of the first lesson
///   dotnet run --project Tools/check -c Release ways       only spinning and bottom fishing
///   dotnet run --project Tools/check -c Release lodge      only the standing at the lodge, its orders, and what the days bring to eat
///   dotnet run --project Tools/check -c Release boat       only the rowing boat: how it goes, what stops it, fishing from it, friends in theirs
///   dotnet run --project Tools/check -c Release tarn       only the tarn: its shape, its fish and what they bite on
///   dotnet run --project Tools/check -c Release river      only the river: its shape and current, what drifts in it, its fish, and fights; or one of "river shape", "drift", "fish", "fights"
///   dotnet run --project Tools/check -c Release rates 32   what each way to fish brings in an hour, at all three waters
///   dotnet run --project Tools/check -c Release hands      the player's arms: bones, joints, flesh, and every hold ("hands all" also says every number)
///   dotnet run --project Tools/check -c Release days 6     an ordinary player's first days, with money and wear
///   dotnet run --project Tools/check -c Release career 20  how money, tackle, kinds and old fish come to a new angler over so many hours of play; the river needs about 170 of them
/// </summary>
static partial class Program
{
    static int bad; static bool quick;
    static int One(string kind, float kg) { Anatomy.One(kind, kg); return 0; }
    static int Fins(int sizes) { Anatomy.Clear(Check, true, sizes); return bad; }
    static int Alike() { Anatomy.Even(Check, true); return bad; }
    static int Sight() { Anatomy.Shows(Check, true); return bad; }
    static int Prove(bool tell) { Anatomy.Prove(Check, tell); Anatomy.Clear(Check, tell); Anatomy.Shows(Check, tell); Anatomy.Even(Check, tell); Console.WriteLine(bad == 0 ? "All good." : $"{bad} failed."); return bad == 0 ? 0 : 1; }
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }

    sealed class Tally { public int Bites, Strikes, Hooked, Landed, Broke, Threw, Tore; public float Kg, Money, Seconds, FightSeconds, FirstTouch; public int Casts, Turned, Weed; public readonly Dictionary<string, int> By = new Dictionary<string, int>(); public readonly List<Catch> Fish = new List<Catch>(); public Dictionary<string, int> Parts = new Dictionary<string, int>(); }

    /// <summary>Is told of each fish in the net while it is still in the hand. One for each simulated angler.</summary>
    [ThreadStatic] static Action<Trip> Netted;

    /// <summary>An angler with ordinary reactions who stands on the shore and fishes one place for some real seconds.</summary>
    static Tally Go(Trip t, Vector2 spot, float seconds, float brake, float reaction, Rand r, bool feed = false, bool fill = false)
    {
        var tally = new Tally(); float a = (float)Math.Atan2(spot.Y, spot.X); var shore = Lake.ShorePoint(a) * 1.015f;
        if (Vector2.Distance(shore, spot) > t.Reach) spot = shore + Vector2.Normalize(spot - shore) * t.Reach * 0.95f;
        var feet = new Vector3(shore.X, Math.Max(0.1f, Lake.Ground(shore.X, shore.Y)), shore.Y);
        var outward = Vector3.Normalize(new Vector3(spot.X - shore.X, 0, spot.Y - shore.Y));
        const float dt = 1 / 60f; float strikeIn = -1, pause = 0, waited = 0, fight = 0; var (rodTip, rodAxis) = Held(feet, new Vector3(spot.X, 0, spot.Y), t.Rod.Kind.Length, 0); bool touched = false;
        if (feed) for (int i = 0; i < 3; i++) t.ThrowFeed(spot);
        for (float s = 0; s < seconds; s += dt)
        {
            tally.Seconds += dt;
            var h = new Hands { Feet = feet, Brake = brake }; var held = Held(feet, new Vector3(spot.X, 0, spot.Y), t.Rod.Kind.Length, 0);
            if (t.Doing == Doing.Fighting)
            {
                fight += dt; tally.FightSeconds += dt; var f = t.Fight;
                held = Held(feet, f.At, t.Rod.Kind.Length, 1);
                h.Wind = f.Load > 0.85f ? 0 : f.Slip > 0.2f ? 0 : 0.8f;
                h.Net = f.Nettable(feet) && r.Next() < dt * 2;
                // A careful angler loosens the brake near the limit.
                if (f.Load > 0.8f) h.Brake *= 0.8f;
            }
            // Arms take a moment to follow.
            Follows(ref rodTip, ref rodAxis, held, dt * (quick ? 14 : 3)); h.Axis = rodAxis; h.Tip = rodTip;
            if (t.Doing == Doing.Ready)
            {
                if ((pause -= dt) > 0) { t.World.Step(dt); t.Step(dt, h); continue; }
                t.Baited = true; t.Filled = fill; t.Cast(h.Tip, new Vector2(outward.X, outward.Z), Math.Min(1, Vector2.Distance(spot, new Vector2(h.Tip.X, h.Tip.Z)) / t.Reach)); tally.Casts++; waited = 0; strikeIn = -1;
            }
            if (t.Doing == Doing.Waiting)
            {
                waited += dt;
                if (strikeIn > 0 && (strikeIn -= dt) <= 0) { h.Strike = true; tally.Strikes++; strikeIn = -1; }
                if (!t.Baited || waited > 240) { t.BackIn(); pause = 6; }
            }
            t.World.Step(dt); t.Step(dt, h);
            while (t.News.Count > 0)
            {
                var n = t.News.Dequeue();
                if (n.What == What.Touch && !touched) { touched = true; tally.FirstTouch = s; }
                if (n.What == What.Taken) { tally.Bites++; if (!touched) { touched = true; tally.FirstTouch = s; } strikeIn = reaction * r.Range(0.7f, 1.6f); }
                if (n.What == What.Hooked) tally.Hooked++;
                if (n.What == What.Broke) { tally.Broke++; pause = 25; tally.Parts.TryGetValue(n.Text, out int k); tally.Parts[n.Text] = k + 1; }
                if (n.What == What.Lost) { if (n.Text.StartsWith("The line")) tally.Threw++; else tally.Tore++; pause = 8; }
                if (n.What == What.Landed)
                {
                    tally.Landed++; tally.Kg += t.InHand.Weight; tally.Money += t.InHand.Price; tally.Fish.Add(t.InHand);
                    tally.By.TryGetValue(t.InHand.Kind, out int k); tally.By[t.InHand.Kind] = k + 1; Netted?.Invoke(t); t.BackIn(); pause = 9;
                }
            }
            if (t.Rod.Broken) { t.Rod.Broken = false; }
            if (t.Reel.Broken) { t.Reel.Broken = false; }
            if (t.Reel.LineLeft < 60) t.Reel.LineLeft = 150;
        }
        return tally;
    }

    static Trip Trip(int seed, double hours, string rod, string reel, string line, string leader, string hook, string flt, Bait bait, float depth)
    {
        var own = new OwnReel { Id = reel }; own.FillLine(Shop.Find(Shop.Lines, line));
        return new Trip(new World(seed, hours), seed) { Rod = new OwnRod { Id = rod }, Reel = own, Rig = new Rig { FloatId = flt, LeaderId = leader, HookId = hook, Bait = (int)bait, Depth = depth } };
    }

    static string Say(Tally t) => $"{t.Landed} landed of {t.Hooked} hooked, {t.Bites} bites in {t.Seconds / 60:0} min; first touch {t.FirstTouch:0}s; broke {t.Broke}, threw {t.Threw}, tore {t.Tore}; {t.Kg:0.0} kg, ${t.Money:0}; " + string.Join(" ", t.By.OrderByDescending(b => b.Value).Select(b => b.Key + " " + b.Value));

    static void Map()
    {
        for (float z = 85; z >= -85; z -= 7)
        {
            var row = "";
            for (float x = -125; x <= 125; x += 3.5f)
                row += Lake.OnDock(x, z, 1) ? '#' : Lake.FromShore(x, z) > 0 ? '.' : Lake.Weed(x, z) > 0.5f ? 'w' : (char)('0' + Math.Min(9, (int)Lake.Depth(x, z)));
            Console.WriteLine(row);
        }
    }

    static void Kinds()
    {
        var r = new Rand(5);
        foreach (var k in Species.All)
        {
            // The hour, place and bait this kind likes best, by asking the same rules the fish follow.
            double hour = 0; float best = 0; Vector2 spot = default; float at = 1; int bait = Array.IndexOf(k.Likes, k.Likes.Take(Shop.Naturals).Max());
            for (int h = 0; h < 24; h += 2)
            {
                var trip = Trip(3, 24 + h, "rod_heron", "reel_creek", "line_18", "line_14", "hook_12", "float_quill", (Bait)bait, 1);
                foreach (var s in trip.World.Shoals.All.Where(s => s.Kind == k))
                    if (s.Keen > best && Lake.FromShore(s.At.X, s.At.Y) > -18) { best = s.Keen; hour = 24 + h; spot = s.At; at = s.Depth; }
            }
            float gape = k.MouthMm(k.Usual) * 0.42f; var hook = Shop.Hooks.OrderBy(h => Math.Abs(h.Gape - gape)).First();
            bool big = k.Usual > 0.6f;
            var t = Trip(3, hour, big ? "rod_kodiak" : "rod_heron", big ? "reel_osprey" : "reel_creek", big ? "line_25" : "line_18", big ? "line_20" : "line_14", hook.Id, big ? "float_waggler" : "float_quill", (Bait)bait, at);
            var g = Go(t, spot, 1800, 0.45f, 0.45f, r, true);
            Console.WriteLine($"{k.Id,-10} {Sky.Clock(hour)} depth {at:0.0} of {Lake.Depth(spot):0.0} m, #{hook.Size} {(Bait)bait}: {Say(g)}");
        }
    }

    /// <summary>A beginner's spot by the dock, worms near the bottom.</summary>
    static readonly Vector2 ByDock = Lake.DockStart + Lake.DockDir * (Lake.DockLength + 5);

    static void Days(int days)
    {
        var r = new Rand(9); var save = Save.New(4);
        for (int d = 0; d < days; d++)
        {
            var t = new Trip(new World(save.Seed, d * 24 + 5), d) { Rod = save.Rods[^1], Reel = save.Reels[^1], Rig = save.Rig };
            float dep = Lake.Depth(ByDock); var line = "";
            foreach (var (h, bait, depth) in new[] { (5.0, Bait.RedWorm, dep - 0.05f), (11.0, Bait.Maggot, 1.2f), (19.0, Bait.RedWorm, dep - 0.05f) })
            {
                t.BackIn(); t.World.Pass(d * 24 + h - t.World.Hours); t.Rig.Bait = (int)bait; t.Rig.Depth = depth; t.Rig.HookId = "hook_14";
                var g = Go(t, ByDock, 600, 0.5f, 0.6f, r); save.Money += g.Money - 3; line += $" | {g.Landed} fish ${g.Money:0} broke {g.Broke}";
            }
            Console.WriteLine($"day {d + 1}{line} | ${save.Money:0} | rod {save.Rods[^1].Blank:0.00} line {save.Reels[^1].LineWear:0.00} gears {save.Reels[^1].Gears:0.00} brake {save.Reels[^1].Brake:0.00}");
        }
    }

    /// <summary>A host and two guests on one lake, and some who should not get in.</summary>
    static void Friends()
    {
        var world = new World(4, 30); using var host = Party.Host(world, "Dana <b>"); string code = Party.Pack(System.Net.IPAddress.Loopback, host.Port, host.Key);
        Check(Party.Unpack(code.ToLower(), out var ip, out int port, out uint key) && ip.Equals(System.Net.IPAddress.Loopback) && port == host.Port && key == host.Key, "a code such as " + code + " leads back to its address");
        Check(host.Name == "Dana b", "names lose their markup");
        Stance At(float x) => new Stance { Feet = new Vector3(x, 0.5f, -60), Kind = 255, Rod = 1 }; var party = new List<Party> { host };
        void Run(float seconds) { for (float t = 0; t < seconds; t += 0.02f) { world.Step(0.02f); for (int i = 0; i < party.Count; i++) { party[i].Step(0.02f, At(i * 3)); if (i > 0 && party[i].World != null) party[i].World.Step(0.02f); } System.Threading.Thread.Sleep(5); } }
        var a = Party.Join(code, "Ann"); party.Add(a); Run(1.5f); var b = Party.Join(code, "Bo"); party.Add(b); Run(1.5f);
        Check(a.Now == Party.State.Open && b.Now == Party.State.Open && host.Mates.Count == 2 && a.Mates.Count == 2 && b.Mates.Count == 2, $"two guests are in ({a.Now}, {b.Now}; each sees {host.Mates.Count}, {a.Mates.Count} and {b.Mates.Count} others) {a.Trouble}{b.Trouble}");
        Check(Math.Abs(b.Mates.Find(m => m.Name == "Ann").Now.Feet.X - 3) < 0.01f && Math.Abs(a.Mates[0].Now.Feet.X) < 0.01f, "the guests see each other and the host where they stand");
        double Apart(World w) { double far = 0; for (int i = 0; i < world.Shoals.All.Count; i++) far = Math.Max(far, Vector2.Distance(world.Shoals.All[i].At, w.Shoals.All[i].At)); return far; }
        bool Same(World w) => world.Shoals.All.Zip(w.Shoals.All, (x, y) => x.Kind == y.Kind && x.Fish.Count == y.Fish.Count && x.Fish.Zip(y.Fish, (p, q) => Math.Abs(p - q) < 1e-5f).All(z => z)).All(z => z);
        Run(4); Check(Apart(a.World) < 1.5 && Same(a.World) && Same(b.World) && Math.Abs(a.World.Hours - world.Hours) < 0.01, $"the guests' fish are the host's fish, at most {Apart(a.World):0.00} m apart");
        int shoal = world.Shoals.All.FindIndex(s => s.Fish.Count > 3), before = world.Shoals.All[shoal].Fish.Count; a.World.Do(new Deed { What = Deed.Kind.Take, Shoal = shoal, A = a.World.Shoals.All[shoal].Fish[1] }); a.World.Do(new Deed { What = Deed.Kind.Feed, Shoal = -1, At = new Vector2(5, 5) }); Run(1.5f);
        Check(world.Shoals.All[shoal].Fish.Count == before - 1 && Same(b.World), "a fish that one guest takes is gone for all"); Check(world.Shoals.Feeds.Count == 1 && b.World.Shoals.Feeds.Count == 1, "groundbait from a guest lies there for all");
        b.News.Clear(); a.Say("caught a <i>perch</i>"); host.Say("well done"); Run(0.6f); Check(b.News.SequenceEqual(new[] { "Ann: caught a iperch/i", "Dana b: well done" }) || b.News.SequenceEqual(new[] { "Dana b: well done", "Ann: caught a iperch/i" }), "talk reaches everybody: " + string.Join(" | ", b.News));
        // The board at the lodge: one order for all, the heaviest fish, and a friend's net.
        string kind = Species.All.First(k => host.Board.Takes(k.Id)).Id; var fish = Species.Find(kind); float want = host.Board.Wanted; Check(a.Board != null && a.Board.Word == host.Board.Word && b.Board.Wanted == want && a.Me == 1 && b.Me == 2, $"all see the same order: {want:0.0} kg of {host.Board.Word} for ${host.Board.Pays:0}");
        void Bring(Party p, float kg) { while (kg > 0) { float one = Math.Min(kg, fish.Usual); p.Give(fish, one); kg -= one; } } Bring(a, want * 0.5f); a.Give(Species.All.First(k => !host.Board.Takes(k.Id)), 1); Run(0.6f); bool open = !b.Board.Full && Math.Abs(b.Board.Given - want * 0.5f) < 0.01f; Bring(host, want * 0.25f); Bring(b, want * 0.26f); Run(0.6f);
        float Paid(Party p) { float sum = 0; while (p.Due.Count > 0) sum += p.Due.Dequeue(); return sum; } float pa = Paid(a), pb = Paid(b), ph = Paid(host); Check(open && a.Board.Full && Math.Abs(pa + pb + ph - host.Board.Pays) < 0.1f && pa > 1.8f * pb, $"filled together, it pays each by weight: ${ph:0}, ${pa:0} and ${pb:0}"); Bring(b, 1); Run(0.4f); Check(Paid(b) == 0 && Math.Abs(b.Board.PartOf(2) - pb) < 0.01f, "and it pays once");
        host.Caught(Species.Find("perch"), 0.3f); b.Caught(Species.Find("carp"), 3.4f); a.Caught(Species.Find("bass"), 1.2f); Run(0.6f); Check(a.Board.Best.Name == "Bo" && a.Board.Best.Heaviest == 3.4f, "the heaviest fish of the day stands on the board for all"); a.News.Clear(); world.Pass(24); Run(0.8f); Check(Paid(b) == 30 && Paid(a) == 0 && Paid(host) == 0 && a.Board.Best == null && a.Board.Day == host.Board.Day, "the next day its prize is paid: " + string.Join(" | ", a.News));
        a.Net(2); b.Net(0); host.Net(1); Run(0.6f); Check(b.Nets.Count == 1 && b.Nets.Dequeue() == 1 && host.Nets.Count == 1 && host.Nets.Dequeue() == 2 && a.Nets.Count == 1 && a.Nets.Dequeue() == 0, "a net held out reaches the friend whose fish it is for");
        var c = Party.Join(code, "Cy"); party.Add(c); Run(1); var d = Party.Join(code, "Di"); party.Add(d); Run(1); Check(c.Now == Party.State.Open && d.Now == Party.State.Closed && d.Trouble.Contains("full"), "a fifth angler is told: " + d.Trouble);
        c.Dispose(); Run(1); Check(host.Mates.Count == 2 && b.Mates.Count == 2 && !b.Mates.Exists(m => m.Name == "Cy"), "somebody who leaves is gone for all");
        var e = Party.Join(Party.Pack(System.Net.IPAddress.Loopback, host.Port, host.Key ^ 5), "Eve"); party.Add(e); Run(1); Check(e.Now == Party.State.Closed && host.Mates.Count == 2, "a wrong code is told: " + e.Trouble);
        // Rubbish from outside must do no harm.
        var r = new Random(3); for (int i = 0; i < 3; i++) using (var t = new System.Net.Sockets.TcpClient("127.0.0.1", host.Port)) { var junk = new byte[900]; r.NextBytes(junk); t.GetStream().Write(junk, 0, junk.Length); Run(0.2f); } Run(0.5f);
        Check(host.Now == Party.State.Open && a.Now == Party.State.Open && b.Now == Party.State.Open && host.Mates.Count == 2, "rubbish on the line does no harm");
        for (int i = 0; i < 6; i++) { var x = Party.Join(Party.Pack(System.Net.IPAddress.Loopback, host.Port, (uint)i), "Eve"); party.Add(x); Run(0.3f); } var good = Party.Join(code, "Fay"); party.Add(good); Run(1); Check(good.Now == Party.State.Closed, "after five wrong codes an address is not heard again");
        host.Dispose(); party.RemoveAt(0); for (int t = 0; t < 60; t++) { a.Step(0.02f, At(1)); b.Step(0.02f, At(2)); System.Threading.Thread.Sleep(5); } Check(a.Now == Party.State.Closed && b.Now == Party.State.Closed, "when the host closes the lake the guests are told: " + a.Trouble);
    }

    static int Main(string[] a)
    {
        OffAtFirst = (!Prices.On, !Locks.On); Prices.On = Locks.On = true;   // What the simulations are about. In the game itself nothing has a price or is locked for now.
        if (a.Length > 0 && a[0] == "hands") return a.Length > 1 && a[1] == "seek" ? Anatomy.Seek() : a.Length > 1 && a[1] == "fish" ? Anatomy.Fishes(a.Length > 2 ? a[2] : null) : a.Length > 1 && a[1] == "oars" ? Anatomy.Oars() : a.Length > 1 && a[1] == "where" ? Anatomy.Where(a.Length > 2 ? float.Parse(a[2]) : 0) : a.Length > 1 && a[1] == "middle" ? Anatomy.Middle(float.Parse(a[2]), a.Length > 3 ? float.Parse(a[3]) : 0) : a.Length > 1 && a[1] == "look" ? Anatomy.Look() : a.Length > 3 && a[1] == "one" ? One(a[2], a[3][0] == (char)35 ? Anatomy.Sizes(Species.Find(a[2]), a[3].Contains('/') ? int.Parse(a[3].Split('/')[1]) : 10).ElementAt(int.Parse(a[3].Substring(1).Split('/')[0])) : float.Parse(a[3])) : a.Length > 1 && a[1] == "seen" ? Sight() : a.Length > 1 && a[1] == "even" ? Alike() : a.Length > 1 && a[1] == "fins" ? Fins(a.Length > 2 ? int.Parse(a[2]) : 10) : Prove(a.Length > 1);
        string mode = a.Length > 0 ? a[0] : "";
        if (mode == "map") { Map(); return 0; }
        if (mode == "kinds") { Kinds(); return 0; }
        if (mode == "free") { Free(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "party") { Friends(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "brakes") { Brakes(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "tube") { Tubing(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "second") { Alarms(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "waders") { Wading(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "feel") { Feels(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "fights") { Table(); return 0; }
        if (mode == "scale") { Hoist(new Rand(9)); Scale(); Olds(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "lives") { Olds(); Lives(); Losses(); Taught(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "river") { string part = a.Length > 1 ? a[1] : ""; Wide = Array.IndexOf(a, "wide") > 0; Rivers(part); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "tarn") { Wide = a.Length > 1; Tarn(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "boat") { Afloat(a.Length > 1 ? a[1] : ""); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "animals") { Wild(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "ways") { Ways(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "lodge") { Lodge(a.Length > 1 ? a[1] : "", a.Length > 2 ? int.Parse(a[2]) : 1); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "rates") { Rates(a.Length > 1 ? int.Parse(a[1]) : 16, a.Length > 2 ? a[2] : null); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "career") { Careers(a.Length > 1 ? int.Parse(a[1]) : 120, a.Length > 2 ? int.Parse(a[2]) : 5, a.Length > 3 ? a[3] : null, a.Length > 4 ? int.Parse(a[4]) : 1); return bad; }
        if (mode == "kit") { Kit(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "shelves") { Shelves(); Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed."); return bad; }
        if (mode == "judge") { Judge(a[1], a.Length > 2 && a[2] == "all"); return bad; }
        if (mode == "days") { Days(a.Length > 1 ? int.Parse(a[1]) : 6); return 0; }

        // The lake.
        float deepest = 0, bay = 0; int plants = 0, wet = 0;
        for (float x = -130; x < 130; x += 2) for (float z = -100; z < 100; z += 2) { float d = Lake.Depth(x, z); if (d <= 0) continue; wet++; deepest = Math.Max(deepest, d); if (Lake.Weed(x, z) > 0.5f) plants++; if (Lake.Bay(x, z) > 0.8f) bay = Math.Max(bay, d); }
        Check(deepest > 8 && deepest < 13, $"the deepest place is {deepest:0.0} m");
        Check(Lake.Depth(ByDock) > 1.2f && Lake.Depth(ByDock) < 4, $"off the dock it is {Lake.Depth(ByDock):0.0} m deep");
        Check(plants > wet * 0.04f && plants < wet * 0.3f, $"plants cover {100f * plants / wet:0}% of the bed");
        // The sky.
        var sky = new Sky(1); var noon = sky.At(36); Sky.Sun(36 + 1.15, out float high, out float south);
        Check(high > 1.1f && high < 1.2f && Math.Abs(south - Math.PI) < 0.05, $"at noon the sun stands {high * 57.3f:0} degrees high in the south ({south * 57.3f:0})");
        Check(sky.Water(37, 9, 1, noon) - sky.Water(37, 9, 8.5f, noon) > 6, $"the water is {sky.Water(37, 9, 1, noon):0.0} C near the top and {sky.Water(37, 9, 8.5f, noon):0.0} C deep down");
        int wetHours = 0; for (int h = 0; h < 2000; h++) if (sky.At(h).Rain > 0.05f) wetHours++;
        Check(wetHours > 40 && wetHours < 400, $"it rains in {wetHours / 20f:0}% of the hours");
        // The fish keep to water.
        var watch = new World(2, 30); for (int i = 0; i < 6000; i++) watch.Step(0.1f);
        Check(watch.Shoals.All.All(s => Lake.Depth(s.At) > 0.2f), "after ten minutes every shoal is still in the water");

        // A beginner by the dock at dawn, on three lakes.
        var r = new Rand(1); var sum = new List<Tally>(); var wrong = new List<Tally>(); var hot = new List<Tally>(); var tight = new List<Tally>();
        for (int seed = 1; seed <= 6; seed++)
        {
            float dep = Lake.Depth(ByDock);
            sum.Add(Go(Trip(seed, 29.5, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_14", "float_quill", Bait.RedWorm, dep - 0.05f), ByDock, 900, 0.45f, 0.6f, r));
            wrong.Add(Go(Trip(seed, 29.5, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_4", "float_quill", Bait.Bread, 0.4f), ByDock, 900, 0.45f, 0.6f, r));
            tight.Add(Go(Trip(seed, 29.5, "rod_heron", "reel_osprey", "line_22", "line_10", "hook_12", "float_quill", Bait.Nightcrawler, dep - 0.4f), ByDock, 900, 1, 0.6f, r));
        }
        foreach (var t in sum) Console.WriteLine("      " + Say(t));
        float perHour = 4f * sum.Sum(t => t.Bites) / sum.Count, wrongPerHour = 4f * wrong.Sum(t => t.Bites) / wrong.Count;
        Check(perHour > 25 && perHour < 110, $"a beginner with worms at the bottom gets {perHour:0} bites an hour");
        Check(wrongPerHour < perHour * 0.3f, $"with the wrong hook, bait and depth it is {wrongPerHour:0}");
        Check(sum.Average(t => t.FirstTouch) < 150, $"the first touch comes after {sum.Average(t => t.FirstTouch):0} seconds");
        float kept = sum.Sum(t => t.Landed) / (float)Math.Max(1, sum.Sum(t => t.Hooked));
        // Ordinary fish are meant to be easy, so there is no upper limit here: Scale checks that the large ones are lost without skill.
        Check(kept > 0.85f, $"{kept * 100:0}% of the hooked fish are landed with the brake at a sensible setting");
        quick = true; var fast = new List<Tally>(); for (int seed = 1; seed <= 6; seed++) fast.Add(Go(Trip(seed, 30.5, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_14", "float_quill", Bait.RedWorm, 1.2f), ByDock, 900, 0.45f, 0.45f, r)); quick = false; foreach (var t in fast) Console.WriteLine("      " + Say(t));
        float held = fast.Sum(t => t.Landed) / (float)Math.Max(1, fast.Sum(t => t.Hooked)); Check(held > 0.6f, $"{held * 100:0}% are landed by somebody who whips the rod up, with the first rig as it is");
        // Somebody new, who casts off the dock at noon with the first rig and never touches the depth, and one who set it far too shallow.
        foreach (var (name, depth, least) in new[] { ("as it comes", 1.2f, 40f), ("much too shallow", 0.55f, 20f) })
        {
            var lot = Enumerable.Range(1, 6).AsParallel().Select(seed => Go(Trip(seed, 36, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_12", "float_quill", Bait.RedWorm, depth), Lake.DockStart + Lake.DockDir * (Lake.DockLength + 9), 600, 0.45f, 0.6f, new Rand((ulong)seed))).ToList();
            float hour = 6f * lot.Sum(t => t.Bites) / lot.Count; Check(hour > least && hour < 140, $"off the dock at noon with the hook {name}: {hour:0} bites an hour, the first touch after {lot.Average(t => t.FirstTouch):0} s");
        }
        // Winding in to the end makes the rig ready again, from the high dock as from the shore.
        foreach (var (name, stand, way, up) in new[] { ("dock", Lake.DockStart + Lake.DockDir * (Lake.DockLength - 0.5f), Lake.DockDir, Lake.DockHeight), ("shore", Lake.ShorePoint(2.2f) * 1.01f, -Vector2.Normalize(Lake.ShorePoint(2.2f)), 0.3f) })
        {
            var t = Trip(3, 36, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_12", "float_quill", Bait.RedWorm, 1.2f); var feet = new Vector3(stand.X, up, stand.Y); var axis = Vector3.Normalize(new Vector3(way.X, 0.5f, way.Y)); float s = 0, far = 0;
            var h = new Hands { Feet = feet, Brake = 0.45f, Axis = axis, Tip = feet + new Vector3(0, 1.4f, 0) + axis * t.Rod.Kind.Length }; t.Cast(h.Tip, way, 0.8f); for (int i = 0; i < 300; i++) t.Step(1 / 60f, h); far = t.LineOut; h.Wind = 0.55f;
            while (t.Doing == Doing.Waiting && s < 60) { t.Step(1 / 60f, h); s += 1 / 60f; } Check(t.Doing == Doing.Ready && s < 14, $"from the {name}, {far:0} m of line are wound in after {s:0} s, and the next cast is ready");
        }
        // Alone against big fish: the brake decides.
        foreach (var (name, brake, lo, hi) in new[] { ("closed", 1f, 0f, 0.35f), ("set right", 0.3f, 0.6f, 1f), ("almost open", 0.04f, 0f, 0.7f) })
        {
            int won = 0; float secs = 0; const int n = 60; var why = new Dictionary<string, int>();
            for (int i = 0; i < n; i++) { bool w = Duel("carp", 4.5f, "rod_kodiak", "reel_granite", "line_25", "line_22", "hook_8", brake, r, out float s, out string end); if (w) { won++; secs += s; } why.TryGetValue(end, out int k); why[end] = k + 1; }
            Check(won / (float)n >= lo && won / (float)n <= hi, $"a 4.5 kg carp with the brake {name}: landed {won * 100 / n}%, in {secs / Math.Max(1, won):0} s ({string.Join(", ", why.Select(x => x.Key + " " + x.Value))})");
        }
        foreach (var (k, kg, rod, reel, line, leader, hook, brake) in new[] { ("rainbow", 0.9f, "rod_heron", "reel_creek", "line_18", "line_14", "hook_10", 0.25f), ("bass", 2f, "rod_tamarack", "reel_osprey", "line_22", "line_20", "hook_6", 0.35f), ("perch", 0.2f, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_12", 0.4f), ("crappie", 0.35f, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_10", 0.4f), ("crappie", 0.35f, "rod_alder", "reel_pebble", "line_16", "line_12", "hook_10", 0.2f) })
        {
            int won = 0; float secs = 0; var why = new Dictionary<string, int>();
            for (int i = 0; i < 60; i++) { if (Duel(k, kg, rod, reel, line, leader, hook, brake, r, out float s, out string end)) { won++; secs += s; } why.TryGetValue(end, out int c); why[end] = c + 1; }
            Console.WriteLine($"      {k} of {kg} kg, brake {brake}: landed {won * 100 / 60}%, in {secs / Math.Max(1, won):0} s ({string.Join(", ", why.Select(x => x.Key + " " + x.Value))})");
        }
        Hoist(r);
        Scale(); Olds(); Lives(); Losses(); Taught();
        Console.WriteLine(bad == 0 ? "All good." : bad + " checks failed.");
        return bad;
    }

    /// <summary>One fight off the dock, by somebody who winds when the brake is quiet and never touches its setting.</summary>
    /// <summary>Somebody who hoists every fish up to the rod's tip with the brake closed: how often something breaks beside the dock.</summary>
    static void Hoist(Rand r)
    {
        int n = 0, broke = 0, stuck = 0;
        foreach (var (kind, kg) in new[] { ("shiner", 0.01f), ("perch", 0.2f), ("bluegill", 0.3f), ("bullhead", 0.45f), ("bass", 0.9f), ("rainbow", 1.6f) })
            for (int i = 0; i < 60; i++)
            {
                var save = Save.New(1); var rod = save.Rods[0]; var reel = save.Reels[0]; var feet = new Vector3(ByDock.X, Lake.DockHeight, ByDock.Y - 1); var at = new Vector3(ByDock.X, -0.3f, ByDock.Y + 1.5f); var (tip, axis) = Held(feet, at, rod.Kind.Length, 1);
                var f = new Fight(Species.Find(kind), kg, at, Vector3.Distance(tip, at), rod, reel, save.Rig.Leader, save.Rig.Hook, r) { Strength = 0.35f }; bool landed = false; n++;
                while (!landed && f.Over == Fight.End.None && f.Seconds < 20) { Follows(ref tip, ref axis, Held(feet, f.At, rod.Kind.Length, 1), 8 / 60f); f.Step(1 / 60f, tip, axis, feet, 1, 1); landed = f.LineOut < rod.Kind.Length * 1.1f && f.Liftable || f.Nettable(feet) && f.LineOut < f.Least(tip) + 0.35f; }
                if (f.Over == Fight.End.Broke || f.Over == Fight.End.ToreOut) broke++; else if (!landed) stuck++;
            }
        Check(broke == 0 && stuck < n / 20, $"of {n} fish hoisted up at the dock with the brake closed, {broke} broke something and {stuck} did not come in");
    }

    static bool Duel(string kind, float kg, string rod, string reel, string line, string leader, string hook, float brake, Rand r, out float seconds, out string end)
    {
        var own = new OwnReel { Id = reel }; own.FillLine(Shop.Find(Shop.Lines, line));
        var feet = new Vector3(ByDock.X, Lake.DockHeight, ByDock.Y - 5); var at = new Vector3(ByDock.X, -1.5f, ByDock.Y + 8); var stick = new OwnRod { Id = rod };
        Vector3 Axis(Vector3 p) { var w = p - feet; w.Y = 0; return Vector3.Normalize(Vector3.Normalize(w) + new Vector3(0, 1.1f, 0)); }
        var axis = Axis(at); var tip = feet + new Vector3(0, 1.4f, 0) + axis * stick.Kind.Length;
        var f = new Fight(Species.Find(kind), kg, at, Vector3.Distance(tip, at), stick, own, Shop.Find(Shop.Lines, leader), Shop.Find(Shop.Hooks, hook), r);
        while (f.Over == Fight.End.None && f.Seconds < 900)
        {
            axis = Vector3.Normalize(Vector3.Lerp(axis, Axis(f.At), 3 / 60f)); tip = feet + new Vector3(0, 1.4f, 0) + axis * stick.Kind.Length;
            f.Step(1 / 60f, tip, axis, feet, f.Slip > 0.2f || f.Load > 0.85f ? 0 : 0.8f, brake);
            if (f.Nettable(feet) && r.Next() < 0.03f || f.LineOut < stick.Kind.Length * 1.1f && f.Liftable) { seconds = f.Seconds; end = "landed"; return true; }
        }
        seconds = f.Seconds; end = f.Over == Fight.End.Broke ? "broke " + f.BrokePart : f.Over.ToString(); return false;
    }
}
