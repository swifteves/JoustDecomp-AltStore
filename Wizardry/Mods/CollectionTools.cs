using System;
using System.IO;
using System.Linq;
using HP1.Core;

namespace HP1.UEScript;

// One instance per game. The window owns the menu between jobs, and only
// BeforeTick invokes script or queues travel, on the game's own tick thread.
public sealed class CollectionTools
{
    public const int HideHud = 2, Debug = 4, Slow = 8, Fast = 16, God = 32, Mute = 64;
    public const int GameDebug = 128, Jump = 256, Sprint = 512, Steering = 1024;
    public readonly int Volume;
    public readonly string[] Maps;
    public int Options, Command;
    public string Notice, Diagnostics = "Starting";
    public HeroMode Hero { get; private set; }
    public bool Playing { get; private set; }
    public bool CanSave => controlled >= 1.0f && !stacked;
    readonly string directory;
    float controlled, untilReport;
    bool stacked;
    UEObject lastPawn, protectedController;
    bool wasGod;
    UEObject debugObject;
    bool originalDebug;

    // Scale the pawn's actual tuning, including changes made by scripts. Never
    // compound the boost when a second toggle changes or the next tick arrives.
    sealed class Modifier(string key, float multiplier)
    {
        UEObject owner;
        float original, applied;
        public void Set(UEObject target)
        {
            if (owner != null && owner != target)
            {
                if (!owner.Destroyed && UEValue.AsFloat(owner.GetProp(key)) == applied)
                    owner.Props[key] = original;
                owner = null;
            }
            if (target == null) return;
            float value = UEValue.AsFloat(target.GetProp(key));
            if (owner == target && value == applied) return;
            if (value <= 0) { owner = null; return; }
            owner = target;
            original = value;
            applied = value * multiplier;
            target.Props[key] = applied;
        }
    }
    readonly Modifier jump = new("JumpZ", 1.7f), run = new("GroundSpeed", 1.6f), steer = new("AirControl", 2f);
    void Movement(UEObject pawn)
    {
        jump.Set((Options & Jump) != 0 ? pawn : null);
        run.Set((Options & Sprint) != 0 ? pawn : null);
        steer.Set((Options & Steering) != 0 ? pawn : null);
    }

    void DebugMode(UEGameEngine game, UEInterpreter vm)
    {
        string property = Volume == 3 ? "bDebugEnabled" : "bDebugMode";
        UEObject target = null;
        if ((Options & GameDebug) != 0)
        {
            target = game?.Runtime.ViewportConsole;
            if (Volume == 3 && UEClassRegistry.Shared?.Find("KWVersion") is { } cls)
                target = vm.ClassDefaultsBag(cls);
        }
        if (target == debugObject) return;
        if (debugObject != null) debugObject.Props[property] = originalDebug;
        debugObject = target;
        if (target == null) return;
        originalDebug = UEInterpreter.ToBool(target.GetProp(property));
        target.Props[property] = true;
        Console.WriteLine($"[Collection] {target.Class?.Name}.{property}={target.GetProp(property)}");
    }

