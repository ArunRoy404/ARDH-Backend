#!/bin/bash
# TEST SERVER ONLY. Fills an EMPTY ArdhDb with dummy data (deploy/dokploy/test-seed.sql):
# logins for each role, Settings, 2 buildings, owners, 10 flats, tenants (one moved out),
# vendors, equipment, AMC contracts, maintenance, and about six months of income and expenses.
# Records with attachments point at dummy PDFs (document/seed-*.pdf), which this script creates.
# Every other email address is @example.com.
#
# Refuses to run if the database already has any user (so it never touches real data)
# or if the api serves the production API host. Run test-wipe.sh first to empty a test stack.
#
# Usage: ./deploy/dokploy/test-seed.sh <password> [delete-password]
#   Admin login: admin@techreion.com (override with ARDH_ADMIN_EMAIL=...).
#   manager@example.com, accounts@example.com and viewer@example.com get the same <password>.
#   delete-password = the password asked for on deletes (defaults to <password>).
set -euo pipefail
source "$(dirname "$0")/_lib.sh"

PROD_HOST="api.ardh.co.in"
SEED_SQL="$(dirname "$0")/test-seed.sql"

EMAIL=${ARDH_ADMIN_EMAIL:-admin@techreion.com}
PASSWORD=${1:-}
PANEL_PASSWORD=${2:-$PASSWORD}
[ -n "$PASSWORD" ] || die "Usage: $0 <password> [delete-password]"
case "$EMAIL$PASSWORD$PANEL_PASSWORD" in *"'"*|*'"'*) die "Quotes are not allowed in the email or passwords.";; esac
[ -f "$SEED_SQL" ] || die "Missing $SEED_SQL"

DB=$(ardh_container db)
API=$(ardh_container api)
is_running "$DB" || die "db container is not running."

BASE_URL=$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' "$API" | sed -n 's/^BaseURL=//p')
HOST=${BASE_URL#*://}
HOST=${HOST%%/*}
[ -n "$HOST" ] || die "Could not read BaseURL from the api container. Refusing to seed."
[ "$HOST" != "$PROD_HOST" ] || die "This api serves $PROD_HOST (production). Refusing to seed."
DOC_BASE="${BASE_URL%/}/document/"

USERS=$(docker exec "$DB" bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -d ArdhDb -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM users"' | tr -d '[:space:]')
[ "$USERS" = "0" ] || die "Database already has $USERS user(s). Run test-wipe.sh first; this script only seeds an empty test database."

# bcrypt hashes (same algorithm as the app's BCrypt.Net), made with a throwaway container.
bcrypt() { docker run --rm httpd:2.4-alpine htpasswd -nbBC 11 "" "$1" | tr -d ':\n'; }
HASH=$(bcrypt "$PASSWORD")
PANEL_HASH=$(bcrypt "$PANEL_PASSWORD")

docker cp "$SEED_SQL" "$DB:/tmp/test-seed.sql"
docker exec "$DB" bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -I -d ArdhDb \
  -v ADMIN_EMAIL="$1" -v USER_HASH="$2" -v PANEL_HASH="$3" -v DOC_BASE="$4" -i /tmp/test-seed.sql' _ "$EMAIL" "$HASH" "$PANEL_HASH" "$DOC_BASE"
docker exec -u root "$DB" rm -f /tmp/test-seed.sql

# One-page PDF that names the file it stands in for. Plain ASCII, so ${#s} is the byte count.
make_pdf() {
  local label=$1 nl=$'\n' text out off1 off2 off3 off4 off5 xref
  text="BT /F1 20 Tf 72 720 Td (ARDH - dummy test document) Tj /F1 12 Tf 0 -32 Td ($label) Tj 0 -20 Td (Created by test-seed.sh for the test server. Not a real document.) Tj ET"
  out="%PDF-1.4${nl}"
  off1=${#out}; out+="1 0 obj${nl}<< /Type /Catalog /Pages 2 0 R >>${nl}endobj${nl}"
  off2=${#out}; out+="2 0 obj${nl}<< /Type /Pages /Kids [3 0 R] /Count 1 >>${nl}endobj${nl}"
  off3=${#out}; out+="3 0 obj${nl}<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>${nl}endobj${nl}"
  off4=${#out}; out+="4 0 obj${nl}<< /Length ${#text} >>${nl}stream${nl}${text}${nl}endstream${nl}endobj${nl}"
  off5=${#out}; out+="5 0 obj${nl}<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>${nl}endobj${nl}"
  xref=${#out}
  out+="xref${nl}0 6${nl}0000000000 65535 f ${nl}"
  for off in $off1 $off2 $off3 $off4 $off5; do out+="$(printf '%010d' "$off") 00000 n ${nl}"; done
  out+="trailer${nl}<< /Size 6 /Root 1 0 R >>${nl}startxref${nl}${xref}${nl}%%EOF${nl}"
  printf '%s' "$out"
}

URLS=$(docker exec "$DB" bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -d ArdhDb -h -1 -W -Q "SET NOCOUNT ON;
SELECT u FROM (
  SELECT id_proof_attachment_url AS u FROM tenants UNION SELECT attachment_url FROM income_records
  UNION SELECT attachment_url FROM expense_records UNION SELECT receipt_attachment_url FROM maintenance_requests
  UNION SELECT attachment_url FROM equipment UNION SELECT document_link FROM amc_contracts) x
WHERE u LIKE N'"'"'$0seed-%'"'"'"' "$DOC_BASE")
PDF_DIR=$(mktemp -d)
trap 'rm -rf "$PDF_DIR"' EXIT
COUNT=0
while read -r URL; do
  [ -n "$URL" ] || continue
  NAME=${URL##*/}
  case "$NAME" in seed-*.pdf) ;; *) die "Unexpected attachment name: $NAME";; esac
  LC_ALL=C make_pdf "${NAME%.pdf}" > "$PDF_DIR/$NAME"
  COUNT=$((COUNT + 1))
done <<< "$URLS"
docker cp "$PDF_DIR/." "$API:/app/document/"
echo "Created $COUNT dummy PDFs in document/."

# Restart so startup fills in each user's default permissions.
docker restart "$API" >/dev/null
echo "Seeded project $(ardh_project). The api is restarting; log in as $EMAIL once /healthz is Healthy."
echo "Other logins (same password): manager@example.com, accounts@example.com, viewer@example.com"
