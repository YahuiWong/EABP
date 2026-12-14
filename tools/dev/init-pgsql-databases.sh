#!/usr/bin/env bash
set -euo pipefail

CONTAINER_NAME="${1:-eabp-postgres}"
DB_USER="${2:-eabp}"

for DB in eabp_admin_default eabp_cms_default; do
  EXISTS=$(docker exec "$CONTAINER_NAME" psql -U "$DB_USER" -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='${DB}'")
  if [[ "$EXISTS" == "1" ]]; then
    echo "[skip] database ${DB} already exists"
  else
    docker exec "$CONTAINER_NAME" psql -U "$DB_USER" -d postgres -c "CREATE DATABASE ${DB};"
    echo "[ok] created database ${DB}"
  fi
done

echo "Done."
