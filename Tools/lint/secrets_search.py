"""No password, key, token or login cookie may come into this repository: it is public (the owner, 2027-01-02).

python Tools/lint/secrets_search.py                 every file as it is now
python Tools/lint/secrets_search.py --since X       every line that a commit after X has added, and what is not committed yet
A secret that was taken out again in the next commit would still be in the history for everybody to read; hence the second way.
What a secret looks like is known by detect-secrets (Yelp, Apache 2.0); the files that hold logins, and lines of a browser's cookie file,
by the rules below. What is found is named by its file and line, never shown. GitHub's own keys are secrets of the repository there
(docs/BUILD.md), logins of the owner live in his private Claude skill. A false alarm is mended by other words, or, where that cannot be,
by the comment "pragma: allowlist secret" alone at the end of the line, with the reason in the line above it.
"""

import re
import subprocess
import sys
import tempfile
from collections import defaultdict
from collections.abc import Iterator
from pathlib import Path

from detect_secrets.core import scan
from detect_secrets.settings import default_settings

ROOT = Path(__file__).resolve().parents[2]
# Written by machines, and measured: nothing but numbers and names in them, and minutes to read.
NOT_WORDS = re.compile(
    r"\.(meta|fbx|png|jpe?g|wav|ogg|enc|npz|raw|ttf|asset|unity|prefab|svg|hdr|bytes)$|package-lock\.json$|packages\.lock\.json$"
)
FORBIDDEN = re.compile(
    r"(^|/)(credentials[^/]*\.json|[^/]*cookies?[^/]*\.(txt|json)|\.env(\.[^/]*)?|id_(rsa|ed25519)[^/]*"
    r"|[^/]+\.(pem|key|p12|pfx|keystore|jks|ulf|skill))$",
    re.IGNORECASE,
)
COOKIE = re.compile(r"^(#HttpOnly_)?\.?[\w.-]+\.\w+\t(TRUE|FALSE)\t/\S*\t(TRUE|FALSE)\t\d+\t\S+\t\S+")
# "the secret X" in a sentence, "secrets: inherit": a word for it, not the thing.
WORD_ONLY = {"Secret Keyword"}


def git(*words: str) -> str:
    done = subprocess.run(["git", "-c", "core.quotepath=off", *words], cwd=ROOT, capture_output=True, check=True)
    return done.stdout.decode("utf-8", "replace")


def looked_at(path: str) -> bool:
    return not NOT_WORDS.search(path) and "/external/" not in path


def added_lines(difference: str) -> Iterator[tuple[str, int, str]]:
    """The lines with a plus, each with its file and its number there."""
    path, number = "", 0
    for line in difference.splitlines():
        if line.startswith("+++ "):
            path = line[6:] if line.startswith("+++ b/") else ""
        elif line.startswith("@@"):
            number = int(line.split("+", 1)[1].split(",")[0].split(" ")[0])
        elif line.startswith("+") and path:
            yield path, number, line[1:]
            number += 1


def wrong_names(paths: list[str]) -> list[str]:
    return [f"{path}: a file of this kind never comes into the repository" for path in paths if FORBIDDEN.search(path)]


def in_file(path: str, name: str) -> list[str]:
    """What is found in a file; name is what it is called in the repository."""
    text = Path(path).read_text(encoding="utf-8", errors="replace").splitlines()
    found = [f"{name}:{n}: a login cookie" for n, line in enumerate(text, 1) if COOKIE.match(line)]
    words = name.endswith((".md", ".yml"))
    with default_settings():
        known = [s for s in scan.scan_file(path) if not (words and s.type in WORD_ONLY)]
    return found + [f"{name}:{s.line_number}: {s.type}" for s in known]


def in_changes(difference: str) -> list[str]:
    """The same for lines that were added: those of each file are written out and read like a file."""
    added: dict[str, list[tuple[int, str]]] = defaultdict(list)
    for path, number, line in added_lines(difference):
        if looked_at(path):
            added[path].append((number, line))
    found = []
    for path, lines in added.items():
        with tempfile.NamedTemporaryFile("w", encoding="utf-8", suffix=Path(path).suffix) as file:
            file.write("\n".join(line for _, line in lines))
            file.flush()
            for said in in_file(file.name, path):
                name, number, kind = said.rsplit(":", 2)
                found.append(f"{name}:{lines[int(number) - 1][0]}:{kind}")
    return found


def everywhere(paths: list[str]) -> list[str]:
    return [said for path in filter(looked_at, paths) if (ROOT / path).is_file() for said in in_file(str(ROOT / path), path)]


def main() -> int:
    if sys.argv[1:2] == ["--since"]:
        since = sys.argv[2]
        new = git("ls-files", "--others", "--exclude-standard").splitlines()
        names = set(git("log", "--name-only", "--diff-filter=AMR", "--format=", f"{since}..HEAD").splitlines()) | set(new)
        names |= set(git("diff", "--name-only", "--diff-filter=AMR", "HEAD").splitlines())
        changes = git("log", "-p", "--unified=0", "--no-color", "--no-ext-diff", f"{since}..HEAD") + git("diff", "--unified=0", "HEAD")
        found = wrong_names(sorted(names - {""})) + in_changes(changes) + everywhere(new)
    else:
        paths = git("ls-files", "--cached", "--others", "--exclude-standard").splitlines()
        found = wrong_names(paths) + everywhere(paths)
    print("\n".join(dict.fromkeys(found)) or "no secret")
    return bool(found)


if __name__ == "__main__":
    sys.exit(main())
