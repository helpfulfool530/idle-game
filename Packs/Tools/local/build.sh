#!/bin/bash
# Local build of this game. Everything it makes stays under Packs/build/ (ignored by git).
#   Packs/Tools/local/build.sh          build for browsers
#   Packs/Tools/local/build.sh serve    build, then serve at http://127.0.0.1:8766/
#   Packs/Tools/local/build.sh linux    build the program for this PC; "windows" makes the other one, if the editor has Windows Build Support
set -euo pipefail
game=$(cd "$(dirname "$0")/../.." && pwd); here=$game/build/local; work=$here/project
version=$(awk '/^m_EditorVersion:/{print $2}' "$game/ProjectSettings/ProjectVersion.txt")
unity=$HOME/UnityEditors/$version/Editor/Unity
[ -x "$unity" ] || { echo "Unity $version is not in ~/UnityEditors. Install it in Unity Hub with Web Build Support."; exit 1; }
mkdir -p "$work"
for d in Assets Packages ProjectSettings; do rsync -a --delete "$game/$d/" "$work/$d/"; done
case ${1:-} in
  linux) name=Linux target=StandaloneLinux64 out="Linux/Liber Seminum/LiberSeminum.x86_64" ;;
  windows) name=Windows target=StandaloneWindows64 out="Windows/Liber Seminum/Liber Seminum.exe" ;;
  *) name=WebGL target=WebGL out=WebGL/WebGL/index.html ;;
esac
rm -rf "$work/build/$name"
"$game/../Tools/stamp.sh" --file "$work/revision.txt"
# The Hub's Flatpak sandbox is where the Unity licence lives, so the editor runs inside it.
nice -n 10 flatpak run --command="$unity" com.unity.UnityHub -batchmode -nographics -quit -projectPath "$work" \
  -buildTarget $target -executeMethod BuildScript.Build$name -logFile "$here/build.log" || { grep -E 'error CS|Error|Exception' "$here/build.log" | head -20; exit 1; }
[ -f "$work/build/$out" ] || { echo "No build came out; see $here/build.log"; exit 1; }
if [ $name != WebGL ]; then echo "Built $work/build/$out"; exit; fi
"$game/../Tools/stamp.sh" "$work/build/WebGL/WebGL"
echo "Built $work/build/WebGL/WebGL"
[ "${1:-}" = serve ] && exec python3 -m http.server 8766 --bind 127.0.0.1 -d "$work/build/WebGL/WebGL" || true
