#!/usr/bin/env bash
# Convert the release ZIP to Unity's GUID-based import layout.
set -euo pipefail
zip=$1
output=$2
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
src="$tmp/source"
stage="$tmp/export"
root='Assets/PhysBone Collider Link'
mkdir -p "$src" "$stage"
unzip -q "$zip" -d "$src"

# Preserve the folder GUID used in the original Assets-folder distribution.
folder="$stage/2719c3cb491b5de4495cc26037854d1f"
mkdir "$folder"
printf '%s' "$root" > "$folder/pathname"
cat > "$folder/asset.meta" <<'META'
fileFormatVersion: 2
guid: 2719c3cb491b5de4495cc26037854d1f
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:
META

while IFS= read -r -d '' asset; do
  path=${asset#"$src/"}
  # Unity installs VPM manifests from Packages, not from imported Assets.
  [[ "$path" != package.json ]] || continue
  guid=$(awk '$1 == "guid:" {sub(/\r$/, "", $2); print $2}' "$asset.meta")
  [[ "$guid" =~ ^[0-9a-f]{32}$ ]] || { echo "Invalid GUID for $path" >&2; exit 1; }
  mkdir "$stage/$guid"
  printf '%s' "$root/$path" > "$stage/$guid/pathname"
  cp "$asset.meta" "$stage/$guid/asset.meta"
  if [[ -f "$asset" ]]; then
    cp "$asset" "$stage/$guid/asset"
  fi
done < <(find "$src" -mindepth 1 ! -name '*.meta' -print0)

tar --format=ustar -czf "$output" -C "$stage" .