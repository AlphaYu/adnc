# ADNC repository guide

## Working in this repository

- Treat current source code, project references, tests, and workflows as the source of truth. Documentation can lag; verify behavior in code when they disagree.
- Before changing a feature, inspect its project references, the nearest matching implementation, and relevant tests. ADNC contains multiple service shapes; do not impose one project's structure on another.
- Keep changes focused, reuse existing shared abstractions, and avoid adding dependencies or architecture layers unless the task requires them.
- Do not invent business rules. Ask for clarification when requirements leave behavior ambiguous.
- When documenting or diagramming architecture, verify project names, responsibilities, and dependencies against the actual solution and project files. Do not present inferred relationships as confirmed dependencies.

## Repository map

- `src/Infrastructures`: reusable `Adnc.Infra.*` packages:
  - `Core`: common extensions and primitives used across infrastructure.
  - `Helper`: general-purpose helpers such as hashing and security utilities.
  - `IdGenerater`: Snowflake ID generation and worker-ID management.
  - `Consul`: service registration/discovery and configuration integration.
  - `EventBus` and `EventBus.Cap`: transport-independent event contracts and their CAP integration.
  - `Redis` and `Redis.Caching`: Redis operations, distributed locking, Bloom filters, and cache support.
  - `Repository`: base entity, repository, and Unit of Work abstractions.
  - `Repository.Dapper`, `Repository.EfCore`, `Repository.EfCore.Mysql`, `Repository.EfCore.SqlServer`: Dapper/EF Core data access and provider-specific implementations.
- `src/ServiceShared`: reusable service-layer building blocks:
  - `Shared`: service metadata, system constants, and user context.
  - `Application.Contracts`: shared DTO/service contracts, result models, and caching/operation-log/Unit of Work attributes.
  - `Application`: base application services, registration, validation, mapping, interceptors, event subscribers, and tracking.
  - `Domain`: base entities/value objects, domain exceptions, and the domain-service contract.
  - `Repository`: shared Dapper/EF Core entities.
  - `Remote`: shared HTTP/RPC types, Refit clients, and remote-call handlers.
  - `WebApi`: shared controller setup, authentication/authorization, filters, middleware, health checks, and registration.
- `src/Demos/Microservices`: Admin, Maint, Cust, Ord, Whse, and their shared contracts/configuration.
- `src/Demos/Modulith`: the Modulith host, Catalog/Customer/Ordering modules, and migrations.
- `src/Gateways/Ocelot`: the standalone Ocelot gateway.
- `tests`: test projects. `src/Adnc.Tests.sln` is the current aggregate test solution.

The demo services intentionally use different layouts:

| Service | Existing shape |
| --- | --- |
| Admin | API, Application, Application.Contracts, Repository |
| Maint | API, Application, Repository; no separate Application.Contracts project |
| Cust | Single API project |
| Ord, Whse | API, Application, Domain, Repository |
| Modulith | Host composed from Catalog, Customer, and Ordering modules |

Use the closest matching service as the template. In particular, do not generate Domain/Infrastructure projects for every service by default.

### Infrastructure Architectural Classification

The following classifications apply only within the Infrastructure layer.
They do not represent global architectural layers of the entire solution.

- **Foundation**
  - `Adnc.Infra.Core` (the only project in this category).
  - Provides common extensions, primitives, and infrastructure-level building blocks.

- **Business Support Utilities**
  - `Adnc.Infra.Helper`
  - Provides general-purpose helper utilities, such as hashing and security helpers.

Other `Adnc.Infra.*` projects should be classified according to their actual responsibilities. Do not automatically classify them as Foundation.

Do not infer a project's architectural classification solely from its name.
Classify projects based on their actual responsibilities and project references.

## Choose the owning project

Start with the narrowest project that owns the behavior; use these as search starting points, not assumptions:

| Change | Start in |
| --- | --- |
| Service-specific API, application behavior, or persistence | That service's matching API, Application, Domain, or Repository project |
| Reusable application, domain, remote-call, or Web API behavior | The corresponding `src/ServiceShared` project |
| Reusable infrastructure capability | The corresponding `src/Infrastructures` project |
| Contracts or clients shared by microservices | `src/Demos/Microservices/Shared` |
| Modulith feature or host composition | The relevant `src/Demos/Modulith` module or host |
| Gateway routing or middleware | `src/Gateways/Ocelot` |
| Regression coverage | The closest matching project under `tests` |

Before editing, trace the existing implementation and its registrations/call sites. Keep service-specific behavior in that service unless multiple consumers or an existing shared abstraction justify moving it.

## Dependency boundaries

- `Adnc.Infra.*` projects must not reference `ServiceShared`; keep infrastructure reusable independently of service-layer abstractions.
- In services with a Domain layer, keep domain logic independent of infrastructure repository abstractions. Define narrow repository interfaces in Domain when needed, then implement and register them in Repository/Application.
- Put cross-service contracts and clients in the existing shared projects; do not introduce ad hoc service-to-service calls.
- Follow the target service's established layering. These boundaries do not imply that every service needs a Domain or separate Contracts project.

## Startup and shared components

- The microservice API entry points create `ServiceInfo`, call `AddConfiguration`, register with `AddAdnc`, build the app, and use the shared middleware. Follow the selected service's `Program.cs` and registrar implementations rather than copying another service wholesale.
- `AddAdnc` discovers the API registrar from the service's start assembly. Keep the registrar structure consistent with the target service and avoid duplicate registrar implementations.
- The Modulith host and Ocelot gateway have their own startup details; inspect their `Program.cs` before changing startup, configuration, or middleware.
- Prefer the shared libraries in `src/ServiceShared` and existing cross-service contracts/clients over duplicating common plumbing or adding ad hoc service calls.
- The shared Web API configuration currently handles file-based and Consul configuration. Do not assume other providers are implemented; check the relevant configuration code before adding or selecting one.

## Build and test

`global.json` sets the .NET SDK baseline. Run commands from the repository root and use the solution that covers the area being changed:

```powershell
dotnet build src\Adnc.sln -v minimal
dotnet build src\Infrastructures\Adnc.Infra.sln -v minimal
dotnet build src\ServiceShared\Adnc.Shared.sln -v minimal
dotnet build src\Adnc.Microservices.sln -v minimal
dotnet build src\Adnc.Modulith.sln -v minimal
dotnet build src\Gateways\Ocelot\Adnc.Ocelot.sln -v minimal
```

Run tests with the aggregate solution or a focused test project:

```powershell
dotnet test tests\Adnc.UnitTests.sln -v minimal
dotnet test tests\Adnc.IntegrationTests.sln -v minimal
dotnet test tests\Adnc.ArchitectureTests.sln -v minimal
dotnet test tests\Adnc.AcceptanceTests.sln -v minimal
dotnet test src\Adnc.Tests.sln -v minimal
```

`dotnet test` builds and runs the selected tests; `dotnet build` alone does not run them. Some integration tests need external services and local configuration. Check the target project's settings and start its dependencies before running those tests. Use `--no-build` only when the same test project has already been built in the current job/configuration.

## C# and package conventions

- Follow `src/.editorconfig`: file-scoped namespaces, braces, `var` preferences, `System.*` using directives first, and `_camelCase` for private/internal fields.
- Package versions are centrally managed in `src/Directory.Packages.props`; update it when adding a centrally managed package.
- Prefer the repository's existing result, validation, logging, and registration patterns. Check call sites and tests before changing shared behavior.
