"""Cuts the festival's drum music into a loop and finds its beats, so that the drummers in the game strike with it.

Recording: "Chenda melam at temple 02.ogg" by Vis M, CC BY 4.0, https://commons.wikimedia.org/wiki/File:Chenda_melam_at_temple_02.ogg
Run:  python3 Tools/audio/make_festival.py <recording> <output folder> [seconds from the start]      writes AMB_Festival_Melam.ogg and
AMB_Festival_Melam.json (beats: seconds and strength 0 to 1)
"""

import json
import subprocess
import sys
from pathlib import Path

import numpy as np
from scipy.ndimage import maximum_filter1d, uniform_filter1d
from scipy.signal import butter, sosfiltfilt, stft

RATE, HOP, LENGTH = 44100, 256, 75.0
src, out = sys.argv[1], sys.argv[2]
x = np.frombuffer(
    subprocess.run(
        ["ffmpeg", "-v", "error", "-i", src, "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True
    ).stdout,
    np.float32,
).astype(float)
x = sosfiltfilt(butter(2, 45, "highpass", fs=RATE, output="sos"), x)


def onsets(y):  # how much louder each moment is than the one before, over all pitches
    _, _, z = stft(y, RATE, nperseg=1024, noverlap=1024 - HOP, boundary=None)
    m = np.log1p(80 * np.abs(z))
    d = np.maximum(0, m[:, 2:] - m[:, :-2]).mean(0)
    return np.concatenate([[0, 0], d]) - uniform_filter1d(np.concatenate([[0, 0], d]), int(0.4 * RATE / HOP))


o = onsets(x)
fr = RATE / HOP
loud = uniform_filter1d(x * x, int(4 * RATE))[::HOP][: len(o)] ** 0.5
n = int(LENGTH * fr)
if len(sys.argv) > 3:
    start = int(float(sys.argv[3]) * fr)
else:  # the steadiest loud stretch
    best, start = -1, 0
    for s in range(int(5 * fr), len(o) - n - int(12 * fr), int(2 * fr)):
        w = loud[s : s + n]
        q = w.mean() - 1.5 * w.std()
        best, start = max((best, start), (q, s))
start += int(np.argmax(o[start : start + int(fr)]))
look = int(4 * fr)
a = o[start : start + look]
ends = range(start + n - int(6 * fr), min(start + n + int(6 * fr), len(o) - look))
score = [np.corrcoef(a, o[e : e + look])[0, 1] for e in ends]
end = ends[int(np.argmax(score))]  # where the same figure begins again
i, j, f = start * HOP, end * HOP, int(0.03 * RATE)
lead = int(0.012 * RATE)
y = x[i - lead : j - lead].copy()
fade = np.linspace(0, 1, f)
y[-f:] = y[-f:] * np.sqrt(1 - fade) + x[i - lead - f : i - lead] * np.sqrt(fade)
level = uniform_filter1d(y * y, int(3 * RATE), mode="wrap") ** 0.5
y *= (np.median(level) / np.maximum(level, 1e-4)) ** 0.6
y = np.tanh(y / np.percentile(np.abs(y), 99.7) * 0.9) * 0.89
b = onsets(np.concatenate([y, y[:RATE]]))
m = len(y) // HOP
b = b[:m]
peak = (b == maximum_filter1d(b, int(0.09 * fr))) & (b > np.percentile(b, 78))
k = np.nonzero(peak)[0]
at = (k * HOP + 700) / RATE
at = np.clip(at, 0, len(y) / RATE - 0.001)
s = b[k]
s = np.clip((s - np.percentile(s, 5)) / (np.percentile(s, 95) - np.percentile(s, 5)), 0, 1)
y.astype(np.float32).tofile("/tmp/melam.f32")
subprocess.run(
    [
        "ffmpeg",
        "-v",
        "error",
        "-y",
        "-f",
        "f32le",
        "-ar",
        str(RATE),
        "-ac",
        "1",
        "-i",
        "/tmp/melam.f32",
        "-c:a",
        "libvorbis",
        "-q:a",
        "6",
        f"{out}/AMB_Festival_Melam.ogg",
    ],
    check=True,
)
Path(f"{out}/AMB_Festival_Melam.json").write_text(
    json.dumps({"at": [round(float(t), 3) for t in at], "strength": [round(float(t), 2) for t in s]}, separators=(",", ":")),
    encoding="utf-8",
)
print(
    f"from {start / fr:.1f} s, {len(y) / RATE:.2f} s, the same figure again {max(score):.2f}, {len(at)} beats, "
    f"{len(at) / (len(y) / RATE):.1f} a second"
)
