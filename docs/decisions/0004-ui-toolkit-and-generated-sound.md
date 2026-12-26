# 0004 - UI Toolkit for game UI; vehicle sound generated in code

Date: 2026-12-27. Decided by the agent while the owner was away (his instruction: decide and record, do not wait).

## Game UI is built with UI Toolkit
The project had no runtime UI beyond debug text. Menus and the HUD are built with UI Toolkit (UXML layout, USS styles,
one shared Panel Settings asset at `Assets/_Project/UI/PanelSettings.asset`, reference size 1920 x 1080).

Why: it is Unity's recommended system for new UI, it scales with the screen without per-resolution work, the look lives
in one stylesheet (`PauseMenu.uss` tokens), and layouts are text files that review well in git. uGUI was the
alternative: more tutorials and world-space UI, but prefab-heavy and harder to restyle. If world-space UI is needed
later (name tags over people), uGUI can be used for that alone.

Rules that follow:
- A screen is `UI/<Name>/<Name>.uxml` + `.uss` + a controller script in `Scripts/Runtime/UI`, added to the scene by
  `UiAssets.AddScreen` from the importer. Colours, sizes and radii are USS custom properties; never inline styles.
- Every state of a screen has a public method on its controller (`PauseMenu.Show(Page)`), so tests and the build
  screenshot check (`-idukki-shot`) can reach it without input.
- No `OnGUI` in new game UI. `DevHud` is the last one and goes when the HUD is built.

## Settings apply and save at once
No Apply button. Graphics level, display mode, keys, mouse and volumes each take effect and are written to
PlayerPrefs when changed. Keys are saved in our own small text format (`GameControls.Serialize`), because the Input
System's own override JSON refers to binding ids that change every run when actions are built in code.

## Vehicle sound is generated, not recorded
The owner wants sound made in code. The engine is modelled as combustion pulses through resonators, with tyres, wind,
squeal and horn alongside (`Audio/VehicleSoundSynth`). It follows the engine speed exactly, needs no recordings or
licences, and can be measured in tests. Cost: it has to be tuned by ear, which the agent cannot do; the owner listens
to `Builds/Previews/vehicle_sound.wav` and to the game.
