#!/usr/bin/env bash
set -euo pipefail

# Deploys a pre-built SHA release from GHCR to a target environment (homolog or prod) on the VPS.
# All parameters are supplied via environment variables (no secrets in arguments or logs).

: "${DEPLOY_ENV:?DEPLOY_ENV must be set (homolog or prod)}"
: "${IMAGE_TAG:?IMAGE_TAG must be set (40-char commit SHA)}"
: "${GHCR_OWNER:?GHCR_OWNER must be set}"
: "${VPS_HOST:?VPS_HOST must be set}"
: "${VPS_USER:?VPS_USER must be set}"
: "${VPS_SSH_PRIVATE_KEY:?VPS_SSH_PRIVATE_KEY must be set}"
: "${VPS_SSH_KNOWN_HOSTS:?VPS_SSH_KNOWN_HOSTS must be set}"
: "${GHCR_PULL_USERNAME:?GHCR_PULL_USERNAME must be set}"
: "${GHCR_PULL_TOKEN:?GHCR_PULL_TOKEN must be set}"

VPS_PORT="${VPS_PORT:-22}"
VPS_BASE_DIR="${VPS_BASE_DIR:-/opt/influeconnect}"
COMPOSE_LOCAL_FILE="${COMPOSE_LOCAL_FILE:-deploy/docker-compose.deploy.yml}"

case "$DEPLOY_ENV" in
  homolog|prod) ;;
  *)
    echo "ERROR: DEPLOY_ENV must be 'homolog' or 'prod' (got: '${DEPLOY_ENV}')." >&2
    exit 1
    ;;
esac

if [[ ! "$IMAGE_TAG" =~ ^[0-9a-f]{40}$ ]]; then
  echo "ERROR: IMAGE_TAG must be a 40-character lowercase hex commit SHA." >&2
  exit 1
fi

GHCR_OWNER_LOWER="$(printf '%s' "$GHCR_OWNER" | tr '[:upper:]' '[:lower:]')"
if [[ ! "$GHCR_OWNER_LOWER" =~ ^[a-z0-9][a-z0-9-]*$ ]]; then
  echo "ERROR: GHCR_OWNER contains invalid characters." >&2
  exit 1
fi

if [[ ! "$VPS_PORT" =~ ^[0-9]+$ ]]; then
  echo "ERROR: VPS_PORT must be numeric." >&2
  exit 1
fi

if [[ ! -f "$COMPOSE_LOCAL_FILE" ]]; then
  echo "ERROR: Compose file not found at '${COMPOSE_LOCAL_FILE}'." >&2
  exit 1
fi

TMP_DIR="$(mktemp -d)"
cleanup() {
  rm -rf "$TMP_DIR"
}
trap cleanup EXIT

SSH_KEY_FILE="${TMP_DIR}/id_deploy"
KNOWN_HOSTS_FILE="${TMP_DIR}/known_hosts"

umask 077
printf '%s\n' "$VPS_SSH_PRIVATE_KEY" > "$SSH_KEY_FILE"
printf '%s\n' "$VPS_SSH_KNOWN_HOSTS" > "$KNOWN_HOSTS_FILE"
chmod 600 "$SSH_KEY_FILE" "$KNOWN_HOSTS_FILE"

SSH_OPTS=(
  -i "$SSH_KEY_FILE"
  -p "$VPS_PORT"
  -o BatchMode=yes
  -o StrictHostKeyChecking=yes
  -o UserKnownHostsFile="$KNOWN_HOSTS_FILE"
  -o ConnectTimeout=15
  -o ServerAliveInterval=15
  -o ServerAliveCountMax=4
)

SCP_OPTS=(
  -i "$SSH_KEY_FILE"
  -P "$VPS_PORT"
  -o BatchMode=yes
  -o StrictHostKeyChecking=yes
  -o UserKnownHostsFile="$KNOWN_HOSTS_FILE"
  -o ConnectTimeout=15
)

REMOTE_ENV_DIR="${VPS_BASE_DIR}/${DEPLOY_ENV}"
REMOTE_TARGET="${VPS_USER}@${VPS_HOST}"

echo "Syncing deploy compose file to ${REMOTE_ENV_DIR}..."
ssh "${SSH_OPTS[@]}" "$REMOTE_TARGET" mkdir -p -- "$REMOTE_ENV_DIR"
scp "${SCP_OPTS[@]}" "$COMPOSE_LOCAL_FILE" "${REMOTE_TARGET}:${REMOTE_ENV_DIR}/docker-compose.deploy.yml"

