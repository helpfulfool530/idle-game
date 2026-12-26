using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Fishing.Core
{
    /// <summary>How an angler stands and what the rod is doing, as the others see it.</summary>
    public struct Stance
    {
        public Vector3 Feet; public float Yaw, Pitch, Raised, Back; public byte Rod, Bobber; public bool Lamp;
        public Doing Doing; public Vector3 Float;
        /// <summary>The rod stands on a rest: whether, where its handle is, and which way it points.</summary>
        public bool Rests; public Vector3 Stand; public float StandYaw;
        /// <summary>A second rod that lies on the bank with an alarm: which, where its handle is, the way it points, where its line goes into the water, how its tip nods, and whether it calls.</summary>
        public bool Second, Calls; public byte Other; public Vector3 Lies, Out; public float LiesYaw, Nods;
        /// <summary>The fish on the line is weak enough for a friend with a net.</summary>
        public bool Weak;
        /// <summary>How far the current bows the middle of a drifting line to the side.</summary>
        public Vector2 Bow;
        public float Dip, Tilt, LineOut;
        /// <summary>The fish on the line or in the hands: its kind (255 for none), weight, place and how hard it pulls.</summary>
        public byte Kind; public float Weight, Pull; public Vector3 Fish;
        /// <summary>The angler's boat: where it lies, its place and bearing, for each oar the swing and the depth of the blade, and the anchor.</summary>
        public Berth Boat; public Vector2 BoatAt; public float BoatHead; public Vector4 Oars; public bool Anchored; public Vector3 AnchorAt;
        /// <summary>The angler sits in it, and has the oars in the hands instead of the rod.</summary>
        public bool Aboard => Boat == Berth.Afloat; public bool AtOars;

        public void Write(BinaryWriter w)
        {
            Put(w, Feet); w.Write(Yaw); w.Write(Pitch); w.Write(Raised); w.Write(Back); w.Write(Rod); w.Write(Bobber); w.Write(Lamp); w.Write((byte)Doing);
            Put(w, Float); w.Write(Dip); w.Write(Tilt); w.Write(LineOut); w.Write(Kind); w.Write(Weight); w.Write(Pull); Put(w, Fish); w.Write(Rests); Put(w, Stand); w.Write(StandYaw); w.Write(Weak);
            w.Write((byte)Boat); w.Write(BoatAt.X); w.Write(BoatAt.Y); w.Write(BoatHead); foreach (float f in new[] { Oars.X, Oars.Y, Oars.Z, Oars.W }) w.Write((sbyte)M.Clamp(f * 100, -127, 127)); w.Write(AtOars); w.Write(Anchored); if (Anchored) Put(w, AnchorAt);
            w.Write(Second); if (Second) { w.Write(Other); Put(w, Lies); w.Write(LiesYaw); Put(w, Out); w.Write(Nods); w.Write(Calls); }
            w.Write((sbyte)M.Clamp(Bow.X * 10, -127, 127)); w.Write((sbyte)M.Clamp(Bow.Y * 10, -127, 127));
        }

        public static Stance Read(BinaryReader r)
        {
            var p = new Stance { Feet = Get3(r), Yaw = One(r), Pitch = One(r), Raised = One(r, 1), Back = One(r, 1), Rod = r.ReadByte(), Bobber = r.ReadByte(), Lamp = r.ReadBoolean(), Doing = (Doing)Math.Min((byte)4, r.ReadByte()), Float = Get3(r), Dip = One(r, 2), Tilt = One(r, 1), LineOut = One(r, 300), Kind = r.ReadByte(), Weight = One(r, 60), Pull = One(r, 500), Fish = Get3(r), Rests = r.ReadBoolean(), Stand = Get3(r), StandYaw = One(r), Weak = r.ReadBoolean() };
            p.Boat = (Berth)Math.Min((byte)2, r.ReadByte()); p.BoatAt = new Vector2(One(r, 400), One(r, 400)); p.BoatHead = One(r, 1000); p.Oars = new Vector4(r.ReadSByte(), r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 100; p.AtOars = r.ReadBoolean(); p.Anchored = r.ReadBoolean(); if (p.Anchored) p.AnchorAt = Get3(r);
            p.Second = r.ReadBoolean(); if (p.Second) { p.Other = r.ReadByte(); p.Lies = Get3(r); p.LiesYaw = One(r); p.Out = Get3(r); p.Nods = One(r, 2); p.Calls = r.ReadBoolean(); if (p.Other >= Shop.Rods.Length) p.Other = 0; }
            p.Bow = new Vector2(r.ReadSByte(), r.ReadSByte()) / 10;
            if (p.Kind >= Species.All.Length) p.Kind = 255; if (p.Rod >= Shop.Rods.Length) p.Rod = 0; if (p.Bobber >= Shop.Floats.Length) p.Bobber = 0; return p;
        }

        internal static void Put(BinaryWriter w, Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        /// <summary>Numbers from outside are kept to sensible sizes, so that a broken message cannot break the game.</summary>
        internal static float One(BinaryReader r, float most = 2000) { float f = r.ReadSingle(); return float.IsNaN(f) ? 0 : M.Clamp(f, -most, most); }
        internal static Vector3 Get3(BinaryReader r) => new Vector3(One(r), One(r), One(r));
    }

    /// <summary>Somebody else on the lake.</summary>
    public sealed class Mate { public byte Id; public string Name; public Stance Now, Before; public float Since; }

    /// <summary>
    /// Several anglers on one lake. One of them hosts: that computer moves the fish and the clock, and passes on what the
    /// others do. Plain TCP, a few small messages; nothing here knows of Unity.
    /// </summary>
    public sealed class Party : IDisposable
    {
        public const int Version = 10, FirstPort = 27180, Ports = 16, Most = 4, KeyBits = 24;
        public enum State { Joining, Open, Closed }
        enum Msg : byte { Hello, Welcome, Refuse, Joined, Left, Pose, Lake, Fish, Deed, Say, Ping, Board, Give, Caught, Prize, Net }

        /// <summary>One open connection, with a thread that reads and one that writes.</summary>
        sealed class Link : IDisposable
        {
            readonly TcpClient tcp; readonly BlockingCollection<byte[]> outbox = new BlockingCollection<byte[]>(new ConcurrentQueue<byte[]>()); public readonly ConcurrentQueue<byte[]> Inbox = new ConcurrentQueue<byte[]>();
            public volatile bool Dead; public volatile Mate Mate; public float Age, Heard; public readonly string From;

            public Link(TcpClient tcp)
            {
                this.tcp = tcp; tcp.NoDelay = true; tcp.SendTimeout = 8000; try { From = ((IPEndPoint)tcp.Client.RemoteEndPoint).Address.ToString(); } catch { From = ""; }
                new Thread(ReadOn) { IsBackground = true, Name = "lake in" }.Start(); new Thread(WriteOn) { IsBackground = true, Name = "lake out" }.Start();
            }

            void ReadOn()
            {
                try
                {
                    var s = tcp.GetStream(); var head = new byte[2];
                    while (!Dead) { Fill(s, head, 2); int n = head[0] | head[1] << 8; if (n < 1 || Mate == null && n > 512 || Inbox.Count > 4000) break; var b = new byte[n]; Fill(s, b, n); Inbox.Enqueue(b); }
                }
                catch { } Dead = true;
            }

            static void Fill(Stream s, byte[] b, int n) { int at = 0; while (at < n) { int k = s.Read(b, at, n - at); if (k <= 0) throw new EndOfStreamException(); at += k; } }

            void WriteOn()
            {
                try { var s = tcp.GetStream(); foreach (var b in outbox.GetConsumingEnumerable()) s.Write(b, 0, b.Length); } catch { } Dead = true; try { tcp.Close(); } catch { }
            }

            public void Send(byte[] b) { if (Dead) return; if (outbox.Count > 2000) { Dead = true; return; } try { outbox.Add(b); } catch { } }
            /// <summary>Lets what is waiting go out, then closes.</summary>
            public void Dispose() { try { outbox.CompleteAdding(); } catch { } }
        }

        public State Now = State.Joining; public string Trouble; public readonly bool Hosting; public readonly string Name; public World World;
        public readonly List<Mate> Mates = new List<Mate>(); public readonly Queue<string> News = new Queue<string>(); 
        /// <summary>This angler's number on the lake (the host has 0), the board at the lodge, money that is due to this angler, and the numbers of friends who hold a net under this angler's fish.</summary>
        public byte Me { get; private set; } public Board Board { get; private set; } public readonly Queue<float> Due = new Queue<float>(); public readonly Queue<byte> Nets = new Queue<byte>();
        public int Port { get; private set; } public uint Key { get; private set; }

        readonly List<Link> links = new List<Link>(); readonly ConcurrentQueue<TcpClient> arrived = new ConcurrentQueue<TcpClient>(); readonly Dictionary<string, int> wrong = new Dictionary<string, int>(); TcpListener door; Link host; float poseIn, lakeIn, pingIn; readonly List<int> counts = new List<int>(); volatile TcpClient reached; volatile string failed; bool shut;

        static string Clean(string s, int most) { var b = new StringBuilder(); foreach (char c in s ?? "") if (!char.IsControl(c) && c != '<' && c != '>' && b.Length < most) b.Append(c); return b.ToString().Trim(); }
        public static string CleanName(string s) { s = Clean(s, 18); return s.Length == 0 ? "Angler" : s; }

        // ---- opening and joining ----

        Party(World w, string name, bool hosting) { World = w; Name = CleanName(name); Hosting = hosting; }

        /// <summary>Opens this lake for others. Throws if no port is free.</summary>
        public static Party Host(World w, string name)
        {
            var p = new Party(w, name, true); var random = new byte[4]; using (var g = RandomNumberGenerator.Create()) g.GetBytes(random); p.Key = BitConverter.ToUInt32(random, 0) & ((1u << KeyBits) - 1);
            for (int i = 0; ; i++) try { p.door = new TcpListener(IPAddress.Any, FirstPort + i); p.door.Start(4); p.Port = FirstPort + i; break; } catch (SocketException) when (i < Ports - 1) { }
            new Thread(() => { try { while (!p.shut) { var c = p.door.AcceptTcpClient(); if (p.arrived.Count > 8) c.Close(); else p.arrived.Enqueue(c); } } catch { } }) { IsBackground = true, Name = "lake door" }.Start();
            foreach (var s in w.Shoals.All) p.counts.Add(Mark(s)); w.Told += p.Tell; p.Now = State.Open; return p;
        }

        /// <summary>Begins to join another's lake. When Now turns Open, World is theirs.</summary>
        public static Party Join(string code, string name)
        {
            var p = new Party(null, name, false); if (!Unpack(code, out var ip, out int port, out uint key)) { p.Now = State.Closed; p.Trouble = "That code is not complete. It has twelve letters and numbers."; return p; }
            p.Port = port; p.Key = key; new Thread(() =>
            {
                var c = new TcpClient(); try { var t = c.BeginConnect(ip, port, null, null); if (!t.AsyncWaitHandle.WaitOne(8000)) throw new TimeoutException(); c.EndConnect(t); p.reached = c; } catch { p.failed = "Nobody answered. Is the lake still open, and is the code right?"; try { c.Close(); } catch { } }
            }) { IsBackground = true, Name = "lake knock" }.Start(); return p;
        }

        // Twelve letters hold the address, the port and a key that nobody can guess. No letters that look alike.
        const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string Pack(IPAddress ip, int port, uint key)
        {
            var b = ip.GetAddressBytes(); ulong v = (ulong)((uint)b[0] << 24 | (uint)b[1] << 16 | (uint)b[2] << 8 | b[3]) << 28 | (ulong)((port - FirstPort) & 15) << 24 | key & 0xFFFFFF; v ^= 0x5A3C96E1B27D48F & ((1UL << 60) - 1);
            var s = new StringBuilder(); for (int i = 11; i >= 0; i--) { s.Append(Letters[(int)(v >> i * 5 & 31)]); if (i % 4 == 0 && i > 0) s.Append('-'); } return s.ToString();
        }

        public static bool Unpack(string code, out IPAddress ip, out int port, out uint key)
        {
            ip = null; port = 0; key = 0; ulong v = 0; int n = 0; foreach (char c in (code ?? "").ToUpperInvariant()) { if (c == '-' || c == ' ') continue; int k = Letters.IndexOf(c); if (k < 0) return false; v = v << 5 | (uint)k; n++; } if (n != 12) return false;
            v ^= 0x5A3C96E1B27D48F & ((1UL << 60) - 1); key = (uint)(v & 0xFFFFFF); port = FirstPort + (int)(v >> 24 & 15); uint a = (uint)(v >> 28); ip = new IPAddress(new[] { (byte)(a >> 24), (byte)(a >> 16), (byte)(a >> 8), (byte)a }); return true;
        }

        /// <summary>This computer's address at home.</summary>
        public static IPAddress HomeAddress()
        {
            // Asks which address would be used to go out. Nothing is sent.
            try { using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); s.Connect("192.0.2.1", 9); return ((IPEndPoint)s.LocalEndPoint).Address; } catch { return IPAddress.Loopback; }
        }

        // ---- messages ----

        static byte[] Make(Msg m, Action<BinaryWriter> fill)
        {
            using var s = new MemoryStream(); using var w = new BinaryWriter(s, Encoding.UTF8); w.Write((ushort)0); w.Write((byte)m); fill?.Invoke(w); w.Flush(); var b = s.ToArray(); int n = b.Length - 2; if (n > 65535) throw new InvalidOperationException("Message too long"); b[0] = (byte)n; b[1] = (byte)(n >> 8); return b;
        }

        void All(byte[] b, Link but = null) { foreach (var l in links) if (l.Mate != null && l != but) l.Send(b); }

        static byte[] LakeNow(World w) => Make(Msg.Lake, o =>
        {
            o.Write(w.Hours); o.Write(w.Pace); o.Write((byte)w.Shoals.All.Count);
            foreach (var s in w.Shoals.All) { o.Write((short)(s.At.X * 100)); o.Write((short)(s.At.Y * 100)); o.Write((short)(s.Goal.X * 100)); o.Write((short)(s.Goal.Y * 100)); o.Write((ushort)(s.Depth * 1000)); o.Write((byte)M.Clamp(s.Keen * 200, 0, 255)); o.Write((byte)(M.Clamp01(s.Alarm) * 255)); }
            o.Write((byte)w.Shoals.Feeds.Count); foreach (var f in w.Shoals.Feeds) { o.Write((short)(f.At.X * 100)); o.Write((short)(f.At.Y * 100)); o.Write((byte)(M.Clamp(f.Left, 0, 2) * 120)); }
        });

        /// <summary>Changes whenever a shoal's fish must be sent again.</summary>
        static int Mark(Shoal s) => s.Old ? (s.Fish.Count > 0 ? BitConverter.ToInt32(BitConverter.GetBytes(s.Fish[0]), 0) : 0) ^ s.Life << 1 : s.Fish.Count;
        static byte[] FishOf(World w, int i) => Make(Msg.Fish, o => { var s = w.Shoals.All[i]; o.Write((byte)i); o.Write((byte)s.Life); o.Write((byte)s.Fish.Count); foreach (var kg in s.Fish) o.Write(kg); });

        void TakeLake(BinaryReader r, bool first)
        {
            World.Hours = r.ReadDouble(); World.Pace = M.Clamp(Stance.One(r, 10), 0.1f, 10); int n = r.ReadByte(); for (int i = 0; i < n; i++)
            {
                var at = new Vector2(r.ReadInt16(), r.ReadInt16()) / 100; var goal = new Vector2(r.ReadInt16(), r.ReadInt16()) / 100; float depth = r.ReadUInt16() / 1000f, keen = r.ReadByte() / 200f, alarm = r.ReadByte() / 255f; if (i >= World.Shoals.All.Count) continue; var s = World.Shoals.All[i];
                s.At = first || Vector2.Distance(s.At, at) > 3 ? at : Vector2.Lerp(s.At, at, 0.3f); s.Goal = goal; s.Depth = depth; s.Keen = keen; s.Alarm = alarm;
            }
            n = r.ReadByte(); World.Shoals.Feeds.Clear(); for (int i = 0; i < n; i++) World.Shoals.Feeds.Add(new Feed { At = new Vector2(r.ReadInt16(), r.ReadInt16()) / 100, Left = r.ReadByte() / 120f });
        }

        void TakeFish(BinaryReader r) { int i = r.ReadByte(), life = r.ReadByte(), n = r.ReadByte(); if (i >= World.Shoals.All.Count) return; var s = World.Shoals.All[i]; var f = s.Fish; if (s.Old && s.Life != life) { s.Life = life; World.Shoals.Dress(s, 0); } f.Clear(); for (int k = 0; k < n; k++) f.Add(M.Clamp(Stance.One(r, 60), 0.001f, 60)); }

        void Tell(Deed d) { var b = Make(Msg.Deed, w => { w.Write((byte)d.What); w.Write((short)d.Shoal); w.Write(d.At.X); w.Write(d.At.Y); w.Write(d.A); w.Write(d.B); }); if (Hosting) lakeIn = Math.Min(lakeIn, 0.1f); else host?.Send(b); }

        /// <summary>Says something to everybody: a greeting, or a catch.</summary>
        public void Say(string text) { text = Clean(text, 120); if (text.Length == 0) return; if (Hosting) text = Name + ": " + text; var b = Make(Msg.Say, w => w.Write(text)); if (Hosting) All(b); else host?.Send(b); }

        // ---- the board, and the net ----

        void Show() { if (Hosting) { var b = Board; All(Make(Msg.Board, b.Write)); } }
        string NameOf(byte id) => id == Me ? Name : Mates.Find(m => m.Id == id)?.Name ?? "Somebody";

        /// <summary>The host's computer looks at the day: a new one brings a new order, and the prize for the last.</summary>
        void Today()
        {
            int day = Sky.Day(World.Hours); if (Board != null && Board.Day == day) return; var best = Board != null && Mates.Count > 0 ? Board.Best : null;
            if (best != null) { var old = Board; if (best.Id == 0) Owe(old.Prize); Won(best, old.Prize); All(Make(Msg.Prize, w => { w.Write(best.Id); w.Write(best.Name); w.Write(best.Kind); w.Write(best.Heaviest); w.Write(old.Prize); })); }
            Board = Board.Of(World.Seed, day, Mates.Count + 1); Show();
        }

        void Won(Share s, float prize) { if (s.Kind < Species.All.Length) News.Enqueue($"{(s.Id == Me ? "You have" : s.Name + " has")} the heaviest fish of the day, a {Species.All[s.Kind].Name.ToLowerInvariant()}" + (Prices.On ? $", and the prize of ${prize:0}" : "")); }
        /// <summary>Money that is due to this angler. Each game decides for itself whether there is any, whatever the others play.</summary>
        void Owe(float money) { if (Prices.On) Due.Enqueue(money); }
        void Filled() { float part = Board.PartOf(Me); News.Enqueue("The kitchen's large order is filled" + (part <= 0 ? "" : Prices.On ? $". Your part is ${part:0}" : ". Some of the fish were yours")); if (part > 0) Owe(part); }

        /// <summary>Tells the lake of a fish that this angler has landed.</summary>
        public void Caught(Species kind, float kg) { if (Now != State.Open) return; if (Hosting) TakeCatch(0, Name, kind, kg); else host?.Send(Make(Msg.Caught, w => { w.Write((byte)Array.IndexOf(Species.All, kind)); w.Write(kg); })); }
        void TakeCatch(byte id, string name, Species kind, float kg) { if (Board == null || kg <= 0) return; Board.Caught(id, name, kind, kg); Show(); }

        /// <summary>Brings a fish for the common order.</summary>
        public void Give(Species kind, float kg) { if (Now != State.Open) return; if (Hosting) TakeGift(0, Name, kind, kg); else host?.Send(Make(Msg.Give, w => { w.Write((byte)Array.IndexOf(Species.All, kind)); w.Write(kg); })); }
        void TakeGift(byte id, string name, Species kind, float kg) { if (Board == null) return; bool full = Board.Give(id, name, kind, kg); Show(); if (full) Filled(); }

        /// <summary>Holds the net under a friend's fish. The friend's own computer decides whether it is close and tired enough.</summary>
        public void Net(byte whose) { byte me = Me; if (Now != State.Open) return; var b = Make(Msg.Net, w => { w.Write(whose); w.Write(me); }); if (Hosting) links.Find(l => l.Mate?.Id == whose)?.Send(b); else host?.Send(b); }

        // ---- each frame ----

        public void Step(float dt, in Stance mine)
        {
            if (Now == State.Closed) return; foreach (var m in Mates) m.Since += dt; var me = mine; if (Hosting) StepHost(dt, me); else StepGuest(dt, me);
        }

        void StepHost(float dt, Stance mine)
        {
            while (arrived.TryDequeue(out var c)) { var l = new Link(c); if (wrong.TryGetValue(l.From, out int k) && k >= 5 || links.Count > 8) { l.Dead = true; l.Dispose(); } else links.Add(l); }
            Today(); for (int i = links.Count - 1; i >= 0; i--)
            {
                var l = links[i]; l.Age += dt; l.Heard += dt; try { for (int n = 0; n < 200 && !l.Dead && l.Inbox.TryDequeue(out var b); n++) { l.Heard = 0; FromGuest(l, b); } } catch { l.Dead = true; }
                if (l.Mate == null && l.Age > 6 || l.Heard > 20) l.Dead = true; if (!l.Dead) continue; links.RemoveAt(i); l.Dispose(); if (l.Mate == null) continue; Mates.Remove(l.Mate); News.Enqueue(l.Mate.Name + " has gone home"); byte id = l.Mate.Id; All(Make(Msg.Left, w => w.Write(id))); Board.Gone(id); Show();
            }
            poseIn -= dt; if (poseIn <= 0) { poseIn = 1 / 15f; var p = mine; All(Make(Msg.Pose, w => { w.Write((byte)0); p.Write(w); })); }
            for (int i = 0; i < counts.Count; i++) if (Mark(World.Shoals.All[i]) != counts[i]) { counts[i] = Mark(World.Shoals.All[i]); All(FishOf(World, i)); }
            lakeIn -= dt; if (lakeIn <= 0 && links.Count > 0) { lakeIn = 0.5f; All(LakeNow(World)); }
        }

        void FromGuest(Link l, byte[] b)
        {
            using var r = new BinaryReader(new MemoryStream(b), Encoding.UTF8); var m = (Msg)r.ReadByte();
            if (l.Mate == null)
            {
                if (m != Msg.Hello) { l.Dead = true; return; } int version = r.ReadInt32(); uint key = r.ReadUInt32(); string name = CleanName(r.ReadString()), no = null;
                if (key != Key) { wrong[l.From] = (wrong.TryGetValue(l.From, out int k) ? k : 0) + 1; no = "That code is no longer right. Ask for the new one."; } else if (version != Version) no = "Your game and the host's are of different versions."; else if (Mates.Count >= Most - 1) no = "The lake is full: four anglers at most.";
                if (no != null) { l.Send(Make(Msg.Refuse, w => w.Write(no))); l.Dead = true; return; }
                byte id = 1; while (Mates.Exists(x => x.Id == id)) id++; l.Mate = new Mate { Id = id, Name = name, Now = new Stance { Kind = 255 } };
                l.Send(Make(Msg.Welcome, w => { w.Write(id); w.Write(World.Seed); w.Write(World.Hours); w.Write((byte)(Mates.Count + 1)); w.Write((byte)0); w.Write(Name); foreach (var x in Mates) { w.Write(x.Id); w.Write(x.Name); } })); l.Send(LakeNow(World)); for (int i = 0; i < World.Shoals.All.Count; i++) l.Send(FishOf(World, i));
                All(Make(Msg.Joined, w => { w.Write(id); w.Write(name); }), l); Mates.Add(l.Mate); News.Enqueue(name + " has come to the lake"); Today();
                // Before anything has been brought, the order still grows with every angler who comes.
                if (Board.Given <= 0) { var was = Board; Board = Board.Of(World.Seed, was.Day, Mates.Count + 1); Board.Shares.AddRange(was.Shares); } Show(); return;
            }
            switch (m)
            {
                case Msg.Pose: { var p = Stance.Read(r); Seen(l.Mate, p); byte id = l.Mate.Id; All(Make(Msg.Pose, w => { w.Write(id); p.Write(w); }), l); break; }
                case Msg.Caught: case Msg.Give: { int k = r.ReadByte(); float kg = Stance.One(r, 60); if (k >= Species.All.Length) break; if (m == Msg.Give) TakeGift(l.Mate.Id, l.Mate.Name, Species.All[k], kg); else TakeCatch(l.Mate.Id, l.Mate.Name, Species.All[k], kg); break; }
                case Msg.Net: { byte whose = r.ReadByte(), who = l.Mate.Id; if (whose == 0) Nets.Enqueue(who); else links.Find(x => x.Mate?.Id == whose)?.Send(Make(Msg.Net, w => { w.Write(whose); w.Write(who); })); break; }
                case Msg.Deed: { var d = new Deed { What = (Deed.Kind)r.ReadByte(), Shoal = r.ReadInt16(), At = new Vector2(Stance.One(r), Stance.One(r)), A = Stance.One(r, 60), B = Stance.One(r, 1) }; if (d.What == Deed.Kind.Scare) d.A = Math.Min(d.A, 12); World.Apply(d); lakeIn = Math.Min(lakeIn, 0.1f); break; }
                case Msg.Say: { string text = Clean(r.ReadString(), 120); News.Enqueue(l.Mate.Name + ": " + text); string line = l.Mate.Name + ": " + text; All(Make(Msg.Say, w => w.Write(line)), l); break; }
            }
        }

        static void Seen(Mate m, in Stance p) { m.Before = m.Since > 2 || Vector3.Distance(m.Now.Feet, p.Feet) > 8 ? p : m.Now; m.Now = p; m.Since = 0; }

        void StepGuest(float dt, Stance mine)
        {
            if (host == null)
            {
                if (failed != null) { Trouble = failed; Now = State.Closed; return; } if (reached == null) return;
                host = new Link(reached) { Mate = new Mate() }; host.Send(Make(Msg.Hello, w => { w.Write(Version); w.Write(Key); w.Write(Name); })); return;
            }
            host.Heard += dt; try { while (host.Inbox.TryDequeue(out var b)) { host.Heard = 0; FromHost(b); if (Now == State.Closed) return; } } catch { host.Dead = true; }
            if (host.Dead || host.Heard > 15) { Trouble ??= Now == State.Joining ? "The host did not let you in." : "The connection to the host was lost."; Close(); return; }
            poseIn -= dt; if (Now == State.Open && poseIn <= 0) { poseIn = 1 / 15f; var p = mine; host.Send(Make(Msg.Pose, w => p.Write(w))); }
        }

        void FromHost(byte[] b)
        {
            using var r = new BinaryReader(new MemoryStream(b), Encoding.UTF8); var m = (Msg)r.ReadByte(); if (World == null && m != Msg.Welcome && m != Msg.Refuse) return;
            switch (m)
            {
                case Msg.Refuse: Trouble = Clean(r.ReadString(), 120); Close(); break;
                case Msg.Welcome:
                    Me = r.ReadByte(); int seed = r.ReadInt32(); double hours = r.ReadDouble(); if (!(hours >= 0 && hours < 1e7)) throw new InvalidDataException(); World = new World(seed, hours) { Follows = true }; World.Told += Tell; int n = r.ReadByte(); for (int i = 0; i < n && i < Most; i++) Mates.Add(new Mate { Id = r.ReadByte(), Name = CleanName(r.ReadString()), Now = new Stance { Kind = 255 } }); fresh = true; Now = State.Open; News.Enqueue("You are at " + Mates[0].Name + "'s lake"); break;
                case Msg.Joined: { var x = new Mate { Id = r.ReadByte(), Name = CleanName(r.ReadString()), Now = new Stance { Kind = 255 } }; Mates.RemoveAll(q => q.Id == x.Id); if (Mates.Count < Most) Mates.Add(x); News.Enqueue(x.Name + " has come to the lake"); break; }
                case Msg.Left: { byte id = r.ReadByte(); var x = Mates.Find(q => q.Id == id); if (x != null) { Mates.Remove(x); News.Enqueue(x.Name + " has gone home"); } break; }
                case Msg.Pose: { byte id = r.ReadByte(); var p = Stance.Read(r); var x = Mates.Find(q => q.Id == id); if (x != null) Seen(x, p); break; }
                case Msg.Lake: TakeLake(r, fresh); fresh = false; break; case Msg.Fish: TakeFish(r); break;
                case Msg.Board: { bool was = Board != null && Board.Full; int day = Board?.Day ?? -1; Board = Board.Read(r); if (Board.Full && day == Board.Day && !was) Filled(); break; }
                case Msg.Prize: { var s = new Share { Id = r.ReadByte(), Name = CleanName(r.ReadString()), Kind = r.ReadByte(), Heaviest = Stance.One(r, 60) }; float prize = M.Clamp(Stance.One(r, 200), 0, 200); if (s.Id == Me) Owe(prize); Won(s, prize); break; }
                case Msg.Net: { r.ReadByte(); Nets.Enqueue(r.ReadByte()); break; }
                 case Msg.Say: News.Enqueue(Clean(r.ReadString(), 160)); break;
            }
        }

        bool fresh;

        void Close() { Now = State.Closed; if (World != null) World.Told -= Tell; host?.Dispose(); foreach (var l in links) l.Dispose(); links.Clear(); Mates.Clear(); shut = true; try { door?.Stop(); } catch { } }
        public void Dispose() { if (Now != State.Closed) Close(); }
    }
}
