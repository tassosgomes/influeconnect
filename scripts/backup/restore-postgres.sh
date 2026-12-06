#!/usr/bin/env bash
set -euo pipefail

# Restores an encrypted PostgreSQL backup from R2/S3 into a target Postgres container.
# Supply BACKUP_PRIVATE_KEY_FILE ONLY during the recovery session and wipe it afterward.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=scripts/backup/s3-helper.sh
source "${SCRIPT_DIR}/s3-helper.sh"

: "${DEPLOY_ENV:?DEPLOY_ENV must be set (e.g. homolog or prod)}"
: "${POSTGRES_CONTAINER:?POSTGRES_CONTAINER must be set}"
: "${POSTGRES_DB:?POSTGRES_DB must be set}"
: "${POSTGRES_USER:?POSTGRES_USER must be set}"
: "${POSTGRES_PASSWORD:?POSTGRES_PASSWORD must be set}"
: "${R2_ENDPOINT:?R2_ENDPOINT must be set}"
: "${R2_ACCESS_KEY_ID:?R2_ACCESS_KEY_ID must be set}"
: "${R2_SECRET_ACCESS_KEY:?R2_SECRET_ACCESS_KEY must be set}"
: "${R2_BUCKET_BACKUPS:?R2_BUCKET_BACKUPS must be set}"
: "${BACKUP_PRIVATE_KEY_FILE:?BACKUP_PRIVATE_KEY_FILE must be set}"

R2_REGION="${R2_REGION:-auto}"
BACKUP_PREFIX="${BACKUP_PREFIX:-${DEPLOY_ENV}/postgres}"
BACKUP_OBJECT_KEY="${BACKUP_OBJECT_KEY:-latest}"
BACKUP_PRIVATE_KEY_PASSPHRASE_FILE="${BACKUP_PRIVATE_KEY_PASSPHRASE_FILE:-}"
RESTORE_CONFIRM="${RESTORE_CONFIRM:-NO}"

if [[ ! -f "$BACKUP_PRIVATE_KEY_FILE" ]]; then
  echo "ERROR: GPG private key file not found at '${BACKUP_PRIVATE_KEY_FILE}'." >&2
  exit 1
fi

if [[ -n "$BACKUP_PRIVATE_KEY_PASSPHRASE_FILE" ]] && [[ ! -f "$BACKUP_PRIVATE_KEY_PASSPHRASE_FILE" ]]; then
  echo "ERROR: GPG passphrase file not found at '${BACKUP_PRIVATE_KEY_PASSPHRASE_FILE}'." >&2
  exit 1
fi

for bin in docker gpg sha256sum; do
  if ! command -v "$bin" >/dev/null 2>&1; then
    echo "ERROR: Required command '${bin}' not found." >&2
    exit 1
  fi
done

umask 077
TMP_DIR="$(mktemp -d)"
WORK_DIR="${TMP_DIR}/work"
GNUPG_DIR="${TMP_DIR}/gnupg"
mkdir -p "$WORK_DIR" "$GNUPG_DIR"
chmod 700 "$TMP_DIR" "$WORK_DIR" "$GNUPG_DIR"

cleanup() {
  rm -rf "$TMP_DIR"
}
trap cleanup EXIT

if [[ "$BACKUP_OBJECT_KEY" == "latest" ]]; then
  echo "[1/6] Resolving latest encrypted backup under s3://${R2_BUCKET_BACKUPS}/${BACKUP_PREFIX}/..."
  LATEST_OBJ="$(
    run_s3_cli "$WORK_DIR" s3 ls "s3://${R2_BUCKET_BACKUPS}/${BACKUP_PREFIX}/" \
      | awk '{ print $4 }' \
      | grep -E '\.dump\.gpg$' \
      | sort \
      | tail -n 1 || true
  )"
  if [[ -z "$LATEST_OBJ" ]]; then
    echo "ERROR: No encrypted backup (*.dump.gpg) found under s3://${R2_BUCKET_BACKUPS}/${BACKUP_PREFIX}/." >&2
    exit 1
  fi
  BACKUP_OBJECT_KEY="${BACKUP_PREFIX}/${LATEST_OBJ}"
else
  echo "[1/6] Using explicit backup object key: ${BACKUP_OBJECT_KEY}"
fi

ENC_FILE="$(basename "$BACKUP_OBJECT_KEY")"
SHA_FILE="${ENC_FILE}.sha256"
DUMP_FILE="restore.dump"

echo "[2/6] Downloading encrypted backup and checksum from s3://${R2_BUCKET_BACKUPS}/${BACKUP_OBJECT_KEY}..."
run_s3_cli "$WORK_DIR" s3 cp "s3://${R2_BUCKET_BACKUPS}/${BACKUP_OBJECT_KEY}" "$ENC_FILE" --only-show-errors

if run_s3_cli "$WORK_DIR" s3 cp "s3://${R2_BUCKET_BACKUPS}/${BACKUP_OBJECT_KEY}.sha256" "$SHA_FILE" --only-show-errors 2>/dev/null; then
  (
    cd "$WORK_DIR"
    sha256sum -c "$SHA_FILE" >/dev/null
  )
  echo "  ok: SHA-256 checksum verified."
else
  echo "  warning: sidecar .sha256 not found; proceeding to GPG integrity check."
fi

echo "[3/6] Importing GPG private key into ephemeral keyring and decrypting..."
GPG_COMMON=(--batch --yes --quiet --homedir "$GNUPG_DIR")
if [[ -n "$BACKUP_PRIVATE_KEY_PASSPHRASE_FILE" ]]; then
  GPG_COMMON+=(--pinentry-mode loopback --passphrase-file "$BACKUP_PRIVATE_KEY_PASSPHRASE_FILE")
fi

gpg "${GPG_COMMON[@]}" --import "$BACKUP_PRIVATE_KEY_FILE"
gpg "${GPG_COMMON[@]}" --decrypt --output "${WORK_DIR}/${DUMP_FILE}" "${WORK_DIR}/${ENC_FILE}"

echo "[4/6] Validating decrypted pg_dump archive structure..."
docker exec -i "$POSTGRES_CONTAINER" pg_restore --list < "${WORK_DIR}/${DUMP_FILE}" >/dev/null

echo "[5/6] Checking target database safety (${POSTGRES_CONTAINER}/${POSTGRES_DB})..."
EXISTING_TABLES="$(
  docker exec \
    -e "PGPASSWORD=${POSTGRES_PASSWORD}" \
    "$POSTGRES_CONTAINER" \
    psql --no-psqlrc -tAq -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
      -c "SELECT count(*) FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema');"
)"

if [[ "${EXISTING_TABLES:-0}" -gt 0 ]] && [[ "$RESTORE_CONFIRM" != "YES" ]]; then
  echo "ERROR: Target database '${POSTGRES_DB}' already contains ${EXISTING_TABLES} table(s). Set RESTORE_CONFIRM=YES to overwrite." >&2
  exit 1
fi

echo "[6/6] Restoring dump into ${POSTGRES_CONTAINER}/${POSTGRES_DB}..."
docker exec -i \
  -e "PGPASSWORD=${POSTGRES_PASSWORD}" \
  "$POSTGRES_CONTAINER" \
  pg_restore \
    --clean \
    --if-exists \
    --no-owner \
    --no-acl \
    --exit-on-error \
    -U "$POSTGRES_USER" \
    -d "$POSTGRES_DB" \
  < "${WORK_DIR}/${DUMP_FILE}"

echo "ok: restore completed key=${BACKUP_OBJECT_KEY} container=${POSTGRES_CONTAINER} database=${POSTGRES_DB}"
