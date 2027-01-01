#!/bin/bash
# Copies the finished build to ~/Games/CedarHollow and puts the game into the desktop's menu, so that a new build never
# disturbs a game that is being played. The copy before this one stays in ~/Games/CedarHollow.before.
#   Fishing/Tools/local/keep.sh [picture for the icon]
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); from=$(realpath "$here/../../build/local/project/build/Linux"); to=$HOME/Games/CedarHollow; menu=$HOME/.local/share/applications/cedar-hollow-fishing.desktop
[ -x "$from/CedarHollow.x86_64" ] || { echo "There is no finished build in $from"; exit 1; }
for p in /proc/[0-9]*/exe; do [ "$(readlink "$p" 2>/dev/null)" != "$(realpath -m "$to")/CedarHollow.x86_64" ] || { echo "The game is being played. Nothing was changed."; exit 1; }; done
mkdir -p "$HOME/Games"; rm -rf "$to.new"; mkdir "$to.new"; (cd "$from" && tar --exclude='*_DontShipItWithYourGame' --exclude='*_ButDontShipItWithYourGame' -cf - .) | tar -xf - -C "$to.new"
if [ -n "${1:-}" ]; then cp "$1" "$to.new/icon.png"; elif [ -f "$to/icon.png" ]; then cp "$to/icon.png" "$to.new/icon.png"; fi
if [ -d "$to" ]; then rm -rf "$to.before"; mv "$to" "$to.before"; fi; mv "$to.new" "$to"
printf '%s\n' '[Desktop Entry]' 'Type=Application' 'Name=Cedar Hollow Fishing' 'Comment=Float fishing on a mountain lake' "Exec=$to/CedarHollow.x86_64" "Path=$to" "Icon=$to/icon.png" 'Categories=Game;Simulation;' 'Terminal=false' > "$menu"
command -v update-desktop-database >/dev/null && update-desktop-database "$(dirname "$menu")" || true; echo "The game is in $to ($(du -sh "$to" | cut -f1)) and in the menu as Cedar Hollow Fishing"
