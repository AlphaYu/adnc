# ADNC Project Tour: A pragmatic .NET 10 framework for modular monoliths to evolve seamlessly into distributed microservices.

[GitHub Repository](https://github.com/alphayu/adnc)

If you are looking for a .NET framework that helps modular business systems evolve toward distributed microservices, ADNC is a practical reference that can run out of the box, is easy to extend, and is also suitable for learning. The repository includes reusable infrastructure (`Adnc.Infra.*` / `Adnc.Shared.*`), complete demos, and supporting Wiki documentation, helping you move step by step from "understanding it first" to "modifying it yourself."

This article uses plain language to quickly introduce what is in this repository, what problems it mainly solves, and the recommended order for reading and getting started.

---

# First, the One-Sentence Explanation

ADNC is an open-source `.NET 10` framework for building modular business systems that can evolve from modular monoliths into distributed microservices. It mainly focuses on these capabilities:

- Service registration and discovery, configuration center
- Inter-service calls (HTTP / gRPC), load balancing, fault-tolerance governance (Polly)
- Authentication and authorization, logging, distributed tracing, health checks, metrics
- Caching, message queues, event bus, distributed transactions, read/write splitting

It provides a project structure and infrastructure integrations that can be used directly in real projects (see `README.md`).

---

## 1. What Is in This Repository (Grouped by "Visible Results")

## 1.1 Code Directory Overview

The main body of the repository is under `src` (see `README.md` for details):

- `src/Infrastructures`: Infrastructure integrations, such as Consul, EventBus, caching, and so on.
- `src/ServiceShared`: Common service layer, such as WebApi startup encapsulation, remote call encapsulation, common middleware, and so on.
- `src/Gateways`: Gateway (Ocelot).
- `src/Demos/Microservices`: Runnable sample microservices used to demonstrate different service organization styles.
- `src/Demos/Modulith`: A modular monolith demo with three business modules in one host.

## 1.2 The "Demonstration Value" of the Demo Services

The demos are not just "runnable samples." More importantly, they demonstrate that under the same infrastructure and conventions, services can organize code with different levels of complexity (see `README.md` for details):

- Admin: classic three-layer architecture + contract separation
- Maint: more compact three-layer architecture
- Cust: minimal single-project structure
- Ord / Whse: DDD structure with a domain layer

This helps you make trade-offs in real projects: **not every service must use DDD, and not every service is suitable for being piled into one project**.

The repository also includes a separate Modulith example that demonstrates in-process module boundaries and event-driven collaboration. See the [Microservices Demo](/demos/microservices-en) and [Modulith Demo](/demos/modulith-en) guides.

---

## 2. How a Request Roughly Flows Through ADNC (Understanding the Architecture Through the "Perceived Path")

The following is a common path. It also applies when using Direct mode locally; switching to Consul/CoreDns only changes "how the downstream address is found":

1. A client request first enters the gateway (`src/Gateways/Ocelot`).
2. The gateway forwards the request to a service's WebApi (`src/Demos/Microservices/*/Api`).
3. The service handles common processes such as exceptions, authentication and authorization, CORS, Swagger, and health checks through unified middleware. This part is reused from `ServiceShared`.
4. Business code in the Application layer is responsible for "orchestration": reading from the database, writing to the database, calling the cache, publishing events, and synchronously calling other services when necessary.
5. Inter-service communication usually has three forms:
   - HTTP (Refit): see `docs/wiki/en/18-service-http-call.md`
   - gRPC: see `docs/wiki/en/19-service-grpc-call.md`
   - Events (CAP): see `docs/wiki/en/20-service-event-call.md`

You can understand ADNC as: **centralizing the repeated glue code that every service would otherwise write into `Infrastructures/ServiceShared`, so business code can focus more on the business itself.**

---

## 3. Quick Overview of ADNC's Key Capabilities (Starting from "What You Will Use")

## 3.1 Configuration Center (ConfigurationType)

Used for "loading configuration." It supports local files and Consul KV (see `docs/wiki/en/22-config-center.md` for details):

- `File`: microservices load shared appsettings from the runtime directory.
- `Consul`: microservices load from Consul KV, poll for refresh by default, and replace placeholders such as `$SERVICENAME/$SHORTNAME/$RELATIVEROOTPATH`.

The Ocelot gateway is different: in Consul mode it uses Ocelot's `AddConfigStoredInConsul()` for gateway routes. It does not use the shared microservice configuration provider for its routing configuration.

## 3.2 Registry Center (RegisterType)

Used for "service registration and discovery." Microservice registration supports `Direct/Consul`; `CoreDns` selects Kubernetes DNS addresses for calls (for configuration, see `docs/wiki/en/04-appsettings.md`; for usage, see `docs/wiki/en/23-registry-center.md`):

- `Direct`: the most straightforward option during development; URLs are written directly
- `Consul`: services register when they start, and callers discover instances by service name
- `CoreDns`: used for in-cluster domain names in K8S scenarios

## 3.3 Inter-Service Communication (HTTP / gRPC / Events)

The recommended usage principle is very simple and also the most practical:

- **Queries/validation**: use HTTP or gRPC to get results synchronously and keep the call chain as short as possible  
  - HTTP: `docs/wiki/en/18-service-http-call.md`
  - gRPC: `docs/wiki/en/19-service-grpc-call.md`
- **Cross-service write collaboration/eventual consistency**: prefer events, which make decoupling easier and can also reduce call chains  
  - CAP: `docs/wiki/en/20-service-event-call.md`

## 3.4 Authentication and Authorization

In "service-to-service call" scenarios, ADNC provides a more engineering-oriented approach: it supports both Basic and Bearer passthrough, reducing repeated Token-handling work in business code (see `docs/wiki/en/09-claims-based-authentication.md`).

## 3.5 Caching, Distributed Locks, and Bloom Filters

Caching-related capabilities, including handling common issues such as cache avalanche, cache breakdown, and cache penetration, are collected in one document and are suitable for direct implementation (see `docs/wiki/en/17-cache-redis-distributedlock-bloomfilter.md`).

## 3.6 Data Access and Transactions (EF Core + UnitOfWork)

Repositories, unit of work, local transactions/distributed transactions, native SQL, and related topics all have corresponding demos and documentation (you can start with the `docs/wiki/en/efcore-*.md` series).

## 3.7 Observability and Operations Friendliness (Logging / Tracing / Health Checks)

In microservices, "being able to see and troubleshoot" is often more important than "being able to write code." ADNC has already made many foundational capabilities available through unified entry points:

- Tracing: SkyAPM (SkyWalking .NET Agent). For how to enable it, see `docs/wiki/en/21-skyapm-tracing.md`.
- Health checks: services expose health check endpoints by default and can also work with Consul for health probing (this is also used by the registry center).
- Logging and auditing: the project has unified logging configuration and output methods (you can start with the Logging node in `docs/wiki/en/04-appsettings.md`).

---

## 4. How to Run It Locally (The Minimum Things You Need to Change)

If you only want to "run it and take a look" first, follow the order in `docs/wiki/en/02-quickstart.md`. The core items are just these three:

1. Common configuration: `src/Demos/Microservices/Shared/resources/appsettings.shared.Development.json` (Redis, RabbitMQ, and so on).
2. Private configuration for each service: `src/Demos/Microservices/*/Api/appsettings.Development.json` (database connection strings, ports, and so on).
3. Database script: `database/mysql/adnc.sql` (import once).

When starting projects, it is recommended to begin with these 4:

- `Adnc.Gateway.Ocelot`
- `Adnc.Demo.Admin.Api`
- `Adnc.Demo.Maint.Api`
- `Adnc.Demo.Cust.Api`

---

## 5. Recommended Learning/Adoption Path (Without Detours)

If you want to "understand it, modify it, and keep it stable after modification," it is recommended to read in this order:

1. `docs/wiki/en/02-quickstart.md`: run it first
2. `docs/wiki/en/04-appsettings.md`: understand the key configuration nodes
3. `docs/wiki/en/22-config-center.md`: configuration center (if you need multiple environments or unified configuration delivery)
4. `docs/wiki/en/23-registry-center.md`: registry center (if you need real service discovery and load balancing)
5. `docs/wiki/en/18-service-http-call.md` / `docs/wiki/en/19-service-grpc-call.md`: how to write synchronous calls, carry authentication, and configure addresses
6. `docs/wiki/en/20-service-event-call.md`: how event-driven code handles idempotency, transactions, and retries
7. `docs/wiki/en/05-feature-dev-guide.md` + `docs/wiki/en/08-api-dev-guide.md` + `docs/wiki/en/07-service-dev-guide.md`: follow the conventions to add a CRUD feature
8. Read `docs/wiki/en/21-skyapm-tracing.md` when you need to troubleshoot performance or call chains
9. Read `docs/wiki/en/03-quickly-docker-deploy.md` when you need to deploy to a server or container

---

## 6. Conclusion: Treat It as Both a "Framework" and a "Template Project"

ADNC's value is not only in "how many features it encapsulates," but also in how it connects common problems in a microservices project through **runnable demos + readable documentation + reusable infrastructure code**.

You can:

- use it as a starting point for building a modular system with a clear path to distributed microservices;
- or take only part of it (such as remote call encapsulation, configuration/registry center integration, or event-driven templates) and integrate it into your existing system.

----

If you can help, welcome [star & fork](https://github.com/alphayu/adnc).