echo "Authenticating VPS Docker client with GHCR..."
printf '%s' "$GHCR_PULL_TOKEN" | ssh "${SSH_OPTS[@]}" "$REMOTE_TARGET" \
  docker login ghcr.io -u "$GHCR_PULL_USERNAME" --password-stdin

echo "Executing remote deploy for environment '${DEPLOY_ENV}' (SHA: ${IMAGE_TAG})..."
ssh "${SSH_OPTS[@]}" "$REMOTE_TARGET" \
  bash -s -- "$DEPLOY_ENV" "$IMAGE_TAG" "$GHCR_OWNER_LOWER" "$REMOTE_ENV_DIR" <<'REMOTE_EOF'
set -euo pipefail

DEPLOY_ENV="$1"
IMAGE_TAG="$2"
GHCR_OWNER="$3"
REMOTE_ENV_DIR="$4"

cd "$REMOTE_ENV_DIR"

if [[ ! -f .env ]]; then
  echo "ERROR: Missing ${REMOTE_ENV_DIR}/.env on VPS." >&2
  exit 1
fi

cleanup_remote() {
  docker logout ghcr.io >/dev/null 2>&1 || true
}
trap cleanup_remote EXIT

export IMAGE_TAG GHCR_OWNER

# This script is fed to `bash -s` through stdin. Without </dev/null, `compose run`/`compose exec`
# consume the remaining lines and the deploy ends early with exit code 0.
compose() {
  docker compose --env-file .env -f docker-compose.deploy.yml "$@" </dev/null
}

# The runner only accepts the release if this marker is rewritten by the last step.
rm -f .deployed-sha

echo "[1/5] Pulling images for SHA ${IMAGE_TAG}..."
compose --profile migrate pull migrator api worker web

echo "[2/5] Ensuring Postgres is running and healthy..."
compose up -d --wait postgres

echo "[3/5] Applying EF Core idempotent migrations..."
compose --profile migrate run --rm -T migrator

echo "[4/5] Persisting IMAGE_TAG in .env and starting api, worker and web..."
TMP_ENV="$(mktemp "${REMOTE_ENV_DIR}/.env.tmp.XXXXXX")"
chmod 600 "$TMP_ENV"
if grep -q '^IMAGE_TAG=' .env; then
  sed "s|^IMAGE_TAG=.*|IMAGE_TAG=${IMAGE_TAG}|" .env > "$TMP_ENV"
else
  cat .env > "$TMP_ENV"
  printf '\nIMAGE_TAG=%s\n' "$IMAGE_TAG" >> "$TMP_ENV"
fi
mv "$TMP_ENV" .env

compose up -d --wait --remove-orphans api worker web

echo "[5/5] Verifying readiness probes (/health/ready)..."
check_ready() {
  local service="$1"
  local cmd="$2"
  local attempt
  for attempt in $(seq 1 20); do
    if compose exec -T "$service" sh -c "$cmd" >/dev/null 2>&1; then
      echo "  ok: ${service} ready"
      return 0
    fi
    sleep 3
  done
  echo "ERROR: ${service} failed readiness check after 60s." >&2
  compose logs --tail=50 "$service" >&2 || true
  return 1
}

check_ready api "curl -fsS http://127.0.0.1:8080/health/ready"
check_ready worker "curl -fsS http://127.0.0.1:8081/health/ready"
check_ready web "wget -qO- http://127.0.0.1:3000/api/health/ready"

printf '%s\n' "$IMAGE_TAG" > .deployed-sha
echo "Deploy finished cleanly for ${DEPLOY_ENV} (${IMAGE_TAG})."
REMOTE_EOF

DEPLOYED_SHA="$(ssh "${SSH_OPTS[@]}" "$REMOTE_TARGET" cat -- "${REMOTE_ENV_DIR}/.deployed-sha" 2>/dev/null || true)"
if [[ "$DEPLOYED_SHA" != "$IMAGE_TAG" ]]; then
  echo "ERROR: remote deploy did not reach the final step (expected ${IMAGE_TAG}, got '${DEPLOYED_SHA:-none}')." >&2
  exit 1
fi
echo "Confirmed ${DEPLOY_ENV} is running ${IMAGE_TAG}."
