using System;
using System.Collections.Generic;
using System.IO;
using Fishing.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Fishing.View
{
    /// <summary>Puts the lake, the angler and the screens together, and runs them.</summary>
    public sealed class Game : MonoBehaviour
    {
        public Save Save; public World World; public Trip Trip; public Landscape Land; public SkyView Sky; public WaterView Water; public FishView Fish; public RodView Rod; public Walker Walker; public Hud Hud; public Menu Menu; public Sound Sound; public Camera Eye; public Company Company; public Lesson Lesson; public Wildlife Wild; public bool Lamp => lamp;
        /// <summary>The last catch was the heaviest of its kind, and what the lodge paid for reading its mark.</summary>
        public bool Record; public float Read; public int Look = 1; public Tour Tour;
        public bool NearHut => Vector3.Distance(Walker.Feet, Land.Door) < 3.2f;
        /// <summary>Beside the tent of one's own at the tarn.</summary>
        public bool NearCamp => Land.Camped && Vector3.Distance(Walker.Feet, Land.Own + Land.OwnTurn * new Vector3(0, 0, 1.6f)) < 2.8f;
        /// <summary>Puts up what the angler owns and is no tackle.</summary>
        public void Settle() { Land.Pitch(Save.Owns(Shop.Camp)); if (Lake.High && Boat == null && Echoes != null && Save.Owns(Shop.Tube)) Launch(); }

        /// <summary>The angler's own boat, how it looks, and its echo sounder. There is none at the tarn.</summary>
        public Boat Boat; public BoatView Rows; public EchoView Echoes; Sounder sounder; public bool Aboard => Walker.Boat != null; public bool AtOars => Aboard && Walker.Oars > 0;

        float casting, busy, quiet, storeIn, ringIn, feedIn, fast = 0.55f; string busyWith; Action after; bool lamp, armed = true, threw; FishBody held; Catch heldFor; ParticleSystem drops; GameObject ball; Vector3 ballFrom, ballTo; float ballAt = -1; string file; Texture2D portrait; string portraitOf; int hideHints;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>(); }

        void Awake()
        {
            Prices.Ask(Environment.GetCommandLineArgs()); Application.targetFrameRate = -1; Tour = Tour.FromCommandLine(); QualitySettings.vSyncCount = Tour != null ? 0 : 1; file = Path.Combine(Tour != null ? Tour.Folder : Application.persistentDataPath, Tour != null ? "tour.json" : "save.json"); if (Tour != null && File.Exists(file)) File.Delete(file); if (Tour?.Start != null) File.Copy(Tour.Start, file);
            AudioListener.volume = Tour != null ? 0 : PlayerPrefs.GetFloat("volume", 0.8f); Keys.Sensitivity = PlayerPrefs.GetFloat("mouse", 1); Units.Metric = PlayerPrefs.GetInt("metric", 0) == 1;
            Save = Load() ?? Save.New(Tour != null ? 7 : Environment.TickCount & 0xFFFF); if (!(Prices.On && Locks.On)) Save.Unpriced = true; Save.DayBegins(Core.Sky.Day(Save.Hours));
            World = Save.Wake(); foreach (var o in Save.Reels) o.LineLeft = Mathf.Min(o.LineLeft, o.Full); Trip = new Trip(World, Environment.TickCount & 0xFFF); Tied();

            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(c.gameObject);
            var g = new GameObject("eye") { tag = "MainCamera" }; Eye = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); Eye.nearClipPlane = 0.06f; Eye.farClipPlane = 2200; Eye.clearFlags = CameraClearFlags.SolidColor; Eye.backgroundColor = Color.black; Eye.allowHDR = true; Eye.allowMSAA = true;
            var more = g.AddComponent<UniversalAdditionalCameraData>(); more.renderPostProcessing = true; more.requiresDepthOption = CameraOverrideOption.On; more.requiresColorOption = CameraOverrideOption.On; more.antialiasing = AntialiasingMode.None; more.dithering = true;
            Land = new Landscape(); Sky = new SkyView(Eye); Water = new WaterView(Eye); FishMaker.Ready(); foreach (var n in Person.Folk) Person.Ready(n); Fish = new FishView(); Rod = new RodView(); Walker = new Walker(Eye, Land); Sound = new Sound(g.transform); Hud = new Hud(); Company = new Company(this); Aloft = new Aloft(this); Menu = new Menu(this); Lesson = new Lesson(this); Wild = new Wildlife(this); Settle(); Launch(); Drops(); Quality(PlayerPrefs.GetInt("look", 1));
            ball = Landscape.Still("feed", Grow.Rock(5).Meshes[0], Art.Plain(new Color(0.36f, 0.25f, 0.14f), 0.95f), null); ball.transform.localScale = Vector3.one * 0.035f; ball.SetActive(false);
            if (Tour != null) { Helps.Keep = false; foreach (var h in Helps.All) h.On = true; } if (Tour == null) Menu.Open(Page.Title); Walker.Go(default, 0.01f, false); Cursors();
        }

        Save Load() { var s = Written(); if (s != null && !(Prices.On && Locks.On) && !s.Unpriced) Before(); return s; }
        /// <summary>One copy of a save from before the time without prices and locks stays beside it, and is never written over.</summary>
        void Before() { try { if (!File.Exists(file + ".before-free")) File.Copy(file, file + ".before-free"); } catch (Exception e) { Debug.LogWarning("No copy of the save could be made: " + e.Message); } }
        Save Written() { try { return File.Exists(file) ? JsonUtility.FromJson<Save>(File.ReadAllText(file)) : null; } catch (Exception e) { Debug.LogWarning("The save could not be read: " + e.Message); try { File.Copy(file, file + ".broken", true); } catch { } return null; } }

        public void Store()
        {
            if (!Company.Away) Save.Hours = World.Hours; try { File.WriteAllText(file + ".new", JsonUtility.ToJson(Save)); if (File.Exists(file)) File.Delete(file); File.Move(file + ".new", file); } catch (Exception e) { Debug.LogWarning("Could not save: " + e.Message); } storeIn = 20;
        }

        void OnApplicationQuit() { Store(); Company.Quit(); }
        public void Quit() { Store(); PlayerPrefs.Save(); Application.Quit(); }

        /// <summary>Goes to another lake: a friend's, or back to one's own, or up to the tarn. If the land is another, too, it is made first, which takes a moment.</summary>
        public void Move(World to)
        {
            if (Menu.Now == Page.Catch) Keep(true); Gather(); if (Rod.Rested) Rod.Take(); if (Aboard) Home(); World = to; Lake.Go(to.Water); var was = Trip; Trip = new Trip(World, Environment.TickCount & 0xFFF); Trip.Like(was); Tied();
            if (Land.Water != Lake.Water) { Land.Drop(); Land = new Landscape(); Settle(); Walker.Arrive(Land); casting = 0; Resources.UnloadUnusedAssets(); } Launch();
        }

        bool walking;
        /// <summary>Takes the trail to the other water, if there is no friend here who would be left behind.</summary>
        public void Hike(int water) { if (walking || Company.On || World.Water == water) return; if (Trip.Doing != Doing.Ready) Trip.BackIn(); CloseMenu(); StartCoroutine(Trail(water)); }

        System.Collections.IEnumerator Trail(int water)
        {
            walking = true; var veil = Ui.Screen("trail", 60); var mid = new Vector2(0.5f, 0.5f); Ui.Panel(veil, mid, 0, 0, 6000, 3000, new Color(0.02f, 0.03f, 0.032f), false); Ui.Label(veil, mid, 0, 20, 900, 60, water == 1 ? $"Up the trail to {Lake.Names[water]}" : water == 2 ? $"Down the road to {Lake.Names[water]}" : $"{(World.Water == 2 ? "Up the road" : "Down the trail")} to {Lake.Names[water]}", 40, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold); Ui.Label(veil, mid, 0, -36, 900, 40, World.Water == 2 || water == 2 ? $"{Units.Hours(Save.Hike(World.Water, water))} by trail and road" : Save.Trail < 2 ? "One hour, with Clementine ahead" : "Two hours on foot", 24, Ui.Quiet, TextAnchor.MiddleCenter);
            yield return null; yield return null; Move(Save.Travel(World, water)); Save.DayBegins(Core.Sky.Day(World.Hours)); Store(); yield return null; yield return null; yield return null;
            Destroy(veil.gameObject); walking = false; Hud.Say($"{Lake.Name}, {Core.Sky.Clock(World.Hours)}", null, 5);
        }

        /// <summary>Tells the trip what is tied on now.</summary>
        public void Tied() { Trip.Rig = Save.Rig; Trip.Rod = Save.Rods[Save.Rod]; Trip.Reel = Save.Reels[Save.Reel]; }

        public void Quality(int k)
        {
            Look = k; PlayerPrefs.SetInt("look", k); if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) { u.renderScale = k == 0 ? 0.75f : 1; u.msaaSampleCount = k == 0 ? 2 : k == 1 ? 4 : 8; u.shadowDistance = k == 0 ? 60 : k == 1 ? 110 : 160; }
        }

        Rise rise; float tidings = 2;
        /// <summary>Tells when something begins that the fish feed on, and when the lodge thinks more of the angler than before.</summary>
        void Tidings(float dt)
        {
            if ((tidings -= dt) > 0) return; tidings = 1; var now = World.Shoals.Now(World.Hours); if (now != rise) { rise = now; if (now != null) Hud.Say(now.Begins, Ui.Gold, 7); }
            int rank = Standing.Of(Save); if (rank <= Save.Rank) return; Save.Rank = rank; var s = Standing.All[rank]; Hud.Say($"At the lodge you are now {s.Called}.", Ui.Good, 5); if (Locks.On || rank >= Standing.Honours) Hud.Say(s.Gives + ".", Ui.Good, 6); Store();
        }

        public void Rest(float hours)
        {
            if (Company.Away) { Hud.Say("At a friend's lake the host decides when everybody rests"); return; } Gather(); if (Trip.Doing != Doing.Ready) Trip.BackIn(); if (Boat != null && Boat.Lies != Berth.Moored) Home(); World.Pass(hours); World.Shoals.Return(Save.Tags, World.Hours); Save.DayBegins(Core.Sky.Day(World.Hours)); Store(); Hud.Say($"{Core.Sky.Clock(World.Hours)}, day {Core.Sky.Day(World.Hours) + 1}");
        }

        public void CloseMenu() { if (Menu.Now == Page.Catch) return; if (Menu.Now == Page.Settings) { Menu.Open(Menu.Before); Cursors(); PlayerPrefs.Save(); return; } Menu.Close(); armed = false; Cursors(); PlayerPrefs.Save(); Sound.Click(); }

        void Cursors() { bool free = Menu.Now != Page.None; Cursor.visible = free; Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; }

        void Open(Page p) { if (Menu.Now == p) CloseMenu(); else { Menu.Open(p); Cursors(); } }

        // ---- each frame ----

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (Tour != null) dt = Tour.Step(this, dt); var k = Tour != null ? Tour.Keys : Keys.Read(Menu.Now != Page.None); bool menu = Menu.Now != Page.None;
            Screens(k); Menu.Refresh(); if (menu || Menu.Now != Page.None) { var only = new Keys(); only.Look = Vector2.zero; k = only; }
            bool still = !Company.On && (Menu.Now == Page.Title || Menu.Now == Page.Pause || Menu.Now == Page.Friends || Menu.Now == Page.Settings);
            if (!still) World.Step(dt); int day = Core.Sky.Day(World.Hours); if (Boat != null && Boat.Lies == Berth.Afloat && day != rowsOn && Trip.Doing != Doing.Fighting) { Home(); Hud.Say(Boat.Tube ? "Midnight. You have kicked back to the granite." : "Midnight. You have rowed back to the dock.", Ui.Gold, 6); } if (day != Save.OrderDay && !Company.Away) { Save.DayBegins(day); World.Shoals.Return(Save.Tags, World.Hours); Hud.Say("A new day. The lodge kitchen has new orders.", Ui.Gold); }
            if (Menu.Now == Page.None) Tidings(dt);

            Row(k, dt, still); Walker.Tilt = 3 * Swing.Back; Walker.Deep = Save.Wades; Land.Steady = Save.Owns(Shop.Staff) ? River.WithStaff : River.Steady; Walker.Go(k, dt, Trip.Doing == Doing.Fighting); Kneel(dt); if (Walker.Step > 0) { Sound.Step(Walker.Step); if (Walker.Step == 3 && Walker.Feet.y < -0.15f) Water.Ring(new Vector3(Walker.Feet.x, 0, Walker.Feet.z), 0.5f); } Wild.Show(still ? 0 : dt); if (k.Lamp) { lamp = !lamp; Sky.Lamp(lamp); Sound.Click(); }
            if (k.Pull == false) armed = true; k = AtRest(k); bool spin = Trip.Way == Way.Spin;
            if (k.Wheel != 0 && spin && Trip.Doing != Doing.Fighting) { Save.Winding = Mathf.Clamp(Mathf.Round((Save.Winding + k.Wheel * 0.1f) * 10) / 10, 0.1f, 1); Hud.Now($"Winding speed {Save.Winding * 10:0} of 10", Ui.Paper, 1.2f); Sound.Click(); }
            else if (k.Wheel != 0) { int was = Save.Step; Save.Turn((int)k.Wheel); Hud.Turned(Save); Sound.Notches(Mathf.Max(1, Mathf.Abs(Save.Step - was))); }
            bool ready = Trip.Doing == Doing.Ready && busy <= 0 && Menu.Now == Page.None && !AtOars; threw = false; Prepare(dt); if (ready || Swing.Under) Aim(k, dt, ready); else if (Trip.Doing != Doing.Ready) casting = 0; Throw(dt);
            if ((k.Deeper || k.Shallower) && Trip.Way == Way.Float) { if (Trip.Doing == Doing.Ready) { Save.Rig.Depth = Mathf.Clamp(Mathf.Round((Save.Rig.Depth + (k.Deeper ? 0.05f : -0.05f)) * 20) / 20, 0.3f, 6); Hud.Say($"The hook hangs {Units.Deep(Save.Rig.Depth)} deep", null, 1.5f); Sound.Click(); } else Hud.Say("Bring the rig in to change its depth"); }

            bool out_ = Trip.Doing == Doing.Waiting || Trip.Doing == Doing.Fighting; float wind = Winds(k, out_) ? k.Fast ? 1 : spin && Trip.Doing == Doing.Waiting ? Save.Winding : fast : 0; Rod.Aboard = Aboard ? Rows : null; if (threw) Jolt(-0.10f); Rod.Hold(dt, Walker, Trip, k.Raise && out_, Swing);
            var hands = new Hands { Tip = Rod.InHands ? Arms.Leant(RodView.N(Rod.Tip), RodView.N(Rod.Axis), Rod.Raised) : RodView.N(Rod.Tip), Axis = RodView.N(Rod.Axis), Feet = RodView.N(Rod.Rested ? Rod.Stand : Walker.Feet), Wind = wind, Brake = Save.Slips / Trip.Reel.MaxBrake, Strike = k.RaiseDown && Trip.Doing == Doing.Waiting, Net = k.Net && Trip.Doing == Doing.Fighting, Mend = k.Anchor && Lake.Runs && Trip.Doing == Doing.Waiting }; if (hands.Mend) Jolt(0.05f); if (hands.Strike) { Sound.Strike(); Jolt(0.07f); }
            if (!still) { Trip.Step(dt, hands); Attend(dt); } if (k.BackIn && Trip.Doing == Doing.Waiting) Trip.BackIn(); Listen(); if (shows > 0 && Menu.Now == Page.None && (shows -= dt) <= 0 && Trip.InHand != null) { Menu.Open(Page.Catch); Cursors(); } Feed(k, dt); if (k.Net && Trip.Doing != Doing.Fighting) Company.Net();

            if (Rows != null) { Rows.Sounds(Save.Sounder ? Echoes.Picture : null); Rows.Show(dt, AtOars && Walker.Oars > 0.35f, Water, Sound, Eye, (at, n, v) => Spray(at, n, v)); Rows.Sit(Aboard, Walker.Yaw, Walker.Lean, dt, Eye.transform.position); }
            if (Bank != null) lies.Show(dt, Eye, Sound, Bank.Rod.Kind, bankAt, bankTurn, RodView.U(Bank.Hook), Bank.Dip, Bank.Biting); Rod.Hulls = Company.Boats; Rod.Show(dt, Trip, Eye, wind); Rings(dt); Fish.Show(Trip, Eye.transform.position, dt); Aloft.Step(dt, Menu.Card); Hold(dt); Sky.Show(World, Eye.transform, dt); if (Trip.Way == Way.Float && (Trip.Doing == Doing.Waiting || Trip.Doing == Doing.Fighting)) Water.Float(Trip.Doing == Doing.Fighting ? Rod.Bob : RodView.U(Trip.Float)); Water.Show(dt); Company.Step(dt); Land.Draw(Eye.transform.position, Sky.Night); Hud.Root.gameObject.SetActive((Menu.Now == Page.None || Menu.Now == Page.Catch) && !Wild.Watched); Lesson.Step(dt); Hud.Show(this, dt, Swing.Under ? Swing.Power : casting); Sound.Show(this, Sky, dt, wind);
            if (Trip.Way == Way.Bottom && Trip.Biting && (ringing -= dt) < 0) { ringing = 0.7f; Sound.Bell(Rod.BentTip, 0.8f); }
            if (Trip.Doing == Doing.Waiting && Trip.Quiet > (spin ? 50 : 30)) { quiet -= dt; if (quiet < 0) { quiet = 45; if (Helps.Thoughts.On && !Lesson.On) Hud.Think(Trip.Clue()); } } else quiet = 0;
            storeIn -= dt; if (storeIn < 0) Store();
        }

        bool winds;
        /// <summary>Whether the handle is turned: while the button is held, or, for whoever has chosen it so, from one click until the next.</summary>
        bool Winds(in Keys k, bool out_) { if (!Helps.OneClick.On) return out_ && k.Pull && armed; if (!out_ || Rod.Rested || Menu.Now != Page.None) winds = false; else if (k.PullDown && armed) winds = !winds; return winds; }

        float ringing;
        /// <summary>A bottom rod may stand on a rest while its angler looks around. Whoever is beside it takes it up again with a hand on the reel, or by striking at once.</summary>
        Keys AtRest(Keys k)
        {
            if (Bank != null && (k.Release || k.RaiseDown && Bank.Biting) && Menu.Now == Page.None && Trip.Doing != Doing.Fighting) { if (NearBank) { TakeUp(); if (k.Release) k.RaiseDown = k.Raise = false; k.Release = false; return k; } if (k.Release) { Hud.Say("Your other rod lies on its rest. Go to it to take it up."); return k; } }
            bool waits = Trip.Way == Way.Bottom && Trip.Doing == Doing.Waiting; if (Rod.Rested && !waits) Rod.Take(); if (!waits) return k; if (Rod.Lies && lay && !Aboard) { lay = false; LayDown(); return k; }
            if (k.Release && Aboard && Boat.Tube) { Hud.Say("There is no rest for a rod on the float tube."); return k; }
            if (!Rod.Rested) { if (k.Release && !Aboard && Walker.Feet.y < -0.45f) { Hud.Say("The water is too deep here for the rod rest."); return k; } if (k.Release) { Rod.Put(Walker, RodView.U(Trip.Float)); Sound.Click(); lay = Save.Owns(Shop.Alarms) && !Aboard; if (!lay) Hud.Say("The rod stands on its rest. The bell at its tip rings when a fish takes the bait.", null, 5); } return k; }
            bool wants = k.Release || k.PullDown || k.RaiseDown || k.BackIn; var off = Walker.Feet - Rod.Stand; off.y = 0; if (wants && off.magnitude < 3) { Rod.Take(); Sound.Click(); k.PullDown = false; return k; }
            if (wants) Hud.Say("The rod stands on its rest. Go back to it first."); k.Pull = k.Raise = k.RaiseDown = k.BackIn = false; return k;
        }

        /// <summary>The fishing of a second rod, which lies on the bank with an alarm while its angler fishes on with another, or nothing.</summary>
        public Trip Bank; BankView lies; Vector3 bankAt, bankFeet; Quaternion bankTurn; bool lay;
        public bool NearBank { get { if (Bank == null) return false; var off = Walker.Feet - bankFeet; off.y = 0; return off.magnitude < 3; } }
        /// <summary>For the friends: where the second rod lies.</summary>
        public void Tell(ref Stance to) { if (Bank == null) return; to.Second = true; to.Other = (byte)Array.IndexOf(Shop.Rods, Bank.Rod.Kind); to.Lies = RodView.N(bankAt); to.LiesYaw = bankTurn.eulerAngles.y; to.Out = Bank.Hook; to.Nods = Bank.Dip; to.Calls = Bank.Biting; }

        /// <summary>The rod stays on its rest, and the other one comes into the hands.</summary>
        void LayDown()
        {
            if (!Save.Change()) { Hud.Say("The alarm listens to the rod. With a second rod and reel you could fish on meanwhile.", null, 6); return; }
            Bank = Trip; Bank.Runs = true; bankAt = Rod.RestAt; bankTurn = Rod.RestTurn; bankFeet = Rod.Stand; lies = new BankView(Bank.Rod.Id, Bank.Reel.Id); Trip = new Trip(World, Environment.TickCount & 0xFFF) { Boat = Boat }; Trip.Like(Bank); Trip.Baited = Trip.Filled = false; Tied(); if (Trip.Way == Bank.Way) Trip.LostHook = Trip.LostFloat = true; Rod.Fresh(); casting = 0; armed = false;
            Hud.Say($"The alarm listens to the rod on its rest. The {Trip.Rod.Kind.Name} is in your hands now.", null, 6);
        }

        /// <summary>The second rod is fished on as well, and what happens to it is told.</summary>
        void Attend(float dt)
        {
            if (Bank == null) return; var axis = bankTurn * Vector3.forward; Bank.Step(dt, new Hands { Tip = RodView.N(bankAt + axis * Bank.Rod.Kind.Length), Axis = RodView.N(axis), Feet = RodView.N(bankFeet), Brake = Save.Slips / Bank.Reel.MaxBrake });
            while (Bank.News.Count > 0) { var n = Bank.News.Dequeue(); Tour?.Hear(n); if (n.What == What.Touch) lies.Beep(Sound, 0.45f); else if (n.What == What.Taken) Hud.Now("The alarm calls: a fish has the bait of your other rod", Ui.Gold, 3); else if (n.What == What.BaitGone) Hud.Say("The alarm has gone quiet. The bait of your other rod is gone.", Ui.Gold); }
            if (Bank.Doing != Doing.Waiting) Gather();
        }

        /// <summary>Puts down what is in the hands and takes up the rod from its rest.</summary>
        void TakeUp()
        {
            if (Trip.Doing != Doing.Ready) Trip.BackIn(); Trip.News.Clear(); busy = 0; after = null; busyWith = null; casting = 0; armed = false; Bank.Heed(Trip); Bank.Runs = false; Trip = Bank; Trip.Boat = Boat; Save.Swap(); Tied(); Rod.From(bankAt, bankTurn); Bank = null; lies.Gone(); lies = null; Sound.Click();
        }

        /// <summary>Brings in the rod from the bank, when its angler goes away.</summary>
        void Gather() { lay = false; if (Bank == null) return; if (Bank.Doing != Doing.Ready) Bank.BackIn(); Trip.Heed(Bank); Bank = null; lies.Gone(); lies = null; Hud.Say("You bring in your other rod from its rest."); }

        /* Seconds until the card of a landed fish. Until then the player only sees the fish. */ float shows;
        void Screens(in Keys k)
        {
            if (Menu.Now == Page.Catch) { if (k.Keep) Keep(true); else if (k.Release) Keep(false); else if (k.Closer || k.Escape && Aloft.On) Hang(!Aloft.On); else if (k.Escape && Aloft.Since > 0.7f) Keep(false); return; }
            if (k.Escape) { if (Menu.Now == Page.Title) return; if (Menu.Now != Page.None) CloseMenu(); else Open(Page.Pause); return; }
            if (Menu.Now == Page.Title || Menu.Now == Page.Pause || Menu.Now == Page.Friends || Menu.Now == Page.Settings) return; if (Trip.Doing == Doing.Fighting || shows > 0) return;
            if (k.Tackle) Open(Page.Tackle); else if (k.Journal) Open(Page.Journal); else if (k.Map) Open(Page.Map); else if (k.Use) { if (Menu.Now == Page.Hut) CloseMenu(); else if (Aboard) StepOut(); else if (NearHut) Open(Page.Hut); else if (NearCamp) { Menu.Open(Page.Hut, Menu.Camp); Cursors(); } else if (NearBoat) StepIn(); else if (Boat != null && !Boat.Tube && Boat.Lies == Berth.Moored && Save.MayRow(World.Hours) && Lake.OnDock(Walker.Feet.x, Walker.Feet.z, 1)) Hud.Say($"Your boat lies {(System.Numerics.Vector2.Dot(Boat.At - Lake.DockStart, new System.Numerics.Vector2(Lake.DockDir.Y, -Lake.DockDir.X)) < 0 ? "on the left" : "on the right")} side of the dock. Go up to it and press E."); else Hud.Say((Lake.High ? "The packer's tent stands behind the granite. Go to it to " : "The hut stands behind the dock. Go to its door to ") + (Prices.On ? "sell, buy, mend and rest." : "hand in fish, take tackle, mend and rest.")); } else if (k.Help) Helps.Keys.On = !Helps.Keys.On;
        }

        // ---- the boat ----

        int rowsOn; float rests, noteIn;
        public bool NearBoat => Boat != null && !Aboard && Boat.Reachable(new System.Numerics.Vector2(Walker.Feet.x, Walker.Feet.z));

        /// <summary>Whether E takes the angler out of the boat here and now. It is looked at five times a second.</summary>
        public bool NearLand { get; private set; } float looks;

        /// <summary>Puts the boat of this world into its place at the dock.</summary>
        void Launch()
        {
            if (Echoes == null) Echoes = new EchoView(); Rows?.Gone(); Rows = null; Boat = Lake.Runs ? null : !Lake.High ? new Boat(World, Company.Me) : Save.Owns(Shop.Tube) ? new Boat(World, Company.Me, true) : null; Trip.Boat = Boat; sounder = new Sounder(World); if (Boat != null) Rows = new BoatView(Boat, 1);
        }

        void StepIn()
        {
            if (!Boat.Tube && !Save.MayRow(World.Hours)) { Hud.Say(Save.Open(Standing.ForBoat) ? Prices.On ? $"The boat can be hired for the day at the hut, for {Units.Money(Save.Hire)}." : "Ask for the boat at the hut. You can have it for the day." : $"The lodge lends its boats to {Standing.All[Standing.ForBoat].Called}. See Standing in the journal (J).", null, 5); return; }
            Gather(); if (Rod.Rested) Rod.Take(); if (Trip.Doing != Doing.Ready) Trip.BackIn(); casting = 0; rowsOn = Core.Sky.Day(World.Hours); Boat.Board(); if (Boat.Tube) Boat.Head = Walker.Yaw * Mathf.Deg2Rad; Walker.Sit(Boat); Walker.Oars = 0; rests = 0; if (Boat.Tube) Sound.Splash(Walker.Feet, 0.18f); else Sound.Knock(Walker.Feet, 0.5f); Hud.Say(HowToGo, null, 7);
        }

        const string HowToRow = "W A S D   Row, and Shift to pull hard.     Q   Anchor.     E   Step ashore", HowToKick = "S   Kick back, the faster way.     W   Kick ahead.     A D   Turn.     E   Stand up in shallow water"; string HowToGo => Boat.Tube ? HowToKick : HowToRow;
        void StepOut()
        {
            if (Trip.Doing == Doing.Fighting) return; if (!Boat.Ashore(out var to)) { Hud.Say(Boat.Tube ? "Kick into shallow water to stand up." : Boat.Speed.Length() > 0.8f ? "Let the boat come to rest first." : "Row to the dock or into shallow water to step out."); return; }
            if (Boat.Anchor != Core.Anchor.Up) { Hud.Say("Haul up the anchor first (Q)."); return; } if (Rod.Rested) Rod.Take(); if (Trip.Doing != Doing.Ready) Trip.BackIn(); casting = 0; Boat.Leave(); Walker.Rise(to.X, to.Y); Walker.Oars = 0; Hud.Unsay(HowToGo); Sound.Step(Lake.OnDock(to.X, to.Y) ? 2 : 3);
        }

        /// <summary>Brings the angler and the boat back to the dock, from wherever they are.</summary>
        public void Home()
        {
            if (Boat == null) return; if (Rod.Rested) Rod.Take(); if (Trip.Doing != Doing.Ready && Trip.Doing != Doing.Landed) Trip.BackIn(); casting = 0; Boat.Moor(); var d = Lake.DockStart + Lake.DockDir * (System.Numerics.Vector2.Dot(Boat.At - Lake.DockStart, Lake.DockDir) + 1); Walker.Put(d.X, d.Y, Mathf.Atan2(Lake.DockDir.X, Lake.DockDir.Y) * Mathf.Rad2Deg); Walker.Oars = 0;
        }

        void Jolt(float how) { if (!Aboard) return; var w = Eye.transform.forward; var way = new System.Numerics.Vector2(w.x, w.z); Boat.Jolt(System.Numerics.Vector2.Dot(way, Boat.Right) * how * -2, System.Numerics.Vector2.Dot(way, Boat.Bow) * how * -0.7f); }

        /// <summary>The oars, the anchor, the wind and the waves.</summary>
        void Row(in Keys k, float dt, bool still)
        {
            if (Boat == null) { NearLand = false; return; } if ((looks -= dt) <= 0) { looks = 0.2f; NearLand = Aboard && Trip.Doing != Doing.Fighting && Boat.Anchor == Core.Anchor.Up && Boat.Ashore(out _); } if (Boat.Number != Company.Me) { Boat.Number = Company.Me; if (Boat.Lies == Berth.Moored) Boat.Moor(); } var sea = new Swell(World.Weather, Sky.Seconds + (still ? 0 : dt)); if (still) { Boat.Rock(dt, sea); return; } var row = new Row();
            if (Aboard && Boat.Tube) row = new Row { Ahead = k.Move.y * (Trip.Doing == Doing.Fighting ? 0.6f : 1), Turn = k.Move.x, Hard = k.Run && Trip.Doing != Doing.Fighting, Aside = Mathf.DeltaAngle(Boat.Head * Mathf.Rad2Deg, Walker.Yaw) * Mathf.Deg2Rad };
            else if (Aboard)
            {
                bool wants = k.Move.sqrMagnitude > 0.01f, free = Trip.Doing == Doing.Ready && busy <= 0; if (wants && Trip.Doing == Doing.Waiting) Nag("Bring the line in before you take the oars."); rests = wants && free ? 4 : k.Pull || k.Raise || !free ? 0 : rests - dt; Walker.Oars = Mathf.MoveTowards(Walker.Oars, rests > 0 ? 1 : 0, dt / 0.95f);
                if (Walker.Oars >= 1 && wants) { row = new Row { Ahead = k.Move.y, Turn = k.Move.x, Hard = k.Run }; if (Boat.Anchor == Core.Anchor.Down) Nag("The anchor holds the boat. Q hauls it up."); } if (k.Anchor) { bool down = Boat.Anchor == Core.Anchor.Up; Boat.Weigh(); Hud.Say(down ? "The anchor goes down." : Boat.Anchor == Core.Anchor.Rising ? "Hauling up the anchor." : "The anchor goes down again.", null, 2); }
            }
            Boat.Others.Clear(); foreach (var o in Company.Boats) if (o != Boat) Boat.Others.Add(new System.Numerics.Vector3(o.At.X, o.At.Y, o.Head)); var was = Boat.Anchor; Boat.Step(dt, sea, row, Trip.Haul); if (!Aboard) return; var at = RodView.U(Boat.Out(Boat.Cleat)); at.y = 0;
            if (Boat.Plunged) { Water.Ring(at, 1.1f); Spray(at, 26, 1.7f); Sound.Splash(at, 0.42f); } if (Boat.Touched) Hud.Say($"The anchor lies on the bed, {Units.Deep(Lake.Depth(Boat.AnchorAt.X, Boat.AnchorAt.Z))} down.", null, 3); if (was == Core.Anchor.Sinking && Boat.Anchor == Core.Anchor.Down && !Boat.Bites) Hud.Say($"Too deep here. The anchor hangs on {Units.Deep(Boat.RopeLong)} of rope and holds nothing.", Ui.Gold, 5);
            if (was == Core.Anchor.Rising && Boat.Anchor == Core.Anchor.Up) { Water.Ring(at, 0.8f); Spray(at, 14, 1); Sound.Knock(at, 0.4f); Hud.Say("The anchor is up.", null, 2); } noteIn -= dt; if (Boat.Drags && noteIn < 0) { noteIn = 20; Hud.Say("The anchor drags over the bed.", Ui.Gold); }
            if (Boat.Bumped > 0.12f && !Boat.Tube) Sound.Knock(Eye.transform.position + new Vector3(Boat.Speed.X, -0.6f, Boat.Speed.Y).normalized, 0.25f + 0.6f * Boat.Bumped); if (Save.Sounder && !Boat.Tube && sounder.Step(dt, Boat)) Echoes.Add(sounder.Last); Ping = sounder.Last;
        }
        /// <summary>The last echo of the sounder.</summary>
        public Sounder.Echo Ping { get; private set; }

        /// <summary>Puts on a new hook, float or bait when the old one is gone.</summary>
        void Prepare(float dt)
        {
            if (busy > 0) { busy -= dt; if (busy <= 0) { after?.Invoke(); after = null; busyWith = null; } return; }
            if (Trip.Doing != Doing.Ready || Menu.Now != Page.None || AtOars) return; var rig = Save.Rig; string bait = "bait_" + (Bait)rig.Bait; void Do(string what, float seconds, Action then) { busy = seconds; busyWith = what; after = then; Hud.Say(what, Ui.Quiet, seconds); }
            if (Save.Rods[Save.Rod].Broken || Save.Reels[Save.Reel].Broken) { Nag("The rod or reel is broken. Change it (T), or have it mended at the hut (E)."); return; }
            if (Trip.Way == Way.Spin)
            {
                if (!Trip.LostHook) return; if (Save.Has(rig.LureId) < 1 || Save.Has(rig.LeaderId) < 1) { Nag("No more lures or leaders of this kind. Choose others (T), or fetch some at the hut."); return; }
                Do("Tying on a new leader and lure", 3, () => { if (Save.Has(rig.LureId) > 0 && Save.Use(rig.LeaderId)) { Save.Use(rig.LureId); Trip.LostHook = false; } }); return;
            }
            bool low = Trip.Way == Way.Bottom; if (Trip.LostFloat && low) { if (Save.Has(rig.SinkerId) < 1) { Nag("No more weights of this kind. Choose another (T), or fetch some at the hut."); return; } Do("Tying on a new weight", 2.2f, () => { if (Save.Use(rig.SinkerId)) Trip.LostFloat = false; }); return; }
            if (Trip.LostFloat) { if (Save.Has(rig.FloatId) < 1) { Nag("No more floats of this kind. Choose another (T), or fetch some at the hut."); return; } Do("Fitting a new float", 2.2f, () => { if (Save.Use(rig.FloatId)) Trip.LostFloat = false; }); return; }
            if (Trip.LostHook) { if (Save.Has(rig.HookId) < 1 || Save.Has(rig.LeaderId) < 1) { Nag("No more hooks or leaders of this kind. Choose others (T), or fetch some at the hut."); return; } Do("Tying on a new leader and hook", 3, () => { if (Save.Has(rig.HookId) > 0 && Save.Use(rig.LeaderId)) { Save.Use(rig.HookId); Trip.LostHook = false; } }); return; }
            if (!Trip.Baited) { if (Save.Has(bait) < 1) { Nag("The bait tin is empty. Choose another bait (T), or fetch some at the hut."); return; } if (casting <= 0) Do("Baiting the hook", 1.3f, () => { if (Save.Use(bait)) Trip.Baited = true; }); return; }
            if (low && rig.Sinker.Feeds && !Trip.Filled && casting <= 0 && (Save.Packed > 0 || Save.Has("feed") > 0)) Do("Filling the feeder", 0.9f, () => Trip.Filled = Save.Pack());
        }

        float nagIn; void Nag(string s) { nagIn -= Time.deltaTime; if (nagIn > 0) return; nagIn = 9; Hud.Say(s, Ui.Gold, 5); }
        bool CanCast => (Trip.Way == Way.Spin || Trip.Baited) && !Trip.LostHook && !Trip.LostFloat && !Save.Rods[Save.Rod].Broken && !Save.Reels[Save.Reel].Broken;

        public readonly Swing Swing = new Swing();
        void Aim(in Keys k, float dt, bool ready)
        {
            if (!ready) { Swing.Drop(); casting = 0; return; } if (Swing.Under) return;
            if (k.Pull && armed && CanCast) casting = k.Fast ? 1 : Mathf.Min(1, casting + dt / 1.25f); else if (casting > 0) { Swing.Let(casting); casting = 0; armed = false; }
        }
        /// <summary>The swing goes on, and in the middle of its stroke the line leaves, from where the tip is then.</summary>
        void Throw(float dt)
        {
            if (Swing.Step(dt, casting))
            {
                var way = Eye.transform.forward; way.y = 0; var stands = Walker.Feet + way.normalized * 1.6f; Trip.Cast(RodView.N(Rod.BentTip), new System.Numerics.Vector2(way.x, way.z), Swing.Power, new System.Numerics.Vector2(stands.x, stands.z)); casting = 0; threw = true; Sound.Whip();
            }
        }

        void Listen()
        {
            while (Trip.News.Count > 0)
            {
                var n = Trip.News.Dequeue(); var at = RodView.U(n.At); Tour?.Hear(n);
                switch (n.What)
                {
                    case What.Splash: Water.Ring(at, 0.7f); Spray(at, 10, 0.9f); Sound.Splash(at, 0.12f + n.Size * 0.25f); break;
                    case What.Touch: if (Trip.Way == Way.Float) Water.Ring(at, 0.16f + 0.1f * Mathf.Min(1, n.Size)); else Sound.Bell(Rod.BentTip, 0.12f + 0.2f * Mathf.Min(1, n.Size)); break;
                    case What.Turned: if (Helps.Thoughts.On) Hud.Think("Something followed the lure, and turned away.", 3); break; case What.Weed: Hud.Say(n.Text, Ui.Gold); break;
                    case What.Taken: if (Trip.Way == Way.Float || Trip.Way == Way.Spin && Trip.Down < 0.4f) { Water.Ring(at, 0.3f + 0.3f * Mathf.Min(1, n.Size)); Sound.Plop(at, 0.5f); } ringing = 0; if (Helps.Call.On) Hud.Now("Bite! Right button to strike", Ui.Gold, 1.6f); break;
                    case What.BackIn: armed = false; break;
                    case What.Hooked: Save.Felt(World, Trip.From, Trip.Offer); Water.Ring(at, 1); Spray(new Vector3(at.x, 0, at.z), 8, 1); { float most = Shop.Holds(Trip.Rod, Trip.Reel, Save.Rig.Leader, Trip.Barb); if (n.Size > most) Hud.Say(Helps.Words.On ? "Something heavy. Let it run, and turn its head to the side" : "Something heavy", Ui.Gold, 5); else Hud.Say("Hooked", Ui.Good, 1.5f); } break;
                    case What.Jump: Water.Ring(at, 1.4f); Spray(new Vector3(at.x, 0, at.z), 40, 2.4f); Sound.Splash(at, 0.5f + n.Size * 0.3f); break;
                    case What.Broke: Sound.Snap(); Hud.Say(n.Text, Ui.Bad, 6); Water.Ring(at, 1); GotAway(); Store(); break;
                    case What.Lost: Hud.Say(n.Text, Ui.Bad, 6); Water.Ring(at, 0.8f); GotAway(); break;
                    case What.Missed: case What.Scared: case What.OnLand: Hud.Say(n.Text); break;
                    case What.Landed: Hud.Now("", Ui.Paper, 0); Sound.Splash(at, 0.4f); Spray(new Vector3(at.x, Mathf.Max(0, at.y), at.z), 26, 1.6f); Record = Save.Note(Trip.InHand); Read = Save.Landed(Trip.InHand, World, Trip.From); Company.Landed(Trip.InHand); if (Tour == null || !Tour.Plays) shows = 1; else Tour.Caught(this); break;
                    case What.Feed: Water.Ring(at, 0.9f); Spray(at, 16, 1.2f); Sound.Splash(at, 0.3f); break;
                    default: if (!string.IsNullOrEmpty(n.Text)) Hud.Say(n.Text); break;
                }
            }
        }

        /// <summary>What there is to learn from a fish that got away.</summary>
        void GotAway() { if (Helps.Losses.On) Hud.Loss.Show(Trip.LastLoss); if (Trip.From != null && Trip.From.Old) Hud.Say($"That was {Trip.From.Called}. What you know of it is in the journal (J).", Ui.Gold, 7); }

        public void Keep(bool keep)
        {
            var c = Trip.InHand; if (c == null) return; if (keep && Species.Find(c.Kind).Back) keep = false; if (keep) { if (Save.Net.Count >= Save.NetHolds) { Hud.Say(Prices.On ? "The keepnet is full. Sell at the hut, or release this one." : "The keepnet is full. Hand the fish in at the hut, or release this one.", Ui.Gold); return; } Save.Keep(c, World, Trip.From); Sound.Splash(Walker.Feet + Vector3.up, 0.2f); } else { float pay = Save.Release(c, World, Trip.From); Sound.Splash(Walker.Feet + Walker.Eye.transform.forward, 0.35f); if (Save.Marks(c)) { Sound.Coin(); Hud.Say(Prices.On ? $"Marked and let go. The lodge pays {Units.Money(pay)} for it." : "Marked and let go. You may meet it again.", Ui.Good); } }
            Drop(); Trip.BackIn(); Menu.Close(); armed = false; Cursors(); Store();
        }

        /// <summary>How far the angler has knelt down to a fish that is too heavy to lift, from 0 to 1.</summary>
        public float Kneels { get; private set; } (Vector3 at, Quaternion turn) knee; const float Bent = 50; float stirs;
        /// <summary>For the friends: where the knees are, which way the angler looks, and where the fish lies.</summary>
        public (Vector3 Feet, float Yaw, Vector3 Fish) KneelsAt { get { var level = Quaternion.Euler(0, knee.turn.eulerAngles.y, 0) * Vector3.forward; var feet = knee.at - level * 0.12f; feet.y = Landscape.Floor(feet.x, feet.z); return (feet, knee.turn.eulerAngles.y, Trip.InHand == null ? feet : knee.at + knee.turn * RodView.U(Arms.Shown(Trip.InHand.Length / 100).at - Arms.Eyes)); } }
        /// <summary>A great fish stays in the water. The angler goes down on the knees at the nearest shallow place and bends over it.</summary>
        void Kneel(float dt)
        {
            var c = Trip.InHand; bool down = c != null && Arms.Lies(Species.Find(c.Kind), c.Weight); if (down && Kneels <= 0) Shallow(Arms.Shown(c.Length / 100).at - Arms.Eyes, c.Length / 100);
            Kneels = Mathf.MoveTowards(Kneels, down ? 1 : 0, dt / 0.7f); if (Kneels <= 0) return; float s = Mathf.SmoothStep(0, 1, Kneels); var e = Eye.transform; e.SetPositionAndRotation(Vector3.Lerp(e.position, knee.at, s), Quaternion.Slerp(e.rotation, knee.turn, s));
            if (down && (stirs -= dt) < 0) { stirs = UnityEngine.Random.Range(1.2f, 3.5f); var side = knee.turn * Vector3.right; var tail = knee.at + knee.turn * RodView.U(Arms.Shown(c.Length / 100).at - Arms.Eyes) + side * (0.42f * c.Length / 100); tail.y = 0; Water.Ring(tail, UnityEngine.Random.Range(0.25f, 0.6f)); }
        }
        /// <summary>Finds the nearest place where such a fish floats, rather ahead than behind, and from where it is looked down upon. No stone stands up there through the fish or the arms, if there is such a place.</summary>
        void Shallow(System.Numerics.Vector3 held, float size)
        {
            float best = 99, yaw = Walker.Yaw; var place = Walker.Feet; var hard = Land.Hard(place, 17); hard.RemoveAll(b => b.max.y < -0.12f); foreach (float turn in new[] { 0f, 20, -20, 45, -45, 75, -75, 110, -110, 150, -150, 180 })
                for (float d = 0.7f; d < 16; d += 0.25f) { var way = Quaternion.Euler(0, Walker.Yaw + turn, 0) * Vector3.forward; var p = Walker.Feet + way * d; float deep = Lake.Depth(p.x, p.z); if (deep < 0.24f || deep > 1.4f) continue; float cost = d + Mathf.Abs(turn) * 0.02f, juts = 0; if (cost >= best) break; var back = Quaternion.Euler(0, -Walker.Yaw - turn, 0); foreach (var b in hard) { var l = back * (b.center - p); float r = 0.8f * Mathf.Max(b.extents.x, b.extents.z); if (Mathf.Abs(l.x) < 0.55f * size + r && l.z > -0.75f - r && l.z < 0.25f + r) juts = Mathf.Max(juts, b.max.y + 0.12f); } if ((cost += juts > 0 ? 8 + 10 * juts : 0) < best) { best = cost; yaw = Walker.Yaw + turn; place = p; } if (juts == 0) break; }
            var look = Quaternion.Euler(Bent, yaw, 0); var off = look * RodView.U(held); knee = (new Vector3(place.x, -0.03f, place.z) - off, look); var level = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var under = knee.at - level * 0.2f; float floor = Mathf.Max(0, Lake.Ground(under.x, under.z)) + 0.45f; if (knee.at.y < floor) knee.at.y = floor;
        }

        /// <summary>The fish that was landed, held before the eyes.</summary>
        void Hold(float dt)
        {
            if (Trip.InHand == null) return; var c = Trip.InHand; var e = Eye.transform; float m = c.Length / 100, t = Time.time, plump = Mathf.Sqrt(Species.Plump(c.Weight)); if (Tour == null && !Rod.Knows(c.Kind, m, plump)) return; var hold = Rod.Cradle(c.Kind, m, plump); if (heldFor != c) { Drop(); heldFor = c; held = new FishBody(c.Kind, c.Weight); held.Fold(hold.Fold); held.Thing.layer = WaterView.HandLayer; }
            var (at0, ahead0, back0) = Arms.Shown(m); var sway = Quaternion.AngleAxis(3 * Mathf.Sin(t * 0.5f), Vector3.up); var at = e.position + e.rotation * (RodView.U(at0 - Arms.Eyes) + new Vector3(0.002f * Mathf.Sin(t * 0.7f), 0.003f * Mathf.Sin(t * 1.2f), 0)); at -= e.up * (0.75f * (0.4f + m) * Mathf.SmoothStep(0, 1, Aloft.Open)); var ahead = sway * (e.rotation * RodView.U(ahead0)); var back = sway * (Quaternion.Euler(0, e.eulerAngles.y, 0) * RodView.U(back0));
            // It lies still where it is while the angler comes down to it, and only then the hands take it.
            if (Kneels > 0 && Arms.Lies(Species.Find(c.Kind), c.Weight)) { at = knee.at + knee.turn * (RodView.U(at0 - Arms.Eyes) + new Vector3(0.004f * Mathf.Sin(t * 0.5f), 0, 0)) + Vector3.up * (0.006f * Mathf.Sin(t * 1.1f) - 0.75f * (0.4f + m) * Mathf.SmoothStep(0, 1, Aloft.Open)); ahead = knee.turn * RodView.U(ahead0); back = knee.turn * RodView.U(back0); if (Kneels < 0.9f) { held.Lie(at, Quaternion.LookRotation(ahead, back), m, t, hold.Still); return; } Rod.Stoop(e); }
            held.Lie(at, Quaternion.LookRotation(ahead, back), m, t, hold.Still); Rod.Present(c.Kind, at, ahead, back, m, plump);
        }

        /// <summary>The fish in the hands, hanging in mid-air to be looked at from all sides.</summary>
        public Aloft Aloft { get; private set; }
        public void Hang(bool closer) { if (Trip.InHand == null || Menu.Now != Page.Catch) return; Aloft.Look(closer); Menu.Open(Page.Catch); }

        void Drop() { Aloft?.Gone(); if (held != null) { held.Gone(); Destroy(held.Thing); } held = null; heldFor = null; }

        public float RollIn = 12; float breaks, big; Vector3 rolls;
        /// <summary>At its hour an old fish rolls at the surface now and then. That can be heard and seen from far along the shore.</summary>
        void Roll(float dt)
        {
            if (breaks > 0 && (breaks -= dt) <= 0) { Water.Ring(rolls, 0.9f + big); Spray(rolls, (int)(40 + 55 * big), 1.4f + 0.8f * big, 1.2f * Mathf.Max(1, Vector3.Distance(rolls, Walker.Feet) / 24)); Sound.Splash(rolls, 0.25f + 0.4f * big); }
            if ((RollIn -= dt) > 0) return; RollIn = UnityEngine.Random.Range(25f, 55f); var near = World.Shoals.All.FindAll(s => s.Old && s.Fish.Count > 0 && s.Alarm < 0.3f && Core.Shoals.Willing(s, World.Hours, World.Weather) > 0.35f && Vector3.Distance(new Vector3(s.At.X, 0, s.At.Y), Walker.Feet) < 95); if (near.Count == 0) return;
            var f = near[UnityEngine.Random.Range(0, near.Count)]; rolls = new Vector3(f.At.X + UnityEngine.Random.Range(-0.6f, 0.6f), 0, f.At.Y + UnityEngine.Random.Range(-0.6f, 0.6f)); big = Mathf.Clamp(0.5f + 0.12f * f.Fish[0], 0.5f, 1.6f); breaks = 0.5f; Fish.Roll(f, rolls); Seen(f, rolls);
            if (Tour != null) Debug.Log($"TOUR rolls {f.Kind.Id} {f.Fish[0]:0.0} kg, {Vector3.Distance(rolls, Walker.Feet):0} m away, next in {RollIn:0} s");
        }

        /// <summary>Whoever looks that way learns the place and the hour of an old fish.</summary>
        void Seen(Shoal f, Vector3 at)
        {
            var way = at - Walker.Feet; way.y = 0; var look = Eye.transform.forward; look.y = 0; if (Vector3.Angle(look, way) > 48) return; bool known = Save.Tales.Exists(t => t.Lake == World.Seed && t.Number == f.Number && t.Life == f.Life); bool place = Save.Learn(World, f, Clue.Place), hour = Save.Learn(World, f, Clue.Hour); if (place || hour) Hud.Say(known ? $"That must be {f.Called}! Its place is in the journal now (J)." : $"A very large {f.Kind.Name.ToLowerInvariant()} rolls there. Noted in the journal (J).", Ui.Gold, 6);
        }

        float splashIn = 1;
        /// <summary>The last metres. A fish that is led along the surface draws a wake behind it, and close to the angler it rolls and beats the water, the more often the stronger it still is.</summary>
        void Near(float dt)
        {
            if (Trip.Doing != Doing.Fighting) { splashIn = 1; return; } var f = Trip.Fight; if (f.Airborne) return; var at = RodView.U(f.At); float deep = -at.y, swims = new Vector2(f.Speed.X, f.Speed.Z).magnitude, big = Mathf.Clamp(Mathf.Sqrt(f.Weight / 4), 0.15f, 1.3f); at.y = 0;
            Water.Wake(at, Mathf.InverseLerp(0.55f, 0.15f, deep) * Mathf.Clamp01(swims / 0.6f) * Mathf.Min(1.6f, 0.5f + big), 3); if (deep > 0.75f || new Vector2(at.x - Walker.Feet.x, at.z - Walker.Feet.z).magnitude > 8) return;
            if ((splashIn -= dt * (0.6f + Mathf.Clamp01(2 * f.Strength))) > 0) return; splashIn = UnityEngine.Random.Range(0.8f, 2);
            if (UnityEngine.Random.value < 0.5f) { Fish.Turn(); Water.Ring(at, 0.35f + 0.6f * big); Spray(at, Mathf.RoundToInt(5 + 14 * big), 0.6f + 0.6f * big); Sound.Splash(at, 0.06f + 0.24f * big); }
            else { Water.Ring(at, 0.4f + 0.8f * big); Spray(at, Mathf.RoundToInt(6 + 30 * big), 0.8f + 1.1f * big, 0.8f + 0.5f * big); Sound.Splash(at, 0.08f + 0.42f * big); }
        }

        float wake;
        void Rings(float dt)
        {
            Roll(dt); Near(dt); if (Trip.Way == Way.Spin && Trip.Doing == Doing.Waiting && Trip.Down < 0.14f && Trip.Speed > 0.25f && (wake -= dt * Trip.Speed) < 0) { wake = 0.35f; var top = RodView.U(Trip.Float); Water.Ring(top, 0.14f + 0.16f * Mathf.Min(1.5f, Trip.Speed)); if (Trip.Speed > 0.9f && Trip.Rig.Lure.Kind == Bait.Popper) { Sound.Plop(top, 0.5f); Spray(top, 6, 0.9f); } }
            ringIn -= dt; if (ringIn > 0) return; if (Trip.Doing == Doing.Fighting && Rod.InWater) { ringIn = 0.35f; Water.Ring(Rod.Entry, 0.18f + 0.25f * Mathf.Clamp01(Trip.Fight.Pull / 12)); }
            else if (UnityEngine.Random.value < (rise != null && rise.Up ? 1 : 0.1f + World.Weather.Rain * 6))
            {
                // Now and then a fish rises, where there are any.
                ringIn = World.Weather.Rain > 0.05f ? 0.06f : 0.6f; if (World.Weather.Rain > 0.05f) { var off = UnityEngine.Random.insideUnitCircle * 14; var e = Eye.transform.position + Vector3.Scale(Eye.transform.forward, new Vector3(1, 0, 1)) * 12; Water.Ring(new Vector3(e.x + off.x, 0, e.z + off.y), 0.12f); return; }
                var s = World.Shoals.All[UnityEngine.Random.Range(0, World.Shoals.All.Count)];
                // When the fish come up for flies, rings open all over the water: small fish everywhere, and the shoals that are near.
                if (rise != null && rise.Up)
                {
                    ringIn = UnityEngine.Random.Range(0.15f, 0.4f); var f = Eye.transform.forward; f.y = 0; var up = Walker.Feet + Quaternion.Euler(0, UnityEngine.Random.Range(-50f, 50f), 0) * f.normalized * UnityEngine.Random.Range(6f, 30f);
                    if (UnityEngine.Random.value < 0.4f) up = new Vector3(s.At.X + UnityEngine.Random.Range(-3f, 3f), 0, s.At.Y + UnityEngine.Random.Range(-3f, 3f)); up.y = 0;
                    if (Lake.Depth(up.x, up.z) > 0.4f && !Lake.OnDock(up.x, up.z, 0.3f)) { Water.Ring(up, UnityEngine.Random.Range(0.6f, 1.6f)); if (UnityEngine.Random.value < 0.35f) Sound.Plop(up, 0.3f); }
                    return;
                }
                if (s.Depth < 1 && s.Keen > 0.25f && s.Fish.Count > 0) { var at = new Vector3(s.At.X + UnityEngine.Random.Range(-1f, 1f), 0, s.At.Y + UnityEngine.Random.Range(-1f, 1f)); Water.Ring(at, 0.45f); Sound.Plop(at, 0.4f); }
            }
            else ringIn = 0.3f;
        }

        void Feed(in Keys k, float dt)
        {
            feedIn -= dt; if (k.Feed && feedIn <= 0)
            {
                if (!Save.Use("feed")) { Hud.Say("No groundbait left. There is more at the hut."); return; } var e = Eye.transform; float flat = Mathf.Max(0.12f, -e.forward.y), far = Mathf.Clamp((e.position.y) / flat, 4, 22); var way = Vector3.Scale(e.forward, new Vector3(1, 0, 1)).normalized; if (Trip.Doing == Doing.Waiting) { var f = RodView.U(Trip.Float) - Walker.Feet; f.y = 0; if (Vector3.Angle(f, way) < 12) far = Mathf.Min(24, f.magnitude); }
                ballFrom = e.position + e.right * 0.25f; ballTo = Walker.Feet + way * far; ballTo.y = 0; ballAt = 0; ball.SetActive(true); feedIn = 2; Sound.Whip();
            }
            if (ballAt < 0) return; ballAt += dt / 0.9f; ball.transform.position = Vector3.Lerp(ballFrom, ballTo, ballAt) + Vector3.up * (4 * ballAt * (1 - ballAt) * 2.2f); if (ballAt < 1) return; ballAt = -1; ball.SetActive(false);
            if (Lake.Depth(ballTo.x, ballTo.z) < 0.2f) { Sound.Thud(ballTo); Hud.Say("The groundbait fell on land."); } else Trip.ThrowFeed(new System.Numerics.Vector2(ballTo.x, ballTo.z));
        }

        void Drops()
        {
            var g = new GameObject("spray"); drops = g.AddComponent<ParticleSystem>(); drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = drops.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.75f); m.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.03f); m.gravityModifier = 1; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 700; m.startColor = new Color(1, 1, 1, 0.7f); var e = drops.emission; e.enabled = false;
            var s = drops.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 24; s.radius = 0.05f; g.transform.rotation = Quaternion.LookRotation(Vector3.up); var l = g.GetComponent<ParticleSystemRenderer>(); l.sharedMaterial = Art.Line(new Color(0.9f, 0.94f, 0.96f, 0.95f)); l.sharedMaterial.SetFloat("_Soft", 1); l.renderMode = ParticleSystemRenderMode.Stretch; l.velocityScale = 0.02f; l.lengthScale = 1; l.maxParticleSize = 0.03f; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Spray(Vector3 at, int n, float speed, float large = 1) { drops.transform.position = at; var m = drops.main; m.startSize = new ParticleSystem.MinMaxCurve(0.008f * large, 0.03f * large); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed * 1.5f); drops.Emit(n); }

        /// <summary>Something heavy falls into the water: a crown of drops, and white water in the middle of it.</summary>
        public void Plunge(Vector3 at, float large)
        {
            Spray(at, 170, 2.6f, large); Spray(at, 60, 4.4f, large * 0.8f); for (int i = 0; i < 90; i++) { var off = UnityEngine.Random.insideUnitCircle; drops.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(off.x, 0.05f, off.y) * 0.45f, velocity = new Vector3(off.x * 1.5f, UnityEngine.Random.Range(1.2f, 4.2f) * (1.2f - off.magnitude), off.y * 1.5f), startSize = UnityEngine.Random.Range(0.07f, 0.24f), startLifetime = UnityEngine.Random.Range(0.35f, 0.85f), startColor = new Color(1, 1, 1, UnityEngine.Random.Range(0.05f, 0.20f)) }, 1); }
        }

        /// <summary>A picture of one kind of fish for the journal, taken by a small camera high above the lake. The small ones, for lists, are kept, so that several can stand on one page.</summary>
        public Texture Portrait(string kind, bool small = false)
        {
            int w = small ? 352 : 1320, h = small ? 120 : 450; if (small) { if (smalls.TryGetValue(kind, out var had)) return had; smalls[kind] = new Texture2D(w, h, TextureFormat.RGBA32, true); } else { if (portrait == null) portrait = new Texture2D(w, h, TextureFormat.RGBA32, true); if (portraitOf == kind) return portrait; portraitOf = kind; }
            var picture = small ? smalls[kind] : portrait; var drawn = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); var body = Landscape.Still("model", FishMaker.Shape(kind), new Material(FishMaker.Skin(kind)), null, false); var at = new Vector3(0, 900, 0); body.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.left)); body.layer = 31;
            var c = new GameObject("portrait").AddComponent<Camera>(); c.enabled = false; c.cullingMask = 1 << 31; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.10f, 0.13f, 0.135f); c.fieldOfView = 17; c.nearClipPlane = 0.1f; c.farClipPlane = 20; c.targetTexture = drawn; var size = FishMaker.Shape(kind).bounds; float back = Mathf.Max(1.32f, size.size.y * 1.12f / 0.299f); c.transform.SetPositionAndRotation(at + new Vector3(0, size.center.y + back * 0.035f, -back), Quaternion.Euler(2, 0, 0)); c.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            // Steady studio light, whatever the hour is outside.
            var names = new[] { "_Zenith", "_Horizon", "_GroundLight", "_Air", "_LampLight" }; var old = new Vector4[names.Length]; for (int i = 0; i < names.Length; i++) old[i] = Shader.GetGlobalVector(names[i]); Shader.SetGlobalVector("_Zenith", new Vector4(1.1f, 1.12f, 1.15f)); Shader.SetGlobalVector("_Horizon", new Vector4(0.75f, 0.75f, 0.73f)); Shader.SetGlobalVector("_GroundLight", new Vector4(0.35f, 0.34f, 0.32f)); Shader.SetGlobalVector("_Air", Vector4.zero); Shader.SetGlobalVector("_LampLight", Vector4.zero); var sun = RenderSettings.sun; bool lit = sun.enabled; sun.enabled = false;
            c.Render(); sun.enabled = lit; for (int i = 0; i < names.Length; i++) Shader.SetGlobalVector(names[i], old[i]);
            // Copied before the camera goes: with it goes what it has drawn, and the journal showed a black field.
            var was = RenderTexture.active; RenderTexture.active = drawn; picture.ReadPixels(new Rect(0, 0, w, h), 0, 0); picture.Apply(true); RenderTexture.active = was; c.targetTexture = null; RenderTexture.ReleaseTemporary(drawn); DestroyImmediate(c.gameObject); DestroyImmediate(body); return picture;
        }
        readonly Dictionary<string, Texture2D> smalls = new Dictionary<string, Texture2D>();
    }
}
