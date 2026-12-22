#!/bin/sh
# Compare the Mac collection's HP3 gameplay and rendering with both settings.
set -eu
cd "$(dirname "$0")/.."
game="$PWD/Wizardry.app/Contents/Resources/HP3/HPEngine"
out=$(mktemp -d "$PWD/build/harry-test.XXXXXX")
for mode in original classic; do
    unset POTTER_HP3_CLASSIC
    if [ "$mode" = classic ]; then export POTTER_HP3_CLASSIC="$PWD/HP3Data/Mods/ClassicHarry.bin"; fi
    "$game" --root "$PWD/game3" --hp3-data "$out/$mode" --hidden-game --map HP3_Ch3Glacius \
        --hp3-ticks 805 --size 900x600 --hp3-key 720:W:70 --hp3-state-digest \
        --hp3-shot-at 130:"$out/$mode-face.png" --hp3-shot-at 745:"$out/$mode-run.png" \
        --shot "$out/$mode-end.png" > "$out/$mode.log" 2>&1
    grep -F 'core-refused=0' "$out/$mode.log"
    grep -F '[HP3] state digest' "$out/$mode.log" > "$out/$mode.state"
    grep -i 'end: harry' "$out/$mode.log"
    if ! grep -iq 'tick 720 before input: harry' "$out/$mode.log"; then
        echo "NOVERDICT Harry did not receive the movement input"
        exit 3
    fi
done
grep -F '[Classic] HP2 model attached' "$out/classic.log"
if grep -F '[Classic]' "$out/original.log"; then exit 1; fi
cmp "$out/original.state" "$out/classic.state"
for shot in face run; do
    test -s "$out/original-$shot.png" && test -s "$out/classic-$shot.png" || exit 3
    if cmp -s "$out/original-$shot.png" "$out/classic-$shot.png"; then exit 1; fi
done
echo "PASS HP3 model swap, matching game state. Inspect frames in $out"
