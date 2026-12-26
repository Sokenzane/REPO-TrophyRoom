using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TrophyRoom
{
    internal enum Notice { None, Restored, Lost, Newer, Unreadable }

    /// <summary>
    /// The trophies on disk. New feats are kept in a short list until they are written, so when another copy of the
    /// game changed the file meanwhile, its content is read again and only our own feats are added to it.
    /// </summary>
    internal sealed class SaveFile
    {
        internal const int Format = 1, DatedCopies = 5;
        /// <summary>Tests only: called between the steps of a write.</summary>
        internal static Action<string> Step = null;

        internal Collection Data { get; private set; } = new Collection();
        internal Notice Notice { get; private set; }
        internal bool ReadOnly => Notice == Notice.Newer;
        internal string FilePath { get; }

        readonly string folder, name;
        readonly Action<string> log;
        readonly Func<DateTime> clock;
        readonly List<Feat> pending = new List<Feat>();
        readonly HashSet<string> shown = new HashSet<string>();
        string last;                // what we last read or wrote
        bool opened;

        internal SaveFile(string folder, string name, Action<string> log, Func<DateTime> clock = null)
        {
            this.folder = folder;
            this.name = name;
            this.log = log ?? (_ => { });
            this.clock = clock ?? (() => DateTime.Now);
            FilePath = Path.Combine(folder, name + ".json");
        }

        string Bak => FilePath + ".bak";
        string Backups => Path.Combine(folder, "backups");
        internal bool Dirty => pending.Count > 0 || shown.Count > 0;

        internal bool Open()
        {
            try
            {
                Data = Read(true);
                opened = true;
                if (Notice == Notice.Unreadable) Notice = Notice.None;
                Replay();
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Notice = Notice.Unreadable;
                log("The trophy file can't be read right now, it will be tried again: " + e.Message);
                return false;
            }
        }

        internal Change Add(Feat f)
        {
            var change = Data.Apply(f);
            if (change != Change.None) pending.Add(f);
            return change;
        }

        internal void MarkShown(IEnumerable<string> ids)
        {
            foreach (string id in ids)
                if (Data.Find(id) is Entry e && e.Won && !e.Shown) { e.Shown = true; shown.Add(id); }
        }

        void Replay()
        {
            foreach (var f in pending) Data.Apply(f);
            foreach (string id in shown) if (Data.Find(id) is Entry e && e.Won) e.Shown = true;
        }

        /// <summary>Writes what changed. False: nothing is lost, call it again later.</summary>
        internal bool Flush()
        {
            if (!Dirty) return true;
            if (ReadOnly) { pending.Clear(); shown.Clear(); return true; }
            try
            {
                Directory.CreateDirectory(folder);
                using (Lock())
                {
                    if (!opened && !Open()) return false;
                    if (File.Exists(FilePath) && File.ReadAllText(FilePath) != last)
                    {
                        var mine = Data;
                        var theirs = Read(false);
                        if (ReadOnly) return true;
                        // A damaged file was put aside: what we hold in memory is the best copy.
                        Data = theirs ?? mine;
                        if (theirs != null) Replay();
                    }
                    Write(Serialize(Data, clock()));
                }
                pending.Clear();
                shown.Clear();
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                log("Could not save the trophies, trying again soon: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Starts the collection over. What it held is first written to a file of its own in the backups, which is never removed or restored by itself.
        /// False: nothing was cleared.
        /// </summary>
        internal bool Clear()
        {
            if (ReadOnly) return false;
            try
            {
                Directory.CreateDirectory(folder);
                using (Lock())
                {
                    if (!opened && !Open() || ReadOnly) return false;
                    if (File.Exists(FilePath) && File.ReadAllText(FilePath) != last)
                    {
                        var theirs = Read(false);
                        if (ReadOnly) return false;
                        if (theirs != null) { Data = theirs; Replay(); }
                    }
                    Directory.CreateDirectory(Backups);
                    string start = Path.Combine(Backups, name + "-cleared-" + clock().ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture)), copy = start + ".json";
                    for (int i = 2; File.Exists(copy); i++) copy = start + "-" + i + ".json";
                    File.WriteAllText(copy, Serialize(Data, clock()), new UTF8Encoding(false));
                    // The feats already counted stay known: a late copy of one must not bring its trophy back.
                    var empty = new Collection { Extra = Data.Extra };
                    empty.Recent.AddRange(Data.Recent);
                    Write(Serialize(empty, clock()));
                    Data = empty;
                    log("Trophies cleared. The old ones are kept in " + copy);
                }
                pending.Clear();
                shown.Clear();
                if (Notice != Notice.Newer) Notice = Notice.None;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                log("Could not clear the trophies, nothing was changed: " + e.Message);
                return false;
            }
        }

        /// <summary>Only one game writes at a time.</summary>
        FileStream Lock()
        {
            string path = Path.Combine(folder, name + ".lock");
            for (int i = 0; ; i++)
            {
                try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
                catch (IOException) when (i < 8) { Thread.Sleep(15); }
            }
        }

        void Write(string text)
        {
            string temp = FilePath + ".tmp";
            using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = new UTF8Encoding(false).GetBytes(text);
                f.Write(bytes, 0, bytes.Length / 2);
                Step?.Invoke("half");
                f.Write(bytes, bytes.Length / 2, bytes.Length - bytes.Length / 2);
                f.Flush(true);
            }
            Step?.Invoke("temp");
            if (File.Exists(FilePath))
            {
                KeepDated();
                Step?.Invoke("dated");
                try { File.Replace(temp, FilePath, Bak); }
                catch (Exception e) when (e is PlatformNotSupportedException || e is NotImplementedException)
                {
                    File.Copy(FilePath, Bak, true);
                    Step?.Invoke("bak");
                    File.Copy(temp, FilePath, true);
                    File.Delete(temp);
                }
            }
            else File.Move(temp, FilePath);
            last = text;
            Step?.Invoke("done");
        }

        /// <summary>The first write of a day keeps yesterday's file. Only our own dated copies are ever removed.</summary>
        void KeepDated()
        {
            try
            {
                Directory.CreateDirectory(Backups);
                string today = Path.Combine(Backups, name + "-" + clock().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".json");
                if (File.Exists(today)) return;
                File.Copy(FilePath, today);
                foreach (string old in Dated().Skip(DatedCopies)) File.Delete(old);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { log("No dated copy today: " + e.Message); }
        }

        IEnumerable<string> Dated()
        {
            if (!Directory.Exists(Backups)) return Enumerable.Empty<string>();
            return Directory.GetFiles(Backups, name + "-*.json").Where(p =>
                DateTime.TryParseExact(Path.GetFileNameWithoutExtension(p).Substring(name.Length + 1), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _)).OrderByDescending(p => p, StringComparer.Ordinal).ToList();
        }

        /// <summary>Reads the file. With recover, a damaged one is replaced by its best backup; otherwise null.</summary>
        Collection Read(bool recover)
        {
            bool main = File.Exists(FilePath);
            if (main)
            {
                string text = File.ReadAllText(FilePath);
                try
                {
                    var data = Parse(text, out bool newer);
                    last = text;
                    if (newer)
                    {
                        Notice = Notice.Newer;
                        log("The trophy file comes from a newer version of the mod. It is shown but never changed.");
                    }
                    return data;
                }
                catch (Exception e) when (!(e is IOException))
                {
                    string aside = FilePath + ".damaged-" + clock().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                    string first = aside;
                    for (int i = 2; File.Exists(aside); i++) aside = first + "-" + i;
                    File.Move(FilePath, aside);
                    log("The trophy file is damaged (" + e.Message + "). It was kept as " + aside);
                }
            }
            last = null;
            if (!recover) return null;
            foreach (string path in new[] { Bak }.Concat(Dated()))
            {
                if (!File.Exists(path)) continue;
                try
                {
                    var data = Parse(File.ReadAllText(path), out bool newer);
                    Notice = newer ? Notice.Newer : Notice.Restored;
                    log("Trophies restored from " + path);
                    return data;
                }
                catch (Exception e) when (!(e is IOException)) { log("Backup " + path + " is damaged too: " + e.Message); }
            }
            if (main) Notice = Notice.Lost;
            return new Collection();
        }

        static readonly string[] Known = { "won", "shown", "date", "player", "steam", "level", "levelName", "value", "count", "players", "other" };

        internal static Collection Parse(string text, out bool newer)
        {
            JObject root;
            using (var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None })
            {
                root = JObject.Load(reader);
                while (reader.Read()) if (reader.TokenType != JsonToken.Comment) throw new InvalidDataException("text after the end");
            }
            if (!(root["format"] is JValue format) || format.Type != JTokenType.Integer) throw new FormatException("not a trophy file");
            newer = (long)format > Format;
            var c = new Collection();
            if (!(root["trophies"] is JObject trophies)) return newer ? c : throw new FormatException("no trophies in it");
            foreach (var p in trophies.Properties())
            {
                if (Catalog.Find(p.Name) == null || !(p.Value is JObject o)) { c.Unknown[p.Name] = p.Value.DeepClone(); continue; }
                var e = new Entry
                {
                    Id = p.Name, Won = Bool(o, "won"), Shown = Bool(o, "shown"), Player = Text(o, "player"), Steam = Text(o, "steam"),
                    LevelName = Text(o, "levelName"), Other = Text(o, "other"), Level = Int(o, "level"), Count = Int(o, "count"), Value = Number(o, "value"), Date = Date(o, "date")
                };
                if (o["players"] is JObject players)
                    foreach (var q in players.Properties())
                        if (q.Value is JObject one && e.Players.Count < Collection.MostPlayers)
                            e.Players[q.Name] = new Tally { Name = Text(one, "name"), Count = Int(one, "count") };
                e.Extra = Rest(o, Known);
                c.Entries[p.Name] = e;
            }
            if (root["recent"] is JArray recent)
                foreach (var v in recent)
                    if (long.TryParse((string)v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long uid)) c.Recent.Add(uid);
            c.Extra = Rest(root, new[] { "format", "mod", "updated", "trophies", "recent" });
            return c;
        }

        static JObject Rest(JObject from, string[] known)
        {
            var rest = new JObject();
            foreach (var p in from.Properties()) if (Array.IndexOf(known, p.Name) < 0) rest[p.Name] = p.Value.DeepClone();
            return rest.HasValues ? rest : null;
        }

        static bool Bool(JObject o, string key) => o[key] is JValue v && v.Type == JTokenType.Boolean && (bool)v;
        static string Text(JObject o, string key) => o[key] is JValue v && v.Type == JTokenType.String ? Collection.Clean((string)v) : "";
        static double Number(JObject o, string key)
        {
            if (!(o[key] is JValue v) || (v.Type != JTokenType.Float && v.Type != JTokenType.Integer)) return 0;
            double d = Convert.ToDouble(v.Value, CultureInfo.InvariantCulture);
            return d >= 0 && d <= 1e12 ? d : 0;
        }
        static int Int(JObject o, string key) => (int)Math.Min(int.MaxValue, Number(o, key));
        static long Date(JObject o, string key) => o[key] is JValue v && v.Type == JTokenType.String &&
            DateTime.TryParse((string)v, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d.Ticks : 0;
        static string Date(long ticks) => new DateTime(Math.Max(0, Math.Min(ticks, DateTime.MaxValue.Ticks)), DateTimeKind.Utc)
            .ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", CultureInfo.InvariantCulture);

        internal static string Serialize(Collection c, DateTime now)
        {
            var trophies = new JObject();
            foreach (var t in Catalog.All)
            {
                if (!(c.Find(t.Id) is Entry e)) continue;
                var o = new JObject
                {
                    ["won"] = e.Won, ["shown"] = e.Shown, ["date"] = Date(e.Date), ["player"] = e.Player, ["steam"] = e.Steam,
                    ["level"] = e.Level, ["levelName"] = e.LevelName, ["value"] = e.Value, ["count"] = e.Count
                };
                if (e.Other != "") o["other"] = e.Other;
                if (e.Players.Count > 0)
                {
                    var players = new JObject();
                    foreach (var p in e.Players) players[p.Key] = new JObject { ["name"] = p.Value.Name, ["count"] = p.Value.Count };
                    o["players"] = players;
                }
                if (e.Extra != null) foreach (var p in e.Extra.Properties()) o[p.Name] = p.Value.DeepClone();
                trophies[t.Id] = o;
            }
            foreach (var p in c.Unknown) trophies[p.Key] = p.Value.DeepClone();
            var root = new JObject
            {
                ["format"] = Format, ["mod"] = "Trophy Room", ["updated"] = Date(now.ToUniversalTime().Ticks), ["trophies"] = trophies,
                // As text: a long does not survive every JSON tool.
                ["recent"] = new JArray(c.Recent.Select(u => u.ToString(CultureInfo.InvariantCulture)))
            };
            if (c.Extra != null) foreach (var p in c.Extra.Properties()) root[p.Name] = p.Value.DeepClone();
            return root.ToString(Formatting.Indented);
        }

        /// <summary>Part of a file name made from a profile folder name.</summary>
        internal static string FileName(string raw)
        {
            var s = new StringBuilder();
            foreach (char c in raw ?? "") s.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '_');
            string clean = s.ToString().Trim('_');
            return clean == "" ? "profile" : clean.Substring(0, Math.Min(clean.Length, 60));
        }
    }
}
