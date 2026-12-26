# 0003 - Tests gate the build; steering side; town names

Date: 2026-12-27. Decided by the owner.

- **A failed test stops the build.** When any automated test fails on GitHub, no exe is produced: building one would be
  wasted time. Tests therefore run before the build step, and the build step depends on them.
- **Steering wheel on the right.** India drives on the left of the road; every four-wheeler in the game has its steering
  wheel on the right. The first-person view shows the wheel turning with the input.
- **Town names** (the owner dictates by voice, so spellings come from this list, not from transcripts): Perinjamkutty,
  Bethel, Melechinnar, Manjappara, Panickankudy, Mullarikudy, Parathodu, Murickassery. Each has an auto stand and its own
  set of shops (tea shop, stationery, barber, bakery and the like), different from place to place.
