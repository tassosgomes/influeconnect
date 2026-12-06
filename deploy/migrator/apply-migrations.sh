#!/bin/sh
set -eu

: "${PGHOST:?PGHOST must be set}"
: "${PGPORT:=5432}"
: "${PGDATABASE:?PGDATABASE must be set}"
: "${PGUSER:?PGUSER must be set}"
: "${PGPASSWORD:?PGPASSWORD must be set}"

export PGHOST PGPORT PGDATABASE PGUSER PGPASSWORD

echo "Applying idempotent EF Core migrations to ${PGHOST}:${PGPORT}/${PGDATABASE}..."

found=0
for sql_file in /migrations/*.sql; do
  if [ ! -f "$sql_file" ]; then
    continue
  fi
  found=1
  echo "-> Applying $(basename "$sql_file")..."
  psql --no-psqlrc -v ON_ERROR_STOP=1 --file "$sql_file" >/dev/null
done

if [ "$found" -eq 0 ]; then
  echo "ERROR: no migration SQL scripts found in /migrations." >&2
  exit 1
fi

echo "ok: all module migrations applied successfully."
