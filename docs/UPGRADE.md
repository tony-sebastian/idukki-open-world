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
We make everything with 4.1.1 (its Python 3.11). A newer one means: run every script of `Tools/blender`, compare each model with the one in the game (size, number of
points, pictures from eight sides), and the see-through and layers tests for the clothes. Until that is done nothing is made with a newer one.
