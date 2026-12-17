# Modulith Quick Start

This guide runs the modular monolith demo as a single Host and process. It is separate from the [microservices quick start](../wiki/en/02-quickstart).

## Prerequisites

- .NET SDK version specified by the repository's `global.json` (.NET 10).
- Docker Compose.

## Run locally

Run these commands from the repository root.

1. Start MariaDB, Redis, and RabbitMQ:

```powershell
docker compose -f deploy/local/docker-compose.yml up -d
```

2. Check the connection strings in `src/Demos/Modulith/Host/appsettings.Development.json`. The defaults expect MariaDB, Redis, and RabbitMQ on the local ports configured in the Compose file.
3. Create and apply the Modulith database migration:

```powershell
dotnet ef database update --project src/Demos/Modulith/Migrations/Adnc.Modulith.Migrations.csproj --startup-project src/Demos/Modulith/Host/Adnc.Modulith.Host.csproj --context AdncDbContext
```

4. Start the Host:

```powershell
dotnet run --project src/Demos/Modulith/Host/Adnc.Modulith.Host.csproj
```

5. Open `https://localhost:56825` or `http://localhost:56826`. The Host serves the interactive demo at `/`.
6. Stop the local dependencies when finished:

```powershell
docker compose -f deploy/local/docker-compose.yml down
```

For module boundaries, the order saga, and acceptance tests, see the [Modulith Demo guide](../demos/modulith-en).
