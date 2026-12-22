#:project ../../hpengine/HP1.Core/HP1.Core.csproj
// Pass a scratch copy of the app's Retail folder and the bundled HP1.spritekeys.
// Omit the second argument to reproduce the original failure without the table.
using HP1.UEScript;
using HP1.Core;

if (File.Exists(Path.Combine(args[0], "System", "Engine.dll")))
    throw new Exception("Use a copy of the mobile data without desktop binaries");
if (args.Length > 1) UEClassRegistry.LoadBundledSpriteKeys(args[1]);
var finished = new List<string>();
UETrace.Playthrough = message =>
{
    const string marker = "CutScene finish:Lev_Tut1.";
    int index = message.IndexOf(marker, StringComparison.Ordinal);
    if (index >= 0) finished.Add(message[(index + marker.Length)..].Split('\'')[0]);
    if (message.Contains("CutScene ") || message.Contains("ANIMAT PLOT")) Console.WriteLine(message);
};
var game = UEGameEngine.Boot(Path.GetFullPath(args[0]), "Lev_Tut1",
    selectHardwareRenderDevice: true, saveDir: Directory.CreateTempSubdirectory().FullName);
var world = game.Runtime;
world.Input.MobileControls = true;
void Tick(int count) => game.Tick(count, 1f / 60);
Tick(4100);
var player = world.LocalPlayer;

// Cross the tutorial triggers where they fired in the device log. FarMove alone
// skips Touch, so use ordinary collision for the last part of each approach.
void Step(UEVector start, UEVector target, int ticks)
{
    if (!world.FarMove(game.Interp, player, start, false, false)) throw new Exception("Approach blocked");
    var offset = target - UEInterpreter.AsVector3(player.GetProp("Location"));
    world.MoveActor(game.Interp, player, offset, UEInterpreter.AsRotator(player.GetProp("Rotation")),
        false, false, false, false);
    Tick(ticks);
}
Step(new(-604, -1680, -86), new(-598, -1739, -86), 1000);
Step(new(-413, -1924, -36), new(-194, -1956, -36), 520);
Step(new(74, -2015, -36), new(169, -2023, -36), 1200);
if (!finished.Contains("CutScene2"))
{
    Console.WriteLine("NOVERDICT tutorial never finished CutScene2");
    return 3;
}
if (!world.LatestFrame.PlayerControl) throw new Exception("Control did not return");
Console.WriteLine($"PASS mobile sprite sorting through {string.Join(", ", finished)} with player control");
return 0;
