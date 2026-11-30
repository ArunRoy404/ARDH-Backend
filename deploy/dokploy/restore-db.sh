#!/bin/bash
# Restores ArdhDb from a .bak file, replacing the current database.
# Used on the first Dokploy deploy, or after a failed release with the developer's approval.
# The api container is stopped during the restore and started again afterwards.
#
# Usage: ./deploy/dokploy/restore-db.sh /root/ardh-restore/ArdhDb-2026-12-01-1000.bak
set -euo pipefail
source "$(dirname "$0")/_lib.sh"

BAK_FILE=${1:-}
[ -n "$BAK_FILE" ] || die "Usage: $0 <path-to-backup.bak>"
[ -f "$BAK_FILE" ] || die "File not found: $BAK_FILE"

DB=$(ardh_container db)
API=$(ardh_container api)
is_running "$DB" || die "db container is not running."

read -r -p "This REPLACES all data in ArdhDb (project $(ardh_project)) with $BAK_FILE. Type 'yes' to continue: " CONFIRM
[ "$CONFIRM" = "yes" ] || die "Aborted."

if is_running "$API"; then
  echo "Stopping api..."
  docker stop "$API" >/dev/null
fi

docker exec "$DB" mkdir -p /var/opt/mssql/backup
docker cp "$BAK_FILE" "$DB:/var/opt/mssql/backup/restore.bak"
docker exec -u root "$DB" chown mssql /var/opt/mssql/backup/restore.bak

sqlcmd_db "$DB" "RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/restore.bak'"
sqlcmd_db "$DB" "IF DB_ID('ArdhDb') IS NOT NULL ALTER DATABASE ArdhDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE ArdhDb FROM DISK = N'/var/opt/mssql/backup/restore.bak' WITH REPLACE;
ALTER DATABASE ArdhDb SET MULTI_USER;"
docker exec "$DB" rm -f /var/opt/mssql/backup/restore.bak

echo "Starting api..."
docker start "$API" >/dev/null
echo "Restore complete. Watch the api start (pending migrations apply now): docker logs -f $API"
