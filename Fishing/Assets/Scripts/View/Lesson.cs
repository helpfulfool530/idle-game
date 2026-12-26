using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>The first catch, step by step: each step waits until it has been done. A fish of the right size comes by itself.</summary>
    public sealed class Lesson
    {
        enum At { Off, Walk, Depth, Cast, Wait, Play, Net, Choose, End }
        const int Steps = 7;
        readonly Game g; readonly RectTransform box; readonly Text title, body; At at; float left, calm; string again;

        public bool On => at != At.Off;
        public string Now => at.ToString();

        public Lesson(Game game)
        {
            g = game; var top = new Vector2(0.5f, 1); box = Ui.Panel(g.Hud.Root, top, 0, -30, 680, 148, new Color(0.03f, 0.045f, 0.05f, 0.86f)).rectTransform;
            title = Ui.Label(box, new Vector2(0, 1), 26, -14, 630, 36, "", 26, Ui.Gold, TextAnchor.UpperLeft, Ui.Bold); body = Ui.Label(box, new Vector2(0, 1), 26, -50, 630, 90, "", 21, Ui.Paper); box.gameObject.SetActive(false);
        }

        public void Begin() { if (g.Trip.Doing != Doing.Ready) g.Trip.BackIn(); if (g.Trip.Way != Way.Float) { int i = g.Save.Rods.FindIndex(r => r.Kind.Way == Way.Float && !r.Broken); if (i < 0) { g.Hud.Say("The lesson is with a float. Have a float rod mended at the hut first."); return; } g.Save.Rod = i; g.Tied(); } at = At.Walk; again = null; }
        public void Stop() { at = At.Off; g.Trip.Teach = false; box.gameObject.SetActive(false); }

        static float Bed { get { var p = Lake.DockStart + Lake.DockDir * (Lake.DockLength + 8); return Lake.Depth(p); } }
        /// <summary>A hand's breadth above the bottom.</summary>
        static float Right => Mathf.Round((Bed - 0.2f) * 20) / 20;

        public void Step(float dt)
        {
            if (at == At.Off) return; calm -= dt; var t = g.Trip; var end = Lake.DockStart + Lake.DockDir * (Lake.DockLength - 1); var feet = new System.Numerics.Vector2(g.Walker.Feet.x, g.Walker.Feet.z); t.Teach = at >= At.Cast && at <= At.Net;
            // Who casts without waiting for the steps, and has a fish on, goes on from there.
            if (at < At.Play && t.Doing == Doing.Fighting) at = At.Play;
            switch (at)
            {
                case At.Walk: Say("Walk to the end of the dock", "W A S D to walk, the mouse to look around."); if (System.Numerics.Vector2.Distance(feet, end) < 3.5f) at = At.Depth; break;
                case At.Depth:
                    Say("Set the depth", $"The lake is {Units.Deep(Bed)} deep out there, and the hook should hang just above the bottom. Press {(g.Save.Rig.Depth < Right ? "X to let it hang deeper" : "Z to raise it")}, until it hangs at {Units.Deep(Right)}. Now: {Units.Deep(g.Save.Rig.Depth)}.");
                    if (Mathf.Abs(g.Save.Rig.Depth - Right) < 0.08f) at = At.Cast; break;
                case At.Cast:
                    if (t.Doing == Doing.Ready) Say("Cast", (again ?? "") + "Look out over the water, straight ahead of the dock. Hold the left button, and let go when the ring at the bottom shows about 50%.");
                    else if (t.Doing == Doing.Waiting && t.Settled) { again = null; at = At.Wait; } else Say("Cast", "Now the shot pulls the hook down. The float stands up when it hangs free."); break;
                case At.Wait:
                    if (t.Doing == Doing.Fighting) { at = At.Play; break; } if (t.Doing == Doing.Ready) { again = "The hook is back. Once more. "; at = At.Cast; break; }
                    if (!t.Baited) Say("Watch the float", "The bait is gone. Hold the left button until the rig is in: a new bait goes on by itself."); else if (t.Biting) Say("Strike now!", "The float goes under and stays there: press the right button."); else if (t.HookRests) Say("Watch the float", "It lies flat, because the hook lies on the bottom here. Hold the left button to bring the rig in, and press Z a few times."); else Say("Watch the float", "Small dips are a fish that tastes the bait. Do nothing yet. When the float goes under and stays there, press the right button."); break;
                case At.Play:
                    if (Gone(t)) break; var f = t.Fight; if (f.Nettable(RodView.N(g.Walker.Feet))) { at = At.Net; break; }
                    Say("Bring it in", f.Load > 0.85f ? "Too much pull! Turn the wheel down a few steps to loosen the brake, and stop winding." : f.Slip > 0.2f ? "It runs, and the brake gives line. That is right. Stop winding, and look to the side it doesn't swim to: that turns its head." : f.Tired ? "It is spent. Wind it in until it is close enough for the net." : f.Resting ? "It has to rest. Hold the left button, and win line back." : "Hold the left button to wind in, the right one to raise the rod. When it runs, let it run."); break;
                case At.Net: if (Gone(t)) break; Say("Use the net", "Press Space."); if (!t.Fight.Nettable(RodView.N(g.Walker.Feet))) at = At.Play; break;
                case At.Choose: Say("Keep it, or let it go", Prices.On ? "A fish in the keepnet can be sold at the hut. One that is marked and let go brings less, but you may meet it again, and it will be heavier." : "A fish in the keepnet is for the lodge kitchen: hand it in at the hut. One that is marked and let go you may meet again, and it will be heavier."); if (t.InHand == null) { at = At.End; left = 16; g.Save.Taught = true; g.Store(); } break;
                default: Say("That is all of it", (Prices.On ? "The hut behind the dock buys fish and sells tackle." : "At the hut behind the dock you hand in fish, and take whatever tackle you need.") + " People at the lodge talk of old, very large fish: what they tell is written in your journal (J). Those will not come by themselves."); if ((left -= dt) < 0) Stop(); break;
            }
            if (at == At.Off) return; if (!box.gameObject.activeSelf) box.gameObject.SetActive(true);
        }

        /// <summary>The fight is over, one way or the other.</summary>
        bool Gone(Trip t) { if (t.Doing == Doing.Fighting) return false; if (t.InHand != null) at = At.Choose; else { again = "It got away. That happens to everybody. "; at = At.Cast; } return true; }

        void Say(string head, string text) { string h = at == At.End ? head : $"{(int)at} of {Steps}   {head}"; if (body.text == text && title.text == h) return;
            // In a fight things change faster than one can read. Each word stays for a moment, unless the line is about to break.
            if (at == At.Play && title.text == h && calm > 0 && !text.StartsWith("Too much")) return; calm = 2.5f; title.text = h; body.text = text; box.sizeDelta = new Vector2(680, 66 + Mathf.Max(26, body.preferredHeight)); }
    }
}
