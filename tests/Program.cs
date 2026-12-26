using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Mono.Cecil;
using TrophyRoom;
using UnityEngine;
using Random = System.Random;

// dotnet run --project tests -- [folder with the game's DLLs] [folder with the other mods]
static class Program
{
    static int checks;
    static readonly DateTime Day = new DateTime(2026, 12, 23, 20, 0, 0, DateTimeKind.Utc);
    static long uid;

    static void Check(bool ok, string label)
    {
        checks++;
        if (!ok) throw new Exception("FAILED: " + label);
    }

    static Feat F(string id, double value = 0, string who = "Ann", string steam = "1", int minutes = 0) =>
        new Feat { Id = id, Value = value, Player = who, Steam = steam, Uid = ++uid, Level = 3, LevelName = "Headjam Manor", Date = Day.AddMinutes(minutes).Ticks };

    static void Rules()
    {
        Check(Catalog.All.Length == 29 && Catalog.All.Select(t => t.Id).Distinct().Count() == 29, "29 trophies");
        var c = new Collection();
        Check(c.Apply(F("first_blood")) == Change.Won, "first");
        Check(c.Apply(F("first_blood", who: "Bob", minutes: 5)) == Change.None && c.Find("first_blood").Player == "Ann", "a first stays with its author");
        c.Apply(F("clean_shift", minutes: 9));
        Check(c.Apply(F("clean_shift", who: "Bob", minutes: 3)) == Change.Progress && c.Find("clean_shift").Player == "Bob" && c.Find("clean_shift").Count == 2, "the oldest did it first");

        Check(c.Apply(F("mint", 500)) == Change.Won && c.Apply(F("mint", 400)) == Change.None && c.Apply(F("mint", 500)) == Change.None, "record not beaten");
        Check(c.Apply(F("mint", 900, "Bob", "2")) == Change.Improved && c.Find("mint").Player == "Bob", "record beaten");
        Check(c.Apply(F("fast_exit", 20)) == Change.Won && c.Apply(F("fast_exit", 30)) == Change.None && c.Apply(F("fast_exit", 4)) == Change.Improved, "lower is better");
        Check(c.Apply(F("fast_exit", 121)) == Change.None && c.Apply(F("mint", double.NaN)) == Change.None && c.Apply(F("mint", -1)) == Change.None &&
              c.Apply(F("mint", double.PositiveInfinity)) == Change.None && c.Apply(F("nonsense", 1)) == Change.None, "refused values");

        for (int i = 0; i < 24; i++) Check(c.Apply(F("hunter")) == Change.Progress, "hunter counts");
        Check(!c.Has("hunter") && c.Apply(F("hunter", who: "Zed")) == Change.Won && c.Find("hunter").Player == "Zed", "25th monster");
        Check(c.Apply(F("hunter")) == Change.Progress && c.Find("hunter").Count == 26 && c.Find("hunter").Player == "Zed", "keeps counting");

        for (int i = 0; i < 4; i++) Check(c.Apply(F("most_deaths")) == Change.Progress, "deaths");
        Check(c.Apply(F("most_deaths")) == Change.Won && c.Find("most_deaths").Value == 5, "five deaths");
        Check(c.Apply(F("most_deaths")) == Change.Progress && c.Find("most_deaths").Value == 6, "same leader");
        for (int i = 0; i < 6; i++) Check(c.Apply(F("most_deaths", who: "Bob", steam: "2")) == Change.Progress, "catching up");
        Check(c.Apply(F("most_deaths", who: "Bob", steam: "2")) == Change.Improved && c.Find("most_deaths").Player == "Bob" && c.Find("most_deaths").Count == 13, "new leader");

        Check(c.Apply(F("wardrobe", 24)) == Change.None && c.Apply(F("wardrobe", 25)) == Change.Won, "25 cosmetics");
        Check(c.Apply(F("wardrobe", 25, "Bob", "2")) == Change.None && c.Apply(F("wardrobe", 31, "Bob", "2")) == Change.Improved && c.Find("wardrobe").Player == "Bob" && c.Find("wardrobe").Value == 31, "larger wardrobe");
        Check(c.Apply(F("ultra_rare")) == Change.Won && c.Apply(F("ultra_rare", who: "Bob", minutes: 5)) == Change.None, "ultra rare once");

        var twice = F("hunter");
        c.Apply(twice);
        int count = c.Find("hunter").Count;
        Check(c.Apply(twice) == Change.None && c.Find("hunter").Count == count, "same event twice counts once");

        var s = new Streak(5);
        for (int i = 0; i < 4; i++) Check(!s.Result("1", 5), "streak");
        Check(!s.Result("1", 0) && !s.Result("2", 5), "push and another player");
        Check(s.Result("1", 5) && !s.Result("1", 5), "five in a row, then from zero");
        for (int i = 0; i < 3; i++) s.Result("1", 1);
        Check(!s.Result("1", -1), "loss");
        for (int i = 0; i < 4; i++) Check(!s.Result("1", 5), "reset by the loss");
        Check(s.Result("1", 5), "again");

        Check(Collection.Clean("<color=red>Ann</color>\u0007\u200b") == "Ann" && Collection.Clean("a<b") == "ab" && Collection.Clean(" \n ") == "" && Collection.Clean(null) == "", "clean names");
        Check(Collection.Clean(new string('x', 90)).Length == 32 && Collection.Clean(new string('x', 31) + "\U0001F451").Length == 31, "short names, no half emoji");
    }

