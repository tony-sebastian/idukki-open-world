"""The dams of the world: where their crests run, how high they stand, and what they do to the heights the satellites measured.

The satellite's thirty-metre heights see a dam as a soft bank a hundred metres wide. Here the valley floor below each dam is carried up to
the foot of its wall,
so that the wall (built in Unity from the same numbers, World/DamBuilder) stands as high as the real one, with the reservoir behind it.
Crest lines follow OpenStreetMap (ODbL). Levels, lengths and gates are the published figures of the Kerala State Electricity Board's Dam
Safety Organisation
(dams.kseb.in). `lake` is given where the wall is too low to tell the water from its bank. `below` is a point downstream, where the lake
cannot tell. `toe` is how far downstream of the crest the measured ground is the real valley floor again.
"""

import numpy as np

# name, Malayalam name, kind, full level, crest level, spillway gates (count, width, height), toe, crest line in lon, lat
DAMS = [
    {
        "name": "Kallarkutty Dam",
        "ml": "കല്ലാർകുട്ടി അണക്കെട്ട്",
        "kind": "gravity",
        "full": 456.9,
        "crest": 459.4,
        "gates": 5,
        "gateWidth": 10.97,
        "gateHeight": 6.4,
        "toe": 70,
        "way": 799019904,
    },
    {
        "name": "Ponmudi Dam",
        "ml": "പൊൻമുടി അണക്കെട്ട്",
        "kind": "gravity",
        "full": 707.75,
        "crest": 710.2,
        "gates": 3,
        "gateWidth": 10.97,
        "gateHeight": 6.4,
        "toe": 90,
        "local": [(13699, 25500), (13747, 25473.6), (13784, 25468), (13910, 25450), (13953.5, 25431)],
    },
    {
        "name": "Idukki Arch Dam",
        "ml": "ഇടുക്കി ആർച്ച് ഡാം",
        "kind": "arch",
        "full": 732.62,
        "crest": 736.1,
        "gates": 0,
        "gateWidth": 0,
        "gateHeight": 0,
        "toe": 95,
        "gorge": 571,
        "local": [
            (5137, 12416),
            (5102, 12439),
            (5066, 12461),
            (5040, 12484),
            (5020, 12510),
            (5006, 12538),
            (4998, 12572),
            (4994, 12608),
            (4993.5, 12645),
            (4995, 12665),
            (4985, 12685),
        ],
    },
    {
        "name": "Cheruthoni Dam",
        "ml": "ചെറുതോണി അണക്കെട്ട്",
        "kind": "gravity",
        "full": 732.62,
        "crest": 736.1,
        "gates": 5,
        "gateWidth": 12.19,
        "gateHeight": 10.36,
        "toe": 130,
        "local": [(3965, 12770), (4058, 12842), (4240, 13000)],
    },
    {
        "name": "Erattayar Dam",
        "ml": "ഇരട്ടയാർ അണക്കെട്ട്",
        "kind": "gravity",
        "full": 747.6,
        "crest": 750.4,
        "lake": 746.2,
        "gorge": 738,
        "gates": 4,
        "gateWidth": 7.62,
        "gateHeight": 5.5,
        "toe": 45,
        "local": [(19151, 8867), (19282, 8886)],
    },
    {
        "name": "Kallar Dam",
        "ml": "കല്ലാർ അണക്കെട്ട്",
        "kind": "gravity",
        "full": 824.48,
        "crest": 826.6,
        "lake": 823.0,
        "gorge": 814.5,
        "gates": 4,
        "gateWidth": 7.62,
        "gateHeight": 6.1,
        "toe": 35,
        "way": 617137996,
    },
    {
        "name": "Lower Periyar Dam",
        "ml": "ലോവർ പെരിയാർ അണക്കെട്ട്",
        "kind": "gravity",
        "full": 253.0,
        "crest": 257.5,
        "gates": 5,
        "gateWidth": 13.5,
        "gateHeight": 15.65,
        "toe": 90,
        "below": (2824, 25832),
        "local": [(2844, 25634), (2900, 25716), (2944, 25768)],
    },
    {
        "name": "Sengulam Dam",
        "ml": "ചെങ്കുളം അണക്കെട്ട്",
        "kind": "gravity",
        "full": 847.65,
        "crest": 850.6,
        "gates": 3,
        "gateWidth": 4.8,
        "gateHeight": 1.8,
        "toe": 45,
        "local": [(11209, 31120), (11173, 31007)],
    },
]
LOCAL_WEST = 76.93063917420898
LOCAL_SOUTH = 9.73
METRES_LAT = 110574.0  # what "local" counts from, whatever the world's own corner is


