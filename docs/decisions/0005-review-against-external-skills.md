# 0005 - Review of the game code against the external Unity skills

Date: 2026-12-27. Done by the agent while the owner was away. All four skill repositories were current that morning
(`Tools/skills/update_skills.sh`). This records what was checked, what was changed, and what was left and why, so the
next review starts from here and not from nothing.

## Changed
| Finding | Skill it came from | Change |
|---|---|---|
| The default volume profile carried four components whose scripts are not in the project (`OutlineVolumeComponent`, `TestAnimationCurveVolumeComponent`, `OasisFogVolumeComponent`, `TestVolume`), left over from Unity's project template. They were not in the profile's component list, only in the file. | `unity-csharp-scripting` (its read-only checker, `scripts/check_unity_project.py`, reports missing script references) | Removed. The checker now reports 0 errors in 740 files. |
| Physics could take 16 steps in one frame (Maximum Allowed Timestep 0.333 s at 50 steps a second). On a slow PC a slow frame then asks for more physics, which makes the next frame slower. | `physics-tuning` ("spiral of death"; clamp steps per frame) | Maximum Allowed Timestep is 0.1 s: at most 5 steps a frame. Below 10 frames a second the game now runs in slow motion instead of stalling. |
| People are colliders that turn and walk with no Rigidbody, so every step moved "static" scenery. | `unity-physics`, `fix-3d-physics-collisions` (a collider that moves is a kinematic Rigidbody) | Every person has a kinematic Rigidbody. |
| God mode's "bring the vehicle here" wrote the vehicle's transform and then recovered it. | `physics-tuning` (with interpolation on, physics owns the transform: move the Rigidbody) | It calls `VehicleController.Teleport`. |

## Checked and already right
- No `?.` or `??` on anything derived from `UnityEngine.Object` (a destroyed object passes those); they are used only on
  delegates and plain objects.
- Statics: `GameSettings` and `GameControls` reset at `SubsystemRegistration`; `Person` and `VehicleController` register in
  `OnEnable` and leave in `OnDisable`; `Instance` properties are cleared in `OnDestroy`.
- Scene searches (`FindFirstObjectByType`, `FindObjectsByType`) happen once at start or when a menu opens, never per frame.
- No per-frame allocations found in the runtime code: the HUD writes text only when the number changes, physics queries
  use the non-allocating forms with triggers ignored, bird calls are rendered once per performance and kept.
- Vehicles: forces in `FixedUpdate`, interpolation on, continuous collision detection, teleports through the Rigidbody.
- Every `AudioSource` is routed to a mixer group; generated sound runs on the audio thread.

## Left, and why
- Physics queries use every layer (`~0`). The project defines no layers yet; when traffic and animals arrive, give
  vehicles, people and scenery their own layers and pass masks (`tools-unity-physics`).
- `tools-unity-cinemachine`: the cameras are hand-written and tested; Cinemachine would be a rewrite for no visible gain
  today. Revisit for cut-scenes.
- `tools-unity-object-pooling`, `tools-unity-addressables`: nothing is spawned or loaded at run time yet. Needed when
  traffic, more regions and streaming arrive.
- `initialize-ai-navigation`: people walk a fixed beat. A NavMesh is the right base for pedestrians who go somewhere;
  it belongs with the town work (backlog 9).
- `analyze-profiler-captures`, `project-auditor-fixes`: both need a profile or an editor session on real hardware. This
  workspace has no GPU, so frame times measured here say nothing about the owner's laptop (backlog 12).
- `optimize-audio`: there are no imported audio files to tune; all sound is generated.
- `light-scene`, `urp-postprocessing`, `edit-terrain`: the look was set against these in the realism pass; nothing new
  was found on a second reading that can be judged without a GPU.
