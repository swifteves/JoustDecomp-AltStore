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
