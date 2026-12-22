using System;
using System.Collections.Generic;

namespace HP1.UEScript;

// Only reads of named tuning fields on the named retail classes. Never scale
// elapsed time, live health, quest counters, trigger counts or spawn limits.
// Script identifiers are case insensitive. Some differ between PC packages.
public sealed partial class HeroMode
{
    readonly record struct Factors(float Hero, float Auror);
    static readonly Factors Faster = new(1.08f, 1.16f);
    static readonly Factors Sooner = new(0.92f, 0.84f);
    static readonly Factors ShorterWindow = new(0.95f, 0.90f);
    static readonly Factors Keener = new(1.1f, 1.18f);
    static readonly Factors Tougher = new(0.90f, 0.80f);
    static readonly Factors DracoStrafe = new(1.12f, 1.25f);
    static readonly Factors PeevesFlight = new(1.10f, 1.22f);

    // Look up the property first. Most VM reads never need a class lookup.
    sealed class Rules : Dictionary<string, Dictionary<string, Factors>>
    {
        public Rules() : base(StringComparer.OrdinalIgnoreCase) { }
        public void Add(string actors, string fields, Factors scale)
        {
            foreach (string field in fields.Split(' '))
            {
                if (!TryGetValue(field, out var map)) this[field] = map = new(StringComparer.OrdinalIgnoreCase);
                foreach (string actor in actors.Split(' ')) map.Add(actor, scale);
            }
        }
    }

