using System;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LiberSeminum
{
    /// <summary>
    /// Runs the game: keeps time, saves and loads, and hands the rules to the folio that shows them.
    /// Add ?speed=8 to the address to playtest faster, &amp;rings=60 to start at the trunk, and &amp;wood=3 to start at a later wood; all use a save of their own.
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
        /// <summary>True while the feedback form lies over the game; the year stands still.</summary>
        public bool Away { get; private set; }

        double haste = 1, owed;
        float sinceSave;
        string saveKey = "liber_seminum_v1";
        Folio folio;

        public static uint FreshSeed => (uint)(Environment.TickCount & 0x7FFFFFFF) | 1;

        void Awake()
        {
            Address = Application.absoluteURL ?? "";
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false; // the game has no keys, and the feedback form beside it needs them
#endif
            haste = Asked("speed", 1, 1, 60);
            if (Address.Contains("?")) saveKey += "_test";
            Chronicle = new Chronicle(Load());
            // For play tests of later years: a new book that opens at the trunk with rings to spend.
            int rings = (int)Asked("rings", 0, 0, 999);
            if (rings > 0 && Chronicle.S.years == 0 && !Chronicle.S.inYear) { Chronicle.S.years = 1; Chronicle.S.rings = rings; }
            // And for play tests of later woods: ?wood=3 stands at the fourth, with those before it grown.
            int wood = (int)Asked("wood", 0, 0, Wood.Heart);
            if (wood > 0 && Chronicle.S.years == 0 && !Chronicle.S.inYear) Chronicle.Pretend(wood);
            folio = gameObject.AddComponent<Folio>();
            folio.Open(this);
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
            if (Chronicle.S.inYear && !Waiting && !Away && Pace > 0)
            {
                owed = Math.Min(owed + dt * Pace * haste, 12);
                while (owed >= Step && !Field.S.over) { Field.Tick(Step); owed -= Step; }
                Chronicle.S.played += dt;
            }
            folio.Frame((float)dt, Waiting || Away || Pace == 0 ? 0 : (float)(dt * Pace * haste));
            sinceSave += Time.unscaledDeltaTime;
            if (sinceSave > SaveEvery) Save();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void KeepSave(string key, string json);
        [DllImport("__Internal")] static extern string KeptSave(string key);
        [DllImport("__Internal")] static extern int FeedbackReady();
        [DllImport("__Internal")] static extern void FeedbackOpen(string place);
#else
        static void KeepSave(string key, string json) { }
        static string KeptSave(string key) => "";
        // Outside a browser the same form opens in the player's own browser, on a page of its own. So there is one way in, with one set of checks.
        const string FeedbackPage = "https://helpfulfool530.github.io/idle-game/packs/feedback.html";
        static int FeedbackReady() => 1;
        void FeedbackOpen(string place)
        {
            Application.OpenURL(FeedbackPage + "?place=" + Uri.EscapeDataString(place) + "&revision=" + Uri.EscapeDataString(Application.version) + "&screen=" + Screen.width + "x" + Screen.height);
            FeedbackClosed();
        }
#endif

        /// <summary>Whether there is a box that feedback can go to. Without one the game shows no button for it.</summary>
        public bool HearsFeedback => FeedbackReady() != 0;

        /// <summary>Opens the feedback form over the game. It is told where the player is, for a word like "this boss" says little without that.</summary>
        public void OpenFeedback()
        {
            if (Away) return;
            Save();
            Away = true;
            FeedbackOpen(Whereabouts());
        }

        /// <summary>Called by the page when the form is put away.</summary>
        [UnityEngine.Scripting.Preserve] public void FeedbackClosed() => Away = false;

        string Whereabouts()
        {
            var s = Chronicle.S;
            string where = s.wood < 0 ? "The valley map" : Wood.All[s.wood].Name;
            if (s.wood >= 0) where += ", year " + (s.years + 1);
            if (s.inYear) where += ", " + Field.SeasonNames[Field.S.season].ToLowerInvariant() + (Field.S.bossOut ? ", " + Field.Closing.Name : "");
            return where;
        }

        /// <summary>The copy in localStorage is the newest; PlayerPrefs hold older saves, and everything outside a browser.</summary>
        ChronicleState Load() => Read(KeptSave(saveKey)) ?? Read(PlayerPrefs.GetString(saveKey, ""));

        ChronicleState Read(string json)
        {
            if (json == "") return null;
            try { return JsonUtility.FromJson<ChronicleState>(json); }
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
            string json = JsonUtility.ToJson(Chronicle.S);
            KeepSave(saveKey, json);
            PlayerPrefs.SetString(saveKey, json);
            PlayerPrefs.Save();
        }

        public void BeginAnew()
        {
            Chronicle = new Chronicle();
            Save();
        }

        void OnApplicationPause(bool paused) { if (paused && Chronicle != null) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused && Chronicle != null) Save(); }
        void OnApplicationQuit() => Save();
    }
}
