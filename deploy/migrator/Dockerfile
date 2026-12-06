# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Build.targets Directory.Packages.props BannedSymbols.txt .editorconfig nuget.config InflueConnect.slnx ./
COPY .config/ .config/
COPY src/ src/

RUN dotnet tool restore
RUN dotnet restore src/InflueConnect.Api/InflueConnect.Api.csproj
RUN dotnet build src/InflueConnect.Api/InflueConnect.Api.csproj \
    -c Release \
    --no-restore

RUN set -eu; \
    mkdir -p /migrations; \
    idx=1; \
    for module in Accounts Creators Verification Discovery Connections Engagements Billing Reputation Escrow; do \
      prefix=$(printf "%02d" "$idx"); \
      echo "Generating idempotent SQL migration script for ${module}DbContext..."; \
      dotnet tool run dotnet-ef migrations script \
        --idempotent \
        --no-build \
        --configuration Release \
        --project "src/Modules/${module}/InflueConnect.${module}.Infra.Data" \
        --startup-project "src/InflueConnect.Api" \
        --context "${module}DbContext" \
        --output "/migrations/${prefix}_${module}.sql"; \
      idx=$((idx + 1)); \
    done

FROM postgres:18-alpine AS runtime
WORKDIR /migrations

COPY --from=build /migrations/ /migrations/
COPY deploy/migrator/apply-migrations.sh /usr/local/bin/apply-migrations.sh
RUN chmod 0755 /usr/local/bin/apply-migrations.sh

USER postgres

ENTRYPOINT ["/usr/local/bin/apply-migrations.sh"]
