// Not original. Optional, HP2 school uniform and matching action sounds.
// The original instance still owns the pose, attachments, bounds and all gameplay.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HP1.UEScript;
using HP1.UEScript.Render;

namespace HP1.Core;

internal sealed class ClassicHarry
{
    internal const string Version = "HP2Harry/3";
    // Exact HPDialog cue numbers only. Never replace a spoken line or spell.
    internal static readonly Dictionary<int, string> Actions = new()
    {
        [2] = "PC_Hry_faint1", [5] = "PC_Hry_faint2", [7] = "PC_Hry_faint3",
        [9] = "Hry_edgewobble", [11] = "Hry_edgewobble", [13] = "Hry_edgewobble",
        [15] = "Hry_fall_100rev2", [17] = "Hry_fall_100rev3", [19] = "falldeep2",
        [21] = "landing1", [23] = "landing2", [25] = "landing3", [27] = "landing4",
        // Normal takeoff selects 31, 33 or 35. Use the three short jumps,
        // keeping the longer grunts for ledges and pulling.
        [29] = "jump1", [31] = "jump1", [33] = "jump2", [35] = "jump3",
        [37] = "EmotiveHarry_a_pullup6", [39] = "EmotiveHarry5_b_pullup6",
        [41] = "EmotiveHarry5_a_pullup5", [43] = "pull_up3",
        [63] = "EmotiveHarry_a_pullup6", [65] = "EmotiveHarry5_b_pullup6", [67] = "pull_up3",
        [69] = "EmotiveHarry_a_pullup5", [71] = "EmotiveHarry5_a_pullup5", [73] = "pull_up3",
        [96] = "oof1", [98] = "oof2",
        [100] = "jump1", [102] = "jump2", [104] = "jump3", [106] = "jump1",
        [108] = "landing5", [110] = "landing2", [112] = "landing3"
    };
    readonly Dictionary<string, UEPcm> clips = new();
    static WeakReference<ClassicHarry> active;
    string source;
    internal static UEPcm ActionSound(string path)
    {
        const string prefix = "AllDialog.pc_hry_HryEmotes_";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(path.AsSpan(prefix.Length), System.Globalization.NumberStyles.None, null, out int id) ||
            !Actions.TryGetValue(id, out string clip) || active == null || !active.TryGetTarget(out var skin) ||
            skin.source != Environment.GetEnvironmentVariable("POTTER_HP3_CLASSIC")) return null;
        return skin.clips.GetValueOrDefault(clip);
    }

    internal readonly FSkelLodModel Lod;
    internal readonly UEMaterialNode[] Materials;
    static readonly ConditionalWeakTable<UEMaterialNode, UE2TextureImage> Images = new();
    internal static UE2TextureImage Image(object node) =>
        node is UEMaterialNode mat && Images.TryGetValue(mat, out var image) ? image : null;

    internal static ClassicHarry TryLoad(string package, string name, UE2SkeletalMesh mesh)
    {
        if (!name.Equals("Harry", StringComparison.OrdinalIgnoreCase) ||
            !(package.Equals("HPCharacters_32", StringComparison.OrdinalIgnoreCase) ||
              package.Equals("HPCharacters_16", StringComparison.OrdinalIgnoreCase))) return null;
        string path = Environment.GetEnvironmentVariable("POTTER_HP3_CLASSIC");
        if (string.IsNullOrEmpty(path)) return null;
        try
        {
            using var reader = new BinaryReader(File.OpenRead(path));
            var skin = new ClassicHarry(reader, mesh) { source = path };
            active = new(skin);
            Console.WriteLine($"[Classic] HP2 model attached to {package}.{name}");
            return skin;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            Console.Error.WriteLine($"[Classic] Using HP3 model. {e.Message}");
            return null;
        }
    }

    ClassicHarry(BinaryReader r, UE2SkeletalMesh mesh)
    {
        static void Check(bool valid)
        {
            if (!valid) throw new InvalidDataException("Incompatible HP2 outfit or HP3 skeleton");
        }
        string version = r.ReadString();
        Check((version is Version or "HP2Harry/2" or "HP2Harry/1") && r.ReadInt32() == mesh.Bones1E0.Length);
        foreach (var bone in mesh.Bones1E0)
            Check(r.ReadString().Equals(bone.Name00.Value, StringComparison.OrdinalIgnoreCase));
        int count = r.ReadInt32();
        Check(count > 0 && count <= ushort.MaxValue);
        var points = new FSkelLodItem0C[count];
        var words = new List<uint>();
        for (int i = 0; i < count; i++)
        {
            points[i] = new FSkelLodItem0C
            {
                Float00 = r.ReadSingle(),
                Float04 = r.ReadSingle(),
                Float08 = r.ReadSingle(),
                Dword0C = r.ReadUInt32()
            };
            int influences = r.ReadByte();
            Check(influences is >= 1 and <= 8);
            for (int j = 0; j < influences; j++)
            {
                int bone = r.ReadUInt16(), weight = r.ReadUInt16();
                Check(bone < mesh.Bones1E0.Length && bone * 6 < 4096);
                uint header = j == 0 ? (uint)(influences - 1) << 28 : 0;
                words.Add(header | ((uint)weight << 12) | (uint)(bone * 6));
            }
            words.Add(BitConverter.SingleToUInt32Bits(r.ReadByte() / 256f));
            words.Add(BitConverter.SingleToUInt32Bits(r.ReadByte() / 256f));
        }
        words.Add(uint.MaxValue);
        int sections = r.ReadInt32();
        Check(sections == 4);
        var parts = new FSkelLodSection[sections];
        Materials = new UEMaterialNode[sections];
        var indices = new List<ushort>();
        for (int i = 0; i < sections; i++)
        {
            int size = r.ReadInt32();
            Check(size > 0 && size % 3 == 0 && size / 3 <= ushort.MaxValue);
            for (int j = 0; j < size; j++)
            {
                ushort index = r.ReadUInt16();
                Check(index < count);
                indices.Add(index);
            }
            parts[i] = new FSkelLodSection { Word00 = (ushort)i, Word06 = (ushort)(count - 1), Word12 = (ushort)(size / 3) };
            bool mask = r.ReadBoolean();
            int w = r.ReadInt32(), h = r.ReadInt32();
            Check(w is > 0 and <= 1024 && h is > 0 and <= 1024);
            var pixels = r.ReadBytes(w * h * 4);
            Check(pixels.Length == w * h * 4);
            var node = Materials[i] = new UEMaterialNode
            {
                Id = $"HP2.skHarryTex{i}",
                Classes = new[] { "Texture", "BitmapMaterial", "RenderedMaterial", "Material" }
            };
            node.V["Format"] = UE2TextureData.TEXF_RGBA8;
            node.V["USize"] = (uint)w; node.V["VSize"] = (uint)h;
            node.V["UBits"] = (uint)int.Log2(w); node.V["VBits"] = (uint)int.Log2(h);
            node.V["bMasked"] = mask ? 1u : 0u;
            Images.Add(node, new UE2TextureImage
            {
                Width = w,
                Height = h,
                D3DFormat = UE2TextureData.D3DFMT_A8R8G8B8,
                Mips = new[] { pixels }
            });
        }
        if (version is Version or "HP2Harry/2")
        {
            int sounds = r.ReadInt32();
            Check(sounds >= 0 && sounds <= Actions.Count);
            for (int i = 0; i < sounds; i++)
            {
                string name = r.ReadString();
                int rate = r.ReadInt32(), frames = r.ReadInt32();
                // A v2 outfit can still be used without HP2 installed. Omit
                // its old jump clips so the original HP3 takeoff plays instead.
                bool obsolete = version == "HP2Harry/2" && name is "Hry_jump01" or "Hry_jump02" or "Hry_jump03" or "Hry_jump04";
                Check((obsolete || Actions.ContainsValue(name)) && rate is >= 8000 and <= 48000 && frames is > 0 and <= 220500);
                var samples = new short[frames];
                r.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(samples.AsSpan()));
                if (!obsolete) clips.Add(name, new UEPcm { SampleRate = rate, Channels = 1, Samples = samples });
            }
        }
        Check(r.BaseStream.Position == r.BaseStream.Length);
        Lod = new FSkelLodModel
        {
            Int18 = count,
            Items0C = points,
            Dwords00 = words.ToArray(),
            Sections1C = parts,
            IndexBuffer34 = new FRawIndexBuffer { Indices = indices.ToArray() }
        };
    }
}
