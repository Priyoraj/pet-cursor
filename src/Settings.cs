using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PetCursor
{
    /// <summary>How the pet and the real pointer share the screen.</summary>
    enum Mode { Pointer, Beside, Follow }

    /// <summary>Everything you can choose, kept as a small readable text file in %APPDATA%\PetCursor.
    /// The window changes it and the live pet reads it, so every value is a simple field.</summary>
    sealed class Settings
    {
        public static Settings Now = new Settings();
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PetCursor");
        static string FilePath { get { return Path.Combine(Folder, "settings.txt"); } }

        public string Pet = "midnight", Friend = "", Toy = "auto", Note = "";
        public Mode Mode = Mode.Pointer;
        public double Size = 76, Nap = 30;                     // height of the pet; seconds before it falls asleep
        public bool On = true, ToyOut, HideFull = true, Typing = true, Dance, Prints, Clicks, Chatty = true, Playful = true, Nightcap = true, Keys = true, Battery = true, Seen;
        public int Water, Stretch, Eyes, NoteEvery;            // minutes between reminders, 0 = off
        public int Focus = 25, Break = 5;
        Dictionary<string, string> names = new Dictionary<string, string>(), wear = new Dictionary<string, string>();

        public const double MinSize = 44, MaxSize = 170;

        public Species Species { get { return PetCursor.Species.Find(Pet); } }
        public Species FriendSpecies { get { return Friend == "" ? null : PetCursor.Species.Find(Friend); } }
        /// <summary>The toy that is out: normally the pet's own favourite.</summary>
        public ToyKind ToyKind { get { ToyKind k; return Toy != "auto" && Enum.TryParse(Toy, out k) ? k : Species.Toy; } }

        public string NameOf(Species s) { string n; return names.TryGetValue(s.Id, out n) && n != "" ? n : s.Name; }
        public void Rename(Species s, string name)
        {
            name = (name ?? "").Trim(); if (name.Length > 18) name = name.Substring(0, 18);
            Dictionary<string, string> d = new Dictionary<string, string>(names); if (name == "" || name == s.Name) d.Remove(s.Id); else d[s.Id] = name; names = d;
        }
        public Wear WearOf(Species s) { string n; Wear w; return wear.TryGetValue(s.Id, out n) && Enum.TryParse(n, out w) ? w : Wear.None; }
        public void Dress(Species s, Wear w) { Dictionary<string, string> d = new Dictionary<string, string>(wear); if (w == Wear.None) d.Remove(s.Id); else d[s.Id] = w.ToString(); wear = d; }

        // ------------------------------------------------------------------ file

        public static void Load()
        {
            Settings s = new Settings();
            try
            {
                if (File.Exists(FilePath)) foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        int i = raw.IndexOf('='); if (i < 1 || raw[0] == '#') continue; s.Set(raw.Substring(0, i).Trim().ToLowerInvariant(), raw.Substring(i + 1).Trim());
                    }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            Now = s;
        }

        static bool B(string v) { return v == "yes" || v == "true" || v == "1"; }
        static int I(string v, int lo, int hi, int or) { int n; return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? Math.Max(lo, Math.Min(hi, n)) : or; }
        static double D(string v, double lo, double hi, double or) { double n; return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !double.IsNaN(n) ? U.Clamp(n, lo, hi) : or; }
        static bool Known(string id) { foreach (Species s in PetCursor.Species.All) if (s.Id == id) return true; return false; }

        void Set(string k, string v)
        {
            if (k.StartsWith("name.")) { if (Known(k.Substring(5))) Rename(PetCursor.Species.Find(k.Substring(5)), v); return; }
            if (k.StartsWith("wear.")) { Wear w; if (Known(k.Substring(5)) && Enum.TryParse(v, out w) && Enum.IsDefined(typeof(Wear), w)) Dress(PetCursor.Species.Find(k.Substring(5)), w); return; }
            ToyKind t; Mode m;
            switch (k)
            {
                case "pet": if (Known(v)) Pet = v; break;
                case "friend": if (v == "" || Known(v)) Friend = v; break;
                case "toy": if (v == "auto" || Enum.TryParse(v, out t) && Enum.IsDefined(typeof(ToyKind), t)) Toy = v; break;
                case "mode": if (Enum.TryParse(v, out m) && Enum.IsDefined(typeof(Mode), m)) Mode = m; break;
                case "size": Size = D(v, MinSize, MaxSize, Size); break;
                case "nap": Nap = D(v, 5, 600, Nap); break;
                case "on": On = B(v); break;
                case "toyout": ToyOut = B(v); break;
                case "hidefull": HideFull = B(v); break;
                case "typing": Typing = B(v); break;
                case "dance": Dance = B(v); break;
                case "prints": Prints = B(v); break;
                case "clicks": Clicks = B(v); break;
                case "chatty": Chatty = B(v); break;
                case "playful": Playful = B(v); break;
                case "nightcap": Nightcap = B(v); break;
                case "keys": Keys = B(v); break;
                case "battery": Battery = B(v); break;
                case "seen": Seen = B(v); break;
                case "water": Water = I(v, 0, 600, 0); break;
                case "stretch": Stretch = I(v, 0, 600, 0); break;
                case "eyes": Eyes = I(v, 0, 600, 0); break;
                case "noteevery": NoteEvery = I(v, 0, 600, 0); break;
                case "note": Note = v.Length > 60 ? v.Substring(0, 60) : v; break;
                case "focus": Focus = I(v, 1, 180, Focus); break;
                case "break": Break = I(v, 1, 60, Break); break;
            }
        }

        public string Text()
        {
            StringBuilder b = new StringBuilder("# Pet Cursor settings. Delete this file to start fresh.\r\n");
            Action<string, object> w = delegate(string k, object v) { b.Append(k).Append('=').Append(v is bool ? ((bool)v ? "yes" : "no") : Convert.ToString(v, CultureInfo.InvariantCulture)).Append("\r\n"); };
            w("pet", Pet); w("friend", Friend); w("toy", Toy); w("mode", Mode); w("size", Math.Round(Size)); w("nap", Math.Round(Nap)); w("on", On); w("toyout", ToyOut); w("hidefull", HideFull); w("typing", Typing); w("dance", Dance); w("prints", Prints); w("clicks", Clicks);
            w("chatty", Chatty); w("playful", Playful); w("nightcap", Nightcap); w("keys", Keys); w("battery", Battery); w("seen", Seen); w("water", Water); w("stretch", Stretch); w("eyes", Eyes); w("noteevery", NoteEvery); w("note", Note.Replace('\r', ' ').Replace('\n', ' ')); w("focus", Focus); w("break", Break);
            foreach (KeyValuePair<string, string> n in names) w("name." + n.Key, n.Value); foreach (KeyValuePair<string, string> n in wear) w("wear." + n.Key, n.Value);
            return b.ToString();
        }

        static readonly object gate = new object();
        public void Save()
        {
            string t = Text();
            lock (gate) try
                {
                    // write a copy first, so a crash or power cut can never leave half a file
                    Directory.CreateDirectory(Folder); string tmp = FilePath + ".new"; File.WriteAllText(tmp, t, new UTF8Encoding(false));
                    if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
                }
                catch (IOException e) { Log.Write(e); } catch (UnauthorizedAccessException e) { Log.Write(e); }
        }
    }

    /// <summary>Notes problems in %APPDATA%\PetCursor\log.txt. Nothing about what you do is written down, only errors of the app itself.</summary>
    static class Log
    {
        static readonly object gate = new object(); static int written;
        public static void Write(Exception e) { Write(e.ToString()); }
        public static void Write(string text)
        {
            lock (gate)
            {
                if (written++ > 40) return;
                try
                {
                    Directory.CreateDirectory(Settings.Folder); string f = Path.Combine(Settings.Folder, "log.txt"); FileInfo i = new FileInfo(f); if (i.Exists && i.Length > 200000) i.Delete();
                    File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ", CultureInfo.InvariantCulture) + text + "\r\n", Encoding.UTF8);
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
