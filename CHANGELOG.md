# Changelog

All notable changes are recorded here. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
Versions follow [Semantic Versioning](https://semver.org/); before 1.0 the minor number is the milestone.

## [Unreleased]

## [0.1.0] - 2026-12-26 - "Real Ground"

### Added
- Unity 6.3 LTS project on the Universal Render Pipeline with the Input System.
- World data pipeline (`Tools/geo/build_world_data.py`): Copernicus DEM GLO-30 elevation and OpenStreetMap
  roads, waterways, buildings and places converted to engine-neutral data in local metres.
- First region `perinjamkutty` (4,167 m x 5,750 m, 531 m to 1,073 m above sea level).
- World importer (`Idukki > World > Import Perinjamkutty`): terrain from real elevation, roads carved into the
  terrain with drivable road meshes, river and stream meshes, placeholder buildings on real footprints, named places.
- Rivers and streams ordered high to low with a level that never rises downstream, in a carved bed.
- Four-wheel-drive vehicle physics on WheelColliders with keyboard and gamepad input (placeholder jeep model).
- Chase camera, development HUD (speed, altitude, nearest place) and god mode free-fly camera (`F1`).
- Build entry points for Windows and Linux, and still-preview capture for reviewing changes without running the game.
- Project documentation, standards, decision records and the in-repo agent skill.
