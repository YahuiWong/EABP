#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"

cd "$ROOT_DIR/samples/dapr-saga/go-inventory-service"

dapr run \
  --app-id inventory-go \
  --app-port 18081 \
  --dapr-http-port 3511 \
  --placement-host-address '' \
  --scheduler-host-address '' \
  --resources-path "$ROOT_DIR/samples/dapr-saga/components" \
  -- go run .
