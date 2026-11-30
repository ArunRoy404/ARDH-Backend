#!/bin/bash
# TEST INSTANCES ONLY. Creates the first admin login (and a default Settings row)
# in an EMPTY database, so a fresh test deployment can be logged into.
# The app never seeds users itself (see README "No Seed Data").
#
# Refuses to run if the database already has any user, so it can never touch
# a restored/real database. Never use on production.
#
# Usage: ./deploy/dokploy/test-create-admin.sh <email> <password> [admin-panel-password]
#   admin-panel-password = the password asked for on deletes (defaults to <password>)
set -euo pipefail
source "$(dirname "$0")/_lib.sh"

EMAIL=${1:-}
PASSWORD=${2:-}
PANEL_PASSWORD=${3:-$PASSWORD}
[ -n "$EMAIL" ] && [ -n "$PASSWORD" ] || die "Usage: $0 <email> <password> [admin-panel-password]"
case "$EMAIL$PASSWORD$PANEL_PASSWORD" in *"'"*) die "Quotes (') are not allowed in the email or passwords.";; esac

DB=$(ardh_container db)
API=$(ardh_container api)
is_running "$DB" || die "db container is not running."

USERS=$(docker exec "$DB" bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -d ArdhDb -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM users"' | tr -d '[:space:]')
[ "$USERS" = "0" ] || die "Database already has $USERS user(s). This script only runs on an empty test database."

# bcrypt hashes (same algorithm as the app's BCrypt.Net), made with a throwaway container.
bcrypt() { docker run --rm httpd:2.4-alpine htpasswd -nbBC 11 "" "$1" | tr -d ':\n'; }
HASH=$(bcrypt "$PASSWORD")
PANEL_HASH=$(bcrypt "$PANEL_PASSWORD")

sqlcmd_db "$DB" "USE ArdhDb;
INSERT INTO users (Id, Name, Email, Phone, PasswordHash, Role, IsActive, IsDeleted, receive_email_notifications, CreatedAt, UpdatedAt)
VALUES (NEWID(), N'Test Admin', N'$EMAIL', N'0000000000', N'$HASH', N'admin', 1, 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM settings)
INSERT INTO settings (Id, CompanyName, CompanyEmail, Phone, Address, AdminPassword, Fav, Icon, UpdatedAt)
VALUES (NEWID(), N'ARDH (test)', N'$EMAIL', N'0000000000', N'Test address', N'$PANEL_HASH', N'', N'', SYSUTCDATETIME());"

# Restart so startup fills in the admin's default permissions.
docker restart "$API" >/dev/null
echo "Created admin $EMAIL on project $(ardh_project). The api is restarting; log in once /healthz is Healthy."
