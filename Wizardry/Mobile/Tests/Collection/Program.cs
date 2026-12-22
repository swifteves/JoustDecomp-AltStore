using HP1.UEScript;

// Run from the collection directory. Each game has its own temporary save root.
// Exercise the real menu command contract independently of Metal and UIKit.
static void Require(bool ok, string why)
{
    if (!ok) throw new InvalidOperationException(why);
}

static WeakReference Exercise(int volume, string scratch)
{
    string root = Path.GetFullPath(volume == 1 ? "game" : $"game{volume}");
    string start = volume switch { 1 => "Lev_Tut1", 2 => "Adv1Willow", _ => "HP3_Adv1Express" };
    string next = volume switch { 1 => "Lev_Tut2", 2 => "Ch1Rictusempra", _ => "HP3_Adv3Library" };
    var third = volume == 3 ? UEHp3Game.Start(root, start, _ => {}, 960, 640, saveDir: scratch) : null;
    var first = third == null ? UEGameEngine.Boot(root, start, selectHardwareRenderDevice: true,
        saveDir: scratch, saveSlot: volume == 2 ? 1 : null) : null;
    var tools = first != null ? new CollectionTools(first) : new CollectionTools(third!);
    UEObject? Player() => first != null ? first.Runtime.LocalPlayer :
        (third!.Map.Viewport.GetProp("Actor") as UEObject)?.GetProp("Pawn") as UEObject;
    float Value(string key) => UEValue.AsFloat(Player()!.GetProp(key));
    void Step(int ticks, int command = 0)
    {
        tools.Command = command;
        for (int i = 0; i < ticks; i++)
        {
            if (first != null) first.Tick(1, tools.BeforeTick(first, 1f / 30));
            else
            {
                third!.FramesReleased(long.MaxValue);
                third.Tick(tools.BeforeTick(third, 1f / 30));
                third.Map.Audio?.Drain();
            }
        }
    }

    Step(volume switch { 1 => 2150, 2 => 2080, _ => 60 });
    for (int i = 0; !tools.CanSave && i < 150; ++i) Step(30);
    Require(tools.CanSave, "Player did not gain control");
    float jump = Value("JumpZ"), speed = Value("GroundSpeed"), air = Value("AirControl");
    tools.Options = CollectionTools.GameDebug;
    Step(3);
    Require(Value("JumpZ") == jump && Value("GroundSpeed") == speed, "Debug activated cheats");
    tools.Options |= CollectionTools.Jump;
    Step(3);
    Require(Value("JumpZ") > jump && Value("GroundSpeed") == speed, "Jump affected speed");
    tools.Options |= CollectionTools.Sprint | CollectionTools.Steering;
    Step(3);
    Require(Value("GroundSpeed") > speed && Value("AirControl") > air, "Movement cheats failed");
    if (volume == 3)
    {
        var controller = (UEObject)third!.Map.Viewport.GetProp("Actor");
        bool GodMode() => UEInterpreter.ToBool(controller.GetProp("bGodMode"));
        bool original = GodMode();
        tools.Options |= CollectionTools.God;
        Step(2);
        Require(GodMode(), "God mode did not activate");
        tools.Options &= ~CollectionTools.God;
        Step(2);
        Require(GodMode() == original, "God mode did not restore the original flag");
    }
    else if (volume == 1)
    {
        float beans = Value("numBeans");
        Step(2, 3);
        Require(Value("numBeans") == beans + 25, "HP1 beans did not increase");
    }
    else
    {
        int Count(string function)
        {
            var vm = first!.Interp;
            return UEValue.ToInt(vm.Invoke(Player()!, vm.FindGlobalFunction(Player()!, function)));
        }
        int beans = Count("JellyBeansCount"), potions = Count("PotionsCount");
        Step(2, 3);
        Require(Count("JellyBeansCount") == beans + 25 && Count("PotionsCount") == potions, "HP2 bean grant failed");
        Step(2, 4);
        Require(Count("PotionsCount") == potions + 2 && Count("JellyBeansCount") == beans + 25, "HP2 potion grant failed");
    }
    string position = Player()!.GetProp("Location").ToString()!;
    Step(2, 13);
    Require(tools.Report().Split('\n')[4].Length > 0, "Missing third state");
    tools.Options = 0;
    Step(3);
    Require(Value("JumpZ") == jump && Value("GroundSpeed") == speed && Value("AirControl") == air, "Boosts did not reset");
    Step(100, 23);
    Require(tools.CanSave && position == Player()!.GetProp("Location").ToString(), "Position or control lost");
    Require(Value("JumpZ") == jump && Value("GroundSpeed") == speed, "Boosts persisted into save");
    int index = Array.IndexOf(tools.Maps, next);
    Require(index >= 0, "Missing map");
    Step(100, 100 + index);
    string actual = first != null ? Path.GetFileNameWithoutExtension(first.Runtime.LoadedMapPath) : third!.Map.Name;
    Require(actual == next, $"Expected {next}, reached {actual}");
    Console.WriteLine($"PASS HP{volume} independent boosts, save, restore, {start} to {next}");
    return new WeakReference(first?.Interp ?? third!.Map.Interp);
}

var temp = Directory.CreateTempSubdirectory("collection-test-");
try
{
    foreach (int volume in new[] { 1, 2, 3, 1 })
    {
        WeakReference? old = null;
        var worker = new Thread(() => old = Exercise(volume, temp.CreateSubdirectory($"HP{volume}").FullName), 64 << 20);
        worker.Start();
        worker.Join();
        UELevelRuntime.EndSession();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        Console.WriteLine($"HP{volume} post-session heap {GC.GetTotalMemory(true) >> 20} MiB, previous interpreter alive {old!.IsAlive}");
        Require(!old.IsAlive, $"HP{volume} interpreter still retained after quitting");
    }
}
finally { temp.Delete(true); }
