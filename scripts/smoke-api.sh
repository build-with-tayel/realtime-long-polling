#!/usr/bin/env bash
set -euo pipefail

base_url="${1%/}"
environment="${2:?Specify dev, staging, or prod}"
case "$environment" in dev|staging|prod) ;; *) exit 2 ;; esac

scratch_dir=$(mktemp -d)
wait_pid=''
cleanup() {
  if [[ -n "$wait_pid" ]]; then
    kill "$wait_pid" 2>/dev/null || true
    wait "$wait_pid" 2>/dev/null || true
  fi
  rm -f "$scratch_dir/update.json" "$scratch_dir/timeout.body"
  rmdir "$scratch_dir"
}
trap cleanup EXIT

curl --fail --silent --show-error --max-time 10 --retry 12 --retry-all-errors --retry-delay 5 "$base_url/health" |
  jq -e '.status == "Healthy"' >/dev/null

if [[ "$environment" == prod ]]; then
  for path in /openapi/v1.json /swagger/index.html; do
    [[ $(curl --silent --show-error --max-time 10 --output /dev/null --write-out '%{http_code}' "$base_url$path") == 404 ]]
  done
else
  curl --fail --silent --show-error --max-time 10 "$base_url/openapi/v1.json" |
    jq -e '.paths["/orders/{id}/wait"].get' >/dev/null
  curl --fail --silent --show-error --max-time 10 "$base_url/swagger/index.html" >/dev/null
fi

order=$(curl --fail --silent --show-error --max-time 10 -X POST "$base_url/orders")
jq -e '.status == "Placed" and .version == 0' <<< "$order" >/dev/null
order_id=$(jq -er '.id' <<< "$order")
curl --fail --silent --show-error --max-time 35 "$base_url/orders/$order_id/wait?afterVersion=0" > "$scratch_dir/update.json" &
wait_pid=$!
sleep 1
kill -0 "$wait_pid"
curl --fail --silent --show-error --max-time 10 -X POST "$base_url/orders/$order_id/advance" |
  jq -e '.status == "Preparing" and .version == 1' >/dev/null
wait "$wait_pid"
wait_pid=''
jq -e --arg id "$order_id" '.id == $id and .status == "Preparing" and .version == 1' "$scratch_dir/update.json" >/dev/null

status=$(curl --silent --show-error --max-time 35 --output "$scratch_dir/timeout.body" --write-out '%{http_code}' "$base_url/orders/$order_id/wait?afterVersion=1")
[[ "$status" == 204 && ! -s "$scratch_dir/timeout.body" ]]

# Finish the demo order so smoke tests leave no active orders.
for expected in OnTheWay Delivered; do
  curl --fail --silent --show-error --max-time 10 -X POST "$base_url/orders/$order_id/advance" |
    jq -e --arg status "$expected" '.status == $status' >/dev/null
done
echo "API smoke checks passed ($environment)."
