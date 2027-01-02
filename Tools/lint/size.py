"""Methods and files that have grown too long, in C# and Python, and files of the Three.js
models. Those that are known (known-too-long.txt) may only get shorter; no new one may join them.

python3 -I Tools/lint/size.py             checks
python3 -I Tools/lint/size.py --write     takes down what is shorter now or gone; it never lets a longer one in unless the list does not
exist yet
"""

import ast
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
KNOWN = Path(__file__).with_name("known-too-long.txt")
CORE = "Game/Packages/com.tonysebastian.openworld"
LONGEST_METHOD = 60
LONGEST_FILE = 400
LONGEST_LINE = 160  # C#, where only a long text or comment gets past CSharpier; Ruff watches over Python's
KINDS = ("method_declaration", "constructor_declaration", "local_function_statement")


def tracked(ending: str) -> list[str]:
    listed = subprocess.run(
        ["git", "ls-files", "--cached", "--others", "--exclude-standard", ending], cwd=ROOT, capture_output=True, text=True, check=True
    )
    return [f for f in listed.stdout.splitlines() if "/external/" not in f and (ROOT / f).exists()]


def files(paths: list[str]) -> dict[str, int]:
    lengths = {f: len((ROOT / f).read_text(encoding="utf-8").splitlines()) for f in paths}
    return {f: n for f, n in lengths.items() if n > LONGEST_FILE}


def csharp_methods() -> dict[str, int]:
    rule = {"id": "m", "language": "csharp", "rule": {"any": [{"kind": k} for k in KINDS], "has": {"field": "name", "pattern": "$NAME"}}}
    found = subprocess.run(
        ["ast-grep", "scan", "--inline-rules", json.dumps(rule), "--json=compact", "Game/Assets/_Project", CORE],
        cwd=ROOT,
        capture_output=True,
        text=True,
        check=False,
    )
    long: dict[str, int] = {}
    for m in json.loads(found.stdout or "[]"):
        lines = m["range"]["end"]["line"] - m["range"]["start"]["line"] + 1
        if lines <= LONGEST_METHOD:
            continue
        key = f"{m['file']}::{m['metaVariables']['single']['NAME']['text']}"
        long[key] = max(lines, long.get(key, 0))
    return long


def python_functions(paths: list[str]) -> dict[str, int]:
    long: dict[str, int] = {}
    for f in paths:
        for n in ast.walk(ast.parse((ROOT / f).read_text(encoding="utf-8"))):
            if not isinstance(n, ast.FunctionDef | ast.AsyncFunctionDef):
                continue
            lines = (n.end_lineno or n.lineno) - n.lineno + 1
            if lines > LONGEST_METHOD:
                key = f"{f}::{n.name}"
                long[key] = max(lines, long.get(key, 0))
    return long


def long_lines(paths: list[str]) -> list[str]:
    numbered = ((f, n, line) for f in paths for n, line in enumerate((ROOT / f).read_text(encoding="utf-8").splitlines(), 1))
    return [f"{f}:{n}: a line of {len(line)} characters (at most {LONGEST_LINE})" for f, n, line in numbered if len(line) > LONGEST_LINE]


def moved(known: dict[str, int], now: dict[str, int]) -> dict[str, int]:
    """The list with the methods that were carried to another file under their new place: a file divided is no new long method, as long as
    none of them has grown."""
    gone = {k.split("::")[1]: k for k in known if "::" in k and k not in now}
    new = [k for k in now if "::" in k and k not in known and k.split("::")[1] in gone and now[k] <= known[gone[k.split("::")[1]]]]
    left = {k: n for k, n in known.items() if k not in {gone[k2.split("::")[1]] for k2 in new}}
    return left | {k: now[k] for k in new}


def main() -> int:
    python, csharp = tracked("*.py"), tracked("Game/Assets/_Project/*.cs") + tracked(f"{CORE}/*.cs")
    now = files(csharp) | files(python) | files(tracked("Tools/threejs/*.js")) | csharp_methods() | python_functions(python)
    first = not KNOWN.exists()
    known: dict[str, int] = {}
    if not first:
        rows = [line.rsplit(" ", 1) for line in KNOWN.read_text(encoding="utf-8").splitlines() if line and not line.startswith("#")]
        known = moved({name: int(lines) for name, lines in rows}, now)
    if "--write" in sys.argv:
        kept = {k: n for k, n in now.items() if first or k in known}
        kept = {k: min(n, known.get(k, n)) for k, n in kept.items()}
        head = "# Too long when the check began (2026-12-31): methods over 60 lines, files over 400. This list only gets shorter.\n"
        KNOWN.write_text(head + "".join(f"{k} {n}\n" for k, n in sorted(kept.items())), encoding="utf-8")
        print(f"{len(kept)} known")
        return 0
    worse = {k: n for k, n in now.items() if n > known.get(k, 0)}
    for k, n in sorted(worse.items()):
        limit = LONGEST_METHOD if "::" in k else LONGEST_FILE
        print(f"{k}: {n} lines (at most {known.get(k, limit)}): give its parts names of their own")
    lines = long_lines(csharp)
    print("\n".join(lines))
    return 1 if worse or lines else 0


if __name__ == "__main__":
    sys.exit(main())
