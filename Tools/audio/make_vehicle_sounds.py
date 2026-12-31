#!/usr/bin/env python3
"""Turns the raw generated vehicle recordings (made by moss_sfx.py from *_prompts.json) into the files the game plays.

  python3 Tools/audio/make_vehicle_sounds.py RAW_FOLDER jeep|auto [--report]

Loops: the steadiest stretch is cut out, slow swells are levelled, the end is faded into the beginning, and the loudness set to
RMS 0.125 so the game can fade between them. One-shots: trimmed to their event. Writes Game/Assets/_Project/Audio/Vehicles/<Vehicle>/
SFX_<Vehicle>_*.wav (48 kHz mono) and <vehicle>_sounds.json: the pitch of each engine loop and how pitch follows the revs. Needs numpy,
scipy and soundfile."""

import json
import os
import sys
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfiltfilt

raw, vehicle = sys.argv[1], sys.argv[2]
Name = vehicle.capitalize()
SR = 48000
OUT = os.path.join(os.path.dirname(__file__), "../../Game/Assets/_Project/Audio/Vehicles", Name)


def rms(x):
    return float(np.sqrt(np.mean(x**2)))


def read(name):
    x, r = sf.read(os.path.join(raw, name + ".wav"))
    assert r == SR
    x = x if x.ndim == 1 else x.mean(1)
    return sosfiltfilt(butter(2, 25, "high", fs=SR, output="sos"), x)  # rumble below hearing only eats headroom


