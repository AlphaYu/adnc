# <div align="center"><img src="./docs/assets/images/adnc-github.png" alt="ADNC A pragmatic .NET 10 framework for modular monoliths to evolve seamlessly into distributed microservices." style="zoom:50%;" /></div>

<div align="center">
  <a href="./LICENSE"><img alt="GitHub license" src="https://img.shields.io/github/license/AlphaYu/Adnc"/></a>
  <a href="https://github.com/AlphaYu/Adnc/stargazers"><img alt="GitHub stars" src="https://img.shields.io/github/stars/AlphaYu/Adnc"/></a>
  <a href="https://github.com/AlphaYu/Adnc/network"><img alt="GitHub forks" src="https://img.shields.io/github/forks/AlphaYu/Adnc"/></a>
  <img alt="Visitors" src="https://komarev.com/ghpvc/?username=alphayu&color=red&label=Visitors"/>
</div>
<p align="center">
  A pragmatic .NET 10 framework for modular monoliths to evolve seamlessly into distributed microservices.
</p>
<p align="center">
  <a href="#why-adnc">Why ADNC</a> ·
  <a href="#design-principles">Design Principles</a> ·
  <a href="#architecture-at-a-glance">Architecture</a> ·
  <a href="#getting-started">Getting Started</a> ·
  <a href="#documentation">Documentation</a>
</p>
<p align="center">
  <a href="./README_ZH.md">简体中文</a> · English
</p>

## What Is ADNC?

`ADNC` is an open-source `.NET 10` framework for building modular business systems that can evolve from modular monoliths into distributed microservices. It brings together the infrastructure, conventions, and sample services that teams typically need when building production-grade systems: gateway routing, service discovery, centralized configuration, authentication, inter-service communication, event-driven integration, persistence, caching, observability, resilience, and deployment support.

The repository is both a framework and a working reference implementation. It includes reusable `Adnc.Infra.*` packages, shared service-layer packages, an Ocelot gateway, microservices and Modulith demos, database scripts, Docker Compose infrastructure assets, and English/Chinese documentation.

ADNC is intentionally not a one-size-fits-all template. It demonstrates how different service shapes can coexist in the same system: classic layered services, compact single-project services, and DDD-style services with explicit domain layers.

## Why ADNC

**Distributed systems fail most often at the boundaries.** 
Service ownership, data consistency, configuration drift, and integration contracts are where real complexity lies. ADNC focuses on solving these **boundary challenges** rather than just scaffolding simple controllers and repositories.

ADNC is built on three core pillars:

*   **Modular Monolith First** – Design with strict boundaries from day one. *Stop the "Big Ball of Mud" before it starts.*
*   **Strategic Evolution** – Extract services only when scale justifies complexity. *Distributed systems are a cost, not a feature.*
*   **Enterprise Infrastructure** – Production-ready building blocks for .NET 10. *Focus on business behavior, not plumbing.*

#### Use ADNC when you need:
- **A Strategic Baseline:** A pragmatic .NET 10 framework that balances simplicity and scalability.
- **Seamless Evolution:** A path to evolve modular monoliths into distributed microservices without massive rewrites.
- **Architectural Discipline:** Consistent infrastructure abstractions (Caching, Messaging, Auth) across services.
- **Production Realism:** A demo including Gateway, Identity, CAP (Event Bus), SkyWalking (Tracing), and more.

#### ADNC is not:
- A black-box platform that hides .NET application architecture.
- A code generator that produces architecture without intent.
- A microservice-only template that forces every bounded context to be deployed independently from day one.
- A benchmark claim. Performance notes are scenario references, not guarantees.

## Design Principles

**Modular first, distributed when necessary**
Service boundaries should be explicit before deployment boundaries become expensive. ADNC helps teams establish clear modular boundaries first and introduce distributed deployment only when it is actually needed.

**Different domains deserve different shapes**
A simple CRUD service shouldn't be forced into the same complexity as a domain-heavy service. ADNC promotes informed trade-offs across different project styles.

**Shared Infrastructure, Owned Business Logic**
Cross-cutting concerns (Caching, Repositories, Events, Logging) are centralized in reusable building blocks. Business logic remains pure and isolated within service-specific Application and Domain layers.

**Operational concerns are first-class citizens**
Configuration, Tracing, Gateway routing, and HealthChecks are treated as core architectural requirements, not operational afterthoughts.

**Prefer replaceable integrations over reinvention**
ADNC orchestrates the best of the .NET ecosystem—**Consul, Cap, EF Core, Dapper, Redis, SkyAPM**—behind consistent conventions rather than reinventing the wheel.

## Architecture at a Glance

![adnc-framework](./docs/assets/images/adnc_framework-e1682145003197.png)

At a high level, ADNC is organized into four parts:

