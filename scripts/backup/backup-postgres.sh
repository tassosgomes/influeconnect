#!/usr/bin/env bash
set -euo pipefail

# Encrypted PostgreSQL backup (pg_dump custom format + GPG asymmetric public key) to R2/S3.
# Security invariant: ONLY the GPG public key exists on the server; private key NEVER resides here.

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
: "${BACKUP_PUBLIC_KEY_FILE:?BACKUP_PUBLIC_KEY_FILE must be set}"

R2_REGION="${R2_REGION:-auto}"
BACKUP_PREFIX="${BACKUP_PREFIX:-${DEPLOY_ENV}/postgres}"
BACKUP_RETENTION_DAYS="${BACKUP_RETENTION_DAYS:-30}"
BACKUP_PRUNE_ENABLED="${BACKUP_PRUNE_ENABLED:-true}"

if [[ ! "$DEPLOY_ENV" =~ ^[a-z0-9-]+$ ]]; then
  echo "ERROR: DEPLOY_ENV contains invalid characters." >&2
  exit 1
fi

if [[ ! "$BACKUP_RETENTION_DAYS" =~ ^[0-9]+$ ]] || [[ "$BACKUP_RETENTION_DAYS" -lt 1 ]]; then
  echo "ERROR: BACKUP_RETENTION_DAYS must be a positive integer." >&2
  exit 1
fi

if [[ ! -f "$BACKUP_PUBLIC_KEY_FILE" ]]; then
  echo "ERROR: GPG public key file not found at '${BACKUP_PUBLIC_KEY_FILE}'." >&2
  exit 1
fi

for bin in docker gpg sha256sum date; do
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

echo "[1/5] Importing GPG public key into ephemeral keyring..."
gpg --batch --yes --quiet --homedir "$GNUPG_DIR" --import "$BACKUP_PUBLIC_KEY_FILE"

SECRET_KEYS="$(gpg --batch --homedir "$GNUPG_DIR" --list-secret-keys --with-colons)"
if grep -q '^sec:' <<< "$SECRET_KEYS"; then
  echo "ERROR: Secret key detected in BACKUP_PUBLIC_KEY_FILE! Private keys must NEVER be stored on the server." >&2
  exit 1
fi

KEY_FPR="$(gpg --batch --homedir "$GNUPG_DIR" --list-keys --with-colons | awk -F: '$1 == "fpr" { print $10; exit }')"
if [[ -z "$KEY_FPR" ]]; then
  echo "ERROR: Could not extract GPG public key fingerprint from '${BACKUP_PUBLIC_KEY_FILE}'." >&2
  exit 1
fi

TIMESTAMP="$(date -u +%Y%m%dT%H%M%SZ)"
BASE_NAME="influeconnect_${DEPLOY_ENV}_${TIMESTAMP}"
DUMP_FILE="${BASE_NAME}.dump"
ENC_FILE="${DUMP_FILE}.gpg"
SHA_FILE="${ENC_FILE}.sha256"

echo "[2/5] Running pg_dump from container '${POSTGRES_CONTAINER}' (database: ${POSTGRES_DB})..."
docker exec \
  -e "PGPASSWORD=${POSTGRES_PASSWORD}" \
  "$POSTGRES_CONTAINER" \
  pg_dump \
    --format=custom \
    --no-owner \
    --no-acl \
    --compress=6 \
    -U "$POSTGRES_USER" \
    -d "$POSTGRES_DB" \
  > "${WORK_DIR}/${DUMP_FILE}"

if [[ ! -s "${WORK_DIR}/${DUMP_FILE}" ]]; then
  echo "ERROR: pg_dump produced an empty archive." >&2
  exit 1
fi

echo "[3/5] Encrypting dump with GPG public key (AES-256)..."
gpg --batch --yes --quiet \
  --homedir "$GNUPG_DIR" \
  --trust-model always \
  --cipher-algo AES256 \
  --encrypt \
  --recipient "$KEY_FPR" \
  --output "${WORK_DIR}/${ENC_FILE}" \
  "${WORK_DIR}/${DUMP_FILE}"

rm -f "${WORK_DIR}/${DUMP_FILE}"

(
  cd "$WORK_DIR"
  sha256sum "$ENC_FILE" > "$SHA_FILE"
)

ENC_SIZE="$(wc -c < "${WORK_DIR}/${ENC_FILE}")"
ENC_SHA256="$(awk '{ print $1 }' "${WORK_DIR}/${SHA_FILE}")"
S3_ENC_URI="s3://${R2_BUCKET_BACKUPS}/${BACKUP_PREFIX}/${ENC_FILE}"
S3_SHA_URI="s3://${R2_BUCKET_BACKUPS}/${BACKUP_PREFIX}/${SHA_FILE}"

echo "[4/5] Uploading encrypted backup and checksum to ${S3_ENC_URI}..."
run_s3_cli "$WORK_DIR" s3 cp "$ENC_FILE" "$S3_ENC_URI" --only-show-errors
run_s3_cli "$WORK_DIR" s3 cp "$SHA_FILE" "$S3_SHA_URI" --only-show-errors

PRUNED_COUNT=0
if [[ "$BACKUP_PRUNE_ENABLED" == "true" ]]; then
  echo "[5/5] Applying retention policy (${BACKUP_RETENTION_DAYS} days)..."
  CUTOFF_TS="$(date -u -d "-${BACKUP_RETENTION_DAYS} days" +%Y%m%dT%H%M%SZ)"
  LIST_OUTPUT="$(run_s3_cli "$WORK_DIR" s3 ls "s3://${R2_BUCKET_BACKUPS}/${BACKUP_PREFIX}/" || true)"

  while IFS= read -r line; do
    [[ -z "$line" ]] && continue
    obj_name="$(awk '{ print $4 }' <<< "$line")"
    [[ -z "$obj_name" ]] && continue

    if [[ "$obj_name" =~ ^influeconnect_${DEPLOY_ENV}_([0-9]{8}T[0-9]{6}Z)\.dump\.gpg(\.sha256)?$ ]]; then
      obj_ts="${BASH_REMATCH[1]}"
      if [[ "$obj_ts" < "$CUTOFF_TS" ]] && [[ "$obj_name" != "$ENC_FILE" ]] && [[ "$obj_name" != "$SHA_FILE" ]]; then
        run_s3_cli "$WORK_DIR" s3 rm "s3://${R2_BUCKET_BACKUPS}/${BACKUP_PREFIX}/${obj_name}" --only-show-errors
        PRUNED_COUNT=$((PRUNED_COUNT + 1))
      fi
    fi
  done <<< "$LIST_OUTPUT"
else
  echo "[5/5] Script-side retention pruning disabled (delegated to bucket Lifecycle Rules)."
fi

echo "ok: backup uploaded env=${DEPLOY_ENV} key=${BACKUP_PREFIX}/${ENC_FILE} bytes=${ENC_SIZE} sha256=${ENC_SHA256} pruned=${PRUNED_COUNT}"