    static string root;
    static int folders;
    static SaveFile New(string folder, DateTime? at = null, List<string> log = null)
    {
        var s = new SaveFile(folder, "trophies", m => log?.Add(m), () => at ?? Day);
        s.Open();
        return s;
    }
    static string Folder() => Path.Combine(root, (++folders).ToString());

    static void Saves()
    {
        string dir = Folder();
        var a = New(dir);
        Check(a.Notice == Notice.None && !Directory.Exists(dir), "nothing written before the first trophy");
        var kill = F("friendly_fire");
        kill.Other = "Bob";
        a.Add(kill); a.Add(F("mint", 1234.5)); a.Add(F("most_deaths", who: "Zoé", steam: ""));
        Check(a.Flush() && !a.Dirty && Directory.GetFiles(dir).Length == 1, "one file, no leftovers");
        var b = New(dir);
        Check(b.Data.Find("friendly_fire").Other == "Bob" && b.Data.Find("mint").Value == 1234.5 && b.Data.Find("mint").Date == Day.Ticks && b.Data.Find("mint").LevelName == "Headjam Manor" &&
              b.Data.Find("most_deaths").Players["name:Zoé"].Count == 1 && b.Data.Recent.Count == 3, "round trip");
        b.MarkShown(new[] { "mint", "most_deaths" });
        b.Flush();
        b = New(dir);
        Check(b.Data.Find("mint").Shown && !b.Data.Find("friendly_fire").Shown && !b.Data.Find("most_deaths").Shown && b.Data.Unseen.Single().Id == "friendly_fire", "unveiled once");

        // Two games open at once.
        SaveFile one = New(dir), two = New(dir);
        var both = F("hunter");
        one.Add(both); one.Add(F("hunter")); one.Add(F("mint", 5000)); one.Flush();
        two.Add(both); two.Add(F("hunter")); two.Add(F("mint", 3000)); two.Add(F("crown", 1)); two.Flush();
        one.Add(F("hunter")); one.Flush();
        var merged = New(dir).Data;
        Check(merged.Find("hunter").Count == 4 && merged.Find("mint").Value == 5000 && merged.Has("crown") && merged.Find("friendly_fire").Other == "Bob", "merge without counting twice");

        // Content from a later version of the mod with the same format.
        string path = Path.Combine(dir, "trophies.json"), text = File.ReadAllText(path);
        File.WriteAllText(path, text.Replace("\"trophies\": {", "\"motto\": \"2026-01-02T03:04:05Z\", \"trophies\": { \"moon_walk\": { \"won\": true, \"steps\": [1, 2] },")
            .Replace("\"levelName\": \"Headjam Manor\"", "\"levelName\": \"Headjam Manor\", \"weather\": \"rain\""));
        a = New(dir);
        a.Add(F("clean_shift")); a.Flush();
        text = File.ReadAllText(path);
        Check(text.Contains("moon_walk") && text.Contains("\"steps\"") && text.Contains("\"weather\": \"rain\"") && text.Contains("\"motto\": \"2026-01-02T03:04:05Z\"") && text.Contains("clean_shift"), "unknown content kept");

        // Newer format: shown, never written.
        dir = Folder();
        Directory.CreateDirectory(dir);
        path = Path.Combine(dir, "trophies.json");
        foreach (string newer in new[] { text.Replace("\"format\": 1", "\"format\": 2"), "{ \"format\": 9, \"all\": [] }" })
        {
            File.WriteAllText(path, newer);
            a = New(dir);
            a.Add(F("jackpot"));
            Check(a.Notice == Notice.Newer && a.Flush() && File.ReadAllText(path) == newer && Directory.GetFiles(dir).Length == 1, "newer format is read-only");
        }
        // The same when it appears while the game runs.
        dir = Folder();
        a = New(dir);
        a.Add(F("mint", 10)); a.Flush();
        File.WriteAllText(Path.Combine(dir, "trophies.json"), "{ \"format\": 9 }");
        a.Add(F("mint", 20));
        Check(a.Flush() && File.ReadAllText(Path.Combine(dir, "trophies.json")) == "{ \"format\": 9 }", "newer format found later");
    }

