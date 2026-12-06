#!/usr/bin/env bash
set -euo pipefail

# End-to-end local verification of the encrypted backup -> retention -> restore cycle
# using disposable Postgres 18 containers and a local MinIO S3-compatible server.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=scripts/backup/s3-helper.sh
source "${SCRIPT_DIR}/s3-helper.sh"

POSTGRES_IMAGE="${POSTGRES_IMAGE:-postgres:18}"
MINIO_IMAGE="${MINIO_IMAGE:-ghcr.io/coollabsio/minio:RELEASE.2025-10-15T17-29-55Z}"

RUN_ID="ic-baktest-$$"
NET_NAME="${RUN_ID}-net"
PG_SRC="${RUN_ID}-pg-src"
PG_DST="${RUN_ID}-pg-dst"
MINIO_CTR="${RUN_ID}-minio"

export DEPLOY_ENV="test"
export POSTGRES_DB="influeconnect_test"
export POSTGRES_USER="influeconnect"
export POSTGRES_PASSWORD="test-only-password-not-a-secret"
export R2_ENDPOINT="http://${MINIO_CTR}:9000"
export R2_REGION="us-east-1"
export R2_ACCESS_KEY_ID="minioadmin"
export R2_SECRET_ACCESS_KEY="minioadmin123"
export R2_BUCKET_BACKUPS="influeconnect-backups-test"
export BACKUP_S3_RUNNER="docker"
export BACKUP_S3_DOCKER_NETWORK="$NET_NAME"

umask 077
TMP_DIR="$(mktemp -d)"
GNUPG_GEN="${TMP_DIR}/gnupg-gen"
WORK_DIR="${TMP_DIR}/work"
mkdir -p "$GNUPG_GEN" "$WORK_DIR"
chmod 700 "$TMP_DIR" "$GNUPG_GEN" "$WORK_DIR"

cleanup() {
  echo "Cleaning up disposable test containers and network..."
  docker rm -f "$PG_SRC" "$PG_DST" "$MINIO_CTR" >/dev/null 2>&1 || true
  docker network rm "$NET_NAME" >/dev/null 2>&1 || true
  rm -rf "$TMP_DIR"
}
trap cleanup EXIT

wait_pg() {
  local ctr="$1"
  for _ in $(seq 1 30); do
    if docker exec "$ctr" pg_isready -U "$POSTGRES_USER" -d "$POSTGRES_DB" >/dev/null 2>&1; then
      return 0
    fi
    sleep 1
  done
  echo "ERROR: Postgres container '${ctr}' did not become ready." >&2
  return 1
}

echo "=== 1. Generating ephemeral GPG keypair (test-only) ==="
cat > "${TMP_DIR}/gpg-batch" <<'EOF'
%no-protection
Key-Type: RSA
Key-Length: 2048
Name-Real: InflueConnect Backup Test
Name-Email: backup-test@influeconnect.invalid
Expire-Date: 1d
%commit
EOF

gpg --batch --quiet --homedir "$GNUPG_GEN" --generate-key "${TMP_DIR}/gpg-batch"
gpg --batch --quiet --homedir "$GNUPG_GEN" --armor --export backup-test@influeconnect.invalid > "${TMP_DIR}/pub.asc"
gpg --batch --quiet --homedir "$GNUPG_GEN" --armor --export-secret-keys backup-test@influeconnect.invalid > "${TMP_DIR}/sec.asc"

echo "=== 2. Starting isolated network, MinIO and disposable Postgres 18 containers ==="
docker network create "$NET_NAME" >/dev/null

docker run -d --name "$MINIO_CTR" --network "$NET_NAME" \
  -e "MINIO_ROOT_USER=${R2_ACCESS_KEY_ID}" \
  -e "MINIO_ROOT_PASSWORD=${R2_SECRET_ACCESS_KEY}" \
  "$MINIO_IMAGE" server /data >/dev/null

docker run -d --name "$PG_SRC" --network "$NET_NAME" \
  -e "POSTGRES_DB=${POSTGRES_DB}" \
  -e "POSTGRES_USER=${POSTGRES_USER}" \
  -e "POSTGRES_PASSWORD=${POSTGRES_PASSWORD}" \
  "$POSTGRES_IMAGE" >/dev/null

