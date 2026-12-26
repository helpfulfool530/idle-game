#!/bin/bash
# Builds one game from this folder and serves it on this PC only, beside the builds of others.
#   Strata/play.sh seminum | silvae
set -euo pipefail
cd "$(dirname "$0")/.."
case "${1:-}" in
  seminum) Packs/Tools/local/build.sh; site=Packs/build/local/project/build/WebGL/WebGL; port=8786 ;;
  silvae)  Tools/local/build.sh; site=build/local/project/build/WebGL/WebGL; port=8785 ;;
  *) echo "Say which game: seminum or silvae"; exit 2 ;;
esac
echo "Play it at http://127.0.0.1:$port/ . Close this window or press Ctrl+C to stop."
exec python3 -m http.server "$port" --bind 127.0.0.1 -d "$site"
