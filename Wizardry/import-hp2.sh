#!/bin/sh
# Import English PC data directly from InstallShield. No Windows installer runs.
set -eu
menu_only=no
if [ "${1:-}" = --menu-only ]; then menu_only=yes; shift; fi
setup="${1:-$HOME/Downloads/Harry_Potter_and_the_Chamber_of_Secrets_Win_Setup_EN}/Game Files/setup"
setup=$(cd "$setup" && pwd)
cd "$(dirname "$0")"
unshield=${UNSHIELD:-../HP2Decomp/extract-build/src/unshield}
if [ ! -x "$unshield" ]; then unshield=unshield; fi
command -v "$unshield" >/dev/null || { echo "Set UNSHIELD to the unshield executable." >&2; exit 1; }
if [ "$menu_only" = yes ]; then
    test -s game2/System/hgame.u
elif [ -e game2 ]; then
    echo "game2 already exists. Use --menu-only to import the front end." >&2
    exit 1
fi
mkdir -p build
work=$(mktemp -d "$PWD/build/hp2.XXXXXXXX")
trap 'rm -rf "$work"' EXIT
# The original Windows dialog uses loose files in Help. Keep the menu data
# with the private game installation, separate from all launcher source.
set -- Background.bmp splashusa.bmp buttonUp.bmp buttonDown.bmp buttonThumbUp.bmp buttonThumbDown.bmp \
    CheckBoxOff.bmp CheckBoxOn.bmp RadioOff.bmp RadioOn.bmp HP2Slider.bmp HP2SliderKnob.bmp \
    Button0.wav Button1.wav Button2.wav Rollover0.wav Rollover1.wav
"$unshield" -d "$work/menu" x "$setup/data1.cab" "$@" >"$work/menu.log"
mkdir -p "$work/game2/Help"
for asset do
    cp "$work/menu/Component_1/$asset" "$work/game2/Help/"
done
if [ "$menu_only" = yes ]; then
    mkdir -p game2/Help
    cp "$work/game2/Help/"* game2/Help/
    echo "Imported HP2 menu artwork and sounds into game2/Help"
    exit 0
fi
"$unshield" -d "$work" x "$setup/data1.cab" \
    '*.unr' '*.ogg' '*.utx' '*.u' '*.int' '*.ini' '*.bmp' '*.usa' 'Game.ico' 'Engine.dll' 'AllDialog.USA_uax' >"$work/unshield.log"
dest="$work/game2"
mkdir -p "$dest"/Maps "$dest"/Sounds "$dest"/Textures "$dest"/Music "$dest"/System
cp "$work"/Component_2/*.unr "$dest/Maps/"
cp "$work"/Component_3/*.ogg "$dest/Music/"
cp "$work"/Component_4/*.utx "$dest/Textures/"
cp "$work"/Component_8/AllDialog.USA_uax "$dest/Sounds/"
sys="$work/Component_5"
cp "$sys"/*.u "$sys"/*.int "$sys"/*.ini "$sys"/*.bmp "$sys"/Game.ico "$sys"/Engine.dll "$dest/System/"
cp "$work"/Component_7/*.usa "$dest/System/"
cp "$work"/Component_7/default.ini "$dest/System/Default.ini"
cp -R "$sys/CUTSCENES" "$sys/Thumbnails" "$dest/System/"
cp "$setup/hgame.u" "$dest/System/hgame.u"
test -s "$dest/Maps/PrivetDr.unr"
test -s "$dest/System/CUTSCENES/00001PrivetIntro.int"
test "$(shasum "$dest/System/Engine.dll" | cut -d' ' -f1)" = f7b7b69e91b2d5525fe9601e6a5b278af624ed7f
test "$(shasum "$dest/System/hgame.u" | cut -d' ' -f1)" = f96ef903731c8efdbed2a21cadba0be30a612b39
mv "$dest" game2
echo "Imported HP2 English PC data into game2"
