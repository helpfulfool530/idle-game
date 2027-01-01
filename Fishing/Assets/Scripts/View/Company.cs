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

        public Board Board => party?.Board; public byte Me => party?.Me ?? 0;
        /// <summary>A fish is in the net: the others hear of it, and the board at the lodge.</summary>
        public void Landed(Catch c) { if (party == null || party.Now != Party.State.Open) return; party.Caught(c.Species, c.Weight); party.Say($"landed {(c.Called != null ? c.Called + ", " : "")}a {c.Species.Name.ToLowerInvariant()}, {Units.Weight(c.Weight)}{(helper != null ? $", with {helper} at the net" : "")}"); helper = null; }
        /// <summary>Gives fish from the keepnet to the common order, the small ones first, until it is filled. Returns how many.</summary>
        public int Give(Save s) { int n = 0; float left = Board == null || Board.Full ? 0 : Board.Wanted - Board.Given; foreach (var c in s.Net.Where(c => Board != null && Board.Takes(c.Kind)).OrderBy(c => c.Weight).ToList()) { if (left <= 0.0005f) break; s.Net.Remove(c); party.Give(c.Species, c.Weight); left -= c.Weight; n++; } if (n > 0) s.Delivered++; return n; }

        /// <summary>Where the friends stand.</summary>
        public void Stand(List<System.Numerics.Vector2> all) { if (party == null || party.Now != Party.State.Open) return; foreach (var m in party.Mates) if (m.Now.Kind != 255 || m.Now.Feet != default) all.Add(new System.Numerics.Vector2(m.Now.Feet.X, m.Now.Feet.Z)); }

        readonly List<Boat> boats = new List<Boat>();
        /// <summary>All boats on this lake, the angler's own first.</summary>
        public List<Boat> Boats { get { boats.Clear(); if (g.Boat != null) boats.Add(g.Boat); foreach (var v in seen) if (v.Boat != null) boats.Add(v.Boat); return boats; } }

        string helper;
        /// <summary>A friend beside whose fish this angler stands with a net.</summary>
        Mate Near() { var me = g.Walker.Feet; return party?.Mates.Find(m => m.Now.Doing == Doing.Fighting && m.Now.Weak && new Vector2(m.Now.Fish.X - me.x, m.Now.Fish.Z - me.z).magnitude < Fight.NetReach); }
        public string NetFor => g.Trip.Doing == Doing.Fighting ? null : Near()?.Name;
        public bool Net() { var m = g.Trip.Doing == Doing.Fighting ? null : Near(); if (m == null) return false; party.Net(m.Id); return true; }

        public void Step(float dt)
        {
            if (party == null) return; var t = g.Trip; var pose = new Stance { Feet = RodView.N(g.Walker.Feet), Yaw = g.Walker.Yaw, Pitch = g.Walker.Pitch, Raised = g.Rod.Raised, Back = g.Rod.Back, Rod = (byte)System.Array.FindIndex(Shop.Rods, r => r.Id == t.Rod.Id), Bobber = (byte)System.Array.FindIndex(Shop.Floats, f => f.Id == t.Rig.FloatId), Lamp = g.Lamp, Rests = g.Rod.Rested, Stand = RodView.N(g.Rod.RestAt), StandYaw = g.Rod.RestTurn.eulerAngles.y, Doing = t.Doing, Float = t.Float, Dip = t.Dip, Tilt = t.Tilt, LineOut = t.LineOut, Kind = 255 };
            if (g.Boat != null) { var b = g.Boat; pose.Boat = b.Lies; pose.BoatAt = b.At; pose.BoatHead = b.Head; pose.Oars = new System.Numerics.Vector4(b.Swing[0], b.Dip[0], b.Swing[1], b.Dip[1]); pose.AtOars = g.AtOars; pose.Anchored = b.Anchor != Anchor.Up; pose.AnchorAt = b.AnchorAt; }
            if (t.Doing == Doing.Fighting && t.Fight != null) { pose.Kind = (byte)System.Array.IndexOf(Species.All, t.Fight.Kind); pose.Weight = t.Fight.Weight; pose.Pull = t.Fight.Pull; pose.Fish = t.Fight.At; pose.Weak = t.Fight.Weak; } else if (t.InHand != null) { pose.Kind = (byte)System.Array.IndexOf(Species.All, t.InHand.Species); pose.Weight = t.InHand.Weight; pose.Fish = t.Hook; if (g.Kneels > 0.5f) { var k = g.KneelsAt; pose.Feet = RodView.N(k.Feet); pose.Yaw = k.Yaw; pose.Fish = RodView.N(k.Fish); } }
            if (Lake.Runs && t.Doing == Doing.Waiting) pose.Bow = t.Bow[Trip.Knots / 2] - (t.Bow[0] + t.Bow[Trip.Knots - 1]) / 2;
            g.Tell(ref pose); var was = party.Now; party.Step(dt, pose); while (party.News.Count > 0) g.Hud.Say(party.News.Dequeue(), Ui.Gold, 5); while (party.Due.Count > 0) { g.Save.Money += party.Due.Dequeue(); g.Sound.Coin(); g.Store(); }
            while (party.Nets.Count > 0) { byte id = party.Nets.Dequeue(); var who = party.Mates.Find(m => m.Id == id); if (who != null && t.Helped(who.Now.Feet)) { helper = who.Name; g.Hud.Say($"{who.Name} has netted your fish", Ui.Good); } }
            if (was == Party.State.Joining && party.Now == Party.State.Open) { own = g.World; g.Move(party.World); }
            if (party.Now == Party.State.Closed) { Trouble = party.Trouble; string why = Trouble; Leave(); if (why != null) g.Hud.Say(why, Ui.Bad, 7); return; }
            for (int i = seen.Count - 1; i >= 0; i--) if (!party.Mates.Contains(seen[i].Who)) { seen[i].Gone(); seen.RemoveAt(i); }
            foreach (var m in party.Mates) if (!seen.Exists(v => v.Who == m)) seen.Add(new MateView(m, labels)); foreach (var v in seen) if (v.Who.Now.Rod < Shop.Rods.Length) v.Show(dt, g);
        }
    }
}
