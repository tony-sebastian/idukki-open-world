#!/usr/bin/env python3
"""Cuts the running-water and tyre loops from freesound.org recordings (docs/ATTRIBUTION.md), given as RAW/<sound id>.src:
  python3 Tools/audio/make_water_beds.py RAW [report]
For each loop the steadiest stretch of the recording is found (no voices, birds, bumps), levelled, and its end faded into its start."""

import itertools
import os
import subprocess
import sys

import numpy as np
from scipy.ndimage import uniform_filter1d
from scipy.signal import butter, sosfiltfilt

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Game/Assets/_Project/Audio")
R = 48000
LOOPS = [
    ("Nature/AMB_Water_Brook", "437318", 18, 110, 11000),
    ("Nature/AMB_Water_River", "168900", 22, 60, 9000),
    ("Nature/AMB_Water_Falls", "569316", 20, 45, 10000),
    ("Vehicles/SFX_Tyres_Gravel", "251662", 9, 90, 9000),
    ("Vehicles/Jeep/SFX_Jeep_Tyres", "188507", 12, 60, 9000),
    ("Vehicles/Auto/SFX_Auto_Tyres", "188507", 10, 110, 9000),
]


def load(raw, source):
    p = subprocess.run(
        ["ffmpeg", "-loglevel", "error", "-i", f"{raw}/{source}.src", "-f", "f32le", "-ac", "1", "-ar", str(R), "-"],
        capture_output=True,
        check=True,
    ).stdout
    return np.frombuffer(p, np.float32).astype(float)


def bands(x):
    """Level (dB) in seven octaves every quarter second."""
    n = R // 4
    m = len(x) // n
    s = np.abs(np.fft.rfft(x[: m * n].reshape(m, n) * np.hanning(n), axis=1)) ** 2
    f = np.fft.rfftfreq(n, 1 / R)
    e = [90, 180, 360, 720, 1440, 2880, 5760, 11000]
    return np.stack([10 * np.log10(s[:, (f >= a) & (f < b)].sum(1) + 1e-9) for a, b in itertools.pairwise(e)], 1)


def steadiest(x, seconds):
    b = bands(x)
    w = min(int(seconds * 4), len(b))
    best = min(range(0, len(b) - w + 1, 2), key=lambda i: b[i : i + w].std(0).max())
    return best / 4, b[best : best + w].std(0)


def main():
    raw = sys.argv[1]
    if "report" in sys.argv:
        for f in sorted(os.listdir(raw)):
            if f[:-4] in sys.argv[3:]:
                x = load(raw, f[:-4])
                at, sd = steadiest(x, 14)
                b = bands(x[int(at * R) : int((at + 14) * R)]).mean(0)
                print(
                    f[:-4],
                    round(len(x) / R),
                    "s best at",
                    at,
                    "unsteadiness",
                    np.round(sd, 1),
                    "spectrum",
                    np.round(b - b.max()).astype(int),
                    "peak",
                    round(abs(x).max(), 2),
                )
        return
    for name, source, seconds, low, high in LOOPS:
        x = load(raw, source)
        f = 2 * R
        at, _ = steadiest(x, seconds + 2)
        x = x[int(at * R) : int((at + seconds + 2) * R)]
        x = sosfiltfilt(butter(2, [low, high], "band", fs=R, output="sos"), x)
        e = np.sqrt(uniform_filter1d(x**2, 2 * R) + 1e-12)
        x = x / e
        w = np.sqrt(np.linspace(0, 1, f))
        y = x[:-f].copy()
        y[:f] = x[:f] * w + x[-f:] * w[::-1]
        y *= 0.125 / np.sqrt((y**2).mean())
        y = 0.8 * np.tanh(y / 0.8)
        if name.startswith("Vehicles"):
            subprocess.run(
                [
                    "ffmpeg",
                    "-y",
                    "-loglevel",
                    "error",
                    "-f",
                    "f32le",
                    "-ar",
                    str(R),
                    "-ac",
                    "1",
                    "-i",
                    "-",
                    "-c:a",
                    "pcm_s16le",
                    f"{ROOT}/{name}.wav",
                ],
                input=y.astype(np.float32).tobytes(),
                check=True,
            )
        else:
            subprocess.run(
                [
                    "ffmpeg",
                    "-y",
                    "-loglevel",
                    "error",
                    "-f",
                    "f32le",
                    "-ar",
                    str(R),
                    "-ac",
                    "1",
                    "-i",
                    "-",
                    "-c:a",
                    "libvorbis",
                    "-q:a",
                    "5",
                    f"{ROOT}/{name}.ogg",
                ],
                input=y.astype(np.float32).tobytes(),
                check=True,
            )
        print(name, "from", source, "at", at, "s,", round(len(y) / R, 1), "s, peak", round(abs(y).max(), 2))


if __name__ == "__main__":
    main()
