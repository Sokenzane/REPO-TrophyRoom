using System;
using System.Collections.Generic;
using System.Linq;

namespace TrophyRoom
{
    /// <summary>Where the way in is and what the host's room shows.</summary>
    internal sealed class Snapshot
    {
        public int Visit, Serial, Mods;
        public bool Sign, Open;
        /// <summary>The smaller poster, and the hole broken through wood instead of stone.</summary>
        public bool Small, Boards;
        public Notice Notice;
        public float X, Y, Z, Yaw;
        public readonly List<Entry> Entries = new List<Entry>();
    }

    /// <summary>
    /// Network formats: only arrays of basic types. A list or a class loses its content on the way when it comes from a plugin.
    /// </summary>
    internal static class Wire
    {
        const int MaxText = 64, PerEntry = 3, Names = 4;

        internal static object[] Pack(Feat f) => new object[]
        {
            new[] { f.Id, f.Steam ?? "", f.Player ?? "", f.LevelName ?? "", f.Other ?? "" },
            new[] { f.Uid, f.Date },
            new[] { f.Level },
            new[] { (float)f.Value }
        };

        internal static Feat UnpackFeat(object payload, DateTime utcNow)
        {
            if (!(payload is object[] p) || p.Length != 4 || !Texts(p[0], 5, out var s) || !(p[1] is long[] l) || l.Length != 2 ||
                !(p[2] is int[] i) || i.Length != 1 || !(p[3] is float[] f) || f.Length != 1) return null;
            var t = Catalog.Find(s[0]);
            if (t == null || !Catalog.Valid(t, f[0]) || i[0] < 0 || i[0] > 1000000) return null;
            // The host's clock may be wrong. Ours dates the trophy then.
            long date = l[1];
            if (Math.Abs((double)date - utcNow.Ticks) > TimeSpan.TicksPerDay) date = utcNow.Ticks;
            return new Feat { Id = s[0], Steam = Collection.Clean(s[1]), Player = Collection.Clean(s[2]), LevelName = Collection.Clean(s[3]), Other = Collection.Clean(s[4]),
                Uid = l[0], Date = date, Level = i[0], Value = f[0] };
        }

        internal static object[] Pack(Snapshot s)
        {
            int n = s.Entries.Count;
            var ints = new int[6 + n * PerEntry];
            ints[0] = n; ints[1] = s.Visit; ints[2] = s.Serial; ints[3] = s.Mods; ints[4] = (s.Sign ? 1 : 0) | (s.Open ? 2 : 0) | (s.Small ? 4 : 0) | (s.Boards ? 8 : 0); ints[5] = (int)s.Notice;
            var floats = new float[4 + n];
            floats[0] = s.X; floats[1] = s.Y; floats[2] = s.Z; floats[3] = s.Yaw;
            var texts = new string[n * Names];
            var dates = new long[n];
            for (int i = 0; i < n; i++)
            {
                var e = s.Entries[i];
                ints[6 + i * PerEntry] = e.Level; ints[7 + i * PerEntry] = e.Count;
                ints[8 + i * PerEntry] = (e.Won ? 1 : 0) | (e.Shown ? 2 : 0);
                floats[4 + i] = (float)e.Value;
                texts[i * Names] = e.Id; texts[i * Names + 1] = e.Player; texts[i * Names + 2] = e.LevelName; texts[i * Names + 3] = e.Other;
                dates[i] = e.Date;
            }
            return new object[] { ints, floats, texts, dates };
        }

        internal static Snapshot UnpackRoom(object payload)
        {
            if (!(payload is object[] p) || p.Length != 4 || !(p[0] is int[] ints) || ints.Length < 6 || !(p[1] is float[] floats) || !(p[3] is long[] dates)) return null;
            int n = ints[0];
            if (n < 0 || n > Catalog.All.Length || ints.Length != 6 + n * PerEntry || floats.Length != 4 + n || dates.Length != n ||
                !Texts(p[2], n * Names, out var texts) || ints[1] == 0 || ints[2] <= 0 || ints[4] < 0 || ints[4] > 14 || (ints[4] & 1) != 0 && ints[4] != 1 ||
                ints[5] < 0 || ints[5] > (int)Notice.Unreadable) return null;
            foreach (float f in floats) if (float.IsNaN(f) || float.IsInfinity(f)) return null;
            for (int i = 0; i < 4; i++) if (Math.Abs(floats[i]) > 5000) return null;
            var s = new Snapshot { Visit = ints[1], Serial = ints[2], Mods = ints[3], Sign = ints[4] == 1, Open = (ints[4] & 2) != 0, Small = (ints[4] & 4) != 0, Boards = (ints[4] & 8) != 0, Notice = (Notice)ints[5],
                X = floats[0], Y = floats[1], Z = floats[2], Yaw = floats[3] };
            for (int i = 0; i < n; i++)
            {
                string id = texts[i * Names];
                int level = ints[6 + i * PerEntry], count = ints[7 + i * PerEntry], flags = ints[8 + i * PerEntry];
                var t = Catalog.Find(id);
                if (t == null || s.Entries.Any(e => e.Id == id) || level < 0 || count < 0 || flags < 0 || flags > 3 || floats[4 + i] < 0 ||
                    dates[i] < 0 || dates[i] > DateTime.MaxValue.Ticks) return null;
                s.Entries.Add(new Entry { Id = id, Player = Collection.Clean(texts[i * Names + 1]), LevelName = Collection.Clean(texts[i * Names + 2]), Other = Collection.Clean(texts[i * Names + 3]),
                    Level = level, Count = count, Won = (flags & 1) != 0, Shown = (flags & 2) != 0, Value = floats[4 + i], Date = dates[i] });
            }
            return s;
        }

        internal static List<string> UnpackIds(object payload)
        {
            if (!(payload is string[] ids) || ids.Length > Catalog.All.Length || ids.Any(i => Catalog.Find(i) == null)) return null;
            return ids.Distinct().ToList();
        }

        static bool Texts(object raw, int count, out string[] texts)
        {
            texts = raw as string[];
            return texts != null && texts.Length == count && texts.All(t => t != null && t.Length <= MaxText);
        }
    }
}
