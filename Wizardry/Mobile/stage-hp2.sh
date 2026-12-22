#!/bin/sh
# Only data from the English install goes into the signed mobile bundle.
set -eu
src=$1
dest=$2
test -s "$src/Maps/PrivetDr.unr"
test -s "$src/System/hgame.u"
mkdir -p "$dest"
for dir in Help Maps Music Sounds System Textures; do
    mkdir -p "$dest/$dir"
    rsync -r --exclude='*.[dD][lL][lL]' --exclude='*.[eE][xX][eE]' --exclude='*.sys' \
        --exclude='*.SYS' --exclude='Running.ini' --exclude='.*' "$src/$dir/" "$dest/$dir/"
done
shasum "$src/System/Engine.dll" | awk '{print $1}' > "$dest/System/HP2Engine.sha1"
grep -qx f7b7b69e91b2d5525fe9601e6a5b278af624ed7f "$dest/System/HP2Engine.sha1"
