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
- 3D sounds are mono; music and ambience beds are stereo. Engine sounds are loops driven by RPM and load.

## Language
Spoken dialogue language and subtitles are an open decision (see the skill's open questions).
