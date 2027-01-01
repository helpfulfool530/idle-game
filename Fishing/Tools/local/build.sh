#!/bin/bash
# Builds the fishing game for Linux on this computer. Everything it makes stays under Fishing/build/ (ignored by git).
#   Fishing/Tools/local/build.sh          build
#   Fishing/Tools/local/build.sh fresh    also prepare the scenery and settings again (after new downloads or shaders)
#   Fishing/Tools/local/build.sh play     build, then start the game
set -euo pipefail
game=$(cd "$(dirname "$0")/../.." && pwd); here=$game/build/local; work=$here/project
version=$(awk '/^m_EditorVersion:/{print $2}' "$game/ProjectSettings/ProjectVersion.txt")
unity=$HOME/UnityEditors/$version/Editor/Unity
[ -x "$unity" ] || { echo "Unity $version is not in ~/UnityEditors."; exit 1; }
mkdir -p "$work/Assets" "$work/ProjectSettings" "$work/Packages"
# Generated and downloaded files live only in the working copy, or are linked into it.
rsync -a --delete --exclude /External --exclude /Generated --exclude /Settings "$game/Assets/" "$work/Assets/"
# The heavy trees stay behind: Tools/art/lighten.py has made light ones of them, in External/light.
heavy=(); for f in "$game"/Assets/External/*/*.gltf; do [ -f "$f" ] && heavy+=(--exclude "/$(basename "$(dirname "$f")")/"); done
[ -d "$game/Assets/External" ] && { mkdir -p "$work/Assets/External"; rsync -a --delete --delete-excluded --filter 'P *.meta' "${heavy[@]}" --exclude '*.meta' "$game/Assets/External/" "$work/Assets/External/"; }
rsync -a "$game/Packages/manifest.json" "$work/Packages/"; rsync -a "$game/ProjectSettings/ProjectVersion.txt" "$work/ProjectSettings/"
run() { # The Hub's Flatpak sandbox is where the Unity licence lives, so the editor runs inside it.
  nice -n 10 flatpak run --command="$unity" com.unity.UnityHub -batchmode $3 -quit -projectPath "$work" -buildTarget Linux64 -executeMethod "$1" -logFile "$here/$2.log" \
    || { grep -E 'error CS|Shader error|Error|Exception' "$here/$2.log" | sort -u | head -30; exit 1; }
  grep -E 'BUILD|Shader error|Shader warning' "$here/$2.log" | sort -u | head -30
}
if [ "${1:-}" = fresh ] || [ ! -f "$work/Assets/Settings/URP.asset" ]; then run Fishing.EditorTools.Build.Prepare prepare ""; fi
run Fishing.EditorTools.Build.Linux build "-nographics"
echo "Built $work/build/Linux/CedarHollow.x86_64"
[ "${1:-}" = play ] && exec "$work/build/Linux/CedarHollow.x86_64" || true
