"""Confirm that index.html resolves all game payloads in the upload root."""
import re
import sys
from pathlib import Path

root = Path(sys.argv[1]).resolve()
html = (root / "index.html").read_text(encoding="utf-8-sig")
if re.search(r"@[A-Z]+@", html):
    raise SystemExit("HTML contains unexpanded template variables")
for ext in (".loader.js", ".framework.js", ".data", ".wasm"):
    files = list((root / "Build").glob("*" + ext))
    if len(files) != 1 or files[0].stat().st_size == 0:
        raise SystemExit("Missing or ambiguous payload: " + ext)
    path = files[0]
    if path.relative_to(root).as_posix() not in html:
        raise SystemExit("Payload not referenced: " + path.name)
    if ext == ".wasm":
        with path.open("rb") as binary:
            if binary.read(4) != b"\x00asm":
                raise SystemExit("Invalid WebAssembly header")
print("Evolution HTML5 package verified")
