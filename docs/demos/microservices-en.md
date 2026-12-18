# Microservices Demo

The microservices demo shows how ADNC's shared infrastructure can support services with different business and project structures. Each service runs independently; the Ocelot gateway and shared contracts demonstrate cross-service integration.

```plaintext
                    ADNC MICROSERVICES ARCHITECTURE
┌─────────────────────────────────────────────────────────────┐
│                       API GATEWAY                           │
│                   Adnc.Gateway.Ocelot                       │
└──────────────────────────────┬──────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────┐
│                       MICROSERVICES                          │
│                                                             │
│    ┌─────────┐  ┌─────────┐  ┌─────────┐  ┌───────┐  ┌───────┐
│    │  Admin  │  │  Maint  │  │  Cust   │  │  Ord  │  │ Whse  │
│    └─────────┘  └─────────┘  └─────────┘  └───────┘  └───────┘
└──────────────────────────────┬──────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────┐
│                     SHARED COMPONENTS                       │
│                                                             │
│          ServiceShared          │       Shared Remote       │
└──────────────────────────────┬──────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────┐
│                       INFRASTRUCTURE                         │
│                                                             │
│  Foundation │ Data Access │ Messaging │ Caching │ Consul    │
│             │             │           │         │           │
│             │ Business Support Utilities │ ID Generation   │
└─────────────────────────────────────────────────────────────┘
```
## Services

| Service | Business area | Project style |
| --- | --- | --- |
| Admin | Users, roles, permissions, and system configuration | Layered, with a separate `Application.Contracts` project |
| Maint | Operations, logs, and auditing | Layered, with contracts in `Application` |
| Cust | Customer management | Compact, single-project service |
| Ord | Order management | DDD-style, with a domain layer |
| Whse | Warehouse management | DDD-style, with a domain layer |

`src/Demos/Microservices/Shared` contains cross-service event contracts, HTTP and gRPC clients, protocol files, and shared configuration. The Ocelot gateway is under `src/Gateways/Ocelot`.

## Run locally

1. Install the .NET SDK required by `src/Directory.Build.props`.
2. Configure shared dependencies in `src/Demos/Microservices/Shared/resources/appsettings.shared.Development.json` and service-specific settings in each API project's `appsettings.Development.json`.
3. Start the shared MariaDB, Redis, and RabbitMQ dependencies with `docker compose -f deploy/local/docker-compose.yml up -d`. The default local setup uses file configuration and direct service addresses, so Consul is optional. If you switch services or the gateway to Consul mode, start the local single-node Consul with `docker compose -f deploy/local/docker-compose.consul.yml up -d`.
4. Initialize the microservices database with the repository script at `database/mysql/adnc.sql`.
5. Build `src/Adnc.Microservices.sln`. For a local end-to-end run, start the gateway and the Admin, Maint, and Cust API projects as described in the [quick-start guide](../wiki/en/02-quickstart).

Stop the shared dependencies with `docker compose -f deploy/local/docker-compose.yml down`.
If you started Consul, stop it with `docker compose -f deploy/local/docker-compose.consul.yml down`.

For deployment, follow the [Quick Docker Deployment Guide](../wiki/en/03-quickly-docker-deploy).

## Learn more

- [ADNC framework documentation](../README)
- [Modulith Demo](modulith-en)
