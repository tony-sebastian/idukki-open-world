# Bird recordings

How the calls in `Game/Assets/_Project/Audio/Nature/Birds` were made. Run the steps in order from an empty working folder outside the
repository (they write there): `python3 <repo>/Tools/audio/wildlife/1_find.py`, and so on; step 4 needs an empty `cut/` folder, step 5
takes the output folder.

1. **Find**: iNaturalist recordings of each species, India first, with licence CC0 or CC BY only (a game that is sold cannot use NC).
2. **Download**, one at a time.
3. **Identify**: Google's Perch v2 bird model (Apache 2.0; `perch_v2_no_dft.onnx` and `labels.txt` in `/tmp/perch`) names what it hears
   in every five seconds, including people, dogs and traffic.
4. **Cut**: the clearest phrase, steady background noise taken out, faded to silence at both ends. Kept only when the model still names the
   same species afterwards, and hears no person, dog or horn.
5. **Pack**: same loudness, 32 kHz mono. `bird_sources.json` beside the files names the recordist, licence and page of each.

Needs onnxruntime, soundfile, scipy, numpy and ffmpeg. The model is a tool; nothing of it is in the game.
