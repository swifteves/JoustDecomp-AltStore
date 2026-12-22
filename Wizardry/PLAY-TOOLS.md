# Wizardry play tools

Open the controller icon on the shelf and expand **Button symbols** to see the actions for your installed games. Hold the gold wand and drag to aim, tap the up arrow to jump, or tap the flask in Chamber of Secrets to use a health potion or cycle spells in duels. The wind symbol in Philosopher’s Stone boosts the broom. The buttons and joystick use Liquid Glass on iOS 26 and later. Earlier versions use a translucent background.

On iPhone or iPad, **tap once with three fingers** to pause the game and open settings. On Duo, use either panel. **Resume** applies your changes. **Collection** asks before leaving the game. The original Quit command also returns to the shelf. Leaving a game does not make a quick state.

The tabs follow [Dusklight’s settings](https://github.com/TwilitRealm/dusklight/blob/main/src/dusk/ui/settings.cpp). Switches are independent. For example, you can turn on Super Jump and leave running speed, air control and debug mode alone.

**Difficulty** is set per game and numbered file. Choose Normal, Hero or Auror using the controller icon on the shelf, or tap with three fingers and open **Game** during play on iPhone or iPad. HP1’s built-in **Level Select** has its own difficulty above File 1. You can also change it from **Game** while playing that slot. The **Levels** tab jumps to a map within your active slot and keeps its difficulty. Resetting session settings leaves the difficulty intact. See the [balance rules](README.md#difficulty).

## What each game offers

| Feature | Philosopher’s Stone | Chamber of Secrets | Prisoner of Azkaban |
| --- | --- | --- | --- |
| Debug mode | HPConsole.bDebugMode | HPConsole.bDebugMode | KWVersion.bDebugEnabled |
| Super Jump | Jump strength ×1.7 | Jump strength ×1.7 | Jump strength ×1.7 |
| Fast Run | Ground speed ×1.6 | Ground speed ×1.6 | Ground speed ×1.6 |
| Extra air control | Steering ×2 | Steering ×2 | Steering ×2 |
| Restore health | AddHealth | AddHealth | Active pawn’s AddHealth |
| Add 25 beans | AddBeans | AddJellyBeansPoints | Unavailable |
| Add 2 Wiggenweld potions | Unavailable | AddPotionsPoints | Unavailable |
| God mode | Unavailable | Unavailable | Active controller’s bGodMode |
| Quick states | 3 | 3 per selected save slot | 3 |
| Level select in this install | 39 maps | 39 maps | 32 maps |
| Optional model | Original | Original | HP2 Harry on next launch |

**Game** lets you hide the controls, hide the gameplay HUD, mute audio or show map, player state, coordinates and managed memory. The three-finger gesture remains active with the controls hidden. Hiding the HUD may suppress prompts and subtitles. The memory figure covers the managed heap and excludes GPU and other native allocations.

**Debug mode** sets the game’s own script flag. It does not automatically grant items or change movement. Enable **Show jump and speed shortcuts** as well to get two buttons on the control panel. Tap one to switch its boost on or off. Gold means on. Jump with the regular Jump button. Turning off debug hides the shortcuts and leaves the independent movement settings alone. The debug display has its own switch.

**Controls** remembers sensitivity, vertical inversion, idle dimming and the forced Duo split across games. **Restore control defaults** resets these choices. HP3’s model preference also persists. **Reset session settings** clears temporary toggles and restores normal time. Health, pickups and other consequences of play can still carry into saves.

**Cheats** includes half speed, normal speed and 1½× speed. Audio stays at normal speed. Use normal time for cutscenes and scripted challenges. Movement modifiers work during player control. Brooms, custom jumps and scripted movement may use other physics. The multiplier changes takeoff velocity, so landing height varies. The original HP1 and HP2 God commands did not change the tested player flags. HP3’s GiveBeans and GiveCakes commands also lacked a confirmed inventory change. Those commands are omitted. The port implements only part of the retail debug command set.

## Quick states and travel

1. Wait until you can move normally. Open **States**, choose an empty state and tap **Save**. The game will show a confirmation. Replacing a state asks first.
2. Open **Levels** to pick a map from the installed game. The map list excludes entry, startup, preamble and transition packages. Titles use the PC map names. Jumping can skip required spells, companions and story flags. Some maps contain just a scene. **Regular autosaves can still update your active slot after a jump.**
3. To go back, open **States** and choose **Load**. For HP2, launch the same save slot first. Loading or leaving the level discards unsaved changes.

Quick states use HPEngine’s level serializer. They are experimental checkpoints. They preserve serialized actors and position, but can restart scripts, sounds and animation. They do not capture the entire process, input queue, GPU or other save files. HP3 hub-stack saves are disabled. Each state uses a separate file numbered 71, 72 or 73. The writer stages the replacement first. HP2’s normal slot thumbnail and persistent actor cache are not rewritten by the quick-state writer.

## Verification

Run `dotnet run -c Release --project Mobile/Tests/Collection` from the project directory with the project’s .NET 11 SDK. This uses temporary saves and tests HP1 → HP2 → HP3 → HP1, independent movement, item grants, God mode, saving while boosted, loading with normal movement and one map jump per game. The test routes are Lev_Tut1 → Lev_Tut2, Adv1Willow → Ch1Rictusempra and HP3_Adv1Express → HP3_Adv3Library. Other map combinations and full story progression remain unverified.

Run `Mobile/test.sh SIMULATOR_UDID` with a booted simulator for the native controller, gesture registration, visibility, shortcut actions, folding and Metal controller handoff. The simulator tests exercise the UI and game logic separately. A physical device is needed to test the rendered iOS scene and multi-touch interaction together.
