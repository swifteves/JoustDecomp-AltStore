"""Make private ZIPs from the installed PC games, without saves or executables."""
import hashlib, sys
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
target = Path("build/Source Games")
target.mkdir(parents=True, exist_ok=True)
index = Path(__file__).with_name("Games.tsv").read_text().splitlines()
for year in sys.argv[1:] or ["1","2","3"]:
    assert year in ("1","2","3")
    root = Path("game" if year=="1" else "game"+year)
    temp = target / ("HP"+year+".tmp")
    with ZipFile(temp, "w", ZIP_DEFLATED, compresslevel=1) as out:
        for row in index:
            game, path, size, digest = row.split("\t")
            if game != year: continue
            file = root / path
            if year=="1" and path=="System/Default.ini" and not file.exists():
                file = root / "System/0/Default.ini"
            if hashlib.sha256(file.read_bytes()).hexdigest()!=digest:
                raise ValueError(f"Unexpected contents in {file}")
            out.write(file, root.name+"/"+path)
    print(temp.replace(temp.with_suffix(".zip")))
