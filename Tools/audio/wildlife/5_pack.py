"""Step 5: levels every call to the same loudness and writes the game's files and the list of who recorded what."""

import json, sys, numpy as np, soundfile as sf, subprocess, os
from scipy.signal import butter, sosfilt, resample_poly

OUT = sys.argv[1]
q = json.load(open("cut.json"))
M = json.load(open("meta.json"))
seen = set()
rows = []
n = {}
for c in q:
    sig = (c["k"], c["len"], c["snr"], c["after"])
    if sig in seen:
        continue  # the same recording uploaded twice
    seen.add(sig)
    x, r = sf.read(f"cut/{c['file']}.wav")
    w = sosfilt(butter(1, 900, "high", fs=r, output="sos"), x) * 1.3 + x * 0.3  # roughly how loud the ear finds it
    m = r // 20
    e = np.sqrt(np.convolve(w**2, np.ones(m) / m, "same"))
    a = np.sqrt((w[e > e.max() * 0.25] ** 2).mean())
    y = x * min(0.11 / a, 0.75 / abs(x).max())
    y = resample_poly(y, 2, 3)
    i = n.get(c["k"], 0)
    n[c["k"]] = i + 1
    name = f"SFX_Bird_{c['k']}_{i}"
    subprocess.run(
        [
            "ffmpeg",
            "-y",
            "-loglevel",
            "error",
            "-f",
            "f32le",
            "-ar",
            "32000",
            "-ac",
            "1",
            "-i",
            "-",
            "-c:a",
            "libvorbis",
            "-q:a",
            "6",
            f"{OUT}/{name}.ogg",
        ],
        input=y.astype(np.float32).tobytes(),
        check=True,
    )
    s = M[c["f"]]
    rows.append(
        dict(
            file=name,
            species=s["taxon"],
            recordist=s["credit"],
            licence={"cc0": "CC0 1.0", "cc-by": "CC BY 4.0"}[s["lic"]],
            source=s["obs"],
            place=s["place"],
            start=c["at"],
            seconds=c["len"],
        )
    )
json.dump(rows, open(f"{OUT}/bird_sources.json", "w"), indent=1, ensure_ascii=False)
print(len(rows), "calls,", len(n), "species,", len({r["recordist"] for r in rows}), "recordists")
print([r["recordist"] for r in rows][:4])
print({k: v for k, v in n.items() if v < 2})
