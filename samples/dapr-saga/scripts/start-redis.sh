#!/usr/bin/env bash
set -euo pipefail

if docker ps --format '{{.Names}}' | grep -q '^eabp-dapr-redis$'; then
  echo "eabp-dapr-redis already running"
  exit 0
fi

if docker ps -a --format '{{.Names}}' | grep -q '^eabp-dapr-redis$'; then
  docker start eabp-dapr-redis >/dev/null
  echo "eabp-dapr-redis started"
  exit 0
fi

docker run -d --name eabp-dapr-redis -p 6379:6379 redis:7-alpine >/dev/null
echo "eabp-dapr-redis created and started"
