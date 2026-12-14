#!/usr/bin/env bash
set -euo pipefail

API_BASE_URL="${API_BASE_URL:-http://gateway-web:19000}"
LOGIN_EMAIL="${PLAYWRIGHT_LOGIN_EMAIL:-admin@example.com}"
LOGIN_PASSWORD="${PLAYWRIGHT_LOGIN_PASSWORD:-123456}"

log() {
  printf '[dev-init] %s\n' "$1"
}

request_json() {
  local method="$1"
  local url="$2"
  local token="${3:-}"
  local body="${4:-}"
  if [[ -n "$token" && -n "$body" ]]; then
    curl -sS -X "$method" "$url" -H "Authorization: Bearer $token" -H 'Content-Type: application/json' -d "$body"
  elif [[ -n "$token" ]]; then
    curl -sS -X "$method" "$url" -H "Authorization: Bearer $token"
  elif [[ -n "$body" ]]; then
    curl -sS -X "$method" "$url" -H 'Content-Type: application/json' -d "$body"
  else
    curl -sS -X "$method" "$url"
  fi
}

wait_for_login() {
  for _ in $(seq 1 120); do
    if request_json POST "$API_BASE_URL/api/app/account/login/email" "" "{\"email\":\"$LOGIN_EMAIL\",\"password\":\"$LOGIN_PASSWORD\"}" | jq -e '.success == true' >/dev/null 2>&1; then
      return 0
    fi
    sleep 2
  done
  log 'gateway login endpoint did not become ready in time'
  exit 1
}

login() {
  request_json POST "$API_BASE_URL/api/app/account/login/email" "" "{\"email\":\"$LOGIN_EMAIL\",\"password\":\"$LOGIN_PASSWORD\"}" | jq -r '.data.token'
}

ensure_config() {
  local token="$1"
  local name='compose-demo-config'
  local exists
  exists=$(request_json GET "$API_BASE_URL/api/app/config?keywords=$name" "$token" | jq '.data.items | length')
  if [[ "$exists" -eq 0 ]]; then
    log 'creating demo config'
    request_json POST "$API_BASE_URL/api/app/config" "$token" '{"configName":"compose-demo-config","configKey":"compose.demo.config","configValue":"enabled","orderNum":1,"remark":"compose dev init"}' >/dev/null
  fi
}

ensure_language() {
  local token="$1"
  local exists
  exists=$(request_json GET "$API_BASE_URL/api/app/language-management?resource=ComposeDemo&culture=en" "$token" | jq '[.data[] | select(.key == "ComposeDemo.Welcome")] | length')
  if [[ "$exists" -eq 0 ]]; then
    log 'creating demo language text'
    request_json POST "$API_BASE_URL/api/app/language-management/upsert" "$token" '{"resource":"ComposeDemo","culture":"en","key":"ComposeDemo.Welcome","value":"Compose stack initialized"}' >/dev/null
  fi
}

ensure_feature() {
  local token="$1"
  local exists
  exists=$(request_json GET "$API_BASE_URL/api/app/feature-management/definitions" "$token" | jq '[.data[] | select(.key == "Compose.DemoFeature")] | length')
  if [[ "$exists" -eq 0 ]]; then
    log 'creating demo feature definition'
    request_json POST "$API_BASE_URL/api/app/feature-management/definitions" "$token" '{"key":"Compose.DemoFeature","name":"Compose Demo Feature","defaultValue":"true","description":"Seeded by compose dev init"}' >/dev/null
  fi
}

ensure_notification() {
  local token="$1"
  local exists
  exists=$(request_json GET "$API_BASE_URL/api/app/notification-management?keyword=compose-demo-notification" "$token" | jq '[.data[] | select(.title == "compose-demo-notification")] | length')
  if [[ "$exists" -eq 0 ]]; then
    log 'creating demo notification'
    request_json POST "$API_BASE_URL/api/app/notification-management/upsert" "$token" '{"title":"compose-demo-notification","content":"Compose stack notification seed","type":"System","isPublished":true,"targetScope":"All","targetUserIds":[],"targetRoleNames":[]}' >/dev/null
  fi
}

ensure_cms_page() {
  local token="$1"
  local exists
  exists=$(request_json GET "$API_BASE_URL/api/cms/cms-management/pages?keyword=compose-demo-home" "$token" | jq '.data.items | length')
  if [[ "$exists" -eq 0 ]]; then
    log 'creating demo cms page'
    request_json POST "$API_BASE_URL/api/cms/cms-management/pages" "$token" '{"title":"compose-demo-home","slug":"compose-demo-home","content":"Compose dev stack initialized","isPublished":true}' >/dev/null
  fi
}

main() {
  log 'waiting for gateway login endpoint'
  wait_for_login
  local token
  token=$(login)
  if [[ -z "$token" || "$token" == "null" ]]; then
    log 'unable to acquire token for initialization'
    exit 1
  fi

  ensure_config "$token"
  ensure_language "$token"
  ensure_feature "$token"
  ensure_notification "$token"
  ensure_cms_page "$token"
  log 'initialization completed'
}

main "$@"
