"""Finds every footfall or knock in a recording by its loudness."""

import numpy as np

R = 48000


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
