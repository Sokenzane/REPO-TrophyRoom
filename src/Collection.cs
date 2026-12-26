using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;

namespace TrophyRoom
{
    /// <summary>Something that just happened. The host builds it and every player with the mod records it.</summary>
    internal sealed class Feat
    {
        /// <summary>Other: the victim, when a player killed another.</summary>
        public string Id, Player = "", Steam = "", LevelName = "", Other = "";
        public long Uid, Date;          // Date: UTC ticks
        public double Value;
        public int Level;
    }

    internal enum Change { None, Progress, Improved, Won }

    internal sealed class Tally { public string Name = ""; public int Count; }

    internal sealed class Entry
    {
        public string Id, Player = "", Steam = "", LevelName = "", Other = "";
        public bool Won, Shown;
        public long Date;
        public double Value;
        public int Level, Count;
        public readonly Dictionary<string, Tally> Players = new Dictionary<string, Tally>(StringComparer.Ordinal);
        /// <summary>Fields written by another version of the mod, kept as they are.</summary>
        public JObject Extra;
    }

    /// <summary>One player's trophies and the rules that change them. No Unity types: the tests compile this file.</summary>
    internal sealed class Collection
    {
        internal const int NameLength = 32, Remembered = 256, MostPlayers = 400;

        internal readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        /// <summary>Trophies this version doesn't know, written back untouched.</summary>
        internal readonly Dictionary<string, JToken> Unknown = new Dictionary<string, JToken>(StringComparer.Ordinal);
        internal JObject Extra;
        internal readonly List<long> Recent = new List<long>();

        internal Entry Find(string id) => Entries.TryGetValue(id, out var e) ? e : null;
        internal bool Has(string id) => Find(id)?.Won == true;
        internal IEnumerable<Entry> Unseen => Entries.Values.Where(e => e.Won && !e.Shown).OrderBy(e => e.Date);

        internal Change Apply(Feat f)
        {
            var t = Catalog.Find(f.Id);
            if (t == null || !Catalog.Valid(t, f.Value) || Recent.Contains(f.Uid)) return Change.None;
            if (!Entries.TryGetValue(f.Id, out var e)) e = new Entry { Id = f.Id };
            var change = Change.None;
            switch (t.Kind)
            {
                case Kind.First:
                    if (!e.Won) change = Win(e, f, 1);
                    else
                    {
                        // Two saves being joined: the oldest one did it first.
                        if (f.Date < e.Date) { Sign(e, f); change = Change.Progress; }
                        if (t.Repeats) { e.Count = Add(e.Count); change = Change.Progress; }
                    }
                    break;
                case Kind.Counter:
                    e.Count = Add(e.Count);
                    change = !e.Won && e.Count >= t.Goal ? Win(e, f, e.Count) : Change.Progress;
                    break;
                case Kind.Most:
                    change = Count(e, f, t.Goal);
                    break;
                default:
                    if (!e.Won) change = Win(e, f, 1);
                    else if (t.Kind == Kind.Highest ? f.Value > e.Value : f.Value < e.Value)
                    {
                        Sign(e, f);
                        change = Change.Improved;
                    }
                    break;
            }
            if (change == Change.None) return change;
            Entries[f.Id] = e;
            Recent.Add(f.Uid);
            if (Recent.Count > Remembered) Recent.RemoveRange(0, Recent.Count - Remembered);
            return change;
        }

        static int Add(int count) => count < int.MaxValue ? count + 1 : count;

        static Change Win(Entry e, Feat f, int count)
        {
            Sign(e, f);
            e.Won = true;
            e.Shown = false;
            e.Count = count;
            return Change.Won;
        }

        static void Sign(Entry e, Feat f)
        {
            e.Player = Clean(f.Player);
            e.Steam = Clean(f.Steam);
            e.LevelName = Clean(f.LevelName);
            e.Other = Clean(f.Other);
            e.Level = Math.Max(0, f.Level);
            e.Date = f.Date;
            e.Value = f.Value;
        }

        static Change Count(Entry e, Feat f, int goal)
        {
            string name = Clean(f.Player), key = Clean(f.Steam);
            if (key == "") key = "name:" + name;
            if (!e.Players.TryGetValue(key, out var mine))
            {
                if (e.Players.Count >= MostPlayers) return Change.None;
                e.Players[key] = mine = new Tally();
            }
            mine.Name = name;
            mine.Count = Add(mine.Count);
            e.Count = Add(e.Count);
            if (e.Won && mine.Count <= e.Value) return Change.Progress;
            if (mine.Count < goal) return Change.Progress;
            string before = e.Steam;
            bool won = e.Won;
            Sign(e, f);
            e.Value = mine.Count;
            e.Won = true;
            // The same leader dying once more is not news.
            return !won ? Change.Won : before == e.Steam ? Change.Progress : Change.Improved;
        }

        /// <summary>Names come from other players: no rich text, no control characters, limited length.</summary>
        internal static string Clean(string raw, int max = NameLength)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var s = new StringBuilder();
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '<')
                {
                    int end = raw.IndexOf('>', i);
                    if (end > 0) i = end;
                    continue;
                }
                if (c == '>') continue;
                if (char.IsControl(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format)
                {
                    if (c == '\n' || c == '\t') s.Append(' ');
                    continue;
                }
                s.Append(c);
            }
            string clean = s.ToString().Trim();
            if (clean.Length <= max) return clean;
            int cut = char.IsHighSurrogate(clean[max - 1]) ? max - 1 : max;
            return clean.Substring(0, cut).TrimEnd();
        }
    }

    /// <summary>Hands won in a row, per player. A push changes nothing.</summary>
    internal sealed class Streak
    {
        readonly Dictionary<string, int> runs = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly int goal;
        internal Streak(int goal) { this.goal = goal; }

        internal bool Result(string player, long net)
        {
            if (net == 0) return false;
            runs.TryGetValue(player, out int run);
            runs[player] = run = net > 0 ? run + 1 : 0;
            if (run < goal) return false;
            runs[player] = 0;
            return true;
        }

        internal void Clear() => runs.Clear();
    }
}
