using System;
using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>What is shown while fishing: the hour and weather, the tackle, the load on its weakest part, and messages.</summary>
    public sealed class Hud
    {
        public readonly RectTransform Root; readonly Text clock, sky, tackle, keys, say, thought, part, brake, power, state, gives; readonly Image strip, load, loadBack, powerFill, powerBack, mark, dot; float set, turned; readonly RectTransform fight, cast; readonly RectTransform echo; readonly Text depth; readonly Queue<(string, Color, float)> waiting = new Queue<(string, Color, float)>(); float left, thoughtLeft, shown; public readonly LossView Loss;
        static readonly Vector2 tl = new Vector2(0, 1), tr = new Vector2(1, 1), bl = new Vector2(0, 0), br = new Vector2(1, 0), low = new Vector2(0.5f, 0), mid = new Vector2(0.5f, 0.5f);

        public Hud()
        {
            Root = Ui.Screen("hud", 1); var r = Root;
            clock = Ui.Shadowed(Ui.Label(r, tl, 34, -26, 400, 44, "", 36, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold)); sky = Ui.Shadowed(Ui.Label(r, tl, 35, -70, 460, 90, "", 21, Ui.Paper));
            tackle = Ui.Shadowed(Ui.Label(r, br, -34, 30, 460, 190, "", 21, Ui.Paper, TextAnchor.LowerRight)); keys = Ui.Shadowed(Ui.Label(r, bl, 34, 30, 520, 190, "", 19, Ui.Quiet, TextAnchor.LowerLeft));
            strip = Ui.Panel(r, low, 0, 232, 100, 46, new Color(0.03f, 0.045f, 0.05f, 0.6f)); say = Ui.Shadowed(Ui.Label(r, low, 0, 236, 1100, 40, "", 27, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold)); thought = Ui.Shadowed(Ui.Label(r, low, 0, 196, 1100, 34, "", 23, Ui.Paper, TextAnchor.MiddleCenter, Ui.Slant));
            dot = Ui.Panel(r, mid, 0, 0, 5, 5, new Color(1, 1, 1, 0.5f));

            fight = Ui.Place(new GameObject("fight"), r, low, -250, 34, 640, 150); /* beside the reel, so that both hands are seen */ Ui.Panel(fight, low, 0, -6, 616, 152, new Color(0.03f, 0.045f, 0.05f, 0.86f)); state = Ui.Shadowed(Ui.Label(fight, low, 0, 113, 620, 28, "", 21, Ui.Paper, TextAnchor.MiddleCenter, Ui.Slant));
            loadBack = Ui.Panel(fight, low, 0, 62, 560, 20, new Color(0, 0, 0, 0.55f)); load = Ui.Panel(loadBack.transform, new Vector2(0, 0.5f), 3, 0, 0, 14, Ui.Good, false); part = Ui.Shadowed(Ui.Label(fight, low, 0, 86, 560, 28, "", 21, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold));
            // The bar goes on a little beyond what the weakest part bears: there is the red end. The mark stands where the brake gives line, and moves with the wheel.
            Ui.Panel(loadBack.transform, new Vector2(0, 0.5f), 3 + Full, 0, 554 - Full, 14, new Color(0.90f, 0.32f, 0.22f, 0.30f), false); Ui.Panel(loadBack.transform, new Vector2(0, 0.5f), 2 + Full, 0, 2, 20, Ui.Bad, false); load.transform.SetAsLastSibling(); mark = Ui.Panel(loadBack.transform, new Vector2(0, 0.5f), 3, 0, 5, 32, Ui.Paper, false);
            brake = Ui.Shadowed(Ui.Label(fight, low, 0, 29, 600, 26, "", 20, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold)); gives = Ui.Shadowed(Ui.Label(fight, low, 0, 3, 600, 26, "", 19, Ui.Paper, TextAnchor.MiddleCenter));

            echo = Ui.Place(new GameObject("echo"), r, tr, -34, -30, 344, 294); Ui.Panel(echo, tr, 0, 0, 344, 294, new Color(0.03f, 0.045f, 0.05f, 0.86f)); { var g = new GameObject("echoes"); Ui.Place(g, echo, new Vector2(0.5f, 1), 0, -10, 324, 238); sounds = g.AddComponent<RawImage>(); sounds.raycastTarget = false; } depth = Ui.Label(echo, low, 0, 9, 324, 30, "", 21, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold); echo.gameObject.SetActive(false);
            Loss = new LossView(r); cast = Ui.Place(new GameObject("cast"), r, mid, 0, -120, 300, 60); powerBack = Ui.Panel(cast, mid, 0, 0, 260, 14, new Color(0, 0, 0, 0.55f)); powerFill = Ui.Panel(powerBack.transform, new Vector2(0, 0.5f), 3, 0, 0, 8, Ui.Float, false); power = Ui.Shadowed(Ui.Label(cast, mid, 0, -24, 260, 26, "", 20, Ui.Paper, TextAnchor.MiddleCenter));
        }

        readonly RawImage sounds; /* how long the bar is at the limit of the weakest part; at its end it is 1.3 times that */ const float Full = 554 / 1.3f;
        /// <summary>What the brake is set to: as a share of what the weakest part of the tackle bears, and as the pull at which it gives line.</summary>
        public static string Braked(Save s) => $"Brake {Mathf.RoundToInt(s.Tight * 100)}% of the {Parts[(int)s.Weakest]}, gives line at {Units.Pull(s.Slips)}";
        static readonly string[] Parts = { "tackle", "rod", "reel", "main line", "leader", "hook", "hook hold" };
        /// <summary>The echo sounder, while the angler sits in the boat.</summary>
        void Echo(Game g) { bool on = g.Aboard && g.Save.Sounder && !Loss.Open && g.Menu.Now != Page.Catch; if (echo.gameObject.activeSelf != on) echo.gameObject.SetActive(on); if (!on) return; sounds.texture = g.Echoes.Picture; var e = g.Ping; depth.text = e.Deep < 0.45f ? "Too shallow for an echo" : $"{Units.Deep(e.Deep)} deep, {Sounder.Ground(e.Hard)} bed{(e.Plants > 0.5f ? ", plants" : "")}"; }

        public void Say(string text, Color? c = null, float seconds = 4) { if (string.IsNullOrEmpty(text) || say.text == text && left > 0) return; waiting.Enqueue((text, c ?? Ui.Paper, seconds)); if (waiting.Count > 3) waiting.Dequeue(); if (left > 1.2f) left = 1.2f; }
        /// <summary>Takes a line away that no longer holds.</summary>
        public void Unsay(string text) { if (say.text == text) left = 0; if (held.text == text) held = default; }
        /// <summary>Something that cannot wait for its turn.</summary>
        public void Now(string text, Color c, float seconds) { waiting.Clear(); say.text = text; say.color = c; left = seconds; }
        bool paged; (string text, Color color, float left) held;
        public void Think(string text, float seconds = 8) { thought.text = text; thoughtLeft = seconds; }

        public static string WeatherWords(in Weather w)
        {
            string s = w.Rain > 0.35f ? "Rain" : w.Rain > 0.03f ? "Light rain" : w.Mist > 0.45f ? "Morning mist" : w.Cloud > 0.75f ? "Overcast" : w.Cloud > 0.4f ? "Broken cloud" : w.Cloud > 0.15f ? "A few clouds" : "Clear";
            return s;
        }

        public static string WindWords(in Weather w)
        {
            if (w.Wind < 0.6f) return "Calm"; string[] from = { "east", "northeast", "north", "northwest", "west", "southwest", "south", "southeast" }; float to = Mathf.Repeat(w.WindAngle * Mathf.Rad2Deg + 180, 360);
            return $"{(w.Wind < 2 ? "Light air" : w.Wind < 4 ? "Breeze" : "Fresh wind")} from the {from[Mathf.RoundToInt(to / 45) % 8]}";
        }

        public void Show(Game g, float dt, float casting)
        {
            var t = g.Trip; var s = g.Save; var w = g.World.Weather; float hours = (float)g.World.Hours; shown -= dt;
            if (shown <= 0)
            {
                shown = 0.2f; clock.text = Sky.Clock(hours); string trend = w.Trend > 0.25f ? "rising" : w.Trend < -0.25f ? "falling" : "steady"; float bed = Lake.Depth(g.Walker.Feet.x, g.Walker.Feet.z);
                sky.text = $"{WeatherWords(w)}, air {Units.Heat(w.Air)}\n{WindWords(w)}\nPressure {w.Pressure:0}, {trend}\nSurface water {Units.Heat(g.World.Sky.Water(g.World.Hours, 3, 0.3f, w))}"; if (g.World.Shoals.Now(g.World.Hours) is Rise rise) sky.text += $"\n{rise.Name}, until {Sky.Clock(rise.To)}";
                var bait = (Bait)s.Rig.Bait; string name = Array.Find(Shop.Baits, b => b.Bait == bait).Name; int more = s.Has("bait_" + bait); string hook = t.LostHook ? $"No hook, {more} {name.ToLowerInvariant()} left" : t.Baited ? $"{name}, {more} left" : $"Bare hook, {more} {name.ToLowerInvariant()} left"; bool wet = t.Doing == Doing.Waiting;
                string rig = t.Way == Way.Spin ? $"{(t.LostHook ? "No lure" : t.Rig.Lure.Name)}, {s.Has(t.Rig.LureId)} more\nWinding speed {s.Winding * 10:0} of 10\n" + (wet && Helps.Words.On ? $"{Runs(t)}, {(t.Down < 0.045f ? "on the surface" : Units.Deep(t.Down) + " deep")}\n" : "") : t.Way == Way.Bottom ? $"{hook}\n{(t.LostFloat ? "No weight" : t.Rig.Sinker.Name)}{(t.Rig.Sinker.Feeds && !wet ? t.Filled ? ", filled" : ", empty" : "")}\n" : $"{hook}\nHook {Units.Deep(s.Rig.Depth)} deep\n";
                tackle.text = $"{rig}Brake {Mathf.RoundToInt(s.Tight * 100)}% of the {Parts[(int)s.Weakest]}, {Units.Pull(s.Slips)}\n" + (t.Settled ? $"Lake bed {Units.Deep(Mathf.Round(Lake.Depth(t.Float.X, t.Float.Z) * 13) / 13)} deep here\n" : "") + (t.Doing == Doing.Waiting || t.Doing == Doing.Fighting ? $"Line out {Units.Far(t.LineOut)}" : $"Keepnet {s.Net.Count} of {Save.NetHolds}" + (Prices.On ? $",  {Units.Money(s.Money)}" : ""));
                var board = g.Company.Board; if (board != null) { var best = board.Best; sky.text += best == null ? (Prices.On ? $"\nHeaviest fish of the day: {Units.Money(board.Prize)}" : "\nHeaviest fish of the day: none yet") : $"\nHeaviest today: {(best.Id == g.Company.Me ? "you" : best.Name)}, {Species.All[best.Kind].Name.ToLowerInvariant()}, {Units.Weight(best.Heaviest)}"; } string friend = g.Company.NetFor; if (friend != null && left < 0.5f) Now($"Space   Net {friend}'s fish", Ui.Gold, 0.6f);
                Echo(g); keys.text = Helps.Keys.On ? List(g) : ""; dot.enabled = t.Doing == Doing.Ready || t.Doing == Doing.Waiting;
            }
            bool on = t.Doing == Doing.Fighting; if (fight.gameObject.activeSelf != on) fight.gameObject.SetActive(on);
            Loss.Step(dt, t.Doing == Doing.Casting || on); if (on)
            {
                bool bar = Helps.Bar.On || g.Lesson.On; if (loadBack.gameObject.activeSelf != bar) { loadBack.gameObject.SetActive(bar); part.gameObject.SetActive(bar); } if (state.gameObject.activeSelf != Helps.Words.On) state.gameObject.SetActive(Helps.Words.On);
                var f = t.Fight; float q = Mathf.Clamp01(f.Load); load.rectTransform.sizeDelta = new Vector2(Full * Mathf.Min(1.3f, f.Load), 14); load.color = q < 0.6f ? Color.Lerp(Ui.Good, Ui.Gold, q / 0.6f) : Color.Lerp(Ui.Gold, Ui.Bad, (q - 0.6f) / 0.3f);
                // What the hand feels of the fish at the other end.
                state.text = f.Liftable ? "" : f.Tired ? "It is spent. Lead it to the net" : f.Resting ? "It has to rest. Win line back now" : f.Turning > 0.35f ? "Its head is turning" : f.Strength < 0.5f ? "It is tiring" : f.Strength < 0.8f ? "Its runs get shorter" : "It is fresh and strong"; state.color = f.Tired ? Ui.Good : Ui.Paper;
                string[] names = { "", "Rod", "Reel", "Main line", "Leader", "Hook", "Hook hold" }; part.text = f.Snagged ? "Caught on a drowned tree" : f.InPlants ? "In the plants" : f.Load < 0.02f ? "The line is slack" : $"{names[(int)f.Weakest]}: {Mathf.RoundToInt(f.Load * 100)}% of what it can take"; part.color = q > 0.85f ? Ui.Bad : Ui.Paper;
                float tight = Mathf.Min(1.3f, s.Slips / s.Bears); bool goes = f.Slip > 0.02f; if (Mathf.Abs(tight - set) > 0.001f) { set = tight; turned = 0.5f; } turned -= dt;
                var warns = tight > 1.001f ? Ui.Bad : tight > 0.85f ? Ui.Gold : Ui.Paper; mark.color = goes && !f.Eased ? Ui.Float : warns; mark.rectTransform.anchoredPosition = new Vector2(3 + Full * tight - 2.5f, 0); mark.rectTransform.sizeDelta = turned > 0 ? new Vector2(7, 40) : new Vector2(5, 32); if (mark.gameObject.activeSelf != bar) mark.gameObject.SetActive(bar);
                brake.color = warns; brake.text = tight > 1.001f ? $"Brake {Mathf.RoundToInt(tight * 100)}%: the {Parts[(int)s.Weakest]} breaks before it gives line" : Braked(s);
                gives.color = f.Spool < 15 ? Ui.Bad : f.Spool < 30 ? Ui.Gold : Ui.Paper; gives.text = goes || f.Spool < 15 ? $"{(!goes ? "" : f.Eased ? "Your hand on the spool gives line, " : "The brake is giving line, ")}{Units.Far(f.Spool)} left on the spool" : f.Nettable(RodView.N(g.Walker.Feet)) ? "Close enough for the net: press Space" : "";
            }
            bool up = casting > 0; if (cast.gameObject.activeSelf != up) cast.gameObject.SetActive(up); if (up) { powerFill.rectTransform.sizeDelta = new Vector2(254 * casting, 8); power.text = Units.Far(t.Reach * Mathf.Max(0.1f, casting)); }

            // A line that is there when a card or a page opens would run behind it: it waits until the page is closed. What is said meanwhile has its place beside the card.
            bool page = g.Menu.Now != Page.None; if (page != paged) { paged = page; if (page) { held = (say.text, say.color, left); left = 0; } else if (held.left > 0 && left <= 0 && waiting.Count == 0) { say.text = held.text; say.color = held.color; left = held.left; } }
            float aside = g.Menu.Now == Page.Catch ? -305 : 0; if (strip.rectTransform.anchoredPosition.x != aside) foreach (var o in new[] { strip.rectTransform, say.rectTransform }) o.anchoredPosition = new Vector2(aside, o.anchoredPosition.y);
            left -= dt; if (left <= 0 && waiting.Count > 0) { var (text, c, seconds) = waiting.Dequeue(); say.text = text; say.color = c; left = seconds; }
            var fade = say.color; fade.a = Mathf.Clamp01(left * 2); say.color = fade; strip.color = new Color(0.03f, 0.045f, 0.05f, 0.6f * fade.a); strip.rectTransform.sizeDelta = new Vector2(say.preferredWidth + 44, 46); thoughtLeft -= dt; fade = thought.color; fade.a = Mathf.Clamp01(thoughtLeft) * 0.95f; thought.color = fade;
        }

        /// <summary>How the lure moves, as the hand on the rod feels it.</summary>
        static string Runs(Trip t)
        {
            var l = t.Rig.Lure; if (t.Followed) return "A fish follows"; if (t.Fouled) return "Weed on the lure"; if (t.Speed < 0.08f) return t.HookRests ? "It lies on the bottom" : l.Sink > 0 ? "It sinks" : "It lies still"; if (l.Swims < 0.5f) return t.Life > 0.35f ? "It hops" : "It needs jerks and stops"; return t.Speed > l.Pace * 1.5f ? "It runs too fast" : t.Speed < l.Pace * 0.5f ? "It runs too slowly" : "It runs well";
        }

        static string List(Game g)
        {
            if (g.AtOars) return "W / S   Row ahead or back\nA / D   Turn\nShift   Pull hard\nQ   Anchor\nLeft button   Take the rod" + (g.NearLand ? "\nE   Step ashore" : "");
            var way = g.Trip.Way; string first = g.NearHut ? "E   Enter the hut\n" : g.NearBoat ? "E   Step into the boat\n" : g.Aboard ? $"W A S D   Row    Q   Anchor{(g.Boat.Anchor == Core.Anchor.Up ? "" : " up")}{(g.NearLand ? "    E   Step ashore" : "")}\n" : "", boat = g.NearHut ? "" : g.NearBoat ? "E   Step into the boat\n" : g.NearLand ? "E   Step ashore\n" : ""; if (way == Way.Spin) switch (g.Trip.Doing)
            {
                case Doing.Ready: return first + "Hold and release left button   Cast\nWheel   Winding speed\nT   Other lures and rods    M   Depth map\nH   Hide these hints";
                case Doing.Waiting: return boat + "Wait a little   Let the lure sink\nLeft button   Wind it in, and stop now and then\nRight button   Jerk the lure, and strike at a bite\nWheel   Winding speed    Shift   Fastest";
            }
            if (way == Way.Bottom) switch (g.Trip.Doing)
            {
                case Doing.Ready: return first + "Hold and release left button   Cast\nT   Tackle    M   Depth map    G   Groundbait\nH   Hide these hints";
                case Doing.Waiting: return boat + "Watch the tip of the rod\nRight button   Strike, when it bends and stays bent\nLeft button   Hold to wind in\nR   Put the rod on its rest, or take it up" + (g.Aboard ? "\nQ   Anchor" : "");
            }
            switch (g.Trip.Doing)
            {
                case Doing.Ready: return first + "Hold and release left button   Cast\nX / Z   Hook deeper / shallower\nT   Tackle    M   Depth map    G   Groundbait\nH   Hide these hints";
                case Doing.Waiting: return boat + "Right button   Strike, when the float goes under\nLeft button   Hold to wind in, all the way for the next cast\nV   Look closer    M   Depth map";
                case Doing.Fighting: return "Left button   Wind in, while it rests\nRight button   Raise the rod\nLook to one side   Turn a running fish\nWheel   Tighten or loosen the brake\nSpace   Net, once it is spent";
                default: return "";
            }
        }
    }
}
