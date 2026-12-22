using System;
using System.Globalization;
using UnityEngine;

namespace LiberSilvae
{
    /// <summary>
    /// Runs the game: keeps time, saves and loads, and hands the rules to the book that shows them.
    /// Add ?speed=20 to the address to playtest faster; that uses its own save.
    /// </summary>
    public sealed class ForestGame : MonoBehaviour
    {
        const float SaveEvery = 10;
        const double Step = 0.1;

        public Grove Grove { get; private set; }
        /// <summary>0 stops the year; 1 is the common pace.</summary>
        public int Pace { get => Grove.S.pace; set => Grove.S.pace = value; }
        /// <summary>Set while a page that needs reading is open.</summary>
        public bool Reading;

        /// <summary>The time of year to the fraction of a tick, so that the sun moves smoothly.</summary>
        public double Moment => Grove.S.year.time + owed;

        double haste = 1, lastFrame, owed;
        float sinceSave;
        string saveKey = "liber_silvae_v2";
        Book book;

        static double Now => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        public static int FreshSeed => Environment.TickCount & 0x7FFFFFFF;

        void Awake()
        {
            haste = SpeedFromAddress(Application.absoluteURL);
            if (haste != 1) saveKey += "_fast";
            Grove = new Grove(Load());
            if (Pace < 0 || Pace > 2) Pace = 1;
            lastFrame = Now;
            book = gameObject.AddComponent<Book>();
            book.Open(this);
        }

        static double SpeedFromAddress(string url)
        {
            int at = (url ?? "").IndexOf("speed=", StringComparison.Ordinal);
            if (at < 0) return 1;
            string value = url.Substring(at + 6).Split('&', '#')[0];
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0
                ? Math.Min(v, 200) : 1;
        }

        void Update()
        {
            // The clock on the wall is used so that a year goes on in a browser tab that is out of sight.
            // A closed book does not move: the year waits.
            double now = Now, dt = Math.Max(0, now - lastFrame);
            lastFrame = now;
            var year = Grove.Year;
            if (year != null && !Reading && Pace > 0)
            {
                double rate = Pace * haste * (year.SunHeight > 0 ? 1 : TreeYear.NightPace);
                owed = Math.Min(owed + dt * rate, TreeYear.Length);
                while (owed >= Step && !year.Over)
                {
                    year.Tick(Step);
                    owed -= Step;
                    book.Notice();
                }
                Grove.S.played += dt;
            }
            if (year != null && year.Over) // the player may have closed the year while time stood still
            {
                owed = 0;
                book.WinterComes();
            }
            sinceSave += Time.unscaledDeltaTime;
            if (sinceSave > SaveEvery) Save();
        }

        GroveState Load()
        {
            string json = PlayerPrefs.GetString(saveKey, "");
            if (json == "") return null;
            try { return JsonUtility.FromJson<GroveState>(json); }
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
            PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(Grove.S));
            PlayerPrefs.Save();
        }

        public void BeginAnew()
        {
            Grove = new Grove();
            Save();
        }

        void OnApplicationPause(bool paused) { if (paused && Grove != null) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused && Grove != null) Save(); }
        void OnApplicationQuit() => Save();
    }
}
