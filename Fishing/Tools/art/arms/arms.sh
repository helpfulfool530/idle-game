#!/bin/bash
# Builds the player's own arms from the inside out: bones and muscles from an anatomical scan, the skin over them, how it moves, how it holds, and its paint.
#   python3 Fishing/Tools/art/fetch.py bodyparts3d     once: the bones and muscles (143 MB)
#   Fishing/Tools/art/arms/arms.sh                     everything, about seven minutes; afterwards run the check: dotnet run --project Fishing/Tools/check -c Release hands
#   Fishing/Tools/art/arms/arms.sh paint               one step alone, or several
# All that is made on the way lies in Fishing/build/arms (ignored by git). The game's files are Resources/People/arm*.bytes; Tools/check/bones.bytes is for the check.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); work=$(realpath -m "$here/../../../build/arms"); mkdir -p "$work"; cd "$work"
[ -x env/bin/python ] || { python3 -m venv env; env/bin/pip install -q -r "$here/requirements.txt"; }
#      the net  the hand's skin, in four steps  the forearm  tendons, nails  flesh  holds  how it bends        quieter  charts  under load  paint  sleeve  the game's files
steps=(template fit5 fit6 fit7 fit8             forearm      relief          tets   holds  shapes mendshapes   calm     unwrap  tense       paint  sleeve  export)
[ $# -gt 0 ] && steps=("$@")
for s in "${steps[@]}"; do t=$(date +%s); if [ "$s" = paint ]; then env/bin/python "$here/$s.py" 1 > "$s.log" 2>&1; else env/bin/python "$here/$s.py" > "$s.log" 2>&1; fi || { tail -5 "$s.log"; exit 1; }; echo "$s: $(( $(date +%s) - t )) s"; done
