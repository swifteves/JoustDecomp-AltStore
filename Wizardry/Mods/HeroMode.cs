using System;
using System.IO;
using HP1.Core;

namespace HP1.UEScript;

// The numeric values also occupy bits 12–13 of the iOS settings snapshot.
public enum Difficulty { Normal = 0, Hero = 1, Auror = 2 }

// Save selection is owned by three different front ends. Keep difficulty
// outside retail serialization so it also applies to existing checkpoints.
public sealed partial class HeroMode
{
    public int Slot { get; private set; }
    const int LevelSelectSlot = 10;
    public bool LevelSelect => year == 1 && Slot == LevelSelectSlot;
    public Difficulty Mode { get; private set; }
    public bool Enabled => Mode != Difficulty.Normal;
    bool Auror => Mode == Difficulty.Auror;
    float Healing => Auror ? 0.6f : 0.8f;
    string flag;
    int year;

    internal void Select(UEGameEngine game)
    {
        if (UEGameProfile.Current.Game == UEEdition.Game.HP2)
        {
            int slot = game.Natives.SaveSlot ?? 0;
            if (Slot != slot) Bind(2, slot, Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(game.Natives.GameSaveDir)));
            return;
        }
        var book = game.Runtime.ViewportConsole?.GetProp("menuBook") as UEObject;
        var picker = book?.GetProp("SlotPage") as UEObject;
        // FELevSelectPage uses zero-based slot 9, outside the six story files.
        int raw = picker == null ? -1 : UEValue.ToInt(picker.GetProp("nSelectedSlot"));
        int selected = raw is >= 0 and <= 5 or 9 ? raw + 1 : 0;
        if (Slot != selected) Bind(1, selected, game.Natives.GameSaveDir);
    }

    internal void Select(UEHp3Map map)
    {
        var gui = map.Viewport.GetProp("GUIController") as UEObject;
        int selected = gui == null || map.Name.Equals("HP_Preamble", StringComparison.OrdinalIgnoreCase)
            ? 0 : UEValue.ToInt(gui.GetProp("CurUserID")) + 1;
        if (Slot != selected) Bind(3, selected, map.Level.SaveDir);
    }

    void Bind(int volume, int slot, string directory)
    {
        year = volume;
        bool valid = slot is >= 1 and <= 6 || (volume == 1 && slot == LevelSelectSlot);
        Slot = valid && !string.IsNullOrEmpty(directory) ? slot : 0;
        flag = Slot == 0 ? null : Path.Combine(directory, LevelSelect ? "LevelSelect.difficulty" : $"Hero-{Slot}.on");
        Mode = Difficulty.Normal;
        if (flag == null) return;
        try
        {
            if (LevelSelect && File.Exists(flag))
            {
                Mode = File.ReadAllText(flag) switch
                {
                    "auror" => Difficulty.Auror, "hero" => Difficulty.Hero, _ => Difficulty.Normal
                };
                return;
            }
            // Wizardry, not original. Snapshot the old shared setting once, before
            // either File 1 or Level Select can be edited on an upgraded install.
            var file = new FileInfo(LevelSelect ? Path.Combine(directory, "Hero-1.on") : flag);
            if (file.Exists)
                Mode = file.Length == 5 && File.ReadAllText(file.FullName) == "auror" ? Difficulty.Auror : Difficulty.Hero;
            if (volume == 1 && (Slot == 1 || LevelSelect))
            {
                string path = Path.Combine(directory, "LevelSelect.difficulty");
                if (!File.Exists(path)) WriteMarker(path, Mode.ToString().ToLowerInvariant());
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Couldn’t read difficulty for file {Slot}: {e.Message}");
        }
    }

    public void Set(Difficulty mode)
    {
        if (mode == Mode || flag == null) return;
        if (mode is < Difficulty.Normal or > Difficulty.Auror) throw new ArgumentOutOfRangeException(nameof(mode));
        if (LevelSelect) WriteMarker(flag, mode.ToString().ToLowerInvariant());
        else if (mode == Difficulty.Normal) File.Delete(flag);
        else WriteMarker(flag, mode == Difficulty.Auror ? "auror" : "");
        Mode = mode;
    }

    static void WriteMarker(string path, string value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        try
        {
            File.WriteAllText(temp, value);
            File.Move(temp, path, overwrite: true);
        }
        finally { File.Delete(temp); }
    }

    // Adjust only script reads of the original tuning. Never write scaled
    // ranges, health thresholds, or healing amounts into actors or saves.
    internal object Read(UEInterpreter vm, UEFrame frame, string key, object value)
    {
        var actor = frame.Context;
        if (!Enabled || actor == null || value == null) return value;
        switch (key)
        {
            case "Speed" when year == 1 && actor.Class?.Name.ToString() == "spellpeevesthrow":
                if (value is float speed && actor.GetProp("Instigator") is UEObject caster &&
                    IsCastlePeeves(caster))
                    return speed * (Auror ? 1.25f : 1.125f);
                break;
            case "Speed" when year == 2 && actor.Class?.Name.ToString() == "spellEcto":
                if (value is float ecto && actor.GetProp("Instigator") is UEObject source &&
                    source.Class?.Name.ToString() == "Peeves") return ecto * (Auror ? Faster.Auror : Faster.Hero);
                break;
            case "IsMoving" when year == 1 && frame.Object?.Class?.Name.ToString() == "SneakFilch":
                // Only Filch gets the high-refresh fallback. Leave the shared cloak flag alone.
                if (actor.CurrentStateName == "PlayerWalking" && !UEInterpreter.ToBool(value)
                    && actor.Class?.Name.ToString() == "InvisibleHarry")
                {
                    var velocity = UEInterpreter.AsVector3(actor.GetProp("Velocity"));
                    float threshold = 60 * UEValue.AsFloat(actor.GetProp("FlagMovementRadius"));
                    return velocity.x * velocity.x + velocity.y * velocity.y > threshold * threshold;
                }
                return value;
            case "fOnStoneDistance" or "fOnWoodDistance" or "fOnCarpetDistance" when year == 1:
                if (actor.Class?.Name.ToString() == "SneakFilch" && value is float radius)
                    return FilchHearing(vm, actor, radius, key == "fOnCarpetDistance");
                break;
            case "iNumHitsToBeat" when year == 1:
                if (actor.Class?.Name.ToString() == "BossRailMove" && value is int hits && hits == 3)
                    return Auror ? 7 : 5;
                break;
            case "nPickupIncrement" when year == 2:
                if (actor.Class?.Name.ToString() == "ChocolateFrog" && value is int heal && heal > 1)
                    return (int)Math.Round(heal * Healing);
                break;
            case "HealthToAddToCompanions" when year == 3:
                if (actor.Class?.Name.ToString() == "ChocolateFrog" && value is float amount && amount > 0)
                    return amount * Healing;
                break;
        }
        return CombatValue(actor, key, value);
    }

    internal static object Hit(UEInterpreter vm, UEObject self, object[] args, Func<object> original)
    {
        // Only the final HP1 baseHarry function, HP2 harry, or HP3 hero.
        // Tiny recurring ticks and lethal/scripted hits keep their values.
        if (!vm.Hero.Enabled || args.Length == 0 || args[0] is not int damage || damage is < 4 or >= 100)
            return original();
        if (vm.Hero.year == 3 && !UEInterpreter.ToBool(self.GetProp("bIsMainPlayer"))) return original();
        if (args.Length >= 5 && args[4]?.ToString()?.ToLowerInvariant() is "pit" or "zonepain" or "crushed" or "rolledover" or "falling")
            return original();
        // Keep heavy strikes at Hero strength if the extra Auror damage
        // would take a previously survivable hit to 100.
        int extra = vm.Hero.Auror && damage < 90
            ? Math.Min(10, (damage + 1) / 2)
            : Math.Min(5, (damage + 2) / 4);
        if (vm.Hero.year == 2 && UEValue.ToInt(self.GetProp("Difficulty")) >= 2) extra /= 2;
        args[0] = Math.Min(99, damage + extra);
        try { return original(); }
        finally { args[0] = damage; }
    }

    internal static object Frog(UEInterpreter vm, UEObject self, object[] args, Func<object> original)
    {
        // HP1 ChocolateFrog.PickingUp calls baseHarry.AddHealth(10).
        if (!vm.Hero.Enabled || args.Length == 0 || args[0] is not 10) return original();
        args[0] = vm.Hero.Auror ? 6 : 8;
        try { return original(); }
        finally { args[0] = 10; }
    }

    internal static object Duel(UEInterpreter vm, UEObject self, object[] args, Func<object> original)
    {
        object delta = original();
        // The duellist computes both sides' damage. Only reduce damage to
        // the opponent, keeping weak hits and misses intact.
        if (vm.Hero.Enabled && delta is int loss && loss >= 5 && args.Length > 0 && !UEInterpreter.ToBool(args[0]))
            return loss - Math.Max(1, (int)Math.Round(loss * (vm.Hero.Auror ? 0.25 : 0.15)));
        return delta;
    }
}

public partial class UEInterpreter
{
    public readonly HeroMode Hero = new();
}
