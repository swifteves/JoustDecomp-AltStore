# Wizardry

The SwiftUI library runs the three PC games with a shared source build of HPEngine on Apple silicon, iPhone and iPad. The standalone HP2 Rust project and its saves remain independent.

## Credits and game ownership

Wizardry is an unofficial fan project by Aberfeldy Studios. It uses a modified version of [HPEngine](https://github.com/artemnikonov/hpengine) by Artem Nikonov and contributors. KnowWonder developed the original PC games, Electronic Arts published them and Epic Games developed the Unreal engines.

We do not own Harry Potter or the original games. All names, trademarks, characters, artwork and game content belong to their respective owners. Wizardry has no affiliation with or endorsement from the rights holders. The [GPL-3.0-or-later license](LICENSE) covers the port code. It grants no rights to the games or artwork. See [third-party notices](THIRD_PARTY_NOTICES.md).

## Adding a game

The apps contain the launcher artwork, engine and validation metadata. Each grey cover has an **Add Source Game** button. Choose the installed English PC folder or a ZIP containing it. A parent folder is fine. Only one matching installation should be inside. HP2 also accepts the original English InstallShield setup folder or its ZIP. Keep `data1.hdr`, `data2.cab` and `hgame.u` together. Wizardry unpacks the required data locally without running setup. Extract other Windows installers, 7z archives and disc images first. Extra files, Windows executables and other players' saves are left out.

The importer uses the tested English builds indexed in `Mods/Games.tsv`. It checks paths, sizes and SHA-256 digests, including later maps, audio, scripts and HP2 menu art. A patched file or different release can fail validation. See the filename in the error. A failed import leaves the existing game in place. Repairs keep a backup of the previous folder. The app works locally and never sends game files to a server.

Mac uses existing game, game2 and game3 folders beside the app when present. A fresh Mac installation uses **~/Library/Application Support/Potter Collection**. iOS uses the app’s **Documents** folder. An existing HP1 installation there is checked automatically. HP2 and HP3 from older bundled builds need to be added once. Their separate save directories are retained on update.

For this workspace, `python3 Mods/export-games.py` creates private import ZIPs in **build/Source Games** from the installed games. Pass a year number to export just that game. Keep these files private. Run `python3 Mobile/Tests/SourceGames.py` after the Mac build and export to test imports, damaged or missing files, archive safety and repairs.

## Difficulty

Open the **controller** on the shelf, select a game and choose **Normal**, **Hero** or **Auror** under **Difficulty by save file**. On iPhone and iPad, tap with three fingers during play and open **Game** to change the active file. You can turn the difficulty down mid-fight. Changes affect subsequent actions and leave damage already taken and waits already in progress alone.

| Rule | Normal | Hero | Auror |
| --- | --- | --- | --- |
| Ordinary incoming damage before game adjustments | Original | About +25%, up to +5 | About +50%, up to +10 |
| Chocolate Frog healing | 100% | 80% | 60% |
| Selected attack and movement speeds | Original | +8% | +16% |
| Selected attack delays | Original | −8% | −16% |
| HP1 Malfoy cracker hits to win | 3 | 5 | 7 |
| HP1 Malfoy movement speed | Original | +12% | +25% |
| HP1 Malfoy recovery after the last cracker in a volley | About 1 second | About 1 second | About half a second |
| HP1 Malfoy pause before changing direction | About 1.1 seconds | About 1.1 seconds | About 0.6 seconds |
| HP1 Second Floor Landing and Lumos Peeves, successful Flipendo hits | 4 | 5 | 7 |
| HP1 Second Floor Landing and Lumos Peeves, throw speed | 400 | 450 | 500 |
| HP1 and HP3 Peeves, extra throw | None | Every fifth completed attack | Every third completed attack |
| HP2 Peeves, successful hits | 5 | 6 | 7 |
| Peeves movement speed during selected combat moves | Original | +10% | +22% |
| Peeves combat pauses and recovery, selected states | Original | 15–20% shorter | 30–40% shorter |
| HP1 Filch hearing on stone and wood, in game units | 192 | 336 | 432 |
| HP1 Filch hearing on carpet, in game units | 64 | 144 | 192 |
| HP2 Aragog clean weak-point hits | 7 | 8 | 9 |
| HP2 damage dealt to duelling opponents on solid hits | 100% | About 85% | About 75% |

Peeves spends less time pausing as each fight progresses. HP1 and HP3 replay his full attack for the follow-up so you can see the windup and interrupt him. HP2 keeps its own multi-shot volleys. The HP3 armor waves retain their original counts.

In both HP1 stealth levels, Filch can hear running at high frame rates on Hero and Auror. The extra hearing range requires a clear path and a height difference of at most 96 units. You can wait under the cloak for his patrol to pass or take the quieter carpet route. His chase speed and capture rules are unchanged.

Damage bonuses skip hits under 4, hits of 100 or more and specified environmental damage such as falls and crushing. Hits of 90–99 use the smaller bonus on both harder settings and stop at 99 before the game applies its own modifiers. HP2 halves the bonus on its built-in hard setting. HP3 applies extra damage only to the lead character. HP1 scales ten-point healing calls and HP3 scales the shared frog heal.

### Encounter changes

The [encounter rules](Mods/EncounterTuning.cs) target specific combat properties and scripted waits. Enemies without a dedicated rule can still deal extra damage through the [shared rules](Mods/HeroMode.cs). Story actors, fixed puzzle counts and scripted finishing moves keep their original requirements.

* **HP1** adjusts gnomes, snails, crabs, hostile plants, Doxies, ghosts, Peeves, trolls and broom opponents. Filch and Mrs Norris can hear footsteps farther away. Fluffy attacks sooner but the flute still puts each head to sleep for the usual duration. Devil’s Snare moves faster. Quirrell fires more often and tracking spells move faster. The column phase keeps its original threshold.
* **HP2** adjusts the Willow, snakes, Goyle, Quidditch opponents, duellists, gnomes, imps, pixies, spiders, crabs, snails, Doxies, Bowtruckles, plants and Horklumps. Peeves and Aragog take less damage. Aragog attacks more often. The Basilisk fires faster and leaves less downtime, with the original sword and final-hole requirements.
* **HP3** adjusts gnomes, imps, Bundimuns, crabs, skeletons, salamanders, flying creatures and books, Horklumps, spiders, the werewolf and Peeves. The Monster Book replaces pages sooner and they move faster. Dementors apply frost more often, and boss Dementors move in faster and are more likely to fire. Freeze duration, refreezing and wave counts stay the same.

Each game keeps a separate choice for each numbered slot, even when replacing a save. HP1’s built-in **Level Select** has its own picker above File 1 in Controls. It copies File 1’s difficulty once on upgrade, then stores Normal, Hero or Auror independently in `LevelSelect.difficulty`. The game keeps its own Level Select checkpoint. For numbered files, no marker means Normal. Existing empty `Hero-1.on` through `Hero-6.on` markers still mean Hero. Auror stores `auror` in the same marker. The original save format is unchanged.

Run `Mobile/Tests/Hero/run.sh` from this workspace with all three local games. The tests use temporary saves. They drive selected hits, phase transitions and victory conditions directly. They do not measure how easy it is to land those hits in live play.

## Playing

On iPhone and iPad, **tap with three fingers** during play to open [settings, cheats, quick states and level select](PLAY-TOOLS.md). Use **Collection** to return to the three covers. The gesture works even with touch controls hidden.

Open **Wizardry.app** on this Mac. Click the Philosopher’s Stone cover to play. Quit the game to bring back the library. The top-right controller opens the controls guide.

The Chamber of Secrets cover opens the HP2 main menu. **New Game** starts at Privet Drive. **Load Game** shows checkpoint thumbnails for the six slots and only accepts used slots. **Quit** returns to the collection. Keyboard shortcuts are N, L, O, the slot numbers and Escape. Confirming a replacement moves the entire old slot, including its cache and quick states, into **HP2Data/Replaced Games**. Regular saves remain in **HP2Data/Save** and settings and logs in **HP2Data/HPEngineData** in the collection data folder.

HP2's original Windows menu runs before the engine. The collection presents it in SwiftUI with the PC install's bitmaps and sounds. Short landscape screens put the artwork beside the buttons. In **Options**, OK saves that page and Back discards its edits. Video selects HPEngine's original or improved graphics and brightness. Mac also offers native fullscreen and three window sizes. Sound controls audio, effects and music volume. Joystick controls gamepad support and look speed. Touch preferences on this page are shared across the collection.

On Mac use WASD, left click to cast, right click to jump, Tab for the map, Enter to skip and Space for potion or spell cycling. On iPhone and iPad use the stick, camera drag, Menu, Map, Skip, Potion, Jump and Cast. The stick also sends the broom and spell lesson directions.

The Prisoner of Azkaban cover opens **Prisoner of Azkaban** on Mac. The installed PC files live in **game3**. HP3 keeps its own settings, logs and saves under **HP3Data/HPEngineData**. Move with WASD, cast with left click, jump with Space and use Enter to skip a scene.

Switch on **Use HP2 Harry in Prisoner of Azkaban** before launching the Prisoner of Azkaban cover to try the experimental model. Switch it off and relaunch to restore HP3 Harry. The switch starts off and remembers your choice. The model replaces Harry’s school uniform mesh and textures, including in scenes that use the same mesh. It follows HP3’s skeleton and keeps HP3’s wand, collisions and game logic. Other costumes and the HUD stay as shipped. The converter applies the last frame of HP2’s eye_open animation to the eyelids before attaching them to the head. The eyes stay open. The free fingers keep their HP2 idle pose while the wrist moves. HP3 speech tracks drive the jaw, lip and mouth corners. The optional swap also uses HP2 sounds for jumps, landings, climbing, pulling, slips, falls, impacts and fainting. Takeoff uses HP2’s three short jump sounds. Spoken lines, incantations and unmatched sounds stay with HP3. Some poses can clip.

Keep HP2 and HP3 installed for the first launch after upgrading. Wizardry rebuilds the cached outfit locally. If only the older cached outfit is available, you can still use it until you import HP2 again.

The development IPA is for your provisioned iPhones and iPads. Install **Wizardry.ipa** through Xcode’s Devices and Simulators window. The app appears as **Wizardry**. Update in place to preserve existing saves. Deleting the app also deletes local saves. Keep the IPA and game data private.

**Before testing asset removal on a phone**, back up and verify `Documents/game/Save`, `Documents/game/HPEngineData`, `Documents/HP2Data` and `Documents/HP3Data`. Avoid `devicectl device copy to --remove-existing-content true`. During a test targeting only `Documents/game2`, the entire Documents directory was cleared. For an HP2 import test, move the `game2` folder outside Wizardry in Files with the app closed, keep `HP2Data` in place, then reopen Wizardry and choose **Add Source Game**. HP1 stores saves inside its game folder.

On iPhone and iPad, tap the Prisoner of Azkaban cover to play HP3. The controller icon opens the **Use HP2 Harry** switch before launch. This setting is local to the device. Move and strafe with the stick, drag to look, and use Cast, Jump, Walk, Map or Use. While controlling a Draconifors dragon or Lapifors rabbit, tilt the stick left or right to turn. Push diagonally to steer while moving. This works on touch and with the default gamepad bindings. Student controls return to strafing automatically. Use becomes Skip in cinematics. Tap menus on the display showing the game. HP3 reads Documents/game3 and uses Documents/HP3Data for settings, logs and saves. HP1 retains Documents/game. HP3 reads the native button state and look deltas at the start of each tick. Short taps are latched until the next sample. Timed iOS checks use a temporary data directory so that their autosaves stay separate from play sessions.

On a regular iPhone, hold the phone upright to play above the touch controls, or turn sideways to use the full screen with an overlay. iPad uses landscape. On an iPhone Duo running iOS 27.1 or later, partially fold with a horizontal hinge. The Metal surface uses the upper panel. The lower panel holds the stick, actions and camera area. Drag on either panel to turn, or drag Cast to aim. Use the upper panel for spell patterns and menus. Flatten the phone or switch to the cover to restore the overlay. For a fixed split on the inner display, enable **Always put the game on top** from the controller icon before playing. Turn it off for automatic layout. An unfolded Duo inner screen in a tall window uses a centered 4:3 field. Change sensitivity, vertical inversion and idle dimming with the controller icon before playing.

The native controller adapts the HP2 project's UIKit layout and motion sampling to SDL3. Push the stick sideways to strafe or steer the broom. Combine it with forward or backward movement to walk diagonally. Turning is on the camera drag or the physical controller’s right stick. During walking, the camera follows Harry slightly and settles back after release. HP1 uses Look (Enter), Skip (Space), Boost (A), Jump (right click), Cast (left click) and Menu (Escape).

The touchscreen stick uses the PC Up/Down actions and HP2’s spare F13/F14 keys for left and right. Leave F13 and F14 unbound in custom keyboard profiles. The default iOS gamepad uses Joy15/Joy16 for the same horizontal action. HP1’s walking script normally clears sideways acceleration on the ground, so the HP1 mobile input handler restores the stick contribution before walking physics. Airborne movement, locked cameras and scripted stationary states retain the game’s own handling.

## What has been tested

* The English PC install matched US 1.53. On Apple silicon, the Mac launcher opened the game and the engine rendered the main menu. A scripted tutorial run reached player control and moved Harry to the staircase.
* The Duo simulator displayed the library and loaded the tutorial data. SDL_GPU rejected the simulator's Metal hardware. The standalone tests use synthetic touches and a simulated horizontal hinge to check the actual UIKit layout, cancellation, camera motion, spell input routing and Metal view attachment.
* Run `dotnet run -c Release --file Mobile/Tests/Stick.cs -- game` with the .NET 11 SDK for the in-engine movement test. It boots the installed tutorial with a temporary save folder, waits for player control, checks left, right and diagonal travel, verifies heading and broom buttons, then checks that keyboard turning still works.
* The Duo failed while sorting sprites during Lev_Tut1.CutScene2. The iOS build includes drawing-order metadata in HP1.spritekeys. This works on updates without replacing Documents/game. To reproduce the regression test, extract a private HP1 ZIP to a scratch directory. Run `dotnet run -c Release --file Mobile/Tests/Tutorial.cs -- /path/to/scratch/game /path/to/HPEngine.app/HP1.spritekeys`. The test crosses the trigger, checks that the scene finishes and confirms player control. Omit the table argument to reproduce the original missing Engine.dll error.
* For HP3 input, run `dotnet run -c Release --file Mobile/Tests/HP3Bindings.cs -- /path/to/Retail3/System` on a case-sensitive volume with the original lowercase `defuser.ini`. A case-insensitive Mac volume masks the error that left the phone with zero gameplay bindings. The English edition loads 38, including all 12 touch inputs.
* To check the Glacius save, run `dotnet run -c Release --file Mobile/Tests/HP3Save.cs -- /path/to/Retail3 /path/to/Save0.hp1sav`. It loads a temporary copy through the in-game menu, then checks forward movement while jumping, camera and pause.
* Run `dotnet run --file Mobile/Tests/ClassicHarry.cs` to check the outfit upgrade, HP2 action sounds, unchanged HP3 dialogue and jaw movement in a temporary directory.
* Run `Mods/test.sh` on Mac to play the same Glacius sequence with both model settings in hidden Metal windows, compare game state and save screenshots to a fresh folder under build. The test uses isolated settings and saves.
* On a physical iPhone Duo, the signed build loaded Startup and then Lev_Tut1 with the native controls attached. The same session played the storybook, loaded Lev_Tut1 again, finished the castle sequence and reached player control. To reproduce the initial test from Xcode, set launch arguments `--map Startup --warm 45 --probe-exec-at "31:open Lev_Tut1"`. This preloads the tutorial while the front end is active. Clear the arguments to test the normal Play flow.
* For a full hardware check, start HP1 from Play and let the storybook finish. Fold and flatten while holding Cast, try both panels for aiming, trace a spell on the upper panel and reload a new save after restarting the app.

### Simulator transition checks

After building the Mac app and preparing the personal PC installs, run `Mobile/Tests/Transitions/run.sh SIMULATOR_UDID` with a booted Apple silicon iOS simulator. It runs HP1 first, then HP3. Pass `hp1`, `hp2`, `hp3`, `hp3-classic`, `hp3-save` or `hp3-save-classic` after the UDID to select one or more scenarios. Save scenarios require `GLACIUS_SAVE` to point at a local Glacius Save0.hp1sav. Set `TRANSITION_APP` to use a pre-existing test directory with Retail, Retail2 and Retail3 folders.

The runner uses `simctl spawn` inside the simulator by default. Set `SHOW_TEST_WINDOW=1` to install and launch the separate status window instead. Both use HP1.Core, staged iOS data and a temporary save directory. HP1 starts from New Game, lets the storybook finish, checks movement and crosses tutorial triggers. It then requests server travel between 28 campaign maps and reloads the tutorial save. HP2 runs the scripted Privet Drive, Flying Ford and Willow scenes, tests movement, saves in slot 2, reloads and opens the pause menu. HP3 selects a slot through the menu, waits for possession after the cinematic and exercises input. The New Game test triggers the Express exit cinematic and waits for its scripted travel to the grounds. Additional map loads use OPEN. The jumps bypass quest prerequisites. They exercise loading and frame generation without proving a complete playthrough.

For a focused HP3 memory regression check, run `dotnet run -c Release --file Mobile/Tests/HP3TravelMemory.cs -- /path/to/Retail3`. It alternates between the Express and Glacius eight times and checks weak references after collection. Shared particle emitters and dialogue callbacks must follow the current world. The outgoing renderer must unsubscribe from antiportal updates and cached assets must release outgoing actors and movie instances.

Logs go under `build/transitions.*`. Managed memory readings are samples, not total process memory. The simulator harness bypasses SDL's Metal device creation, so rendering, hardware memory limits and physical touch still require separate checks.

## Building

After setting up the engine and SDK below, run `./build-mac.sh` or `./build-mobile.sh` here. Run `./build-altstore.sh` for an ad-hoc IPA with no provisioning profile in `build/altstore`. Open `hpengine/hpengine/ios/HPEngine.xcodeproj` to run through Xcode. Use a temporary DerivedData folder outside iCloud Documents for signing. Run `Mobile/test.sh SIMULATOR_UDID` for the isolated controller tests with an already booted simulator.

To recreate this workspace, unpack HPEngine-Launcher-macOS.zip from 1.4.4 here. Supply an installed PC copy as the argument to HP1Setup. The following commands are for a new checkout only.

```sh
git clone https://github.com/artemnikonov/hpengine.git hpengine
git -C hpengine checkout 81bb17c2c718787647f821981ed43343d457a00a
git -C hpengine apply ../apple-mobile.patch
"HPEngine Launcher.app/Contents/Resources/HPEngine/HP1Setup" --dest "$PWD/game" --language en "/path/to/Game Files"
```

See [HPEngine’s build guide](https://github.com/artemnikonov/hpengine/blob/81bb17c2c718787647f821981ed43343d457a00a/docs/building.md) for the local .NET SDK 11.0.100, workload 11.0.100.1 and SDL 3.4.16. These are already installed under hpengine/.artifacts here. Xcode 27.1 uses framework trimming and the static registrar to avoid iOS 27.2-only bindings. Upstream recommends Xcode 27.2.

For the HP2 installer test, set `HP2_SETUP` to the directory containing data1.hdr before running `python3 Mobile/Tests/SourceGames.py`. To test the ZIP on a booted iPhone simulator, run `HP2_SETUP=/path/to/setup.zip sh Mobile/Tests/Transitions/run.sh SIMULATOR_UDID hp2-setup`.

For an optional command-line HP2 import, run `./import-hp2.sh` with the English Windows setup folder in Downloads, or pass its path as the first argument. Older imports can add the artwork and sounds with `./import-hp2.sh --menu-only` followed by the optional setup folder. The importer uses the existing unshield tool in the sibling HP2 project or one on PATH. Set `UNSHIELD` to select another copy. The Mac reads **game2** beside the collection. Include **Help** when importing the game. The Xcode launch argument `--play-hp2` bypasses the menu and opens slot 1 directly.

For HP3, copy the supplied PC **Game Files** directory to **game3**. The first launch with the optional HP2 model enabled converts the local HP2 and HP3 data into **HP3Data/Mods/ClassicHarry.bin**. To launch an imported HP3 directly from Xcode, use `--play-hp3`. Adding `--classic-harry` enables the model just for that launch. Clear both arguments to show the library again.

The Mac and iOS builds share **Library/Icon**. Run `Library/Icon/build.sh` to package the original card over the sky into an opaque iOS icon and Mac icon set.

### Memory on iPhone and iPad

The storybook transition failed on the Duo with the wildcard profile. Set your own team and bundle identifier in `hpengine/hpengine/ios/Signing.local.xcconfig` and inherit `CODE_SIGN_ENTITLEMENTS` from Signing.xcconfig. Run `./build-mobile.sh --provision` when Xcode needs to create or update the dedicated profile on the developer account. Regular builds use the local profile. Packaging checks both the signature and the embedded profile for Increased Memory Limit and Extended Virtual Addressing.

The mobile build defaults to 2× MSAA and shares the model packages used for animation and collision across level changes. Run `dotnet run --file Mobile/Tests/MeshBounds.cs -- game/System` with the .NET 11 SDK to compare allocations, collision bounds and skeletons with the original reader.

The HPEngine checkout, signing options, builds and game files are ignored by the outer repository. Regenerate the patch with `git -C hpengine diff > apple-mobile.patch` after changing the engine integration. See hpengine/LICENSE and hpengine/THIRD_PARTY_NOTICES.md for engine licensing.
