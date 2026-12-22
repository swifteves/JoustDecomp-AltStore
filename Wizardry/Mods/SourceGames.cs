// Only known data is eligible for import. Archive paths are lookup keys and
// never filenames in the destination. The user's saves stay outside this list.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;

namespace HP1.Core;

public static partial class SourceGames
{
    sealed record Asset(int Year, string Path, long Length, string Digest);
    sealed record Input(long Length, Func<Stream> Open);
    static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;
    static readonly Asset[] Assets = ReadIndex();
    static Asset[] ReadIndex()
    {
        using var stream = typeof(SourceGames).Assembly.GetManifestResourceStream("Collection.Games");
        using var reader = new StreamReader(stream);
        var result = new List<Asset>();
        while (reader.ReadLine() is string line)
        {
            string[] f = line.Split('\t');
            result.Add(new(int.Parse(f[0]), f[1], long.Parse(f[2]), f[3]));
        }
        return result.ToArray();
    }

    static string Root(string parent, int year) => Path.Combine(parent, year == 1 ? "game" : $"game{year}");
    static string Engine(int year) => year == 2 ? "f7b7b69e91b2d5525fe9601e6a5b278af624ed7f" : "ea421b44a0acf668ad76cb209eca193774fcb4be";
    static string Identity(int year) => $"System/HP{year}Engine.sha1";
    static string Locate(string root, Asset a)
    {
        string path = Path.Combine(root, a.Path);
        if (a.Year == 1 && a.Path == "System/Default.ini" && !File.Exists(path))
            return Path.Combine(root, "System/0/Default.ini");
        return path;
    }

    static bool Valid(string parent, int year)
    {
        string root = Root(parent, year);
        if (!Directory.Exists(root)) return false;
        if (year > 1 && !File.Exists(Path.Combine(root, "System/Engine.dll")))
        {
            var identity = new FileInfo(Path.Combine(root, Identity(year)));
            if (!identity.Exists || identity.Length > 64 || File.ReadAllText(identity.FullName).Trim() != Engine(year)) return false;
        }
        foreach (var asset in Assets.Where(a => a.Year == year))
        {
            var file = new FileInfo(Locate(root, asset));
            if (!file.Exists || file.LinkTarget != null || file.Length != asset.Length) return false;
            using var stream = file.OpenRead();
            if (!IgnoreCase.Equals(Convert.ToHexString(SHA256.HashData(stream)), asset.Digest)) return false;
        }
        return true;
    }

