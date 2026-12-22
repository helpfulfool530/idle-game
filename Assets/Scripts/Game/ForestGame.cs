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
        /// <summary>A gap longer than this between frames counts as being away, such as a hidden browser tab.</summary>
        const double AwayAfter = 15;

        public Forest Forest { get; private set; }

        double speed = 1, lastFrame;
        float sinceSave;
        string saveKey = "liber_silvae_v1";
        Book book;

        static double Now => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

        void Awake()
        {
            Application.targetFrameRate = -1;
            speed = SpeedFromAddress(Application.absoluteURL);
            if (speed != 1) saveKey += "_fast";
            Forest = new Forest(Load());
            lastFrame = Now;
            book = gameObject.AddComponent<Book>();
            book.Open(this);
            if (Forest.S.lastSeenUnix > 0) ComeBack(Now - Forest.S.lastSeenUnix);
        }

        static double SpeedFromAddress(string url)
        {
            int at = (url ?? "").IndexOf("speed=", StringComparison.Ordinal);
            if (at < 0) return 1;
            string value = url.Substring(at + 6).Split('&', '#')[0];
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0
                ? Math.Min(v, 1000) : 1;
        }

        void Update()
        {
            double now = Now, dt = Math.Max(0, now - lastFrame);
            lastFrame = now;
            if (dt > AwayAfter) ComeBack(dt);
            else
            {
                double acorns = Forest.Tick(dt * speed);
                if (acorns > 0) book.Say("An acorn falleth: " + Scribe.Number(acorns) + " light");
            }
            sinceSave += Time.unscaledDeltaTime;
            if (sinceSave > SaveEvery) Save();
        }

        void ComeBack(double seconds)
        {
            double light = Forest.ReturnAfter(seconds);
            if (light > 0 && seconds > 60) book.WelcomeBack(seconds, light);
        }

        ForestState Load()
        {
            string json = PlayerPrefs.GetString(saveKey, "");
            if (json == "") return null;
            try { return JsonUtility.FromJson<ForestState>(json); }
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
            Forest.S.lastSeenUnix = (long)Now;
            PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(Forest.S));
            PlayerPrefs.Save();
        }

        public void BeginAnew()
        {
            Forest = new Forest();
            Save();
        }

        void OnApplicationPause(bool paused) { if (paused && Forest != null) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused && Forest != null) Save(); }
        void OnApplicationQuit() => Save();
    }
}
