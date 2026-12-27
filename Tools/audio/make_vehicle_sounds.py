#!/usr/bin/env python3
"""Turns the raw generated jeep recordings (made by moss_sfx.py from jeep_prompts.json) into the files the game plays.

  python3 Tools/audio/make_vehicle_sounds.py RAW_FOLDER [--report]

Loops: the steadiest stretch is cut out, slow swells are levelled, the end is faded into the beginning, and the loudness set to
RMS 0.125 so the game can fade between them. One-shots: trimmed to their event. Writes Game/Assets/_Project/Audio/Vehicles/Jeep/
SFX_Jeep_*.wav (48 kHz mono) and jeep_sounds.json, the pitch of each engine loop. Needs numpy, scipy and soundfile."""
import json, os, sys
import numpy as np, soundfile as sf
from scipy.signal import butter, sosfiltfilt
SR = 48000; OUT = os.path.join(os.path.dirname(__file__), '../../Game/Assets/_Project/Audio/Vehicles/Jeep')
raw = sys.argv[1]
rms = lambda x: float(np.sqrt(np.mean(x ** 2)))

def read(name):
    x, r = sf.read(os.path.join(raw, name + '.wav')); assert r == SR; x = x if x.ndim == 1 else x.mean(1)
    return sosfiltfilt(butter(2, 25, 'high', fs=SR, output='sos'), x)            # rumble below hearing only eats headroom

def envelope(x, seconds): n = int(seconds * SR); return np.sqrt(np.convolve(np.pad(x ** 2, n // 2, 'reflect'), np.ones(n) / n, 'same')[n // 2:n // 2 + len(x)] + 1e-12)

def loop(x, seconds, level=0.8, fade=0.5):
    """The steadiest stretch, evened out over `level` seconds, its tail faded into its head at the best-matching point."""
    n, f = int(seconds * SR), int(fade * SR); e = envelope(x, 0.4); best = min(range(0, len(x) - n - f, SR // 4), key=lambda i: np.std(np.log(e[i:i + n + f])))
    y = x[best:best + n + f]; y = y / envelope(y, level) * rms(y)
    # Slide the join by up to a fifteenth of a second so that the engine beats line up instead of cancelling.
    head = y[:f]; slack = SR // 15; cut = max(range(n - slack, n, 24), key=lambda c: float(np.dot(head[:f - 1], y[c:c + f - 1])))
    w = np.sqrt(np.linspace(0, 1, f)); z = y[:cut].copy(); z[:f] = y[:f] * w + y[cut:cut + f] * w[::-1]
    return z / rms(z) * 0.125, best / SR

def note(x, low=30, high=260):
    """Strongest low harmonic of the firing note."""
    n = 1 << 17; s = np.abs(np.fft.rfft(x[:n] * np.hanning(min(n, len(x))), n)); f = np.fft.rfftfreq(n, 1 / SR); k = (f > low) & (f < high); return float(f[k][np.argmax(s[k])])

def ends(x, a=0.004, b=0.03): x = x.copy(); i, j = int(a * SR), int(b * SR); x[:i] *= np.linspace(0, 1, i); x[-j:] *= np.linspace(1, 0, j); return x

def save(name, x):
    assert abs(x).max() < 1, name + ' clips'; os.makedirs(OUT, exist_ok=True); sf.write(os.path.join(OUT, f'SFX_Jeep_{name}.wav'), x, SR, subtype='PCM_16')
    print(f'{name:8} {len(x) / SR:5.2f} s  rms {rms(x):.3f}  peak {abs(x).max():.2f}')

# (file, raw recording, seconds, note the game treats it as). The note is the pitch the ear follows, on the scale the game uses
# (45 Hz = 850 rpm); each is the strongest harmonic measured by --report brought down to that scale.
PULLING = [('Idle', 'moss_jeep_idle', 12, 44.7), ('Medium', 'j_medium', 8, 57.0), ('Hill', 'moss_jeep_hill', 12, 90.0)]
COASTING = [('Idle', 'moss_jeep_idle', 12, 44.7), ('Overrun', 'j_overrun', 9, 72.0)]
FIRE = 0.55                                                                    # seconds of cranking kept before the engine catches
done = set()
for file, source, seconds, n in PULLING + COASTING:
    if file in done: continue
    done.add(file); y, at = loop(read(source), seconds); save(file, y)
    if '--report' in sys.argv: print(f'         from {at:.1f} s, strongest harmonic {note(y):.1f} Hz')
for file, source, seconds, level, fade in [('Tyres', 'j_tyres', 12, 1.5, .5), ('Rattle', 'j_rattle', 11, 3, .3)]: save(file, loop(read(source), seconds, level, fade)[0])
save('Horn', loop(read('j_horn')[int(2.62 * SR):int(3.78 * SR)], 0.9, 0.3, 0.12)[0])

s = read('moss_jeep_start'); c = int((1.92 - FIRE) * SR); s = s[c:c + int(3.0 * SR)] * 0.36                    # crank, catch, settle; the idle loop takes over underneath
k = int(1.1 * SR); s[k:] *= np.linspace(1, 0, len(s) - k) ** 1.5; save('Start', ends(s))
s = read('j_stop')[int(4.22 * SR):int(5.8 * SR)] * 0.45; save('Stop', ends(s, 0.02, 0.3))
s = read('j_clunk')[int(2.15 * SR):int(2.75 * SR)]; save('Lever', ends(s / abs(s).max() * 0.5, 0.002, 0.1))
json.dump({'pulling': [{'file': 'SFX_Jeep_' + f, 'note': n} for f, _, _, n in PULLING], 'coasting': [{'file': 'SFX_Jeep_' + f, 'note': n} for f, _, _, n in COASTING], 'startFiresAt': FIRE}, open(os.path.join(OUT, 'jeep_sounds.json'), 'w'), indent=1)