docker run -d --name "$PG_DST" --network "$NET_NAME" \
  -e "POSTGRES_DB=${POSTGRES_DB}" \
  -e "POSTGRES_USER=${POSTGRES_USER}" \
  -e "POSTGRES_PASSWORD=${POSTGRES_PASSWORD}" \
  "$POSTGRES_IMAGE" >/dev/null

wait_pg "$PG_SRC"
wait_pg "$PG_DST"

echo "Waiting for MinIO S3 endpoint..."
for _ in $(seq 1 30); do
  if run_s3_cli "$WORK_DIR" s3 mb "s3://${R2_BUCKET_BACKUPS}" >/dev/null 2>&1; then
    break
  fi
  sleep 1
done
run_s3_cli "$WORK_DIR" s3 ls "s3://${R2_BUCKET_BACKUPS}" >/dev/null

echo "=== 3. Seeding source Postgres with multi-schema test data ==="
docker exec -i -e "PGPASSWORD=${POSTGRES_PASSWORD}" "$PG_SRC" \
  psql --no-psqlrc -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" <<'SQL'
CREATE SCHEMA accounts;
CREATE SCHEMA creators;
CREATE SCHEMA billing;

CREATE TABLE accounts.outbox_messages (
  id uuid PRIMARY KEY,
  type varchar(200) NOT NULL,
  payload jsonb NOT NULL
);

CREATE TABLE creators.profiles (
  id uuid PRIMARY KEY,
  handle varchar(100) NOT NULL,
  followers integer NOT NULL
);

CREATE TABLE billing.ledger_entries (
  id uuid PRIMARY KEY,
  amount_cents integer NOT NULL,
  description text NOT NULL
);

INSERT INTO accounts.outbox_messages (id, type, payload) VALUES
  ('01950000-0000-7000-8000-000000000001', 'AccountRegistered.v1', '{"accountId":"acc-001"}'),
  ('01950000-0000-7000-8000-000000000002', 'ProfileVerified.v1', '{"creatorId":"creator-rio-001"}');

INSERT INTO creators.profiles (id, handle, followers) VALUES
  ('01950000-0000-7000-8000-000000000010', 'creator-rio-001', 12500),
  ('01950000-0000-7000-8000-000000000011', 'creator-sp-002', 48000);

INSERT INTO billing.ledger_entries (id, amount_cents, description) VALUES
  ('01950000-0000-7000-8000-000000000020', 2990, 'Passe mensal anunciante'),
  ('01950000-0000-7000-8000-000000000021', 999, 'Credito avulso contato');
SQL

echo "=== 4. Uploading synthetic expired backup to verify retention pruning ==="
printf 'expired dummy backup' > "${WORK_DIR}/influeconnect_test_20200101T000000Z.dump.gpg"
printf 'expired dummy sha' > "${WORK_DIR}/influeconnect_test_20200101T000000Z.dump.gpg.sha256"
run_s3_cli "$WORK_DIR" s3 cp "influeconnect_test_20200101T000000Z.dump.gpg" \
  "s3://${R2_BUCKET_BACKUPS}/test/postgres/influeconnect_test_20200101T000000Z.dump.gpg" --only-show-errors
run_s3_cli "$WORK_DIR" s3 cp "influeconnect_test_20200101T000000Z.dump.gpg.sha256" \
  "s3://${R2_BUCKET_BACKUPS}/test/postgres/influeconnect_test_20200101T000000Z.dump.gpg.sha256" --only-show-errors

echo "=== 5. Running backup-postgres.sh (public key ONLY) ==="
POSTGRES_CONTAINER="$PG_SRC" \
BACKUP_PUBLIC_KEY_FILE="${TMP_DIR}/pub.asc" \
BACKUP_RETENTION_DAYS=30 \
BACKUP_PRUNE_ENABLED=true \
  bash "${SCRIPT_DIR}/backup-postgres.sh"

echo "=== 6. Verifying encryption and retention in MinIO ==="
BUCKET_LIST="$(run_s3_cli "$WORK_DIR" s3 ls "s3://${R2_BUCKET_BACKUPS}/test/postgres/")"
echo "$BUCKET_LIST"

