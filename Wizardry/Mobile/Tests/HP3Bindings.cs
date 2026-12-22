#:project ../../hpengine/HP1.Core/HP1.Core.csproj
using HP1.UEScript;

// Point this at the staged System directory, or at a case-sensitive
// volume containing Default.ini and the retail lowercase defuser.ini.
var dir = Path.GetFullPath(args.Single());
var (_, user) = UELevelRuntime.InstallInis(dir);
var input = new UEInput();
if (user != null) input.LoadBindings(user.Section("Engine.Input"));
Console.WriteLine($"HP3 loaded {input.BindingCount} bindings");
string[] controls = ["W", "A", "S", "D", "Escape", "Tab", "Enter", "Shift", "LeftMouse", "RightMouse", "MouseX", "MouseY"];
foreach (string key in controls)
{
    if (!input.TryGetBinding(key, out var command) || string.IsNullOrWhiteSpace(command))
        throw new Exception($"No binding for {key}");
    Console.WriteLine($"{key} = {command}");
}
Console.WriteLine("PASS all HP3 touch controls have bindings");