| Layer                | Responsibility                                               |
| -------------------- | ------------------------------------------------------------ |
| Gateway              | Ocelot-based API gateway, routing, authentication integration, Consul provider, resilience policies |
| Infrastructure       | Reusable packages for Consul, Redis, repositories, event bus, ID generation, helpers, and core primitives |
| Shared Service Layer | Common application, domain, repository, remote-call, and web API building blocks |
| Demo Services        | Business services that show layered, compact, and DDD-oriented service structures |

### Infrastructure Packages

The `src/Infrastructures` directory contains reusable packages under the `Adnc.Infra.*` namespace.

| Area                                | Projects                                                     |
| ----------------------------------- | ------------------------------------------------------------ |
| Core primitives                     | `Adnc.Infra.Core`, `Adnc.Infra.Helper`                       |
| Service discovery and configuration | `Adnc.Infra.Consul`                                          |
| Event bus                           | `Adnc.Infra.EventBus`                                        |
| ID generation                       | `Adnc.Infra.IdGenerater`                                     |
| Redis                               | `Adnc.Infra.Redis`, `Adnc.Infra.Redis.Caching`               |
| Repository abstraction              | `Adnc.Infra.Repository`                                      |
| Repository implementations          | `Adnc.Infra.Repository.Dapper`, `Adnc.Infra.Repository.EfCore`, `Adnc.Infra.Repository.EfCore.MySql`, `Adnc.Infra.Repository.EfCore.SqlServer`, `Adnc.Infra.Repository.EfCore.MongoDB` |

