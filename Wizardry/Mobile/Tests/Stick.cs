#:project ../../hpengine/HP1.Core/HP1.Core.csproj
// dotnet run -c Release --file Mobile/Tests/Stick.cs -- game
using HP1.UEScript;

var game = UEGameEngine.Boot(Path.GetFullPath(args.Single()), "Lev_Tut1",
    selectHardwareRenderDevice: true, saveDir: Directory.CreateTempSubdirectory().FullName);
var world = game.Runtime;
var input = world.Input;
input.MobileControls = true;
void Tick(int count) => game.Tick(count, 1f / 60);
Tick(4400); // Let the castle fly-through and conversation finish.
var player = world.LocalPlayer;
void Send(string key, bool down) => input.InputEvent(game.Interp, world.ViewportConsole, player, key,
    down ? UEInput.InputAction.Press : UEInput.InputAction.Release, 0);
void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
UEVector Position() => UEInterpreter.AsVector3(player.GetProp("Location"));
int Heading() => UEInterpreter.AsRotator(player.GetProp("Rotation")).Yaw;
int Camera() => world.LatestFrame.Camera.Rotation.Yaw;
Check(world.LatestFrame.PlayerControl && player.CurrentStateName == "PlayerWalking", "Tutorial did not start");
var initial = Position();
var yaw = Heading();
var camera = Camera();
var axes = UEValue.GetAxes(new UERotator(0, yaw, 0));
foreach (var (key, sign, button) in new[] { ("F14", 1, "bBroomYawRight"), ("F13", -1, "bBroomYawLeft") })
{
    var before = Position();
    Send(key, true);
    Tick(20);
    var delta = Position() - before;
    float side = delta.x * axes.Y.x + delta.y * axes.Y.y;
    float forward = delta.x * axes.X.x + delta.y * axes.X.y;
    Check(sign * side > 15 && Math.Abs(forward) < 1, "Stick did not move sideways");
    Check(Heading() == yaw, "Stick turned the player");
    Check(UEInterpreter.ToBool(player.GetProp(button)), "Missing broom steering");
    Console.WriteLine($"STICK {key} lateral={side:F2} forward={forward:F2} yaw={Heading()} camera={Camera()}");
    Send(key, false);
    Tick(20);
    Check(!UEInterpreter.ToBool(player.GetProp(button)), "Stuck steering");
    Check(Math.Abs(camera - Camera()) < 10, "Camera continued turning after release");
    Check(!input.TryGetBinding(key, out _), "Stick changed the keyboard profile");
}
Check((Position() - initial).magnitude < 1, "Opposite stick directions did not cancel");
Send("F14", true);
Send("Up", true);
Tick(12);
var diagonal = Position() - initial;
Check(diagonal.x * axes.X.x + diagonal.y * axes.X.y > 3 &&
      diagonal.x * axes.Y.x + diagonal.y * axes.Y.y > 3 && Heading() == yaw, "Diagonal walking failed");
Send("Up", false);
Send("F14", false);
Tick(20);
foreach (var name in new[] { "SmoothMouseX", "SmoothMouseY", "BorrowedMouseX", "BorrowedMouseY" })
    player.Props[name] = 12f;
Tick(1);
Check(Heading() == yaw, "Stale mouse input turned the player");
Send("Right", true);
Tick(20);
Send("Right", false);
Check(Math.Abs(camera - Camera()) > 1000, "Retail arrow key no longer turns");
Console.WriteLine("STICK PASS sideways and diagonal walking, yaw, broom, mouse history and keyboard");
