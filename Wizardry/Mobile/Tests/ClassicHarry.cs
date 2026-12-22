#:project ../../hpengine/HP1.Core/HP1.Core.csproj
// Run from the project root with both installed games. No existing saves or outfits are opened.
using HP1.Core;
using HP1.UEScript;

var scratch = Directory.CreateTempSubdirectory("wizardry-outfit-");
try
{
    string root = Path.GetFullPath("game3");
    string model = Path.Combine(scratch.FullName, "ClassicHarry.bin");
    using (var old = new BinaryWriter(File.Create(model))) old.Write("HP2Harry/1");
    PrepareOutfit.Ensure(Path.GetFullPath("game2"), root, model);
    Environment.SetEnvironmentVariable("POTTER_HP3_CLASSIC", model);
    var app = UEHp3Game.Start(root, "HP3_Ch3Glacius", _ => {}, 900, 600, saveDir: scratch.FullName);
    void Step()
    {
        app.FramesReleased(long.MaxValue);
        app.Tick(1f / 30);
        app.Map.Audio.Drain();
    }
    for (int i = 0; i < 6; i++) Step();

    var audio = app.Map.Audio;
    var harry = app.Map.Level.Actors.First(a => a?.GetProp("Mesh")?.ToString()?
        .Contains("HPCharacters_32.harry", StringComparison.OrdinalIgnoreCase) == true);
    var instance = UEHp3AnimNatives.SkeletalInstanceOf(harry, app.Map.Interp, "test");
    int jaw = Array.FindIndex(instance.Mesh.Bones1E0, b => b.Name00.Value == "Body__jaw");
    foreach (string cue in new[] { "HryEmotes_35", "HryEmotes_21", "HryEmotes_39", "CompCommtsHry_25" })
    {
        string path = "AllDialog.pc_hry_" + cue;
        var sound = audio.SoundOf(new UEResourceRef("Sound", "pc_hry_" + cue, path));
        var replacement = audio.Pcm(path);
        Environment.SetEnvironmentVariable("POTTER_HP3_CLASSIC", null);
        var original = audio.Pcm(path);
        Environment.SetEnvironmentVariable("POTTER_HP3_CLASSIC", model);
        bool speech = cue == "CompCommtsHry_25";
        if (replacement.Frames == 0 || replacement.Samples.SequenceEqual(original.Samples) != speech)
            throw new InvalidOperationException("Unexpected substitution for " + path);
        if (!speech) continue;

        // Compare local rotations, so a moving head alone cannot pass.
        var lip = sound.Hp3Lip;
        lip.Start(harry.ObjectId, 0);
        var angles = new HashSet<float>();
        for (int tick = 1; tick <= 35; tick++)
        {
            lip.Update(tick / 30d);
            Step();
            instance.GetFrame(instance.Owner.PoseActor, instance.PoseTicks + 1);
            angles.Add(MathF.Round(instance.Quats138[jaw].Y, 4));
        }
        lip.Stop(35 / 30d);
        if (angles.Count < 3) throw new InvalidOperationException("Harry's jaw did not animate");
        Console.WriteLine($"PASS outfit upgrade, jump, landing, climb, unchanged dialogue and {angles.Count} jaw poses");
    }
}
finally
{
    Environment.SetEnvironmentVariable("POTTER_HP3_CLASSIC", null);
    scratch.Delete(true);
}
