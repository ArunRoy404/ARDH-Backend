#!/bin/bash
# Backs up the ARDH database (verified) and all uploaded files to the host.
# Run on the Dokploy server as root. Safe to run while the app is live.
#
# Usage: ./deploy/dokploy/backup.sh [backup-root]      (default: /root/ardh-backups)
# Result: <backup-root>/<STAMP>/ArdhDb-<STAMP>.bak
#         <backup-root>/<STAMP>/files/{image,document,bulk-upload}/
#         <backup-root>/<STAMP>/counts.txt
set -euo pipefail
source "$(dirname "$0")/_lib.sh"

BACKUP_ROOT=${1:-/root/ardh-backups}
STAMP=$(date +%Y-%m-%d-%H%M)
DEST="$BACKUP_ROOT/$STAMP"
DB=$(ardh_container db)
API=$(ardh_container api)
is_running "$DB" || die "db container is not running."
is_running "$API" || die "api container is not running."

mkdir -p "$DEST/files"
echo "Backing up to $DEST"

# --- Database ---
BAK="ArdhDb-$STAMP.bak"
docker exec "$DB" mkdir -p /var/opt/mssql/backup
sqlcmd_db "$DB" "BACKUP DATABASE ArdhDb TO DISK = N'/var/opt/mssql/backup/$BAK' WITH FORMAT, INIT, CHECKSUM"
sqlcmd_db "$DB" "RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/$BAK' WITH CHECKSUM"
docker cp "$DB:/var/opt/mssql/backup/$BAK" "$DEST/$BAK"
docker exec "$DB" rm -f "/var/opt/mssql/backup/$BAK"

# --- Uploaded files ---
for d in "${FILE_DIRS[@]}"; do
  docker cp "$API:/app/$d" "$DEST/files/$d"
done

# --- Verify file counts ---
{
  echo "container:"
  count_container_files "$API"
  echo "backup:"
  for d in "${FILE_DIRS[@]}"; do
    printf '%s: ' "$d"
    find "$DEST/files/$d" -type f | wc -l
  done
} | tee "$DEST/counts.txt"

for d in "${FILE_DIRS[@]}"; do
  in_container=$(docker exec "$API" sh -c "find /app/$d -type f | wc -l")
  in_backup=$(find "$DEST/files/$d" -type f | wc -l)
  [ "$in_container" -eq "$in_backup" ] || die "File count mismatch for $d: container $in_container, backup $in_backup."
done

ls -lh "$DEST"
echo "Backup complete and verified: $DEST"