    static void Clearing()
    {
        string dir = Folder(), path = Path.Combine(dir, "trophies.json"), backups = Path.Combine(dir, "backups");
        string[] Cleared() => Directory.Exists(backups) ? Directory.GetFiles(backups, "*-cleared-*") : new string[0];
        var a = New(dir);
        var hunter = F("hunter");
        a.Add(F("mint", 100)); a.Add(hunter); a.Add(F("most_deaths")); a.Flush();
        a.Add(F("crown", 1)); a.MarkShown(new[] { "mint" });
        Check(a.Clear() && !a.Dirty && a.Data.Entries.Count == 0, "cleared, counters too");
        var b = New(dir);
        Check(b.Notice == Notice.None && b.Data.Entries.Count == 0, "still empty next time");
        var old = SaveFile.Parse(File.ReadAllText(Cleared().Single()), out _);
        Check(old.Has("mint") && old.Find("mint").Shown && old.Has("crown") && old.Find("hunter").Count == 1 && old.Find("most_deaths").Count == 1, "copy holds everything, unsaved feats too");
        Check(b.Add(hunter) == Change.None && b.Add(F("mint", 5)) == Change.Won && b.Flush() && New(dir).Data.Find("mint").Value == 5, "an old feat doesn't come back, a smaller record wins again");
        Check(b.Clear() && b.Clear() && Cleared().Length == 3, "one copy each time, even within a second");

        // Another game wrote meanwhile: its trophies are in the copy, and it follows at its next write.
        dir = Folder(); path = Path.Combine(dir, "trophies.json"); backups = Path.Combine(dir, "backups");
        SaveFile one = New(dir), two = New(dir);
        two.Add(F("jackpot")); two.Flush();
        Check(one.Clear() && New(dir).Data.Entries.Count == 0 && SaveFile.Parse(File.ReadAllText(Cleared().Single()), out _).Has("jackpot"), "trophies of another game are in the copy");
        two.Add(F("crown", 1)); two.Flush();
        Check(New(dir).Data.Entries.Keys.Single() == "crown", "the other game doesn't bring the old ones back");

        // A write that fails clears nothing.
        foreach (string step in new[] { "half", "temp", "dated" })
        {
            string before = File.ReadAllText(path);
            SaveFile.Step = s => { if (s == step) throw new IOException("full"); };
            bool cleared = one.Clear();
            SaveFile.Step = null;
            Check(!cleared && File.ReadAllText(path) == before && one.Data.Has("crown") && New(dir).Data.Has("crown"), "failed at " + step + ", nothing lost");
        }
        Check(one.Clear() && New(dir).Data.Entries.Count == 0, "works the next time");

        // A file from a newer version is never touched.
        string newer = "{ \"format\": 9 }";
        File.WriteAllText(path, newer);
        int copies = Cleared().Length;
        Check(!two.Clear() && !New(dir).Clear() && File.ReadAllText(path) == newer && Cleared().Length == copies, "newer format isn't cleared");
    }

