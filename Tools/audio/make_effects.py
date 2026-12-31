"""Cut the game's short effects (steps by surface, splashes, crashes, glass, fire, explosions, doors) out of recordings.

Run:  python3 Tools/audio/make_effects.py <folder of recordings named by Freesound number> Game/Assets/_Project/Audio/Effects
Every footfall or hit in a recording is found from its loudness; the ones that stand clearest above the background are kept, trimmed,
brought to
the same strength and written as SFX_[Group]_[number].wav (48 kHz, mono). effect_sources.json beside them says which recording each came
from.
"""

import glob
import json
import os
import subprocess
import sys
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

SRC, OUT = sys.argv[1], sys.argv[2]
R = 48000
# group: (recordings, how many, longest in seconds, loudness of the loudest 50 ms in dB, low cut in Hz)
STEPS = {
    "Tarmac": ([538949, 244310, 117318, 418490, 335178], 10),
    "Gravel": ([398263, 342413, 520880], 10),
    "Soil": ([545511, 474414, 486947], 10),
    "Leaves": ([62974, 474113, 119765], 10),
    "Grass": ([485487, 505833, 331167], 10),
    "Concrete": ([205748, 554380, 412457], 10),
    "Water": ([335179, 418373, 265582], 10),
}
HITS = {
    "Splash_Big": ([530145, 530146, 530147], 3, 3.2, -14, 60),
    "Splash_Small": ([524524], 5, 1.4, -18, 90),
    "Swim": ([267566, 372518], 8, 0.9, -23, 120),
    "Crash_Hard": ([237375, 245714], 4, 2.6, -11, 35),
    "Crash": ([471190, 340539, 416073], 5, 1.5, -14, 40),
    "Knock": ([340539, 416073], 4, 0.5, -19, 50),
    "Glass": ([444134, 554565, 554570, 389804], 5, 1.8, -16, 250),
    "Explosion": ([587193, 587194, 587198, 542026], 4, 5.0, -9, 20),
    "Door": ([607912, 503305, 506138], 4, 1.4, -24, 90),
    # the urumi (all CC0)
    "Whoosh": ([451127, 451128, 430056], 6, 0.6, -16, 120),
    "Steel": ([464436, 542516, 417035, 181265], 4, 1.1, -19, 250),
    "Cut": ([217317, 217328, 217320, 217326, 148973], 5, 0.8, -14, 60),
    "Hurt_Man": ([547202, 547193, 547195, 547204, 547205, 547191], 6, 1.4, -15, 90),
    "Hurt_Woman": ([475296], 3, 1.4, -15, 140),
    "Body_Fall": ([266346, 82027, 346692, 614064], 4, 1.0, -17, 45),
}
LOOPS = {"Fire": ([166258, 422742, 466781], 3, 8.0, -20, 60)}


def load(n, cut):
    p = f"{SRC}/{n}.src"
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", p, "-ac", "1", "-ar", str(R), "-f", "f32le", "-"], capture_output=True, check=True
    ).stdout
    return sosfilt(butter(3, cut, "high", fs=R, output="sos"), np.frombuffer(raw, np.float32).astype(np.float64))


def level(x, ms=10):
    n = int(R * ms / 1000)
    m = len(x) // n
    return 10 * np.log10(np.mean(x[: m * n].reshape(m, n) ** 2, 1) + 1e-12), n


def events(x, apart, longest, clear=12.0):
    e, n = level(x, 5)
    floor = np.percentile(e, 25)
    k = max(1, int(apart * 200))
    found = []
    for i in range(1, len(e) - 1):
        lo, hi = max(0, i - k), min(len(e), i + k)
        if e[i] < floor + clear or e[i] < e[lo:hi].max():
            continue
        a = i
        while a > max(0, i - 14) and e[a - 1] > floor + 5:
            a -= 1  # back to where it begins (heel before ball)
        b = i
        quiet = 0
        while b < min(len(e) - 1, a + int(longest * 200)) and quiet < 12:
            b += 1
            quiet = quiet + 1 if e[b] < max(floor + 4, e[i] - 34) else 0
        nxt = [j for j in range(i + int(k * 0.8), b) if e[j] > e[i] - 6]
        b = nxt[0] - 4 if nxt else b
        if b - a > 12:
            found.append((e[i] - floor, max(0, a * n - int(0.004 * R)), b * n))
    return found


