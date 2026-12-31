"""Where the water of these slopes runs."""

import heapq

import numba as nb
import numpy as np
from scipy import ndimage as nd
from small_map import FALL, MARGIN, STEP, XX, ZZ, place, smooth


@nb.njit(cache=True)
def drain(h):
    """Where the water of every cell goes, hollows filled as a pond fills (priority flood), and how much land lies above each cell."""
    n = h.shape[0]
    H = h.copy().ravel()
    to = np.full(n * n, -1)
    done = np.zeros(n * n, np.bool_)
    heap = [(0.0, 0)]
    heap.pop()
    order = np.empty(n * n, np.int64)
    k = 0
    for i in range(n):
        for j in (i, (n - 1) * n + i, i * n, i * n + n - 1):
            if not done[j]:
                done[j] = True
                heapq.heappush(heap, (H[j], j))
    while heap:
        c, i = heapq.heappop(heap)
        order[k] = i
        k += 1
        z, x = i // n, i % n
        for a in range(-1, 2):
            for b in range(-1, 2):
                u, v = z + a, x + b
                if (a or b) and 0 <= u < n and 0 <= v < n:
                    j = u * n + v
                    if not done[j]:
                        done[j] = True
                        H[j] = max(H[j], c + 0.002 * (1.414 if a and b else 1.0))
                        to[j] = i
                        heapq.heappush(heap, (H[j], j))
    area = np.ones(n * n)
    for q in range(n * n - 1, -1, -1):
        i = order[q]
        if to[i] >= 0:
            area[to[i]] += area[i]
    return H.reshape(n, n), to, area.reshape(n, n)


def waters(to, area, edge, least=2200, big=26000):
    """Every water with enough land above it, from its source down to where it meets another or leaves: the river, and streams."""
    A = area.ravel()
    E = edge.ravel() > -120
    wet = np.where((least < A) & E)[0]
    feeders = {}
    for i in wet:
        if to[i] >= 0:
            feeders.setdefault(int(to[i]), []).append(int(i))
    ends = [i for i in wet if to[i] < 0 or not (E[to[i]])]
    out = []
    todo = [(int(i), None) for i in ends]
    while todo:
        i, meets = todo.pop()
        line = [] if meets is None else [meets]
        while True:
            line.append(i)
            up = feeders.get(i, [])
            if not up:
                break
            m = max(up, key=lambda j: A[j])
            todo += [(j, i) for j in up if j != m]
            i = m
        if len(line) >= 28:
            out.append((line[::-1], A[line[1]]))  # shorter than 300 m: a ditch
    out.sort(key=lambda t: -t[1])
    return [(smooth([place(i) for i in length]), a, length) for length, a in out]


def cut_the_fall(h, stream, f, tall=46.0):
    """The stream falls off the hill in one drop: the rock below its lip is worn back to a wall, with a pool at its foot. Gives lip and
    pool."""
    y = nd.map_coordinates(f, [(stream[:, 1] + MARGIN) / STEP, (stream[:, 0] + MARGIN) / STEP], order=1)
    near = np.hypot(stream[:, 0] - FALL[0], stream[:, 1] - FALL[1]) < 260
    drop = [(y[i] - y[min(len(y) - 1, i + 14)]) if near[i] else -1 for i in range(len(y))]
    i = int(np.argmax(drop))
    j = i + next(k for k in range(1, 90) if y[i] - y[i + k] > tall)
    lip = stream[i]
    far = stream[j]
    low = y[j] - 1.0
    t = (far - lip) / np.linalg.norm(far - lip)
    s = (XX - lip[0]) * t[0] + (ZZ - lip[1]) * t[1]
    side = np.abs(-(XX - lip[0]) * t[1] + (ZZ - lip[1]) * t[0])
    L = np.linalg.norm(far - lip)
    wall = 14 + 16 * np.clip(s / L, 0, 1)
    floor = (
        low
        + np.where(s < 6, 1e3, 0)
        + 1.9 * np.clip(side - wall, 0, None)
        - 0.04 * np.clip(s - L, 0, 60)
        + 3.0 * np.clip(s - L - 30, 0, None)
    )
    return np.minimum(h, np.maximum(floor, low - 3)), lip, lip + t * 15, float(y[i]), float(low), t


def rivers_of_the_map(W, area, falls, lip, pool):
    # The river is a stream until enough other waters have joined it.
    stem, cells = W[0][0], W[0][2]
    grown = place(cells[int(np.argmax(area.ravel()[cells] > 45000))])
    g = int(np.argmin(np.hypot(*(stem - grown).T)))
    river = stem[g:]
    streams = [stem[: g + 1]] + [w[0] for w in W[1:]]
    # The stream above the fall and below it are two waters: between them it is in the air.
    s = streams[falls]
    a = int(np.argmin(np.hypot(*(s - lip).T)))
    b = int(np.argmin(np.hypot(*(s - pool).T)))
    b = max(b, a + 2)
    while np.hypot(*(s[b + 1] - (lip + (pool - lip) / 15 * 13))) < 11.5:
        b += 1  # the lower stream begins at the rim of the pool, not in its middle

    def rim(p, middle):
        return middle + (p - middle) / np.linalg.norm(p - middle) * 10.5

    above, below = np.r_[s[:a], [lip]], np.r_[[rim(s[b + 1], lip + (pool - lip) / 15 * 13)], s[b + 1 :]]
    streams[falls] = above
    streams.append(below)
    return cells, g, river, stem, streams
