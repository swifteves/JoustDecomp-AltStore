#!/bin/sh
set -eu
cd "$(dirname "$0")"
target="Wizardry.app/Contents"
mkdir -p "$target/MacOS" "$target/Resources" build/modules
swiftc -swift-version 6 -O -parse-as-library -module-cache-path "$PWD/build/modules" \
    -target arm64-apple-macos15.0 Library/*.swift -o "$target/MacOS/Collection"
./build-hp3.sh
ditto --noextattr build/mac-hp3 "$target/Resources/HP3"
if [ -d "$target/Resources/HPEngine" ]; then
    mv "$target/Resources/HPEngine" "build/previous-hp1-$(date +%s)"
fi
cp Library/CollectionLogo.png Library/Covers/HP*.png "$target/Resources/"
cp Library/Icon/AppIcon.icns Library/HP*.spritekeys "$target/Resources/"
cat > "$target/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>Wizardry</string>
<key>CFBundleDisplayName</key><string>Wizardry</string>
<key>CFBundleExecutable</key><string>Collection</string>
<key>CFBundleIdentifier</key><string>local.potter.collection</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>1.0.4</string>
<key>CFBundleVersion</key><string>5</string>
<key>CFBundleIconFile</key><string>AppIcon</string>
<key>LSMinimumSystemVersion</key><string>15.0</string>
</dict></plist>
PLIST
plutil -lint "$target/Info.plist"