    static void Damage()
    {
        string good = null;
        foreach (var damage in new Func<string, string>[] { t => "", t => t.Substring(0, t.Length / 2), t => "\0\0\0\0", t => t + "}", t => "[]", t => "{}", t => "{ \"format\": 1 }", t => "{ \"format\": \"x\", \"trophies\": {} }" })
        {
            string dir = Folder(), path = Path.Combine(dir, "trophies.json");
            var a = New(dir);
            a.Add(F("mint", 100)); a.Flush();
            a.Add(F("crown", 1)); a.Flush();
            good = File.ReadAllText(path);
            string bad = damage(good);
            File.WriteAllText(path, bad);
            a = New(dir);
            Check(a.Notice == Notice.Restored && a.Data.Has("mint"), "restored from .bak");
            var aside = Directory.GetFiles(dir, "*.damaged-*");
            Check(aside.Length == 1 && File.ReadAllText(aside[0]) == bad && !File.Exists(path), "damaged file kept aside");
            a.Add(F("jackpot")); a.Flush();
            a = New(dir);
            Check(a.Notice == Notice.None && a.Data.Has("mint") && a.Data.Has("jackpot"), "goes on from the backup");

            // Backup damaged too: the dated copy.
            File.WriteAllText(path, bad); File.WriteAllText(path + ".bak", bad);
            Check(New(dir).Data.Has("mint"), "restored from the dated copy");
            Check(Directory.GetFiles(dir, "*.damaged-*").Length == 2, "same second, two names");

            // Damaged under our feet: memory wins.
            dir = Folder(); path = Path.Combine(dir, "trophies.json");
            a = New(dir);
            a.Add(F("mint", 100)); a.Flush();
            File.WriteAllText(path, bad);
            a.Add(F("crown", 1)); a.Flush();
            a = New(dir);
            Check(a.Data.Has("mint") && a.Data.Has("crown") && Directory.GetFiles(dir, "*.damaged-*").Length == 1, "damaged while playing");
        }
        string lost = Folder();
        Directory.CreateDirectory(lost);
        File.WriteAllText(Path.Combine(lost, "trophies.json"), "oops");
        Check(New(lost).Notice == Notice.Lost && Directory.GetFiles(lost, "*.damaged-*").Length == 1, "nothing to restore, said so");

        // The write stops at every possible step.
        foreach (string step in new[] { "half", "temp", "dated", "done" })
        {
            string dir = Folder();
            var a = New(dir);
            a.Add(F("mint", 100)); a.Flush();
            SaveFile.Step = s => { if (s == step) throw new OperationCanceledException(); };
            a.Add(F("crown", 1));
            try { a.Flush(); Check(false, "interrupted"); } catch (OperationCanceledException) { }
            SaveFile.Step = null;
            var b = New(dir);
            Check(b.Notice == Notice.None && b.Data.Has("mint") && b.Data.Has("crown") == (step == "done"), "old or new content, never half: " + step);
            a.Flush();
            b = New(dir);
            Check(b.Data.Has("crown") && b.Data.Find("crown").Count == 1 && !File.Exists(Path.Combine(dir, "trophies.json.tmp")), "retry after " + step);
        }

        // Locked by another program: nothing lost, written later.
        {
            string dir = Folder(), path = Path.Combine(dir, "trophies.json");
            var a = New(dir);
            a.Add(F("mint", 100)); a.Flush();
            using (new FileStream(Path.Combine(dir, "trophies.lock"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                a.Add(F("crown", 1));
                Check(!a.Flush() && a.Dirty, "locked");
            }
            Check(a.Flush() && New(dir).Data.Has("crown"), "written after the lock");
            string good2 = File.ReadAllText(path);
            SaveFile b;
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                b = new SaveFile(dir, "trophies", null, () => Day);
                Check(!b.Open() && b.Notice == Notice.Unreadable, "unreadable for now");
                b.Add(F("jackpot"));
                Check(!b.Flush(), "waits");
            }
            Check(File.ReadAllText(path) == good2 && b.Flush() && b.Notice == Notice.None && New(dir).Data.Has("mint") && New(dir).Data.Has("jackpot"), "an unreadable file is not a damaged one");
        }

        // One copy a day, five kept, and only ours are removed.
        {
            string dir = Folder(), copies = Path.Combine(dir, "backups");
            for (int d = 0; d < 9; d++)
            {
                var a = New(dir, Day.AddDays(d));
                a.Add(F("mint", 100 + d)); a.Flush();
                a.Add(F("mint", 200 + d)); a.Flush();
                if (d == 0) { File.WriteAllText(Path.Combine(copies, "trophies-mine.json"), "x"); File.WriteAllText(Path.Combine(copies, "trophies-Dev-2020-01-01.json"), "x"); }
            }
            var names = Directory.GetFiles(copies).Select(Path.GetFileName).OrderBy(n => n).ToList();
            Check(names.Count == 7 && names.Contains("trophies-2026-12-31.json") && !names.Contains("trophies-2026-12-26.json") && names.Contains("trophies-mine.json") && names.Contains("trophies-Dev-2020-01-01.json"), "dated copies");
        }
        Check(SaveFile.FileName("Taxman Dev") == "Taxman_Dev" && SaveFile.FileName("..\\../a:b") == "a_b" && SaveFile.FileName("***") == "profile" && SaveFile.FileName(null) == "profile", "profile names");
    }

    static void Network()
    {
        var f = F("mint", 1500, "Zoé");
        f.Other = "Bob";
        var g = Wire.UnpackFeat(Wire.Pack(f), Day);
        Check(g.Id == f.Id && g.Value == 1500 && g.Player == "Zoé" && g.Uid == f.Uid && g.Date == f.Date && g.Level == 3 && g.LevelName == f.LevelName && g.Other == "Bob", "feat round trip");
        Check(Wire.UnpackFeat(Wire.Pack(f), Day.AddDays(40)).Date == Day.AddDays(40).Ticks, "wrong host clock");
        object[] Broken(Action<object[]> change) { var p = Wire.Pack(f); change(p); return p; }
        foreach (var bad in new object[] { null, "x", new object[0], Broken(p => p[0] = null), Broken(p => ((string[])p[0])[0] = "nope"), Broken(p => ((string[])p[0])[2] = null), Broken(p => ((string[])p[0])[2] = new string('x', 65)),
            Broken(p => p[1] = new long[1]), Broken(p => ((float[])p[3])[0] = float.NaN), Broken(p => ((float[])p[3])[0] = -1), Broken(p => ((int[])p[2])[0] = -1), Broken(p => p[3] = new double[1]) })
            Check(Wire.UnpackFeat(bad, Day) == null, "bad feat");
        Check(Wire.UnpackFeat(Broken(p => ((string[])p[0])[2] = "<b>Ann"), Day).Player == "Ann", "names cleaned on arrival");

        Snapshot Room()
        {
            var s = new Snapshot { Visit = 7, Serial = 2, Mods = 1023, Sign = true, Notice = Notice.Restored, X = 1, Y = -2, Z = 3.5f, Yaw = 90 };
            foreach (var t in Catalog.All) s.Entries.Add(new Entry { Id = t.Id, Player = "Ann", LevelName = "Shop", Other = "Bob", Level = 4, Count = 2, Won = true, Shown = t.Id != "mint", Value = 12, Date = Day.Ticks });
            return s;
        }
        var r = Wire.UnpackRoom(Wire.Pack(Room()));
        Check(r.Visit == 7 && r.Serial == 2 && r.Mods == 1023 && r.Sign && r.Notice == Notice.Restored && r.Z == 3.5f && r.Yaw == 90 && r.Entries.Count == 29, "room round trip");
        Check(r.Entries.All(e => e.Won && e.Shown == (e.Id != "mint") && e.Count == 2 && e.Level == 4 && e.Value == 12 && e.Date == Day.Ticks && e.Other == "Bob" && e.LevelName == "Shop"), "room entries");
        Check(Wire.UnpackRoom(Wire.Pack(new Snapshot { Visit = 1, Serial = 1 })).Entries.Count == 0, "empty room");
        Check(!r.Open && Wire.UnpackRoom(Wire.Pack(new Snapshot { Visit = 1, Serial = 1, Open = true })) is Snapshot peeled && peeled.Open && !peeled.Sign && !peeled.Small && !peeled.Boards, "poster on the floor");
        Check(Wire.UnpackRoom(Wire.Pack(new Snapshot { Visit = 1, Serial = 1, Small = true, Boards = true })) is Snapshot wooden && wooden.Small && wooden.Boards && !wooden.Open, "kind of wall");
        object[] Bad(Action<object[]> change) { var p = Wire.Pack(Room()); change(p); return p; }
        foreach (var bad in new object[] { null, 3, new object[3], Bad(p => ((int[])p[0])[0] = 28), Bad(p => ((int[])p[0])[0] = -1), Bad(p => ((int[])p[0])[1] = 0), Bad(p => ((int[])p[0])[2] = 0), Bad(p => ((int[])p[0])[4] = 3),
            Bad(p => ((int[])p[0])[5] = 9), Bad(p => ((int[])p[0])[7] = -1), Bad(p => ((int[])p[0])[8] = 4), Bad(p => ((float[])p[1])[0] = float.NaN), Bad(p => ((float[])p[1])[1] = 6000), Bad(p => ((string[])p[2])[0] = "hunter"),
            Bad(p => ((string[])p[2])[1] = null), Bad(p => p[2] = new string[5]), Bad(p => ((long[])p[3])[0] = -1), Bad(p => p[3] = new long[2]) })
            Check(Wire.UnpackRoom(bad) == null, "bad room");
        Check(Wire.UnpackIds(new[] { "mint", "mint" }).Count == 1 && Wire.UnpackIds(new[] { "x" }) == null && Wire.UnpackIds(null) == null && Wire.UnpackIds(new string[] { null }) == null, "ids");
        foreach (var p in Wire.Pack(Room()).Concat(Wire.Pack(f))) Check(p is int[] || p is float[] || p is long[] || p is string[], "plain arrays only");

        // Someone who joins late only gets what happens afterwards.
        Collection host = new Collection(), late = new Collection();
        host.Apply(F("hunter"));
        var shared = F("hunter");
        host.Apply(shared);
        late.Apply(Wire.UnpackFeat(Wire.Pack(shared), Day));
        Check(host.Find("hunter").Count == 2 && late.Find("hunter").Count == 1, "late joiner");
    }

    /// <summary>The flattened tunnel must look exactly like the real one, from anywhere in front of it.</summary>
    static void Tunnel(string file)
    {
        Vector3[] points;
        Vector2[] uv;
        int[] triangles;
        using (var r = new BinaryReader(new GZipStream(File.OpenRead(file), CompressionMode.Decompress)))
        {
            Check(new string(r.ReadChars(4)) == "BMV1" && r.ReadInt32() == 1 && new string(r.ReadChars(r.ReadInt32())) == "Tunnel", "tunnel file");
            points = new Vector3[r.ReadInt32()];
            uv = new Vector2[points.Length];
            triangles = new int[r.ReadInt32()];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int k = 0; k < 3; k++) r.ReadSingle();
                uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            }
            for (int i = 0; i < triangles.Length; i++) triangles[i] = r.ReadInt32();
        }
        float deepest = points.Min(p => p.z);
        Check(points.Max(p => p.z) < Depth.Front && deepest < -3, "the tunnel starts behind the veil");

