#!/bin/sh
# The mobile engine needs the PC edition identifier, never the Windows code.
set -eu
src="$1"
dest="$2"
test -s "$src/maps/HP3_Adv1Express.unr"
test -s "$src/system/kwGame.u"
mkdir -p "$dest"
for dir in Animations Maps Movies Music Sounds StaticMeshes System Textures; do
    mkdir -p "$dest/$dir"
    rsync -r --exclude='*.[dD][lL][lL]' --exclude='*.[eE][xX][eE]' --exclude='*.so*' \
        --exclude='Running.ini' --exclude='.*' "$src/$dir/" "$dest/$dir/"
done
shasum "$src/system/Engine.dll" | awk '{print $1}' > "$dest/System/HP3Engine.sha1"
grep -qx ea421b44a0acf668ad76cb209eca193774fcb4be "$dest/System/HP3Engine.sha1" || {
    echo "Unrecognized HP3 edition" >&2
    exit 1
}