    public CollectionTools(UEGameEngine game) : this(UEGameProfile.Current.Game == UEEdition.Game.HP2 ? 2 : 1,
        game.GameRoot, game.Natives.GameSaveDir) { }
    public CollectionTools(UEHp3Game game) : this(3, game.Boot.Root, game.Map.Level.SaveDir) { }
    internal CollectionTools(int volume, string root, string saves)
    {
        Volume = volume;
        directory = saves;
        Maps = Directory.EnumerateFiles(Path.Combine(root, "Maps"))
            .Where(x => Path.GetExtension(x).Equals(".unr", StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileNameWithoutExtension)
            .Where(x => x.Length > 0 && x.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
                && x.ToLowerInvariant() is not ("entry" or "startup" or "hp_preamble" or "transition"))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    string Slot(int n) => UELevelRuntime.SaveBodyPath(directory, (Volume == 3 ? "Save" : "save") + n);
    public string Report()
    {
        string Label(int n)
        {
            var file = new FileInfo(Slot(n));
            return file.Exists && file.Length > 0 ? file.LastWriteTime.ToString("MMM d, yyyy · HH:mm") : "";
        }
        return string.Join("\n", new[] { Diagnostics, CanSave ? "ready" : "waiting", Label(71), Label(72), Label(73) }.Concat(Maps));
    }

    public float BeforeTick(UEGameEngine game, float dt)
    {
        var world = game.Runtime;
        world.BeforeCheckpoint ??= SuspendModifiers;
        var frame = world.LatestFrame;
        return Update(game, null, game.Interp, world.LocalPlayer, null,
            frame is { PlayerControl: true, PointerTracing: false }, world.LoadedMapPath, dt);
    }

    public float BeforeTick(UEHp3Game game, float dt)
    {
        var m = game.Map;
        m.Level.BeforeCheckpoint ??= SuspendModifiers;
        var pc = m.Viewport.GetProp("Actor") as UEObject;
        var pawn = pc?.GetProp("Pawn") as UEObject;
        return Update(null, game, m.Interp, pawn, pc,
            UE2Gui.ActiveController(m.Master) == null && pc?.CurrentStateName == "PlayerWalking"
            && !m.Name.Equals("HP_preamble", StringComparison.OrdinalIgnoreCase), m.Name, dt);
    }

    float Update(UEGameEngine game, UEHp3Game third, UEInterpreter vm, UEObject pawn, UEObject pc,
                 bool playing, string map, float dt)
    {
        Hero = vm.Hero;
        Playing = playing && pawn != null && !pawn.Destroyed;
        if (!Playing || lastPawn != pawn) controlled = 0;
        if (Playing) controlled += Math.Min(dt, 0.1f);
        lastPawn = pawn;
        stacked = third != null && UEValue.ToInt(third.Map.Info.GetProp("HubStackLevel")) != 0;
        if ((untilReport -= dt) <= 0 || Command != 0)
        {
            untilReport = 0.25f;
            Diagnostics = $"{Path.GetFileNameWithoutExtension(map)} · {(pc ?? pawn)?.CurrentStateName} · {pawn?.GetProp("Location")} · {GC.GetTotalMemory(false) >> 20} MiB managed";
        }
        // Apply protection to the active controller only. Restore the pre-cheat
        // value for the checkpoint writer and when changing characters.
        if ((Options & GameDebug) != 0 || debugObject != null) DebugMode(game, vm);
        if (protectedController != pc || (Options & God) == 0) RestoreGod();
        int action = Command;
        Command = 0;
        if (action != 0)
        {
            try
            {
                if (action >= 100 && action - 100 < Maps.Length)
                {
                    string name = Maps[action - 100];
                    if (third != null) third.Map.ConsoleExec("open " + name);
                    else game.Runtime.RequestOpen(vm, name + ".unr");
                    Notice = "Opening " + name;
                }
                else if (action is >= 21 and <= 23)
                {
                    int slot = 50 + action;
                    if (!File.Exists(Slot(slot))) throw new IOException("Empty state");
                    if (third != null)
                    {
                        if (Directory.GetFiles(directory, "Game*.usa").Length != 0) throw new InvalidDataException("Hub travel");
                        UEHp3Save.MapOf(File.ReadAllBytes(Slot(slot)));
                        third.Map.ConsoleExec("open ?load=" + slot);
                    }
                    else if (Volume == 2) game.LoadGameAtInit(slot);
                    else game.Runtime.RequestOpen(vm, $"save{slot}.usa");
                    Notice = $"Loading state {slot - 70}";
                }
                else if (!CanSave) Notice = "Wait for player control and try again.";
                else if (action is >= 11 and <= 13)
                {
                    WriteState(game, third, 60 + action);
                    Notice = $"Saved state {action - 10}";
                }
                else
                {
                    var (name, amount, label) = (Volume, action) switch
                    {
                        (_, 2) => ("AddHealth", 100, "Health restored"),
                        (1, 3) => ("AddBeans", 25, "Added 25 beans"),
                        (2, 3) => ("AddJellyBeansPoints", 25, "Added 25 beans"),
                        (2, 4) => ("AddPotionsPoints", 2, "Added 2 potions"),
                        _ => throw new InvalidOperationException("Unavailable cheat")
                    };
                    var fn = vm.FindGlobalFunction(pawn, name) ?? throw new InvalidOperationException(name);
                    vm.Invoke(pawn, fn, amount);
                    Notice = label;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Console.Error.WriteLine($"[Collection] action {action} failed: {ex}");
                Notice = "Action unavailable here. Try again during normal play.";
            }
        }
        Movement(Playing ? pawn : null);
        if (pc != null && (Options & God) != 0 && Playing)
        {
            if (protectedController == null) wasGod = UEInterpreter.ToBool(pc.GetProp("bGodMode"));
            protectedController = pc;
            pc.Props["bGodMode"] = true;
        }
        return (Options & Slow) != 0 ? dt * 0.5f : (Options & Fast) != 0 ? dt * 1.5f : dt;
    }

    void SuspendModifiers()
    {
        Movement(null);
        RestoreGod();
    }

    void RestoreGod()
    {
        if (protectedController == null) return;
        protectedController.Props["bGodMode"] = wasGod;
        protectedController = null;
    }

    // Reserve 71–73, below HP1's death save (99), outside the normal slots.
    // HP2's save command also rewrites the slot thumbnail and persistent cache.
    // Use the serializer directly and leave those files alone.
    void WriteState(UEGameEngine game, UEHp3Game third, int slot)
    {
        Directory.CreateDirectory(directory);
        string path = Slot(slot);
        string temp = path + ".tmp";
        try
        {
            if (third == null) File.WriteAllBytes(temp, game.Runtime.SaveGame(game.Interp, game.Natives.ActiveMods));
            else
            {
                var level = third.Map.Level;
                string original = level.SaveDir;
                string stage = Path.Combine(directory, ".collection");
                temp = Path.Combine(stage, Path.GetFileName(path));
                try
                {
                    level.SaveDir = stage;
                    level.SaveGame(slot);
                }
                finally
                {
                    level.SaveDir = original;
                    level.Info.Props["LevelAction"] = (byte)0;
                }
            }
            File.Move(temp, path, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
