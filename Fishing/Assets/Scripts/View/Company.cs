using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>Fishing together: opens or joins a lake, tells the others what this angler does, and shows them.</summary>
    public sealed class Company
    {
        readonly Game g; readonly RectTransform labels; readonly List<MateView> seen = new List<MateView>(); Party party; Router router; volatile string far; volatile int asking; World own;

        /// <summary>What a friend types in: at home, and from anywhere (once the router has opened the way).</summary>
        public string HomeCode { get; private set; } public string FarCode => far;
        public bool Asking => asking == 1; public string FarTrouble => asking == 3 ? "Your router did not open the way. Friends in your home can still join." : asking == 4 ? "Your internet provider shares one address among homes, so friends outside cannot reach this lake." : null;
        public bool On => party != null; public bool Away => own != null; public bool Hosting => party != null && party.Hosting; public bool Joining => party != null && party.Now == Party.State.Joining; public string Trouble { get; private set; } public IEnumerable<string> Names => party == null ? Enumerable.Empty<string>() : party.Mates.Select(m => m.Name);
        public static string MyName { get => PlayerPrefs.GetString("name", "Angler"); set => PlayerPrefs.SetString("name", Party.CleanName(value)); }

        public Company(Game game) { g = game; labels = Ui.Screen("names", 0); }

        public void Host()
        {
            Leave(); try { party = Party.Host(g.World, MyName); } catch (System.Exception e) { Trouble = "The lake could not be opened: " + e.Message; return; } Trouble = null; HomeCode = Party.Pack(Party.HomeAddress(), party.Port, party.Key);
        }

        /// <summary>Asks the router to let friends in from outside. Only when the player presses the button for it.</summary>
        public void OpenWide()
        {
            if (!Hosting || asking == 1 || far != null) return; asking = 1; int port = party.Port; uint key = party.Key; var mine = party;
            new Thread(() =>
            {
                var r = Router.Find(); if (r == null) { asking = 3; return; } var ip = r.Outside(); if (ip == null) { asking = 4; return; } if (!r.Open(port)) { asking = 3; return; }
                if (party != mine) { r.Close(); return; } router = r; far = Party.Pack(ip, port, key); asking = 2;
            }) { IsBackground = true }.Start();
        }

        public void Join(string code) { Leave(); Trouble = null; party = Party.Join(code, MyName); }

        public void Leave()
        {
            foreach (var m in seen) m.Gone(); seen.Clear(); if (party == null) return; party.Dispose(); party = null; far = null; asking = 0; HomeCode = null; var r = router; router = null; if (r != null) new Thread(r.Close).Start();
            if (own != null) { var back = own; own = null; g.Move(back); g.Hud.Say("You are back at your own lake"); }
        }

        /// <summary>The game is closing: the router's door must be shut before the program ends.</summary>
        public void Quit() { party?.Dispose(); router?.Close(); router = null; }

        public void Say(string s) { if (party != null && party.Now == Party.State.Open) party.Say(s); }

        public void Step(float dt)
        {
            if (party == null) return; var t = g.Trip; var pose = new Stance { Feet = RodView.N(g.Walker.Feet), Yaw = g.Walker.Yaw, Pitch = g.Walker.Pitch, Raised = g.Rod.Raised, Back = g.Rod.Back, Rod = (byte)System.Array.FindIndex(Shop.Rods, r => r.Id == t.Rod.Id), Bobber = (byte)System.Array.FindIndex(Shop.Floats, f => f.Id == t.Rig.FloatId), Lamp = g.Lamp, Rests = g.Rod.Rested, Stand = RodView.N(g.Rod.RestAt), StandYaw = g.Rod.RestTurn.eulerAngles.y, Doing = t.Doing, Float = t.Float, Dip = t.Dip, Tilt = t.Tilt, LineOut = t.LineOut, Kind = 255 };
            if (t.Doing == Doing.Fighting && t.Fight != null) { pose.Kind = (byte)System.Array.IndexOf(Species.All, t.Fight.Kind); pose.Weight = t.Fight.Weight; pose.Pull = t.Fight.Pull; pose.Fish = t.Fight.At; } else if (t.InHand != null) { pose.Kind = (byte)System.Array.IndexOf(Species.All, t.InHand.Species); pose.Weight = t.InHand.Weight; pose.Fish = t.Hook; }
            var was = party.Now; party.Step(dt, pose); while (party.News.Count > 0) g.Hud.Say(party.News.Dequeue(), Ui.Gold, 5);
            if (was == Party.State.Joining && party.Now == Party.State.Open) { own = g.World; g.Move(party.World); }
            if (party.Now == Party.State.Closed) { Trouble = party.Trouble; string why = Trouble; Leave(); if (why != null) g.Hud.Say(why, Ui.Bad, 7); return; }
            for (int i = seen.Count - 1; i >= 0; i--) if (!party.Mates.Contains(seen[i].Who)) { seen[i].Gone(); seen.RemoveAt(i); }
            foreach (var m in party.Mates) if (!seen.Exists(v => v.Who == m)) seen.Add(new MateView(m, labels)); foreach (var v in seen) if (v.Who.Now.Rod < Shop.Rods.Length) v.Show(dt, g.Eye, g.Water, g.Sound);
        }
    }
}
