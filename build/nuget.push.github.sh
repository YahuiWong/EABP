#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
OUT_DIR="${NUGET_PACKAGE_DIR:-$ROOT_DIR/.artifacts/nuget/local}"
# GitHub Packages 的源地址是 owner 作用域的。优先从 CI 注入的 GITHUB_REPOSITORY
# 推导，而不是把 owner 名字硬编码 —— 硬编码会在 fork 或换组织时静默推到错误的源。
REPO_OWNER="${GITHUB_REPOSITORY%%/*}"
SOURCE_URL="${GITHUB_PACKAGES_SOURCE:-https://nuget.pkg.github.com/${REPO_OWNER:-YahuiWong}/index.json}"
USERNAME="${GITHUB_PACKAGES_USER:-${GITHUB_ACTOR:-}}"
TOKEN="${GITHUB_PACKAGES_TOKEN:-${GITHUB_TOKEN:-}}"
SOURCE_NAME="github-packages-temp"

cleanup() {
  dotnet nuget remove source "$SOURCE_NAME" >/dev/null 2>&1 || true
}
trap cleanup EXIT

if [[ ! -d "$OUT_DIR" ]]; then
  echo "[nuget.push.github] skip: package directory not found: $OUT_DIR"
  exit 0
fi

if [[ -z "$USERNAME" || -z "$TOKEN" ]]; then
  echo "[nuget.push.github] skip: missing GITHUB_PACKAGES_USER/GITHUB_PACKAGES_TOKEN (or GITHUB_ACTOR/GITHUB_TOKEN)"
  exit 0
fi

dotnet nuget remove source "$SOURCE_NAME" >/dev/null 2>&1 || true
dotnet nuget add source "$SOURCE_URL" \
  --name "$SOURCE_NAME" \
  --username "$USERNAME" \
  --password "$TOKEN" \
  --store-password-in-clear-text >/dev/null

shopt -s nullglob
packages=("$OUT_DIR"/*.nupkg)
if (( ${#packages[@]} == 0 )); then
  echo "[nuget.push.github] skip: no packages found in $OUT_DIR"
  exit 0
fi

for package in "${packages[@]}"; do
  case "$package" in
    *.snupkg|*.symbols.nupkg)
      continue
      ;;
  esac

  echo "[nuget.push.github] pushing $(basename "$package")"
  dotnet nuget push "$package" \
    --source "$SOURCE_NAME" \
    --api-key "$TOKEN" \
    --skip-duplicate
done

echo "[nuget.push.github] done"
