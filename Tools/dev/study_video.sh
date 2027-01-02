#!/bin/bash
# Take one of the owner's videos apart: words with times, three pictures a second as sheets, text on the screen. Then go on with step 5 of
# .claude/skills/idukki-game/references/owner-videos.md.      Tools/dev/study_video.sh <file> [name]
# FPS=5 takes five a second: for a movement that is to be learned (docs/ANIMATION.md).
# Needs ffmpeg, tesseract, python3 with pillow, numpy and faster-whisper (pip install faster-whisper; it fetches its model on the first run).
set -euo pipefail
IN=$(realpath "$1"); NAME=${2:-$(basename "${IN%.*}")}; OUT="/tmp/study/${NAME:?}"; mkdir -p "$OUT/f"; cd "$OUT"
if [ -e /swapfile ] && [[ $(swapon --show) != */swapfile* ]]; then swapon /swapfile || echo "no swap file" >&2; fi
ffprobe -v error -show_entries format=duration:stream=codec_type,width,height,r_frame_rate -of compact "$IN" | tee video.txt
ffmpeg -v error -y -i "$IN" -vf fps="${FPS:-3}",scale=540:-2 -q:v 3 f/%04d.jpg
if ffmpeg -v error -y -i "$IN" -vn -ac 1 -ar 16000 sound.wav; then
nice -n 5 python3 - > words.txt <<'P'
import wave, numpy as np
from faster_whisper import WhisperModel
w = wave.open("sound.wav"); a = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768
parts, info = WhisperModel("small", device="cpu", compute_type="int8", cpu_threads=2).transcribe(a, beam_size=5, vad_filter=True); print("language", info.language)
for p in parts: print(f"{p.start:6.1f} {p.text.strip()}")
P
fi
python3 - <<'P'
import glob, os
from PIL import Image, ImageDraw
files = sorted(glob.glob("f/*.jpg")); per = 40; FPS = float(os.environ.get("FPS", 3))
for s in range(0, len(files), per):
    ims = [Image.open(f) for f in files[s:s + per]]; w = 230; h = round(ims[0].height * w / ims[0].width); sheet = Image.new("RGB", (8 * w, ((len(ims) + 7) // 8) * h)); d = ImageDraw.Draw(sheet)
    for i, im in enumerate(ims): x, y = i % 8 * w, i // 8 * h; sheet.paste(im.resize((w, h)), (x, y)); d.text((x + 4, y + 4), f"{(s + i) / FPS:.1f} s", fill=(255, 255, 0), stroke_width=2, stroke_fill=(0, 0, 0))
    sheet.save(f"sheet_{s // per + 1:02d}.jpg", quality=88)
P
last=""; : > screen.txt
for f in f/*.jpg; do t=$(tesseract "$f" - --psm 11 2>/dev/null | grep -E '[A-Za-z0-9]{3,}' | tr '\n' ' ' || true); [ -n "$t" ] && [ "$t" != "$last" ] && echo "$(awk -v r="${FPS:-3}" -v n="$(basename "$f" .jpg)" 'BEGIN{printf "%.1f", (n-1)/r}') s  $t" >> screen.txt; last=$t; done
echo "In $OUT: words.txt, screen.txt, sheet_*.jpg ($(find . -maxdepth 1 -name 'sheet_*.jpg' | wc -l)), f/ ($(find f -type f | wc -l) pictures)"
