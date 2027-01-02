"""The sums behind the vehicles' sounds: how loud, how steady, how a stretch of a recording becomes a loop without a seam, and its note."""

import numpy as np

SR = 48000


def rms(x):
    return float(np.sqrt(np.mean(x**2)))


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
