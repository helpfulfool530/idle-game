using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LiberSeminum
{
    /// <summary>
    /// Runs the game: keeps time, saves and loads, and hands the rules to the folio that shows them.
    /// In a browser there is one book, and it opens by itself. The program for Windows and Linux has a title page and a shelf of three books.
    /// Add ?speed=8 to the address to playtest faster, &amp;rings=60 to start at the trunk, and &amp;wood=3 to start at a later wood; all use a save of their own.
    /// The program takes the same words after -try, as in -try "speed=8&amp;rings=60".
    /// </summary>
    public sealed class PackGame : MonoBehaviour
    {
        const float SaveEvery = 5;
        const double Step = 0.05;

        public Chronicle Chronicle { get; private set; }
        public Field Field => Chronicle.Field;
        /// <summary>0 stops the year, 1 is the common pace, 2 is twice that.</summary>
        public int Pace = 1;
        /// <summary>Set while something is open that needs reading or choosing.</summary>
        public bool Waiting;
        public string Address { get; private set; } = "";

#if UNITY_WEBGL && !UNITY_EDITOR
        static bool Program => false;
#else
        static bool Program => true;
#endif
        /// <summary>The books of the program, and which of them is open: 1 to 3, or 0 at the title page. In a browser there is no shelf.</summary>
        public Bookshelf Shelf { get; private set; }
        public int Place { get; private set; } = 1;
        public Settings Settings { get; private set; }
        /// <summary>Another program is in front, and the player wants the year to wait for that.</summary>
        bool Unseen => Program && Settings.rests && !Application.isFocused;
        bool troubled;

        double haste = 1, owed;
        float sinceSave;
        string saveKey = "liber_seminum_v1";
        Folio folio;

        public static uint FreshSeed => (uint)(Environment.TickCount & 0x7FFFFFFF) | 1;

        void Awake()
        {
            Address = Program ? Trying() : Application.absoluteURL ?? "";
            haste = Asked("speed", 1, 1, 60);
            bool test = Address.Contains("?");
            if (test) saveKey += "_test";
            if (Program)
            {
                Settings = Settings.Load();
                Shelf = new Bookshelf(Path.Combine(Application.persistentDataPath, test ? "Books for testing" : "Books"), json => Read(json) != null);
                Place = 0;
                Chronicle = new Chronicle();
            }
            else Take(Load());
            folio = gameObject.AddComponent<Folio>();
            folio.Open(this);
        }

        /// <summary>What was given to the program after -try, written as in an address.</summary>
        static string Trying()
        {
            var words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, "-try");
            return at >= 0 && at < words.Length - 1 ? "?" + words[at + 1] : "";
        }

        void Take(ChronicleState state)
        {
            Chronicle = new Chronicle(state);
            // For play tests of later years: a new book that opens at the trunk with rings to spend.
            int rings = (int)Asked("rings", 0, 0, 999);
            if (rings > 0 && Chronicle.S.years == 0 && !Chronicle.S.inYear) { Chronicle.S.years = 1; Chronicle.S.rings = rings; }
            // And for play tests of later woods: ?wood=3 stands at the fourth, with those before it grown.
            int wood = (int)Asked("wood", 0, 0, Wood.Heart);
            if (wood > 0 && Chronicle.S.years == 0 && !Chronicle.S.inYear) Chronicle.Pretend(wood);
        }

        // ---- The shelf

        public ChronicleState Peek(int place) => Read(Shelf.Read(place) ?? "");

        /// <summary>The book that was written in last, or 0 when there is none.</summary>
        public int Latest()
        {
            int latest = 0;
            long when = -1;
            for (int place = 1; place <= Bookshelf.Places; place++)
            {
                var s = Peek(place);
                if (s == null || s.saved <= when) continue;
                latest = place;
                when = s.saved;
            }
            return latest;
        }

        /// <summary>Opens a book of the shelf where it was left, or begins one in an empty place.</summary>
        public void OpenBook(int place)
        {
            Take(Peek(place));
            Chronicle.S.mute = Chronicle.S.quiet = false; // a book from a browser; here the settings say what is heard
            Place = place;
            Pace = 1;
            owed = 0;
            folio.Begin();
            Save();
        }

        /// <summary>Saves the open book and goes back to the title page.</summary>
        public void CloseBook()
        {
            Save(true);
            Place = 0;
            Chronicle = new Chronicle();
            folio.ToTitle();
        }

        public void ThrowAway(int place) => Shelf.ThrowAway(place);

        public void ShowFolder()
        {
            try { Directory.CreateDirectory(Shelf.Folder); }
            catch (Exception e) { Debug.LogWarning(e.Message); }
            Application.OpenURL(new Uri(Shelf.Folder).AbsoluteUri);
        }

        public void Quit()
        {
            Save(true);
            Application.Quit();
        }

        /// <summary>A number given in the address, as in ?speed=8&amp;year=3.</summary>
        public double Asked(string what, double otherwise, double least, double most)
        {
            int at = Address.IndexOf(what + "=", StringComparison.Ordinal);
            if (at < 0) return otherwise;
            string value = Address.Substring(at + what.Length + 1).Split('&', '#')[0];
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? Math.Max(least, Math.Min(most, v)) : otherwise;
        }

        void Update()
        {
            // A page that is out of sight does not run on: no one should lose a forest to another tab.
            double dt = Math.Min(Time.unscaledDeltaTime, 0.2f);
            if (Program)
            {
                if (AudioListener.pause != Unseen) AudioListener.pause = Unseen;
                if (Input.GetKeyDown(KeyCode.Escape)) folio.Escape();
                if (Input.GetKeyDown(KeyCode.F11)) Settings.Flip();
            }
            bool still = Unseen || folio.Menu != null && folio.Menu.Open;
            if (Chronicle.S.inYear && !Waiting && !still && Pace > 0)
            {
                owed = Math.Min(owed + dt * Pace * haste, 12);
                while (owed >= Step && !Field.S.over) { Field.Tick(Step); owed -= Step; }
                Chronicle.S.played += dt;
            }
            folio.Frame((float)dt, Waiting || still || Pace == 0 ? 0 : (float)(dt * Pace * haste));
            sinceSave += Time.unscaledDeltaTime;
            if (sinceSave > SaveEvery && !still) Save();
            if (Program && !troubled && !still && !Waiting && Shelf.Trouble != null)
            {
                troubled = true; // once is enough
                folio.Say("The Book Can't Be Saved", "The computer says:\n" + Shelf.Trouble + "\n\nYou can play on, but what happens now\nis lost when you leave.", "Go on");
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void KeepSave(string key, string json);
        [DllImport("__Internal")] static extern string KeptSave(string key);
#else
        static void KeepSave(string key, string json) { }
        static string KeptSave(string key) => "";
#endif

        /// <summary>The copy in localStorage is the newest; PlayerPrefs hold older saves, and everything outside a browser.</summary>
        ChronicleState Load() => Read(KeptSave(saveKey)) ?? Read(PlayerPrefs.GetString(saveKey, ""));

        ChronicleState Read(string json)
        {
            if (json == "") return null;
            if (Program)
            {
                // A save that was cut short has no end.
                if (!json.StartsWith("{") || !json.TrimEnd().EndsWith("}")) return null;
                try { return JsonUtility.FromJson<ChronicleState>(json); }
                catch (ArgumentException) { return null; }
            }
            try { return JsonUtility.FromJson<ChronicleState>(json); }
            catch (ArgumentException e)
            {
                // Keep the unreadable save aside rather than writing over it.
                Debug.LogWarning("Could not read the save: " + e.Message);
                PlayerPrefs.SetString(saveKey + "_unreadable", json);
                return null;
            }
        }

        /// <summary>Writes the open book down. In the program that happens beside the game, unless it must be done now.</summary>
        public void Save(bool now = false)
        {
            sinceSave = 0;
            if (Place == 0) return;
            Chronicle.S.saved = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string json = JsonUtility.ToJson(Chronicle.S);
            if (Program)
            {
                Shelf.Keep(Place, json);
                if (now) Shelf.Settle();
                return;
            }
            KeepSave(saveKey, json);
            PlayerPrefs.SetString(saveKey, json);
            PlayerPrefs.Save();
        }

        void OnApplicationPause(bool paused) { if (paused && Chronicle != null) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused && Chronicle != null) Save(); }
        void OnApplicationQuit() => Save(true);
    }
}
