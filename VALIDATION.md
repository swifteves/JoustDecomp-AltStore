# Wizardry 1.0.8 release checks

On December 22, 2026, scripted tests activated both statues in HP3_Ch2DraconiforsB and checked left and right turns using the touch bindings and a simulated gamepad. The dragon flapped and the rabbit hopped. A separate test checked three short HP2 takeoffs, climbing, landing, unchanged spoken dialogue and jaw motion. These focused checks cover individual actions. Full challenge playthroughs remain untested.

The public IPA passed strict signature verification. AltStore installation and re-signing remain untested.

## SHA-256

```
20efcfed461e9e391362a15786b3cfcbc952795501c2bb5ba31f6ec258e49a4e  Wizardry-1.0.8.ipa
1b7abe691f13e7f77eb2c3a4034443b9b14cf539d1a6fa9985812627348a0e39  Wizardry-1.0.8-source.tar.gz
```

---

# Wizardry 1.0.7 release checks

On December 22, 2026, all 18 scripted difficulty scenarios and 20 exported HPEngine test projects passed. Both HP1 Peeves fights required 4, 5 and 7 hits on Normal, Hero and Auror. HP2 projectile launch speed measured 400, 432 and 464 units per second. The HP3 hub test checked a follow-up attack and return to movement. Two 805-tick Glacius runs matched gameplay state with the model on and off. A separate upgrade test verified changed jump, landing and climb samples, unchanged speech and 22 distinct jaw poses during one spoken line. These checks cover specific scenes. Full playthroughs and subjective combat balance remain unverified.

The public IPA passed strict signature verification. AltStore installation and re-signing remain untested.

## SHA-256

```
2d224c155fb3beb02a9276595ad7a17a4a084ffbc3a765db3939e575cae7261e  Wizardry-1.0.7.ipa
19fc42980f2e75e99f120c9885b77af20cf0f0a8f7a3440598a5cf625043cf04  Wizardry-1.0.7-source.tar.gz
```

---

# Wizardry 1.0.6 release checks

On December 22, 2026, a scripted HP1 test measured Draco’s starting speed at 200, 224 and 250 units per second on Normal, Hero and Auror. At 30, 60 and 120 Hz on Auror, the two-cracker volley retained its opening windup and both throws. Draco resumed patrol 0.48–0.50 seconds after the last release. In a separate test with a copied checkpoint, controlled positions and two-shot volleys, seven returned crackers triggered victory. A single-shot test at the same distance let Draco move clear. All 15 difficulty scenarios and 20 HPEngine test projects passed. Full playthroughs remain untested.

The public IPA passed strict signature verification. AltStore installation and re-signing remain untested.

## SHA-256

```
862dd55554e798f4f7b4c2624c932fcfe4167946d83a4a014eead3348386a254  Wizardry-1.0.6.ipa
aa5391b1c6afc238519cffa8e5f72455eb412e73c54f7ae4ae59d65c02ae0bc2  Wizardry-1.0.6-source.tar.gz
```

---

# Wizardry 1.0.5 release checks

On December 22, 2026, the shelf and engine tests verified separate HP1 Level Select difficulty settings across Normal, Hero and Auror. A copied checkpoint retained Auror across loading and Malfoy took seven hits in the scripted fight. All 15 difficulty scenarios passed. Simulator checks covered boost and potion symbols, actions and button sizes across four portrait sizes on iPhone Duo and iPhone 18 Pro. Full playthroughs remain untested.

The public IPA passed strict signature verification. AltStore installation and re-signing remain untested.

## SHA-256

```
ec6970d90e40c39a2693a42c9f0bb30ca613bf4d39becfe8b0adcdedd2be9a2c  Wizardry-1.0.5.ipa
cd9c5299d5ccc718eae07ca18bf3f1f0b8c0649816ffee3ac9446fbbf08bc3b5  Wizardry-1.0.5-source.tar.gz
```

---

# Wizardry 1.0.4 release checks

On December 22, 2026, both HP1 stealth levels passed difficulty checks with temporary saves. The tests use the original movement and detection scripts with controlled positions, floor materials and frame intervals. Filch ignored a stationary cloaked player, heard running at the new distances, and gained no extra range behind a wall. The tests also checked the Level Select difficulty, Malfoy’s defeat on the seventh Auror hit, Peeves’s projectile speed, health indicator and victory trigger, and the original four-hit Lumos encounter. Full playthroughs remain untested.

The public IPA passed strict signature verification. AltStore installation and re-signing remain untested.

## SHA-256

```
ebb800661c584187f333be52b5bde9c066f04ff64e4621b52af13176ba8d5ac6  Wizardry-1.0.4.ipa
be25e12e40d5bf6d4cffaa84718e270cdb63c03eb67b6a33b69b586f134c52db  Wizardry-1.0.4-source.tar.gz
```

---

