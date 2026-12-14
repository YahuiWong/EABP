#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
VERSION_PROPS="$ROOT_DIR/version.props"
PACKAGE_VERSION="${PACKAGE_VERSION:-}"
PACKAGE_VERSION_PREFIX="${PACKAGE_VERSION_PREFIX:-}"
OUTPUT_MODE="plain"

usage() {
  cat <<'USAGE'
Usage:
  ./build/resolve.package-version.sh [options]

Options:
  --prefix <x.y.z>   Override PackageVersionPrefix from version.props
  --prefix-only      Print the resolved prefix only
  --count-only       Print the git commit count only
  --json             Print a JSON payload
  -h, --help         Show this help message
USAGE
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --prefix)
      PACKAGE_VERSION_PREFIX="${2:-}"
      shift 2
      ;;
    --prefix-only)
      OUTPUT_MODE="prefix"
      shift
      ;;
    --count-only)
      OUTPUT_MODE="count"
      shift
      ;;
    --json)
      OUTPUT_MODE="json"
      shift
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      echo "[resolve.package-version] unknown option: $1" >&2
      usage >&2
      exit 1
      ;;
  esac
done

resolve_prefix_from_props() {
  if [[ ! -f "$VERSION_PROPS" ]]; then
    return 1
  fi

  sed -n 's:.*<PackageVersionPrefix>\(.*\)</PackageVersionPrefix>.*:\1:p' "$VERSION_PROPS" | head -n 1
}

if [[ -z "$PACKAGE_VERSION_PREFIX" ]]; then
  PACKAGE_VERSION_PREFIX="$(resolve_prefix_from_props || true)"
fi

if [[ -z "$PACKAGE_VERSION_PREFIX" ]]; then
  echo "[resolve.package-version] PackageVersionPrefix was not found. Set it in version.props or pass --prefix." >&2
  exit 1
fi

if [[ ! "$PACKAGE_VERSION_PREFIX" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
  echo "[resolve.package-version] invalid PackageVersionPrefix: $PACKAGE_VERSION_PREFIX" >&2
  exit 1
fi

GIT_COMMIT_COUNT="${GIT_COMMIT_COUNT:-}"
if [[ -z "$GIT_COMMIT_COUNT" ]]; then
  if git -C "$ROOT_DIR" rev-parse --is-inside-work-tree >/dev/null 2>&1; then
    GIT_COMMIT_COUNT="$(git -C "$ROOT_DIR" rev-list --count HEAD)"
  else
    GIT_COMMIT_COUNT="0"
  fi
fi

if [[ ! "$GIT_COMMIT_COUNT" =~ ^[0-9]+$ ]]; then
  echo "[resolve.package-version] invalid git commit count: $GIT_COMMIT_COUNT" >&2
  exit 1
fi

if [[ -n "$PACKAGE_VERSION" ]]; then
  RESOLVED_VERSION="$PACKAGE_VERSION"
else
  RESOLVED_VERSION="$PACKAGE_VERSION_PREFIX.$GIT_COMMIT_COUNT"
fi

case "$OUTPUT_MODE" in
  plain)
    printf '%s\n' "$RESOLVED_VERSION"
    ;;
  prefix)
    printf '%s\n' "$PACKAGE_VERSION_PREFIX"
    ;;
  count)
    printf '%s\n' "$GIT_COMMIT_COUNT"
    ;;
  json)
    printf '{"version":"%s","prefix":"%s","commitCount":%s}\n' "$RESOLVED_VERSION" "$PACKAGE_VERSION_PREFIX" "$GIT_COMMIT_COUNT"
    ;;
  *)
    echo "[resolve.package-version] unsupported output mode: $OUTPUT_MODE" >&2
    exit 1
    ;;
esac
