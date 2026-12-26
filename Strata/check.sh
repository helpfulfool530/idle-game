#!/bin/bash
# Checks the rules of one game with the .NET that comes with Unity.
#   Strata/check.sh seminum | silvae
set -uo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
dotnet=$HOME/UnityEditors/$version/Editor/Data/DotNetSdk/dotnet
[ -x "$dotnet" ] || dotnet=$(command -v dotnet) || { echo "FAILED: no dotnet found"; exit 1; }
case "${1:-}" in
  seminum) what=(--project Packs/Tools/check rules) ;;
  silvae)  what=(--project Tools/check) ;;
  *) echo "Say which game: seminum or silvae"; exit 2 ;;
esac
out=$("$dotnet" run -c Release "${what[@]}" 2>&1); code=$?
if [ $code -eq 0 ]; then echo "$out" | tail -3; echo "PASSED"
else echo "$out" | grep -E 'error|FAIL' | sort -u | head -20; echo "FAILED"; fi
exit $code
