#!/bin/sh
# From an Apple build workspace with the three local PC installations.
set -eu
cd "$(dirname "$0")/../../.."
base="$PWD/hpengine/.artifacts/ios-simulator"
if [ -x "$base/dotnet/dotnet" ]; then
    export DOTNET_ROOT="$base/dotnet" DOTNET_CLI_HOME="$base/cli" NUGET_PACKAGES="$base/nuget"
    export PATH="$DOTNET_ROOT:$PATH"
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
project=Mobile/Tests/Hero
dotnet build "$project" -c Release -v q
run_scenario() {
    dotnet "$project/bin/Release/net11.0/Hero.dll" "$@"
}
run_scenario 1
run_scenario 1 Lev_Tut3b Normal
run_scenario 1 Lev_Tut3b Hero
run_scenario 1 Lev_Tut3b Auror
run_scenario 1 Lev3_Lumos Normal
run_scenario 1 Lev3_Lumos Hero
run_scenario 1 Lev3_Lumos Auror
run_scenario 1 Lev4_Sneak
run_scenario 1 Lev4_Sneak2
run_scenario 1 Lev5_Final
run_scenario 2
run_scenario 2 Duel01
run_scenario 2 Grandstaircase_hub
run_scenario 2 Adv9Aragog
run_scenario 2 Adv12Chamber
run_scenario 3
run_scenario 3 HP3_Ch2DraconiforsB DraconisForsStatue
run_scenario 3 HP3_Ch2DraconiforsB LapiforsStatue
run_scenario 3 HP3_InsideHub
run_scenario 3 HP3_DementorBattle
