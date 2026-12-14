#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"

cd "$ROOT_DIR"

dapr run \
  --app-id eabp-admin-web \
  --app-port 19001 \
  --dapr-http-port 3510 \
  --placement-host-address '' \
  --scheduler-host-address '' \
  --resources-path "$ROOT_DIR/samples/dapr-saga/components" \
  -- env ASPNETCORE_ENVIRONMENT=Development dotnet run --project module/admin/E.ABP.Modules.Admin.Web/E.ABP.Modules.Admin.Web.csproj
