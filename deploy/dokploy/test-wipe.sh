#!/bin/bash
# TEST SERVER ONLY. Wipes the ARDH test stack back to empty:
#   - empties the upload folders (image/, document/, bulk-upload/) inside their volumes
#   - drops ArdhDb; the api recreates an empty schema (all migrations) when it starts
# The volumes themselves are kept. Afterwards: test-seed.sh (dummy data) or test-create-admin.sh.
#
# Refuses to run when the api's BaseURL is the production API host, and asks you to
# type the test API host to confirm. Never use on production.
#
# Usage: ./deploy/dokploy/test-wipe.sh
set -euo pipefail
source "$(dirname "$0")/_lib.sh"

PROD_HOST="api.ardh.co.in"

DB=$(ardh_container db)
API=$(ardh_container api)
is_running "$DB" || die "db container is not running."
is_running "$API" || die "api container is not running (needed to empty the upload folders). Start it in Dokploy first."

BASE_URL=$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' "$API" | sed -n 's/^BaseURL=//p')
HOST=${BASE_URL#*://}
HOST=${HOST%%/*}
[ -n "$HOST" ] || die "Could not read BaseURL from the api container. Refusing to wipe."
[ "$HOST" != "$PROD_HOST" ] || die "This api serves $PROD_HOST (production). Refusing to wipe."

echo "Project: $(ardh_project)"
echo "API host: $HOST"
echo "Upload files now:"
count_container_files "$API"
echo
echo "This DELETES the whole ArdhDb database and every uploaded file on this stack."
read -r -p "Type the API host ($HOST) to continue: " CONFIRM
[ "$CONFIRM" = "$HOST" ] || die "Aborted."

echo "Emptying upload folders..."
for d in "${FILE_DIRS[@]}"; do
  docker exec "$API" sh -c "[ -d /app/$d ] && find /app/$d -mindepth 1 -delete || true"
done

echo "Stopping api..."
docker stop "$API" >/dev/null

echo "Dropping ArdhDb..."
sqlcmd_db "$DB" "IF DB_ID('ArdhDb') IS NOT NULL
BEGIN
  ALTER DATABASE ArdhDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
  DROP DATABASE ArdhDb;
END"
docker exec "$DB" sh -c 'rm -f /var/opt/mssql/backup/*.bak' || true

echo "Starting api (creates an empty ArdhDb)..."
docker start "$API" >/dev/null

for _ in $(seq 1 60); do
  STATE=$(docker inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{else}}{{.State.Status}}{{end}}' "$API")
  [ "$STATE" = "healthy" ] && break
  sleep 5
done
[ "$STATE" = "healthy" ] || die "api is not healthy after 5 minutes (state: $STATE). Check: docker logs $API"

echo "Upload files now:"
count_container_files "$API"
echo "Wipe complete: empty database, no users. Next: bash deploy/dokploy/test-seed.sh <admin-email> '<password>'"
