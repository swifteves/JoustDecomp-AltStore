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
