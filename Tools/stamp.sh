#!/bin/bash
# Writes the version on the loading page of finished builds, such as "Alpha · revision 88".
#   Tools/stamp.sh FOLDER...     each folder holds a build's index.html
#   Tools/stamp.sh --file FILE   writes only the number, for a build that puts it into the program
# The revision is the number of commits up to this one, as GitHub counts them. A + behind it means changes that are not committed yet.
set -euo pipefail
repo=$(cd "$(dirname "$0")/.." && pwd)
[ "$(git -C "$repo" rev-parse --is-shallow-repository)" = false ] || { echo "The history is cut short here, so commits cannot be counted."; exit 1; }
revision=$(git -C "$repo" rev-list --count HEAD)
git -C "$repo" diff --quiet HEAD || revision=$revision+
if [ "$1" = --file ]; then echo "$revision" > "$2"; echo "$2: revision $revision"; exit; fi
for folder in "$@"; do
  page=$folder/index.html
  grep -q '<small id="version">' "$page" || { echo "$page has no place for the version."; exit 1; }
  sed -i "s|<small id=\"version\">[^<]*</small>|<small id=\"version\">Alpha · revision $revision</small>|" "$page"
  echo "$page: Alpha · revision $revision"
done
