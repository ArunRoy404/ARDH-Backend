#!/bin/bash
# Copies backed-up uploaded files into the api container's volumes.
# Only adds/overwrites files; never deletes anything already in the volumes.
#
# Usage: ./deploy/dokploy/restore-files.sh <folder>
#   <folder> holds image/, document/, bulk-upload/
#   (or files-image/, files-document/, files-bulk-upload/ from the old server's backups)
set -euo pipefail
source "$(dirname "$0")/_lib.sh"

SRC=${1:-}
[ -n "$SRC" ] || die "Usage: $0 <folder with image/ document/ bulk-upload/>"
[ -d "$SRC" ] || die "Folder not found: $SRC"

API=$(ardh_container api)
is_running "$API" || die "api container is not running."

# Source folder for an upload dir (new or old backup naming).
src_dir() {
  if [ -d "$SRC/$1" ]; then echo "$SRC/$1"
  elif [ -d "$SRC/files-$1" ]; then echo "$SRC/files-$1"
  else die "Missing $SRC/$1 (or $SRC/files-$1)."
  fi
}

echo "Source counts:"
for d in "${FILE_DIRS[@]}"; do
  dir=$(src_dir "$d")
  printf '%s: ' "$d"
  find "$dir" -type f | wc -l
done

read -r -p "Copy these files into the api volumes (project $(ardh_project))? Type 'yes' to continue: " CONFIRM
[ "$CONFIRM" = "yes" ] || die "Aborted."

for d in "${FILE_DIRS[@]}"; do
  docker cp "$(src_dir "$d")/." "$API:/app/$d/"
done

echo "Container counts after copy (must be >= source counts):"
count_container_files "$API"