# Wizardry 1.0.3 release checks

On December 22, 2026, simulator tests exercised all three games’ actions at 375 × 667, 382 × 678, 402 × 874 and 440 × 956 points. Taps just outside the left edge of each action activated that button. The expanded targets stayed clear of one another and the stick. Rotating to landscape reset the extra padding. A UIKit preview used a static gameplay frame.

The public IPA passed strict signature verification. AltStore installation and re-signing remain untested.

## SHA-256

```
6e1ac09bae16538fe9994ee49b6e4808368d928f26177a2e32bf2f19e13701d1  Wizardry-1.0.3.ipa
563f37c42477e24bff0baa84e274dc7c16552c540c6901e51057a5844e510c66  Wizardry-1.0.3-source.tar.gz
```

---

# Wizardry 1.0.2 release checks

Checked on December 22, 2026.

* The English Chamber of Secrets setup folder and ZIP imported on macOS. An iOS simulator test imported the setup ZIP and kept the existing save. Incomplete and corrupt setup inputs failed validation on macOS.
* The simulator checked portrait and landscape layouts for all three games, button images and touch targets, stick input, held actions, scene skipping and rotation. The UIKit preview used a static Mac gameplay frame because SDL rejected the simulated Metal GPU.
* The development build launched on an iPhone. All three save folders matched their pre-update backups byte for byte.
* The public IPA passed strict signature verification. Its bundle identifier, version, build, minimum OS and memory entitlements match the feed. It contains no provisioning profile or installed game files. Installation and re-signing through AltStore remain untested.

## SHA-256

```
448ec3681affc8d42e5c807ba499e2ee0ea7ca238d2d7e86cc805a309c90d1e6  Wizardry-1.0.2.ipa
11eb74e877b93c5afc14c2e8f776dd826f7e7b56af007e19c4ba8b1659734b09  Wizardry-1.0.2-source.tar.gz
```

---

# Wizardry 1.0 release checks

Checked on December 22, 2026 against the [AltStore Classic source format](https://faq.altstore.io/developers/make-a-source).

* The Jaunt entry and its version history match the previous feed. Each app has a distinct identifier.
* Wizardry’s bundle ID, version, build, minimum OS, IPA byte count and SHA-256 match the file in the release.
* The ad-hoc signature passed strict verification for the app and embedded frameworks. The feed lists both signed memory entitlements. There are no usage-description keys or embedded provisioning profile.
* The iPhone 18 Pro simulator displayed the shelf. A UIKit test host using the production viewport and controls verified portrait, landscape and return to portrait. SDL rejected the simulated Metal GPU for live gameplay. The test host displayed a Mac-rendered frame.
* The development build opened on a physical iPhone. Installation and re-signing through AltStore remain untested.

## SHA-256

```
fe23176c88593e3686dcfec509b80dc210dd1ce690c5dc384b5740df2175193c  Wizardry-1.0.ipa
96b37686922698d86d9be86aa5d08469330cdeb69958b8e7614e76e711cc9d2d  Wizardry-1.0-source.tar.gz
```

---

# AltStore Classic Validation Report

**Status:** 0  
**Source:** `source.json`  
**Specification:** `https://raw.githubusercontent.com/altstoreio/FAQ/main/developers/make-a-source.md`  
**Validated:** 2026-11-27

## Errors

None.

## Warnings

None.

## Applied rules

- `Source > name`, `apps`, and `news`: required fields are present with the documented types.
- `Source > headerURL`: omitted; the field's live-doc hint allows it to default to the source icon.
- `Source > iconURL`: omitted; the field's live-doc hint allows it to default to the first app's icon.
- `Apps > marketplaceID`: omitted because the live-doc hint states it is not required for non-notarized AltStore Classic apps.
- `Apps > bundleIdentifier`: matches the IPA and is unique within the source.
- `Apps > name`, `developerName`, `localizedDescription`, `iconURL`, `versions`, and `appPermissions`: required fields are present with the documented types.
- `Apps > category`: `games` is one of the live specification's allowed values.
- `App Versions`: required `version`, `buildVersion`, `date`, `downloadURL`, and `size` fields are present with the documented types; the date is ISO 8601 and the version list is newest-first. Versions 0.1.1 through 0.1.7 also provide their verified SHA-256 digests.
- `App Permissions > entitlements` and `privacy`: both required containers are present and match the IPA, which declares no additional entitlements or usage-description privacy keys.
- `IPA packaging`: Jaunt version 0.1.7 is a valid ZIP payload containing one arm64 app bundle; its ad-hoc code signature passes strict `codesign` verification and is ready for AltStore to replace.
- Cross-field checks: no duplicate bundle identifiers, invalid screenshot shapes, invalid featured-app references, unknown keys, or null values are present.

Status meanings: `0` = no errors; `1` = errors block deployment; `2` = the rule pack could not be produced.
