#!/bin/sh
set -eu
cd "$(dirname "$0")"
mkdir -p build
case "${1:-}" in
    --provision) set -- -allowProvisioningUpdates ;;
    "") set -- ;;
    *) echo "Usage: $0 [--provision]" >&2; exit 2 ;;
esac
# Sign outside the synced Documents folder to avoid Finder metadata.
stage=$(mktemp -d "${TMPDIR:-/tmp}/potter-collection.XXXXXXXX")
echo "$stage" > build/mobile-stage
xcodebuild -project hpengine/hpengine/ios/HPEngine.xcodeproj -scheme HPEngine \
    -configuration Release -destination 'generic/platform=iOS' -derivedDataPath "$stage/Derived" "$@" build
app="$stage/Derived/Build/Products/Release-iphoneos/HPEngine.app"
codesign --verify --deep --strict "$app"
test -f "$app/embedded.mobileprovision"
codesign -d --entitlements - "$app" > "$stage/signed.txt"
security cms -D -i "$app/embedded.mobileprovision" > "$stage/profile.plist"
for feature in increased-memory-limit extended-virtual-addressing; do
    key="com.apple.developer.kernel.$feature"
    # DER-only iOS signatures use codesign's typed display format.
    signed=$(awk -v key="$key" '$1=="[Key]" { matchKey=($2==key) }
        matchKey && $1=="[Bool]" { print $2; exit }' "$stage/signed.txt")
    allowed=$(/usr/libexec/PlistBuddy -c "Print :Entitlements:$key" "$stage/profile.plist" || true)
    if [ "$signed" != true ] || [ "$allowed" != true ]; then
        echo "Missing $key in signature or profile. Check provisioning." >&2
        exit 1
    fi
done
test -f "$app/Frameworks/Collection.framework/Collection"
cmp Library/CollectionLogo.png "$app/CollectionLogo.png"
for cover in HP1 HP2 HP3; do cmp "Library/Covers/$cover.png" "$app/$cover.png"; done
for table in HP1 HP2; do cmp "Library/$table.spritekeys" "$app/$table.spritekeys"; done
test -s "$app/Assets.car"
if find "$app" \( -iname 'Retail*' -o -iname 'ClassicHarry.bin' -o -iname '*.unr' -o -iname '*.utx' -o -iname 'Engine.dll' -o -iname '*.u' \) | grep -q .; then
    echo 'Unexpected game data in the application' >&2
    exit 1
fi
mkdir "$stage/Payload"
mv "$app" "$stage/Payload/"
ditto -c -k --norsrc --noextattr --keepParent "$stage/Payload" "$stage/Wizardry.ipa"
unzip -tq "$stage/Wizardry.ipa"
mv "$stage/Wizardry.ipa" .