class Dam:
    """A crest line in the world's metres, turned so that downstream is on its right-hand side."""

    def __init__(self, d, pts):
        self.d = d
        self.p = np.array(pts, float)
        self.flip = False
        seg = np.diff(self.p, axis=0)
        self.len = np.hypot(*seg.T)
        self.at = np.concatenate([[0], np.cumsum(self.len)])
        self.dir = seg / self.len[:, None]

    def turn(self):
        self.__init__(self.d, self.p[::-1])

    def place(self, x, z):
        """Along the crest (s, may lie past its ends) and downstream of it (d, negative on the lake's side), for arrays of points."""
        best = np.full(np.shape(x), 1e18)
        s = np.zeros(np.shape(x))
        d = np.zeros(np.shape(x))
        n = len(self.len)
        for k in range(n):
            rx, rz = x - self.p[k, 0], z - self.p[k, 1]
            t = rx * self.dir[k, 0] + rz * self.dir[k, 1]
            lo = -np.inf if k == 0 else 0
            hi = np.inf if k == n - 1 else self.len[k]
            u = np.clip(t, lo, hi)
            ox, oz = rx - u * self.dir[k, 0], rz - u * self.dir[k, 1]
            q = np.hypot(ox, oz)
            side = ox * self.dir[k, 1] - oz * self.dir[k, 0]
            m = q < best
            best = np.where(m, q, best)
            s = np.where(m, self.at[k] + u, s)
            d = np.where(m, np.where(side >= 0, q, -q), d)
        return s, d

    def point(self, s, d):
        """The place s metres along and d metres downstream."""
        k = np.clip(np.searchsorted(self.at, s, side="right") - 1, 0, len(self.len) - 1)
        t = s - self.at[k]
        ux, uz = self.dir[k, 0], self.dir[k, 1]
        return self.p[k, 0] + t * ux + d * uz, self.p[k, 1] + t * uz - d * ux


def carve(dams, xs, zs, h, ground, water):
    """Brings the valley floor up to the foot of every wall in the height grid h (row = zs, column = xs). ground(x, z): measured heights.
    water(x, z): is it a lake."""
    out = []
    for dam in dams:
        L = dam.at[-1]
        toe = dam.d["toe"]
        s = np.linspace(4, L - 4, 60)
        wet = [float(np.mean([water(*dam.point(s, side * r)) for r in (15, 25, 40, 60)])) for side in (1, -1)]
        if wet[0] > wet[1]:
            dam.turn()
        if "below" in dam.d and dam.place(np.array([dam.d["below"][0]], float), np.array([dam.d["below"][1]], float))[1][0] < 0:
            dam.turn()  # a river as broad below as above: said outright
        s = np.linspace(0, L, 80)
        level = dam.d.get("lake") or float(np.median(ground(*dam.point(np.linspace(L * 0.25, L * 0.75, 40), np.full(40, -45.0)))))
        floor = np.minimum.reduce([ground(*dam.point(s, np.full(80, float(toe + k)))) for k in (0, 12, 24)])
        zz, xx = np.meshgrid(zs, xs, indexing="ij")
        near = (np.abs(xx - dam.p[:, 0].mean()) < L + toe + 60) & (np.abs(zz - dam.p[:, 1].mean()) < L + toe + 60)
        x, z = xx[near], zz[near]
        a, d = dam.place(x, z)
        inside = (d >= 0) & (d <= toe) & (a >= 0) & (a <= L)
        target = np.interp(a, s, floor) + (toe - d) * 0.03
        new = h[near]
        new = np.where(inside, np.minimum(new, target), new)
        h[near] = new
        if (
            "gorge" in dam.d
            # a gorge too narrow for the radar, which saw a slope: cut as a V down to the river's own level, and let out into the measured
            # valley
        ):
            g = dam.d["gorge"]
            v = g + (dam.d["crest"] - g) * np.abs(2 * np.clip(a, 0, L) / L - 1) ** 1.7
            t = np.clip((d - toe - 30) / 130, 0, 1)
            inside = (d >= 0) & (d <= toe + 160) & (a >= 0) & (a <= L)
            h[near] = np.where(inside, np.minimum(h[near], v * (1 - t) + h[near] * t), h[near])
            floor = np.array([g])
        crest = dam.d["crest"] or round(level + 2.6, 1)
        full = dam.d["full"] or round(level + 0.6, 1)
        out.append(
            {
                **{k: dam.d[k] for k in ("name", "ml", "kind", "gates", "gateWidth", "gateHeight")},
                "crest": crest,
                "full": full,
                "lake": round(level, 2),
                "toe": toe,
                "pts": [round(float(v), 2) for q in dam.p for v in q],
            }
        )
        print(
            f"  {dam.d['name']}: {L:.0f} m long, lake at {level:.1f} m, crest {crest} m, valley floor {floor.min():.0f} m: a wall of "
            f"{crest - floor.min():.0f} m"
        )
    return out
