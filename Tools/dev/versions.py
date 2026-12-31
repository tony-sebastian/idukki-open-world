"""What is newer than what this repository uses, and whether it fits. Changes nothing.

python3 -I Tools/dev/versions.py            says what is newer
python3 -I Tools/dev/versions.py --github   the same as a table for a GitHub run's page

What is used is read from the files that decide it (ProjectVersion.txt, manifest.json, requirements, dotnet-tools.json, the workflows,
Tools/versions.json), so nothing is
written down twice. What to do with a newer one: docs/UPGRADE.md.
"""

import json
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
from collections.abc import Callable
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from typing import Any, NamedTuple

ROOT = Path(__file__).resolve().parents[2]
UNITY = "https://services.api.unity.com/unity/editor/release/v1/releases"
IMAGES = "https://hub.docker.com/v2/repositories/unityci/editor/tags"


class Finding(NamedTuple):
    name: str
    used: str
    newest: str
    says: str


def fetch(url: str) -> Any:
    request = urllib.request.Request(url, headers={"User-Agent": "idukki-versions"})
    with urllib.request.urlopen(request, timeout=30) as answer:
        return json.load(answer)


def parts(version: str) -> tuple[int, ...]:
    return tuple(int(n) for n in re.findall(r"\d+", version))


def text(path: str) -> str:
    return (ROOT / path).read_text(encoding="utf-8")


def image_there(version: str) -> bool:
    return fetch(f"{IMAGES}?page_size=1&name=ubuntu-{urllib.parse.quote(version)}")["count"] > 0


def unity() -> list[Finding]:
    found = re.search(r"m_EditorVersion: (\S+)", text("Game/ProjectSettings/ProjectVersion.txt"))
    used = found[1] if found else "?"
    line = ".".join(used.split(".")[:2])
    newest = fetch(f"{UNITY}?limit=1&order=RELEASE_DATE_DESC&version={line}")["results"][0]["version"]
    small = (
        "current" if newest == used else f"a repair of the same version; image for GitHub: {'yes' if image_there(newest) else 'not yet'}"
    )
    out = [Finding("Unity", used, newest, small)]
    next_one = fetch(f"{UNITY}?limit=25&order=RELEASE_DATE_DESC&version=7000")["results"]
    final = [r["version"] for r in next_one if "f" in r["version"]]
    lasting = [r["version"] for r in next_one if r.get("stream") == "LTS"]
    if lasting:
        state = f"LTS IS OUT; image for GitHub: {'yes' if image_there(lasting[0]) else 'not yet'}"
        out.append(Finding("Unity 7", used, lasting[0], state))
    elif final:
        out.append(Finding("Unity 7", used, final[0], "released, but no LTS yet: wait"))
    elif next_one:
        out.append(Finding("Unity 7", used, next_one[0]["version"], "only a beta: wait"))
    return out


def unity_packages() -> list[Finding]:
    out = []
    for name, used in json.loads(text("Game/Packages/manifest.json"))["dependencies"].items():
        if name.startswith("com.unity.modules."):
            continue
        try:
            listed = fetch(f"https://packages.unity.com/{name}")
        except urllib.error.HTTPError:
            out.append(Finding(name, used, used, "comes with the editor"))
            continue
        whole = [v for v in listed["versions"] if re.fullmatch(r"[\d.]+", v)]
        newest = max(whole, key=parts, default=used)
        says = "current" if parts(newest) <= parts(used) else "try it in the Package Manager: Unity says there whether it fits this editor"
        out.append(Finding(name, used, newest if parts(newest) > parts(used) else used, says))
    return out


def python_package(name: str, used: str) -> Finding:
    about = fetch(f"https://pypi.org/pypi/{name}/json")["info"]
    needs = about["requires_python"] or "any"
    return Finding(name, used, about["version"], "current" if about["version"] == used else f"needs Python {needs}")


