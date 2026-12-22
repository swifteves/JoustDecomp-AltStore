#:project ../../hpengine/HP1.Core/HP1.Core.csproj
using HP1.UEScript;

// Boot the mobile package without a GPU, advance the intro and check the
// tap coordinates when the game spans the flat and folded displays.
var root = Path.GetFullPath(args.Single());
var app = UEHp3Game.Start(root, "HP_Preamble", Console.WriteLine, 1440, 988,
    saveDir: Directory.CreateTempSubdirectory().FullName);
for (int i = 0; i < 1200; i++)
{
    app.FramesReleased(long.MaxValue);
    app.Tick(1f / 30);
    if (UE2Gui.ActiveController(app.Map.Master) is not { } menu || menu.GetProp("ActivePage") is null) continue;
    Console.WriteLine($"Menu at tick {i}: {app.Map.PadGraph()}");
    foreach (int height in new[] {988, 506, 988})
    {
        app.Map.MobileViewport(1440, height);
        var frame = app.Tick(1f / 30);
        if (frame?.Width != 1440 || frame.Height != height) throw new Exception("Viewport did not resize");
        var r = UE2GuiRegion.Of(app.Map.Master, 1440, height, UE2Gui.InterfaceScale(height));
        app.Map.MobileMenuCursor(0.5f, 0.5f);
        float x = UEValue.AsFloat(menu.GetProp("MouseX")), y = UEValue.AsFloat(menu.GetProp("MouseY"));
        Console.WriteLine($"Cursor at {x}, {y} on 1440x{height}");
        if (Math.Abs(x * r.Scale + r.OffsetX - 720) > 1 || Math.Abs(y * r.Scale - height/2) > 1)
            throw new Exception("Incorrect tap location");
    }
    Console.WriteLine("PASS HP3 main menu cursor and folded viewport");
    return 0;
}
Console.WriteLine("NOVERDICT HP3 menu not reached");
return 3;