    static readonly Rules[] Encounters =
    {
        new(),
        new()
        {
            { "Tut1Gnome tut1gnomegeneric", "GroundSpeed", Faster },
            { "Snail", "fStunTime", ShorterWindow },
            { "FireCrab", "fAttackRange", Keener },
            { "FireSeedPlant", "EruptionRange", Sooner },
            { "VenomousTent1 VenomousTent2", "StunTime StunTimeMax", ShorterWindow },
            { "VenomousTent2", "fAttackRadiusFromMouth", Keener },
            { "QuidPlayer", "AirSpeed", Faster },
            { "Bludger", "fLaunchSpeed", Faster },
            { "BroomDraco", "fBludgerLaunchTimeMin fBludgerLaunchTimeMax", Sooner },
            { "BossRailMove", "MoveSpeed", DracoStrafe },
            { "BossTrollChase", "fSwingClubAnimRate", Faster },
            { "BathroomTroll", "ThrowRate", Faster },
            { "SneakNorris", "fOnStoneDistance fOnWoodDistance fOnCarpetDistance", Keener },
            // Keep the flute and overlapping sleep windows exactly as authored.
            { "Fluffy", "fAttackTimerStart", Sooner },
            { "DevilsSnare DevilsSnareNew", "fOverAllSnareSpeed", Faster },
            // Leave Quirrell’s column count and health transitions alone.
            { "BossQuirrel", "PauseBetweenFiring", Sooner },
            { "spellVoldemortTracking", "Speed", Faster },
        },
        new()
        {
            { "Bludger", "fLaunchSpeed", Faster },
            { "Seeker Chaser BEATER Keeper QuidditchPlayer", "fKickIntervalMin fKickIntervalMax", Sooner },
            { "SleepingGoyle", "WakeUpDistance", new(1.03f, 1.06f) },
            { "SnakeHead", "SpeedScalar", Faster },
            { "GNOME Imp CornishPixie Tentacula Spider SpiderSmall SpiderLarge SpiderAttendent", "SightRadius", Keener },
            { "firecrab firecrabSmall firecrabLarge firecrabSmallNoFallCheck firecrabSmallNoStrafe", "TimeUntilNextFireDefault", Sooner },
            { "firecrabSmall firecrabLarge firecrabSmallNoFallCheck firecrabSmallNoStrafe", "timeBetweenShots", Sooner },
            { "TentaculaLimb", "MinIdleTime MaxIdleTime", Sooner },
            { "Imp", "attackDistance", Faster },
            { "Spider SpiderSmall SpiderLarge SpiderAttendent", "NormalSpeed attackSpeed", Faster },
            { "SpiderLarge SpiderAttendent", "timeStunnedWhenHit", ShorterWindow },
            { "CornishPixie", "timeStunned", Sooner },
            { "Bowtruckle", "ThrowDelay", Sooner },
            { "Horklumps", "cloudRadius", Faster },
            { "orangesnail orangesnailsp1", "fGroundspeedNormal fGroundspeedEcto fGroundspeedRam fGroundspeedEctoRam", Faster },
            { "SpikyPlant", "SpikeSpeed", Faster },
            { "WillowRoot", "fGetAngryDistance", Keener },
            // Scale Malfoy's actual lateral movement, including after loading a checkpoint.
            // Leave the interpolated base speeds and cracker fuses alone.
            { "BossRailMove", "MoveSpeed", DracoStrafe },
            { "Peeves", "HitDamage", Tougher },
            { "Peeves", "AirSpeed", PeevesFlight },
            // Keep the web anchors, health phase boundaries and final blow intact.
            { "Aragog", "damageVulnerable", Tougher },
            { "Aragog", "timeBetweenAttacks", Sooner },
            { "Basilisk", "b1_TimeBetweenAttackStart b1_TimeBetweenAttackEnd", Sooner },
            { "Basilisk", "BeamChaseSpeed SpellStartSpeed", Faster },
            { "Basilisk2", "IdleTimerStart", Sooner },
        },
        new()
        {
            { "Gnome", "SightRadius", Keener },
            { "Imp", "fThrowRate fCrackerInaccuracy", Sooner },
            { "Bundimun", "fChaseSpeed fChaseRadius", Faster },
            { "firecrab", "TimeBetweenAttacks TimeBetweenShots", Sooner },
            { "CharmedSkeleton", "fDetectDistance", Keener },
            { "CharmedSkeleton Salamander Werewolf Aragog Horklumps", "TimeBetweenAttacks", Sooner },
            { "Salamander", "fAvgTimeBetweenPatrols", Sooner },
            { "SalamanderBase", "fTimeBeforeRespawnMander", Sooner },
            { "Poxie FlyingBook Dixie", "fRockThrowAnimRate", Faster },
            { "Peeves", "ProjectileInaccuracy", Sooner },
            { "Peeves", "fMoveSpeedMin fMoveSpeedMax", PeevesFlight },
            { "Peeves", "StunnedTime", ShorterWindow },
            // Faster replacement pages, same maximum and companion behaviour.
            { "MonsterBook", "TimeBetweenPageSpawnsStart TimeBetweenPageSpawnsEnd", Sooner },
            { "MonsterBook", "Page_AirSpeed_Start Page_AirSpeed_End Page_GroundSpeed_Start Page_GroundSpeed_End", Faster },
            { "DementorEncounter", "SecondsPerDamage", ShorterWindow },
            { "DementorBoss", "RadialMovementSpeed ChanceOfShootAfterMove", Faster },
        }
    };

    // Wizardry, not original. HP1 only waits on FinishAnim after the final
    // cracker leaves his hand. Use Draco's 2x strafe/knockback tempo for the
    // follow-through and the breath before changing direction on Auror.
    internal float RecoveryRate(UEObject actor, string sequence, float rate)
    {
        return (year, actor.CurrentStateName, sequence) switch
        {
            (1, "throwing", "throw") or (1, "ShortWait", "breath")
                when Auror && actor.Class?.Name.ToString() == "BossRailMove" => rate * 2f,
            (1, "throwing", "throwobject2") or (1, "shot", "Hit")
                when IsCastlePeeves(actor) => rate / PeevesPause(actor),
            (2, "stateHitBySpell", "prefly") when actor.Class?.Name.ToString() == "Peeves" => rate / PeevesPause(actor),
            _ => rate
        };
    }

