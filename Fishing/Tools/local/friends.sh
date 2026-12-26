#!/bin/bash
# Runs two games at once on this computer, one the guest of the other, and takes pictures of both.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); shots=$(realpath -m "${1:-$here/../../build/shots/friends}"); rm -f /tmp/cedar-hollow-code.txt; mkdir -p "$shots"
"$here/look.sh" "$here/friends-host.txt" "$shots/host" & "$here/look.sh" "$here/friends-guest.txt" "$shots/guest"; wait
grep -h 'TOUR friends' "$shots"/*/player.log; rm -f /tmp/cedar-hollow-code.txt
