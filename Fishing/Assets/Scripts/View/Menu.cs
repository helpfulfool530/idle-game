using System;
using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    public enum Page { None, Title, Pause, Tackle, Hut, Journal, Map, Catch, Friends }

    /// <summary>The screens that stop the fishing: tackle box, hut, journal, map, the fish in the hand and the settings.</summary>
    public sealed class Menu
    {
        readonly Game g; readonly RectTransform root; RectTransform box; public Page Now; int tab; string pick = "rod"; string note = "";
        static readonly Vector2 tl = new Vector2(0, 1), tr = new Vector2(1, 1), mid = new Vector2(0.5f, 0.5f), low = new Vector2(0.5f, 0), br = new Vector2(1, 0), bl = new Vector2(0, 0), rm = new Vector2(1, 0.5f);
        Save S => g.Save;

        public Menu(Game game) { g = game; root = Ui.Screen("menu", 5); }

        public void Open(Page p, int at = 0) { Now = p; tab = at; note = ""; Draw(); g.Sound.Click(); }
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
            switch (Now) { case Page.Title: Title(false); break; case Page.Pause: Title(true); break; case Page.Tackle: Tackle(); break; case Page.Hut: Hut(); break; case Page.Journal: Journal(); break; case Page.Map: Map(); break; case Page.Catch: InHand(); break; case Page.Friends: Friends(); break; }
        }

        void Title(bool pause)
        {
            var veil = Ui.Panel(root, mid, 0, 0, 6000, 3000, new Color(0, 0, 0, pause ? 0.45f : 0.18f), false); veil.raycastTarget = true; box = Ui.Panel(root, new Vector2(0, 0.5f), 110, 0, 620, 880, Ui.Dark).rectTransform;
            Ui.Label(box, tl, 44, -40, 540, 60, Lake.Name, 48, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(box, tl, 46, -104, 540, 30, pause ? $"Day {Sky.Day(S.Hours) + 1}, {Sky.Clock(S.Hours)}" : "Float fishing in the Cascade foothills", 23, Ui.Quiet);
            Ui.Press(box, tl, 44, -160, 532, 60, pause ? "Back to the lake" : S.Journal.Count > 0 ? "Go on fishing" : "Go fishing", () => g.CloseMenu(), true, true, 25);
            float y = -256; Ui.Slide(box, 46, y, 530, "Sound", AudioListener.volume, 0, 1, v => { AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }, v => $"{v * 100:0}%"); Ui.Slide(box, 46, y - 44, 530, "Mouse", Keys.Sensitivity, 0.2f, 3, v => { Keys.Sensitivity = v; PlayerPrefs.SetFloat("mouse", v); }, v => $"{v:0.0}");
            Ui.Label(box, tl, 46, y - 92, 200, 28, "Measures", 20, Ui.Paper); Ui.Press(box, tl, 246, y - 88, 158, 36, "Pounds, feet", () => { Units.Metric = false; PlayerPrefs.SetInt("metric", 0); Draw(); }, !Units.Metric, true, 18); Ui.Press(box, tl, 414, y - 88, 162, 36, "Kilograms, metres", () => { Units.Metric = true; PlayerPrefs.SetInt("metric", 1); Draw(); }, Units.Metric, true, 18);
            Ui.Label(box, tl, 46, y - 138, 200, 28, "Picture", 20, Ui.Paper); string[] q = { "Fast", "Good", "Best" }; for (int i = 0; i < 3; i++) { int k = i; Ui.Press(box, tl, 246 + i * 112, y - 134, 106, 36, q[i], () => { g.Quality(k); Draw(); }, g.Look == k, true, 18); }
            Ui.Label(box, tl, 46, y - 196, 530, 260, "W A S D   Walk,  Shift to run\nLeft button   Hold and release to cast. Hold to wind in\nRight button   Strike, and raise the rod in a fight\nWheel   Friction brake\nX / Z   Hook deeper or shallower\nSpace   Landing net      G   Groundbait\nV   Look closer      F   Head lamp\nT   Tackle    J   Journal    M   Depth map    E   Hut", 20, Ui.Quiet).lineSpacing = 1.18f;
            Ui.Press(box, bl, 44, 98, 532, 48, "Fish with friends", () => Open(Page.Friends)); Ui.Press(box, bl, 44, 40, 532, 48, "Save and leave the game", () => g.Quit());
        }

        // ---- friends ----

        string typed = "";

        /// <summary>Draws the page again when something has changed by itself, as when a friend arrives.</summary>
        public void Refresh() { if (Now == Page.Map) Point(); if (Now != Page.Friends) return; string state = $"{g.Company.On} {g.Company.Joining} {g.Company.Asking} {g.Company.FarCode} {g.Company.FarTrouble} {g.Company.Trouble} {string.Join(",", g.Company.Names)}"; if (state == friendsState) return; friendsState = state; Draw(); }
        string friendsState;

        void Friends()
        {
            var c = g.Company; Sheet(1000, 640, "Fish with friends", "Up to four anglers on one lake. Everybody keeps their own tackle, money and fish."); Shut();
            if (c.On && !c.Joining)
            {
                Ui.Label(box, tl, 46, -140, 900, 34, c.Hosting ? "Your lake is open" : "You are at a friend's lake", 26, Ui.Good, TextAnchor.UpperLeft, Ui.Bold); var names = c.Names.ToList(); Ui.Label(box, tl, 46, -180, 900, 30, names.Count == 0 ? "Nobody else is here yet." : "With you: " + string.Join(", ", names), 22, Ui.Paper);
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
            var rows = new[] { ("rod", "Rod", rod.Kind.Name), ("reel", "Reel", reel.Kind.Name), ("line", "Main line", $"{reel.Line.Name}, {Units.Far(reel.LineLeft)}"), ("float", "Float", g.Trip.LostFloat ? "None" : rig.Float.Name), ("leader", "Leader", g.Trip.LostHook ? "None" : rig.Leader.Name), ("hook", "Hook", g.Trip.LostHook ? "None" : rig.Hook.Name), ("bait", "Bait", Shop.Baits.First(b => (int)b.Bait == rig.Bait).Name), ("depth", "Depth", Units.Deep(rig.Depth)) };
            for (int i = 0; i < rows.Length; i++)
            {
                var (id, name, what) = rows[i]; var p = Ui.Panel(box, tl, 40, -132 - i * 76, 470, 68, pick == id ? new Color(0.95f, 0.47f, 0.18f, 0.20f) : Ui.Row); p.raycastTarget = true; var b = p.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { pick = id; Draw(); g.Sound.Click(); });
                Ui.Label(p.transform, tl, 18, -9, 200, 24, name, 18, Ui.Quiet); Ui.Label(p.transform, tl, 18, -31, 440, 30, what, 23, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold);
            }
            float most = Shop.Holds(rod, reel, rig.Leader, rig.Hook); Ui.Label(box, tl, 44, -744, 1150, 30, $"This tackle holds a fish of about {Units.Weight(most)} in steady hands. With skill, one twice as heavy can be landed.", 19, Ui.Gold);
            float y = -132; void Choice(string title, string about, bool used, bool can, Action use)
            {
                var p = Ui.Panel(box, tl, 540, y, 660, 68, Ui.Row); Ui.Label(p.transform, tl, 18, -9, 520, 28, title, 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 18, -36, 520, 26, about, 18, Ui.Quiet);
                if (used) Ui.Label(p.transform, rm, -18, 0, 110, 40, "In use", 19, Ui.Float, TextAnchor.MiddleRight, Ui.Bold); else Ui.Press(p.transform, rm, -14, 0, 110, 42, "Use", () => { use(); g.Tied(); Draw(); g.Sound.Click(); }, false, can && free); y -= 74;
            }
            switch (pick)
            {
                case "rod": for (int i = 0; i < S.Rods.Count; i++) { int k = i; var r = S.Rods[i]; Choice(r.Kind.Name, RodWords(r.Kind) + (r.Broken ? ", broken" : $", wear {Wear(Mathf.Max(r.Blank, r.Guides))}"), S.Rod == i, !r.Broken, () => S.Rod = k); } break;
                case "reel": for (int i = 0; i < S.Reels.Count; i++) { int k = i; var r = S.Reels[i]; Choice(r.Kind.Name, $"Holds {Units.Pull(r.MaxBrake)}, {r.Line.Name}" + (r.Broken ? ", broken" : $", wear {Wear(Mathf.Max(r.Gears, r.Brake, r.Bearings))}"), S.Reel == i, !r.Broken, () => S.Reel = k); } break;
                case "line": Ui.Label(box, tl, 542, y, 650, 200, $"{reel.Line.Name} breaks at {Units.Pull(reel.Line.Strength)} when new. Now it holds about {Units.Pull(reel.LineLoad)}.\n{Units.Far(reel.LineLeft)} are left on the spool.\n\nFresh line is wound on at the hut.", 21, Ui.Paper); break;
                case "float": foreach (var f in Shop.Floats) if (S.Has(f.Id) > 0 || rig.FloatId == f.Id) Choice(f.Name, $"{S.Has(f.Id)} in the box. {f.Note}", rig.FloatId == f.Id && !g.Trip.LostFloat, S.Has(f.Id) > 0, () => { if (!g.Trip.LostFloat) S.Add(rig.FloatId, 1); S.Use(f.Id); rig.FloatId = f.Id; g.Trip.LostFloat = false; }); break;
                case "leader": foreach (var f in Shop.Lines) if (S.Has(f.Id) > 0 || rig.LeaderId == f.Id) Choice(f.Name, $"{S.Has(f.Id)} in the box. Breaks at {Units.Pull(f.Strength)}. {(f.Thick < 0.13f ? "Hard to see." : f.Thick < 0.2f ? "Shy fish may notice it." : "Easy to see in clear water.")}", rig.LeaderId == f.Id && !g.Trip.LostHook, S.Has(f.Id) > 0, () => { if (!g.Trip.LostHook) S.Add(rig.LeaderId, 1); S.Use(f.Id); rig.LeaderId = f.Id; if (g.Trip.LostHook && S.Use(rig.HookId)) g.Trip.LostHook = false; }); break;
                case "hook": foreach (var f in Shop.Hooks) if (S.Has(f.Id) > 0 || rig.HookId == f.Id) Choice(f.Name, $"{S.Has(f.Id)} in the box. Gape {f.Gape:0.#} mm, bends at {Units.Pull(f.Strength)}.", rig.HookId == f.Id && !g.Trip.LostHook, S.Has(f.Id) > 0, () => { if (!g.Trip.LostHook) S.Add(rig.HookId, 1); S.Use(f.Id); rig.HookId = f.Id; if (g.Trip.LostHook && S.Use(rig.LeaderId)) g.Trip.LostHook = false; g.Trip.Baited = false; }); break;
                case "bait": foreach (var f in Shop.Baits) if (S.Has(f.Id) > 0 || rig.Bait == (int)f.Bait) Choice(f.Name, $"{S.Has(f.Id)} in the tin", rig.Bait == (int)f.Bait, S.Has(f.Id) > 0, () => { rig.Bait = (int)f.Bait; g.Trip.Baited = false; }); break;
                default: Ui.Slide(box, 542, y - 6, 650, "Float to hook", rig.Depth, 0.3f, 6, v => { if (free) rig.Depth = Mathf.Round(v * 20) / 20; }, v => Units.Deep(Mathf.Round(v * 20) / 20)); Ui.Label(box, tl, 542, y - 60, 640, 200, "When the hook hangs deeper than the water, its weights lie on the bottom and the float lies flat. Then make it shallower, a little at a time, until the float stands up: now the bait just touches the bottom.", 21, Ui.Quiet); break;
            }
        }

        static string RodWords(Rod r) => $"{Units.Deep(r.Length)}, lifts {Units.Pull(r.Load)}, casts {r.CastMin:0} to {r.CastMax:0} g";
        static string Wear(float w) => w < 0.12f ? "none to speak of" : w < 0.35f ? "slight" : w < 0.65f ? "marked" : "heavy";

        // ---- the hut ----

        void Hut()
        {
            Sheet(1360, 860, "The hut", $"{Units.Money(S.Money)} in the tin"); Shut(); string[] tabs = { "Sell fish", "Bait and hooks", "Lines and floats", "Rods and reels", "Repairs", "Rest" };
            for (int i = 0; i < tabs.Length; i++) { int k = i; Ui.Press(box, tl, 40 + i * 214, -122, 206, 44, tabs[i], () => { tab = k; note = ""; Draw(); g.Sound.Click(); }, tab == i); }
            float x = 40, y = -190; if (note != "") Ui.Label(box, bl, 44, 26, 1200, 30, note, 21, Ui.Gold);
            void Next(float h) { y -= h; if (y < -760) { y = -190; x += 648; } }
            void Good(string title, string about, float price, Action buy, string word = "Buy", float w = 632)
            {
                var p = Ui.Panel(box, tl, x, y, w, 62, Ui.Row); Ui.Label(p.transform, tl, 16, -7, w - 170, 28, title, 21, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 16, -33, w - 170, 24, about, 17, Ui.Quiet);
                Ui.Press(p.transform, rm, -10, 0, 142, 42, $"{word} {Units.Money(price)}", () => { if (!S.Pay(price)) return; buy(); g.Store(); Draw(); g.Sound.Coin(); }, false, S.Money + 0.001f >= price, 18); Next(68);
            }
            switch (tab)
            {
                case 0: Sell(); break;
                case 1:
                    foreach (var b in Shop.Baits) { var k = b; Good(b.Name, $"{b.Pieces} pieces. You have {S.Has(b.Id)}.", b.Price, () => S.Add(k.Id, k.Pieces)); }
                    Good("Groundbait", $"{Shop.FeedBalls} balls of crumb, corn and worm. You have {S.Has("feed")}.", Shop.FeedPrice, () => S.Add("feed", Shop.FeedBalls)); x = 688; y = -190;
                    foreach (var h in Shop.Hooks) { var k = h; Good($"{h.Name}, five", $"Gape {h.Gape:0.#} mm, bends at {Units.Pull(h.Strength)}. You have {S.Has(h.Id)}.", h.Price * 5, () => S.Add(k.Id, 5)); }
                    break;
                case 2:
                    var reel = S.Reels[S.Reel];
                    foreach (var m in Shop.Lines)
                    {
                        var k = m; var p = Ui.Panel(box, tl, x, y, 632, 54, Ui.Row); Ui.Label(p.transform, tl, 16, -5, 340, 26, m.Name, 20, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 16, -29, 340, 22, $"Breaks at {Units.Pull(m.Strength)}. {S.Has(m.Id)} leaders.", 16, Ui.Quiet);
                        Ui.Press(p.transform, rm, -150, 0, 134, 38, $"Leader {Units.Money(m.LeaderPrice)}", () => { if (!S.Pay(k.LeaderPrice)) return; S.Add(k.Id, 1); g.Store(); Draw(); g.Sound.Coin(); }, false, S.Money >= m.LeaderPrice, 17); Ui.Press(p.transform, rm, -10, 0, 134, 38, $"Spool {Units.Money(m.Price)}", () => { if (!S.Pay(k.Price)) return; reel.FillLine(k); note = $"{k.Name} is on the {reel.Kind.Name}, {Units.Far(reel.LineLeft)}."; g.Store(); Draw(); g.Sound.Coin(); }, false, S.Money >= m.Price && g.Trip.Doing == Doing.Ready, 17); y -= 59;
                    }
                    x = 688; y = -190; foreach (var f in Shop.Floats) { var k = f; Good(f.Name, $"{f.Note} You have {S.Has(f.Id)}.", f.Price, () => S.Add(k.Id, 1)); } break;
                case 3:
                    foreach (var r in Shop.Rods) if (r.Price > 0) { var k = r; Good(r.Name, $"{RodWords(r)}.", r.Price, () => { S.Rods.Add(new OwnRod { Id = k.Id }); note = $"{k.Name} is yours. Choose it in the tackle box (T)."; }); }
                    x = 688; y = -190; foreach (var r in Shop.Reels) if (r.Price > 0) { var k = r; Good(r.Name, $"Brake {Units.Pull(r.Brake)}, {r.Turn:0} cm a turn. Comes with {Shop.Find(Shop.Lines, r.LineId).Thick:0.00} mm line.", r.Price, () => { var o = new OwnReel { Id = k.Id }; o.FillLine(Shop.Find(Shop.Lines, k.LineId)); S.Reels.Add(o); note = $"{k.Name} is yours. Choose it in the tackle box (T)."; }); } break;
                case 4:
                    foreach (var r in S.Rods) { var k = r; if (r.Broken) { Good(r.Kind.Name, "Broken. A new tip section is spliced in.", 4 + r.Kind.Price * 0.35f, () => { k.Broken = false; k.Blank = Mathf.Min(0.95f, k.Blank + 0.15f); }, "Splice"); continue; } Good(r.Kind.Name, $"Blank wear {Wear(r.Blank)}, which cannot be mended. Guides {Wear(r.Guides)}.", r.MendPrice, () => k.Guides = 0, "Mend"); }
                    x = 688; y = -190; foreach (var r in S.Reels) { var k = r; Good(r.Kind.Name, $"{(r.Broken ? "Broken gears. " : "")}Gears {Wear(r.Gears)}, brake {Wear(r.Brake)}, grease {Wear(r.Grease)}.", r.MendPrice, () => { k.Gears = k.Bearings = k.Brake = k.Grease = 0; k.Broken = false; }, "Service"); } break;
                default:
                    Ui.Label(box, tl, 44, -196, 900, 90, $"It is {Sky.Clock(S.Hours)}. Sleep or wait by the stove, and the lake goes on without you.", 23, Ui.Paper); float hour = (float)Sky.HourOfDay(S.Hours); var until = new[] { ("First light", 5.2f), ("Morning", 8), ("Noon", 12), ("Afternoon", 16), ("Evening", 19.2f), ("Night", 22.5f) };
                    for (int i = 0; i < until.Length; i++) { var (name, h) = until[i]; float wait = Mathf.Repeat(h - hour, 24); if (wait < 0.3f) wait += 24; Ui.Press(box, tl, 44 + i % 3 * 300, -260 - i / 3 * 86, 284, 72, $"{name}, {Sky.Clock(h)}", () => { g.Rest(wait); Draw(); }); }
                    break;
            }
        }

        void Sell()
        {
            float y = -190; var groups = S.Net.GroupBy(c => c.Kind).OrderByDescending(q => q.Sum(c => c.Price)).ToList(); Ui.Label(box, tl, 44, y, 500, 30, S.Net.Count == 0 ? "The keepnet is empty." : $"In the keepnet: {S.Net.Count} of {Save.NetHolds}", 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); y -= 40;
            void Give(IEnumerable<Catch> which) { float sum = 0; int n = 0; foreach (var c in which.OrderBy(c => c.Weight).ToList()) { sum += S.Sell(c); n++; } note = $"{n} fish brought {Units.Money(sum)}."; g.Store(); Draw(); g.Sound.Coin(); }
            foreach (var q in groups.Take(9))
            {
                var p = Ui.Panel(box, tl, 40, y, 760, 54, Ui.Row); var all = q.ToList(); Ui.Label(p.transform, tl, 16, 0, 330, 54, $"{Species.Find(q.Key).Name}", 21, Ui.Paper, TextAnchor.MiddleLeft, Ui.Bold); Ui.Label(p.transform, tl, 300, 0, 250, 54, $"{all.Count},  {Units.Weight(all.Sum(c => c.Weight))}", 19, Ui.Quiet, TextAnchor.MiddleLeft); Ui.Press(p.transform, rm, -8, 0, 170, 40, $"Sell {Units.Money(all.Sum(c => c.Price))}", () => Give(all), false, true, 18); y -= 60;
            }
            if (S.Net.Count > 0) Ui.Press(box, tl, 40, y - 8, 760, 50, $"Sell everything, {Units.Money(S.Net.Sum(c => c.Price))} or more", () => Give(S.Net.ToList()), true);
            Ui.Label(box, tl, 850, -190, 470, 30, "The lodge kitchen wants today", 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); y = -232;
            foreach (var o in S.Orders) { var p = Ui.Panel(box, tl, 846, y, 474, 88, Ui.Row); Ui.Label(p.transform, tl, 16, -10, 440, 28, $"{o.Count} {Species.Find(o.Kind).Name.ToLowerInvariant()}", 21, o.Done >= o.Count ? Ui.Good : Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(p.transform, tl, 16, -38, 440, 50, $"{Units.Weight(o.AtLeast)} or heavier, {Units.Money(o.Pays)} each\n{(o.Done >= o.Count ? "Delivered" : $"{o.Done} of {o.Count} delivered")}", 18, Ui.Quiet); y -= 96; }
            Ui.Label(box, tl, 850, y - 6, 470, 80, "Fish that fit an order are taken for it when you sell them.", 18, Ui.Quiet);
            y -= 62; Ui.Label(box, tl, 850, y, 470, 30, "Talk at the lodge", 22, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); y -= 36; foreach (var t in g.World.Shoals.Talk(g.World.Hours, g.World.Follows)) { var said = Ui.Label(box, tl, 850, y, 474, 50, t, 18, Ui.Quiet); y -= Mathf.Max(50, said.preferredHeight + 7); }
        }

        // ---- journal, map, catch ----

        void Journal()
        {
            int seen = S.Journal.Count(j => j.Caught > 0); Sheet(1400, 880, "Journal", $"{seen} of {Species.All.Length} kinds caught in this lake"); Shut();
            for (int i = 0; i < Species.All.Length; i++) { int k = i; var s = Species.All[i]; var j = S.Journal.Find(q => q.Kind == s.Id); bool known = j != null && j.Caught > 0; Ui.Press(box, tl, 40, -130 - i * 62, 380, 54, known ? s.Name : "Not caught yet", () => { tab = k; Draw(); g.Sound.Click(); }, tab == i, true, 20); }
            var a = Species.All[tab]; var b = S.Journal.Find(q => q.Kind == a.Id); bool have = b != null && b.Caught > 0;
            Ui.Label(box, tl, 460, -130, 880, 46, have ? a.Name : "An unknown fish", 34, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); if (have) Ui.Label(box, tl, 461, -172, 880, 30, a.Latin + (a.Native ? ",  native to the Pacific Northwest" : ",  brought here from elsewhere"), 21, Ui.Quiet, TextAnchor.UpperLeft, Ui.Slant);
            var picture = new GameObject("fish"); Ui.Place(picture, box, tl, 460, -214, 880, 300); var img = picture.AddComponent<RawImage>(); img.texture = g.Portrait(a.Id); img.color = have ? Color.white : new Color(0, 0, 0, 0.5f);
            if (have) { Ui.Label(box, tl, 462, -530, 430, 200, $"Caught {b.Caught}\nHeaviest {Units.Weight(b.Heaviest)}\nTrophy from {Units.Weight(a.Trophy)}\nMarket {Units.Money(a.Price * (Units.Metric ? 1 : 0.4536f))} a {(Units.Metric ? "kilogram" : "pound")}", 22, Ui.Paper).lineSpacing = 1.25f; Ui.Label(box, tl, 900, -530, 440, 260, a.Fact, 21, Ui.Paper).lineSpacing = 1.15f; }
            else Ui.Label(box, tl, 462, -530, 860, 120, "Other places, other hours and other baits bring other fish.", 22, Ui.Quiet);
        }

        const int MapWide = 1290, MapHigh = 740; Chart whole, near; Texture2D sheet; RectTransform mapAt; Text under; bool wide, metricMap; Chart shown;

        /// <summary>The bed of the lake in bands of depth: the water within a cast or two, or the whole lake.</summary>
        void Map()
        {
            Sheet(1380, 948, Lake.Name, $"North is up. Depth in {(Units.Metric ? "metres" : "feet")}"); Shut(); var me = new System.Numerics.Vector2(g.Walker.Feet.x, g.Walker.Feet.z); if (metricMap != Units.Metric) { whole = near = null; metricMap = Units.Metric; }
            var ahead = g.Walker.Eye.transform.forward; var middle = me + new System.Numerics.Vector2(ahead.x, ahead.z) * 16;
            if (wide) { if (whole == null) whole = new Chart(MapWide, MapHigh, default, 330f / MapWide, Units.Metric); } else if (near == null || System.Numerics.Vector2.Distance(near.Middle, middle) > 9) near = new Chart(MapWide, MapHigh, middle, 110f / MapWide, Units.Metric);
            var c = shown = wide ? whole : near; c.Draw(S.Rig.Depth, me, g.Trip.Reach); if (sheet == null) sheet = new Texture2D(MapWide, MapHigh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; sheet.LoadRawTextureData(c.Pixels); sheet.Apply(false);
            Ui.Press(box, tr, -340, -32, 170, 42, "Around you", () => { wide = false; Draw(); g.Sound.Click(); }, !wide); Ui.Press(box, tr, -164, -32, 170, 42, "Whole lake", () => { wide = true; Draw(); g.Sound.Click(); }, wide);

            // The colors, from the shore to the deepest place.
            int n = c.Levels.Length; string Say(float m) => Units.Metric ? $"{m:0.#}" : $"{Mathf.RoundToInt(m * 3.2808f)}"; const float patch = 71;
            for (int i = 0; i <= n; i++) { var b = Chart.Band(i, n); var q = Ui.Panel(box, tr, -45 - (n - i) * patch, -86, patch, 26, new Color(b.X, b.Y, b.Z), false); Ui.Label(q.transform, mid, 0, 0, patch, 26, i == n ? Say(c.Levels[n - 1]) + "+" : $"{(i == 0 ? "0" : Say(c.Levels[i - 1]))}-{Say(c.Levels[i])}", 17, i < 4 ? new Color(0.03f, 0.11f, 0.17f) : Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold); }

            var o = new GameObject("map"); mapAt = Ui.Place(o, box, low, 0, 74, MapWide, MapHigh); o.AddComponent<RawImage>().texture = sheet; var m = mapAt;
            Vector2 At(float x, float z) { var p = c.Point(new System.Numerics.Vector2(x, z)); return new Vector2(p.X - MapWide / 2f, p.Y - MapHigh / 2f); } bool In(Vector2 p, float edge = 0) => Mathf.Abs(p.x) < MapWide / 2f - edge && Mathf.Abs(p.y) < MapHigh / 2f - edge;
            foreach (var k in c.Marks) { var t = Ui.Label(m, mid, k.At.X - MapWide / 2f, k.At.Y - MapHigh / 2f, 50, 24, Say(c.Levels[k.Level]), 17, k.Level < 4 ? new Color(0.03f, 0.11f, 0.17f) : Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold); t.rectTransform.localRotation = Quaternion.Euler(0, 0, k.Turn); }
            void Name(string s, float x, float z) { var p = At(x, z); if (wide) p.y = Mathf.Clamp(p.y, -MapHigh / 2f + 22, MapHigh / 2f - 22); if (In(p, 20)) Ui.Shadowed(Ui.Label(m, mid, p.x, p.y, 260, 30, s, 21, Ui.Paper, TextAnchor.MiddleCenter, Ui.Slant)); }
            var bay = Lake.ShorePoint(3.14f); var cliff = Lake.ShorePoint(1.45f); var creek = Lake.ShorePoint(0.1f); Name("Lily Bay", bay.X * 1.13f, bay.Y); Name("The Cliffs", cliff.X, cliff.Y * 1.16f); Name("Creek mouth", creek.X * 1.17f, creek.Y); if (wide) Name("Dock", Lake.DockStart.X - 11, Lake.DockStart.Y - 1); Name("Hut", g.Land.Hut.x, g.Land.Hut.z);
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

        void InHand()
        {
            var c = g.Trip.InHand; var s = c.Species; box = Ui.Panel(root, rm, -90, 0, 520, 640, Ui.Dark).rectTransform; var gold = c.Class == 3 ? Ui.Gold : c.Class == 2 ? Ui.Good : Ui.Quiet;
            Ui.Label(box, tl, 40, -34, 440, 50, s.Name, 38, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); Ui.Label(box, tl, 41, -80, 440, 30, s.Latin, 21, Ui.Quiet, TextAnchor.UpperLeft, Ui.Slant); Ui.Label(box, tl, 41, -114, 440, 30, Catch.Classes[c.Class] + (g.Record ? ", your heaviest so far" : ""), 22, gold, TextAnchor.UpperLeft, Ui.Bold);
            void Row(int i, string a, string b) { Ui.Label(box, tl, 41, -170 - i * 34, 200, 30, a, 21, Ui.Quiet); Ui.Label(box, tl, 180, -170 - i * 34, 300, 30, b, 21, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); }
            Row(0, "Weight", Units.Weight(c.Weight)); Row(1, "Length", Units.Size(c.Length)); Row(2, "Market", Units.Money(c.Price)); Row(3, "Caught at", $"{Sky.Clock(c.Hours)}, {Units.Deep(c.Depth)} deep"); Ui.Label(box, tl, 41, -326, 440, 170, s.Fact, 20, Ui.Paper).lineSpacing = 1.12f; bool full = S.Net.Count >= Save.NetHolds;
            Ui.Label(box, bl, 41, 104, 440, 26, "Drag the fish with the mouse to turn it", 18, Ui.Quiet);
            Ui.Press(box, bl, 40, 36, 214, 56, full ? "Net is full" : "Keep (K)", () => g.Keep(true), true, !full, 22); Ui.Press(box, br, -40, 36, 214, 56, "Release (R)", () => g.Keep(false), false, true, 22);
        }
    }
}
