#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT_DIR"

if [[ "${1:-}" == "--compose-up" ]]; then
  docker compose up -d --build cms-db-migrator cms-web cms-site-web gateway-web vue3-admin
fi

dotnet test tests/E.ABP.Modules.CmsManagement.Application.Test/E.ABP.Modules.CmsManagement.Application.Test.csproj
pnpm --dir vue3-element-admin-ts type-check
pnpm --dir vue3-element-admin-ts test:unit:cms-api
pnpm --dir vue3-element-admin-ts test:e2e:cms:compose
