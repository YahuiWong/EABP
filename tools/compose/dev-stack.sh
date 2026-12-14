#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
COMPOSE_FILE="$ROOT_DIR/compose.yaml"
CORE_SERVICES=(postgres rabbitmq admin-web cms-web gateway-web vue3-admin)
OBS_SERVICES=(loki promtail grafana)
HEALTHY_CONTAINERS=(eabp-postgres eabp-rabbitmq eabp-admin-web eabp-cms-web eabp-gateway-web eabp-vue3-admin eabp-loki eabp-grafana)

run_compose() {
  docker compose -f "$COMPOSE_FILE" "$@"
}

run_init_service() {
  docker compose -f "$COMPOSE_FILE" --profile init run --rm dev-init
}

wait_for_container() {
  local name="$1"
  for _ in $(seq 1 180); do
    local state
    state=$(docker inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{else}}{{.State.Status}}{{end}}' "$name" 2>/dev/null || true)
    if [[ "$state" == 'healthy' || "$state" == 'running' ]]; then
      return 0
    fi
    sleep 2
  done
  echo "container $name did not become healthy" >&2
  return 1
}

cmd="${1:-up}"
case "$cmd" in
  up)
    run_compose up -d "${CORE_SERVICES[@]}" "${OBS_SERVICES[@]}"
    "$0" wait
    ;;
  wait)
    for container in "${HEALTHY_CONTAINERS[@]}"; do
      wait_for_container "$container"
    done
    ;;
  seed)
    run_init_service
    ;;
  bootstrap)
    run_compose up -d "${CORE_SERVICES[@]}" "${OBS_SERVICES[@]}"
    "$0" wait
    "$0" seed
    ;;
  rebuild)
    run_compose build "${CORE_SERVICES[@]}"
    ;;
  down)
    run_compose down --remove-orphans
    ;;
  reset)
    run_compose down -v --remove-orphans
    rm -rf "$ROOT_DIR/.docker-runtime/logs" "$ROOT_DIR/.docker-runtime/dpkeys" "$ROOT_DIR/.docker-runtime/grafana" "$ROOT_DIR/.docker-runtime/loki"
    ;;
  test)
    pnpm --dir "$ROOT_DIR/vue3-element-admin-ts" test:e2e
    ;;
  *)
    echo "usage: $0 {up|wait|seed|bootstrap|rebuild|down|reset|test}" >&2
    exit 1
    ;;
esac
