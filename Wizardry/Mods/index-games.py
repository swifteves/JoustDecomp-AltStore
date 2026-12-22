"""Build the list of runtime data from the three tested English PC installs.
Run only when adding support for another release. Contains no game data.
"""
from pathlib import Path
import hashlib
entries = []
for year, source in enumerate(["game","game2","game3"], 1):
    root = Path(source)
    for file in sorted(root.rglob("*")):
        if not file.is_file() or not file.stat().st_size: continue
        sub, *parts = file.relative_to(root).parts
        dirs = "Maps Music Textures System Sounds".split()
        if year == 1: dirs += ["Save"]
        if year == 2: dirs += ["Help"]
        if year == 3: dirs += ["Animations", "Movies", "StaticMeshes"]
        directory = next((d for d in dirs if d.lower()==sub.lower()), None)
        if not directory or any(p.startswith(".") for p in parts): continue
        ext = file.suffix.lower()
        if ext not in ".bmp .wav .umx .unr .ogg .ukx .usx .utx .uax .usa_uax .bik .u .int .usa" .split() and file.name.lower() not in ["default.ini","defuser.ini","spells.ini","credits.txt"]: continue
        if directory == "Save" and (ext != ".bmp" or not file.name.lower().startswith(("sgs ", "defaultgamesnap"))): continue
        if directory == "Help" and ext not in [".wav",".bmp"]: continue
        if year == 1 and len(parts)>1 and parts[0] in ["0","1"]:
            if parts != ["0","Default.ini"]: continue
            parts = ["Default.ini"]
        if year == 1 and ext == ".usa": continue
        path = "/".join([directory]+parts)
        digest = hashlib.sha256(file.read_bytes()).hexdigest()
        entries.append(f"{year}\t{path}\t{file.stat().st_size}\t{digest}")
Path(__file__).with_name("Games.tsv").write_text("\n".join(entries)+"\n")
