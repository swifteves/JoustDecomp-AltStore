using HP1.Core;
using HP1.UEScript;

static partial class Campaign
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Run(string root, string scratch, string mode, Action<string> log)
    {
        log("Starting " + mode);
        if (mode == "hp2-setup")
        {
            string saves = Path.Combine(scratch, "HP2Data", "Save");
            Directory.CreateDirectory(saves);
            string marker = Path.Combine(saves, "checkpoint");
            File.WriteAllText(marker, "keep");
            Check(SourceGames.Perform(2, scratch, root) == 2, "Setup import");
            Check(SourceGames.Perform(0, scratch, "") == 2, "Setup recheck");
            Check(File.ReadAllText(marker) == "keep", "Changed save");
            Check(!Directory.EnumerateFiles(scratch, "*.exe", SearchOption.AllDirectories).Any(), "Windows executable");
            log("HP2 setup verified and save preserved");
            return;
        }
        if (mode == "hp2")
        {
            Hp2(root, scratch, log);
            return;
        }
        if (mode is "hp3" or "hp3-classic" or "hp3-save" or "hp3-save-classic")
        {
            Hp3(root, scratch, mode, log);
            return;
        }
        Check(mode == "hp1", "Unknown scenario");
        UEClassRegistry.LoadBundledSpriteKeys(Path.Combine(root, "HP1.spritekeys"));
        var finished = new HashSet<string>();
        UETrace.Playthrough = line =>
        {
            const string marker = "CutScene finish:Lev_Tut1.";
            int offset = line.IndexOf(marker, StringComparison.Ordinal);
            if (offset >= 0) finished.Add(line[(offset + marker.Length)..].Split('\'')[0]);
            if (line.Contains("CutScene ")) log(line);
        };
        var game = UEGameEngine.Boot(Path.Combine(root, "Retail"), "Startup",
            selectHardwareRenderDevice: true, saveDir: scratch);
        var w = game.Runtime;
        w.Input.MobileControls = true;
        int tick = 0;
        void Step(int n)
        {
            game.Tick(n, 1f / 30);
            tick += n;
        }
        string Map() => Path.GetFileNameWithoutExtension(w.LoadedMapPath);
        bool On(string name) => string.Equals(Map(), name, StringComparison.OrdinalIgnoreCase);
        void Click(string caption)
        {
            var action = game.MenuClickProbe(caption);
            Check(!action.StartsWith("NO SUCH"), action);
            log(caption + " via " + action);
        }
        Step(360);
        Click("Start Game");
        Step(60);
        Click("New Game");
        Step(60);
        var book = w.ViewportConsole.GetProp("menuBook") as UEObject;
        Check((book?.GetProp("curPage") as UEObject)?.Class?.Name == "FEStoryBookPage", "Missing storybook");
        log("Storybook active");
        for (int i = 0; i < 60 && On("Startup"); ++i)
        {
            Step(90);
            if (i % 10 == 9) log($"Storybook +{(i+1)*3}s, map {Map()}");
        }
        Check(On("Lev_Tut1"), "Storybook did not reach the castle");
        log("Storybook reached " + Map());
        Step(2080);
        Check(finished.Contains("CutScene4") && w.LatestFrame.PlayerControl, "No control after fly-through");
        var player = w.LocalPlayer;
        UEVector Position() => UEInterpreter.AsVector3(player.GetProp("Location"));
        void Move()
        {
            var start = Position();
            w.Input.InputEvent(game.Interp, w.ViewportConsole, player, "Up", UEInput.InputAction.Press, 0);
            Step(12);
            w.Input.InputEvent(game.Interp, w.ViewportConsole, player, "Up", UEInput.InputAction.Release, 0);
            Step(8);
            Check((Position() - start).magnitude > 10, "Movement failed");
            log($"{Map()} moved {start} to {Position()}");
        }
        Move();
        void Approach(UEVector from, UEVector to, int ticks)
        {
            Check(w.FarMove(game.Interp, player, from, false, false), "Approach blocked");
            w.MoveActor(game.Interp, player, to - Position(), UEInterpreter.AsRotator(player.GetProp("Rotation")),
                false, false, false, false);
            Step(ticks);
        }
        Approach(new(-604, -1680, -86), new(-598, -1739, -86), 500);
        Approach(new(-413, -1924, -36), new(-194, -1956, -36), 260);
        Approach(new(74, -2015, -36), new(169, -2023, -36), 600);
        Check(finished.Contains("CutScene2") && w.LatestFrame.PlayerControl, "Tutorial did not return control");
        var savePosition = Position();
        log("SaveGame 2 " + game.ConsoleProbe("SaveGame 2"));
        Step(5);
        foreach (var next in new[] {
            "Lev_Tut1b", "Lev_Tut2", "Lev_Tut3", "Lev_Tut3b", "Lev2_HogFront",
            "Lev2_Inc_A", "Lev2_Inc_B", "Lev2_HogFront_2", "Lev2_RemChase", "Lev2_HogFront_3",
            "Lev2_Fire2", "Lev2_Fire1", "Lev2_Quid1", "Lev3_Intro", "Lev3_Lumos",
            "Lev3_PreDungeon", "Lev3_Dungeon", "Lev3_DungeonB", "Lev3_PreTroll", "Lev3_Troll",
            "Lev3_Quid2", "Lev4_Sneak", "Lev4_Sneak2", "Lev5_Fluffy", "Lev5_Snare",
            "Lev5_FlyKeys", "Lev5_Chess", "Lev5_Final" })
        {
            log($"ServerTravel probe {Map()} to {next}");
            game.SetTravelProbe(tick + 1, next);
            Step(90);
            Check(On(next), $"Expected {next}, got {Map()}");
            // Incendio gives control to the spell tracing UI. The broom and
            // Fire Seed introductions run longer than a minute.
            bool Ready() => w.LatestFrame.PlayerControl ||
                (On("Lev2_Inc_A") && w.LocalPlayer?.CurrentStateName == "SpellLearning");
            for (int i = 0; i < 90 && !Ready() && On(next); ++i) Step(60);
            log($"{Map()} player={w.LocalPlayer?.CurrentStateName} control={w.LatestFrame.PlayerControl}");
            Check(On(next) && w.LocalPlayer != null && Ready(), $"No handoff on {next}");
        }
        log("Reload " + game.ConsoleProbe("open save2.usa"));
        Step(90);
        player = w.LocalPlayer;
        Check(On("Lev_Tut1") && w.LatestFrame.PlayerControl && (Position() - savePosition).magnitude < 5,
            $"Reload failed on {Map()} at {Position()}, expected {savePosition}");
        Move();
    }
}
