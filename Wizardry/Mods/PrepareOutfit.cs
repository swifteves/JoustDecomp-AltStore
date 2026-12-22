using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HP1.UEScript;
using HP1.UEScript.Render;

namespace HP1.Core;

public static class PrepareOutfit
{
    public static void Ensure(string hp2, string hp3, string output)
    {
        if (File.Exists(output))
        {
            using var reader = new BinaryReader(File.OpenRead(output));
            if (reader.ReadString() == ClassicHarry.Version) return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string temp = output + ".tmp";
        try { Build(hp2, hp3, temp); File.Move(temp, output, overwrite: true); }
        finally { File.Delete(temp); }
    }

    public static void Build(string hp2, string hp3, string output)
    {
        var models = new Hp1SkeletalMeshCatalog.PackageFile(Path.Combine(hp2, "System", "HPModels.u"));
        var mesh = models.ReadSkeletalMesh(models.Exports.Single(e =>
            models.ClassName(e) == "SkeletalMesh" && e.Name.Equals("skHarryMesh", StringComparison.OrdinalIgnoreCase)));
        var source = new UETextureSource(hp2);
        var textures = mesh.MaterialTextureIndex.Select(i => source.Get(mesh.TexturePath[i])).ToArray();
        var animations = models.ReadAnimation(models.Exports.Single(e =>
            models.ClassName(e) == "Animation" && e.Name == "skHarryAnims"));
        var actions = ReadActions(hp2);
        UEHp3Boot.LoadSystem(hp3);
        var package = new UEPackageReader(Path.Combine(hp3, "Animations", "HPCharacters_32.ukx"));
        var target = ((UEHp3SkeletalMeshAsset)UEHp3Assets.MeshResolver(hp3, package).Mesh(
            new UEResourceRef("SkeletalMesh", "harry", "HPCharacters_32.harry"))).Mesh;
        var bones = target.Bones1E0;
        var ids = bones.Select((b, i) => (b.Name00.Value, i)).ToDictionary(b => b.Value, b => b.i, StringComparer.OrdinalIgnoreCase);
        var bind = UE2SkeletalSkin.RefPoseInverse(target).Select(c => UE2SkeletalSkin.PivotInverse(c).Origin).ToArray();
        var reference = new UE2SkeletalMesh
        {
            Bones1E0 = mesh.Bones.Select(b => new FSkelBone
            {
                Int34 = b.ParentIndex,
                Float08 = b.OrientX,
                Float0C = b.OrientY,
                Float10 = b.OrientZ,
                Float14 = b.OrientW,
                Float18 = b.Position.x,
                Float1C = b.Position.y,
                Float20 = b.Position.z
            }).ToArray()
        };
        var inverse = UE2SkeletalSkin.RefPoseInverse(reference);
        var hp2Bind = inverse.Select(c => UE2SkeletalSkin.PivotInverse(c).Origin).ToArray();

        // The exported HP2 reference pose is mid-blink. HP3 has no matching eyelid
        // tracks. Bake the final eye_open key before merging those weights into Head.
        // HP2's free hand uses three finger chains with no palm weights.
        // Pose them together in HP2's Idle grip and attach them to HP3's wrist.
        var pose = new UE2SkeletalMesh { Bones1E0 = reference.Bones1E0.ToArray() };
        var baked = new HashSet<int>();
        void Bake(string name, string sequence, bool last)
        {
            var movement = animations[sequence].Movement;
            int i = Array.FindIndex(mesh.Bones, b => b.Name == name);
            int j = Array.FindIndex(movement.RefBones, b => b.Name == name);
            int index = movement.BoneIndices.Length == 0 ? j : (int)movement.BoneIndices[j];
            var track = movement.Tracks[index];
            ref var bone = ref pose.Bones1E0[i];
            track.DecodeQuaternion(last ? track.QuaternionCount - 1 : 0, out bone.Float08, out bone.Float0C, out bone.Float10, out bone.Float14);
            if (track.PositionCount > 0)
            {
                var position = track.DecodePosition(last ? track.PositionCount - 1 : 0);
                bone.Float18 = position.x; bone.Float1C = position.y; bone.Float20 = position.z;
            }
            baked.Add(i);
        }
        foreach (string name in new[] { "eye_lft_bot_1", "eye_rt_bot_1", "eye_lft_top_1", "eye_rt_top_1" })
            Bake(name, "eye_open", true);
        foreach (string joint in new[] { "0", "01", "1", "11", "2", "21" })
            Bake("bip01 L Finger" + joint, "Idle", false);
        var posed = UE2SkeletalSkin.RefPoseInverse(pose).Select(c => UE2SkeletalSkin.PivotInverse(c)).ToArray();

        // HP3's original speech tracks now deform HP2's jaw, upper lip and corners.
        var links = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["bip01 Pelvis"] = "root",
            ["bip01 Spine"] = "lowerSpine",
            ["bip01 Spine1"] = "midSpine",
            ["bip01 Spine2"] = "topSpine",
            ["bip01 Neck"] = "Neck",
            ["bip01 Head"] = "Head",
            ["jaw_bone"] = "_jaw",
            ["upperlip_0"] = "_OrbicularisOrisTop",
            ["leftcorner_0"] = "_ZygomaticLeft",
            ["rtcorner_0"] = "_ZygomaticRight",
            ["bip01 R Finger0"] = "rThumb",
            ["bip01 R Finger01"] = "RThumbBot",
            ["bip01 R Finger1"] = "rFingerMidTop",
            ["bip01 R Finger11"] = "RFingerMidMid",
            ["bip01 R Finger2"] = "RFingerBackTop",
            ["bip01 R Finger21"] = "RFingerBackMid"
        };
        foreach (var (side, chain) in new[] { ("L", "1"), ("R", "2") })
        {
            string p = "bip01 " + side + " ";
            links[p + "Clavicle"] = side + "Clav"; links[p + "UpperArm"] = side + "Shoulder";
            links[p + "Forearm"] = side + "Elbow"; links[p + "Hand"] = side + "Hand";
            links[p + "Thigh"] = side + "Hip"; links[p + "Calf"] = side + "Knee";
            links[p + "Foot"] = side + "Heel"; links[p + "Toe0"] = side + "Ball";
            for (int k = 0; k < 5; k++)
            {
                string suffix = " Ponytail" + chain + (k == 0 ? "" : k.ToString());
                links["Cloak01" + suffix] = "cape" + side + "Side" + new[] { "MidUpper", "Mid", "Mid", "Lower", "Tip" }[k];
                links["Cloak02" + suffix] = "cape" + side + "bSide" + new[] { "Mid", "MidLower", "Lower", "Tip", "Bot" }[k];
            }
        }
        var weights = mesh.Points.Select(_ => new Dictionary<int, int>()).ToArray();
        var points = new UEVector[mesh.Points.Length];
        var sums = new float[points.Length];
        float scale = (target.LodModels1F0[0].Items0C.Max(v => v.Float04) - target.LodModels1F0[0].Items0C.Min(v => v.Float04))
            / (mesh.Points.Max(v => v.z) - mesh.Points.Min(v => v.z));
        UEVector ConvertPoint(UEVector v) => new UEVector(v.y, -v.z, v.x) * scale;
        for (int b = 0; b < mesh.Bones.Length; b++)
        {
            if (mesh.WeightNumber[b] == 0) continue;
            var name = mesh.Bones[b].Name;
            int anchor = b;
            bool tail = name.StartsWith("Cloak01 Tail", StringComparison.OrdinalIgnoreCase);
            while (!tail && !links.ContainsKey(mesh.Bones[anchor].Name))
            {
                int parent = mesh.Bones[anchor].ParentIndex;
                if (parent >= anchor || parent < 0) throw new Exception("Unmapped " + name);
                anchor = parent;
            }
            string dest = tail ? "capelbSide" + new[] { "Mid", "MidLower", "Lower", "Tip", "Bot" }[name == "Cloak01 Tail" ? 0 : name[^1] - '0']
                               : links[mesh.Bones[anchor].Name];
            int id = ids["Body_" + dest];
            for (int k = mesh.WeightStart[b]; k < mesh.WeightStart[b] + mesh.WeightNumber[b]; k++)
            {
                int v = mesh.WeightPoint[k], weight = mesh.WeightValue[k];
                if (weight == 0) continue;
                void Add(int index, int amount) => weights[v][index] = weights[v].GetValueOrDefault(index) + amount;
                if (tail) { Add(id, weight / 2); Add(ids["Body_" + dest.Replace("lbSide", "rbSide")], weight - weight / 2); }
                else Add(id, weight);
                UEVector point = mesh.Points[v];
                if (baked.Contains(b))
                {
                    var local = UE2Math.TransformVectorBy(point, inverse[b]) + inverse[b].Origin;
                    point = UE2Math.TransformVectorBy(local, posed[b]) + posed[b].Origin;
                }
                UEVector pos = ConvertPoint(point);
                // Align the legs with the more widely spaced HP3 feet. The bind heel is at
                // the back of the shoe, whereas the HP2 foot pivot is at the ankle.
                if (dest.EndsWith("Heel") || dest.EndsWith("Ball") || dest.EndsWith("Knee") || dest.EndsWith("Hip"))
                    pos.x = bind[id].x + ConvertPoint(mesh.Points[v] - hp2Bind[anchor]).x;
                if (dest.Contains("Finger") || dest.Contains("Thumb") || dest.EndsWith("Hand") || dest.EndsWith("Elbow") || dest.EndsWith("Shoulder"))
                    pos = bind[id] + ConvertPoint(point - hp2Bind[anchor]);
                points[v] += pos * weight;
                sums[v] += weight;
            }
        }
        for (int i = 0; i < points.Length; i++)
        {
            if (sums[i] <= 0 || weights[i].Count > 8) throw new Exception($"Invalid influences at {i}");
            points[i] /= sums[i];
        }
        var normals = new UEVector[points.Length];
        var faces = new List<ushort>[textures.Length];
        for (int i = 0; i < faces.Length; i++) faces[i] = new();
        for (int f = 0; f < mesh.FaceMaterial.Length; f++)
        {
            var list = faces[mesh.FaceMaterial[f]];
            int Index(int k) => mesh.WedgePoint[mesh.FaceWedges[f * 3 + k]];
            int a = Index(0), b = Index(1), c = Index(2);
            var normal = UEVector.Cross(points[b] - points[a], points[c] - points[a]).normalized;
            normals[a] += normal; normals[b] += normal; normals[c] += normal;
            // The axis change reverses winding.
            foreach (int j in new[] { 0, 2, 1 }) list.Add(checked((ushort)mesh.FaceWedges[f * 3 + j]));
        }
        using var writer = new BinaryWriter(File.Create(output));
        writer.Write(ClassicHarry.Version);
        writer.Write(bones.Length);
        foreach (var bone in bones) writer.Write(bone.Name00.Value);
        writer.Write(mesh.WedgePoint.Length);
        for (int i = 0; i < mesh.WedgePoint.Length; i++)
        {
            int v = mesh.WedgePoint[i];
            UEVector p = points[v], n = normals[v].normalized;
            writer.Write(p.x); writer.Write(p.y); writer.Write(p.z);
            uint Pack(float f) => (uint)Math.Clamp((int)MathF.Round(f * 511) + 511, 0, 1022);
            writer.Write(Pack(n.x) | Pack(n.y) << 10 | Pack(n.z) << 20);
            writer.Write((byte)weights[v].Count);
            foreach (var (bone, weight) in weights[v])
            {
                writer.Write((ushort)bone);
                writer.Write((ushort)MathF.Round(65535f * weight / sums[v]));
            }
            writer.Write(mesh.WedgeU[i]); writer.Write(mesh.WedgeV[i]);
        }
        writer.Write(faces.Length);
        for (int i = 0; i < faces.Length; i++)
        {
            writer.Write(faces[i].Count);
            foreach (var index in faces[i]) writer.Write(index);
            var t = textures[i];
            if (t.State != "EXPORTED") throw new Exception($"Unsupported {t.Path} {t.State}");
            bool masked = t.Masked || (mesh.MaterialFlags[i] & 2) != 0;
            writer.Write(masked); writer.Write(t.Width); writer.Write(t.Height);
            foreach (var pixel in t.Levels[0].P8)
            {
                int j = pixel * 4;
                writer.Write(t.Palette[j + 2]); writer.Write(t.Palette[j + 1]); writer.Write(t.Palette[j]);
                writer.Write((byte)(masked && pixel == 0 ? 0 : 255));
            }
        }
        writer.Write(actions.Count);
        foreach (var (name, pcm) in actions)
        {
            writer.Write(name);
            writer.Write(pcm.SampleRate);
            writer.Write(pcm.Frames);
            writer.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(pcm.Samples.AsSpan()));
        }
        Console.WriteLine($"Prepared {mesh.Name}: {points.Length} points, {mesh.FaceMaterial.Length} triangles, {textures.Length} materials, {weights.SelectMany(w => w.Keys).Distinct().Count()} HP3 bones, {actions.Count} action sounds.");
    }

    // Not original. Convert only the local HP2 emotes, before starting HP3.
    static Dictionary<string, UEPcm> ReadActions(string root)
    {
        var clips = new Dictionary<string, UEPcm>();
        var previous = UEGameProfile.Current;
        try
        {
            UEGameProfile.Current = UEGameProfile.HP2;
            var catalog = new UESoundCatalog();
            catalog.SetSource(root);
            foreach (var name in ClassicHarry.Actions.Values.Distinct())
            {
                var path = "HPSounds.Har_Emotes." + name;
                if (!catalog.Exists(path)) continue;
                var pcm = catalog.LoadPcm(path);
                if (pcm.Channels == 1 && pcm.Frames is > 0 and <= 220500) clips.Add(name, pcm);
            }
        }
        finally { UEGameProfile.Current = previous; }
        return clips;
    }
}
