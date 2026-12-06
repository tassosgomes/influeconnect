#!/usr/bin/env bash
# Shared S3-compatible helper (Cloudflare R2 / MinIO) for backup and restore scripts.
# Supports native AWS CLI v2 if installed, or falls back to containerized amazon/aws-cli.

AWS_CLI_IMAGE="${AWS_CLI_IMAGE:-amazon/aws-cli:2.22.35}"
BACKUP_S3_RUNNER="${BACKUP_S3_RUNNER:-auto}"
BACKUP_S3_DOCKER_NETWORK="${BACKUP_S3_DOCKER_NETWORK:-}"

run_s3_cli() {
  local work_dir="$1"
  shift

  local runner="$BACKUP_S3_RUNNER"
  if [[ "$runner" == "auto" ]]; then
    if command -v aws >/dev/null 2>&1; then
      runner="native"
    else
      runner="docker"
    fi
  fi

  case "$runner" in
    native)
      (
        cd "$work_dir"
        AWS_ACCESS_KEY_ID="$R2_ACCESS_KEY_ID" \
        AWS_SECRET_ACCESS_KEY="$R2_SECRET_ACCESS_KEY" \
        AWS_DEFAULT_REGION="${R2_REGION:-auto}" \
        AWS_EC2_METADATA_DISABLED=true \
        AWS_REQUEST_CHECKSUM_CALCULATION=when_required \
        AWS_RESPONSE_CHECKSUM_VALIDATION=when_required \
        aws --endpoint-url "$R2_ENDPOINT" "$@"
      )
      ;;
    docker)
      local docker_args=(
        run --rm
        --user "$(id -u):$(id -g)"
        -e "AWS_ACCESS_KEY_ID=${R2_ACCESS_KEY_ID}"
        -e "AWS_SECRET_ACCESS_KEY=${R2_SECRET_ACCESS_KEY}"
        -e "AWS_DEFAULT_REGION=${R2_REGION:-auto}"
        -e "AWS_EC2_METADATA_DISABLED=true"
        -e "AWS_REQUEST_CHECKSUM_CALCULATION=when_required"
        -e "AWS_RESPONSE_CHECKSUM_VALIDATION=when_required"
        -v "${work_dir}:/work"
        -w /work
      )
      if [[ -n "$BACKUP_S3_DOCKER_NETWORK" ]]; then
        docker_args+=(--network "$BACKUP_S3_DOCKER_NETWORK")
      fi
      docker "${docker_args[@]}" "$AWS_CLI_IMAGE" --endpoint-url "$R2_ENDPOINT" "$@"
      ;;
    *)
      echo "ERROR: Invalid BACKUP_S3_RUNNER='${runner}' (expected auto, native, or docker)." >&2
      return 1
      ;;
  esac
}