    // Wizardry, not original. Speed up relocation, never camera attacks,
    // cutscene paths, the finishing animation or the companion spell window.
    static bool IsCastlePeeves(UEObject actor) =>
        actor.Class?.Name.ToString() is "tut3Peeves" or "tut1Peeves" or "hub4Peeves";

    internal float PatrolSpeed(UEObject actor, float speed) =>
        year == 1 && Enabled && actor.CurrentStateName is "patrol" or "obspatrol" && IsCastlePeeves(actor)
            ? speed * (Auror ? PeevesFlight.Auror : PeevesFlight.Hero) : speed;

    float PeevesPause(UEObject actor)
    {
        float progress = year switch
        {
            1 => 1 - UEValue.AsFloat(actor.GetProp("hitCount")) / 4f,
            2 => 1 - UEValue.AsFloat(actor.GetProp("Health")) / 100f,
            _ => UEValue.ToInt(actor.GetProp("CurrentWave")) / (float)Math.Max(1, UEValue.ToInt(actor.GetProp("NumArmorWaves")) - 1)
        };
        return 1f - (Auror ? 0.30f : 0.15f) - Math.Clamp(progress, 0, 1) * (Auror ? 0.10f : 0.05f);
    }

    internal float PeevesAnimation(UEObject actor, string sequence, float rate)
    {
        if (!Enabled) return rate;
        if (year == 1 && actor.CurrentStateName == "attackHarry" && sequence is "look" or "scheming" && IsCastlePeeves(actor))
            return rate / PeevesPause(actor);
        if (year == 3 && actor.CurrentStateName == "stateRecover" && sequence == "RictuRecover" &&
            actor.Class?.Name.ToString() == "Peeves") return rate / PeevesPause(actor);
        return rate;
    }

    // Only repeat a completed throw. A hit, a cutscene or a defeat always
    // interrupts normally. HP2 already throws two or three times in a row.
    sealed class Volley { public int Attacks; public bool FollowUp; }
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<UEObject, Volley> volleys = new();

    internal bool RepeatThrow(UEObject actor, string next)
    {
        if (!Enabled || actor == null) return false;
        if (year == 1 && actor.CurrentStateName == "throwing" && next == "patrol" &&
            actor.Class?.Name.ToString() == "tut3Peeves" && UEValue.AsFloat(actor.GetProp("hitCount")) > 0 ||
            year == 3 && actor.CurrentStateName == "stateAttack" && next == "stateMove" &&
            actor.Class?.Name.ToString() == "Peeves" && UEValue.ToInt(actor.GetProp("CurrentWave")) < UEValue.ToInt(actor.GetProp("NumArmorWaves")))
        {
            var volley = volleys.GetValue(actor, _ => new Volley());
            if (volley.FollowUp) { volley.FollowUp = false; return false; }
            if (++volley.Attacks < (Auror ? 3 : 5)) return false;
            volley.Attacks = 0;
            return volley.FollowUp = true;
        }
        return false;
    }

    // Wizardry difficulty tuning, not original. Keep the four-point health
    // scale used by the HUD and the script's zero-health victory check.
    internal static object PeevesHit(UEInterpreter vm, UEObject self, object[] args, Func<object> original)
    {
        if (!vm.Hero.Enabled || self.GetProp("hitCount") is not float before ||
            before <= 0 || self.CurrentStateName == "dieing") return original();
        object result = original();
        // Only adjust a hit accepted by the retail spell handler. Patrol
        // immunity, missed casts and the normal hit reaction remain intact.
        if (self.GetProp("hitCount") is float after && after == before - 1f)
        {
            float left = before - 4f / (vm.Hero.Auror ? 7 : 5);
            self.Props["hitCount"] = left < 0.0001f ? 0f : left;
        }
        return result;
    }

