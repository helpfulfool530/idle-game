using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LiberSeminum
{
    /// <summary>
    /// The player's books as files in one folder: book1.json to book3.json, each with the save before it beside it. A new save is first
    /// written whole under another name and only then takes the old one's place, so a crash or a power cut leaves a book that can be read.
    /// </summary>
    public sealed class Bookshelf
    {
        public const int Places = 3;

        public readonly string Folder;
        readonly Func<string, bool> whole;
        readonly object gate = new object();
        (int place, string json)? next;
        bool busy;
        int failed;

        /// <summary>Why books can't be written at the moment, or null. One failure alone may be a virus scanner having a look, so it takes three.</summary>
        public string Trouble { get; private set; }

        /// <summary>whole says whether what was read is a complete save.</summary>
        public Bookshelf(string folder, Func<string, bool> whole) { Folder = folder; this.whole = whole; }

        string Book(int place, string end = ".json") => Path.Combine(Folder, "book" + place + end);

        /// <summary>The newest save of a book that can be read, or null when the place is empty.</summary>
        public string Read(int place)
        {
            Settle();
            string book = Book(place);
            string json = Take(book);
            if (json != null) return json;
            // Keep the unreadable save aside rather than writing over it.
            if (File.Exists(book)) Try(() => { File.Delete(Book(place, ".unreadable")); File.Move(book, Book(place, ".unreadable")); });
            return Take(Book(place, ".new")) ?? Take(Book(place, ".backup"));
        }

        /// <summary>Whether something was here that can't be read any more.</summary>
        public bool Damaged(int place) => File.Exists(Book(place, ".unreadable"));

        string Take(string path)
        {
            string json = null;
            Try(() => { if (File.Exists(path)) json = File.ReadAllText(path, Encoding.UTF8); });
            return json != null && whole(json) ? json : null;
        }

        /// <summary>Writes a save without holding up the game. Of several that come in quickly, the last is the one that stays.</summary>
        public void Keep(int place, string json)
        {
            lock (gate)
            {
                if (next != null && next.Value.place != place) while (busy) Monitor.Wait(gate);
                next = (place, json);
                if (busy) return;
                busy = true;
            }
            Task.Run(() =>
            {
                while (true)
                {
                    (int place, string json) now;
                    lock (gate)
                    {
                        if (next == null) { busy = false; Monitor.PulseAll(gate); return; }
                        now = next.Value;
                        next = null;
                    }
                    Write(now.place, now.json);
                }
            });
        }

        /// <summary>Waits until everything is written.</summary>
        public void Settle() { lock (gate) while (busy) Monitor.Wait(gate); }

        void Write(int place, string json)
        {
            string book = Book(place), fresh = Book(place, ".new"), before = Book(place, ".backup");
            string why = Try(() =>
            {
                Directory.CreateDirectory(Folder);
                using (var file = new FileStream(fresh, FileMode.Create, FileAccess.Write))
                {
                    var bytes = new UTF8Encoding(false).GetBytes(json);
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true); // on the disk itself, not only on its way there
                }
                if (File.Exists(book)) { File.Delete(before); File.Move(book, before); }
                File.Move(fresh, book);
            });
            failed = why == null ? 0 : failed + 1;
            Trouble = failed >= 3 ? why : null;
        }

        /// <summary>Clears a place. The last save stays in the folder as book1.thrown, in case it is missed.</summary>
        public void ThrowAway(int place)
        {
            Settle();
            Try(() =>
            {
                if (File.Exists(Book(place))) { File.Delete(Book(place, ".thrown")); File.Move(Book(place), Book(place, ".thrown")); }
                foreach (var end in new[] { ".new", ".backup", ".unreadable" }) File.Delete(Book(place, end));
            });
        }

        /// <summary>Does something with files and says what went wrong, if anything did.</summary>
        static string Try(Action what)
        {
            try { what(); return null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException) { return e.Message; }
        }
    }
}
