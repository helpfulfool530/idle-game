using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>
    /// What a program has and a page in a browser does not need: the title page with the shelf of books, the settings, and the rest that
    /// Esc brings in the middle of a year. It lies over everything else, and it is drawn anew whenever something on it changes.
    /// </summary>
    public sealed class Menu
    {
        enum View { Shut, List, Books, Settings, Picture, Credits, Ask }

        const float KeepWithin = 12; // seconds to say that a new picture can be seen

        readonly Folio folio;
        PackGame Game => folio.Game;
        bool AtTitle => Game.Place == 0;

        RectTransform root;
        View view;
        bool choosing;               // all places are taken, and a new book needs one of them
        string askTitle, askWords, askYes;
        Action asked;
        View askedFrom;

        FullScreenMode mode, modeBefore;
        Vector2Int size, sizeBefore;
        (FullScreenMode, Vector2Int) seen; // the picture as it was when the settings were drawn
        float keepLeft; // counted in frames that were shown, because a change of the screen can make the clock jump
        Text countdown;

        public Menu(Folio folio) { this.folio = folio; }

        public bool Open => view != View.Shut;

        public void Show() => Turn(View.List);
        public void Hide() => view = View.Shut;

        void Turn(View to)
        {
            view = to;
            Draw();
        }

        void Press(Action what) { folio.Sounds.Play("touch"); what(); }

        /// <summary>Puts the menu on a canvas that was laid out anew.</summary>
        public void Lay(Transform canvas)
        {
            root = Quill.Box(canvas, "Menu", 0, 0, Sheet.W, Sheet.H);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            Draw();
        }

        void Draw()
        {
            if (!root) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                root.GetChild(i).gameObject.SetActive(false);
                UnityEngine.Object.Destroy(root.GetChild(i).gameObject);
            }
            countdown = null;
            root.gameObject.SetActive(Open);
            if (!Open) return;
            if (AtTitle) DrawTitle();
            if (AtTitle && view == View.List) return;
            Quill.Fill(root, new Color(0.08f, 0.04f, 0.02f, 0.72f), -2000, -2000, 5600, 4900 + Sheet.H - 900, true);
            switch (view)
            {
                case View.List: DrawRest(); break;
                case View.Books: DrawBooks(); break;
                case View.Settings: DrawSettings(); break;
                case View.Picture: DrawPicture(); break;
                case View.Credits: DrawCredits(); break;
                case View.Ask: DrawAsk(); break;
            }
        }

        public void Frame(float dt)
        {
            // A new size takes a moment to come, and the player can also pull at the window.
            if (view == View.Settings && seen != (Screen.fullScreenMode, Settings.Now)) ToSettings();
            if (view != View.Picture) return;
            keepLeft -= dt;
            if (keepLeft <= 0) GoBack();
            else if (countdown) countdown.text = Left(keepLeft);
        }

        /// <summary>Esc was pressed: one step back, and from the first page of the menu back to the wood.</summary>
        public void Back()
        {
            folio.Sounds.Play("page");
            if (view == View.Picture) GoBack();
            else if (view == View.Ask) Turn(askedFrom);
            else if (view != View.List) { choosing = false; Turn(View.List); }
            else if (!AtTitle) Resume();
        }

        void Resume() => Turn(View.Shut);

        // ---- The title page and the rest

        void DrawTitle()
        {
            bool tall = Sheet.Tall;
            float w = Sheet.W, h = Sheet.H;
            Quill.Fill(root, Color.clear, -2000, -2000, 5600, 4900 + h - 900, true); // what lies under the title can't be pressed
            Quill.Picture(root, tall ? "page_tall" : "page", 0, 0, w, h).preserveAspect = false;
            float pw = tall ? 680 : 1100, ph = pw * 632 / 1180, px = tall ? 20 : 40, py = tall ? 172 : 196, rim = pw / 118;
            Quill.Write(root, Quill.Uncial, tall ? 64 : 88, Quill.Rubric, TextAnchor.MiddleCenter, px, tall ? 30 : 36, pw, 100, "Liber Seminum");
            Quill.Write(root, Quill.Italic, tall ? 28 : 34, Quill.Ink, TextAnchor.MiddleCenter, px, tall ? 116 : 132, pw, 46, "The Book of Seeds");
            Quill.Picture(root, "glade_frame", px, py, pw, ph);
            Quill.Picture(root, "cover", px + rim, py + rim, pw - 2 * rim, ph - 2 * rim).preserveAspect = false;
            Quill.Write(root, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleLeft, tall ? 30 : 48, h - 50, 300, 30, "Knobcone Studios");
            Quill.Write(root, Quill.Italic, 20, Quill.FadedInk, TextAnchor.MiddleRight, w - 348, h - 50, 300, 30, "Alpha · revision " + Application.version);

            int last = Game.Latest();
            float bw = tall ? 440 : 360, bh = tall ? 62 : 72, x = tall ? (w - bw) / 2 : 1194, y = tall ? py + ph + 24 : py + 4, step = tall ? 74 : 89;
            if (last > 0)
            {
                // Which book that is stands on its button, in smaller letters.
                var words = Item(x, ref y, bw, bh, step, "", () => Game.OpenBook(last));
                var label = words.rectTransform;
                label.offsetMin = new Vector2(4, 22);
                words.text = "Continue";
                Quill.Write(label.parent, Quill.Italic, tall ? 18 : 20, Quill.Ink, TextAnchor.MiddleCenter, 4, bh - 32, bw - 8, 24, Where(last, Game.Peek(last)));
            }
            Item(x, ref y, bw, bh, step, "New book", NewBook);
            if (last > 0) Item(x, ref y, bw, bh, step, "Load book", () => { choosing = false; Turn(View.Books); });
            Common(x, ref y, bw, bh, step);
            Item(x, ref y, bw, bh, step, "Credits", () => Turn(View.Credits));
            Item(x, ref y, bw, bh, step, "Quit", Game.Quit);
        }

        /// <summary>What stands both on the title page and in the rest.</summary>
        void Common(float x, ref float y, float w, float h, float step, Transform on = null)
        {
            Item(x, ref y, w, h, step, "Settings", ToSettings, on);
        }

        Text Item(float x, ref float y, float w, float h, float step, string label, Action what, Transform on = null)
        {
            var words = Quill.Button(on ? on : root, x, y, w, h, Sheet.Tall ? 28 : 30, () => Press(what)).Label;
            words.text = label;
            y += step;
            return words;
        }

        void DrawRest()
        {
            var leaf = Panel("The Book Rests", 540, 520);
            Quill.Write(leaf, Quill.Italic, 24, Quill.FadedInk, TextAnchor.MiddleCenter, 40, 92, 460, 40, Game.Shelf.Trouble == null ? "Book " + Scribe.Roman(Game.Place) + " is saved." : "Book " + Scribe.Roman(Game.Place) + " could not be saved.");
            float y = 150;
            Item(90, ref y, 360, 66, 82, "Go on", Resume, leaf);
            Common(90, ref y, 360, 66, 82, leaf);
            Item(90, ref y, 360, 66, 82, "Main menu", Game.CloseBook, leaf);
            Item(90, ref y, 360, 66, 82, "Quit", Game.Quit, leaf);
        }

        static float Width(float w) => Mathf.Min(w, Sheet.W - 24);

        /// <summary>A leaf with a gilded rim in the middle of the page.</summary>
        RectTransform Panel(string heading, float w, float h)
        {
            w = Width(w);
            var leaf = Quill.Picture(root, "leaf_page", (Sheet.W - w) / 2, (Sheet.H - h) / 2, w, h, 22).rectTransform;
            Quill.Write(leaf, Quill.Uncial, 42, Quill.Rubric, TextAnchor.MiddleCenter, 40, 36, w - 80, 56, heading);
            return leaf;
        }

        // ---- The shelf

        void NewBook()
        {
            for (int place = 1; place <= Bookshelf.Places; place++) if (Game.Peek(place) == null) { Game.OpenBook(place); return; }
            choosing = true;
            Turn(View.Books);
        }

        static string Where(int place, ChronicleState s) =>
            "Book " + Scribe.Roman(place) + ": " + (s.wood < 0 ? "the Valley" : ValleyPage.The(Wood.All[s.wood].Name) + ", year " + Scribe.Roman(s.woodYears + 1));

        void DrawBooks()
        {
            bool tall = Sheet.Tall;
            float w = Width(980), row = tall ? 190 : 138, h = 120 + Bookshelf.Places * (row + 12) + 96;
            var leaf = Panel(choosing ? "Write Over Which Book?" : "The Books", w, h);
            for (int i = 0; i < Bookshelf.Places; i++)
            {
                int place = i + 1;
                float y = 108 + i * (row + 12);
                var s = Game.Peek(place);
                var plate = Quill.Picture(leaf, "plate", 44, y, w - 88, row, 6).transform;
                Quill.Write(plate, Quill.Uncial, 40, Quill.Rubric, TextAnchor.MiddleCenter, 8, 0, 100, tall ? 110 : row, Scribe.Roman(place));
                if (s == null)
                {
                    Quill.Write(plate, Quill.Italic, 26, Quill.FadedInk, TextAnchor.MiddleLeft, 120, 0, w - 88 - 140, row,
                        Game.Shelf.Damaged(place) ? "Empty. A book that could not be read lies in the save folder." : "Empty");
                    continue;
                }
                string words = s.wood < 0 ? "Choosing the next wood" : Wood.All[s.wood].Name + ", year " + Scribe.Roman(s.woodYears + 1);
                Quill.Write(plate, Quill.Roman, 30, Quill.Ink, TextAnchor.MiddleLeft, 120, 14, w - 88 - 140, 40, words);
                Quill.Write(plate, Quill.Italic, 23, Quill.FadedInk, TextAnchor.UpperLeft, 120, 58, w - 88 - 140, 66,
                    s.grown.Count + " of " + Wood.All.Count + " woods grown, " + Scribe.Duration(s.played) + " played\n" + When(s.saved));
                float bw = 150, bx = w - 88 - bw - 16, by = tall ? row - 64 : 14;
                if (!choosing) Small(plate, bx, by, bw, "Open", () => Game.OpenBook(place));
                Small(plate, tall && !choosing ? bx - bw - 14 : bx, tall || choosing ? by : by + 58, bw, choosing ? "Write over" : "Throw away", () => Ask(
                    choosing ? "Write Over Book " + Scribe.Roman(place) + "?" : "Throw Book " + Scribe.Roman(place) + " Away?",
                    words + ",\nwith " + Scribe.Duration(s.played) + " of play in it,\nwill be gone.",
                    choosing ? "Write over" : "Throw away",
                    () => { bool anew = choosing; choosing = false; Game.ThrowAway(place); if (anew) Game.OpenBook(place); else Turn(View.Books); }));
            }
            Small(leaf, 44, h - 84, 220, "Save folder", Game.ShowFolder);
            Small(leaf, w - 44 - 180, h - 84, 180, "Back", Back);
        }

        static string When(long saved) => saved <= 0 ? "" : "Last saved " + DateTimeOffset.FromUnixTimeSeconds(saved).LocalDateTime.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture);

        PlateButton Small(Transform on, float x, float y, float w, string label, Action what)
        {
            var b = Quill.Button(on, x, y, w, 50, 24, () => Press(what));
            b.Label.text = label;
            return b;
        }

        void Ask(string title, string words, string yes, Action then)
        {
            askTitle = title; askWords = words; askYes = yes; asked = then; askedFrom = view;
            Turn(View.Ask);
        }

        void DrawAsk()
        {
            float w = Width(660);
            var leaf = Panel(askTitle, w, 360);
            Quill.Write(leaf, Quill.Roman, 28, Quill.Ink, TextAnchor.MiddleCenter, 44, 100, w - 88, 150, askWords).lineSpacing = 1;
            Small(leaf, w / 2 - 230, 270, 210, askYes, asked);
            Small(leaf, w / 2 + 20, 270, 210, "No, keep it", Back);
        }

        // ---- The settings

        void ToSettings()
        {
            mode = Array.IndexOf(Settings.Modes, Screen.fullScreenMode) < 0 ? FullScreenMode.FullScreenWindow : Screen.fullScreenMode;
            size = Settings.Now;
            Turn(View.Settings);
        }

        void DrawSettings()
        {
            var s = Game.Settings;
            bool tall = Sheet.Tall;
            float w = Width(860), y = 104;
            seen = (Screen.fullScreenMode, Settings.Now);
            var leaf = Panel("Settings", w, 760);

            void Head(string words) { Quill.Write(leaf, Quill.Roman, 28, Quill.Rubric, TextAnchor.MiddleLeft, 56, y, w - 112, 40, words); y += 42; }
            void Row(string label, string value, Action less, Action more, bool usable = true, int notches = -1)
            {
                float x = w * 0.45f, vw = w - 56 - x;
                Quill.Write(leaf, Quill.Roman, 26, usable ? Quill.Ink : Quill.FadedInk, TextAnchor.MiddleLeft, 72, y, x - 76, 46, label);
                void Arrow(float at, string sign, Action what)
                {
                    var b = Quill.Button(leaf, at, y, 52, 46, 26, () => Press(() => { what(); Draw(); }));
                    b.Set(sign, usable && what != null);
                }
                Arrow(x, "<", less);
                Arrow(x + vw - 52, ">", more);
                if (notches >= 0) new Gauge(leaf, Quill.Green, x + 66, y + 12, vw - 132 - 46, 22).Show(notches / 10.0);
                Quill.Write(leaf, Quill.Roman, 26, usable ? Quill.Ink : Quill.FadedInk, notches >= 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter, x + 60, y, vw - 120, 46, value);
                y += 54;
            }
            void Round(string label, string value, Action<int> step, bool usable = true) => Row(label, value, () => step(-1), () => step(1), usable);
            void Loudness(string label, int now, Action<int> set) => Row(label, now == 0 ? "off" : now.ToString(),
                now > 0 ? () => { set(now - 1); s.Keep(); folio.Hear(); } : (Action)null, now < 10 ? () => { set(now + 1); s.Keep(); folio.Hear(); } : (Action)null, true, now);

            Head("Picture");
            Round("Display", Settings.Name(mode), by =>
            {
                int n = Settings.Modes.Length;
                mode = Settings.Modes[(Array.IndexOf(Settings.Modes, mode) + by + n) % n];
                size = Settings.Likely(mode);
            });
            var sizes = Settings.Sizes(mode);
            int at = sizes.IndexOf(size);
            Row("Resolution", size.x + " × " + size.y, at > 0 ? () => size = sizes[at - 1] : (Action)null, at >= 0 && at < sizes.Count - 1 ? () => size = sizes[at + 1] : (Action)null);
            Round(tall ? "VSync" : "VSync, for a smooth picture", s.vsync ? "On" : "Off", by => { s.vsync = !s.vsync; s.Keep(); });
            Round("Frame limit", s.vsync ? "set by VSync" : s.frames == 0 ? "none" : s.frames.ToString(), by =>
            {
                int n = Settings.Frames.Length;
                s.frames = Settings.Frames[(Array.IndexOf(Settings.Frames, s.frames) + by + n) % n];
                s.Keep();
            }, !s.vsync);
            y += 10;
            Head("Sound");
            Loudness("Music", s.music, v => s.music = v);
            Loudness("Sounds", s.sounds, v => s.sounds = v);
            y += 10;
            Head("While another program is in front");
            Round("The year", s.rests ? "waits" : "goes on", by => { s.rests = !s.rests; s.Keep(); });

            if (mode != Screen.fullScreenMode || size != Settings.Now) Small(leaf, 56, 760 - 84, 260, "Use this picture", UsePicture);
            Small(leaf, w - 56 - 180, 760 - 84, 180, "Back", Back);
        }

        void UsePicture()
        {
            modeBefore = Screen.fullScreenMode;
            sizeBefore = Settings.Now;
            Screen.SetResolution(size.x, size.y, mode);
            keepLeft = KeepWithin;
            Turn(View.Picture);
        }

        static string Left(float seconds) => "If not, the old one comes back in " + Mathf.CeilToInt(seconds) + ".";

        void DrawPicture()
        {
            float w = Width(660);
            var leaf = Panel("Keep This Picture?", w, 300);
            countdown = Quill.Write(leaf, Quill.Roman, 28, Quill.Ink, TextAnchor.MiddleCenter, 44, 104, w - 88, 80, Left(keepLeft));
            Small(leaf, w / 2 - 230, 206, 210, "Keep", ToSettings);
            Small(leaf, w / 2 + 20, 206, 210, "Go back", GoBack);
        }

        void GoBack()
        {
            Screen.SetResolution(sizeBefore.x, sizeBefore.y, modeBefore);
            mode = modeBefore;
            size = sizeBefore;
            Turn(View.Settings);
        }

        // ---- The credits

        void DrawCredits()
        {
            string Head(string words) => "\n\n" + Quill.Red(words) + "\n";
            float w = Width(980), h = Sheet.Tall ? 1000 : 780;
            var leaf = Panel("Credits", w, h);
            Quill.Write(leaf, Quill.Roman, 23, Quill.Ink, TextAnchor.UpperCenter, 50, 100, w - 100, h - 200,
                "Liber Seminum is a game by Knobcone Studios."
                + Head("Letters")
                + "Uncial Antiqua by Brian J. Bonislawsky (Astigmatic). IM Fell English by Igino Marini, with the digits of EB Garamond by the EB Garamond Project Authors. All under the SIL Open Font License; its text lies in the folder Licences."
                + Head("Pictures")
                + "Made with the image model FLUX, then chosen and mended by hand."
                + Head("Music")
                + "Our own tunes, played with the instruments of the sound font MuseScore General."
                + Head("Voices of the forest")
                + "Recordings given freely on freesound.org by Aenimamusica, D4XX, fthgurdy, Kinoton, naturenotesuk, qubodup, Sadiquecat, Scottrex05, Setzilla, zachrau and zepurple."
                + Head("Engine")
                + "Made with Unity.").lineSpacing = 1;
            Small(leaf, w / 2 - 90, h - 84, 180, "Back", Back);
        }
    }
}