    // Wizardry difficulty tuning, not original. Preserve close-range hearing.
    // Only extend the radius across an open path on the same floor. The script
    // still decides whether to investigate, pursue the last noise or catch Harry.
    float FilchHearing(UEInterpreter vm, UEObject filch, float radius, bool carpet)
    {
        if (!(radius > 0) || vm.Natives is not UEGameEngineNatives game ||
            !UEInterpreter.ToBool(filch.GetProp("bSneakActive"))) return radius;
        var harry = filch.GetProp("PlayerHarry") as UEObject ?? vm.PlayerHarry;
        if (harry?.CurrentStateName != "PlayerWalking") return radius;
        // Carpet starts at 64, a third of the hard floor radius. Keep it quieter
        // but give Filch time to turn before a direct rush reaches his collision box.
        float extended = radius * (carpet ? (Auror ? 3f : 2.25f) : (Auror ? 2.25f : 1.75f));
        var from = UEInterpreter.AsVector3(filch.GetProp("Location"));
        var to = UEInterpreter.AsVector3(harry.GetProp("Location"));
        var offset = to - from;
        float distance2 = offset.sqrMagnitude;
        // The open approach to the library stairs has an 89-unit height change.
        if (distance2 < radius * radius || distance2 >= extended * extended || Math.Abs(offset.z) > 96)
            return radius;
        const int levelAndMovers = 6;
        return game.Runtime.SingleLineCheck(vm, filch, null, from, to, default, levelAndMovers).Blocked
            ? radius : extended;
    }

    object CombatValue(UEObject actor, string key, object value)
    {
        if (value is not (float or int) || !Encounters[year].TryGetValue(key, out var map) ||
            actor.Class == null || !map.TryGetValue(actor.Class.Name.ToString(), out var scale)) return value;
        // The opponent is Team 1. Keep friendly and exhibition players unchanged.
        if (year == 2 && key.StartsWith("fKickInterval", StringComparison.OrdinalIgnoreCase)
            && UEValue.ToInt(actor.GetProp("Team")) != 1) return value;
        float multiplier = Auror ? scale.Auror : scale.Hero;
        if (value is float f && f > 0 && float.IsFinite(f)) return f * multiplier;
        if (value is int i && i > 0 && i < 1000000)
            return Math.Max(1, (int)MathF.Round(i * multiplier, MidpointRounding.AwayFromZero));
        return value;
    }

    // Some encounters use literal Sleep calls instead of tuning fields.
    // Only shorten combat waits. Leave frame polling, dialogue and death alone.
    internal float CombatWait(UEObject actor, float seconds)
    {
        if (!Enabled || actor?.Class == null || seconds < 0.2f || seconds > 6f) return seconds;
        if (year == 1 && actor.CurrentStateName == "Taunt" && IsCastlePeeves(actor) ||
            year == 2 && actor.Class.Name.ToString() == "Peeves" &&
                (actor.CurrentStateName == "stateTormentHarry" || actor.CurrentStateName is "stateAnnoyHarry" or "stateHitHarryLots" && seconds == 0.3f) ||
            year == 3 && actor.CurrentStateName == "statePause" && actor.Class.Name.ToString() == "Peeves")
            return seconds * PeevesPause(actor);
        bool adjust = (year, actor.Class.Name.ToString(), actor.CurrentStateName) switch
        {
            (1, "tut1Peeves" or "hub4Peeves" or "h2barron", "Taunt" or "attackCamera") => true,
            (1, "tut3Peeves", "orbit" or "attackCamera") => true,
            (1, "BloodyBaron", "Idle") => true,
            (1, "SpikyBush", "ReadyAndWaiting") => true,
            (1 or 2, "Doxie1", "PreMovePrep" or "KnockBack") => true,
            (1, "BossQuirrelFlip", "stateShootHarry" or "statePause") => true,
            (2, "Peeves", "stateAnnoyHarry" or "stateTormentHarry" or "stateHitHarryLots") => true,
            (2, "GNOME", "stateGettingUp") or (3, "GnomeController", "stateGettingUp") => true,
            _ => false
        };
        return adjust ? seconds - Math.Min(0.4f, seconds * (Auror ? 0.14f : 0.07f)) : seconds;
    }
}
