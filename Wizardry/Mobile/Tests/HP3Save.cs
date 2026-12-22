#:project ../../hpengine/HP1.Core/HP1.Core.csproj
using HP1.UEScript;

// Reproduce the Duo's Load Game path, including the change of input device
// ownership when HP_preamble travels to the saved Glacius level.
if (args.Length != 2) throw new ArgumentException("Pass the staged Retail3 directory and a Glacius Save0.hp1sav.");
var scratch = Directory.CreateTempSubdirectory("hp3-save-");
try
{
    File.Copy(args[1], Path.Combine(scratch.FullName, "Save0.hp1sav"));
    var app = UEHp3Game.Start(Path.GetFullPath(args[0]), "HP_Preamble", Console.WriteLine,
        1440, 988, saveDir: scratch.FullName);
    var down = new HashSet<string>();
    var mouse = new Queue<UEInput.DIMouseData>();
    app.Map.BindInputDevice(down.Contains, mouse.TryDequeue);
    app.Map.BindGamepad((out UEInput.GamepadState s) => { s = default; return false; });

    void Step(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            app.FramesReleased(long.MaxValue);
            app.Tick(1f / 30);
            app.Map.Audio?.Drain();
        }
    }
    void Key(string name, bool press)
    {
        if (press) down.Add(name);
        else down.Remove(name);
        app.Map.CauseInputEvent(UEInput.KeyIndex(name),
            press ? UEInput.InputAction.Press : UEInput.InputAction.Release, 0);
    }
    void Tap(string page, float x, float y)
    {
        if (!app.Map.PadGraph().StartsWith("page=" + page + " "))
            throw new Exception($"Expected {page}, got {app.Map.PadGraph()}");
        var r = UE2GuiRegion.Of(app.Map.Master, 1440, 988, UE2Gui.InterfaceScale(988));
        app.Map.MobileMenuCursor((x * r.Scale + r.OffsetX) / 1440, y * r.Scale / 988);
        mouse.Enqueue(new() { Ofs = 12, Data = 128 });
        Step(2);
        mouse.Enqueue(new() { Ofs = 12, Data = 0 });
        Step(15);
    }

    Step(330);
    Tap("HPPageFrontend", 148, 308);
    Tap("HPPageLoadGame", 138, 165);
    if (app.Map.Name != "HP3_Ch3Glacius") throw new Exception("Glacius save did not load");
    Step(715);
    var pc = (UEObject)app.Map.Viewport.GetProp("Actor");
    var pawn = (UEObject)pc.GetProp("Pawn") ?? throw new Exception("No player control");
    app.Map.MobileViewport(1440, 978);
    var start = (UEVector)pawn.GetProp("Location");
    Key("W", true);
    Step(5);
    // Hold forward while pressing Jump, as in the Duo recording.
    var floor = (UEVector)pawn.GetProp("Location");
    mouse.Enqueue(new() { Ofs = 0xd, Data = 128 });
    Step(6);
    var jump = (UEVector)pawn.GetProp("Location");
    mouse.Enqueue(new() { Ofs = 0xd, Data = 0 });
    if (jump.z <= floor.z + 10) throw new Exception($"Jump failed {floor} -> {jump}");
    Step(59);
    Key("W", false);
    var end = (UEVector)pawn.GetProp("Location");
    if (Math.Abs(end.x - start.x) < 100) throw new Exception($"Movement failed {start} -> {end}");
    Step(10);
    var rotation = pc.GetProp("Rotation");
    mouse.Enqueue(new() { Ofs = 0, Data = 100 });
    Step(6);
    if (Equals(rotation, pc.GetProp("Rotation"))) throw new Exception("Look did not rotate the camera");
    Key("Escape", true);
    Step(1);
    Key("Escape", false);
    Step(5);
    if (!app.Map.PadGraph().StartsWith("page=Tab_Stats ")) throw new Exception("Menu did not open");
    Console.WriteLine($"PASS HP3 Load Game, movement {start} -> {end}, Jump, camera and Menu");
}
finally
{
    scratch.Delete(recursive: true);
}
