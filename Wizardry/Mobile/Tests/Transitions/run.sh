#!/bin/sh
# Only CoreSimulator, with an independent app ID and fresh saves for each run.
set -eu
cd "$(dirname "$0")/../../.."
sim=${1:?Pass the UDID of a booted simulator}
shift
if [ "$#" -eq 0 ]; then set -- hp1 hp3; fi
id=local.potter.transitions
retail=${TRANSITION_APP:-}
base="$PWD/hpengine/.artifacts/ios-simulator"
export DOTNET_ROOT="$base/dotnet" DOTNET_CLI_HOME="$base/cli" NUGET_PACKAGES="$base/nuget"
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
out=$(mktemp -d "$PWD/build/transitions.XXXXXXXX")
echo "Logs in $out"
if [ -z "$retail" ]; then
    # Recreate the test layout from personal PC installs, outside either app.
    retail="$out/sources"
    mkdir -p "$retail"
    cp Library/HP*.spritekeys "$retail/"
    engine="$PWD/Wizardry.app/Contents/Resources/HP3/HPEngine"
    test -x "$engine"
    for mode do
        case "$mode" in
            hp2-setup) continue ;;
            hp1) year=1; src=game; folder=Retail ;;
            hp2) year=2; src=game2; folder=Retail2 ;;
            hp3*) year=3; src=game3; folder=Retail3 ;;
            *) echo "Unknown test $mode" >&2; exit 2 ;;
        esac
        if [ ! -d "$retail/$folder" ]; then
            result=0
            "$engine" --collection-source "$year" "$retail" "$PWD/$src" || result=$?
            test "$result" -eq "$((1 << (year-1)))"
            mv "$retail/$src" "$retail/$folder"
        fi
        case "$mode" in *classic) cp HP3Data/Mods/ClassicHarry.bin "$retail/" ;; esac
    done
fi
project=Mobile/Tests/Transitions
dotnet build "$project/Transitions.csproj" -c Release -p:EnableCodeSigning=false \
    -p:ValidateXcodeVersion=false -p:NuGetAudit=false >"$out/build.log" 2>&1 || {
    tail -20 "$out/build.log"
    exit 1
}
stage=$(mktemp -d "${TMPDIR:-/tmp}/potter-sim.XXXXXXXX")
app="$stage/Transitions.app"
ditto --noextattr --noqtn "$project/bin/Release/net11.0-ios/iossimulator-arm64/Transitions.app" "$app"
xattr -cr "$app"
codesign --force --deep --sign - --timestamp=none "$app"
if [ "${SHOW_TEST_WINDOW:-0}" = 1 ]; then
    xcrun simctl install "$sim" "$app"
    doc="$(xcrun simctl get_app_container "$sim" "$id" data)/Documents"
else
    doc="$stage/Data"
    mkdir -p "$doc"
fi
for mode do
    case "$mode" in
        hp2-setup)
            SIMCTL_CHILD_TRANSITIONS_DATA="${HP2_SETUP:?Set HP2_SETUP to the setup folder or ZIP}" SIMCTL_CHILD_TRANSITIONS_MODE="$mode" \
                xcrun simctl spawn "$sim" "$app/Transitions" >"$out/$mode.log" 2>&1
            grep -F "TEST PASS $mode" "$out/$mode.log"
            continue ;;
        hp1) data=Retail; cp "$retail/HP1.spritekeys" "$doc/" ;;
        hp2) data=Retail2; cp "$retail/HP2.spritekeys" "$doc/" ;;
        hp3*) data=Retail3
              case "$mode" in *classic) cp "$retail/ClassicHarry.bin" "$doc/" ;; esac
              case "$mode" in *save*) cp "${GLACIUS_SAVE:?Pass the Glacius Save0.hp1sav path}" "$doc/Save0.hp1sav" ;; esac ;;
        *) echo "Unknown test $mode" >&2; exit 2 ;;
    esac
    # Mirror only our own test data directory, never Documents or the game app.
    mkdir -p "$doc/$data"
    rsync -a --delete "$retail/$data/" "$doc/$data/"
    if [ "${SHOW_TEST_WINDOW:-0}" != 1 ]; then
        SIMCTL_CHILD_TRANSITIONS_DATA="$doc" SIMCTL_CHILD_TRANSITIONS_MODE="$mode" \
            xcrun simctl spawn "$sim" "$app/Transitions" >"$out/$mode.log" 2>&1
        grep 'TEST ' "$out/$mode.log"
        grep -Fq "TEST PASS $mode" "$out/$mode.log" || exit 1
        continue
    fi
    : >"$doc/result.log"
    xcrun simctl launch --terminate-running-process --stdout="$out/$mode.out" --stderr="$out/$mode.err" "$sim" "$id" "$mode"
    for i in $(seq 1 600); do
        if grep -Eq '[|] (PASS|FAIL) ' "$doc/result.log"; then break; fi
        if [ "$i" = 30 ] && [ ! -s "$doc/result.log" ]; then
            echo "Test did not start. See $out/$mode.err" >&2
            exit 1
        fi
        sleep 1
    done
    cp "$doc/result.log" "$out/$mode.log"
    cat "$out/$mode.log"
    grep -Fq "| PASS $mode" "$out/$mode.log" || exit 1
    xcrun simctl terminate "$sim" "$id"
done