def shape(c, loud, tail=0.05):
    c = c.copy()
    f = int(0.002 * R)
    c[:f] *= np.linspace(0, 1, f)
    t = min(len(c) // 2, int(tail * R))
    c[-t:] *= np.cos(np.linspace(0, np.pi / 2, t)) ** 2
    e, _ = level(c, 50 if len(c) > R * 0.1 else 20)
    c *= 10 ** ((loud - e.max()) / 20)
    peak = np.abs(c).max()
    return np.tanh(c / peak * 1.05) * 0.89 / np.tanh(1.05) if peak > 0.89 else c


def loop(c, over=0.6):
    n = int(over * R)
    w = np.sqrt(np.linspace(0, 1, n))
    out = c[:-n].copy()
    out[:n] = out[:n] * w + c[-n:] * w[::-1]
    return out


os.makedirs(OUT, exist_ok=True)
[os.remove(f) for f in glob.glob(OUT + "/SFX_*.wav")]
sources = {}
report = []


def write(group, k, c, src, note):
    name = f"SFX_{group}_{k:02d}"
    sf.write(f"{OUT}/{name}.wav", c.astype(np.float32), R, subtype="PCM_16")
    sources[name] = src
    report.append((group, src, round(len(c) / R, 2), note))


for surface, (recs, many) in STEPS.items():
    pool = []
    for n in recs:
        x = load(n, 55)
        f = sorted(events(x, 0.30, 0.42), reverse=True)[:40]
        if len(f) < 3:
            continue
        loud = np.median([level(x[a:b], 20)[0].max() for _, a, b in f])
        f = [(s, a, b) for s, a, b in f if abs(level(x[a:b], 20)[0].max() - loud) < 6 and (b - a) / R > 0.09]
        pool.append((np.median([s for s, _, _ in f[:many]]) if f else 0, n, x, f))
    pool.sort(key=lambda p: -p[0] * min(1, len(p[3]) / 5))
    k = 0  # one pair of shoes, or two, not five
    for rank, (_clear, n, x, f) in enumerate(pool[:2]):
        for s, a, b in f[: many - k if rank else max(many - 4, 6) if len(pool) > 1 else many]:
            k += 1
            write("Step_" + surface, k, shape(x[a:b], -20), n, f"clear {s:.0f} dB")
for group, (recs, many, longest, loud, cut) in HITS.items():
    k = 0
    each = int(np.ceil(many / len(recs)))
    for n in recs:
        x = load(n, cut)
        f = sorted(events(x, longest * 0.45, longest, 9), reverse=True)[:each] or [(0, 0, min(len(x), int(longest * R)))]
        for s, a, b in f:
            if k < many:
                k += 1
                write(group, k, shape(x[a:b], loud, 0.25 if longest > 1 else 0.06), n, f"clear {s:.0f} dB")
for group, (recs, _many, longest, loud, cut) in LOOPS.items():
    for k, n in enumerate(recs, 1):
        x = load(n, cut)
        w = min(len(x), int(longest * R))
        e, m = level(x, 100)
        q = w // m
        best = min(range(max(1, len(e) - q)), key=lambda i: np.std(e[i : i + q])) * m
        c = loop(x[best : best + w]) if w > R * 1.5 else x[:w]
        e, _ = level(c, 50)
        write(group, k, np.tanh(c * 10 ** ((loud - np.median(e)) / 20)), n, "loop")
Path(OUT + "/effect_sources.json").write_text(json.dumps(sources, indent=1), encoding="utf-8")
for g in dict.fromkeys(r[0] for r in report):
    r = [x for x in report if x[0] == g]
    print(g, len(r), "|", "; ".join(f"{a[1]} {a[2]}s {a[3]}" for a in r))
