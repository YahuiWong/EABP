#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
OUT_DIR="$ROOT_DIR/published"
SOURCE_URL="${NUGET_SOURCE_URL:-https://api.nuget.org/v3/index.json}"
API_KEY="${NUGET_API_KEY:-}"

if [[ ! -d "$OUT_DIR" ]]; then
  echo "[nuget.push] skip: published directory not found: $OUT_DIR"
  exit 0
fi

if [[ -z "$API_KEY" ]]; then
  echo "[nuget.push] skip: NUGET_API_KEY is empty"
  exit 0
fi

shopt -s nullglob
packages=("$OUT_DIR"/*.nupkg)
if (( ${#packages[@]} == 0 )); then
  echo "[nuget.push] skip: no packages found"
  exit 0
fi

for package in "${packages[@]}"; do
  if [[ "$package" == *.symbols.nupkg ]]; then
    continue
  fi

  echo "[nuget.push] pushing $package"
  dotnet nuget push "$package" \
    --source "$SOURCE_URL" \
    --api-key "$API_KEY" \
    --skip-duplicate
 done

 echo "[nuget.push] done"
