#:project ../../hpengine/HP1.Core/HP1.Core.csproj
using HP1.UEScript;

// Revisit the same two maps, so a cache of distinct assets cannot explain
// continued growth. Use weak references, not a device-specific byte limit.
var scratch = Directory.CreateTempSubdirectory("hp3-travel-");
try
{
    var app = UEHp3Game.Start(Path.GetFullPath(args.Single()), "HP_Preamble",
        Console.WriteLine, 1440, 988, saveDir: scratch.FullName);
    var retired = new List<WeakReference>();
    void Step(int count)
    {
        for (int i = 0; i < count; i++)
        {
            app.FramesReleased(long.MaxValue);
            app.Tick(1f / 30);
            app.Map.Audio?.Drain();
        }
    }
    void Travel(string next)
    {
        retired.Add(new WeakReference(app.Map));
        app.Map.ConsoleExec("open " + next);
        Step(22);
        if (app.Map.Name != next) throw new Exception($"Did not reach {next}");
    }
    Step(5);
    for (int i = 0; i < 8; i++)
    {
        Travel(i % 2 == 0 ? "HP3_Adv1Express" : "HP3_Ch3Glacius");
        GC.Collect();
        GC.WaitForPendingFinalizers();
        long mib = GC.GetTotalMemory(true) / 1048576;
        Console.WriteLine($"MEM {i} {app.Map.Name} {mib} MiB, {retired.Count(r => r.IsAlive)} previous maps alive");
    }
    // The initial viewport may hold the preamble, and the latest level can
    // still be referenced by a render cache. Older gameplay maps must go.
    if (retired.Skip(1).SkipLast(1).Any(r => r.IsAlive))
        throw new Exception("A previous gameplay map survived a complete return trip");
    Console.WriteLine("PASS HP3 repeated level travel");
}
finally
{
    scratch.Delete(true);
}
