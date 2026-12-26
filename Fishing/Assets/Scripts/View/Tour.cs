using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>
    /// Plays the game from a list of steps, for tests without a person: Fishing -tour steps.txt -shots folder. One step a
    /// line, such as "hour 6", "dock 13 0 4" (metres along it, turn, look down), "shore 3.1 2 20 0" (angle around the lake, metres
    /// inland, turn, look down), "stand 0 -60 10 5", "wait 3", "cast 0.8", "fish 120", "open Hut 1", "keep 1", "shot name".
    /// With -save file it begins from a copy of that save.
    /// </summary>
    public sealed class Tour
    {
        readonly List<string[]> steps = new List<string[]>(); readonly string shots; public string Folder => shots; int at; float left, fishing, zoomed, strikeIn = -1, held; string shotName; int shotIn; public Keys Keys; float speed = 1; float worst, sum; int frames, caught, lost;
        /// <summary>The script itself keeps what it catches, so that no card stops it.</summary>
        public bool Plays => !cards && (fishing > 0 || playing > 0); bool cards, bare;
        /// <summary>A drag with the mouse is being tried, so the game must listen to it.</summary>
        public bool Drags { get; private set; } float raises; bool winds; float pulls; Camera peek; Vector3 peekAt; string peeked; int clicks; string bite; Vector2 tug, point; int tugs; float walks, rows, every, until; Vector2 oars; bool pulls_; string film; int films, filmed; float hears, told; float playing, played, far, late, most, least, seen, turnedFor, side = 1; string hand; Fight played_; float netting;

        Tour(string file, string shots) { this.shots = shots; Directory.CreateDirectory(shots); foreach (var l in File.ReadAllLines(file)) { var t = l.Trim(); if (t.Length > 0 && t[0] != '#') steps.Add(t.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)); } }

        public static Tour FromCommandLine()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-tour"), j = Array.IndexOf(a, "-shots"); if (i < 0 || i + 1 >= a.Length) return null; int k = Array.IndexOf(a, "-save"); return new Tour(a[i + 1], j > 0 && j + 1 < a.Length ? a[j + 1] : "shots") { Start = k > 0 && k + 1 < a.Length ? a[k + 1] : null };
        }

        /// <summary>The save to begin from, or nothing for a new one.</summary>
        public string Start { get; private set; }

        static float F(string[] s, int i, float other = 0) => i < s.Length && float.TryParse(s[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : other;

        public float Step(Game g, float dt)
        {
            Keys = new Keys(); float real = Time.unscaledDeltaTime; if (Time.frameCount > 30) { frames++; sum += real; worst = Mathf.Max(worst, real); if (real > 0.15f) Debug.Log($"TOUR a slow frame, {1000 * real:0} ms, at step {at}, {left:0.0} s left"); }
            if (bare) foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;   // Pictures without the writing.
            if (zoomed > 0) { zoomed -= real; Keys.Zoom = true; }
            if (shotIn > 0) { if (--shotIn == 0) { ScreenCapture.CaptureScreenshot(Path.Combine(shots, shotName + ".png")); left = 0.3f; } return 0.0001f; }
            if (peek != null) { var o = GameObject.Find(peeked.Length > 1 ? peeked : "finger2-2." + peeked); if (o != null) { var h = o.transform.position; var e = g.Walker.Eye.transform; var level = Quaternion.Euler(0, e.eulerAngles.y, 0); peek.transform.position = h + level * peekAt; peek.transform.LookAt(h + level * new Vector3(0.0f, -0.02f, 0)); } }
            if (netting > 0) { netting -= real; string whose = g.Company.NetFor; if (whose != null) { netting = 0; Keys.Net = true; Debug.Log("TOUR nets the fish of " + whose); } }
            if (films > 0 && (until -= real) <= 0) { ScreenCapture.CaptureScreenshot(Path.Combine(shots, $"{film}_{filmed++:00}.png")); films--; until = every; }
            if (tugs > 0) { int k = 14 - tugs--; var m = UnityEngine.InputSystem.Mouse.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>(); UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = new Vector2(Screen.width * 0.35f, Screen.height * 0.45f) + tug * Mathf.Clamp01(k / 12f), delta = k > 0 && k <= 12 ? tug / 12 : Vector2.zero, buttons = (ushort)(k < 13 ? 1 : 0) }); return dt; }
            if (hears > 0) { hears -= real; Keys = Keys.Read(g.Menu.Now != Page.None); if ((told -= real) < 0) { told = 0.2f; Debug.Log($"TOUR hears: page {g.Menu.Now}, {(g.Trip.InHand != null ? "a fish" : "nothing")} in the hands, net {g.Save.Net.Count}, {g.Aloft.Says}, brake {g.Save.Step} = {g.Save.Tight:0.00}, {(g.Trip.Doing == Doing.Fighting ? $"load {g.Trip.Fight.Load:0.00}, gives {g.Trip.Fight.Slip:0.00}, line {g.Trip.Fight.LineOut:0.0} m" : g.Trip.Doing.ToString())}, {(g.Trip.Biting ? "bites" : "quiet")}, dip {g.Trip.Dip:0.00}, bow {g.Trip.Bowed:0.0}, fish {(g.Trip.Doing == Doing.Fighting ? $"{g.Trip.Fight.Kind.Id} {g.Trip.Fight.Weight:0.0} kg {g.Trip.Fight.Mood} {Vector3.Distance(RodView.U(g.Trip.Fight.At), g.Walker.Feet):0.0} m off, {(g.Trip.Fight.Weak ? "weak" : "strong")}" : g.Trip.InHand != null ? $"{g.Trip.InHand.Kind} {g.Trip.InHand.Weight:0.0} kg in hand" : "none")}, feet {g.Walker.Feet.x:0.0} {g.Walker.Feet.z:0.0}, float {g.Trip.Float.X:0.0} {g.Trip.Float.Z:0.0}, clock {Sky.HourOfDay(g.World.Hours):0.00}, {g.Sound.Heard}, gaze {-g.Walker.Pitch:0} up {g.Walker.Yaw:0} round"); } return dt; }
            if (raises > 0) { raises -= real; Keys.Raise = true; Keys.Pull = winds; return dt; }
            if (clicks > 0) { clicks--; Mouse(clicks > 3 && clicks < 7); return dt; }
            if (pulls > 0) { pulls -= real; Keys.Pull = true; return dt; }
            if (rows > 0) { rows -= dt; Keys.Move = oars; Keys.Run = pulls_; return dt; }
            if (walks > 0) { walks -= real; Keys.Move = new Vector2(0, 1); return dt; }
            if (left > 0) { left -= real; return dt; }
            if (fishing > 0) { fishing -= dt * speed; Fish(g, dt); if (fishing <= 0) { Debug.Log($"TOUR fished: caught {caught}, lost {lost}, keepnet {g.Save.Net.Count}, money {g.Save.Money:0.00}"); speed = 1; Time.timeScale = 1; } return dt; }
            if (playing > 0) { playing -= dt; Play(g, dt); return dt; }
            if (held > 0) { held -= dt; Keys.Pull = held > 0; return dt; }
            if (at >= steps.Count) { Debug.Log($"TOUR done: {frames} frames, mean {1000 * sum / Mathf.Max(1, frames):0.0} ms, worst {1000 * worst:0} ms"); at = int.MaxValue - 1; Application.Quit(); return dt; } if (at > steps.Count) return dt;
            var s = steps[at++]; Debug.Log("TOUR " + string.Join(" ", s));
            switch (s[0])
            {
                case "hour": { float h = F(s, 1), now = (float)Core.Sky.HourOfDay(g.World.Hours); g.World.Pass(Mathf.Repeat(h - now, 24)); break; } case "days": g.World.Pass(24 * F(s, 1)); break;
                case "stand": g.Walker.Put(F(s, 1), F(s, 2), F(s, 3), F(s, 4, 4)); break; case "wait": left = F(s, 1, 1); break; case "shot": shotName = s[1]; shotIn = 4; break;
                case "dock": { var d = Lake.DockStart + Lake.DockDir * Mathf.Min(F(s, 1, 13), Lake.DockLength - 0.3f); g.Walker.Put(d.X, d.Y, Mathf.Atan2(Lake.DockDir.X, Lake.DockDir.Y) * Mathf.Rad2Deg + F(s, 2), F(s, 3, 4)); break; }
                case "shore": { float a = F(s, 1); var d = Lake.Shore(a, F(s, 2, 1)); var o = Lake.Runs ? River.Inward(d.X, d.Y) : -d; g.Walker.Put(d.X, d.Y, Mathf.Atan2(o.X, o.Y) * Mathf.Rad2Deg + F(s, 3), F(s, 4, 4)); break; }
                case "cast": held = Mathf.Max(0.05f, F(s, 1, 0.8f) * 1.25f); Keys.Pull = true; break; case "open": { var watch = System.Diagnostics.Stopwatch.StartNew(); g.Menu.Open((Page)Enum.Parse(typeof(Page), s[1]), (int)F(s, 2)); Debug.Log($"TOUR opens {string.Join(" ", s, 1, s.Length - 1)} in {watch.Elapsed.TotalMilliseconds:0} ms"); } Cursor.lockState = CursorLockMode.None; break; case "close": g.Menu.Close(); break;
                case "fish": fishing = F(s, 1, 60); caught = lost = 0; break; case "depth": g.Save.Rig.Depth = F(s, 1, 1.2f); break; case "bait": g.Save.Rig.Bait = (int)(Bait)Enum.Parse(typeof(Bait), s[1]); g.Trip.Baited = true; break; case "money": g.Save.Money = F(s, 1); break;
                case "folk": MateView.Shift = (int)F(s, 1); break; case "film": film = s[1]; films = (int)F(s, 2, 8); every = F(s, 3, 0.15f); until = 0; filmed = 0; break; case "raise": raises = F(s, 1, 1); winds = F(s, 2, 0) > 0; break; case "walk": walks = F(s, 1, 1); break; case "pull": pulls = F(s, 1, 1); break;
                // The mouse goes to a place on the screen, in parts of it from the lower left, and may click there.
                case "mouse": case "click": point = new Vector2(Screen.width * F(s, 1), Screen.height * F(s, 2)); clicks = s[0] == "click" ? 10 : 1; break;
                    // Looks at a hand from somewhere else: right, up and ahead of it, in metres, then the angle of view, and R for the right hand, or the name of something else: lure, float, bell, stick. Without numbers the player looks again.
                    case "peek": if (peek != null) UnityEngine.Object.Destroy(peek.gameObject); peek = null; if (s.Length > 3) { peek = new GameObject("peek").AddComponent<Camera>(); peek.depth = 20; peek.nearClipPlane = 0.02f; peek.farClipPlane = 3000; peek.fieldOfView = F(s, 4, 30); peekAt = new Vector3(F(s, 1), F(s, 2), F(s, 3)); peeked = s.Length > 5 ? s[5] : "L"; } break;
                case "state": { var t = g.Trip; var f = g.Walker.Feet; Debug.Log($"TOUR state: {t.Doing}, line out {t.LineOut:0.0}, float at {t.Float.X:0.0} {t.Float.Z:0.0} over {Lake.Depth(t.Float.X, t.Float.Z):0.00} m, feet at {f.x:0.0} {f.z:0.0}, rod {(g.Rod.Rested ? "on its rest" : "in hand")}"); break; }
                case "aloft": if (s.Length == 1) { Keys.Closer = true; break; } g.Hang(true); g.Aloft.Pose(F(s, 1), F(s, 2), F(s, 3, 1)); break; case "hears": hears = F(s, 1, 10); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; break; case "says": Debug.Log("TOUR " + g.Aloft.Says); break; case "drag": tug = new Vector2(F(s, 1), F(s, 2)); tugs = 14; Drags = true; break; case "strike": Keys.Raise = Keys.RaiseDown = true; break; case "lamp": Keys.Lamp = true; break; case "map": Keys.Map = true; break; case "bite": bite = s[1]; break; case "zoom": left = F(s, 1, 1); zoomed = left + 1; break; case "look": g.Quality((int)F(s, 1)); break; case "stats": Debug.Log($"TOUR frames {frames}, mean {1000 * sum / Mathf.Max(1, frames):0.0} ms, worst {1000 * worst:0} ms"); Debug.Log("TOUR saves go to " + Application.persistentDataPath); frames = 0; sum = worst = 0; break;
                // The lesson, the switches ("helps off"), and pages of the journal about fish that were never met: "tales 6" and "tags 14".
                // Reads every page: while nothing has a price, none may name an amount or speak of money, and while nothing is locked none may say so. "prices 1" and "locks 1" turn them on.
                case "prices": Prices.On = F(s, 1, 1) > 0; break; case "locks": Locks.On = F(s, 1, 1) > 0; break; case "amounts": { var all = g.Menu.Words(); var talk = new System.Text.RegularExpressions.Regex(@"\$|\b(money|price|prices|sell|sells|sold|buy|buys|bought|pay|pays|paid|market|hire|hired|rent|cheap|prize)\b|gives (this|the pass) to|kept for|sold to|lends its boats to|first become|make you one|shelf of the shop|behind the counter", System.Text.RegularExpressions.RegexOptions.IgnoreCase); var found = all.FindAll(w => talk.IsMatch(w)); Debug.Log($"TOUR amounts: {found.Count} of {all.Count} texts" + string.Concat(found.ConvertAll(w => "\nTOUR amount: " + w.Replace("\n", " / ")))); break; }
                case "gear": foreach (var k in Shop.Gear) if (k.Id == s[1] && !g.Save.Owns(k.Id)) { g.Save.Gear.Add(k.Id); g.Save.DayBegins(g.Save.OrderDay); g.Settle(); } break;   // Something that is bought once: "gear camp".
                case "blind": g.Eye.cullingMask = 0; foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.name != "portrait") c.cullingMask = 0; break;   // Nothing but the pages, for a computer whose card is busy.
                case "good": g.Menu.Eyed = s[1]; break;   // What the shop shows on its right side, before "open Hut 1" to 4.
                case "lesson": if (s.Length > 1) g.Lesson.Stop(); else g.Lesson.Begin(); break; case "helps": foreach (var h in Helps.All) h.On = s[1] != "off"; break; case "oneclick": Helps.OneClick.On = s[1] != "off"; break;
                case "tales": { int n = 0; foreach (var o in g.World.Shoals.All) if (o.Old && n < (int)F(s, 1, 6)) { g.Save.Learn(g.World, o, Clue.Place); if (n % 3 > 0) g.Save.Learn(g.World, o, Clue.Hour); if (n % 3 > 1) g.Save.Learn(g.World, o, Clue.Bait); if (n % 4 == 3) { var t = g.Save.About(o, g.World.Seed); t.Hooked = 3; t.Met = 1; t.Last = o.Kind.Trophy * 1.2f; t.When = g.World.Hours - 50; t.Kept = n == 7; } n++; } break; }
                case "water": g.Save.Pass = g.Save.River = true; g.Save.DayBegins(Core.Sky.Day(g.World.Hours)); g.Move(g.Save.Travel(g.World, (int)F(s, 1, 1))); break;   // 0 is the lake, 1 the tarn.
                case "cards": cards = F(s, 1, 1) > 0; break;   // The fish in hand gets its card also while the script fishes, as in the lesson.
                case "tags": for (int i = 0; i < (int)F(s, 1, 6); i++) { var k = Species.All[1 + i % (Species.All.Length - 1)]; g.Save.Tags.Add(new Tag { Kind = k.Id, Lake = g.World.Seed, First = k.Usual, Weight = k.Usual * (1 + 0.1f * (i % 4)), Free = g.World.Hours - 30 * (i + 1), Begun = 0, Times = 1 + i % 4, X = 5, Z = -40 }); } break;
                case "again": { var c = g.Trip.InHand; if (c != null) { c.Was = c.Weight * 0.85f; c.Since = c.Hours - 130; g.Read = c.Price * Save.ForReading; if (s.Length > 1) c.Called = string.Join(" ", s, 1, s.Length - 1); g.Menu.Open(Page.Catch); } break; }
                // Another rod, new or owned, and with it another kind of fishing; the lure or weight on it; the speed of winding; and the rest: "rod rod_kestrel", "lure lure_spoon", "sink sink_60", "winding 0.4", "rest".
                case "reel": { if (g.Trip.Doing != Doing.Ready) g.Trip.BackIn(); int i = g.Save.Reels.FindIndex(o => o.Id == s[1]); if (i < 0) { var o = new OwnReel { Id = s[1] }; o.FillLine(Shop.Find(Shop.Lines, o.Kind.LineId)); g.Save.Reels.Add(o); i = g.Save.Reels.Count - 1; } g.Save.Reel = i; g.Tied(); break; }
                case "rod": { if (g.Trip.Doing != Doing.Ready) g.Trip.BackIn(); int i = g.Save.Rods.FindIndex(o => o.Id == s[1]); if (i < 0) { g.Save.Own(Shop.Find(Shop.Rods, s[1])); i = g.Save.Rods.Count - 1; } g.Save.Rod = i; g.Tied(); break; }
                case "calls": { var b = g.Bank; if (b == null) { Debug.Log("TOUR no second rod"); break; } var from = g.World.Shoals.All.Find(o => !o.Old && o.Kind.Id == s[1] && o.Fish.Count > 0); b.Visitors.Clear(); b.Visitors.Add(new Visitor { Kind = from.Kind, From = from, Index = 0, Weight = F(s, 2, 1), At = b.Hook, Now = Visitor.Step.Holding, Left = F(s, 3, 20) }); break; }   // A fish takes the bait of the second rod: "calls carp 3 20".
                case "lure": g.Save.Rig.LureId = s[1]; g.Save.Add(s[1], 9); break; case "sink": g.Save.Rig.SinkerId = s[1]; g.Save.Add(s[1], 9); g.Save.Add("feed", 9); break; case "winding": g.Save.Winding = F(s, 1, 0.5f); break; case "rest": Keys.Release = true; break; case "bare": bare = true; break;
                // With friends: nets the first tired fish of somebody else within so many seconds, puts so many fish into the keepnet that the common order takes, and goes home.
                case "net": netting = F(s, 1, 60); break; case "leave": g.Company.Leave(); break;
                case "order": foreach (var k in Species.All) if (g.Company.Board != null && g.Company.Board.Takes(k.Id)) { for (int i = 0; i < (int)F(s, 1, 3); i++) g.Save.Net.Add(new Catch { Kind = k.Id, Weight = k.Usual, Length = k.Length(k.Usual), Hours = g.World.Hours }); break; } break;
                case "tie": g.Save.Rig.HookId = s[1]; g.Save.Rig.LeaderId = s[2]; g.Save.Add(s[1], 9); g.Save.Add(s[2], 9); g.Save.Add("bait_" + (Bait)g.Save.Rig.Bait, 90); break;
                case "hook": { g.Trip.Doing = Doing.Ready; var kind = Species.Find(s[1]); float kg = F(s, 2, kind.Usual); var e = g.Walker.Eye.transform.forward; var p = g.Walker.Feet + new Vector3(e.x, 0, e.z).normalized * F(s, 3, 9); g.Trip.Tight(RodView.N(g.Rod.Tip)); g.Trip.Fight = new Fight(kind, kg, new System.Numerics.Vector3(p.x, -0.5f, p.z), Vector3.Distance(g.Rod.Tip, new Vector3(p.x, -0.5f, p.z)) - 0.15f, g.Trip.Rod, g.Trip.Reel, g.Trip.Rig.Leader, g.Trip.Barb, new Rand((ulong)seed)) { Strength = F(s, 4, 1) }; g.Trip.Doing = Doing.Fighting; break; }
                case "show": { var kind = Species.Find(s[1]); float kg = F(s, 2, kind.Usual); g.Trip.InHand = new Catch { Kind = kind.Id, Weight = kg, Length = kind.Length(kg), Hours = g.World.Hours, Depth = 1.2f }; g.Trip.Doing = Doing.Landed; g.Menu.Open(Page.Catch); break; } case "keep": g.Keep(F(s, 1, 1) > 0); break;
                // Two games on one computer: one writes its code into a file, the other waits for the file and joins.
                case "host": g.Company.Host(); File.WriteAllText(s[1], g.Company.HomeCode); break; case "join": if (!File.Exists(s[1])) { at--; left = 0.5f; break; } g.Company.Join(File.ReadAllText(s[1]).Trim()); break; case "friends": Debug.Log($"TOUR friends: {string.Join(", ", g.Company.Names)}; away {g.Company.Away}; trouble {g.Company.Trouble}"); Debug.Log("TOUR talk: " + string.Join(" | ", g.World.Shoals.Talk(g.World.Hours, g.World.Follows).ConvertAll(h => h.Text))); break;
                // Animals: goes to the next visit of one ("beast deer 40 1": 40 seconds into it, after one more), lets nobody disturb them ("alone 1"), looks from beside one ("watch otter 1 0.4 1 30": right, up, ahead, angle), turns to it ("aim osprey 17"), stands beside it ("near deer 4 1": right, ahead), and writes down where they are ("beasts").
                case "beast": { var v = g.Wild.Next((Beast)Enum.Parse(typeof(Beast), s[1], true), (int)F(s, 3)); double to = v.From + F(s, 2) * Core.Sky.HoursPerSecond * g.World.Pace; g.World.Pass((float)(to - g.World.Hours)); g.World.Hours = to; Debug.Log($"TOUR {v.Kind} at {Core.Sky.Clock(to)}"); break; }
                case "alone": g.Wild.Alone = F(s, 1, 1) > 0; break; case "watch": if (s.Length > 4) g.Wild.Look(s[1], new Vector3(F(s, 2), F(s, 3), F(s, 4)), F(s, 5, 30), false); else g.Wild.Look(null, default, 0, false); break; case "aim": g.Wild.Look(s.Length > 1 ? s[1] : null, default, F(s, 2), true); break; case "near": g.Wild.Stand(s[1], F(s, 2), F(s, 3)); break; case "beasts": Debug.Log("TOUR beasts: " + g.Wild.State()); break;
                // The boat: "boat in" hires it and steps in, "boat at 10 -20 90" puts it out there with its bow to the east, "boat out", "boat home", "boat state"; "row 1 0 6" ahead for six seconds, "row 0 1 3 1" hard to the right; "anchor"; "windy 4" waits for a day with that much wind.
                case "boat": Rowing(g, s); break; case "row": oars = new Vector2(F(s, 2), F(s, 1, 1)); rows = F(s, 3, 3); pulls_ = F(s, 4) > 0; break; case "anchor": case "mend": Keys.Anchor = true; break; case "sounder": g.Save.Sounder = F(s, 1, 1) > 0; break;
                case "windy": for (int i = 0; i < 24 * 40; i++) { float h = (float)Core.Sky.HourOfDay(g.World.Hours); if (h > 8 && h < 17 && g.World.Weather.Wind >= F(s, 1, 4) && g.World.Weather.Rain < 0.05f) break; g.World.Pass(1); } Debug.Log($"TOUR wind {g.World.Weather.Wind:0.0} m/s, {Core.Sky.Clock(g.World.Hours)}"); break;
                case "tip": { Vector2 See(Vector3 v) { var q = g.Walker.Eye.transform.InverseTransformPoint(v); return new Vector2(Mathf.Atan2(q.x, q.z), Mathf.Atan2(q.y, q.z)) * Mathf.Rad2Deg; } var tip = See(g.Rod.BentTip); var f = g.Trip.Fight; Debug.Log($"TOUR tip of {g.Trip.Rod.Id} {tip.y:0.0} up, {tip.x:0.0} right in the picture, {g.Rod.BentTip.y:0.00} m high, gaze {-g.Walker.Pitch:0} up, raised {g.Rod.Raised:0.0}{(f == null || g.Trip.Doing != Doing.Fighting ? "" : $", {f.Kind.Id} {f.Weight:0.0} kg, brake {g.Save.Step} = {g.Save.Tight:0.00} = {g.Save.Slips:0.00} kg, load {f.Load:0.00}, line {f.LineOut:0.0} m, gives {f.Slip:0.00}{(f.Eased ? " by hand" : "")}, strength {f.Strength:0.00}")}"); break; }   // Where one sees the tip of the rod.
                case "without": g.Land.Without(s[1]); break; case "above": g.Walker.Above = F(s, 1); if (g.Walker.Above > 3) g.Eye.cullingMask &= ~(1 << WaterView.HandLayer); else g.Eye.cullingMask |= 1 << WaterView.HandLayer; break; case "speed": Time.timeScale = F(s, 1, 1); break; case "brake": g.Save.Drag = F(s, 1, 0.6f); break; case "seed": seed = (int)F(s, 1, 5); break; case "fill": g.Trip.Reel.LineLeft = F(s, 1, g.Trip.Reel.Full); break;
                // A whole fight in the hands of somebody: "low" never lifts the rod, "plain" looks at the fish and winds, "skilled" turns the look aside by so many degrees against a run and winds in the pauses. "friend" does as "plain", but leaves the net to somebody else.
                case "play": hand = s[1]; far = F(s, 2, 45); playing = F(s, 3, 400); played = most = late = seen = turnedFor = 0; least = 999; played_ = g.Trip.Fight; break;
                // Waits for an old fish at its hour: the number of the fish, how many metres away along the shore, or 0 for the end of the dock, the turn aside and down, and the seconds until one rolls.
                case "old": { var all = g.World.Shoals.All.FindAll(o => o.Old && o.Fish.Count > 0); var one = all[(int)F(s, 1) % all.Count]; g.World.Pass(Mathf.Repeat(one.Hour - (float)Core.Sky.HourOfDay(g.World.Hours), 24)); float want = F(s, 2, 30), best = 999, angle = 0; for (int i = 0; i < 720; i++) { var p = Lake.ShorePoint(i * Mathf.PI / 360); float e = Mathf.Abs(System.Numerics.Vector2.Distance(p, one.At) - want); if (e < best) { best = e; angle = i * Mathf.PI / 360; } } var d = Lake.ShorePoint(angle); d *= 1 + 1 / d.Length(); if (want == 0) d = Lake.DockStart + Lake.DockDir * 13.5f; g.Walker.Put(d.X, d.Y, Mathf.Atan2(one.At.X - d.X, one.At.Y - d.Y) * Mathf.Rad2Deg + F(s, 3), F(s, 4, 3)); g.RollIn = F(s, 5, 0.5f); g.Trip.SetClip = System.Numerics.Vector2.Distance(d, one.At); g.Save.Rig.Depth = Mathf.Min(one.Depth, Lake.Depth(one.At) - 0.05f); Debug.Log($"TOUR old {one.Kind.Id} {one.Fish[0]:0.00} kg {one.Where} at {one.At.X:0} {one.At.Y:0}, hour {one.Hour}, seen from {System.Numerics.Vector2.Distance(d, one.At):0} m, number {all.IndexOf(one)} of {all.Count}"); break; } case "fight": fishing = F(s, 1, 20); break; default: Debug.LogWarning("TOUR does not know " + s[0]); break;
            }
            return dt;
        }

        void Rowing(Game g, string[] s)
        {
            var b = g.Boat; if (b == null) { Debug.Log("TOUR there is no boat here"); return; } switch (s[1])
            {
                case "in": { g.Save.BoatDay = Core.Sky.Day(g.World.Hours); var d = Lake.DockStart + Lake.DockDir * (System.Numerics.Vector2.Dot(b.At - Lake.DockStart, Lake.DockDir)); if (b.Tube) { var by = b.At - b.Bow * 0.9f; g.Walker.Put(by.X, by.Y, b.Head * Mathf.Rad2Deg); } else if (b.Lies == Berth.Moored) g.Walker.Put(d.X, d.Y, b.Head * Mathf.Rad2Deg); Keys.Use = true; break; }
                case "out": Keys.Use = true; break; case "home": g.Home(); break;
                case "at": b.At = new System.Numerics.Vector2(F(s, 2), F(s, 3)); b.Head = F(s, 4) * Mathf.Deg2Rad; b.Speed = default; break;
                case "look": g.Walker.Yaw = b.Head * Mathf.Rad2Deg + F(s, 2); g.Walker.Pitch = F(s, 3, 8); break;
                default: { float worst = 0; foreach (var p in new[] { new Vector3(0.7f, 0.4f, 0.3f), new Vector3(0, 0.5f, 1.7f), new Vector3(-0.5f, -0.1f, -1.9f) }) worst = Mathf.Max(worst, Vector3.Distance(g.Rows.Root.TransformPoint(p), RodView.U(b.Out(RodView.N(p))))); Debug.Log($"TOUR boat {b.Lies} at {b.At.X:0.0} {b.At.Y:0.0}, bow {b.Head * Mathf.Rad2Deg:0}, {b.Speed.Length():0.00} m/s, anchor {b.Anchor}{(b.Bites ? " bites" : "")}, rope {b.Rope:0.0}, over {Lake.Depth(b.At):0.0} m, roll {b.Roll * Mathf.Rad2Deg:0.0}, pitch {b.Pitch * Mathf.Rad2Deg:0.0}, up {b.Heave * 100:0.0} cm; angler aboard {g.Aboard}, oars {g.Walker.Oars:0.0}; picture and model differ by {worst * 1000:0.0} mm"); break; }
            }
        }

        void Mouse(bool down) { var m = UnityEngine.InputSystem.Mouse.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>(); UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = point, buttons = (ushort)(down ? 1 : 0) }); }

        int seed = 5; float work;
        void Play(Game g, float dt)
        {
            var f = played_; var w = g.Walker; played += dt; if (g.Trip.Doing != Doing.Fighting) { playing = 0; string end = f.Over == Fight.End.None ? "landed" : f.Over == Fight.End.Broke ? f.Snagged ? "broke in a drowned tree" : "broke " + f.BrokePart : f.Over.ToString(); Debug.Log($"TOUR played {f.Kind.Id} {f.Weight:0.00} kg {hand} {far:0}: {end} in {played:0} s, at most {most:0} m out, least on the spool {least:0} m, strength {f.Strength:0.00}, turned for {turnedFor:0} s, of these in the picture {100 * seen / Mathf.Max(0.01f, turnedFor):0}%"); return; }
            most = Mathf.Max(most, f.LineOut); least = Mathf.Min(least, f.Spool); var d = f.At - RodView.N(w.Feet); d.Y = 0; float to = Mathf.Atan2(d.X, d.Z) * Mathf.Rad2Deg, want = 0; bool slips = f.Slip > 0.2f; Keys.Raise = hand != "low";
            if (hand == "skilled") { var v = f.Speed; v.Y = 0; float across = d.X * v.Z - d.Z * v.X; if (slips || v.Length() > 0.8f && System.Numerics.Vector3.Dot(v, d) > 0) { late += dt; if (late > 0.4f) { if (late < 0.5f && Mathf.Abs(across) > 0.15f * d.Length() * v.Length()) side = across > 0 ? 1 : -1; want = side * far; Keys.Raise = false; } } else late = 0; }
            if (hand != "low") Keys.Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(w.Yaw, to + want), -95 * dt, 95 * dt), 0); Keys.Pull = !slips && f.Load < 0.88f; Keys.Net = hand != "friend" && f.Nettable(RodView.N(w.Feet));
            if (want != 0) { turnedFor += dt; var p = w.Eye.transform.InverseTransformPoint(RodView.U(f.At)); if (p.z > 0 && Mathf.Abs(p.x / p.z) < 0.95f * 0.985f) seen += dt; }
        }

        /// <summary>A simple angler: casts, strikes when the float has been under for a moment, and plays the fish by the load.</summary>
        void Fish(Game g, float dt)
        {
            var t = g.Trip; switch (t.Doing)
            {
                case Doing.Ready: work = 0; if (t.Baited || t.Way == Way.Spin) { held += dt; Keys.Pull = held < 0.7f; if (held > 0.9f) held = 0; } break;
                case Doing.Waiting when t.Way == Way.Spin:
                    // Lets the lure sink for three seconds, winds, and stops now and then; jigs and poppers more often.
                    held = 0; { bool hops = t.Rig.Lure.Jerks > t.Rig.Lure.Swims; float on = hops ? 1 : 4, round = hops ? 2.2f : 4.6f, q = work - (t.Rig.Lure.Sink > 0 ? 3 : 0.5f); work += dt; q = q < 0 ? round : q % round; Keys.Pull = q < on; g.Save.Winding = Mathf.Clamp(t.Rig.Lure.Pace / (t.Reel.Speed * 2.1f), 0.1f, 1); if (hops && q >= on && q < on + 0.25f && work > 3) { Keys.Raise = true; } if (t.Biting) { strikeIn = strikeIn < 0 ? 0.4f : strikeIn - dt; if (strikeIn <= 0) { Keys.Raise = Keys.RaiseDown = true; strikeIn = -1; } } else strikeIn = -1; } break;
                case Doing.Waiting: held = 0; if (Mathf.Abs(t.Dip) > 0.035f) { if (strikeIn < 0) strikeIn = 0.45f; strikeIn -= dt; if (strikeIn <= 0) { Keys.Raise = Keys.RaiseDown = true; strikeIn = -1; } } else strikeIn = -1; if (!t.Baited) Keys.BackIn = true; break;
                case Doing.Fighting: { var f = t.Fight; Keys.Raise = true; Keys.Pull = f.Load < 0.65f; if (f.Load > 0.85f && g.Save.Tight > 0.45f) Keys.Wheel = -1; else if (f.Slip > 0.2f && f.Load < 0.35f && g.Save.Tight < 0.75f) Keys.Wheel = 1; Keys.Net = f.Nettable(RodView.N(g.Walker.Feet)); break; }
            }
            if (t.Doing != Doing.Fighting) Keys.Raise &= t.Doing == Doing.Waiting;
        }

        /// <summary>Counts what got away, and writes down each bite, so that a log tells why a day was poor.</summary>
        public void Hear(in News n)
        {
            if (n.What == What.Taken && bite != null) { shotName = bite; shotIn = 10; bite = null; }
            if (n.What == What.Broke || n.What == What.Lost) lost++; if (fishing > 0 && n.What != What.Touch && n.What != What.Splash && n.What != What.Settled) Debug.Log($"TOUR {n.What} {(n.Size > 0 ? n.Size.ToString("0.000", CultureInfo.InvariantCulture) + " kg " : "")}{n.Text}");
        }

        public void Caught(Game g) { caught++; var c = g.Trip.InHand; Debug.Log($"TOUR caught {c.Kind} {c.Weight:0.000} kg"); g.Keep(true); }
    }
}
