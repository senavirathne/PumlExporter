#!/usr/bin/env bash
# Compares each diagram file that changed since $BASE with its version in $BASE.
# Saves pictures and Markdown reports in $OUTPUT, and adds the reports to the GitHub job summary.
#
#   BASE          commit to compare with (required)
#   PUMLEXPORTER  path to the PumlExporter executable (required)
#   FILES         git pathspecs of the diagrams, separated by spaces (default: "*.puml *.svg")
#   OUTPUT        folder for the results (default: diagram-changes)
set -euo pipefail

: "${BASE:?Set BASE to the commit to compare with.}"
: "${PUMLEXPORTER:?Set PUMLEXPORTER to the PumlExporter executable.}"
FILES="${FILES:-*.puml *.svg}"
OUTPUT="${OUTPUT:-diagram-changes}"
SUMMARY="${GITHUB_STEP_SUMMARY:-/dev/null}"

read -r -a pathspecs <<< "$FILES"
changed=()
while IFS= read -r file; do
  changed+=("$file")
done < <(git diff --name-only --diff-filter=M "$BASE" -- "${pathspecs[@]}" | grep -v '\.changes\.' || true)

if [ "${#changed[@]}" -eq 0 ]; then
  echo "No diagrams changed since $BASE." | tee -a "$SUMMARY"
  exit 0
fi

mkdir -p "$OUTPUT"
for file in "${changed[@]}"; do
  name="${file//\//_}"
  stem="${name%.*}"
  extension="${file##*.}"
  echo "Comparing $file"
  "$PUMLEXPORTER" "$file" "$OUTPUT/$stem.changes.$extension" --git "$BASE" --report "$OUTPUT/$stem.changes.md"
  if [ "$extension" = svg ]; then
    "$PUMLEXPORTER" "$file" "$OUTPUT/$stem.focus.svg" --git "$BASE" --focus > /dev/null
  fi
  # Under a heading per file, with the report's own title dropped and its headings one level down.
  { echo "## $file"; echo; sed -e '1,2d' -e 's/^#/##/' "$OUTPUT/$stem.changes.md"; echo; } >> "$SUMMARY"
done
