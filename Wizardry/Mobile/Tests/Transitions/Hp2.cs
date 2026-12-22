using HP1.Core;
using HP1.UEScript;

static partial class Campaign
{
    static void Hp2(string root, string scratch, Action<string> log)
    {
        string install = Path.Combine(root, "Retail2");
        Check(!File.Exists(Path.Combine(install, "System", "Engine.dll")), "PC code in bundle");
        Check(UEEdition.Of(install).Data == UEEdition.DataSet.HP2_EN, "HP2 English edition not detected");
        UEClassRegistry.LoadBundledSpriteKeys(Path.Combine(root, "HP2.spritekeys"));
        var game = UEGameEngine.Boot(install, "PrivetDr", selectHardwareRenderDevice: true, saveDir: scratch, saveSlot: 2);
        var w = game.Runtime;
        w.Input.MobileControls = true;
        string Map() => Path.GetFileNameWithoutExtension(w.LoadedMapPath);
        void Step(int ticks)
        {
            w.FrameProducer.SetScreen(1878, 1306);
            game.Tick(ticks, 1f / 30);
        }
        void Key(string key, bool press) => w.Input.InputEvent(game.Interp, w.ViewportConsole, w.LocalPlayer, key,
            press ? UEInput.InputAction.Press : UEInput.InputAction.Release, 0);
        UEVector Position() => UEInterpreter.AsVector3(w.LocalPlayer.GetProp("Location"));
        foreach (var map in new[] { "PrivetDr", "FlyingFordCutScene", "Adv1Willow" })
        {
            for (int i = 0; i < 240; ++i)
            {
                Step(30);
                if (Map().Equals(map, StringComparison.OrdinalIgnoreCase) && !w.LatestFrame.PlayerControl) break;
            }
            Check(Map().Equals(map, StringComparison.OrdinalIgnoreCase) && !w.LatestFrame.PlayerControl,
                $"Expected {map} cutscene, got {Map()}");
            log("Cutscene " + Map());
        }
        // The camera briefly hands back to Harry between the arrival and
        // WhompCrash. Wait for uninterrupted play before saving.
        int walking = 0;
        for (int i = 0; i < 150 && walking < 6; ++i)
        {
            Step(30);
            walking = w.LatestFrame.PlayerControl && w.LocalPlayer.CurrentStateName == "PlayerWalking" ? walking + 1 : 0;
        }
        Check(walking == 6, "Willow did not return control");
        log("Willow returned control");
        var position = Position();
        game.ConsoleProbe("SaveGame 0");
        Step(6);
        Check(new FileInfo(Path.Combine(scratch, "Slot2", "save0.hp1sav")).Length > 0, "No slot 2 checkpoint");
        Check(!Directory.Exists(Path.Combine(scratch, "Slot1")), "Slot 1 modified");
        foreach (var key in new[] { "F13", "F14", "Up" })
        {
            var from = Position();
            Key(key, true);
            Step(10);
            Key(key, false);
            Step(6);
            log($"{key} moved {from} to {Position()}");
            Check((Position() - from).magnitude > 5, key + " did not move Harry");
        }
        game.LoadGameAtInit(0);
        Step(90);
        log($"Continue loaded {Map()} at {Position()}, saved at {position}");
        Check(w.LatestFrame.PlayerControl && (Position() - position).magnitude < 5, "Continue did not restore the checkpoint");
        Key("Escape", true);
        Step(2);
        Key("Escape", false);
        Step(15);
        Check(!w.LatestFrame.PlayerControl, "Pause menu did not open");
        log("Pause menu opened");
    }
}
