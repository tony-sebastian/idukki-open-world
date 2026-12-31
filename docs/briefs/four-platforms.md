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

## Read on 2026-12-31, and what follows from it
- **Textures: ASTC** is what Unity uses for Android and what it advises; block size sets the bits per pixel (4x4 is 8, 6x6 is 3.6, 12x12 is 0.9). A test of eight builds found one 2048 picture at ASTC 6x6 a tenth of
  its raw size. For us: 4x4 for normal maps, faces, clothes and leaves with cut-out edges, 6x6 for ground, walls and bark, nothing coarser. (docs.unity3d.com, Android requirements; dev.to, hanostudio.)
- **Graphics: Vulkan first**, OpenGL ES 3.1+ behind it for older phones. **Unity supports no Android emulator**: the tests of the Android job can check the package and run the rules and layouts in the editor, not play the game on a phone.
- **Touch, read again on 2026-12-31** (mobilefreetoplay.com, "control mechanics", sent by the owner): a game like this is held in both hands and
  played with two thumbs: what is needed lies along the sides and in the lower corners, what is used together lies together, and nobody is
  asked for a habit he does not have from other games. Ours held up but for two things that asked one thumb for two jobs at once: running
  (now he runs on by himself) and striking while turning (now the striking thumb also turns).
- **Touch (Epic's advice for Fortnite's makers):** not a gamepad drawn on glass; design from what the thumb wants to do; five or six active controls on the screen at once at most; vehicles have controls of their own.
  Apple's advice: join actions, such as walking and running, in one control. PUBG New State offers two sets for driving, one with a stick in place of the arrows. Microsoft's guide: the controls change with what is going on.
- **So here:** on foot a floating stick at the left (it walks him; to run there is a button of its own above it, which the thumb can also be slid up to, as in PUBG Mobile: the owner, 2026-12-31), the right half looks about, buttons that appear only when they mean something (get in, talk, buy, dive), jump always. In a vehicle a choice of
  wheel, arrows or tilt at the left, gas and brake at the right, handbrake, horn and gear small. In the settings a page where every control is dragged, made larger or smaller, more or less see-through, and put back.