- NuGet: [packages matching `adnc.infra`](https://www.nuget.org/packages?q=adnc.infra)

![ADNC infrastructure packages](./docs/assets/images/adnc-framework-2.png)

### Shared Service Packages

The `src/ServiceShared` directory contains reusable service-level building blocks under the `Adnc.Shared.*` namespace.

| Area                         | Projects                                                     |
| ---------------------------- | ------------------------------------------------------------ |
| Shared constants and context | `Adnc.Shared`                                                |
| Application layer            | `Adnc.Shared.Application`, `Adnc.Shared.Application.Contracts` |
| Domain layer                 | `Adnc.Shared.Domain`                                         |
| Repository layer             | `Adnc.Shared.Repository`                                     |
| Remote calls                 | `Adnc.Shared.Remote`                                         |
| Web API infrastructure       | `Adnc.Shared.WebApi`                                         |

- NuGet: [packages matching `adnc.shared`](https://www.nuget.org/packages?q=adnc.shared)

<img src="./docs/assets/images/adnc-framework-3.png" alt="ADNC shared service packages" style="zoom:80%;" />

## Core Capabilities

| Capability            | ADNC Direction                                               |
| --------------------- | ------------------------------------------------------------ |
| API gateway           | Ocelot gateway with routing, Consul integration, authentication, and Polly support |
| Service discovery     | Direct calls, Consul registration and discovery, or Kubernetes Service DNS |
| Configuration         | File or Consul KV configuration for services; Ocelot route storage is configured separately |
| Service communication | Refit-based HTTP clients and gRPC clients via `Grpc.Net.ClientFactory` |
| Event integration     | CAP, RabbitMQ, integration event contracts, and event tracking support |
| Persistence           | EF Core, Dapper, MySQL, SQL Server, and MongoDB-oriented infrastructure |
| Transactions          | Unit of Work support and eventual consistency through CAP    |
| Caching               | Redis provider, distributed cache abstraction, distributed locks, and Bloom filter support |
| Security              | JWT authentication, authorization helpers, shared web API infrastructure |
| Observability         | NLog, Loki target, SkyAPM/SkyWalking, HealthChecks, Prometheus-related packages |
| Resilience            | Polly-based transient fault handling at gateway and service-call boundaries |
| Engineering baseline  | Central Package Management, shared build props, editor configuration, solution slicing |

## Technology Stack

| Category                   | Technologies                                 |
| -------------------------- | -------------------------------------------- |
| Runtime                    | `.NET 10`                                    |
| Gateway                    | Ocelot                                       |
| Registry and configuration | Consul                                       |
| Remote calls               | Refit, gRPC                                  |
| Persistence                | EF Core, Dapper, MySQL, SQL Server, MongoDB  |
| Messaging and consistency  | CAP, RabbitMQ                                |
| Cache                      | Redis                                        |
| Resilience                 | Polly                                        |
| Logging and tracing        | NLog, Loki, SkyAPM, SkyWalking               |
| Metrics and health         | Prometheus packages, AspNetCore HealthChecks |
| API and validation         | Swashbuckle, FluentValidation                |
| Mapping                    | Mapster                                      |

## Repository Structure

```text
adnc
├── .github/                   GitHub Actions workflows
├── database/                  Database initialization script
├── deploy/                    Docker Compose assets for staging-like infrastructure
├── docs/
│   ├── demos/                 Demo guides in English and Chinese
│   ├── architecture/          Architecture decision records
│   └── wiki/                  English and Chinese framework documentation
├── src/
│   ├── Infrastructures/       ADNC infrastructure packages
│   ├── ServiceShared/         Shared service-layer building blocks
│   ├── Gateways/              Ocelot gateway
│   ├── Demos/Microservices/                  Demo microservices
│   └── Demos/Modulith/          Modular monolith demo
├── tests/                     Test-related projects
├── README.md
├── README_ZH.md
└── LICENSE
```

## Important Solutions

| Path                                  | Purpose                                              |
| ------------------------------------- | ---------------------------------------------------- |
| `src/Adnc.sln`                        | Main solution containing the ADNC framework projects |
| `src/Infrastructures/Adnc.Infra.sln`  | Infrastructure-only solution                         |
| `src/ServiceShared/Adnc.Shared.sln`   | Shared service-layer solution                        |
| `src/Adnc.Microservices.sln`              | Microservices demo solution                         |
| `src/Adnc.Modulith.sln`               | Modular monolith demo solution                      |
| `src/Gateways/Ocelot/Adnc.Ocelot.sln` | Ocelot gateway solution                              |

Build configuration is centralized through:

- `src/Directory.Build.props`: shared build settings, including `net10.0`, nullable reference types, implicit usings, package metadata, and documentation generation.
- `src/Directory.Packages.props`: Central Package Management for NuGet versions.
- `src/.editorconfig`: cross-editor code style configuration.

## Getting Started

Use the quick start guide for the microservices demo. The two demos have separate setup instructions and solutions.

1. Install the .NET SDK required by `src/Directory.Build.props`.
2. Choose a guide: [Microservices Demo](https://docs.aspdotnetcore.net/demos/microservices-en) or [Modulith Demo](https://docs.aspdotnetcore.net/demos/modulith-en).
3. Open `src/Adnc.sln` for framework packages, `src/Adnc.Microservices.sln` for microservices, or `src/Adnc.Modulith.sln` for the Modulith.

For microservices deployment, see the [Quick Docker Deployment Guide](https://docs.aspdotnetcore.net/wiki/en/03-quickly-docker-deploy).

## Demos

ADNC includes two complementary examples. The microservices demo shows independently hosted services and distributed integration; the Modulith demo shows explicit module boundaries in one host and process.

| Demo | Focus | Guide |
| ---- | ----- | ----- |
| Microservices | Five services with varied project structures, a gateway, and cross-service contracts | [English](https://docs.aspdotnetcore.net/demos/microservices-en) · [中文](https://docs.aspdotnetcore.net/demos/microservices-zh) |
| Modulith | Customer, Catalog, and Ordering modules in one host, with a CAP-based order saga | [English](https://docs.aspdotnetcore.net/demos/modulith-en) · [中文](https://docs.aspdotnetcore.net/demos/modulith-zh) |

## Documentation

Browse the [English documentation](https://docs.aspdotnetcore.net/) or [中文文档](https://docs.aspdotnetcore.net/README_ZH).

## Ecosystem

### Front-end

ADNC has a companion admin front-end built with Vue 3, Vite, TypeScript, and Element Plus.

- [adnc-vue-elementplus](https://github.com/alphayu/adnc-vue-elementplus)

![ADNC exception log page](./docs/assets/images/adnc-dashboard-nlog.png)

![ADNC role management page](./docs/assets/images/adnc-dashboard-role.png)

### Links

- Official website: [https://aspdotnetcore.net](https://aspdotnetcore.net)
- Documentation: [https://docs.aspdotnetcore.net](https://docs.aspdotnetcore.net)
- Online demo: [https://online.aspdotnetcore.net](https://online.aspdotnetcore.net)
- Code generator: [https://code.aspdotnetcore.net](https://code.aspdotnetcore.net)

## Performance Notes

The project includes JMeter-oriented notes from a demo environment covering gateway routing, service discovery, configuration center access, synchronous service calls, CRUD operations, local transactions, distributed transactions, caching, Bloom filters, tracing, logging, and operation logs.

Reference environment:

- ECS server: 4 vCPU, 8 GB RAM, 8 Mbps bandwidth.
- Approximate remaining capacity during testing: 50 percent CPU and 50 percent memory.
- Observed throughput around 1000 requests per second, constrained by bandwidth.
- Simulated concurrency: 1200 concurrent threads.
- Read/write ratio: 7:3.

These numbers are environment-specific and should be treated as scenario notes, not benchmark guarantees.

## Contributing

Issues, discussions, and pull requests are welcome. For larger changes, start by opening an issue that explains the problem, proposed direction, and expected impact on existing packages, demo services, or documentation.

When contributing code, try to preserve the project intent:

- Keep infrastructure concerns reusable and service-agnostic.
- Keep business behavior inside the relevant demo service.
- Prefer established .NET ecosystem components over custom infrastructure unless there is a clear reason.
- Update documentation when behavior, configuration, or startup flow changes.

## Community

If ADNC helps you evaluate, teach, or build .NET distributed systems, consider giving the repository a star.

## License

ADNC is released under the [MIT License](./LICENSE).
