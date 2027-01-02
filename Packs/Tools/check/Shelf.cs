using System;
using System.IO;
using System.Linq;
using LiberSeminum;

/// <summary>Crashes, full disks and broken files: whatever happens, a book that was saved once can be read again.</summary>
static class Shelf
{
    public static int Run()
    {
        int wrong = 0, asked = 0;
        void Check(string what, bool good) { asked++; if (!good) { wrong++; Console.WriteLine("  WRONG: " + what); } }
        string folder = Path.Combine(Path.GetTempPath(), "shelf" + Guid.NewGuid().ToString("N"));
        string At(string name) => Path.Combine(folder, name);
        string Save(int n) => "{\"years\":" + n + ",\"padding\":\"" + new string('x', 9000) + "\"}";
        Bookshelf New() => new Bookshelf(folder, json => json.StartsWith("{") && json.EndsWith("}"));
        void Put(Bookshelf on, int place, int n) { on.Keep(place, Save(n)); on.Settle(); }

        try
        {
            var shelf = New();
            Check("an empty place reads as empty", shelf.Read(1) == null && !Directory.Exists(folder));
            Put(shelf, 1, 1);
            Put(shelf, 1, 2);
            Put(shelf, 2, 7);
            Check("the newest save is read", New().Read(1) == Save(2) && New().Read(2) == Save(7) && New().Read(3) == null);
            Check("the save before it is kept", File.ReadAllText(At("book1.backup")) == Save(1));
            Check("nothing half done is left", !File.Exists(At("book1.new")) && shelf.Trouble == null);

            for (int n = 3; n <= 400; n++) shelf.Keep(1, Save(n));
            shelf.Keep(2, Save(8));
            shelf.Settle();
            Check("of many quick saves the last one stays", New().Read(1) == Save(400) && New().Read(2) == Save(8));

            // Every moment at which the power can go while save 402 is written over save 401.
            void Before() { Put(shelf, 1, 400); Put(shelf, 1, 401); }
            Before();
            File.WriteAllText(At("book1.new"), Save(402).Substring(0, 5000));
            Check("cut off while writing", New().Read(1) == Save(401));
            Before();
            File.WriteAllText(At("book1.new"), Save(402)); File.Delete(At("book1.backup"));
            Check("cut off once the old backup is gone", New().Read(1) == Save(401));
            File.Move(At("book1.json"), At("book1.backup"));
            Check("cut off between the two names", New().Read(1) == Save(402));
            Put(shelf, 1, 403);
            Check("and the next save goes on from there", New().Read(1) == Save(403));

            foreach (var broken in new[] { "", new string('\0', 9000), Save(1).Substring(0, 4000), "not a save" })
            {
                Before();
                File.WriteAllText(At("book1.json"), broken);
                shelf = New();
                Check("a broken file gives way to the save before it", shelf.Read(1) == Save(400) && shelf.Damaged(1));
                Check("and is kept aside", File.ReadAllText(At("book1.unreadable")) == broken);
                Put(shelf, 1, 404);
                Check("and the book goes on", New().Read(1) == Save(404));
            }
            File.WriteAllText(At("book2.json"), ""); File.WriteAllText(At("book2.backup"), "");
            Check("with nothing left to read the place is empty and says so", New().Read(2) == null && shelf.Damaged(2));

            shelf.ThrowAway(1);
            Check("a book thrown away is gone, but lies in the folder", New().Read(1) == null && !shelf.Damaged(1) && File.ReadAllText(At("book1.thrown")) == Save(404));

            // A folder that can't be written in: its name is taken by a file.
            Directory.Delete(folder, true);
            File.WriteAllText(folder, "");
            shelf = New();
            Put(shelf, 1, 1); Put(shelf, 1, 2);
            Check("one failure is not yet trouble", shelf.Trouble == null);
            Put(shelf, 1, 3);
            Check("three are", shelf.Trouble != null);
            File.Delete(folder);
            Put(shelf, 1, 4);
            Check("and it is over once a save comes through", shelf.Trouble == null && New().Read(1) == Save(4));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); else File.Delete(folder); }
        Console.WriteLine($"Shelf: {asked - wrong} of {asked} checks are right.");
        return wrong == 0 ? 0 : 1;
    }
}
