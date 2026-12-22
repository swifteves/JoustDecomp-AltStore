#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
out="$1/Collection.framework"
mkdir -p "$out"
sdk=$(xcrun --sdk "$PLATFORM_NAME" --show-sdk-path)
target=arm64-apple-ios16.0
slice=ios-arm64
if [ "$PLATFORM_NAME" = iphonesimulator ]; then target="$target-simulator"; slice=ios-arm64_x86_64-simulator; fi
sdl="$PWD/hpengine/.artifacts/ios-simulator/SDL3.xcframework/$slice"
for src in Controls GameSurface; do
    xcrun clang -O2 -isysroot "$sdk" -target "$target" -F"$sdl" -fobjc-arc -c "Mobile/$src.m" -o "$DERIVED_FILE_DIR/$src.o"
done
xcrun swiftc -swift-version 6 -O -parse-as-library -sdk "$sdk" -target "$target" -F"$sdl" \
    -emit-library -module-name Collection -framework SDL3 -framework QuartzCore \
    -Xlinker -install_name -Xlinker @rpath/Collection.framework/Collection \
    Library/*.swift "$DERIVED_FILE_DIR/Controls.o" "$DERIVED_FILE_DIR/GameSurface.o" -o "$out/Collection"
cat > "$out/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>Collection</string>
<key>CFBundleExecutable</key><string>Collection</string>
<key>CFBundleIdentifier</key><string>local.potter.controls</string>
<key>CFBundlePackageType</key><string>FMWK</string>
<key>CFBundleShortVersionString</key><string>1.0</string>
<key>CFBundleVersion</key><string>1</string>
<key>MinimumOSVersion</key><string>16.0</string>
</dict></plist>
PLIST
