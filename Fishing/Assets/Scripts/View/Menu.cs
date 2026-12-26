using System;
using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    public enum Page { None, Title, Pause, Tackle, Hut, Journal, Map, Catch, Friends, Settings }

    /// <summary>The screens that stop the fishing: tackle box, hut, journal, map, the fish in the hand and the settings.</summary>
    public sealed partial class Menu
    {
        readonly Game g; readonly RectTransform root; RectTransform box; public Page Now; int tab; string pick = "rod"; string note = "";
        static readonly Vector2 tl = new Vector2(0, 1), tr = new Vector2(1, 1), mid = new Vector2(0.5f, 0.5f), low = new Vector2(0.5f, 0), br = new Vector2(1, 0), bl = new Vector2(0, 0), rm = new Vector2(1, 0.5f);
        Save S => g.Save;

        public Menu(Game game) { g = game; root = Ui.Screen("menu", 5); }

        public void Open(Page p, int at = 0) { Now = p; tab = at; note = ""; if (p == Page.Journal) { book = at / 100; page = tab = at % 100; } Draw(); g.Sound.Click(); }
        public void Close() { Now = Page.None; Ui.Clear(root); }

        Transform Sheet(float w, float h, string title, string under = null)
        {
            var veil = Ui.Panel(root, mid, 0, 0, 6000, 3000, Ui.Veil, false); veil.raycastTarget = true; box = Ui.Panel(root, mid, 0, 0, w, h, Ui.Dark).rectTransform;
            Ui.Label(box, tl, 44, -32, w - 300, 50, title, 38, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); if (under != null) Ui.Label(box, tl, 45, -80, w - 90, 30, under, 21, Ui.Quiet); return box;
        }

        void Shut() => Ui.Press(box, tr, -32, -32, 120, 42, "Close", () => g.CloseMenu());

        void Draw()
        {
            Ui.Clear(root);
            switch (Now) { case Page.Title: Title(false); break; case Page.Pause: Title(true); break; case Page.Tackle: Tackle(); break; case Page.Hut: Hut(); break; case Page.Journal: Journal(); break; case Page.Map: Map(); break; case Page.Catch: InHand(); break; case Page.Friends: Friends(); break; case Page.Settings: Settings(); break; }
        }

        /// <summary>The page from which the settings were opened.</summary>
        public Page Before { get; private set; } = Page.Title;

        void Title(bool pause)
        {
            var veil = Ui.Panel(root, mid, 0, 0, 6000, 3000, new Color(0, 0, 0, pause ? 0.45f : 0.18f), false); veil.raycastTarget = true; box = Ui.Panel(root, new Vector2(0, 0.5f), 110, 0, 620, 880, Ui.Dark).rectTransform; Before = Now;
            Ui.Label(box, tl, 44, -40, 540, 60, Lake.Name, 48, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(box, tl, 46, -104, 540, 30, pause ? $"Day {Sky.Day(g.World.Hours) + 1}, {Sky.Clock(g.World.Hours)}" : Ui.At("Fishing in the Cascade foothills", "High in the Cascades", "The river below the lake") + (Prices.On ? ", with prices" : ""), 23, Ui.Quiet);
            // Somebody new is offered the lesson first.
            bool fresh = S.Journal.Count == 0 && !S.Taught, lesson = g.Lesson != null && g.Lesson.On; float y = -160; void Line(string text, Action act, bool strong = false) { Ui.Press(box, tl, 44, y, 532, 54, text, act, strong, true, strong ? 25 : 21); y -= 62; }
            void Learn() { g.Lesson.Begin(); g.CloseMenu(); }
            if (fresh && !pause && Lake.Water == 0) Line("Your first catch, step by step", Learn, true); Line(pause ? Ui.At("Back to the lake", "Back to the lake", "Back to the river") : S.Journal.Count > 0 ? "Go on fishing" : "Go fishing", () => g.CloseMenu(), !fresh || pause);
            if (lesson) Line("Stop the lesson", () => { g.Lesson.Stop(); g.CloseMenu(); }); else if ((!fresh || pause) && Lake.Water == 0) Line("A first catch, step by step", Learn);
            if (pause && g.Boat != null && g.Boat.Lies != Berth.Moored) Line(g.Boat.Tube ? "Back to the granite with the float tube" : "Back to the dock with the boat", () => { g.Home(); g.CloseMenu(); g.Hud.Say(g.Boat.Tube ? "You and the float tube are back at the granite." : "You and the boat are back at the dock."); });
            Line("Fish with friends", () => Open(Page.Friends)); Line("Settings", () => Open(Page.Settings));
            Ui.Label(box, tl, 46, y - 22, 530, 260, "W A S D   Walk, or row the boat,  Shift faster\nLeft button   Hold and release to cast. Hold to wind in\nRight button   Strike, and raise the rod in a fight\nWheel   Friction brake, or the winding speed of a lure\nX / Z   Hook deeper or shallower      R   Rod rest\nSpace   Landing net      G   Groundbait\nV   Look closer      F   Head lamp\nT   Tackle    J   Journal    M   Depth map\nE   Hut, and into the boat or out of it    Q   Anchor", 20, Ui.Quiet).lineSpacing = 1.18f;
            Ui.Press(box, bl, 44, 40, 532, 48, "Save and leave the game", () => g.Quit());
        }

        void Settings()
        {
            Sheet(1300, 780, "Settings"); Shut(); Ui.Label(box, tl, 46, -744, 1200, 22, "The angler's arms are built over bones and muscles from BodyParts3D, © The Database Center for Life Science licensed under CC Attribution 4.0 International.", 14, Ui.Quiet); float y = -130; Ui.Label(box, tl, 46, y, 530, 30, "Game", 24, Ui.Gold, TextAnchor.UpperLeft, Ui.Bold); y -= 52;
            Ui.Slide(box, 46, y, 560, "Sound", AudioListener.volume, 0, 1, v => { AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }, v => $"{v * 100:0}%"); y -= 50; Ui.Slide(box, 46, y, 560, "Mouse", Keys.Sensitivity, 0.2f, 3, v => { Keys.Sensitivity = v; PlayerPrefs.SetFloat("mouse", v); }, v => $"{v:0.0}"); y -= 58;
            void Choose(string name, string[] what, int now, Action<int> act) { Ui.Label(box, tl, 46, y - 4, 200, 28, name, 20, Ui.Paper); float w = (360 - 8 * (what.Length - 1)) / (float)what.Length; for (int i = 0; i < what.Length; i++) { int k = i; Ui.Press(box, tl, 246 + i * (w + 8), y, w, 38, what[i], () => { act(k); Draw(); g.Sound.Click(); }, now == k, true, 18); } y -= 54; }
            Choose("Measures", new[] { "Pounds, feet", "Kilograms, metres" }, Units.Metric ? 1 : 0, k => { Units.Metric = k == 1; PlayerPrefs.SetInt("metric", k); }); Choose("Picture", new[] { "Fast", "Good", "Best" }, g.Look, k => g.Quality(k));
            float[] paces = { 2, 1, 0.5f, 0.25f }; int at = Array.FindIndex(paces, p => Mathf.Abs(p - S.Pace) < 0.01f); Choose("A day lasts", new[] { "30 min", "1 hour", "2 hours", "4 hours" }, at < 0 ? 1 : at, k => { S.Pace = paces[k]; if (!g.Company.Away) g.World.Pace = S.Pace; }); Ui.Label(box, tl, 46, y, 560, 60, "Fish bite as often as before. Only the light, the weather and the hours of the fish go by more slowly or quickly. At a friend's lake, the friend's choice counts.", 18, Ui.Quiet); y -= 78;
            void Switch(Help k, float x, float wide) { var p = Ui.Panel(box, tl, x, y, wide, 66, Ui.Row); Ui.Label(p.transform, tl, 18, -8, 440, 28, k.Name, 21, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 18, -36, 450, 24, k.About, 17, Ui.Quiet); Ui.Press(p.transform, rm, -14, 0, 90, 40, k.On ? "On" : "Off", () => { k.On = !k.On; Draw(); g.Sound.Click(); }, k.On, true, 19); y -= 74; }
            Switch(Helps.OneClick, 42, 568);
            y = -130; Ui.Label(box, tl, 670, y, 400, 30, "Help while fishing", 24, Ui.Gold, TextAnchor.UpperLeft, Ui.Bold); bool any = Helps.All.Any(h => h.On), all = Helps.All.All(h => h.On); void Every(bool on) { foreach (var h in Helps.All) h.On = on; Draw(); g.Sound.Click(); }
            Ui.Press(box, tr, -156, y + 6, 100, 38, "All on", () => Every(true), all, true, 18); Ui.Press(box, tr, -46, y + 6, 100, 38, "All off", () => Every(false), !any, true, 18); y -= 52;
            foreach (var h in Helps.All) Switch(h, 666, 588);
            Ui.Label(box, tl, 670, y - 4, 584, 60, "With all of them off you have only the float, the rod and the sound of the brake, as on a real lake.", 18, Ui.Quiet);
        }

        // ---- friends ----

        string typed = "";

        /// <summary>Draws the page again when something has changed by itself, as when a friend arrives.</summary>
        public void Refresh() { if (Now == Page.Title && ++waited % 4 == 0) Goods.Ready(); if (Now == Page.Map) Point(); if (Now == Page.Hut) { string board = Told(); if (board != told) { told = board; Draw(); } return; } if (Now != Page.Friends) return; string state = $"{g.Company.On} {g.Company.Joining} {g.Company.Asking} {g.Company.FarCode} {g.Company.FarTrouble} {g.Company.Trouble} {string.Join(",", g.Company.Names)}"; if (state == friendsState) return; friendsState = state; Draw(); }
        string friendsState, told; int waited;
        /// <summary>What stands on the board for everybody. When a friend changes it, the open page follows.</summary>
        string Told() { var b = g.Company.Board; return b == null ? "" : $"{b.Day} {b.Wanted} {b.Given} {b.Full} {b.Best?.Id} {b.Best?.Heaviest}"; }

        void Friends()
        {
            var c = g.Company; Sheet(1000, 640, "Fish with friends", "Up to four anglers on one lake. Everybody keeps their own tackle" + (Prices.On ? ", money and fish." : " and fish.")); Shut();
            if (c.On && !c.Joining)
            {
                Ui.Label(box, tl, 46, -140, 900, 34, c.Hosting ? "Your lake is open" : "You are at a friend's lake", 26, Ui.Good, TextAnchor.UpperLeft, Ui.Bold); var names = c.Names.ToList(); Ui.Label(box, tl, 46, -180, 900, 30, names.Count == 0 ? "Nobody else is here yet." : "With you: " + string.Join(", ", names), 22, Ui.Paper); Ui.Label(box, tl, 46, c.Hosting ? -470 : -240, 900, 80, $"At the hut, under {Handing}, the kitchen has a large order that you fill together, and {(Prices.On ? "a prize for the heaviest fish of the day" : "the heaviest fish of the day is named at midnight")}. A friend who stands beside your tired fish can net it for you (Space).", 20, Ui.Quiet);
                if (c.Hosting)
                {
                    void Code(float y, string title, string code) { Ui.Label(box, tl, 46, y, 480, 30, title, 21, Ui.Quiet); Ui.Label(box, tl, 46, y - 28, 480, 44, code, 34, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Press(box, tl, 480, y - 26, 130, 42, "Copy", () => { GUIUtility.systemCopyBuffer = code; g.Sound.Click(); }); }
                    Code(-240, "Code for friends in your home", c.HomeCode); if (c.FarCode != null) Code(-340, "Code for friends elsewhere", c.FarCode);
                    else { Ui.Label(box, tl, 46, -340, 900, 60, c.FarTrouble ?? "Friends elsewhere need a way in through your router. The game can ask it to open one port for as long as your lake is open.", 21, Ui.Quiet); if (c.FarTrouble == null) Ui.Press(box, tl, 46, -408, 420, 46, c.Asking ? "Asking the router..." : "Let friends in from outside", () => { c.OpenWide(); Draw(); }, false, !c.Asking); }
                }
                Ui.Press(box, bl, 46, 40, 300, 50, c.Hosting ? "Close the lake" : "Go home", () => { c.Leave(); Draw(); }); return;
            }
            if (c.Trouble != null) Ui.Label(box, tl, 46, -122, 900, 30, c.Trouble, 21, Ui.Bad); Field(46, -190, 420, "Your name", Company.MyName, 18, v => Company.MyName = v);
            Ui.Panel(box, tl, 46, -260, 900, 2, new Color(1, 1, 1, 0.1f), false); Ui.Label(box, tl, 46, -290, 420, 60, "Open your lake, and give a friend the code.", 21, Ui.Quiet); Ui.Press(box, tl, 46, -380, 420, 56, "Open my lake", () => { c.Host(); Draw(); }, true, !c.Joining, 23);
            Field(530, -330, 416, "A friend's code", typed, 16, v => typed = v); Ui.Press(box, tl, 530, -380, 416, 56, c.Joining ? "Knocking..." : "Join", () => { c.Join(typed); Draw(); }, true, !c.Joining, 23);
        }

        void Field(float x, float y, float w, string title, string value, int most, Action<string> act)
        {
            Ui.Label(box, tl, x, y + 32, w, 28, title, 20, Ui.Quiet); var back = Ui.Panel(box, tl, x, y, w, 46, new Color(1, 1, 1, 0.09f)); back.raycastTarget = true; var t = Ui.Label(back.transform, mid, 0, 0, w - 24, 40, value, 24, Ui.Paper, TextAnchor.MiddleLeft, Ui.Bold); t.supportRichText = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var f = back.gameObject.AddComponent<InputField>(); f.textComponent = t; f.characterLimit = most; f.text = value; f.targetGraphic = back; f.onValueChanged.AddListener(v => act(v));
        }

        // ---- the rig ----

        void Tackle()
        {
            bool free = g.Trip.Doing == Doing.Ready; Sheet(1240, 800, "Tackle", free ? "What is tied on. Pick a part to change it." : "Bring the rig in before changing it.");
            Shut(); var rod = S.Rods[S.Rod]; var reel = S.Reels[S.Reel]; var rig = S.Rig;
            var way = rod.Kind.Way; var rows = new List<(string, string, string, string)> { ("rod", "Rod", rod.Kind.Name, rod.Id), ("reel", "Reel", reel.Kind.Name, reel.Id), ("line", "Main line", $"{reel.Line.Name}, {Units.Far(reel.LineLeft)}", reel.LineId) };
            if (way == Way.Float) rows.Add(("float", "Float", g.Trip.LostFloat ? "None" : rig.Float.Name, g.Trip.LostFloat ? "" : rig.FloatId)); if (way == Way.Bottom) rows.Add(("sinker", "Weight", g.Trip.LostFloat ? "None" : rig.Sinker.Name, g.Trip.LostFloat ? "" : rig.SinkerId)); rows.Add(("leader", "Leader", g.Trip.LostHook ? "None" : rig.Leader.Name, g.Trip.LostHook ? "" : rig.LeaderId));
            if (way == Way.Spin) rows.Add(("lure", "Lure", g.Trip.LostHook ? "None" : rig.Lure.Name, g.Trip.LostHook ? "" : rig.LureId)); else { rows.Add(("hook", "Hook", g.Trip.LostHook ? "None" : rig.Hook.Name, g.Trip.LostHook ? "" : rig.HookId)); rows.Add(("bait", "Bait", Shop.Baits.First(b => (int)b.Bait == rig.Bait).Name, "bait_" + (Bait)rig.Bait)); } if (way == Way.Float) rows.Add(("depth", "Depth", Units.Deep(rig.Depth), "")); if (!rows.Exists(q => q.Item1 == pick)) pick = "rod";
            for (int i = 0; i < rows.Count; i++)
            {
                var (id, name, what, look) = rows[i]; var p = Ui.Panel(box, tl, 40, -132 - i * 76, 400, 68, pick == id ? new Color(0.95f, 0.47f, 0.18f, 0.20f) : Ui.Row); p.raycastTarget = true; var b = p.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { pick = id; Draw(); g.Sound.Click(); });
                if (look != "") Goods.Show(p.transform, tl, 4, -4, 90, 60, look); Ui.Label(p.transform, tl, 106, -7, 200, 24, name, 17, Ui.Quiet); Fit(Ui.Label(p.transform, tl, 106, -29, 288, 32, what, 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold), 15);
            }
            float most = Shop.Holds(rod, reel, rig.Leader, rig.Barb(way)); Ui.Label(box, tl, 44, -744, 1150, 30, $"This tackle holds a fish of about {Units.Weight(most)} in steady hands. With skill, one twice as heavy can be landed.", 19, Ui.Gold);
            int many = pick == "leader" ? Shop.Lines.Count(f => S.Has(f.Id) > 0 || rig.LeaderId == f.Id) : pick == "rod" ? S.Rods.Count : pick == "reel" ? S.Reels.Count : pick == "hook" ? Shop.Hooks.Count(f => S.Has(f.Id) > 0 || rig.HookId == f.Id) : 8; float y = -132, tall = Mathf.Min(68, 600f / Mathf.Max(1, many) - 6), mark = tall < 60 ? 0.84f : 1;
            void Choice(string id, string title, string about, bool used, bool can, Action use, bool away = false)
            {
                var p = Ui.Panel(box, tl, 460, y, 740, tall, Ui.Row); Goods.Show(p.transform, tl, 4, -4, (tall - 8) * 1.5f, tall - 8, id); Ui.Label(p.transform, tl, 106, -tall * 0.10f, 500, 28, title, Mathf.RoundToInt(22 * mark), Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Fit(Ui.Label(p.transform, tl, 106, -tall * 0.52f, 506, 26, about, Mathf.RoundToInt(18 * mark), Ui.Quiet), 13);
                if (used || away) Ui.Label(p.transform, rm, -18, 0, 110, 40, away ? "On its rest" : "In use", 19, Ui.Float, TextAnchor.MiddleRight, Ui.Bold); else Ui.Press(p.transform, rm, -14, 0, 110, Mathf.Min(42, tall - 8), "Use", () => { use(); g.Tied(); Draw(); g.Sound.Click(); }, false, can && free); y -= tall + 6;
            }
            switch (pick)
            {
                case "rod": for (int i = 0; i < S.Rods.Count; i++) { int k = i; var r = S.Rods[i]; Choice(r.Id, $"{r.Kind.Name}, {WayWord(r.Kind.Way)}", RodWords(r.Kind) + (r.Broken ? ", broken" : $", wear {Wear(Mathf.Max(r.Blank, r.Guides))}"), S.Rod == i, !r.Broken, () => S.Rod = k, g.Bank != null && S.Spare.Rod == i); } break;
                case "reel": for (int i = 0; i < S.Reels.Count; i++) { int k = i; var r = S.Reels[i]; Choice(r.Id, r.Kind.Name, $"Holds {Units.Pull(r.MaxBrake)}, {r.Line.Name}" + (r.Broken ? ", broken" : $", wear {Wear(Mathf.Max(r.Gears, r.Brake, r.Bearings))}"), S.Reel == i, !r.Broken, () => S.Reel = k, g.Bank != null && S.Spare.Reel == i); } break;
                case "line": Goods.Show(box, tl, 460, y, 740, 330, reel.LineId); Ui.Label(box, tl, 462, y - 350, 730, 200, $"{reel.Line.Name} breaks at {Units.Pull(reel.Line.Strength)} when new. Now it holds about {Units.Pull(reel.LineLoad)}.\n{Units.Far(reel.LineLeft)} are left on the spool.\n\nFresh line is wound on at the hut.", 21, Ui.Paper); break;
                case "float": foreach (var f in Shop.Floats) if (S.Has(f.Id) > 0 || rig.FloatId == f.Id) Choice(f.Id, f.Name, $"{S.Has(f.Id)} in the box. {f.Note}", rig.FloatId == f.Id && !g.Trip.LostFloat, S.Has(f.Id) > 0, () => { if (!g.Trip.LostFloat) S.Add(rig.FloatId, 1); S.Use(f.Id); rig.FloatId = f.Id; g.Trip.LostFloat = false; }); break;
                case "leader": foreach (var f in Shop.Lines) if (S.Has(f.Id) > 0 || rig.LeaderId == f.Id) Choice(f.Id, f.Name, $"{S.Has(f.Id)} in the box. Breaks at {Units.Pull(f.Strength)}. {(f.Thick < 0.13f ? "Hard to see." : f.Thick < 0.2f ? "Shy fish may notice it." : "Easy to see in clear water.")}", rig.LeaderId == f.Id && !g.Trip.LostHook, S.Has(f.Id) > 0, () => { if (!g.Trip.LostHook) S.Add(rig.LeaderId, 1); S.Use(f.Id); rig.LeaderId = f.Id; if (g.Trip.LostHook && S.Use(rig.HookId)) g.Trip.LostHook = false; }); break;
                case "hook": foreach (var f in Shop.Hooks) if (S.Has(f.Id) > 0 || rig.HookId == f.Id) Choice(f.Id, f.Name, $"{S.Has(f.Id)} in the box. Gape {f.Gape:0.#} mm, bends at {Units.Pull(f.Strength)}.", rig.HookId == f.Id && !g.Trip.LostHook, S.Has(f.Id) > 0, () => { if (!g.Trip.LostHook) S.Add(rig.HookId, 1); S.Use(f.Id); rig.HookId = f.Id; if (g.Trip.LostHook && S.Use(rig.LeaderId)) g.Trip.LostHook = false; g.Trip.Baited = false; }); break;
                case "lure": foreach (var f in Shop.Lures) if (S.Has(f.Id) > 0 || rig.LureId == f.Id) Choice(f.Id, $"{f.Name}, {S.Has(f.Id)} more", f.Note, rig.LureId == f.Id && !g.Trip.LostHook, S.Has(f.Id) > 0, () => { if (!g.Trip.LostHook) { S.Add(rig.LureId, 1); S.Use(f.Id); } rig.LureId = f.Id; }); break;
                case "sinker": foreach (var f in Shop.Sinkers) if (S.Has(f.Id) > 0 || rig.SinkerId == f.Id) Choice(f.Id, $"{f.Name}, {S.Has(f.Id)} more", f.Note, rig.SinkerId == f.Id && !g.Trip.LostFloat, S.Has(f.Id) > 0, () => { if (!g.Trip.LostFloat) { S.Add(rig.SinkerId, 1); S.Use(f.Id); } rig.SinkerId = f.Id; g.Trip.Filled = false; }); break;
                case "bait": foreach (var f in Shop.Baits) if (S.Has(f.Id) > 0 || rig.Bait == (int)f.Bait) Choice(f.Id, f.Name, $"{S.Has(f.Id)} in the tin", rig.Bait == (int)f.Bait, S.Has(f.Id) > 0, () => { rig.Bait = (int)f.Bait; g.Trip.Baited = false; }); break;
                default: Ui.Slide(box, 462, y - 6, 730, "Float to hook", rig.Depth, 0.3f, 6, v => { if (free) rig.Depth = Mathf.Round(v * 20) / 20; }, v => Units.Deep(Mathf.Round(v * 20) / 20)); Ui.Label(box, tl, 462, y - 60, 720, 200, "When the hook hangs deeper than the water, its weights lie on the bottom and the float lies flat. Then make it shallower, a little at a time, until the float stands up: now the bait just touches the bottom.", 21, Ui.Quiet); break;
            }
        }

        static string WayWord(Way w) => w == Way.Spin ? "for spinning" : w == Way.Bottom ? "for the bottom" : "for a float";
        static string RodWords(Rod r) => $"{Units.Deep(r.Length)}, lifts {Units.Pull(r.Load)}, casts {r.CastMin:0} to {r.CastMax:0}\u00a0g";
        static string Wear(float w) => w < 0.12f ? "none to speak of" : w < 0.35f ? "slight" : w < 0.65f ? "marked" : "heavy";

        // ---- the hut ----

        /// <summary>What the first page of the hut is called, also where others speak of it.</summary>
        static string Handing => Prices.On ? "Sell fish" : "Hand in fish";

        /// <summary>The page of one's own tent at the tarn: a place to sleep, and nothing is sold there.</summary>
        public const int Camp = 9;

        void Hut()
        {
            if (tab == Camp) { Sheet(1360, 400, "Your camp", $"{Lake.Name}, {Sky.Clock(g.World.Hours)}"); Shut(); Resting(-130); return; }
            Sheet(1360, 860, Ui.At("The hut", "The packer's tent", "The outfitter's tent"), (Prices.On ? $"{Units.Money(S.Money)} in the tin.  " : "") + $"At the lodge you are {Standing.All[Standing.Of(S)].Called}"); Shut(); int rank = Standing.Of(S); string[] tabs = { Handing, "Bait and hooks", "Lines and floats", "Lures and weights", "Rods and reels", "Repairs", "Rest, travel", "The boat", "Special case" }; if (Lake.Water != 0 && tab == 7 || tab >= tabs.Length) tab = 0; var shown = pages.Where(k => k != 7 || Lake.Water == 0).ToArray(); int many = shown.Length; float broad = 1288f / many;
            for (int i = 0; i < many; i++) { int k = shown[i]; Ui.Press(box, tl, 40 + i * broad, -122, broad - 6, 44, tabs[k], () => { tab = k; note = ""; Draw(); g.Sound.Click(); }, tab == k, true, 17); }
            float x = 40, y = -190; if (note != "") Ui.Label(box, bl, 44, 26, 1200, 30, note, 21, Ui.Gold);
            void Next(float h) { y -= h; if (y < -760) { y = -190; x += 648; } }
            // A rod or reel to mend. Without prices there is something to press only where something is worn.
            void Good(string id, string title, string about, float price, Action buy, string word)
            {
                var p = Ui.Panel(box, tl, x, y, 632, 70, Ui.Row); Goods.Show(p.transform, tl, 4, -4, 93, 62, id); Ui.Label(p.transform, tl, 108, -5, 364, 28, title, 20, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 108, -29, 364, 40, about, 16, Ui.Quiet).lineSpacing = 0.95f;
                Ui.Press(p.transform, rm, -10, 0, 142, 42, Prices.On ? $"{word} {Units.Money(price)}" : price > 0.05f ? "Repair" : "As new", () => { if (!S.Pay(price, "repair")) return; buy(); g.Store(); Draw(); g.Sound.Coin(); }, false, Prices.On ? S.Affords(price) : price > 0.05f, 18); Next(76);
            }
            switch (tab)
            {
                case 0: Sell(); break;
                case 1: case 2: case 3: case 4: case Case: Counter(rank); break;
                case 5:
                    foreach (var r in S.Rods) { var k = r; if (r.Broken) { Good(r.Id, r.Kind.Name, "Broken. A new tip section is spliced in.", r.SplicePrice, () => { k.Broken = false; k.Blank = Mathf.Min(0.95f, k.Blank + 0.15f); }, "Splice"); continue; } Good(r.Id, r.Kind.Name, $"Guides {Wear(r.Guides)}. Blank {Wear(r.Blank)}, for good.", r.MendPrice, () => k.Guides = 0, "Mend"); }
                    // The reels stand beside the rods. When there are more rods than one row down has room for, they follow below them.
                    if (S.Rods.Count <= 8) { x = 688; y = -190; } foreach (var r in S.Reels) { var k = r; Good(r.Id, r.Kind.Name, $"{(r.Broken ? "Broken gears. " : "")}Gears {Wear(r.Gears)}, brake {Wear(r.Brake)}, grease {Wear(r.Grease)}.", r.MendPrice, () => { k.Gears = k.Bearings = k.Brake = k.Grease = 0; k.Broken = false; }, "Service"); } break;
                case 7: Rowing(rank); break;
                default:
                    Resting(-184); Trail(); break;
            }
        }

        /// <summary>The hours until which one can sleep or wait. At the tarn the nights belong to whoever has a tent there, and with them the two hours when its large fish feed.</summary>
        void Resting(float y)
        {
            bool own = Lake.High && S.Owns(Shop.Camp); float hour = (float)Sky.HourOfDay(g.World.Hours); string words = own ? "The stove is warm, and the water is ten steps away." : !Lake.High ? $"Sleep or wait by the stove, and the {Ui.At("lake", "lake", "river")} goes on without you." : S.Sleeps ? "Sleep or wait by the stove, and the tarn goes on without you." : "Wait by the packer's stove until the evening, if you like. He has one cot, and it is his: for the night it takes a tent of your own, or the way down.";
            Ui.Label(box, tl, 44, y, 1270, 60, $"It is {Sky.Clock(g.World.Hours)}. {words}", 21, Ui.Paper); var until = new List<(string Name, float At)> { ("First light", 5.2f), ("Morning", 8), ("Noon", 12), ("Afternoon", 16), ("Evening", 19.2f), ("Night", 22.5f) }; if (own) { until.Insert(0, ("Before light", 4)); until.Insert(6, ("Last light", 20.6f)); }
            for (int i = 0; i < until.Count; i++) { var (name, h) = until[i]; float wait = Mathf.Repeat(h - hour, 24); if (wait < 0.3f) wait += 24; Ui.Press(box, tl, 44 + i % 4 * 320, y - 72 - i / 4 * 84, 306, 70, $"{name}, {Sky.Clock(h)}", () => { g.Rest(wait); Draw(); }, false, S.Sleeps || hour + wait < 22); }
        }

        /// <summary>The lodge's boats: hired for a day, or bought, and the echo sounder for them.</summary>
        void Rowing(int rank)
        {
            float y = -186; string locked = $"The lodge gives this to {Standing.All[Standing.ForBoat].Called}. See Standing in the journal (J).", hired = "It lies on the left side of the dock. Step in with E."; if (g.Company.On && g.Company.Me > 0) hired = $"Yours lies {(g.Company.Me % 2 == 0 ? "on the left" : "on the right")} side of the dock. Step in with E.";
            void One(string picture, string title, string about, string state, Color colour, string press, bool can, Func<bool> buy)
            {
                var p = Ui.Panel(box, tl, 40, y, 1280, 196, Ui.Row); Goods.Show(p.transform, tl, 14, -14, 252, 168, picture); Ui.Label(p.transform, tl, 290, -16, 640, 36, title, 26, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 290, -54, 630, 100, about, 19, Ui.Paper).lineSpacing = 1.1f; Ui.Label(p.transform, bl, 290, 12, 630, 30, state, 18, colour, TextAnchor.LowerLeft);
                Ui.Press(p.transform, rm, -24, 0, 300, 58, press, () => { if (!buy()) return; g.Store(); Draw(); g.Sound.Coin(); }, can, can, 21); y -= 206;
            }
            bool far = !S.Open(Standing.ForBoat), today = S.BoatDay == Sky.Day(g.World.Hours) && !S.OwnBoat;
            One("boat", "A rowing boat for today", "Twelve feet of cedar, two oars and an anchor on ten metres of rope. It takes you to deep water that no cast from the bank reaches, and to the old fish that live there. It must be back by midnight.", S.OwnBoat ? "You have a boat of your own." : today ? hired : far ? locked : Prices.On ? "Paid by the day." : "Ask for it anew each day.", far && !S.OwnBoat ? Ui.Gold : today ? Ui.Good : Ui.Quiet, S.OwnBoat ? "Not needed" : today ? (Prices.On ? "Hired until midnight" : "Yours until midnight") : Prices.On ? $"Hire it, {Units.Money(Save.Hire)}" : "Take it", !far && !today && !S.OwnBoat && S.Affords(Save.Hire), () => S.HireBoat(g.World.Hours));
            One("boat_own", "A boat of your own", "The same boat, and it is yours on every day of the summer. It has its place at the dock, and " + (Prices.On ? "no rent is ever due again." : "nobody has to be asked for it."), S.OwnBoat ? hired : far ? locked : Prices.On ? $"It has paid for itself after {Mathf.CeilToInt(Save.BoatCosts / Save.Hire)} days on the water." : "", S.OwnBoat ? Ui.Good : far ? Ui.Gold : Ui.Quiet, S.OwnBoat ? "Yours" : Prices.On ? $"Buy it, {Units.Money(Save.BoatCosts)}" : "Take it", !far && !S.OwnBoat && S.Affords(Save.BoatCosts), () => S.BuyBoat());
            One("sounder", "Echo sounder", $"A small screen at the bow of the boat, {(Prices.On ? "hired" : "lent")} or your own. It shows how deep the water under you is, how hard the bed, and the arches of what swims there. It never says which fish they are.", S.Sounder ? "It is fitted whenever you go out." : far ? locked : "", S.Sounder ? Ui.Good : Ui.Gold, S.Sounder ? "Yours" : Prices.On ? $"Buy it, {Units.Money(Save.SounderCosts)}" : "Take it", !far && !S.Sounder && S.Affords(Save.SounderCosts), () => S.BuySounder());
        }

        /// <summary>The ways to the other waters. A pass or a licence is needed once.</summary>
        void Trail() { float y = -458; foreach (int to in new[] { 1, 2, 0 }) if (to != Lake.Water) { Road(to, y); y -= 192; } }

        void Road(int to, float y)
        {
            bool pays = !S.Goes(to), friends = g.Company.On; int rank = to == 2 ? Standing.ForRiver : Standing.ForTrail; bool known = S.Open(rank); float hours = S.Hike(Lake.Water, to), left = 24, costs = to == 2 ? Save.RiverCosts : Save.PassCosts; var p = Ui.Panel(box, tl, 40, y, 1280, 182, Ui.Row); string picture = to == 1 ? "pass" : to == 2 ? "licence" : null;
            if (picture != null && Goods.Has(picture)) { Goods.Show(p.transform, tl, 14, -14, 231, 154, picture); left = 268; }
            Ui.Label(p.transform, tl, left, -12, 660, 34, to == 1 ? $"The trail to {Lake.Names[1]}" : to == 2 ? $"The road to {Lake.Names[2]}" : $"The {(Lake.Runs ? "road" : "trail down")} to {Lake.Names[0]}", 25, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); var there = Species.All.Where(k => k.Water == to).ToList(); int met = there.Count(k => S.Journal.Exists(j => j.Kind == k.Id && j.Caught > 0)); string lives = $"{string.Join(", ", there.Take(there.Count - 1).Select(k => k.Name))} and {there.Last().Name.ToLowerInvariant()} live there, and nowhere else.", trades = Prices.On ? "buys fish and sells tackle" : "takes your fish and has tackle for you";
            string way = Lake.Water == 0 && to == 1 ? S.Trail < 2 ? "one hour with Clementine" : "two hours on foot" : Lake.Water == 1 && to == 0 ? S.Trail < 2 ? "one hour with Clementine" : "two hours on foot" : Units.Hours(hours).ToLowerInvariant() + (Lake.Water == 1 || to == 1 ? " by trail and road, past the lake" : " down the valley road"); if (Lake.Water == 2 && to == 0) way = Units.Hours(hours).ToLowerInvariant() + " up the valley road";
            Ui.Label(p.transform, tl, left, -46, 660, 96, to == 1 ? $"A small, clear water high under a mountain wall, {way}. {lives} A packer {trades}." : to == 2 ? $"A salmon river below the lake, {way}. {lives} An outfitter {trades}." : $"{char.ToUpperInvariant(way[0])}{way.Substring(1)}, back to the dock and the hut. What is in your keepnet comes along.", 18, Ui.Paper).lineSpacing = 1.06f;
            Ui.Label(p.transform, bl, left, 10, 660, 26, friends ? "Not while you fish with friends. Leave them or close the lake first." : pays && !known ? $"The lodge gives the {(to == 2 ? "licence" : "pass")} to {Standing.All[rank].Called}. See Standing in the journal (J)." : $"{met} of the {there.Count} kinds there are in your journal.", 17, friends || pays && !known ? Ui.Gold : Ui.Quiet, TextAnchor.LowerLeft);
            string one = to == 2 ? "river licence" : "trail pass"; Ui.Press(p.transform, rm, -24, 0, 290, 58, pays ? (Prices.On ? $"Buy the {one}, {Units.Money(costs)}" : $"Take the {one}") : to == 1 ? "Walk up" : to == 2 ? "Go down" : Lake.Runs ? "Go up" : "Walk down", () => { if (!pays) { g.Hike(to); return; } if (to == 2) { if (!S.BuyRiver()) return; } else { if (!S.Pay(Save.PassCosts, "pass")) return; S.Pass = true; } note = to == 2 ? "The licence is good for the whole year." : "The pass is good for the whole summer."; g.Store(); Draw(); g.Sound.Coin(); }, true, pays ? known && S.Affords(costs) : !friends, 20);
        }

        void Sell()
        {
            float y = -190; var groups = S.Net.GroupBy(c => c.Kind).OrderByDescending(q => q.Sum(c => c.Price)).ToList(); Ui.Label(box, tl, 44, y, 500, 30, S.Net.Count == 0 ? "The keepnet is empty." : $"In the keepnet: {S.Net.Count} of {Save.NetHolds}", 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); y -= 40;
            void Give(IEnumerable<Catch> which) { float sum = 0; int n = 0, before = S.Delivered; foreach (var c in which.OrderBy(c => c.Weight).ToList()) { sum += S.Sell(c); n++; } int asked = S.Delivered - before; note = Prices.On ? $"{n} fish brought {Units.Money(sum)}." : $"The {Ui.At("kitchen", "packer", "outfitter")} has {n} fish from you{(asked > 0 ? $", {asked} of them as it had asked" : "")}."; g.Store(); Draw(); g.Sound.Coin(); }
            var board = g.Company.Board; foreach (var q in groups.Take(board != null ? 5 : 9))
            {
                var p = Ui.Panel(box, tl, 40, y, 760, 54, Ui.Row); var all = q.ToList(); { var swim = new GameObject("fish"); Ui.Place(swim, p.transform, tl, 8, -6, 122, 42); var i = swim.AddComponent<RawImage>(); i.texture = g.Portrait(q.Key, true); i.raycastTarget = false; } Ui.Label(p.transform, tl, 142, 0, 220, 54, $"{Species.Find(q.Key).Name}", 21, Ui.Paper, TextAnchor.MiddleLeft, Ui.Bold); Ui.Label(p.transform, tl, 366, 0, 200, 54, $"{all.Count},  {Units.Weight(all.Sum(c => c.Weight))}", 19, Ui.Quiet, TextAnchor.MiddleLeft); Ui.Press(p.transform, rm, -8, 0, 170, 40, Prices.On ? $"Sell {Units.Money(all.Sum(c => c.Price))}" : "Hand in", () => Give(all), false, true, 18); y -= 60;
            }
            if (S.Net.Count > 0) Ui.Press(box, tl, 40, y - 8, 760, 50, Prices.On ? $"Sell everything, {Units.Money(S.Net.Sum(c => c.Price))} or more" : "Hand in everything", () => Give(S.Net.ToList()), true);
            if (board != null)
            {
                var p = Ui.Panel(box, tl, 40, -606, 760, 196, Ui.Row); string by = string.Join(", ", board.Shares.Where(q => q.Kilos > 0).OrderByDescending(q => q.Kilos).Select(q => $"{(q.Id == g.Company.Me ? "you" : q.Name)} {Units.Weight(q.Kilos)}")); float mine = S.Net.Where(c => board.Takes(c.Kind)).Sum(c => c.Weight); var best = board.Best;
                Ui.Label(p.transform, tl, 16, -12, 728, 30, $"For everybody: {Units.Weight(board.Wanted)} of {board.Word}" + (Prices.On ? $", {Units.Money(board.Pays)}" : ""), 22, board.Full ? Ui.Good : Ui.Paper, TextAnchor.UpperLeft, Ui.Bold);
                Ui.Label(p.transform, tl, 16, -44, 728, 50, (board.Full ? "Delivered. " : $"{Units.Weight(board.Given)} are there. ") + (by == "" ? "" : $"Brought by {by}. ") + (board.Full || !Prices.On ? "" : "Once it is full, each is paid by weight."), 18, Ui.Quiet);
                Ui.Press(p.transform, tl, 16, -98, 340, 40, board.Full ? "No more needed today" : mine > 0 ? $"Give yours, {Units.Weight(mine)}" : "None in your keepnet", () => { int n = g.Company.Give(S); note = $"{n} fish went to the common order."; g.Store(); Draw(); g.Sound.Click(); }, true, !board.Full && mine > 0, 19);
                Ui.Label(p.transform, tl, 16, -154, 728, 30, best == null ? (Prices.On ? $"The heaviest fish of the day wins {Units.Money(board.Prize)} at midnight." : "The heaviest fish of the day is named at midnight.") : $"Heaviest today: {(best.Id == g.Company.Me ? "you" : best.Name)}, {Species.All[best.Kind].Name.ToLowerInvariant()}, {Units.Weight(best.Heaviest)}." + (Prices.On ? $" It wins {Units.Money(board.Prize)} at midnight." : ""), 18, Ui.Gold);
            }
            Ui.Label(box, tl, 850, -190, 470, 30, S.Asked.Count > 3 ? "Wanted today" : Ui.At("The lodge kitchen wants today", "The packer wants today", "The outfitter wants today"), 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); y = -232;
            // With the mule there are more of them, and three who ask: then each has one short line.
            if (S.Asked.Count > 3) foreach (var o in S.Asked.OrderBy(o => o.At != Lake.Water).ThenBy(o => o.Valley)) { bool done = o.Done >= o.Count; var p = Ui.Panel(box, tl, 846, y, 474, 29, Ui.Row); Fit(Ui.Label(p.transform, tl, 10, 0, 290, 29, $"{(o.Large ? "One large" : o.Count.ToString())} {Species.Find(o.Kind).Name.ToLowerInvariant()}, {Units.Weight(o.AtLeast)}", 17, done ? Ui.Good : Ui.Paper, TextAnchor.MiddleLeft, Ui.Bold), 12); Ui.Label(p.transform, tl, 300, 0, 164, 29, done ? "delivered" : $"{(o.Valley ? "hotel" : o.At == 1 ? "packer" : "lodge")}{(o.Count > 1 ? $", {o.Done} of {o.Count}" : "")}{(Prices.On ? $", {Units.Money(o.Pays)}" : "")}", 15, Ui.Quiet, TextAnchor.MiddleRight); y -= 32; }
            else foreach (var o in S.Asked) { var p = Ui.Panel(box, tl, 846, y, 474, 64, Ui.Row); Ui.Label(p.transform, tl, 16, -7, 440, 28, o.Large ? $"One large {Species.Find(o.Kind).Name.ToLowerInvariant()}" : $"{o.Count} {Species.Find(o.Kind).Name.ToLowerInvariant()}", 21, o.Done >= o.Count ? Ui.Good : Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 16, -35, 450, 26, $"{Units.Weight(o.AtLeast)} or more, {(Prices.On ? $"{Units.Money(o.Pays)}{(o.Count > 1 ? " each" : "")}, " : "")}{(o.Done >= o.Count ? "delivered" : $"{o.Done} of {o.Count} brought")}", 18, Ui.Quiet); y -= 70; }
            Ui.Label(box, tl, 850, y - 4, 474, 26, S.Owns(Shop.Mule) ? "Clementine carries each fish to whoever asked for it." : Prices.On ? $"Fish that fit go to the {Ui.At("kitchen", "packer", "outfitter")} when you sell them." : "Fish that fit count as soon as you hand them in.", 18, Ui.Quiet);
            y -= 46; Ui.Label(box, tl, 850, y, 470, 30, "Talk at the lodge", 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); y -= 34; if (g.World.Shoals.News(g.World.Hours) is { } news) { var up = Ui.Label(box, tl, 850, y, 474, 50, news, 18, Ui.Gold); y -= Mathf.Max(26, up.preferredHeight) + 9; } var today = g.World.Shoals.Today(g.World.Hours); if (today != null && Sky.HourOfDay(g.World.Hours) < today.To) { var told = Ui.Label(box, tl, 850, y, 474, 50, today.Told, 18, Ui.Gold); y -= Mathf.Max(26, told.preferredHeight) + 9; }
            foreach (var h in g.World.Shoals.Talk(g.World.Hours, g.World.Follows, S.Open(Standing.Known) ? 4 : 3, S.Open(Standing.ForEvenings))) { S.Learn(g.World, h.Fish, h.Clue); var said = Ui.Label(box, tl, 850, y, 474, 50, h.Text, 18, Ui.Paper); y -= Mathf.Max(26, said.preferredHeight) + 9; }
            Ui.Label(box, tl, 850, y, 474, 26, "Noted in the journal (J), under Old fish.", 17, Ui.Quiet); if (!S.Pass && Lake.Water == 0) Ui.Label(box, tl, 850, y - 34, 474, 50, $"A packer tells of {Lake.Names[1]}, a cold water up in the mountains. See Rest, travel.", 18, Ui.Gold);
        }

        // ---- journal, map, catch ----

        int book, page;

        void Journal()
        {
            int seen = S.Journal.Count(j => j.Caught > 0); int lake = g.World.Seed; var tales = S.Tales.Where(t => t.Lake == lake).OrderBy(t => t.Kept).ThenByDescending(t => t.Moon == Shoals.MoonOf(g.World.Hours)).ThenByDescending(t => Species.Find(t.Kind).Trophy).ToList(); var tags = S.Tags.Where(t => t.Lake == lake).OrderByDescending(t => t.Free).ToList();
            Sheet(1400, 880, "Journal", book == 0 ? $"{seen} of {Species.All.Length} kinds caught" : book == 3 ? "Two of the three are enough for each step" + (Locks.On ? "" : ". For now everything is open to everybody.") : book == 1 ? $"{tales.Count(t => !t.Kept)} of the {g.World.Shoals.All.Count(s => s.Old)} old fish of {Lake.Name} heard of" : $"{tags.Count} of at most {Save.MostTags} marked fish"); Shut();
            string[] books = { "Kinds", "Old fish", "Marked fish", "Standing" }; for (int i = 0; i < 4; i++) { int k = i; Ui.Press(box, tr, -176 - (3 - i) * 148, -32, 140, 42, books[i], () => { book = k; page = 0; Draw(); g.Sound.Click(); }, book == i); }
            if (book == 1) { Olds(tales); return; } if (book == 2) { Marked(tags); return; } if (book == 3) { Steps(); return; }
            for (int i = 0; i < Species.All.Length; i++) { int k = i; var s = Species.All[i]; var j = S.Journal.Find(q => q.Kind == s.Id); bool known = j != null && j.Caught > 0; Ui.Press(box, tl, 40, -130 - i * 49, 380, 43, known ? s.Name + new[] { "", "", ",  fine", ",  trophy" }[Standing.Mark(j)] : "Not caught yet", () => { tab = k; Draw(); g.Sound.Click(); }, tab == i, true, 20); }
            var a = Species.All[tab]; var b = S.Journal.Find(q => q.Kind == a.Id); bool have = b != null && b.Caught > 0;
            Ui.Label(box, tl, 460, -130, 880, 46, have ? a.Name : "An unknown fish", 34, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); if (have) Ui.Label(box, tl, 461, -172, 880, 30, a.Latin + (a.Native ? ",  native to the Pacific Northwest" : ",  brought here from elsewhere"), 21, Ui.Quiet, TextAnchor.UpperLeft, Ui.Slant);
            Picture(a, have);
            if (have) { Ui.Label(box, tl, 462, -530, 430, 200, $"Caught {b.Caught}\nHeaviest {Units.Weight(b.Heaviest)}\nFine from {Units.Weight((a.Usual + a.Trophy) / 2)}, trophy from {Units.Weight(a.Trophy)}" + (Prices.On ? $"\nMarket {Units.Money(a.Price * (Units.Metric ? 1 : 0.4536f))} a {(Units.Metric ? "kilogram" : "pound")}" : ""), 22, Ui.Paper).lineSpacing = 1.25f; Ui.Label(box, tl, 900, -530, 440, 260, a.Fact, 21, Ui.Paper).lineSpacing = 1.15f; }
            else Ui.Label(box, tl, 462, -530, 860, 120, $"It lives in {Lake.Names[a.Water]}. Other hours, other depths and other baits bring other fish.", 22, Ui.Quiet);
        }

        void Picture(Species a, bool have) { var picture = new GameObject("fish"); Ui.Place(picture, box, tl, 460, -214, 880, 300); var img = picture.AddComponent<RawImage>(); img.texture = g.Portrait(a.Id); img.color = have ? Color.white : new Color(0, 0, 0, 0.5f); }

        static string Big(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        static string Ago(double hours) => hours < 24 ? "today" : hours < 48 ? "a day ago" : $"{hours / 24:0} days ago";

        /// <summary>What has been found out about the old fish: from the talk at the lodge, from rings on the water, and from the end of the line.</summary>
        void Olds(List<Tale> all)
        {
            string how = $"Old fish are talked of at the lodge: go to the hut and look at {Handing}, where there is something new each day. They also roll at the surface at their hour, and whoever sees that knows the place. They keep it for four days."; int moon = Shoals.MoonOf(g.World.Hours);
            if (all.Count == 0) { Ui.Label(box, tl, 46, -140, 1200, 100, "Nothing yet. " + how, 23, Ui.Paper); return; } page = Mathf.Clamp(page, 0, all.Count - 1); float h = Mathf.Min(54, 700f / all.Count - 6);
            for (int i = 0; i < all.Count; i++) { int k = i; var q = all[i]; Ui.Press(box, tl, 40, -130 - i * (h + 6), 380, h, q.Name + (q.Kept ? ", kept" : ""), () => { page = k; Draw(); g.Sound.Click(); }, page == i, true, h < 44 ? 18 : 20); }
            var t = all[page]; var a = Species.Find(t.Kind); Ui.Label(box, tl, 460, -130, 880, 46, t.Name, 34, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(box, tl, 461, -172, 880, 30, "A very large " + a.Name.ToLowerInvariant(), 21, Ui.Quiet, TextAnchor.UpperLeft, Ui.Slant); Picture(a, true);
            void Row(int i, string name, string what, bool known) { Ui.Label(box, tl, 462, -532 - i * 40, 150, 30, name, 21, Ui.Quiet); Ui.Label(box, tl, 600, -532 - i * 40, 740, 34, what, 22, known ? Ui.Paper : Ui.Quiet, TextAnchor.UpperLeft, known ? Ui.Bold : Ui.Plain); }
            if (t.Kept) { Row(0, "Kept", $"{Units.Weight(t.Last)}, on day {Sky.Day(t.When) + 1}. Another will come of age in its place.", true); return; }
            bool here = t.Moon == moon && !string.IsNullOrEmpty(t.Place); Row(0, "Place", here ? Big(t.Place) : string.IsNullOrEmpty(t.Place) ? "Not known yet" : $"It has moved on. Before, it was {t.Place}.", here); Row(1, "Hour", t.Hour >= 0 ? $"{Big(Lore.When(t.Hour))}, about {Sky.Clock(t.Hour)}" : "Not known yet", t.Hour >= 0); Row(2, "Bait", t.Bait >= 0 ? Big(Lore.BaitWord(t.Bait)) : "Not known yet. It likes one bait best, on a large hook.", t.Bait >= 0);
            Row(3, "Met", t.Met > 0 ? $"{t.Met} in the net of {t.Hooked} on the hook. Last {Units.Weight(t.Last)}, {Ago(g.World.Hours - t.When)}." : t.Hooked > 0 ? $"On the hook {t.Hooked} time{(t.Hooked == 1 ? "" : "s")}, but it got away" : "Not yet", t.Hooked > 0); Ui.Label(box, tl, 462, -712, 870, 120, how, 19, Ui.Quiet).lineSpacing = 1.1f;
        }

        static string Small(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);

        /// <summary>The three deeds of a step, one below the other, with how far one is.</summary>
        void Asks(Transform on, Standing s, float x, float y, float w, int size, float right = 165)
        {
            for (int i = 0; i < s.Asks.Length; i++)
            {
                var d = s.Asks[i](S); bool kg = d.Text.Contains("{0}"); string words = kg ? string.Format(d.Text, Units.Weight(d.Need)) : d.Text, far = d.Done ? "done" : kg ? $"best {Units.Weight(d.Have)}" : $"{d.Have:0} of {d.Need:0}";
                Ui.Label(on, tl, x, y - i * (size + 9), w - right - 5, size + 8, words, size, d.Done ? Ui.Good : Ui.Paper); Ui.Label(on, tl, x + w - right, y - i * (size + 9), right, size + 8, far, size, d.Done ? Ui.Good : Ui.Quiet, TextAnchor.UpperRight);
            }
        }

        /// <summary>The steps at the lodge: what each asks for, and what it opens.</summary>
        void Steps()
        {
            int now = Standing.Of(S), first = Mathf.Clamp(now - 2, 1, Standing.All.Length - 6); for (int i = first; i < first + 6; i++)
            {
                var s = Standing.All[i]; var p = Ui.Panel(box, tl, 40, -126 - (i - first) * 122, 1320, 114, i == now + 1 ? Ui.Row * 1.35f : Ui.Row); Ui.Label(p.transform, tl, 22, -14, 520, 34, s.Name, 26, i <= now ? Ui.Good : i == now + 1 ? Ui.Gold : Ui.Paper, TextAnchor.UpperLeft, Ui.Bold);
                Ui.Label(p.transform, tl, 22, -50, 540, 60, (i <= now ? "Reached.  " : "") + (Locks.On || i >= Standing.Honours ? s.Gives + "." : ""), 19, Ui.Quiet); Asks(p.transform, s, 600, -13, 696, 20);
            }
        }

        void Marked(List<Tag> all)
        {
            string how = Prices.On ? "Let a good fish go, and the lodge marks it and pays a part of its price. It grows in the lake, and pays again when you catch it." : "Let a good fish go, and the lodge marks it. It grows in the lake, and you may meet it again, heavier."; Ui.Label(box, tl, 46, -128, 1300, 60, how, 21, all.Count == 0 ? Ui.Paper : Ui.Quiet);
            for (int i = 0; i < all.Count; i++) { var t = all[i]; var p = Ui.Panel(box, tl, 40 + i / 12 * 664, -190 - i % 12 * 55, 652, 50, Ui.Row); Ui.Label(p.transform, tl, 16, 0, 200, 50, Species.Find(t.Kind).Name, 19, Ui.Paper, TextAnchor.MiddleLeft, Ui.Bold); Ui.Label(p.transform, tl, 208, 0, 438, 50, $"{Units.Weight(t.Weight)}, let go {Ago(g.World.Hours - t.Free)}{(t.Times > 1 ? $", met {t.Times} times since {Units.Weight(t.First)}" : "")}", 17, Ui.Quiet, TextAnchor.MiddleLeft); }
        }

        const int MapWide = 1290, MapHigh = 740; Chart whole, near; Texture2D sheet; RectTransform mapAt; Text under; bool wide, metricMap; int mapOf; Chart shown;

        /// <summary>The bed of the lake in bands of depth: the water within a cast or two, or the whole lake.</summary>
        void Map()
        {
            Sheet(1380, 948, Lake.Name, $"North is up. Depth in {(Units.Metric ? "metres" : "feet")}"); Shut(); var me = new System.Numerics.Vector2(g.Walker.Feet.x, g.Walker.Feet.z); if (metricMap != Units.Metric || mapOf != Lake.Water) { whole = near = null; metricMap = Units.Metric; mapOf = Lake.Water; }
            var ahead = g.Walker.Eye.transform.forward; var middle = me + new System.Numerics.Vector2(ahead.x, ahead.z) * 16;
            if (wide) { if (whole == null) whole = new Chart(MapWide, MapHigh, default, (Lake.High ? 135f : Lake.Runs ? 410f : 330f) / MapWide, Units.Metric); } else if (near == null || System.Numerics.Vector2.Distance(near.Middle, middle) > 9) near = new Chart(MapWide, MapHigh, middle, (Lake.High ? 80f : 110f) / MapWide, Units.Metric);
            var c = shown = wide ? whole : near; c.Draw(S.Rig.Depth, me, g.Trip.Reach); if (sheet == null) sheet = new Texture2D(MapWide, MapHigh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; sheet.LoadRawTextureData(c.Pixels); sheet.Apply(false);
            Ui.Press(box, tr, -340, -32, 170, 42, "Around you", () => { wide = false; Draw(); g.Sound.Click(); }, !wide); Ui.Press(box, tr, -164, -32, 170, 42, Ui.At("Whole lake", "Whole lake", "Whole river"), () => { wide = true; Draw(); g.Sound.Click(); }, wide);

            // The colors, from the shore to the deepest place.
            int n = c.Levels.Length; string Say(float m) => Units.Metric ? $"{m:0.#}" : $"{Mathf.RoundToInt(m * 3.2808f)}"; const float patch = 71;
            for (int i = 0; i <= n; i++) { var b = Chart.Band(i, n); var q = Ui.Panel(box, tr, -45 - (n - i) * patch, -86, patch, 26, new Color(b.X, b.Y, b.Z), false); Ui.Label(q.transform, mid, 0, 0, patch, 26, i == n ? Say(c.Levels[n - 1]) + "+" : $"{(i == 0 ? "0" : Say(c.Levels[i - 1]))}-{Say(c.Levels[i])}", 17, i < 4 ? new Color(0.03f, 0.11f, 0.17f) : Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold); }

            var o = new GameObject("map"); mapAt = Ui.Place(o, box, low, 0, 74, MapWide, MapHigh); o.AddComponent<RawImage>().texture = sheet; var m = mapAt;
            Vector2 At(float x, float z) { var p = c.Point(new System.Numerics.Vector2(x, z)); return new Vector2(p.X - MapWide / 2f, p.Y - MapHigh / 2f); } bool In(Vector2 p, float edge = 0) => Mathf.Abs(p.x) < MapWide / 2f - edge && Mathf.Abs(p.y) < MapHigh / 2f - edge;
            foreach (var k in c.Marks) { var t = Ui.Label(m, mid, k.At.X - MapWide / 2f, k.At.Y - MapHigh / 2f, 50, 24, Say(c.Levels[k.Level]), 17, k.Level < 4 ? new Color(0.03f, 0.11f, 0.17f) : Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold); t.rectTransform.localRotation = Quaternion.Euler(0, 0, k.Turn); }
            void Name(string s, float x, float z) { var p = At(x, z); if (wide) p.y = Mathf.Clamp(p.y, -MapHigh / 2f + 22, MapHigh / 2f - 22); if (!In(p, 20)) return; var t = Ui.Shadowed(Ui.Label(m, mid, p.x, p.y, 260, 30, s, 21, Ui.Paper, TextAnchor.MiddleCenter, Ui.Slant)); float room = MapWide / 2f - t.preferredWidth / 2 - 10; t.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -room, room), p.y); }
            if (Lake.High) { void By(string s, float angle, float off) { var p = Lake.ShorePoint(angle); p *= 1 + off / p.Length(); Name(s, p.X, p.Y); } By("The Wall", 1.5f, 5); By("Gravel fan", 3.05f, 5); By("Wet meadow", -0.5f, 5); By("The Granite", -1.35f, 9); Name("Packer", g.Land.Hut.x, g.Land.Hut.z); if (g.Land.Camped) Name("Your tent", g.Land.Own.x, g.Land.Own.z); }
            else if (Lake.Runs) { void By(string s, float x, float across) { var p = River.At(x, across); Name(s, p.X, p.Y); } if (wide) { By("Riffle", -165, -26); By("The Run", -110, 26); By("Bend Pool", -40, 26); By("Back eddy", -72, -30); By("Tail-out", 20, -26); By("Gravel bar", 96, -28); By("Side channel", 98, 40); By("Log jam", 58, 24); By("Lower run", 172, -26); } Name("Outfitter", g.Land.Hut.x, g.Land.Hut.z); }
            else { var bay = Lake.ShorePoint(3.14f); var cliff = Lake.ShorePoint(1.45f); var creek = Lake.ShorePoint(0.1f); Name("Lily Bay", bay.X * 1.13f, bay.Y); Name("The Cliffs", cliff.X, cliff.Y * 1.16f); Name("Creek mouth", creek.X * 1.17f, creek.Y); if (wide) Name("Dock", Lake.DockStart.X - 11, Lake.DockStart.Y - 1); Name("Hut", g.Land.Hut.x, g.Land.Hut.z); }
            if (g.Boat != null && !g.Aboard) { var p = At(g.Boat.At.X, g.Boat.At.Y); if (In(p, 8)) { var hull = Ui.Panel(m, mid, p.x, p.y, g.Boat.Tube ? 10 : 8, g.Boat.Tube ? 11 : 22, g.Boat.Tube ? new Color(0.45f, 0.56f, 0.28f) : new Color(0.62f, 0.42f, 0.22f)); hull.rectTransform.localRotation = Quaternion.Euler(0, 0, -g.Boat.Head * Mathf.Rad2Deg); } }
            foreach (var f in S.Net.Where(f => f.Class >= 2)) { var p = At(f.X, f.Z); if (In(p, 6)) Ui.Panel(m, mid, p.x, p.y, 10, 10, Ui.Gold); }
            if (g.Trip.Doing == Doing.Waiting) { var p = At(g.Trip.Float.X, g.Trip.Float.Z); if (In(p, 8)) { Ui.Panel(m, mid, p.x, p.y, 16, 16, Color.white); Ui.Panel(m, mid, p.x, p.y, 10, 10, Ui.Float); } }
            var here = At(me.X, me.Y); if (In(here, 8)) { var mark = Ui.Panel(m, mid, here.x, here.y, 17, 17, Color.white); Ui.Panel(mark.transform, mid, 0, 0, 11, 11, Ui.Float); var tip = Ui.Panel(mark.transform, new Vector2(0.5f, 0), 0, 9, 5, 24, Color.white, false); tip.rectTransform.pivot = new Vector2(0.5f, 0); mark.rectTransform.localRotation = Quaternion.Euler(0, 0, -g.Walker.Yaw); }
            under = Ui.Label(box, bl, 45, 40, 1290, 28, "", 21, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(box, bl, 45, 12, 1290, 26, $"<color=#FA7A28>Orange line</color>: your hook, set {Units.Deep(S.Rig.Depth)} deep, touches the bed here.    Broken circle: longest cast.    Cross: drowned tree.    Green: plants.    Gold: fine catches.", 18, Ui.Quiet); Point();
        }

        /// <summary>Says how deep it is under the mouse, or else at the float.</summary>
        void Point()
        {
            if (under == null || shown == null) return; var mouse = UnityEngine.InputSystem.Mouse.current; string text = "Move the mouse over the water to read its depth.";
            string Read(System.Numerics.Vector2 p, string what) { float d = Lake.Depth(p); if (d <= 0) return "Land"; string bed = Lake.BottomAt(p.X, p.Y).ToString().ToLowerInvariant(); float far = System.Numerics.Vector2.Distance(p, new System.Numerics.Vector2(g.Walker.Feet.x, g.Walker.Feet.z)); return $"{what}: {Units.Deep(d)} deep, {bed}{(Lake.Weed(p.X, p.Y) > 0.5f ? " with plants" : "")}, {Units.Far(far)} away"; }
            if (mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(mapAt, mouse.position.ReadValue(), null, out var at) && Mathf.Abs(at.x) < MapWide / 2f && at.y > 0 && at.y < MapHigh) text = Read(shown.Place(at.x + MapWide / 2f, at.y), "Here");
            else if (g.Trip.Doing == Doing.Waiting) text = Read(new System.Numerics.Vector2(g.Trip.Float.X, g.Trip.Float.Z), "At your float"); if (under.text != text) under.text = text;
        }

        /// <summary>Draws every page with everything on it that can be chosen, one after the other, and gives back all words on them, for <see cref="Tour"/>.</summary>
        public List<string> Words()
        {
            var all = new List<string>(); void Hear() { foreach (var t in root.GetComponentsInChildren<Text>(true)) all.Add(t.text); } void See(Page p, int k = 0) { Open(p, k); Hear(); }
            See(Page.Title); See(Page.Pause); See(Page.Tackle); See(Page.Friends); See(Page.Settings); if (g.Trip.InHand != null) See(Page.Catch);
            foreach (int i in pages) if (i != 7 || Lake.Water == 0) { See(Page.Hut, i); if (i > 0 && i < 5 || i == Case) foreach (var one in Shelves().SelectMany(q => q).ToList()) { Eyed = one.Id; Draw(); Hear(); } }
            for (int i = 0; i < Species.All.Length; i++) { book = 0; See(Page.Journal, i); } for (int i = 1; i < 4; i++) { book = i; See(Page.Journal); } book = 0; Close(); return all;
        }

        /// <summary>The card of the fish in the hand, and the button that lets it hang in mid-air.</summary>
        public RectTransform Card => Now == Page.Catch ? box : null;

        void InHand()
        {
            bool aloft = g.Aloft.On; g.Aloft.Lay(root, 640); if (aloft) { var tips = Ui.Shadowed(Ui.Label(root, bl, 0, 26, root.rect.width - 640, 30, "Drag to turn it     Wheel: closer     Double click: side view     V or Esc: back to the hands", 20, Ui.Paper, TextAnchor.MiddleCenter)); tips.color = new Color(0.93f, 0.92f, 0.87f, 0.85f); }
            var c = g.Trip.InHand; var s = c.Species; bool again = c.Was > 0; bool marks = Save.Marks(c); float down = (again ? Prices.On ? 66 : 56 : 0) - (Prices.On ? 0 : 34), pays = Save.MarkPays(c); box = Ui.Panel(root, rm, -90, 0, 520, 718 + down, Ui.Dark).rectTransform; var gold = c.Class == 3 ? Ui.Gold : c.Class == 2 ? Ui.Good : Ui.Quiet;
            Ui.Label(box, tl, 40, -34, 440, 50, c.Called ?? s.Name, 38, c.Called != null ? Ui.Gold : Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(box, tl, 41, -80, 440, 30, c.Called != null ? $"{s.Name},  {s.Latin}" : s.Latin, 21, Ui.Quiet, TextAnchor.UpperLeft, Ui.Slant); Ui.Label(box, tl, 41, -114, 440, 30, Catch.Classes[c.Class] + (g.Record ? ", your heaviest so far" : ""), 22, gold, TextAnchor.UpperLeft, Ui.Bold);
            void Row(int i, string a, string b) { Ui.Label(box, tl, 41, -170 - i * 34, 200, 30, a, 21, Ui.Quiet); Ui.Label(box, tl, 180, -170 - i * 34, 300, 30, b, 21, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); }
            Row(0, "Weight", Units.Weight(c.Weight)); Row(1, "Length", Units.Size(c.Length)); if (Prices.On) Row(2, "Market", Units.Money(c.Price)); Row(Prices.On ? 3 : 2, "Caught at", $"{Sky.Clock(c.Hours)}, {Units.Deep(c.Depth)} deep");
            if (again) Ui.Label(box, tl, 41, Prices.On ? -318 : -284, 440, 60, $"You know this fish: you let it go {Ago(c.Hours - c.Since)}, at {Units.Weight(c.Was)}." + (Prices.On ? $" The lodge paid {Units.Money(g.Read)} for that." : ""), 20, Ui.Gold); Ui.Label(box, tl, 41, -326 - down, 440, 170, s.Fact, 20, Ui.Paper).lineSpacing = 1.12f; bool full = S.Net.Count >= Save.NetHolds, back = Species.Find(c.Kind).Back;
            Ui.Label(box, bl, 41, 164, 440, 52, !marks ? (Prices.On ? "Too small to be marked or to be worth much. Let it grow." : "Too small to be marked. Let it grow.") : Prices.On ? $"Marked and let go it brings {Units.Money(pays)} now, and you may meet it again, heavier." : "Marked and let go, you may meet it again, heavier.", 19, Ui.Paper); Ui.Press(box, bl, 40, 104, 440, 48, aloft ? "Back to the hands (V)" : "Look closer (V)", () => g.Hang(!aloft), false, true, 21);
            Ui.Press(box, bl, 40, 36, 214, 56, back ? "Goes back" : full ? "Net is full" : "Keep (K)", () => g.Keep(true), true, !full && !back, 22); Ui.Press(box, br, -40, 36, 214, 56, marks ? "Mark, let go (R)" : "Let go (R)", () => g.Keep(false), false, true, 22);
        }
    }
}
