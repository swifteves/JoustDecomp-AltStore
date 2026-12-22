#!/bin/sh
# Build a development-profile-free IPA for AltStore Classic to re-sign.
set -eu
cd "$(dirname "$0")"
out="$PWD/build/altstore"
mkdir -p "$out"
stage=$(mktemp -d "${TMPDIR:-/tmp}/wizardry-altstore.XXXXXXXX")
id=com.aberfeldystudios.Wizardry
xcodebuild -project hpengine/hpengine/ios/HPEngine.xcodeproj -scheme HPEngine \
    -configuration Release -destination 'generic/platform=iOS' -derivedDataPath "$stage/Derived" \
    PRODUCT_BUNDLE_IDENTIFIER="$id" DEVELOPMENT_TEAM= CODE_SIGNING_ALLOWED=NO build
app="$stage/Payload/HPEngine.app"
mkdir "$stage/Payload"
ditto --noextattr --noqtn "$stage/Derived/Build/Products/Release-iphoneos/HPEngine.app" "$app"
test "$(plutil -extract CFBundleIdentifier raw "$app/Info.plist")" = "$id"
test "$(plutil -extract CFBundleDisplayName raw "$app/Info.plist")" = Wizardry
test -s "$app/Assets.car"
test -s "$app/Frameworks/Collection.framework/Collection"
if find "$app" \( -iname '*.mobileprovision' -o -iname 'Retail*' -o -iname 'ClassicHarry.bin' -o -iname '*.unr' -o -iname '*.utx' -o -iname '*.hp1sav' -o -iname 'Engine.dll' -o -iname '*.u' -o -iname '*.zip' \) | grep -q .; then
    echo 'Unexpected profile or game data' >&2
    exit 1
fi
cp hpengine/LICENSE hpengine/THIRD_PARTY_NOTICES.md "$app/"
find "$app/Frameworks" \( -name '*.framework' -o -name '*.dylib' \) -prune -print | while IFS= read -r item; do
    codesign --force --sign - --timestamp=none "$item"
done
codesign --force --sign - --timestamp=none --entitlements hpengine/hpengine/ios/HPEngine.entitlements "$app"
codesign --verify --deep --strict "$app"
version=$(plutil -extract CFBundleShortVersionString raw "$app/Info.plist")
ipa="Wizardry-$version.ipa"
ditto -c -k --norsrc --noextattr --keepParent "$stage/Payload" "$stage/$ipa"
unzip -tq "$stage/$ipa"
mv "$stage/$ipa" "$out/"
shasum -a 256 "$out/$ipa"
