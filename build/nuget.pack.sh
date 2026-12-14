#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
OUT_DIR="$ROOT_DIR/.artifacts/nuget/local"
CONFIGURATION="Release"
PACKAGE_VERSION="${PACKAGE_VERSION:-}"
PACKAGE_VERSION_PREFIX="${PACKAGE_VERSION_PREFIX:-}"
VERSION_SUFFIX="${VERSION_SUFFIX:-}"
CLEAN_OUTPUT=false
WITH_SYMBOLS=false
SKIP_BUILD=false

usage() {
  cat <<'USAGE'
Usage:
  ./build/nuget.pack.sh [options]

Options:
  --output <dir>            Package output directory (default: ./.artifacts/nuget/local)
  --configuration <name>    Build configuration (default: Release)
  --version <semver>        Override PackageVersion
  --prefix <x.y.z>          Override PackageVersionPrefix before computing the 4th segment
  --suffix <text>           Set VersionSuffix
  --clean                   Clean output directory before packing
  --symbols                 Generate symbols package (.snupkg)
  --skip-build              Skip build during packing (--no-build)
  -h, --help                Show this help message
USAGE
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --output)
      OUT_DIR="${2:-}"
      shift 2
      ;;
    --configuration)
      CONFIGURATION="${2:-}"
      shift 2
      ;;
    --version)
      PACKAGE_VERSION="${2:-}"
      shift 2
      ;;
    --prefix)
      PACKAGE_VERSION_PREFIX="${2:-}"
      shift 2
      ;;
    --suffix)
      VERSION_SUFFIX="${2:-}"
      shift 2
      ;;
    --clean)
      CLEAN_OUTPUT=true
      shift
      ;;
    --symbols)
      WITH_SYMBOLS=true
      shift
      ;;
    --skip-build)
      SKIP_BUILD=true
      shift
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      echo "[nuget.pack] unknown option: $1" >&2
      usage >&2
      exit 1
      ;;
  esac
done

if [[ -z "$OUT_DIR" ]]; then
  echo "[nuget.pack] --output cannot be empty" >&2
  exit 1
fi

if [[ "$CLEAN_OUTPUT" == true && -d "$OUT_DIR" ]]; then
  rm -rf "$OUT_DIR"
fi
mkdir -p "$OUT_DIR"

cd "$ROOT_DIR"

resolve_args=()
if [[ -n "$PACKAGE_VERSION_PREFIX" ]]; then
  resolve_args+=("--prefix" "$PACKAGE_VERSION_PREFIX")
fi

resolve_package_value() {
  local cmd=("$ROOT_DIR/build/resolve.package-version.sh")
  if (( ${#resolve_args[@]} > 0 )); then
    cmd+=("${resolve_args[@]}")
  fi
  if (( $# > 0 )); then
    cmd+=("$@")
  fi
  "${cmd[@]}"
}

if [[ -z "$PACKAGE_VERSION" ]]; then
  PACKAGE_VERSION="$(resolve_package_value)"
fi
PACKAGE_VERSION_PREFIX="$(resolve_package_value --prefix-only)"
GIT_COMMIT_COUNT="$(resolve_package_value --count-only)"
SOURCE_REVISION_ID="$(git rev-parse --short HEAD 2>/dev/null || echo unknown)"

projects=()
while IFS= read -r project; do
  projects+=("$project")
done < <(find framework module -name "*.csproj" \
  ! -path "*/bin/*" \
  ! -path "*/obj/*" \
  ! -path "*/tests/*" \
  ! -name "*.Web.csproj" \
  ! -name "*.Host.csproj" \
  ! -name "*.DbMigrator.Host.csproj")

if (( ${#projects[@]} == 0 )); then
  echo "[nuget.pack] no packable projects found"
  exit 0
fi

echo "[nuget.pack] resolved prefix  -> $PACKAGE_VERSION_PREFIX"
echo "[nuget.pack] resolved version -> $PACKAGE_VERSION"
echo "[nuget.pack] git commits      -> $GIT_COMMIT_COUNT"

pack_args=(
  "-c" "$CONFIGURATION"
  "-o" "$OUT_DIR"
  "/p:ContinuousIntegrationBuild=true"
  "/p:PackageVersion=$PACKAGE_VERSION"
  "/p:Version=$PACKAGE_VERSION"
  "/p:InformationalVersion=$PACKAGE_VERSION+$SOURCE_REVISION_ID"
)
if [[ "$SKIP_BUILD" == true ]]; then
  pack_args+=("--no-build")
fi
if [[ -n "$VERSION_SUFFIX" ]]; then
  pack_args+=("/p:VersionSuffix=$VERSION_SUFFIX")
fi
if [[ "$WITH_SYMBOLS" == true ]]; then
  pack_args+=("/p:IncludeSymbols=true" "/p:SymbolPackageFormat=snupkg")
fi

for project in "${projects[@]}"; do
  echo "[nuget.pack] packing $project"
  dotnet pack "$project" "${pack_args[@]}"
done

sha256_file() {
  local file="$1"
  if command -v sha256sum >/dev/null 2>&1; then
    sha256sum "$file" | awk '{print $1}'
  else
    shasum -a 256 "$file" | awk '{print $1}'
  fi
}

manifest_path="$OUT_DIR/packages.manifest.json"
{
  echo "{"
  echo "  \"generatedAtUtc\": \"$(date -u +"%Y-%m-%dT%H:%M:%SZ")\","
  echo "  \"configuration\": \"$CONFIGURATION\","
  echo "  \"packageVersionPrefix\": \"$PACKAGE_VERSION_PREFIX\","
  echo "  \"packageVersion\": \"$PACKAGE_VERSION\","
  echo "  \"gitCommitCount\": $GIT_COMMIT_COUNT,"
  echo "  \"sourceRevisionId\": \"$SOURCE_REVISION_ID\","
  if [[ -n "$VERSION_SUFFIX" ]]; then
    echo "  \"versionSuffix\": \"$VERSION_SUFFIX\","
  fi
  echo "  \"packages\": ["

  shopt -s nullglob
  packages=("$OUT_DIR"/*.nupkg "$OUT_DIR"/*.snupkg)
  first=true
  for package in "${packages[@]}"; do
    hash="$(sha256_file "$package")"
    name="$(basename "$package")"
    if [[ "$first" == true ]]; then
      first=false
    else
      echo ","
    fi
    printf '    { "file": "%s", "sha256": "%s" }' "$name" "$hash"
  done
  echo
  echo "  ]"
  echo "}"
} > "$manifest_path"

echo "[nuget.pack] done -> $OUT_DIR"
echo "[nuget.pack] manifest -> $manifest_path"
