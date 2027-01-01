#!/bin/bash
# Lets the built game play a list of steps by itself and take pictures, without a window on the desktop.
#   Fishing/Tools/local/look.sh [steps.txt] [folder for the pictures]
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); game=$here/../..; steps=$(realpath "${1:-$here/looks.txt}"); shots=${2:-$game/build/shots/$(date +%H%M)}
mkdir -p "$shots"; shots=$(realpath "$shots"); exe=$(realpath "$game/build/local/project/build/Linux/CedarHollow.x86_64")
run=(); command -v gamescope >/dev/null && run=(gamescope --backend headless -W 1920 -H 1080 -w 1920 -h 1080 --)
timeout 900 "${run[@]}" "$exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -tour "$steps" -shots "$shots" -logFile "$shots/player.log" || true
grep -E 'TOUR (fished|caught|frames|done|friends)|Exception|error|Error' "$shots/player.log" | sort | uniq -c | sort -rn | head -40; echo "Pictures in $shots"
