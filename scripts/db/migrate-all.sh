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
  echo "Applying migrations for ${module}DbContext..."
  dotnet tool run dotnet-ef database update \
    --project "src/Modules/${module}/InflueConnect.${module}.Infra.Data" \
    --startup-project "src/InflueConnect.Api" \
    --context "${module}DbContext"
done

echo "ok: all 9 module schemas migrated."
