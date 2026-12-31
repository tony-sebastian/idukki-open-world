# Newer versions

`Tools/dev/versions.py` says each day what is newer and whether it fits; it is part of `Tools/skills/update_skills.sh` and of the GitHub workflow **Versions** (06:47 IST).
It changes nothing.

## Who decides
- A repair of the same version (Unity 6000.7.x, a library's last number): the agent, on a branch, and into main when all checks and tests pass.
- A new main version (Unity 7, Blender 5, a new Python): the owner says yes first.
- Two that depend on each other go up together: Blender with the Python it was built with; Unity with its packages and with GameCI's image for GitHub.

## Unity 7
Wait for the LTS and for its image (`unityci/editor:ubuntu-7000...`); the daily check says both. Then:
1. A branch `unity-7`. Set the version in `Game/ProjectSettings/ProjectVersion.txt` and `UNITY_IMAGE` in `.github/workflows/build.yml` and `game.yml`.
2. Open the project once with the new editor; it changes the packages. Then `Tools/lint/lint.sh --all`, the code tests, the import of the world (compare the
   `IDUKKI_` lines of the two import logs), the pictures of the tour, and the four builds with their play tests on GitHub.
3. Merge when all is clean. The old version stays one `git revert` away.

What is already done for it (2026-12-31):
- The editor keeps the program between two games (`EditorSettings`, no domain reload), as Unity 7 always will; shared values are marked ([CHECKS](standards/CHECKS.md)).
- No call that is gone in it: rule `no-mono-only-calls`; anything Unity marks as outdated is a compile error today.
- The rules of the game do not know Unity at all (decision 0009): they are not touched by an upgrade.

## Blender
We make everything with the version in `Tools/versions.json`, always through `Tools/dev/blender.sh`: it fetches Blender as a Python module, with the Python it was built for. A newer one means:
change the two numbers, then hold every model against what the version before makes (`BLENDER=<old> WITH=<new> Tools/dev/same-models.sh ...`), look at a dressed person of each kind, and run the
see-through and layers tests for the clothes. Until that is done nothing is made with a newer one.

**4.1.1 to 5.3.1, 2027-01-01** (the owner: "I want the latest"): no script had to be changed. Trees (52 parts), jeep's auto, bus, grass, home, crocodile and bird: the same to the last digit. Broom: the
picture lies on it a little otherwise. A woman in a saree: the same body and cloth to the eye, some points of the cloth elsewhere by a millimetre. The models in the game were not made anew.
