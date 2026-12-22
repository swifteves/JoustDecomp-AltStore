"""Run from repo root after ./build-mac.sh and python3 Mods/export-games.py."""
from pathlib import Path
from tempfile import TemporaryDirectory
from subprocess import run
from zipfile import ZipFile
import shutil

engine = "Wizardry.app/Contents/Resources/HP3/HPEngine"
with TemporaryDirectory() as scratch:
    root = Path(scratch)
    dest = root / "Library"
    def check(operation, expected, source=""):
        p = run([engine, "--collection-source", str(operation), dest, source], capture_output=True, text=True)
        assert p.returncode == expected, (operation, p.returncode, p.stderr)
        return p.stderr

    check(0, 0)
    save = dest / "game/Save/checkpoint"
    save.parent.mkdir(parents=True)
    save.write_text("keep")
    check(1, 64, "game2")
    for invalid in ["../escape", "/absolute", "C:/drive"]:
        with ZipFile(root/"bad.zip","w") as z: z.writestr(invalid, "unsafe")
        assert "Invalid path" in check(1, 64, root/"bad.zip")
    assert not (root/"escape").exists()
    assert save.read_text() == "keep"
    for i in [1,2,3]:
        check(i, 1 << (i-1), Path("build/Source Games") / f"HP{i}.zip")
        check(0, (1 << i)-1)
    assert save.read_text()=="keep"
    assert not list(dest.rglob("*.dll")) and not list(dest.rglob("*.exe"))
    nested = root/"PC data/installed/HP2"
    shutil.copytree(dest/"game2", nested)
    (nested/"System").rename(nested/"SYSTEM")
    (nested/"SYSTEM/Game.exe").write_text("ignore")
    (nested/"Save").mkdir()
    (nested/"Save/user.sav").write_text("ignore")
    other = root / "Other"
    dest = other
    check(2, 2, root/"PC data")
    assert not list(dest.rglob("*.exe")) and not list(dest.rglob("*.sav"))
    check(0, 2)
    late = nested/"Maps/Adv12Chamber.unr"
    with late.open("r+b") as f: f.write(b"corrupt!")
    assert "Adv12Chamber" in check(2, 64, nested)
    check(0, 2)
    late.unlink()
    assert "Missing" in check(2, 64, nested)
    assert not list(dest.glob(".import-*"))
    with (dest/"game2/Maps/PrivetDr.unr").open("r+b") as f: f.write(b"corrupt!")
    check(0, 0)
    print("PASS all three ZIPs, nested folder, source integrity, path safety, save preservation, rollback and recheck")

# Optional integration checks with the user's own English InstallShield folder.
import os
if setup := os.environ.get("HP2_SETUP"):
    setup = Path(setup)
    with TemporaryDirectory() as scratch:
        root = Path(scratch)
        dest = root/"Library"
        save = dest/"HP2Data/Save/Slot1/checkpoint"
        save.parent.mkdir(parents=True)
        save.write_text("keep")
        check(2, 2, setup)
        check(0, 2)
        assert not list(dest.rglob("*.dll")) and not list(dest.rglob("*.exe"))
        broken = root/"setup"
        broken.mkdir()
        for name in ("data1.hdr","hgame.u"):
            shutil.copyfile(setup/name, broken/name)
        assert "data2.cab" in check(2, 64, broken)
        # Sparse file of the expected length with invalid compressed blocks.
        with open(broken/"data2.cab", "wb") as f:
            f.truncate((setup/"data2.cab").stat().st_size)
        assert "Background.bmp" in check(2, 64, broken)
        with open(broken/"hgame.u", "r+b") as f:
            f.write(b"damaged")
        assert "hgame.u" in check(2, 64, broken)
        with open(broken/"data1.hdr", "r+b") as f:
            f.write(b"damaged")
        assert "Unsupported HP2 installer" in check(2, 64, broken)
        assert save.read_text()=="keep" and not list(dest.glob(".import-*"))
        check(0, 2)
        print("PASS setup, missing and corrupt cabinets, bad scripts, bad header, rollback and save preservation")
