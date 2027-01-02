"""Splits the play tests over several machines: says which tests a machine runs, as the filter Unity takes.

The longest test is given first, each to the machine that has least to do so far (`play-times.txt`, seconds of the last
full round). A test without a time yet counts as an ordinary one. Tests marked Explicit are left out: they run only when
somebody asks for them by name.

    python3 -I Tools/ci/play_groups.py 2 3                          the filter for machine 2 of 3
    python3 -I Tools/ci/play_groups.py --learn results1.xml ...     writes the times of a round
"""

from __future__ import annotations

import re
import statistics
import sys
from pathlib import Path
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[2]
TESTS = ROOT / "Game/Assets/_Project/Tests/Play"
TIMES = Path(__file__).with_name("play-times.txt")
TEST = re.compile(r"^ +\[UnityTest(?P<marks>[^\n]*)\]\n(?: +\[[^\n]*\n)*? +public IEnumerator (?P<name>\w+)\(", re.M)
CLASS = re.compile(r"^    public (?:sealed )?(?:partial )?class (\w+)", re.M)
SPACE = re.compile(r"^namespace ([\w.]+)", re.M)


def tests_in(source: str) -> list[str]:
    """Full names of the play tests in one file, those that run without being asked for."""
    space, owner = SPACE.search(source), CLASS.search(source)
    if not space or not owner:
        return []
    found = [m for m in TEST.finditer(source) if "Explicit" not in m["marks"]]
    return [f"{space[1]}.{owner[1]}.{m['name']}" for m in found]


def split(tests: list[str], times: dict[str, float], machines: int) -> list[list[str]]:
    """The tests of each machine, in the order of their names, so that all machines are done at about the same time."""
    ordinary = statistics.median(times.values()) if times else 10.0
    cost = {t: times.get(t.rsplit(".", 1)[-1], ordinary) for t in tests}
    groups: list[list[str]] = [[] for _ in range(machines)]
    for test in sorted(tests, key=lambda t: (-cost[t], t)):
        min(groups, key=lambda g: sum(cost[x] for x in g)).append(test)
    return [sorted(g) for g in groups]


def times_of(results: str) -> dict[str, float]:
    """Seconds of every test in a results file of Unity. The file is our own, made by our own run."""
    root = ElementTree.fromstring(results)
    return {c.get("name", ""): round(float(c.get("duration", "0")), 1) for c in root.iter("test-case")}


def every_test() -> list[str]:
    """All play tests of the game."""
    return [t for f in sorted(TESTS.glob("*.cs")) for t in tests_in(f.read_text(encoding="utf-8"))]


def main(args: list[str]) -> None:
    """See the top of the file."""
    if args[0] == "--learn":
        learnt: dict[str, float] = {}
        for name in args[1:]:
            learnt |= times_of(Path(name).read_text(encoding="utf-8"))
        TIMES.write_text("".join(f"{s} {n}\n" for n, s in sorted(learnt.items())), encoding="utf-8")
        return
    machine, machines = int(args[0]), int(args[1])
    times = {n: float(s) for s, n in map(str.split, TIMES.read_text(encoding="utf-8").splitlines())}
    print(";".join(split(every_test(), times, machines)[machine - 1]))


if __name__ == "__main__":
    main(sys.argv[1:])