    // Zero queries the shelf. A negative number rechecks one game before play.
    public static int Perform(int year, string parent, string source)
    {
        if (year is < -3 or > 3) throw new ArgumentOutOfRangeException(nameof(year));
        if (year <= 0)
        {
            int mask = 0;
            for (int i = 1; i <= 3; i++)
            {
                if (year != 0 && year != -i) continue;
                try { if (Valid(parent, i)) mask |= 1 << (i-1); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            return mask;
        }
        Directory.CreateDirectory(parent);
        string destination = Root(parent, year);
        if (new DirectoryInfo(destination).LinkTarget != null) throw new IOException("Choose a local game folder.");
        string stage = Path.Combine(parent, ".import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try
        {
            using (var zip = Directory.Exists(source) ? null : ZipFile.OpenRead(source))
            {
                var all = Index(source, zip);
                var required = Assets.Where(a => a.Year == year).ToArray();
                string key = year switch { 1 => "System/HPBase.u", 2 => "System/hgame.u", _ => "System/kwGame.u" };
                var marker = required.Single(a => a.Path == key);
                var roots = all.Keys.Where(k => (IgnoreCase.Equals(k, key) || k.EndsWith("/"+key, StringComparison.OrdinalIgnoreCase))
                        && all[k].Length == marker.Length).Select(k => k[..^key.Length]).ToList();
                if (year == 2 && roots.Count == 0)
                    ImportChamberSetup(all, required, stage);
                else
                    ImportInstalled(year, all, roots, key, required, stage);
                if (year > 1) File.WriteAllText(Path.Combine(stage, Identity(year)), Engine(year));
            }
            // Keep an incomplete earlier install intact. Carry HP1 profiles,
            // settings and checkpoints into the new copy before the swap.
            string backup = null;
            if (Directory.Exists(destination))
            {
                if (year == 1)
                    foreach (string folder in new[] { "Save", "HPEngineData" })
                        Preserve(Path.Combine(destination, folder), Path.Combine(stage, folder));
                backup = destination + "-backup-" + Guid.NewGuid().ToString("N");
                Directory.Move(destination, backup);
            }
            try { Directory.Move(stage, destination); }
            catch { if (backup != null) Directory.Move(backup, destination); throw; }
            return 1 << (year - 1);
        }
        finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
    }

    static void ImportInstalled(int year, Dictionary<string, Input> all, List<string> roots, string key, Asset[] required, string stage)
    {
        if (roots.Count != 1) throw new InvalidDataException(roots.Count > 1
            ? "More than one installation found. Choose just one game folder."
            : $"Choose the installed English PC game folder or its ZIP. Expected HP{year} {key}. Setup files need to be extracted first.");
        var buffer = new byte[128*1024];
        foreach (var a in required)
        {
            string path = roots[0] + a.Path;
            if (!all.TryGetValue(path, out var input) && year == 1 && a.Path == "System/Default.ini")
                all.TryGetValue(roots[0] + "System/0/Default.ini", out input);
            if (input == null) throw new InvalidDataException($"Missing {a.Path}. Choose the complete installed game.");
            CopyVerified(a, input, stage, buffer);
        }
    }

    static void CopyVerified(Asset a, Input input, string stage, byte[] buffer)
    {
        if (input.Length != a.Length) throw Invalid(a);
        string target = Path.Combine(stage, a.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        using var src = input.Open();
        using var dst = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long remaining = a.Length;
        while (remaining > 0)
        {
            int n = src.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
            if (n == 0) throw Invalid(a);
            hash.AppendData(buffer, 0, n);
            dst.Write(buffer, 0, n);
            remaining -= n;
        }
        if (src.ReadByte() != -1 || !IgnoreCase.Equals(Convert.ToHexString(hash.GetHashAndReset()), a.Digest)) throw Invalid(a);
    }

    static InvalidDataException Invalid(Asset a) => new($"{a.Path} is damaged or from a different release. Use the original English PC files.");
    static readonly EnumerationOptions Options = new() { AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false, RecurseSubdirectories = true, MaxRecursionDepth = 32 };
    static void Preserve(string from, string to)
    {
        if (!Directory.Exists(from) || new DirectoryInfo(from).LinkTarget != null) return;
        foreach (string file in Directory.EnumerateFiles(from, "*", Options))
        {
            string dest = Path.Combine(to, Path.GetRelativePath(from, file));
            if (File.Exists(dest)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            File.Copy(file, dest);
        }
    }

    static Dictionary<string, Input> Index(string source, ZipArchive zip)
    {
        var entries = new Dictionary<string, Input>(IgnoreCase);
        int count = 0;
        void Add(string path, Input item)
        {
            if (++count > 50000 || path.Length > 2048) throw new InvalidDataException("Select a smaller folder or archive containing just this game.");
            path = path.Replace('\\','/');
            if (path.StartsWith('/') || path.Contains(':') || path.Split('/').Contains("..")) throw new InvalidDataException("Invalid path in game source.");
            path = string.Join("/", path.Split('/').Where(p => p != "." && p.Length != 0));
            if (path.StartsWith("__MACOSX/") || path.Contains("/._")) return;
            if (!entries.TryAdd(path, item)) throw new InvalidDataException($"Duplicate file in source: {path}");
        }
        if (zip != null)
        {
            foreach (var e in zip.Entries)
            {
                if (e.Name.Length == 0) continue;
                if (((e.ExternalAttributes >> 16) & 0xf000) == 0xa000) continue;
                Add(e.FullName, new(e.Length, e.Open));
            }
        }
        else
        {
            foreach (string path in Directory.EnumerateFiles(source, "*", Options))
                Add(Path.GetRelativePath(source, path), new(new FileInfo(path).Length, () => File.OpenRead(path)));
        }
        return entries;
    }
}
