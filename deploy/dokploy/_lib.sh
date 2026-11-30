#!/bin/bash
# Shared helpers for the deploy/ scripts. Sourced, not run directly.
#
# Dokploy runs the stack under its own compose project name (the service's
# "App Name"), so containers are named e.g. ardh-backend-abc123-db-1. These
# helpers find the db/api containers by their compose labels instead of names.
#
# Set ARDH_PROJECT=<compose project> if more than one ARDH stack runs on the server.

die() { echo "ERROR: $*" >&2; exit 1; }

# Prints the compose project that owns the ARDH SQL Server container.
ardh_project() {
  if [ -n "${ARDH_PROJECT:-}" ]; then
    echo "$ARDH_PROJECT"
    return
  fi
  local projects
  projects=$(docker ps -a --filter "label=com.docker.compose.service=db" \
    --format '{{.Image}} {{.Label "com.docker.compose.project"}}' \
    | awk '$1 ~ /^mcr\.microsoft\.com\/mssql\// {print $2}' | sort -u)
  local count
  count=$(printf '%s\n' "$projects" | grep -c . || true)
  [ "$count" -eq 1 ] || die "Expected exactly one ARDH stack, found $count: ${projects:-none}. Set ARDH_PROJECT=<compose project>."
  echo "$projects"
}

# Prints the container ID of a service (db or api) in the ARDH stack.
ardh_container() {
  local service=$1 project ids count
  project=$(ardh_project)
  ids=$(docker ps -aq --filter "label=com.docker.compose.project=$project" \
    --filter "label=com.docker.compose.service=$service")
  count=$(printf '%s\n' "$ids" | grep -c . || true)
  [ "$count" -eq 1 ] || die "Expected one '$service' container in project '$project', found $count."
  echo "$ids"
}

is_running() {
  [ "$(docker inspect -f '{{.State.Running}}' "$1")" = "true" ]
}

# Runs sqlcmd as sa inside the db container.
sqlcmd_db() {
  local db=$1 query=$2
  docker exec "$db" bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -Q "$0"' "$query"
}

FILE_DIRS=(image document bulk-upload)

# Prints "<dir>: <file count>" for each upload folder inside the api container.
count_container_files() {
  local api=$1 d
  for d in "${FILE_DIRS[@]}"; do
    printf '%s: ' "$d"
    docker exec "$api" sh -c "find /app/$d -type f 2>/dev/null | wc -l"
  done
}
