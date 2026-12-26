# Git standard

- `main` always builds. Work on branches: `feature/`, `fix/`, `art/`, `world/`, `docs/`.
- Commits follow Conventional Commits: `type(scope): summary` in the imperative, under 72 characters.
  Types: `feat`, `fix`, `art`, `audio`, `world`, `docs`, `build`, `refactor`, `test`, `chore`.
  Example: `feat(vehicles): add handbrake and speed-sensitive steering`.
- One logical change per commit. Commit `.meta` files with their assets, always.
- Never commit `Library/`, builds, licences, credentials, or downloaded source rasters.
- Large binaries (models, textures, audio) move to Git LFS when the first real art lands; until then the
  repository stays LFS-free.
- Releases are tags `vX.Y.Z` on `main` with a matching `CHANGELOG.md` entry.
