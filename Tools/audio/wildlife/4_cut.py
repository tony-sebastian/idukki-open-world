"""Step 4: cuts the clearest calls out of the background and checks that each is still the same bird."""

import json
from pathlib import Path
from typing import Any

import numpy as np
import onnxruntime as o
import soundfile as sf
from scipy.ndimage import gaussian_filter, uniform_filter, uniform_filter1d
from scipy.signal import istft, resample_poly, stft

SR = 48000
R = json.loads(Path("scores.json").read_text(encoding="utf-8"))
M = json.loads(Path("meta.json").read_text(encoding="utf-8"))
L = [line.strip() for line in Path("/tmp/perch/labels.txt").read_text(encoding="utf-8").splitlines()][1:]
ix = {n: i for i, n in enumerate(L)}
S = o.InferenceSession("/tmp/perch/m.onnx")
src = Path(__import__("os").path.join(__import__("os").path.dirname(__file__), "1_find.py")).read_text(encoding="utf-8")
B = eval(src[src.index("B={") + 2 : src.index("}\nout") + 1])
BAND = {
    "koel": (600, 3200),
    "barbet_white_cheeked": (600, 2600),
    "barbet_coppersmith": (450, 1500),
    "crow_house": (400, 5000),
    "crow_large": (350, 4500),
    "myna": (700, 7000),
    "bulbul_whiskered": (1300, 5500),
    "bulbul_vented": (1200, 5000),
    "magpie_robin": (1500, 7500),
    "whistling_thrush": (1000, 5500),
    "dove": (350, 1300),
    "coucal": (200, 1100),
    "tailorbird": (1800, 7500),
    "sunbird": (3000, 9500),
    "parakeet": (1500, 7500),
    "kingfisher": (1500, 6500),
    "cuckoo": (500, 1900),
    "hawk_cuckoo": (900, 4200),
    "babbler": (1000, 6500),
    "lapwing": (1200, 6000),
    "junglefowl": (500, 4500),
    "peafowl": (400, 4500),
    "hornbill": (700, 5000),
    "kite": (1000, 5500),
    "serpent_eagle": (1000, 4500),
    "treepie": (500, 5000),
    "hill_myna": (700, 6500),
    "scimitar_babbler": (400, 2500),
    "iora": (1200, 5500),
    "owlet": (500, 2500),
    "racket_drongo": (900, 6500),
}


def label(x):
    y = resample_poly(x, 2, 3).astype(np.float32)
    y = y[:160000]
    y = np.pad(y, (0, 160000 - len(y)))
    return np.asarray(S.run(["label"], {"inputs": (y / abs(y).max() * 0.25)[None]})[0])[0]