        // Closest front side along a ray: distance, and the triangle it belongs to in the original.
        bool Hit(Vector3 eye, Vector3 dir, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float facing = Vector3.Dot(n, dir);
            t = 0;
            if (facing >= -1e-12f) return false;
            t = Vector3.Dot(n, a - eye) / facing;
            var p = eye + dir * t;
            return t > 0 && Vector3.Dot(Vector3.Cross(b - a, p - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, p - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, p - c), n) >= 0;
        }
        var flat = new List<Vector3>();
        var flatUv = new List<Vector2>();
        var random = new Random(4);
        float F(float low, float high) => low + (high - low) * (float)random.NextDouble();
        int same = 0, total = 0, holes = 0;
        foreach (var eye in new[] { new Vector3(0, 1.4f, 2.5f), new Vector3(.3f, 1.5f, .55f), new Vector3(-2.5f, 1.4f, 1), new Vector3(3, 1, 1.2f), new Vector3(.2f, 2.6f, .9f), new Vector3(-5, 1.5f, 9), new Vector3(.1f, .5f, .6f) })
        {
            Depth.Flatten(points, uv, triangles, deepest, eye, flat, flatUv);
            Check(flat.Count > 300 && flat.Count % 3 == 0 && flat.Count == flatUv.Count, "something to see");
            Check(flat.All(p => p.z <= Depth.Front + 1e-4f && p.z >= Depth.Front - Depth.Deep - 1e-4f && Math.Abs(p.x) < Depth.Side + .02f && p.y > Depth.Bottom - .02f && p.y < Depth.Top + .02f), "stays in the slice");
            for (int n = 0; n < 150; n++)
            {
                var dir = new Vector3(F(-.45f, .45f), F(.42f, 1.98f), Depth.Front) - eye;
                float best = 1e9f, bestFlat = 1e9f;
                int real = -1, drawn = -1;
                for (int i = 0; i < triangles.Length; i += 3) if (Hit(eye, dir, points[triangles[i]], points[triangles[i + 1]], points[triangles[i + 2]], out float t) && t < best) { best = t; real = i; }
                for (int i = 0; i < flat.Count; i += 3) if (Hit(eye, dir, flat[i], flat[i + 1], flat[i + 2], out float t) && t < bestFlat) { bestFlat = t; drawn = i; }
                total++;
                if (real < 0 || drawn < 0) { holes++; continue; }
                // The drawn corners lie on the lines of sight to the original triangle's plane.
                Vector3 a = points[triangles[real]], normal = Vector3.Cross(points[triangles[real + 1]] - a, points[triangles[real + 2]] - a).normalized;
                bool match = true;
                for (int k = 0; k < 3; k++)
                {
                    // Undo the squeeze: depth again from the drawn point.
                    var d = flat[drawn + k] - eye;
                    float near = eye.z - Depth.Front, far = eye.z - deepest, s = Depth.Deep * far / (far - near - Depth.Deep), u = -d.z, depth = u * s / (near + s - u);
                    if (Math.Abs(Vector3.Dot(eye + d * (depth / u) - a, normal)) > .03f) match = false;
                }
                if (match) same++;
            }
        }
        Check(holes == 0, "no hole in the tunnel: " + holes);
        Check(same >= total * .97, $"flattened tunnel looks like the real one: {same} of {total}");
    }

    /// <summary>Names used through Harmony or reflection: the compiler can't check these.</summary>
    static void Members(string game, string mods)
    {
        void Has(ModuleDefinition m, string type, params string[] members)
        {
            var t = m.GetType(type) ?? m.Types.FirstOrDefault(x => x.Name == type);
            Check(t != null, type);
            foreach (string name in members)
            {
                bool found = false;
                string[] parts = name.Split('(');
                for (var b = t; b != null && !found; b = b.BaseType is TypeDefinition d ? d : null)
                    found = parts.Length > 1
                        ? b.Methods.Any(x => x.Name == parts[0] && string.Join(",", x.Parameters.Select(p => p.ParameterType.Name)) == parts[1].TrimEnd(')'))
                        : b.Fields.Any(x => x.Name == name) || b.Properties.Any(x => x.Name == name);
                Check(found, type + "." + name);
            }
        }
        using (var m = ModuleDefinition.ReadModule(Path.Combine(game, "Assembly-CSharp.dll")))
        {
            Has(m, "RunManager", "ChangeLevel(Boolean,Boolean,ChangeLevelType)");
            Has(m, "HurtCollider", "EnemyHurt(Enemy)", "PlayerHurt(PlayerAvatar)", "deathPit", "enemyHost");
            Has(m, "PhysGrabObjectImpactDetector", "OnCollisionStay(Collision)", "DestroyObject(Boolean,Boolean)");
            Has(m, "EnemyHealth", "Death(Vector3)");
            Has(m, "PlayerTumble", "ImpactHurtSet(Single,Int32)", "BreakImpact()", "HitEnemy()");
            Has(m, "PlayerAvatar", "PlayerDeath(Int32)", "PlayerDeathRPC(Int32,PhotonMessageInfo)");
            Has(m, "ExtractionPoint", "DestroyAllPhysObjectsInHaulList()", "DestroyTheFirstPhysObjectsInHaulList()");
            Has(m, "MetaManager", "instance", "cosmeticUnlocks", "cosmeticAssets");
            Has(m, "CosmeticAsset", "rarity");
            Has(m, "SemiFunc/Rarity", "UltraRare");
            Has(m, "Arena", "CrownGrabRPC(Int32,PhotonMessageInfo)", "winnerPlayer");
            // An own fall is recognised by the half second only the game's fall damage uses.
            var half = m.Types.SelectMany(t => t.Methods).Where(x => x.HasBody && x.Body.Instructions.Any(i =>
                i.Operand is MethodReference r && r.Name == "ImpactHurtSet" && i.Previous?.Previous?.Operand is float s && s == .5f)).Select(x => x.DeclaringType.Name).Distinct().ToList();
            Check(half.Count == 1 && half[0] == "PlayerAvatar", "own fall: " + string.Join(",", half));
        }
        if (mods == null) return;
        ModuleDefinition Mod(string name) => ModuleDefinition.ReadModule(Directory.GetFiles(mods, name + ".dll", SearchOption.AllDirectories).First());
        using (var m = Mod("CasinoHeist"))
        {
            Has(m, "CasinoHeist.Casino", "Instance", "Visit"); Has(m, "CasinoHeist.Visit", "Hatch"); Has(m, "CasinoHeist.View", "Seats", "Phase");
            Has(m, "CasinoHeist.Blackjack", "State", "Vacate(Int32)", "Pay()"); Has(m, "CasinoHeist.Hand", "Owner", "Bet", "FinalBet", "Paid");
            Check((int)m.GetType("CasinoHeist.Phase").Fields.First(x => x.Name == "Betting").Constant == 0, "betting is phase 0");
        }
        using (var m = Mod("SafeCracking")) { Has(m, "SafeCracking.SafeManager", "Mistake(Safe)", "OpenSafe(Safe)"); Has(m, "SafeCracking.Safe", "Cracker", "Open"); }
        using (var m = Mod("DeathLottery")) { Has(m, "DeathLottery.DeathLotteryApi", "JackpotCount()"); Has(m, "DeathLottery.Manager", "Instance", "State"); Has(m, "DeathLottery.Snapshot", "Actor"); }
        using (var m = Mod("BouncyCastle")) Has(m, "BouncyCastle.CastleItem", "Empty(Boolean)", "removed");
        using (var m = Mod("VendingMachines")) Has(m, "VendingMachines.VendingMachinesApi", "PurchaseCount()");
        using (var m = Mod("MonsterBait")) Has(m, "MonsterBait.MonsterBaitApi", "IsLured(GameObject)");
        using (var m = Mod("CursedValuables")) Has(m, "CursedValuables.CursedApi", "IsCursed(GameObject)");
        using (var m = Mod("TaxmanContracts"))
        {
            Has(m, "TaxmanContracts.ContractManager", "Complete(Contract)"); Has(m, "TaxmanContracts.Contract", "Status");
            Check((int)m.GetType("TaxmanContracts.ContractStatus").Fields.First(x => x.Name == "Active").Constant == 0, "active is status 0");
        }
        using (var m = Mod("CompanyPet")) Has(m, "CompanyPet.CompanyPetApi", "Fetched", "Bites", "Starved");
        using (var m = Mod("BlackMarket")) Has(m, "BlackMarket.MarketManager", "Instance", "Active", "Position", "DealsThisLevel", "Buy(Int32,Int32,Boolean)");
    }

    /// <summary>The way on the floor to every trophy, and the order of the alcoves.</summary>
    static void Hall(string folder)
    {
        string[][] Read(string name) => File.ReadAllLines(Path.Combine(folder, name)).Skip(1).Where(l => l != "").Select(l => l.Split(',')).ToArray();
        float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        string[][] places = Read("places.csv"), layout = Read("layout.csv");
        Check(places.Select(p => p[0]).SequenceEqual(Catalog.All.Select(t => t.Id)), "one place per trophy, same order");
        Check(places.All(p => string.Equals(p[1], Catalog.Find(p[0]).Section.ToString(), StringComparison.OrdinalIgnoreCase)), "same sections");
        var alcoves = layout.Where(l => l[0] == "alcove").ToArray();
        Check(alcoves.Length == Catalog.Mods.Length, "one alcove per mod");
        for (int i = 0; i < alcoves.Length; i++) Check(Catalog.Mods[i].ToLowerInvariant().Contains(alcoves[i][1].TrimEnd('s')), "alcove " + alcoves[i][1] + " is " + Catalog.Mods[i]);
        for (int n = 1; n <= 12; n++)
        {
            var peaks = Enumerable.Range(0, n).Select(k => Enumerable.Range(0, (int)(100 * (.5f * (n - 1) + 1.7f))).Select(i => i * .01f).OrderByDescending(x => Trail.Turn(x, k, n)).First()).ToArray();
            for (int k = 1; k < n; k++) Check(Math.Abs(peaks[k] - peaks[k - 1] - .5f) < .03f, $"corner {k} of {n} lights up after the one before");
            Check(Enumerable.Range(0, 1000).Any(i => Enumerable.Range(0, n).All(k => Trail.Turn(i * .01f, k, n) == 0)), "a rest between two waves of " + n);
        }
        var solids = layout.Where(l => l[0] == "solid" && F(l[3]) - F(l[6]) / 2 < 1.5f && F(l[3]) + F(l[6]) / 2 > .05f).ToArray();
        var shut = layout.Single(l => l[0] == "shut");
        foreach (var p in places)
        {
            var t = Catalog.Find(p[0]);
            var at = new Vector3(F(p[3]), 0, F(p[5]));
            float yaw = F(p[6]) * (float)Math.PI / 180;
            var path = Trail.Path(at, new Vector3((float)Math.Sin(yaw), 0, (float)Math.Cos(yaw)), t.Section, new Vector3(F(shut[2]), 0, F(shut[4])));
            var studs = Trail.Spread(path);
            Check(studs.Count >= 2 && studs.Count < 40 && (studs[studs.Count - 1].at - at).magnitude < 1.9f, "lights reach " + p[0]);
            foreach (var s in studs)
                foreach (var b in solids)
                    Check(Math.Abs(s.at.x - F(b[2])) > F(b[5]) / 2 + .05f || Math.Abs(s.at.z - F(b[4])) > F(b[7]) / 2 + .05f, $"light in the {b[1]} on the way to {p[0]}: {s.at}");
            if (t.Section == Section.Guest)
            {
                var a = alcoves[Array.IndexOf(Catalog.Mods, t.ModGuid)];
                Check(Math.Abs(at.z - F(a[4])) < 1 && Math.Sign(at.x) == Math.Sign(F(a[2])), p[0] + " stands in its mod's alcove");
            }
        }
    }

    static int Main(string[] args)
    {
        root = Path.Combine(Path.GetTempPath(), "TrophyRoomTests-" + Guid.NewGuid().ToString("N"));
        try
        {
            Rules(); Saves(); Clearing(); Damage(); Network();
            Tunnel(args.Length > 2 ? args[2] : Path.Combine(AppContext.BaseDirectory, "entrance_mesh.bin.gz"));
            Hall(AppContext.BaseDirectory);
            if (args.Length > 0) Members(args[0], args.Length > 1 ? args[1] : null);
            else Console.WriteLine("Game members not checked: pass the game's Managed folder.");
            Console.WriteLine($"{checks} checks passed.");
            return 0;
        }
        catch (Exception e) { Console.WriteLine(e); return 1; }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
