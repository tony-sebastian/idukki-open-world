# Windows, Linux, macOS and Android, side by side (the owner, 2026-12-31 03:55)

**When:** after the mundu is pushed and after the small map is built and pushed. Not before.

What he asked for, as understood and said back to him:
- The build job is renamed **Game Windows**; beside it **Game Linux**, **Game macOS** and **Game Android**. All four start at the same time, none waits for another.
- Each has test cases that make sense for it; how is ours to decide.
- **Android:** the game compressed, with as little loss of quality as can be. Touch controls, for walking and for driving, decided after looking at how the newest 3D games
  on phones do it (2025 to 2027). The HUD can be changed: controls moved, made larger or smaller.
- **Linux and macOS:** keys as on Windows, but for what differs by nature.

To find out first, and write down here with where it was read: which of the four the build machines can make (macOS and Android modules, scripting back end, signing), what
each costs in minutes, what a phone needs from our graphics (levels, textures in ASTC, shadows, plants), size limits for sharing the file.

Known limits: Android and macOS builds are unsigned until he has accounts for signing; nothing can be tried on a real phone here, only built and tested as far as an emulator or
the editor goes. That is said to him with the first build.