if grep -q '20200101T000000Z' <<< "$BUCKET_LIST"; then
  echo "ERROR: Retention failed to prune expired backup object." >&2
  exit 1
fi

UPLOADED_OBJ="$(awk '{ print $4 }' <<< "$BUCKET_LIST" | grep -E '\.dump\.gpg$' | tail -n 1)"
if [[ -z "$UPLOADED_OBJ" ]]; then
  echo "ERROR: Fresh encrypted backup not found in MinIO." >&2
  exit 1
fi

run_s3_cli "$WORK_DIR" s3 cp "s3://${R2_BUCKET_BACKUPS}/test/postgres/${UPLOADED_OBJ}" "downloaded.dump.gpg" --only-show-errors

if grep -q 'PGDMP' < <(head -c 5 "${WORK_DIR}/downloaded.dump.gpg" | tr -d '\0'); then
  echo "ERROR: Uploaded backup has plaintext PGDMP header (not encrypted!)." >&2
  exit 1
fi

if grep -a -q 'creator-rio-001' "${WORK_DIR}/downloaded.dump.gpg"; then
  echo "ERROR: Plaintext database content leaked in encrypted backup!" >&2
  exit 1
fi

if docker exec -i "$PG_DST" pg_restore --list < "${WORK_DIR}/downloaded.dump.gpg" >/dev/null 2>&1; then
  echo "ERROR: Encrypted backup should NOT be readable by pg_restore without decryption!" >&2
  exit 1
fi
echo "  ok: object is genuinely encrypted and expired backup was pruned."

echo "=== 7. Running restore-postgres.sh into fresh destination Postgres ==="
POSTGRES_CONTAINER="$PG_DST" \
BACKUP_PRIVATE_KEY_FILE="${TMP_DIR}/sec.asc" \
BACKUP_OBJECT_KEY="latest" \
  bash "${SCRIPT_DIR}/restore-postgres.sh"

echo "=== 8. Verifying restored schemas, tables and exact data parity ==="
QUERY="
SELECT 'accounts', count(*), string_agg(type, ',' ORDER BY id) FROM accounts.outbox_messages
UNION ALL
SELECT 'creators', count(*), string_agg(handle || ':' || followers, ',' ORDER BY id) FROM creators.profiles
UNION ALL
SELECT 'billing', count(*), string_agg(amount_cents::text, ',' ORDER BY id) FROM billing.ledger_entries
ORDER BY 1;
"

SRC_RESULT="$(docker exec -e "PGPASSWORD=${POSTGRES_PASSWORD}" "$PG_SRC" psql --no-psqlrc -tAq -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "$QUERY")"
DST_RESULT="$(docker exec -e "PGPASSWORD=${POSTGRES_PASSWORD}" "$PG_DST" psql --no-psqlrc -tAq -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "$QUERY")"

echo "Source snapshot:"
echo "$SRC_RESULT"
echo "Restored snapshot:"
echo "$DST_RESULT"

if [[ "$SRC_RESULT" != "$DST_RESULT" ]]; then
  echo "ERROR: Restored database contents do not match source!" >&2
  exit 1
fi
echo "  ok: restored data matches source 100%."

echo "=== 9. Verifying overwrite safety guard on non-empty database ==="
if POSTGRES_CONTAINER="$PG_DST" \
   BACKUP_PRIVATE_KEY_FILE="${TMP_DIR}/sec.asc" \
   BACKUP_OBJECT_KEY="latest" \
   bash "${SCRIPT_DIR}/restore-postgres.sh" >/dev/null 2>&1; then
  echo "ERROR: restore-postgres.sh overwrote non-empty database without RESTORE_CONFIRM=YES!" >&2
  exit 1
fi
echo "  ok: overwrite blocked without RESTORE_CONFIRM=YES."

POSTGRES_CONTAINER="$PG_DST" \
BACKUP_PRIVATE_KEY_FILE="${TMP_DIR}/sec.asc" \
BACKUP_OBJECT_KEY="latest" \
RESTORE_CONFIRM="YES" \
  bash "${SCRIPT_DIR}/restore-postgres.sh"

echo "=== PASS: Full backup -> encryption -> retention -> restore -> parity test succeeded! ==="
