#!/bin/sh
# video_sheets.sh : one time-stamped contact sheet per scenario video (a frame every 2.5 s) and its sound as wav, into
# re/<game>/movie/. Game data: for writing scene descriptions, never shipped. Reads the game's files, changes nothing.
cd "$(dirname "$0")/.." || exit 1; S=$(cygpath -u "$(cat tools/steam.txt)"); L=${1:-es}
one() { b=$(basename "$1" .usm); o=re/$2/movie; mkdir -p "$o"
  ffmpeg -v error -y -i "$1" -filter_complex "[0:v]fps=0.4:start_time=0,scale=384:-2,drawtext=fontfile='C\:/Windows/Fonts/arial.ttf':text='%{pts\:hms}':fontsize=20:fontcolor=white:box=1:boxcolor=black:x=4:y=4,tile=5x6:padding=4[v]" -map "[v]" -frames:v 1 "$o/$b.png" -map 0:a -ac 1 -ar 16000 "$o/$b.wav" 2> "$o/$b.log"
  echo "$2 $b exit $? $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$o/$b.wav") s $(head -c 200 "$o/$b.log")"; }
for p in isle:VoiceofCardsTheIsleDragonRoars maiden:VoiceofCardsTheForsakenMaiden beasts:VoiceofCardsTheBeastsofBurden; do
  for f in "$S/${p#*:}"/*_Data/StreamingAssets/Movie/steam/$L/*.usm; do one "$f" "${p%%:*}" & done; done; wait
