# Audio standard (music and sound)

## Direction
The score is original and rooted in Kerala: chenda, idakka, maddalam, elathalam, kombu, nadaswaram, bamboo
flute, plus church choir and harmonium, mappila rhythms, and modern layers where a scene calls for it.
References are for analysis only; nothing is copied or sampled from commercial recordings.

## How music is made
- Composed and rendered in code (the project owner's music workflow: analyse references in depth, write new
  material, render, mix, master). No AI music-generation services. One exception, by the owner's wish (2026-12-29): modern pieces (tea shop, radio, menu, drive, chase) may be made with ACE-Step 1.5 on a
  machine of our own, under the conditions in `.claude/skills/idukki-game/references/studio-voice-music.md`. Never traditional, temple, church or festival music.
- Music is adaptive: each cue is delivered as loopable stems (percussion, bass or drone, melody, texture) at
  the same tempo and length so the game can add and remove layers by situation (calm drive, town, festival, chase).
- Festivals use their real instruments and rhythms; get them checked by someone who knows the tradition.

## Files
- Source: 48 kHz, 24-bit `.wav` in `Game/Assets/_Project/Audio/_Source`. Shipped: Vorbis via Unity import settings.
- Loudness: music stems mixed to about -16 LUFS integrated for the full mix, true peak under -1 dBTP.
  Sound effects peak under -3 dBFS; ambience loops seamless with no clicks at the loop point.
- Naming: `MUS_<Cue>_<Stem>_<BPM>`, `SFX_<Category>_<Name>_<Variant>`, `AMB_<Place>_<Time>`, `VO_<Character>_<Line>`.

## In Unity
- One Audio Mixer with groups `Music`, `SFX`, `Ambience`, `Voice`, `UI`; every source is routed to a group.
- 3D sounds are mono; music and ambience beds are stereo.
- Vehicle sound has two makers behind one interface (`Vehicles/VehicleVoice`). `VehicleSoundSampler` plays recordings (the jeep);
  `VehicleSoundSynth` generates everything (any vehicle without a `VehicleSoundBank`). Neither has Unity
  types, so tests measure them and `AudioAssets.RenderVehiclePreview` writes a whole drive to a WAV file to listen to.
- Volume sliders hold a position from 0 to 1; `GameAudio.Decibels` squares it and converts to decibels for the mixer
  group, and 0 is silence. Sliders move groups, never single sounds.

## Vehicle recordings

- A vehicle is **steady engine loops at several speeds**, each played faster or slower and faded into its neighbours. Never a
  recording of driving or of a gear change: gears are heard because `EngineRpm` really drops and climbs.
- Two families: *pulling* (under load) and *coasting* (pedal up); the pedal fades between them. On top: tyres, body rattle
  (`VehicleController.Shake`), gear lever, horn, start, switch-off, and a duller mix from the driver's seat.
- The start is about half a second of cranking. The engine gives no power until `StartSeconds`, which matches it.
- Files come from `Tools/audio/make_vehicle_sounds.py`; do not edit them by hand.

## Sound effects from descriptions (second choice)

Raw sounds are made by `Tools/audio/moss_sfx.py` (MOSS-SoundEffect v2.0, Apache 2.0, runs without a GPU in about 5 to 8 minutes
a sound) from prompts kept in the repository (`Tools/audio/*_prompts.json`). This tool is for sound effects only, never music.

- One steady thing per prompt works: what makes the sound, its speed, "constant", how close, and what must not be heard.
- A sequence does not work: "through first, second and third gear" gave one drop. Make steady parts; let the game make the change.
- "Medium speed" gave the pitch of an idle. Give a number ("constant 2000 rpm, much faster than idle").
- Things that happen a few times (a lever clunk "three times with a pause between each") give several takes to choose from.
- A single-cylinder engine's separate beats, and quiet outdoor beds, do not come out: use recordings.
- Speech models (Gemini TTS) are not for this: they read the description aloud or drift between textures.
- Measure every sound, then have the owner listen. A sound counts as right only when he says so.
- Steam asks for generated content to be declared on the store page: keep `docs/ATTRIBUTION.md` complete so that it can be.

## Language
Spoken dialogue language and subtitles are an open decision (see the skill's open questions).

## Nature

The owner's rule: **it must never get on your nerves.** Outdoors is mostly quiet.

- Real recordings only (generated breeze and crickets had a constant whine). Measure every loop: no steady tone, little above 6 kHz.
- `WildlifeSchedule` decides what is heard: a hush with no birds, then a while with a call here and there, all of random length.
  A recording rests at least 8 minutes, a bird at least 3.5 after its few calls, and only one bird calls at a time.
- Insistent callers (hawk-cuckoo, lapwing, coppersmith) are rare and faint. Far birds are fainter and duller.
- Crickets come in so slowly that nobody notices, stay under a minute and are away for minutes. The breeze swells and falls.
- `WildlifeTests` runs hours of this and fails if it becomes busy, regular or repetitive. Keep it that way when adding anything.
- To hear it: `NatureAssets.RenderNaturePlan`, then `Tools/audio/render_nature.py`.
- Bird files: `Tools/audio/wildlife/README.md`. Loops: `Tools/audio/make_nature_beds.py`.

## Where to look for a real sound first

1. Birds, insects, frogs: iNaturalist (`wildlife/1_find.py`), CC0 or CC BY only.
2. Everything else: freesound.org recordings, CC0 or CC BY only. The site asks for a login; its open copy on Hugging Face
   (`benjamin-paine/freesound-laion-640k`) can be searched by title without downloading the audio. Go slowly: it answers 429.
3. Only when nothing real exists, a generated one (below).
