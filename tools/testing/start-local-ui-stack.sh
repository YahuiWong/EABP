#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
LOG_DIR="$ROOT_DIR/.tmp/local-run"
mkdir -p "$LOG_DIR"

is_healthy() {
  local url="$1"
  local expected_codes_csv="$2"
  local code
  code="$(curl -s -o /dev/null -w '%{http_code}' "$url" || true)"
  IFS=',' read -r -a expected_codes <<<"$expected_codes_csv"
  for expected in "${expected_codes[@]}"; do
    if [[ "$code" == "$expected" ]]; then
      return 0
    fi
  done
  return 1
}

start_if_missing() {
  local name="$1"
  local health_url="$2"
  local expected_codes_csv="$3"
  local log_file="$4"
  shift 4

  if is_healthy "$health_url" "$expected_codes_csv"; then
    echo "[$name] already healthy: $health_url ($expected_codes_csv)"
    return 0
  fi

  echo "[$name] starting"
  nohup "$@" >"$log_file" 2>&1 &

  for _ in $(seq 1 120); do
    if is_healthy "$health_url" "$expected_codes_csv"; then
      echo "[$name] healthy: $health_url ($expected_codes_csv)"
      return 0
    fi
    sleep 2
  done

  echo "[$name] failed to become healthy, last log:"
  tail -n 80 "$log_file" || true
  return 1
}

start_if_missing \
  admin-web \
  http://127.0.0.1:19001/api/app/account/captcha-image \
  200 \
  "$LOG_DIR/admin-web.log" \
  env ASPNETCORE_ENVIRONMENT=Development EventBus__Mode=InMemory EventBus__FallbackToInMemoryWhenMqUnavailable=true RbacOptions__EnableCaptcha=false \
    dotnet run --project "$ROOT_DIR/module/admin/E.ABP.Modules.Admin.Web/E.ABP.Modules.Admin.Web.csproj"

start_if_missing \
  cms-web \
  "http://127.0.0.1:19002/cms-management/pages?skipCount=1&maxResultCount=1" \
  200 \
  "$LOG_DIR/cms-web.log" \
  env ASPNETCORE_ENVIRONMENT=Development EventBus__Mode=InMemory EventBus__FallbackToInMemoryWhenMqUnavailable=true \
    dotnet run --project "$ROOT_DIR/module/cms/E.ABP.Modules.Cms.Web/E.ABP.Modules.Cms.Web.csproj"

start_if_missing \
  cms-site-web \
  http://127.0.0.1:19005/site \
  200,404 \
  "$LOG_DIR/cms-site-web.log" \
  env ASPNETCORE_ENVIRONMENT=Development EventBus__Mode=InMemory EventBus__FallbackToInMemoryWhenMqUnavailable=true \
    dotnet run --project "$ROOT_DIR/module/cms-site/E.ABP.Modules.Cms.Site.Web/E.ABP.Modules.Cms.Site.Web.csproj"

start_if_missing \
  gateway-web \
  http://127.0.0.1:19000/api/app/account/captcha-image \
  200 \
  "$LOG_DIR/gateway-web.log" \
  env ASPNETCORE_ENVIRONMENT=Development \
    dotnet run --project "$ROOT_DIR/module/gateway/E.ABP.Modules.Gateway.Web/E.ABP.Modules.Gateway.Web.csproj"

start_if_missing \
  vue3-admin \
  http://127.0.0.1:3010 \
  200 \
  "$LOG_DIR/vue3-admin.log" \
  pnpm --dir "$ROOT_DIR/vue3-element-admin-ts" dev --host 127.0.0.1 --port 3010

echo "local ui stack is ready"
echo "  admin   http://127.0.0.1:19001"
echo "  cms     http://127.0.0.1:19002"
echo "  site    http://127.0.0.1:19005"
echo "  gateway http://127.0.0.1:19000"
echo "  web     http://127.0.0.1:3010"
