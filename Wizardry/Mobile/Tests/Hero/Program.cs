// Run each volume in a fresh host. No save from the collection is opened.
using HP1.Core;
using HP1.UEScript;

static void Check(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}
int year = int.Parse(args[0]);
string? scenario = args.ElementAtOrDefault(1);
var scratch = Directory.CreateTempSubdirectory("potter-hero-");
try
{
    int file = year == 2 ? 2 : 1;
    var flag = Path.Combine(scratch.FullName, $"Hero-{file}.on");
    File.WriteAllText(flag, "");
    var root = Path.GetFullPath(year == 1 ? "game" : "game" + year);
    var game = year == 3 ? null : UEGameEngine.Boot(root, scenario ?? (year == 1 ? "Lev_Tut3b" : "Adv1Willow"),
        selectHardwareRenderDevice: true, saveDir: scratch.FullName, saveSlot: year == 2 ? 2 : null);
    var app = year == 3 ? UEHp3Game.Start(root, scenario ?? "HP3_Adv1Express", _ => {}, 960, 640, saveDir: scratch.FullName) : null;
    void Step(int n)
    {
        if (game != null)
        {
            game.Runtime.FrameProducer.SetScreen(960,640);
            game.Tick(n, 1f/30);
        }
        else for (int i=0; i<n; ++i)
        {
            app!.FramesReleased(long.MaxValue);
            app.Tick(1f/30);
            app.Map.Audio?.Drain();
        }
    }
    UEObject Player() => game?.Runtime.LocalPlayer ??
        ((app!.Map.Viewport.GetProp("Actor") as UEObject)?.GetProp("Pawn") as UEObject)!;
    Step(5);
    if (year == 1)
    {
        var book = (UEObject)game!.Runtime.ViewportConsole.GetProp("menuBook");
        var page = (UEObject)book.GetProp("SlotPage");
        page.Props["nSelectedSlot"] = 1;
        Step(1);
        Check(!game.Interp.Hero.Enabled, "Hero leaked to file 2");
        page.Props["nSelectedSlot"] = 0;
    }
    if (year == 2 && scenario == null) Step(2150);
    if (year == 3) for (int i=0; i<150 && Player()==null; ++i) Step(30);
    Step(year == 1 || scenario != null ? 3 : 45);
    var vm = game?.Interp ?? app!.Map.Interp;
    var hero = vm.Hero;
    Check(hero.Mode == Difficulty.Hero && hero.Slot == file, "Wrong file on boot");
    var player = Player();
    object Call(UEObject target, string fn, params object[] values) =>
        vm.Invoke(target, vm.FindGlobalFunction(target, fn), values);
    var modes = new[] { Difficulty.Normal, Difficulty.Hero, Difficulty.Auror };
    UEObject Actor(string name) => (game != null ? game.Runtime.Actors.AsEnumerable() :
        app!.Map.Objects.Values.AsEnumerable()).First(x => x?.Class?.Name.ToString() == name);

    if (scenario == "HP3_Ch2DraconiforsB")
    {
        var map = app!.Map;
        var keys = new HashSet<string>();
        var mouse = new Queue<UEInput.DIMouseData>();
        UEInput.GamepadState pad = default;
        map.Level.Input.MobileControls = true;
        map.BindInputDevice(keys.Contains, mouse.TryDequeue);
        map.BindGamepad((out UEInput.GamepadState state) => { state = pad; return true; });
        void Key(string key, bool held)
        {
            if (held) keys.Add(key); else keys.Remove(key);
            map.CauseInputEvent(UEInput.KeyIndex(key), held ? UEInput.InputAction.Press : UEInput.InputAction.Release, 0);
        }
        var statue = Actor(args[2]);
        bool dragon = args[2] == "DraconisForsStatue";
        var cls = UEClassRegistry.Shared.Find("HGame", args[2].Replace("Statue", "Spell"));
        var spell = map.Level.SpawnActor(cls, UEInterpreter.AsVector3(statue.GetProp("Location")), default, player, player, true);
        Call(statue, "OnHandleSpell", spell, default(UEVector), player);
        Step(55);
        var creature = Player();
        Check(creature.Class.Name.ToString() == (dragon ? "AviforPawn" : "LapiforPawn"), "Creature possession failed");
        int Yaw() => UEInterpreter.AsRotator(creature.GetProp("Rotation")).Yaw;
        int Turn(bool right, bool physical)
        {
            string key = right ? "D" : "A";
            int before = Yaw();
            if (physical) pad.LeftX = right ? short.MaxValue : short.MinValue;
            else Key(key, true);
            Step(18);
            int delta = unchecked((short)(Yaw() - before));
            if (physical) pad.LeftX = 0;
            else Key(key, false);
            Console.WriteLine($"{args[2]} {(physical ? "pad" : "touch")} {key} turn {delta}");
            Step(30);
            return delta;
        }
        if (!dragon)
        {
            var pc = (UEObject)map.Viewport.GetProp("Actor");
            for (int i = 0; i < 130 && !UEInterpreter.ToBool(pc.GetProp("bTurnToAlternatePawnRot")); i++) Step(1);
            Check(UEInterpreter.ToBool(pc.GetProp("bTurnToAlternatePawnRot")), "Rabbit did not enter idle fidget");
        }
        Check(Turn(true, false) > 0 && Turn(false, false) < 0, "Touch stick failed to steer");
        // Exercise simultaneous movement and turning. The idle rabbit
        // otherwise picks a random fidget direction after three seconds.
        var start = UEInterpreter.AsVector3(creature.GetProp("Location"));
        Key("W", true);
        if (dragon) mouse.Enqueue(new() { Ofs = 0xd, Data = 128 });
        Step(8);
        var moving = UEInterpreter.AsVector3(creature.GetProp("Location"));
        Check(dragon ? moving.z > start.z : (moving - start).magnitude > 0, "Creature did not flap or hop");
        Check(Turn(true, true) > 0 && Turn(false, true) < 0, "Gamepad failed to steer");
        Key("W", false);
        if (dragon) mouse.Enqueue(new() { Ofs = 0xd, Data = 0 });
        Step(1);
        var end = UEInterpreter.AsVector3(creature.GetProp("Location"));
        Check((end - start).magnitude > 10, "No forward movement while steering");
        Check(!map.Level.Input.IsDown("D") && !map.Level.Input.IsDown("A"), "Stick did not release");
        Console.WriteLine($"PASS {args[2]} touch and controller turns");
    }
    else if (scenario == "HP3_InsideHub")
    {
        hero.Set(Difficulty.Auror);
        var foe = Actor("Peeves");
        int Attack()
        {
            vm.EnterState(foe, "stateAttack", "Begin");
            int ticks = 0;
            while (foe.CurrentStateName == "stateAttack" && ++ticks < 210) Step(1);
            Check(foe.CurrentStateName == "stateMove", "Peeves stuck in attack");
            return ticks;
        }
        int single = Attack();
        Check(single > 0 && Attack() == single && Math.Abs(Attack() - 2 * single) <= 2 && Attack() == single,
            "Expected single, single, double, single attacks");
        Console.WriteLine($"PASS HP3 Auror Peeves follow-up and return to movement ({single} ticks per attack)");
    }
    else if (scenario is "Lev_Tut3b" or "Lev3_Lumos")
    {
        var mode = Enum.Parse<Difficulty>(args[2]);
        hero.Set(mode);
        var foe = Actor("tut3Peeves");
        var wand = (UEObject)foe.GetProp("Weapon");
        var spell = new UEObject { Class = UEClassRegistry.Shared.Find("HPBase", "spellFlip"), Interp = vm };
        int tier = (int)mode;
        int hits = new[] { 4, 5, 7 }[tier];
        if (scenario == "Lev_Tut3b")
        {
            Call(wand, "forcespell", player);
            var shot = (UEObject)wand.GetProp("LastCastedSpell");
            var velocity = UEInterpreter.AsVector3(shot.GetProp("Velocity"));
            velocity.z -= 120; // Subtract the original upward impulse.
            Check(Math.Abs(velocity.magnitude - (400 + 50 * tier)) < 1, "Wrong Peeves launch speed");
            Check(UEValue.AsFloat(shot.GetProp("Speed")) == 400, "Stored projectile speed changed");
            Console.WriteLine($"PASS {mode} Peeves throw speed {velocity.magnitude}");
            var originalLife = player.GetProp("lifePotions");
            // Count complete windups even if a projectile hits scenery at spawn.
            for (int attack = 1; attack <= 6; attack++)
            {
                // The target stands still for six volleys. Keep this timing test independent of damage.
                player.Props["lifePotions"] = 10000f;
                vm.EnterState(foe, "throwing", "Begin");
                int windups = 0;
                bool winding = false;
                for (int t = 0; t < 150 && foe.CurrentStateName == "throwing"; t++)
                {
                    // These forced attacks omit the patrol route that normally turns Peeves toward Harry.
                    if (foe.StateFrame?.LatentState == LatentRunState.TurnTo)
                        foe.Props["Rotation"] = foe.GetProp("DesiredRotation");
                    Step(1);
                    bool next = foe.GetProp("AnimSequence")?.ToString() == "throwobject1";
                    if (!winding && next) windups++;
                    winding = next;
                }
                bool extra = mode == Difficulty.Hero && attack == 5 || mode == Difficulty.Auror && attack % 3 == 0;
                Check(foe.CurrentStateName == "patrol" && windups == (extra ? 2 : 1), $"Peeves attack {attack}, {windups} windups, {foe.CurrentStateName}, {player.CurrentStateName} hp={player.GetProp("lifePotions")} {foe.StateFrame?.LatentState} {foe.GetProp("AnimSequence")}");
            }
            player.Props["lifePotions"] = originalLife;
        }
        var dispatcher = game!.Runtime.Actors.First(x => x?.Class?.Name.ToString() == "Dispatcher"
            && x.GetProp("Tag")?.ToString() == foe.GetProp("Event")?.ToString());
        object Cast() => vm.Invoke(foe, vm.FindEventFunction(foe, "TakeSpellEffect"), spell);
        vm.EnterState(foe, "patrol", "Begin");
        Cast();
        Check(UEValue.AsFloat(Call(foe, "GetHealth")) == 1, "Patrol immunity lost");
        player.Props["underAttack"] = true;
        player.Props["BossTarget"] = foe;
        for (int i = 1; i <= hits; i++)
        {
            // Present an open attack window, then run the original hit animation and state logic.
            vm.EnterState(foe, "throwing", "Begin");
            Check(UEInterpreter.ToBool(Cast()), "Flipendo failed");
            float health = UEValue.AsFloat(Call(foe, "GetHealth"));
            Check(Math.Abs(health - (1f - (float)i / hits)) < 0.0001f, "Incorrect Peeves health bar");
            Step(30);
            Check((foe.CurrentStateName == "dieing") == (i == hits), "Wrong Peeves defeat timing");
        }
        Step(60);
        Check(!UEInterpreter.ToBool(player.GetProp("underAttack")) && player.GetProp("BossTarget") == null,
            "Peeves retained control after defeat");
        Check(dispatcher.CurrentStateName == "Dispatch", "Peeves victory event missing");
        Console.WriteLine($"PASS {scenario} {mode} Peeves {hits} hits and victory event");
    }
    else if (scenario is "Lev4_Sneak" or "Lev4_Sneak2")
    {
        var filch = Actor("SneakFilch");
        var world = game!.Runtime;
        var start = UEInterpreter.AsVector3(filch.GetProp("Location"));
        Check(player.Class.Name.ToString() == "InvisibleHarry", "Missing cloak player");
        vm.EnterState(player, "PlayerWalking", "Begin");
        Call(player, "PlayFootStep");
        var floor = (UEObject)player.GetProp("HitTexture");
        filch.Props["bSneakActive"] = true;
        void Listen(int distance, int material, int fps, bool chase, int speed = 200, bool blocked = false)
        {
            vm.EnterState(filch, "Idle", "Begin");
            var pos = start + new UEVector(blocked ? -distance : distance, 0, -9);
            Check(world.SingleLineCheck(vm, filch, null, start, pos, default, 6).Blocked == blocked, "Wrong test corridor");
            floor.Props["FootstepSound"] = (byte)material;
            player.Props["Location"] = pos;
            player.Props["LastLocation"] = pos - new UEVector((float)speed / fps, 0, 0);
            player.Props["Velocity"] = new UEVector(speed, 0, 0);
            Call(player, "OverrideTick", 1f / fps);
            Call(filch, "FindHarryTick", 1f / fps);
            Check(filch.CurrentStateName == (chase ? "RunLocation" : "Idle"),
                $"{scenario} {hero.Mode} floor={material} distance={distance} fps={fps} speed={speed} blocked={blocked} got {filch.CurrentStateName}");
        }
        foreach (var mode in modes)
        {
            hero.Set(mode);
            foreach (int material in new[] { 0, 2 })
            {
                Listen(180, material, 60, true);
                Listen(300, material, 60, mode != Difficulty.Normal);
                Listen(390, material, 60, mode == Difficulty.Auror);
                Listen(460, material, 60, false);
                Listen(300, material, 60, false, blocked: true);
                Listen(130, material, 60, false, speed: 0);
                Listen(170, material, 120, mode != Difficulty.Normal);
                Listen(300, material, 120, mode != Difficulty.Normal);
                Listen(300, material, 30, mode != Difficulty.Normal);
            }
            Listen(60, 1, 60, true);
            Listen(85, 1, 60, mode != Difficulty.Normal);
            Listen(130, 1, 60, mode != Difficulty.Normal);
            Listen(170, 1, 60, mode == Difficulty.Auror);
            Listen(200, 1, 60, false);
            Console.WriteLine($"PASS {scenario} {mode} Filch hearing, cover, carpet and 30/60/120 Hz");
        }
        hero.Set(Difficulty.Normal);
        Listen(200, 0, 60, false);
    }
    else if (scenario == "HP3_DementorBattle")
    {
        hero.Set(Difficulty.Auror);
        var manager = app!.Map.Objects.Values.First(x => x?.Class?.Name.ToString() == "DementorManager"
            && UEInterpreter.ToBool(x.GetProp("bLastWaveIsFinaleWave")));
        var waves = (IList<object>)manager.GetProp("WaveData");
        int[] counts = { 3, 5, 7 };
        Check(waves.Count == counts.Length, "Unexpected number of Dementor waves");
        for (int wave = 0; wave < waves.Count; ++wave)
        {
            if (wave == 0 && !UEInterpreter.ToBool(manager.GetProp("bStarted")))
                Call(manager, "Trigger", null!, null!);
            // Let the manager's timer start the next wave exactly once.
            for (int wait = 0; wait < 30 && UEValue.ToInt(manager.GetProp("CurrentWave")) < wave; ++wait) Step(10);
            Check(UEValue.ToInt(manager.GetProp("CurrentWave")) == wave, $"Expected wave {wave + 1}");
            Step(3);
            var foes = app.Map.Level.Actors.Where(x => x?.Class?.Name.ToString() == "DementorBoss"
                && ReferenceEquals(x.GetProp("dm"), manager) && x.CurrentStateName != "stateDie").ToList();
            Console.WriteLine($"Wave {wave + 1}/{waves.Count}, {foes.Count} Dementors");
            Check(foes.Count == counts[wave], "Missing Dementors");
            // Allow one second to aim between successful freezes.
            for (int i = 0; i < foes.Count; ++i)
            {
                if (i > 0) Step(30);
                Call(foes[i], "HandleFreezeSpell");
            }
            Step(80);
            Console.WriteLine($"wave={manager.GetProp("CurrentWave")} freeze={foes[0].GetProp("FreezeTimeLong")} after: " + string.Join(", ", foes.Select(foe=>foe.CurrentStateName)));
            var expected = wave == waves.Count - 1 ? "stateIdle_Finale" : "stateDie";
            Check(foes.All(foe => foe.CurrentStateName == expected), $"Wave {wave + 1} failed to end");
        }
        Check(manager.CurrentStateName == "StateInactive", "Dementor battle did not finish");
    }
    else if (scenario == "Lev5_Final")
    {
        var boss = Actor("BossQuirrel");
        hero.Set(Difficulty.Auror);
        boss.Props["bBattlePhaseOne"] = true;
        for (int i = 1; i <= 8; ++i)
        {
            vm.EnterState(boss, "stateHitByColumn", "Begin");
            Step(2);
            if (i == 4)
                for (int wait = 0; wait < 30 && UEInterpreter.ToBool(boss.GetProp("bBattlePhaseOne")); wait++) Step(10);
            Check(UEValue.ToInt(boss.GetProp("Health")) == 80 - 10*i, $"Quirrell hit {i}");
            if (i == 4) Check(!UEInterpreter.ToBool(boss.GetProp("bBattlePhaseOne")), "Column phase did not end");
        }
        Check(boss.CurrentStateName == "stateDead", "Quirrell defeat");
    }
    else if (scenario == "Adv12Chamber")
    {
        var boss = Actor("Basilisk");
        hero.Set(Difficulty.Auror);
        var shot = new UEObject { Class = UEClassRegistry.Shared.Find("spellSwordFire") };
        shot.LoadDefaults();
        shot.Props["Damage"] = shot.GetProp("fFullDamage");
        boss.Props["bIdleState"] = false;
        // Test the last hit of each phase, including the final hole requirement.
        boss.Props["Health"] = 1;
        Call(boss, "BasilHitBySpell", shot, default(UEVector));
        Check(UEInterpreter.ToBool(boss.GetProp("bDidFirstBattle")), "First Basilisk phase");
        boss.Props["bIdleState"] = false;
        boss.Props["Health"] = 1;
        var holes = (IList<object>)boss.GetProp("HoleMarker");
        boss.Props["aLastHole"] = holes[1];
        Call(boss, "BasilHitBySpell", shot, default(UEVector));
        Check(UEInterpreter.ToBool(boss.GetProp("bBasilFinishedForGood")), "Final Basilisk phase");
    }
    else if (scenario == "Grandstaircase_hub")
    {
        var foe = Actor("Peeves");
        hero.Set(Difficulty.Auror);
        for (int i=1; i<=7; ++i)
        {
            vm.EnterState(foe, "stateHitBySpell", "Begin");
            Step(i == 7 ? 100 : 3);
        }
        Check(UEInterpreter.ToBool(foe.GetProp("bGameOver")), "Peeves defeat");
    }
    else if (scenario == "Adv9Aragog")
    {
        var boss = Actor("Aragog");
        // Simulate clean hits on the exposed weak spot, using the game's own handler.
        object original = boss.GetProp("damageVulnerable");
        int last = 0;
        foreach (var mode in modes)
        {
            hero.Set(mode);
            boss.Props["Health"] = 100;
            int hits = 0;
            while (UEValue.ToInt(boss.GetProp("Health")) > 0 && hits < 15)
            {
                boss.Props["AnimSequence"] = "RearsUpLoop";
                Call(boss, "HandleSpellRictusempra", null!, default(UEVector));
                hits++;
                if (hits == 1) Console.WriteLine($"{mode}: base {original} ({original.GetType()}), first hit left {boss.GetProp("Health")}");
            }
            Console.WriteLine($"{mode}: {hits} hits, {boss.CurrentStateName}");
            Check(hits > last && hits == 7 + (int)mode && boss.CurrentStateName == "stateBeatAragog", "Aragog defeat state");
            Check(Equals(boss.GetProp("damageVulnerable"), original), "Aragog damage compounded");
            last = hits;
        }
    }
    else if (scenario == "Duel01")
    {
        var foe = Actor("Duellist");
        foe.Props["nMaxHealth"] = 100;
        foe.Props["Intellect"] = 1f;
        foreach (var mode in modes)
        {
            hero.Set(mode);
            int Loss(bool harry, float charge) => UEValue.ToInt(Call(foe, "DeltaHealth", harry, 0, charge));
            Check(Loss(false,1) == new[] { 12, 10, 9 }[(int)mode], "Duel resistance");
            Check(Loss(false,0) == 0 && Loss(true,1) == 25, "Duel miss or reflected damage");
        }
    }
    else if (year == 1)
    {
        var boss = Actor("BossRailMove");
        boss.Props["iNumHits"] = 1;
        player.Props["MaxLifePotions"] = 100;
        foreach (var mode in modes.Concat(modes.Reverse()))
        {
            hero.Set(mode);
            player.Props["LifePotions"] = 50;
            Call(player, "AddHealth", 10);
            Check(UEValue.ToInt(player.GetProp("LifePotions")) == 60 - 2*(int)mode, "HP1 frog");
            float health = UEValue.AsFloat(Call(boss, "GetHealth"));
            Check(Math.Abs(health - (1f - 1f/(3+2*(int)mode))) < 0.001f, "Malfoy");
            Check(UEValue.ToInt(boss.GetProp("iNumHitsToBeat")) == 3, "Changed stored boss threshold");
        }
        hero.Set(Difficulty.Auror);
        var page = (UEObject)((UEObject)game!.Runtime.ViewportConsole.GetProp("menuBook")).GetProp("SlotPage");
        page.Props["nSelectedSlot"] = 1;
        Step(1);
        Check(hero.Mode == Difficulty.Normal, "Auror leaked to second file");
        Call(page, "SetSelectedSlot", 9);
        Step(1);
        Check(hero.LevelSelect && hero.Slot == 10 && hero.Mode == Difficulty.Hero, "Level Select lost original Hero choice");
        var levelFlag = Path.Combine(scratch.FullName, "LevelSelect.difficulty");
        foreach (var mode in modes)
        {
            hero.Set(mode);
            Check(File.ReadAllText(levelFlag) == mode.ToString().ToLowerInvariant(), "Level Select marker");
            Check(File.ReadAllText(flag) == "auror", "Level Select changed File 1");
            for (int n = 2; n <= 6; n++)
                Check(!File.Exists(Path.Combine(scratch.FullName, $"Hero-{n}.on")), "Changed another file");
            Call(page, "SetSelectedSlot", 0);
            Step(1);
            Check(!hero.LevelSelect && hero.Mode == Difficulty.Auror, "File 1 difficulty changed");
            Call(page, "SetSelectedSlot", 9);
            Step(1);
            Check(hero.LevelSelect && hero.Mode == mode, "Level Select difficulty did not persist");
        }
        Console.WriteLine("PASS HP1 independent Level Select migration and Normal/Hero/Auror round trips");
        Check(UEValue.ToInt(page.GetProp("nSelectedSlot")) == 9, "Level Select checkpoint redirected");
        // Exercise the real throw, end-of-animation wait and lateral patrol.
        // Keep the target far enough away to avoid the scripted braking zone.
        var start = UEInterpreter.AsVector3(boss.GetProp("vClosestPointOnRail"));
        start.z = UEInterpreter.AsVector3(boss.GetProp("Location")).z;
        boss.Props["iNumHits"] = 0;
        var target = ((UEObject)boss.GetProp("RailEnd1")).GetProp("Location");
        void MeasurePatrol(Difficulty difficulty, int fps)
        {
            hero.Set(difficulty);
            int WaitForPatrol(string state)
            {
                vm.EnterState(boss, state, "Begin");
                int ticks = 0, release = 0, lastRelease = 0;
                while (boss.CurrentStateName != "PatrolForHarry" && ticks < 3 * fps)
                {
                    game.Tick(1, 1f / fps);
                    ticks++;
                    int count = UEValue.ToInt(boss.GetProp("ProjectileCount"));
                    if (release == 0 && count == 1) release = ticks;
                    if (lastRelease == 0 && count == 2) lastRelease = ticks;
                }
                Check(boss.CurrentStateName == "PatrolForHarry", "Draco failed to resume patrol");
                if (state == "throwing")
                {
                    Check(Math.Abs(release - 0.3f * fps) <= 2, "Cracker windup changed");
                    Check(lastRelease > release && UEValue.ToInt(boss.GetProp("ProjectileCount")) == 2, "Lost second cracker");
                    return ticks - lastRelease;
                }
                return ticks;
            }
            boss.Props["Location"] = start;
            boss.Props["ThrowNInARow"] = 1;
            boss.Props["ProjectileCount"] = 0;
            float recovery = (float)WaitForPatrol("throwing") / fps;
            float pause = (float)WaitForPatrol("ShortWait") / fps;
            boss.Props["vMoveTo"] = target;
            game.Tick(1, 1f / fps);
            float speed = (UEInterpreter.AsVector3(boss.GetProp("Location")) - start).magnitude * fps;
            Console.WriteLine($"HP1 Draco {difficulty} {fps} Hz, recovery {recovery:F2}s, pause {pause:F2}s, speed {speed:F1}");
            Check(UEValue.ToInt(boss.GetProp("iNumHits")) == 0, "Stray cracker interrupted the timing test");
            Check(Math.Abs(speed - new[] { 200, 224, 250 }[(int)difficulty]) < 1, "Wrong Draco patrol speed");
            Check(UEValue.AsFloat(boss.GetProp("MoveSpeed")) == 200, "Stored patrol speed changed");
            bool fast = difficulty == Difficulty.Auror;
            Check(Math.Abs(recovery - (fast ? 0.48f : 0.97f)) < 0.08f, "Wrong Draco volley timing");
            Check(Math.Abs(pause - (fast ? 0.55f : 1.1f)) < 0.08f, "Wrong Draco direction change");
        }
        foreach (var mode in modes) MeasurePatrol(mode, 30);
        MeasurePatrol(Difficulty.Auror, 60);
        MeasurePatrol(Difficulty.Auror, 120);
        Console.WriteLine("PASS HP1 Draco patrol, two-cracker volley and direction change");
        boss.Props["iNumHits"] = 0;
        for (int i=1; i<=7; i++)
        {
            Call(boss, "TakeDamage", 1, player, default(UEVector), default(UEVector), "");
            Step(120);
            Check(UEValue.ToInt(boss.GetProp("iNumHits")) == i, "Malfoy did not register hit");
            if (i < 7) Check(UEValue.AsFloat(Call(boss,"GetHealth")) > 0 && boss.CurrentStateName != "stateIdle", "Early victory");
        }
        Check(UEValue.AsFloat(Call(boss,"GetHealth")) == 0 && boss.CurrentStateName == "stateIdle", "Malfoy defeat state");
        Console.WriteLine("PASS HP1 Level Select, Auror, seven Malfoy hits and victory");
        Call(page, "SetSelectedSlot", 0);
        Step(1);
        Check(!hero.LevelSelect && hero.Mode == Difficulty.Auror, "Auror did not reload");
    }
    else
    {
        float Health() => year == 2 ? UEValue.AsFloat(Call(player,"GetHealthCount")) : UEValue.AsFloat(player.GetProp("Health"));
        float Hit(Difficulty mode)
        {
            hero.Set(mode);
            float hp = Health();
            Call(player, "TakeDamage", 10, null!, default(UEVector), default(UEVector), null!);
            float loss = hp - Health();
            Step(91);
            return loss;
        }
        var damage = modes.Select(Hit).ToArray();
        Console.WriteLine("Damage " + string.Join(", ", damage));
        Check(damage[0] > 0 && damage[0] < damage[1] && damage[1] < damage[2] && damage[2] <= damage[0]+10, "Damage gradient");
        if (year == 3)
        {
            var book = Actor("MonsterBook");
            book.Props["Health"] = 100f;
            float Speed(Difficulty mode)
            {
                hero.Set(mode);
                return UEValue.AsFloat(Call(book, "GetPageGroundSpeed"));
            }
            var speeds = modes.Select(Speed).ToArray();
            Check(speeds[0] < speeds[1] && speeds[1] < speeds[2], "Page speed gradient");
            for (int i=1; i<=13; ++i) Call(book,"PageDestroyed",true,false);
            Check(UEValue.AsFloat(book.GetProp("Health")) == 0, "Monster Book defeat");
        }
    }
    hero.Set(Difficulty.Auror);
    Check(File.ReadAllText(flag) == "auror", "Auror marker");
    hero.Set(Difficulty.Hero);
    Check(new FileInfo(flag).Length == 0, "Hero marker");
    hero.Set(Difficulty.Normal);
    Check(!File.Exists(flag), "Slot flag survived switch off");
    Console.WriteLine($"PASS Normal/Hero/Auror HP{year} {scenario}");
}
finally { scratch.Delete(true); }
