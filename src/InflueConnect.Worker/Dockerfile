# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Build.targets Directory.Packages.props BannedSymbols.txt .editorconfig nuget.config InflueConnect.slnx ./
COPY src/ src/

RUN dotnet restore src/InflueConnect.Worker/InflueConnect.Worker.csproj
RUN dotnet publish src/InflueConnect.Worker/InflueConnect.Worker.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8081

COPY --from=build /app/publish ./

USER app
EXPOSE 8081

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -fsS http://127.0.0.1:8081/health/live || exit 1

ENTRYPOINT ["dotnet", "InflueConnect.Worker.dll"]
