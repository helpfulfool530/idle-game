using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LiberSeminum
{
    /// <summary>
    /// What the player has set on this computer, for all books. It lies beside the books' folder and not in it, because books may travel
    /// to another computer and its screen. The window and its size are not here: Unity remembers them by itself.
    /// </summary>
    [Serializable]
    public sealed class Settings
    {
        public bool vsync = true;
        /// <summary>Pictures in a second when vsync is off; 0 is as many as can be.</summary>
        public int frames = 60;
        /// <summary>From 0 to 10.</summary>
        public int music = 10, sounds = 10;
        /// <summary>The year stands still, and all is quiet, while another program is in front.</summary>
        public bool rests = true;

        public static readonly int[] Frames = { 30, 60, 120, 144, 240, 0 };

        static string Place => Path.Combine(Application.persistentDataPath, "settings.json");

        public static Settings Load()
        {
            Settings s = null;
            try { if (File.Exists(Place)) s = JsonUtility.FromJson<Settings>(File.ReadAllText(Place)); }
            catch (Exception e) { Debug.LogWarning("Could not read the settings: " + e.Message); }
            s = s ?? new Settings();
            s.music = Mathf.Clamp(s.music, 0, 10);
            s.sounds = Mathf.Clamp(s.sounds, 0, 10);
            if (Array.IndexOf(Frames, s.frames) < 0) s.frames = 60;
            s.Apply();
            return s;
        }

        public void Keep()
        {
            Apply();
            try { File.WriteAllText(Place, JsonUtility.ToJson(this, true)); }
            catch (Exception e) { Debug.LogWarning("Could not write the settings: " + e.Message); }
        }

        void Apply()
        {
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = vsync || frames == 0 ? -1 : frames;
        }

        /// <summary>The ways the game can lie on the screen. Only Windows lets a program have the screen for itself.</summary>
        public static readonly FullScreenMode[] Modes = Application.platform == RuntimePlatform.WindowsPlayer
            ? new[] { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed }
            : new[] { FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };

        public static string Name(FullScreenMode mode) =>
            mode == FullScreenMode.Windowed ? "Window" : mode == FullScreenMode.FullScreenWindow && Modes.Length > 2 ? "Borderless" : "Full screen";

        /// <summary>F11: from the window to the whole screen and back.</summary>
        public static void Flip()
        {
            var to = Screen.fullScreenMode == FullScreenMode.Windowed ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            var size = Likely(to);
            Screen.SetResolution(size.x, size.y, to);
        }

        static readonly Vector2Int[] common = { new Vector2Int(1280, 720), new Vector2Int(1280, 800), new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(3840, 2160) };

        public static Vector2Int Screenful => new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
        public static Vector2Int Now => new Vector2Int(Screen.width, Screen.height);

        /// <summary>The sizes to choose from, small to large, with the one in use among them. A window may have any size that fits; a full screen only those it knows.</summary>
        public static List<Vector2Int> Sizes(FullScreenMode mode)
        {
            var sizes = new List<Vector2Int>();
            void Add(Vector2Int s) { if (!sizes.Contains(s)) sizes.Add(s); }
            foreach (var r in Screen.resolutions) if (r.width >= 1024 && r.height >= 600) Add(new Vector2Int(r.width, r.height));
            var most = Screenful;
            foreach (var s in sizes) most = Vector2Int.Max(most, s);
            if (mode == FullScreenMode.Windowed) foreach (var s in common) if (s.x <= most.x && s.y <= most.y) Add(s);
            if (sizes.Count == 0) Add(Screenful);
            if (mode == Screen.fullScreenMode) Add(Now);
            sizes.Sort((a, b) => a.x != b.x ? a.x - b.x : a.y - b.y);
            return sizes;
        }

        /// <summary>A size to begin with when the way of showing changes: all of the screen, or a window that leaves some of it free.</summary>
        public static Vector2Int Likely(FullScreenMode mode)
        {
            if (mode == Screen.fullScreenMode) return Now;
            var sizes = Sizes(mode);
            var full = sizes[sizes.Count - 1];
            if (mode != FullScreenMode.Windowed) return full;
            var fits = sizes.FindAll(s => s.x <= full.x * 0.9f && s.y <= full.y * 0.9f);
            return fits.Count > 0 ? fits[fits.Count - 1] : sizes[0];
        }
    }
}
