using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace HP1.Core;

public static partial class SourceGames
{
    // Only the indexed English InstallShield edition. Never execute setup,
    // resolve paths from the cabinet, or unpack Windows programs.
    const string HeaderDigest = "650505b6cbcef59ac5495948180ac8ac6fe6fbd8137bce896434b92032cdc556";
    sealed record Packed(long Offset, long Size);

    static void ImportChamberSetup(Dictionary<string, Input> all, Asset[] required, string stage)
    {
        var roots = all.Keys.Where(k => IgnoreCase.Equals(Path.GetFileName(k), "data1.hdr"))
            .Select(k => k[..^"data1.hdr".Length]).ToList();
        if (roots.Count != 1)
            throw new InvalidDataException(roots.Count > 1 ? "Select just one HP2 setup folder."
                : "Select the complete HP2 installation or English setup folder, or its ZIP. Setup needs data1.hdr, data2.cab and hgame.u together.");
        Input Part(string name, long size)
        {
            if (!all.TryGetValue(roots[0] + name, out var input))
                throw new InvalidDataException($"Missing HP2 setup file {name}. Select the whole setup folder or its ZIP.");
            if (input.Length != size)
                throw new InvalidDataException($"Unexpected HP2 setup file {name}. Use the original English PC release.");
            return input;
        }

        var header = new byte[124943];
        using (var stream = Part("data1.hdr", header.Length).Open()) stream.ReadExactly(header);
        if (!IgnoreCase.Equals(Convert.ToHexString(SHA256.HashData(header)), HeaderDigest))
            throw new InvalidDataException("Unsupported HP2 installer. Select the installed English game folder or its ZIP.");

        // The verified header has 87-byte descriptors. Linked records can
        // share storage. The first Default.ini of this length is English.
        var table = new Dictionary<(string, long), Packed>();
        int descriptor = BitConverter.ToInt32(header, 12);
        int names = descriptor + BitConverter.ToInt32(header, descriptor + 12);
        int records = names + BitConverter.ToInt32(header, descriptor + 44);
        int count = BitConverter.ToInt32(header, descriptor + 40);
        for (int i = 0; i < count; i++)
        {
            int at = records + i * 87;
            if (BitConverter.ToUInt16(header, at) != 4 || BitConverter.ToUInt16(header, at + 85) != 2) continue;
            int start = names + BitConverter.ToInt32(header, at + 58);
            string file = Encoding.Latin1.GetString(header, start, Array.IndexOf(header, (byte)0, start) - start);
            table.TryAdd((file.ToLowerInvariant(), BitConverter.ToInt64(header, at + 2)),
                new Packed(BitConverter.ToInt64(header, at + 18), BitConverter.ToInt64(header, at + 10)));
        }

        var loose = required.Single(a => a.Path == "System/hgame.u");
        var output = new byte[65536];
        CopyVerified(loose, Part("hgame.u", loose.Length), stage, output);

        // Read the cabinet once, even when the outer ZIP stream cannot seek.
        // Only one bounded deflate block and one output buffer are live.
        using var cabinet = Part("data2.cab", 479444730).Open();
        var compressed = new byte[65536];
        long position = 0;
        var groups = required.Where(a => a != loose)
            .GroupBy(a => table[(Path.GetFileName(a.Path).ToLowerInvariant(), a.Length)])
            .OrderBy(group => group.Key.Offset);
        foreach (var group in groups)
        {
            var entry = group.Key;
            var first = group.First();
            while (position < entry.Offset)
            {
                int n = (int)Math.Min(output.Length, entry.Offset - position);
                cabinet.ReadExactly(output, 0, n);
                position += n;
            }
            string path = Path.Combine(stage, first.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            long end = entry.Offset + entry.Size;
            long written = 0;
            using (var dst = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            {
                while (position < end)
                {
                    cabinet.ReadExactly(compressed, 0, 2);
                    int length = BitConverter.ToUInt16(compressed, 0);
                    position += length + 2;
                    if (length == 0 || position > end) throw Invalid(first);
                    cabinet.ReadExactly(compressed, 0, length);
                    using var block = new MemoryStream(compressed, 0, length, false);
                    using var inflater = new DeflateStream(block, CompressionMode.Decompress);
                    int n;
                    while ((n = inflater.Read(output)) > 0)
                    {
                        written += n;
                        if (written > first.Length) throw Invalid(first);
                        dst.Write(output, 0, n);
                    }
                }
            }
            using var check = File.OpenRead(path);
            string digest = Convert.ToHexString(SHA256.HashData(check));
            foreach (var asset in group)
            {
                if (written != asset.Length || !IgnoreCase.Equals(digest, asset.Digest)) throw Invalid(asset);
                if (asset == first) continue;
                string other = Path.Combine(stage, asset.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(other));
                File.Copy(path, other);
            }
        }
    }
}