def envelope(x, seconds):
    n = int(seconds * SR)
    return np.sqrt(np.convolve(np.pad(x**2, n // 2, "reflect"), np.ones(n) / n, "same")[n // 2 : n // 2 + len(x)] + 1e-12)


def loop(x, seconds, level=0.8, fade=0.5, beat=15):
    """The steadiest stretch, evened out over `level` seconds, its tail faded into its head at the best-matching point."""
    n, f = int(seconds * SR), int(fade * SR)
    e = envelope(x, 0.4)
    best = min(range(0, len(x) - n - f, SR // 4), key=lambda i: np.std(np.log(e[i : i + n + f])))
    y = x[best : best + n + f]
    y = y / envelope(y, level) * rms(y)
    # Slide the join by up to one engine beat so that the engine beats line up instead of cancelling.
    head = y[:f]
    slack = int(SR / beat)
    cut = max(range(n - slack, n, 24), key=lambda c: float(np.dot(head[: f - 1], y[c : c + f - 1])))
    w = np.sqrt(np.linspace(0, 1, f))
    z = y[:cut].copy()
    z[:f] = y[:f] * w + y[cut : cut + f] * w[::-1]
    z = z / rms(z) * 0.125
    for _ in range(4):  # a single cylinder is all sharp beats: round them off instead of clipping
        if abs(z).max() > 0.75:
            z = 0.75 * np.tanh(z / 0.75)
            z = z / rms(z) * 0.125
    return z, best / SR


def note(x, low=30, high=260):
    """Strongest low harmonic of the firing note."""
    n = 1 << 17
    s = np.abs(np.fft.rfft(x[:n] * np.hanning(min(n, len(x))), n))
    f = np.fft.rfftfreq(n, 1 / SR)
    k = (f > low) & (f < high)
    return float(f[k][np.argmax(s[k])])


def ends(x, a=0.004, b=0.03):
    x = x.copy()
    i, j = int(a * SR), int(b * SR)
    x[:i] *= np.linspace(0, 1, i)
    x[-j:] *= np.linspace(1, 0, j)
    return x


def save(name, x):
    assert abs(x).max() < 1, name + " clips"
    os.makedirs(OUT, exist_ok=True)
    sf.write(os.path.join(OUT, f"SFX_{Name}_{name}.wav"), x, SR, subtype="PCM_16")
    print(f"{name:8} {len(x) / SR:5.2f} s  rms {rms(x):.3f}  peak {abs(x).max():.2f}")


def once(x, a, b, gain=None, peak=None, start=0.004, end=0.1):
    x = x[int(a * SR) : int(b * SR)]
    return ends(x * (gain if gain else peak / abs(x).max()), start, end)


def settle(s, at):
    k = int(at * SR)
    s = s.copy()
    s[k:] *= np.linspace(1, 0, len(s) - k) ** 1.5
    return s  # the idle loop takes over underneath


# Engine loops: (file, raw recording, from second, to second, seconds of loop, note). Notes are on the vehicle's own scale: the jeep's
# is the strongest harmonic brought down so that 45 Hz = 850 rpm; the auto's is the real number of firings a second.
if vehicle == "jeep":
    PULLING = [
        ("Idle", "moss_jeep_idle", 0, 99, 12, 44.7),
        ("Medium", "j_medium", 0, 99, 8, 57.0),
        ("Hill", "moss_jeep_hill", 0, 99, 12, 90.0),
    ]
    COASTING = [PULLING[0], ("Overrun", "j_overrun", 0, 99, 9, 72.0)]
    SCALE = {"startFiresAt": 0.55, "idleRpm": 850, "idleNote": 45, "noteRise": 0.75, "revRange": 2000}
    RATTLE, HORN = "j_rattle", ("j_horn", 2.62, 3.78, 0.9)
    START = settle(once(read("moss_jeep_start"), 1.37, 4.37, gain=0.36, end=0.03), 1.1)
    STOP = once(read("j_stop"), 4.22, 5.8, gain=0.45, start=0.02, end=0.3)
    LEVER = once(read("j_clunk"), 2.15, 2.75, peak=0.5, start=0.002)
else:
    # fs_* are recordings from freesound.org (docs/ATTRIBUTION.md): a Bajaj auto by kalhan, a Thai tuk-tuk by kyles.
    PULLING = [
        ("Idle", "fs_261055", 23.5, 37, 11, 10.0),
        ("Medium", "fs_177754", 22, 27, 4.2, 23.6),
        ("High", "fs_261050", 6.9, 10, 2.4, 45.0),
    ]
    COASTING = [PULLING[0], ("Overrun", "fs_261050", 11.5, 17.8, 5.4, 49.5)]
    SCALE = {"startFiresAt": 0.5, "idleRpm": 1300, "idleNote": 10.4, "noteRise": 1.0, "revRange": 3000}
    RATTLE, HORN = "a_rattle", ("a_horn", 1.6, 4.2, 2.2)
    s = read("fs_261055")
    START = settle(once(s, 1.45, 4.4, gain=0.12 / rms(s[int(2.4 * SR) : int(4.4 * SR)]), end=0.03), 1.1)
    STOP = once(s, 38.0, 40.6, gain=0.10 / rms(s[int(30 * SR) : int(37 * SR)]), start=0.02, end=0.3)
    c = read("fs_261061")
    k = int(np.argmax(abs(c))) / SR
    LEVER = once(c, k - 0.03, k + 0.4, peak=0.4, start=0.002)

done = set()
for file, source, a, b, seconds, n in PULLING + COASTING:
    if file in done:
        continue
    done.add(file)
    y, at = loop(read(source)[int(a * SR) : int(b * SR)], seconds, beat=min(n, 45) if vehicle == "auto" else 15)
    save(file, y)
    if "--report" in sys.argv:
        print(f"         from {a + at:.1f} s, strongest harmonic {note(y):.1f} Hz")
save("Rattle", loop(read(RATTLE), 11, 3, 0.3)[0])
save("Horn", loop(read(HORN[0])[int(HORN[1] * SR) : int(HORN[2] * SR)], HORN[3], 0.3, 0.12)[0])
save("Start", START)
save("Stop", STOP)
save("Lever", LEVER)


def rows(family):
    return [{"file": f"SFX_{Name}_{r[0]}", "note": r[5]} for r in family]


Path(os.path.join(OUT, vehicle + "_sounds.json")).write_text(
    json.dumps({"pulling": rows(PULLING), "coasting": rows(COASTING), **SCALE}, indent=1), encoding="utf-8"
)
