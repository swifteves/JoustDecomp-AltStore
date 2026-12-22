using HP1.UEScript;
using HP1.UEScript.Render;

static partial class Campaign
{
    static void Hp3(string root, string scratch, string mode, Action<string> log)
    {
        bool load = mode.Contains("-save");
        if (load) File.Copy(Path.Combine(root, "Save0.hp1sav"), Path.Combine(scratch, "Save0.hp1sav"));
        if (mode.EndsWith("-classic"))
        {
            var model = Path.Combine(root, "ClassicHarry.bin");
            Check(File.Exists(model), "Missing classic model");
            Environment.SetEnvironmentVariable("POTTER_HP3_CLASSIC", model);
        }
        var app = UEHp3Game.Start(Path.Combine(root, "Retail3"), "HP_Preamble", line =>
        {
            if (line.StartsWith("travel:") || line.StartsWith("Server switch")) log(line);
        }, 1440, 988, saveDir: scratch);
        int loading = 0, frames = 0;
        void Validate(UE2FinishedFrame frame)
        {
            Check(frame.List != null, "Rejected frame " + frame.Name + " " + frame.Refused);
            frames++;
        }
        app.PresentLoading = frame => { Validate(frame); loading++; log(frame.Name); };
        var down = new HashSet<string>();
        var mouse = new Queue<UEInput.DIMouseData>();
        app.Map.BindInputDevice(down.Contains, mouse.TryDequeue);
        app.Map.BindGamepad((out UEInput.GamepadState s) => { s = default; return false; });
        void Step(int n)
        {
            for (int i = 0; i < n; i++)
            {
                app.FramesReleased(long.MaxValue);
                if (app.Tick(1f / 30) is { } frame) Validate(frame);
                app.Map.Audio?.Drain();
            }
        }
        void Key(string name, bool press)
        {
            if (press) down.Add(name); else down.Remove(name);
            app.Map.CauseInputEvent(UEInput.KeyIndex(name), press ? UEInput.InputAction.Press : UEInput.InputAction.Release, 0);
        }
        bool Page(string name) => app.Map.PadGraph().StartsWith("page=" + name + " ");
        void Tap(string page, float x, float y)
        {
            Check(Page(page), "Expected " + page + ", got " + app.Map.PadGraph());
            var region = UE2GuiRegion.Of(app.Map.Master, 1440, 988, UE2Gui.InterfaceScale(988));
            app.Map.MobileMenuCursor((x * region.Scale + region.OffsetX) / 1440, y * region.Scale / 988);
            mouse.Enqueue(new() { Ofs = 12, Data = 128 });
            Step(2);
            mouse.Enqueue(new() { Ofs = 12, Data = 0 });
            Step(15);
        }
        UEObject Controller() => app.Map.Viewport.GetProp("Actor") as UEObject;
        UEObject Pawn() => Controller()?.GetProp("Pawn") as UEObject;
        UEVector Position() => (UEVector)Pawn().GetProp("Location");
        Step(330);
        Tap("HPPageFrontend", load ? 148 : 136, load ? 308 : 276);
        Tap(load ? "HPPageLoadGame" : "HPPageNewGame", 138, load ? 165 : 177);
        string first = load ? "HP3_Ch3Glacius" : "HP3_Adv1Express";
        Check(app.Map.Name == first && loading > 0, "Menu travel failed: " + app.Map.Name);
        Check(Pawn() == null, "Expected a cinematic before possession");
        log("Watching " + first);
        for (int i = 0; i < 150 && Pawn() == null; i++) Step(30);
        Check(Pawn() != null && app.Map.Name == first, "No pawn after cinematic");
        log($"Possessed {Pawn().GetProp("Name")} tick {app.Ticks}");
        Step(45);
        app.Map.MobileViewport(1440, 978);
        var start = Position();
        Key("W", true);
        Step(5);
        if (load)
        {
            var floor = Position();
            mouse.Enqueue(new() { Ofs = 13, Data = 128 });
            Step(6);
            Check(Position().z > floor.z + 10, "Jump failed");
            mouse.Enqueue(new() { Ofs = 13, Data = 0 });
            log("Jump accepted");
        }
        Step(42);
        Key("W", false);
        Step(5);
        Check((Position() - start).magnitude > 100, "Movement failed");
        log($"Moved {start} to {Position()}");
        var before = Controller().GetProp("Rotation");
        mouse.Enqueue(new() { Ofs = 0, Data = 100 });
        Step(6);
        Check(!Equals(before, Controller().GetProp("Rotation")), "Look failed");
        Key("Escape", true);
        Step(1);
        Key("Escape", false);
        Step(5);
        Check(Page("Tab_Stats"), "Menu failed " + app.Map.PadGraph());
        log("Camera and pause OK");
        Key("Escape", true);
        Step(1);
        Key("Escape", false);
        Step(15);
        Check(Page("none"), "Resume failed " + app.Map.PadGraph());

        if (!load)
        {
            // Invoke the actual exit cinematic without playing through the
            // train puzzles. Its ChangeLevel command must perform the travel.
            var exit = app.Map.Level.Actors.Single(a => a != null && !a.Destroyed &&
                string.Equals(a.GetProp("Tag")?.ToString(), "Cut_0180ADV1DemExit", StringComparison.OrdinalIgnoreCase));
            log(app.Map.CheckTrigger(exit.GetProp("Name").ToString()));
            for (int i = 0; i < 120 && app.Map.Name == first; ++i) Step(30);
            Check(app.Map.Name.Equals("HP3_GroundsDADA", StringComparison.OrdinalIgnoreCase),
                "Express exit failed on " + app.Map.Name);
            Step(90);
        }

        // Exercise the transition code in one process. OPEN deliberately skips
        // quest prerequisites, so these probes only assert loading and frames.
        string[] maps = load
            ? ["HP3_Ch3GlaciusB", "HP3_InsideHub", "HP3_GroundsHub", "HP3_Ch3Glacius"]
            : ["HP3_Ch1CarpeRetractum", "HP3_Ch1CarpeRetractumB",
               "HP3_InsideHub", "HP3_Ch2Draconifors", "HP3_Ch2DraconiforsB", "HP3_InsideHub",
               "HP3_Ch3Glacius", "HP3_Ch3GlaciusB", "HP3_InsideHub", "HP3_Adv1Express"];
        var retired = new List<WeakReference>();
        foreach (var next in maps)
        {
            retired.Add(new WeakReference(app.Map));
            int last = loading, count = frames;
            log($"OPEN probe {app.Map.Name} to {next}");
            app.Map.ConsoleExec("open " + next);
            Step(90);
            Check(string.Equals(app.Map.Name, next, StringComparison.OrdinalIgnoreCase) &&
                frames > count + 30 && loading > last, $"Travel to {next} failed, got {app.Map.Name}");
        }
        log($"Validated {loading} loading frames and {frames - loading} scene frames");
        // Collect only after the entire sequence, never between loads.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        int retained = retired.Count(r => r.IsAlive);
        log($"Retained {retained} of {retired.Count} previous maps after GC");
        Check(retained < retired.Count - 1, "Most retired maps are still referenced");
    }
}
