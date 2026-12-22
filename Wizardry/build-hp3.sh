#!/bin/sh
# Use the SDK already installed for iOS. Keep generated game assets private.
set -eu
cd "$(dirname "$0")"
base="$PWD/hpengine/.artifacts/ios-simulator"
export DOTNET_ROOT="$base/dotnet" DOTNET_CLI_HOME="$base/cli" NUGET_PACKAGES="$base/nuget"
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet publish hpengine/hpengine/HPEngine.csproj -c Release -r osx-arm64 --self-contained true \
    -o "$PWD/build/mac-hp3" -p:PublishReadyToRun=false -p:PublishReadyToRunComposite=false -p:NuGetAudit=false -v q
test -x build/mac-hp3/HPEngine
