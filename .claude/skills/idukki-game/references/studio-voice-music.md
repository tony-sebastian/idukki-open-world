# Three sources the owner chose on 2026-12-29: how a studio works, faces that speak, music

All three are linked under `external/` and brought up to date every working day by `Tools/skills/update_skills.sh`. They are reference: this project's rules win. This page says what is used from each, how, and what is not.

## 1. How a studio works: `external/Donchitos_Claude-Code-Game-Studios` (MIT)

49 roles, 78 procedures and many forms for making a game with an agent. Its own page says the browser games are proven and the Unity route has not been tried in the same way. Its hooks, settings and `CLAUDE.md` are for its own folder: never
copy them into this repository and never run its scripts here.

**Used, when the work comes up**
| When | Open | For us it means |
|---|---|---|
| The owner has decided the story | `.claude/docs/templates/narrative-character-sheet.md`, `.claude/skills/team-narrative/` | One sheet per character before any mission is built: what he wants, how he speaks (dialect, tics), what he will not talk about, what changes his lines. Write only what the owner says; ask for the rest (`docs/STORY.md`) |
| A mission is planned | `.claude/skills/quick-design/`, `templates/level-design-document.md` | One page first: goal, place, what can go wrong, how it ends, how it is tested |
| Money is touched | `.claude/skills/balance-check/`, `templates/economy-model.md` | Every way to earn and to spend in one table, with rupees an hour; how long until the first house |
| Speed or size | `.claude/skills/perf-profile/` | Its best rule: **what was not measured is "not assessed", never "passed"**. No claim about frame rate without a run on a real PC |
| A test fails one run in some | `.claude/skills/test-flakiness/` | Compare several GitHub runs; find the cause, do not repeat until green |
| Before a release | `.claude/skills/soak-test/`, `templates/certification-steam.md`, `.claude/skills/launch-checklist/` | A long run that counts objects and memory at the start and at the end; Steam's list |
| The owner has played | `.claude/skills/playtest-report/` | Sort what he says into wrong design, wrong number, fault, polish |
| A Unity 6.3 call is in doubt | `docs/engine-reference/unity/` | Short tables of what changed. Older than Unity's own manual in places: the manual and `UnityCsReference` win |

**Not used:** the whole cast at once. One Unity runs at a time here, so many agents would wait for each other and each begins by reading everything again. A second pair of eyes is worth it for one thing: reviewing a big change.
Its "may I write this file?" before every step does not suit an owner who wants finished work.

## 2. Faces that speak: `external/NVIDIA_Audio2Face-3D-SDK` (MIT), `external/NVIDIA_Audio2Face-3D` (index page)

A recording in, the movement of a face out. Plugins exist for Unreal and Maya, none for Unity. The SDK needs an NVIDIA card with CUDA 12.8 and TensorRT, so it can run neither in this workspace nor **in the game on the owner's Intel
laptop**. It does not have to: movement is made once, while the game is being made, and stored beside the voice.

`Tools/audio/face_from_voice.py` does that without a card: it runs NVIDIA's model file (v2.3 "Mark", NVIDIA Open Model License, commercial use allowed, not committed) on the processor. Measured: 6.7 s for 7.1 s of speech.
Tried on our own man in Blender with seven mouth shapes instead of one, teeth and a tongue: the mouth follows the words.

**To build it into the game, once there are voices**
1. `Tools/blender/face_keys.py`: shapes Open, Part, Round, Push, Wide, Press, Brow at full strength (MakeHuman: mouth-open, mouth-part-later, mouth-pursing, mouth-protusion, mouth-retraction, mouth-compression, eyebrows-*-up).
2. Teeth and tongue back on every head (`teeth_base`, `tongue01`); the lower teeth and the tongue go down with the chin in "Open". Check that nothing pokes through a cheek with the mouth shut.
3. One small file per line: seven numbers, 30 times a second, one byte each (210 bytes a second). `People/Face` reads it while the line sounds; without a file it does what it does today.
4. Only within 14 m, as now; far away nothing changes.
5. A look at both sides: words with p, b, m must shut the lips.

The second model, which reads the mood from a voice (Audio2Emotion), is behind a licence click on Hugging Face and may only be used with Audio2Face. We do not need it: the writer of a line knows its mood (`Face.Mood`).
The training framework is not linked: it is only for making a new model.

## 3. Music: `external/ACE-Music_ACE-Step-1.5` (MIT, model too)

A music model that runs on one's own machine, so nothing goes to a service and there is no fee. The owner asked for it on 2026-12-29; this changes the earlier rule for this one tool (`docs/standards/AUDIO.md`).

**Good for:** modern music. What plays in a tea shop or on a vehicle's radio, the menu, a drive in the rain, a chase, the end titles. It is told style, instruments and mood in words, and tempo, key and length as numbers
(`--bpm`, `--key`, `--duration`), so pieces for the same situation can fit together. `.claude/skills/acestep-songwriting/SKILL.md` explains how to describe a piece; "repaint" makes one bad part anew.
**Not for:** chenda melam, theyyam, temple, church or mappila music. Those are real traditions with real players: recordings only. Not "in the style of" a living artist, no singing that copies a known voice.
**Before a piece goes into the game:** listen for a melody that exists already (its makers ask for that check); the owner has heard it; a row in `docs/ATTRIBUTION.md` with prompt, seed and model; Steam's question about generated content answered with yes.
**Stems:** the separate layers our standard asks for come only from the "base" models (`lego`, `extract`), which want 12 GB of card memory or more. With the small "turbo" model make whole loops and cross-fade.

**Where it can run:** not here yet. The smallest set needs about 6 GB of card memory, or that much ordinary memory and a lot of time on a processor; this workspace has 8 GB in all, two cores and 7 GB of free disk. The owner's Colab has a
card, and is used only when he says so. Nothing has been generated yet.

## What the game has today
No music and no voices: `GameMixer` has the groups `Music` and `Voice` and the settings have their sliders, both silent. The order that makes sense: a few pieces of music first (independent of the story), voices after the owner has decided how
people should sound, then the faces.
