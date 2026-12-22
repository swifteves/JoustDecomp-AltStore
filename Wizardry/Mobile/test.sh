#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
mkdir -p build
sdk=$(xcrun --sdk iphonesimulator --show-sdk-path)
sdl="$PWD/hpengine/.artifacts/ios-simulator/SDL3.xcframework/ios-arm64_x86_64-simulator"
xcrun clang -isysroot "$sdk" -target arm64-apple-ios16.0-simulator -F"$sdl" -fobjc-arc \
    -framework UIKit -framework Foundation -framework QuartzCore -framework CoreGraphics \
    Mobile/Tests/TouchTests.m -o build/TouchTests
xcrun simctl spawn "${1:-booted}" "$PWD/build/TouchTests"
