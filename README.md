# Aberfeldy Studios AltStore Source

Add this source in AltStore Classic to get **Jaunt** and **Wizardry**. Existing subscribers can refresh their sources.

[https://swifteves.github.io/JoustDecomp-AltStore/source.json](https://swifteves.github.io/JoustDecomp-AltStore/source.json)

## Wizardry

Wizardry is an unofficial iPhone and iPad player for the first three Harry Potter PC games. It includes the launcher, artwork and engine. **You need your own game files to play.** You can add any one game independently.

| Supported English Windows game | Year |
| --- | --- |
| Harry Potter and the Philosopher’s Stone | 2001 |
| Harry Potter and the Chamber of Secrets | 2002 |
| Harry Potter and the Prisoner of Azkaban | 2004 |

**Chamber of Secrets setup import** — You can choose the English PC setup folder or a ZIP containing it directly. Keep `data1.hdr`, `data2.cab` and `hgame.u` together. Wizardry reads the required files locally without running the installer. If you have a 7z file, unpack it first.

1. For an installed copy, install the game on a computer. Copy the entire installed game folder, including its System and Maps folders, or put the whole folder into a ZIP. A setup program, disc image or console game won’t work directly.
2. Make the folder or ZIP accessible in Files on your device.
3. Open Wizardry, tap **Add Source Game** under the matching grey cover and pick the folder or ZIP. Wizardry checks the files locally. Missing files, patched files and unsupported editions can fail validation. Keep your original copy.
4. Tap **Play**. On a regular iPhone, portrait puts the game above the controls. Landscape gives you an overlay. Tap with three fingers for settings, difficulty, quick states and level select.

Open the controller icon on the shelf and expand **Button symbols** for a guide. The wand casts, the up arrow jumps and the flask uses a potion. On iOS 26 and later the controls use Liquid Glass.

Back up saves before removing the app or switching between development and AltStore builds. They use different app identifiers and do not share data automatically. The app requests increased memory and extended virtual addressing. If signing or the device limits available memory, larger level transitions may fail.

### Credits and rights

Wizardry builds on [HPEngine](https://github.com/artemnikonov/hpengine) by Artem Nikonov and contributors. Aberfeldy Studios adapted the Apple launcher, controls and gameplay options. KnowWonder developed the original PC games, Electronic Arts published them, and Epic Games developed the Unreal engines.

We do not own Harry Potter or the original games. All titles, characters, artwork, trademarks and game content belong to their respective owners. This independent fan project is unaffiliated with and has no endorsement from Warner Bros., Wizarding World Digital, J.K. Rowling, Electronic Arts, KnowWonder or Epic Games. No playable game data is provided. Please do not post game files in issues.

[Wizardry code and build instructions](Wizardry/) · [Play tools](Wizardry/PLAY-TOOLS.md) · [GPL-3.0-or-later](Wizardry/LICENSE) · [Third-party credits](Wizardry/THIRD_PARTY_NOTICES.md) · [Wizardry privacy](https://swifteves.github.io/JoustDecomp-AltStore/wizardry-privacy.html)

## Jaunt

Jaunt is a native arcade port. Import a legally obtained, compatible solid-red Joust MAME ROM set after installation. No Joust ROMs are included.

[Jaunt privacy](https://swifteves.github.io/JoustDecomp-AltStore/privacy.html)

## Releases

The [releases](https://github.com/swifteves/JoustDecomp-AltStore/releases) contain versioned IPAs. Each app’s versions appear newest first in the feed. The Wizardry release includes a source archive with the patched engine.
