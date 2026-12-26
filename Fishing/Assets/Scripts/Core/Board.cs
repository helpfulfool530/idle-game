using System;
using System.Collections.Generic;
using System.IO;

namespace Fishing.Core
{
    /// <summary>What one angler has brought to the common order today, and the heaviest fish that angler has caught.</summary>
    public sealed class Share { public byte Id; public string Name; public float Kilos, Heaviest; public byte Kind = 255; }

    /// <summary>
    /// The board at the lodge when several anglers fish one lake: a large order that all fill together, and the heaviest fish of the day, which wins a prize.
    /// The host's computer keeps it, and the others get a copy whenever something on it changes.
    /// </summary>
    public sealed class Board
    {
        /// <summary>What the kitchen may ask for: a word for it, the kinds that count, and the kilograms for each angler.</summary>
        static readonly (string Word, string[] Kinds, float Each)[] wants =
        {
            ("trout", new[] { "cutthroat", "rainbow" }, 1.6f), ("perch and bluegill", new[] { "perch", "bluegill" }, 1.5f), ("carp", new[] { "carp" }, 5), ("bass", new[] { "bass" }, 1.8f),
            ("peamouth and pikeminnow", new[] { "peamouth", "pikeminnow" }, 1.6f), ("crappie and perch", new[] { "crappie", "perch" }, 1.5f), ("bullhead", new[] { "bullhead" }, 1.2f),
            ("brook trout", new[] { "brook" }, 1.1f), ("grayling and whitefish", new[] { "grayling", "whitefish" }, 1.3f),
            ("salmon and steelhead", new[] { "steelhead", "coho", "chinook" }, 5), ("smallmouth bass", new[] { "smallmouth" }, 1.6f), ("trout and whitefish", new[] { "cutthroat", "whitefish" }, 1.6f),
        };

        /// <summary>So many of them, the first ones, are for the lake, the next for the tarn, and the others for the river.</summary>
        const int AtLake = 7, AtTarn = 2;

        public int Day; byte what; public float Wanted, Pays, Prize; public bool Full; public readonly List<Share> Shares = new List<Share>();
        public string Word => wants[what].Word; public float Given { get { float s = 0; foreach (var x in Shares) s += x.Kilos; return s; } }
        public bool Takes(string kind) => Array.IndexOf(wants[what].Kinds, kind) >= 0;
        public Share Best { get { Share b = null; foreach (var s in Shares) if (s.Heaviest > (b?.Heaviest ?? 0)) b = s; return b; } }
        /// <summary>What an angler's part of the order comes to.</summary>
        public float PartOf(byte id) { var s = Shares.Find(x => x.Id == id); return s == null || Given <= 0 ? 0 : Pays * s.Kilos / Given; }

        /// <summary>The order of a day. It grows with the number of anglers, and pays nearly twice what the market does.</summary>
        public static Board Of(int seed, int day, int anglers)
        {
            var r = new Rand((ulong)(seed * 613 + day * 31 + 7)); var b = new Board { Day = day, what = (byte)(World.WaterOf(seed) == 2 ? AtLake + AtTarn + r.Pick(wants.Length - AtLake - AtTarn) : World.WaterOf(seed) == 1 ? AtLake + r.Pick(AtTarn) : r.Pick(AtLake)) }; int n = Math.Max(2, anglers); float price = 0; foreach (string k in wants[b.what].Kinds) price += Species.Find(k).Price / wants[b.what].Kinds.Length;
            b.Wanted = (float)Math.Round(wants[b.what].Each * n * r.Range(0.85f, 1.2f), 1); b.Pays = (float)Math.Round(8 * n + b.Wanted * price * 1.8f); b.Prize = 15 + 5 * n; return b;
        }

        public Share Of(byte id, string name) { var s = Shares.Find(x => x.Id == id); if (s == null) Shares.Add(s = new Share { Id = id }); s.Name = name; return s; }

        /// <summary>Somebody brings a fish for the order. True if that fills it.</summary>
        public bool Give(byte id, string name, Species kind, float kg) { if (Full || !Takes(kind.Id) || kg <= 0) return false; Of(id, name).Kilos += Math.Min(kg, kind.Largest); if (Given < Wanted - 0.0005f) return false; Full = true; return true; }

        /// <summary>Somebody has caught a fish. True if it is now the heaviest of the day.</summary>
        public bool Caught(byte id, string name, Species kind, float kg) { kg = Math.Min(kg, kind.Largest); float most = Best?.Heaviest ?? 0; var s = Of(id, name); if (kg > s.Heaviest) { s.Heaviest = kg; s.Kind = (byte)Array.IndexOf(Species.All, kind); } return kg > most; }

        /// <summary>Somebody has gone home. What was brought stays, but the place is free for another.</summary>
        public void Gone(byte id) { var s = Shares.Find(x => x.Id == id); if (s != null) s.Id = 255; }

        public void Write(BinaryWriter w)
        {
            w.Write(Day); w.Write(what); w.Write(Wanted); w.Write(Pays); w.Write(Prize); w.Write(Full); w.Write((byte)Math.Min(20, Shares.Count)); for (int i = 0; i < Shares.Count && i < 20; i++) { var s = Shares[i]; w.Write(s.Id); w.Write(s.Name); w.Write(s.Kilos); w.Write(s.Heaviest); w.Write(s.Kind); }
        }

        public static Board Read(BinaryReader r)
        {
            var b = new Board { Day = r.ReadInt32(), what = (byte)Math.Min(r.ReadByte(), wants.Length - 1), Wanted = Stance.One(r, 200), Pays = Stance.One(r, 1000), Prize = Stance.One(r, 200), Full = r.ReadBoolean() }; int n = Math.Min((int)r.ReadByte(), 20);
            for (int i = 0; i < n; i++) { var s = new Share { Id = r.ReadByte(), Name = Party.CleanName(r.ReadString()), Kilos = Math.Max(0, Stance.One(r, 500)), Heaviest = Math.Max(0, Stance.One(r, 60)), Kind = r.ReadByte() }; if (s.Kind >= Species.All.Length) s.Kind = 255; b.Shares.Add(s); } return b;
        }
    }
}
