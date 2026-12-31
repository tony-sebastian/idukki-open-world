"""Step 2: downloads the best candidates, one at a time, as 48 kHz mono WAV."""

import json
import os
import subprocess
import time
import urllib.request
from pathlib import Path

d = json.loads(Path("found.json").read_text(encoding="utf-8"))
os.makedirs("raw", exist_ok=True)
meta = {}
for k, found in d.items():
    n = 16 if k in ("cicada", "frog_bush") else 9
    rows = sorted(found, key=lambda r: (not r["india"], r["grade"] != "research"))[:n]
    for i, r in enumerate(rows):
        f = f"raw/{k}_{i:02}"
        try:
            req = urllib.request.Request(r["url"], headers={"User-Agent": "IdukkiGameTools/1.0"})
            b = urllib.request.urlopen(req, timeout=60).read(25_000_000)
            Path(f + ".src").write_bytes(b)
            subprocess.run(
                ["ffmpeg", "-y", "-loglevel", "error", "-t", "150", "-i", f + ".src", "-ac", "1", "-ar", "48000", f + ".wav"], check=True
            )
            os.remove(f + ".src")
            meta[f"{k}_{i:02}"] = r
        except Exception as e:
            print("skip", f, str(e)[:80])
        time.sleep(0.4)
    Path("meta.json").write_text(json.dumps(meta, indent=1), encoding="utf-8")
print(len(meta), "files")
