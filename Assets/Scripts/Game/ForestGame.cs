using System;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LiberSilvae
{
    /// <summary>
    /// Runs the game: keeps time, saves and loads, and hands the rules to the book that shows them.
    /// Add ?speed=20 to the address to playtest faster; that uses its own save.
    /// Then &gift=900 also starts every wood with that much more sugar.
    /// </summary>
    public sealed class ForestGame : MonoBehaviour
    {
        const float SaveEvery = 3;
        /// <summary>Seconds in one day of the wood.</summary>
        const double DayLength = 2.4;

        public Codex Codex { get; private set; }
        /// <summary>0 stops the days; 1 is the common pace.</summary>
        public int Pace { get => Codex.S.pace; set => Codex.S.pace = value; }
        /// <summary>Set while a page that needs reading is open.</summary>
        public bool Reading;
        public bool Still => Reading || Pace == 0 || book.Waiting || Codex.Wood == null || Codex.Wood.Count == 0; // days wait for the first seed
        /// <summary>How much of today has passed, from 0 to 1.</summary>
        public float Hour => (float)Math.Min(1, owed);

        /// <summary>Extra sugar at the start of a wood, for play tests only.</summary>
        public int Gift { get; private set; }

        double haste = 1, lastFrame, owed;
        float sinceSave;
        string saveKey = "liber_silvae_v4";
        Book book;

        static double Now => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        public static int FreshSeed => Environment.TickCount & 0x7FFFFFFF;

        void Awake()
        {
            haste = FromAddress(Application.absoluteURL, "speed", 1, 200);
            if (haste != 1)
            {
                saveKey += "_fast";
                Gift = (int)FromAddress(Application.absoluteURL, "gift", 0, 1e6);
            }
            Codex = new Codex(Load());
            if (Pace < 0 || Pace > 2) Pace = 1;
            lastFrame = Now;
            book = gameObject.AddComponent<Book>();
            book.Open(this);
        }

        /// <summary>A number in the page's address, such as speed=20, or the fallback when it isn't there.</summary>
        static double FromAddress(string url, string name, double fallback, double most)
        {
            int at = (url ?? "").IndexOf(name + "=", StringComparison.Ordinal);
            if (at < 0) return fallback;
            string value = url.Substring(at + name.Length + 1).Split('&', '#')[0];
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0
                ? Math.Min(v, most) : fallback;
        }

        void Update()
        {
            // The clock on the wall is used so that the days go on in a browser tab that is out of sight.
            // A closed book does not move: the wood waits.
            double now = Now, dt = Math.Max(0, now - lastFrame);
            lastFrame = now;
            if (!Still)
            {
                owed = Math.Min(owed + dt * Pace * haste / DayLength, Wood.YearDays);
                while (owed >= 1 && !Still && !Codex.Wood.S.over)
                {
                    Codex.Wood.Day();
                    owed -= 1;
                    book.DayDone();
                }
                Codex.S.played += dt;
            }
            if (Still) owed = Math.Min(owed, 0.999);
            if (Codex.Wood != null && Codex.Wood.S.over && !book.Waiting && !Reading)
            {
                owed = 0;
                book.StormComes();
            }
            sinceSave += Time.unscaledDeltaTime;
            if (sinceSave > SaveEvery) Save();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void KeepSave(string key, string json);
        [DllImport("__Internal")] static extern string KeptSave(string key);
#else
        static void KeepSave(string key, string json) { }
        static string KeptSave(string key) => "";
#endif

        /// <summary>A browser's localStorage holds the newest copy, because it is written at once. PlayerPrefs hold older ones.</summary>
        CodexState Load() => Read(KeptSave(saveKey)) ?? Read(PlayerPrefs.GetString(saveKey, ""));

        CodexState Read(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<CodexState>(json); }
            catch (ArgumentException e)
            {
                // Keep the unreadable save aside rather than writing over it.
                Debug.LogWarning("Could not read the save: " + e.Message);
                PlayerPrefs.SetString(saveKey + "_unreadable", json);
                return null;
            }
        }

        public void Save()
        {
            sinceSave = 0;
            string json = JsonUtility.ToJson(Codex.S);
            KeepSave(saveKey, json);
            PlayerPrefs.SetString(saveKey, json);
            PlayerPrefs.Save();
        }

        public void BeginAnew()
        {
            Codex = new Codex();
            owed = 0;
            Save();
        }

        void OnApplicationPause(bool paused) { if (paused && Codex != null) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused && Codex != null) Save(); }
        void OnApplicationQuit() => Save();
    }
}
