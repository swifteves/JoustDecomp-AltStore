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

    if (scenario == "HP3_DementorBattle")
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
            Check(Math.Abs(health - (1f - 1f/(3+(int)mode))) < 0.001f, "Malfoy");
            Check(UEValue.ToInt(boss.GetProp("iNumHitsToBeat")) == 3, "Changed stored boss threshold");
        }
        hero.Set(Difficulty.Auror);
        var page = (UEObject)((UEObject)game!.Runtime.ViewportConsole.GetProp("menuBook")).GetProp("SlotPage");
        page.Props["nSelectedSlot"] = 1;
        Step(1);
        Check(hero.Mode == Difficulty.Normal, "Auror leaked to second file");
        page.Props["nSelectedSlot"] = 0;
        Step(1);
        Check(hero.Mode == Difficulty.Auror, "Auror did not reload");
        boss.Props["iNumHits"] = 0;
        for (int i=1; i<=5; i++)
        {
            Call(boss, "TakeDamage", 1, player, default(UEVector), default(UEVector), "");
            Step(120);
            Check(UEValue.ToInt(boss.GetProp("iNumHits")) == i, "Malfoy did not register hit");
        }
        Check(UEValue.AsFloat(Call(boss,"GetHealth")) == 0 && boss.CurrentStateName == "stateIdle", "Malfoy defeat state");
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
