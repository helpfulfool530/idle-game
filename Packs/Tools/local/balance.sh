#!/bin/bash
# Balances the game by itself: plays thousands of whole games, moves the boss numbers until the fights are fair,
# writes them into Assets/Scripts/Core/Field.cs, then measures every card and runs all the checks. One to two minutes.
#   Packs/Tools/local/balance.sh [games] [rounds]
# Full reports go to Packs/build/local/balance/; only what matters is printed.
set -euo pipefail
game=$(cd "$(dirname "$0")/../.." && pwd); out=$game/build/local/balance; mkdir -p "$out"; cd "$game"
dotnet=$(command -v dotnet || ls -d "$HOME"/UnityEditors/*/Editor/Data/DotNetSdk/dotnet | tail -1)
build() { "$dotnet" build -c Release -v q --nologo Tools/check > "$out/build.txt" || { cat "$out/build.txt"; exit 1; }; }
check() { "$dotnet" run --no-build -c Release --project Tools/check -- "$@"; }
games=${1:-300}
build
check tune "$games" "${2:-40}" write > "$out/tune.txt"
build
check cards $((games * 2 / 5)) > "$out/cards.txt" & cards=$!
passed=yes; check 30 > "$out/check.txt" 2>&1 || passed=no
wait $cards
sed -n '/^LifeTimes/,/^page boss/{/^page boss/!p}' "$out/tune.txt"
sed -n '/^page   lost/,$p' "$out/tune.txt"
echo "fights won of a hundred, and seconds, by page (snail, drake, hare, wyrm):"
awk '/^page boss/{on=1;next} /^page   lost/{on=0} on{p=$1; line[p]=line[p] sprintf("  %3d in %2ds",$6,$8)} END{for(p=0;p<6;p++) print "  " p line[p]}' "$out/tune.txt"
cat "$out/cards.txt"
echo "all checks passed: $passed"; grep "NOT SO" "$out/check.txt" || true