def python_packages() -> list[Finding]:
    rows = [
        r.split("==")
        for f in ("Tools/lint/requirements.txt", "Tools/requirements.txt")
        for r in text(f).splitlines()
        if "==" in r and r[0] != "#"
    ]
    return [python_package(name, used) for name, used in rows]


def blender() -> list[Finding]:
    """Blender as a Python module says which Python it was built with: the two go up together or not at all."""
    used = json.loads(text("Tools/versions.json"))
    about = fetch("https://pypi.org/pypi/bpy/json")
    newest = about["info"]["version"]
    needs = (about["info"]["requires_python"] or "").strip("=*.~> ")
    says = (
        "current"
        if newest == used["blender"]
        else f"goes with Python {needs} (ours has {used['blender_python']}); a big step: every model is made anew and compared"
    )
    return [Finding("Blender", used["blender"], newest, says)]


def dotnet_tools() -> list[Finding]:
    out: list[Finding] = []
    for name, tool in json.loads(text(".config/dotnet-tools.json"))["tools"].items():
        listed = fetch(f"https://api.nuget.org/v3-flatcontainer/{name}/index.json")["versions"]
        newest = max((v for v in listed if "-" not in v), key=parts)
        out.append(
            Finding(
                name,
                tool["version"],
                newest,
                "current" if newest == tool["version"] else "a new form may touch many files: a commit of its own",
            )
        )
    used = re.search(r'"Microsoft\.Unity\.Analyzers" Version="([\d.]+)"', text("Tools/lint/types/Directory.Build.targets"))
    newest = max(
        (v for v in fetch("https://api.nuget.org/v3-flatcontainer/microsoft.unity.analyzers/index.json")["versions"] if "-" not in v),
        key=parts,
    )
    now = used[1] if used else "?"
    return [*out, Finding("Microsoft.Unity.Analyzers", now, newest, "current" if newest == now else "may find more than the old one")]


def github_steps() -> list[Finding]:
    """GitHub's own steps are named by their first number (checkout@v7). Only a machine that may ask GitHub can say what is newest."""
    workflows = "\n".join(w.read_text(encoding="utf-8") for w in (ROOT / ".github/workflows").glob("*.yml"))
    used = dict(re.findall(r"uses: ([\w-]+/[\w-]+)[\w/-]*@(\S+)", workflows))
    out = []
    for name, version in sorted(used.items()):
        try:
            newest = fetch(f"https://api.github.com/repos/{name}/releases/latest")["tag_name"]
        except (urllib.error.HTTPError, KeyError):
            out.append(Finding(name, version, "?", "GitHub does not say it here; the daily run on GitHub does"))
            continue
        same = parts(newest)[: len(parts(version))] == parts(version)
        out.append(Finding(name, version, newest, "current" if same else "a new main version: read its notes"))
    return out


def ask(about: Callable[[], list[Finding]]) -> list[Finding]:
    try:
        return about()
    except (urllib.error.URLError, TimeoutError, KeyError, IndexError, ValueError) as wrong:
        return [Finding(getattr(about, "__name__", "?"), "?", "?", f"COULD NOT BE CHECKED: {wrong}")]


def main() -> int:
    kinds = (unity, blender, unity_packages, python_packages, dotnet_tools, github_steps)
    with ThreadPoolExecutor(len(kinds)) as pool:
        found = [one for some in pool.map(ask, kinds) for one in some]
    if "--github" in sys.argv:
        print("| | used | newest | |\n|---|---|---|---|")
        print("\n".join(f"| {f.name} | {f.used} | {f.newest} | {f.says} |" for f in found))
        return 0
    news = [f for f in found if f.says not in ("current", "comes with the editor")]
    for f in news:
        print(f"{f.name}: {f.used} -> {f.newest}: {f.says}")
    print(f"{len(found) - len(news)} of {len(found)} are the newest that fits")
    return 0


if __name__ == "__main__":
    sys.exit(main())