out = []
for k, (lo, hi) in BAND.items():
    n = B[k]
    t = ix[n]
    c = [r for r in R if r["k"] == k and r["score"] > 7 and (r["top"] == n or r["score"] > r["topv"] - 1) and r["humv"] < r["score"] - 5]
    c.sort(key=lambda r: -r["score"])
    got = {}
    kept: list[dict[str, Any]] = []
    for r in c:
        if got.get(r["f"], 0) >= 2 or len(kept) >= 9:
            continue
        x, _ = sf.read(f"raw/{r['f']}.wav")
        a = max(0, int((r["t"] - 1.5) * SR))
        x = x[a : a + int(8 * SR)]
        f, tt, Z = stft(x, SR, nperseg=1536, noverlap=1152)
        P = abs(Z) ** 2
        b = (f >= lo) & (f <= hi)
        N = np.maximum(np.percentile(P, 30, axis=1, keepdims=True) * 2.2, 1e-14)
        snr = uniform_filter(P, (3, 5)) / N
        G = np.clip(1 - 1 / np.maximum(snr, 1e-3), 0, 1)
        G = gaussian_filter(G, (1.2, 1.5))
        G = np.where(snr > 2, G, G * 0.4)
        edge = np.interp(f, [lo * 0.75, lo, hi, hi * 1.25], [0, 1, 1, 0])
        G *= edge[:, None]
        e = 10 * np.log10((P * G**2)[b].sum(0) + 1e-14)
        pk = np.percentile(e, 99.5)
        dt = 384 / SR
        on = uniform_filter1d((e > pk - 22).astype(float), 5) > 0.5
        # phrases: sounds closer than 0.75 s belong together
        idx = np.where(on)[0]
        if len(idx) < 8:
            continue
        sp = np.split(idx, np.where(np.diff(idx) > int(0.75 / dt))[0] + 1)
        sp = [(s[0], s[-1]) for s in sp if len(s) * dt > 0.06]
        if not sp:
            continue
        s = max(sp, key=lambda s: min((s[1] - s[0]) * dt, 5) + 0.15 * (e[s[0] : s[1] + 1].max() - pk))
        i0, i1 = s
        if (i1 - i0) * dt > 5.5:  # end a long run at a gap between notes
            w = np.arange(i0 + int(3.2 / dt), i0 + int(5.4 / dt))
            i1 = int(w[np.argmin(uniform_filter1d(e, 7)[w])])
        inside = np.median(e[i0:i1][on[i0:i1]])
        band = P[b]
        noise = 10 * np.log10(np.percentile(band, 30, axis=1).sum() + 1e-14)
        raw = 10 * np.log10(np.percentile(band.sum(0)[i0 : i1 + 1], 85) + 1e-14)
        _, y = istft(Z * G, SR, nperseg=1536, noverlap=1152)
        u = max(0, int((i0 * dt - 0.05) * SR))
        v = min(len(y), int((i1 * dt + 0.16) * SR))
        y = y[u:v].copy()
        if len(y) < 0.25 * SR:
            continue
        fi, fo = int(0.03 * SR), int(min(0.15, len(y) / SR * 0.3) * SR)
        y[:fi] *= np.linspace(0, 1, fi) ** 2
        y[-fo:] *= np.linspace(1, 0, fo) ** 1.5
        z = label(y)
        rank = int((z > z[t]).sum())
        h = max(
            z[ix[q]]
            for q in (
                "Speech",
                "Human_voice",
                "Male_speech_and_man_speaking",
                "Female_speech_and_woman_speaking",
                "Dog",
                "Vehicle_horn_and_car_horn_and_honking",
            )
        )
        clip = (abs(x) > 0.985).mean()
        kept.append(
            {
                "k": k,
                "f": r["f"],
                "at": round(a / SR + u / SR, 2),
                "len": round(len(y) / SR, 2),
                "snr": round(raw - noise, 1),
                "rank": rank,
                "after": round(float(z[t]), 1),
                "before": round(r["score"], 1),
                "hum": round(float(h), 1),
                "clipped": round(float(clip), 4),
                "y": y,
            }
        )
        got[r["f"]] = got.get(r["f"], 0) + 1
    ok = [q for q in kept if q["snr"] >= 9 and q["rank"] <= 1 and q["after"] > 6 and q["hum"] < q["after"] - 4 and q["clipped"] < 0.002]
    ok.sort(key=lambda q: -(q["after"] + 0.25 * min(q["snr"], 30)))
    final = []
    for q in ok:
        if (
            sum(p["f"] == q["f"] for p in final) < 2
            and len(final) < 5
            and not any(p["f"] == q["f"] and abs(p["at"] - q["at"]) < 4 for p in final)
        ):
            final.append(q)
    for i, q in enumerate(final):
        y = q.pop("y")
        sf.write(f"cut/{k}_{i}.wav", y / abs(y).max() * 0.8, SR)
        q["file"] = f"{k}_{i}"
        q["lic"] = M[q["f"]]["lic"]
        q["obs"] = M[q["f"]]["obs"]
        out.append(q)
    print(
        f"{k:22} tried {len(kept)} kept {len(final)}  "
        + "  ".join(f"{q['len']}s/{q['snr']}dB/{q['after']}{'c' if q['lic'] == 'cc0' else ''}" for q in final),
        flush=True,
    )
Path("cut.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
print(len(out))
