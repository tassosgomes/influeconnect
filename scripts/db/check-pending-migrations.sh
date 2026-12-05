#!/usr/bin/env bash
set -euo pipefail

MODULES=(
  Accounts
  Creators
  Verification
  Discovery
  Connections
  Engagements
  Billing
  Reputation
  Escrow
)

for module in "${MODULES[@]}"; do
  echo "Checking pending migrations for ${module}DbContext..."
  dotnet tool run dotnet-ef migrations has-pending-model-changes \
    --project "src/Modules/${module}/InflueConnect.${module}.Infra.Data" \
    --startup-project "src/InflueConnect.Api" \
    --context "${module}DbContext" \
    --no-build
done

echo "ok: no pending model changes across all 9 module DbContexts."
