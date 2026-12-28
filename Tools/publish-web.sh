#!/bin/sh
# Puts Builds/Web on the gh-pages branch. Make the build first (Game > Build Web).
# gh-pages holds only the newest build, as a single commit, so old builds don't pile up in the repo.
set -e
root=$(cd "$(dirname "$0")/.." && pwd)
build="$root/Builds/Web"
remote=$(git -C "$root" remote get-url origin)
[ -f "$build/index.html" ] || { echo "No build in Builds/Web." >&2; exit 1; }
big=$(find "$build" -type f -size +99M)
[ -z "$big" ] || { echo "Too big for GitHub: $big" >&2; exit 1; }

out="$root/Builds/Publish"
rm -rf "$out"
mkdir -p "$out"
cp -r "$build/." "$out/"
touch "$out/.nojekyll"
cd "$out"
git init -q
git checkout -q -b gh-pages
git config core.autocrlf false
git add -A
git commit -q -m "Web build of $(git -C "$root" rev-parse --short HEAD)"
git push -f "$remote" gh-pages
