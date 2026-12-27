# Audio standard (music and sound)

## Direction
The score is original and rooted in Kerala: chenda, idakka, maddalam, elathalam, kombu, nadaswaram, bamboo
flute, plus church choir and harmonium, mappila rhythms, and modern layers where a scene calls for it.
References are for analysis only; nothing is copied or sampled from commercial recordings.

## How music is made
- Composed and rendered in code (the project owner's music workflow: analyse references in depth, write new
  material, render, mix, master). No AI music-generation services.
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
- Vehicle sound is generated sample by sample from engine speed, pedal, road speed and slip (`Audio/VehicleSoundSynth`),
  not played from loops: it follows the revs exactly and needs no recordings. It has no Unity types, so tests measure
  it (firing rate, level, peak under -3 dBFS) and `AudioAssets.RenderVehiclePreview` writes it to a WAV file to listen to.
- Volume sliders hold a position from 0 to 1; `GameAudio.Decibels` squares it and converts to decibels for the mixer
  group, and 0 is silence. Sliders move groups, never single sounds.

## Language
Spoken dialogue language and subtitles are an open decision (see the skill's open questions).

## Bird calls

Every call is a recipe in `Audio/BirdCalls.cs`: the notes of one phrase (pitch slide, length, how rough, any trill), how
often the phrase repeats and how it changes as it repeats, how loud the bird is and how far it carries. The recipe carries
the call in words (`Sounds`), which is the specification a listener checks it against.

- Recipes are written from descriptions of the real call. They are checked by tests for length, level, silence at both
  ends and pitch, and by looking at a spectrogram. None of that says a koel sounds like a koel: only a listener can.
  `AudioAssets.RenderBirdPreview` writes every call in order to `Builds/Previews/bird_calls.wav` for that.
- A call is never the loudest thing in the scene: peak is 0.8 x the bird's `Loudness`, sources are fully positional, linear
  rolloff to `ReachMetres`, on the Ambience group (the Nature slider).
- Real recordings under a free licence (xeno-canto) are the better end state. When they come, each gets a row in
  `docs/ATTRIBUTION.md` with recordist and licence, and the recipe stays as the fallback.
