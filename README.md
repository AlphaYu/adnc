# <div align="center"><img src="./docs/assets/images/adnc-github.png" alt="ADNC A .NET 10 framework with reusable infrastructure and examples for modular monoliths and microservices." style="zoom:50%;" /></div>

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

ADNC is an open-source framework for building business applications with .NET 10. It provides reusable infrastructure and shared service components for common needs such as authentication, service discovery, configuration, database access, caching, messaging, and observability.

The repository includes two runnable demos: a microservices system and a modular monolith (Modulith). It also contains the Ocelot gateway, database scripts, Docker Compose files, and documentation in English and Chinese.

The demos use different project structures. Some services follow a traditional layered structure, some are kept in a single project, and others have separate domain layers. They are examples of different ways to organize services, not a requirement that every application follow the same layout.

## Why ADNC?

Building distributed business systems involves more than creating APIs and accessing databases. Teams also need to deal with service boundaries, data consistency, configuration, communication between services, and operational concerns.

ADNC brings common infrastructure for these tasks into reusable packages. The demos show how the packages fit together in both a modular monolith and a microservices system.

ADNC may be useful if you:

- Want a starting point with common .NET infrastructure already integrated.
- Need examples of both modular monolith and microservices architectures.
- Prefer to keep business logic in application-specific projects while reusing infrastructure.
- Want to study practical integrations with tools such as Consul, CAP, RabbitMQ, Redis, EF Core, Dapper, and Ocelot.

ADNC is not intended to hide the underlying .NET architecture or generate an application without design decisions. It does not require every business module to become an independently deployed service.

## Design Principles

**Start with clear module boundaries**

Keep related business capabilities together and make their dependencies explicit. A modular monolith can be a good starting point; services can be separated later when there is a concrete reason to do so.

**Use the structure that fits the service**

A small CRUD-oriented service may not need the same project structure as a domain-heavy service. The demos intentionally show more than one approach.

**Reuse infrastructure, keep business logic close to its domain**

Common concerns such as persistence, caching, messaging, authentication, and logging belong in reusable components. Business rules should remain with the service or module that owns them.

**Include operational needs in the design**

Configuration, service discovery, logging, tracing, health checks, and deployment are part of running a system. The repository includes examples and supporting components for these areas.

**Build on the .NET ecosystem**

ADNC integrates existing libraries, including Ocelot, Consul, Refit, gRPC, EF Core, Dapper, CAP, RabbitMQ, Redis, Polly, and NLog. It focuses on bringing them together with consistent conventions rather than replacing them.

## Architecture at a Glance

The repository brings together the Ocelot gateway, reusable infrastructure packages, shared service-layer libraries, and demo applications. The diagrams below show project dependencies within the infrastructure and shared-service solutions.

### Infrastructure Package Dependencies

The diagram shows direct `ProjectReference` relationships among projects in `src/Infrastructures`.

- NuGet: [packages matching `adnc.infra`](https://www.nuget.org/packages?q=adnc.infra)

```mermaid
%%{init: {
  "theme": "base",
  "flowchart": {
    "curve": "basis",
    "nodeSpacing": 35,
    "rankSpacing": 55,
    "htmlLabels": true
  },
  "themeVariables": {
    "fontFamily": "Arial, sans-serif",
    "fontSize": "14px",
    "lineColor": "#94A3B8",
    "textColor": "#1E293B",
    "clusterBkg": "#F8FAFC",
    "clusterBorder": "#CBD5E1"
  }
}}%%

flowchart TB

    subgraph Foundation["01 · FOUNDATION"]
        direction TB
        Core["Adnc.Infra.Core"]
    end

    subgraph BusinessSupport["02 · BUSINESS SUPPORT UTILITIES"]
        direction TB
        Helper["Adnc.Infra.Helper"]
    end

    subgraph Discovery["03 · SERVICE DISCOVERY"]
        direction TB
        Consul["Adnc.Infra.Consul"]
    end

    subgraph DataAccess["04 · DATA ACCESS"]
        direction TB
        Repository["Adnc.Infra.Repository"]
        Dapper["Adnc.Infra.Repository.Dapper"]
        EfCore["Adnc.Infra.Repository.EfCore"]
        MySql["Adnc.Infra.Repository.EfCore.MySql"]
        SqlServer["Adnc.Infra.Repository.EfCore.SqlServer"]

        Repository ~~~ Dapper
        Dapper ~~~ EfCore
        MySql ~~~ SqlServer
    end

    subgraph Messaging["05 · MESSAGING"]
        direction TB
        EventBus["Adnc.Infra.EventBus"]
        Cap["Adnc.Infra.EventBus.Cap"]
    end

    subgraph Caching["06 · CACHING"]
        direction TB
        Redis["Adnc.Infra.Redis"]
        RedisCaching["Adnc.Infra.Redis.Caching"]
    end

    subgraph IDGeneration["07 · ID GENERATION"]
        direction TB
        IdGenerator["Adnc.Infra.IdGenerater"]
    end

    Consul --> Core

    Dapper --> Core
    Dapper --> Repository

    EfCore --> Core
    EfCore --> Repository

    MySql --> EfCore
    MySql --> Repository

    SqlServer --> EfCore
    SqlServer --> Repository

    Cap --> EventBus
    Cap --> Core

    Redis --> Core

    RedisCaching --> Core
    RedisCaching --> Redis

    IdGenerator --> Redis
    IdGenerator --> Core

    classDef core fill:#DBEAFE,stroke:#2563EB,color:#1E3A8A,stroke-width:2px
    classDef helper fill:#F3E8FF,stroke:#9333EA,color:#581C87,stroke-width:1.5px
    classDef discovery fill:#E0F2FE,stroke:#0284C7,color:#075985
    classDef data fill:#DCFCE7,stroke:#16A34A,color:#14532D
    classDef messaging fill:#FFEDD5,stroke:#EA580C,color:#9A3412
    classDef caching fill:#FEF3C7,stroke:#D97706,color:#78350F
    classDef idgen fill:#FCE7F3,stroke:#DB2777,color:#831843

    class Core core
    class Helper helper
    class Consul discovery
    class Repository,Dapper,EfCore,MySql,SqlServer data
    class EventBus,Cap messaging
    class Redis,RedisCaching caching
    class IdGenerator idgen

    style Foundation fill:#EFF6FF,stroke:#93C5FD,stroke-width:1.5px
    style BusinessSupport fill:#FAF5FF,stroke:#D8B4FE,stroke-width:1.5px
    style Discovery fill:#F0F9FF,stroke:#7DD3FC,stroke-width:1px
    style DataAccess fill:#F0FDF4,stroke:#86EFAC,stroke-width:1px
    style Messaging fill:#FFF7ED,stroke:#FDBA74,stroke-width:1px
    style Caching fill:#FFFBEB,stroke:#FCD34D,stroke-width:1px
    style IDGeneration fill:#FDF2F8,stroke:#F9A8D4,stroke-width:1px
```

### Shared Service Package Dependencies

The diagram shows direct `ProjectReference` relationships among `Adnc.Shared.*` projects only. References to `Adnc.Infra.*`, third-party NuGet packages, and other projects are not shown.

- NuGet: [packages matching `adnc.shared`](https://www.nuget.org/packages?q=adnc.shared)

```mermaid
%%{init: {
  "theme": "base",
  "flowchart": {
    "curve": "basis",
    "nodeSpacing": 45,
    "rankSpacing": 65,
    "htmlLabels": true
  },
  "themeVariables": {
    "fontFamily": "Arial, sans-serif",
    "fontSize": "14px",
    "lineColor": "#94A3B8",
    "textColor": "#1E293B",
    "clusterBkg": "#F8FAFC",
    "clusterBorder": "#CBD5E1"
  }
}}%%

flowchart TB

    subgraph Presentation["01 · PRESENTATION"]
        WebApi["Adnc.Shared.WebApi"]
    end

    subgraph ApplicationLayer["02 · APPLICATION"]
        Application["Adnc.Shared.Application"]
        Contracts["Adnc.Shared.Application.Contracts"]
    end

    subgraph DomainLayer["03 · DOMAIN"]
        Domain["Adnc.Shared.Domain"]
    end

    subgraph SharedInfrastructure["04 · SHARED COMPONENTS"]
        Repository["Adnc.Shared.Repository"]
        Remote["Adnc.Shared.Remote"]
        Shared["Adnc.Shared"]
    end

    WebApi --> Contracts
    WebApi --> Remote
    WebApi --> Shared

    Application --> Contracts
    Application --> Repository
    Application --> Remote
    Application --> Shared

    Domain --> Shared

    Remote --> Shared

    classDef presentation fill:#DBEAFE,stroke:#2563EB,color:#1E3A8A,stroke-width:2px
    classDef application fill:#E0F2FE,stroke:#0284C7,color:#075985
    classDef contracts fill:#EDE9FE,stroke:#7C3AED,color:#4C1D95
    classDef domain fill:#DCFCE7,stroke:#16A34A,color:#14532D
    classDef infrastructure fill:#FFEDD5,stroke:#EA580C,color:#9A3412
    classDef shared fill:#FEF3C7,stroke:#D97706,color:#78350F

    class WebApi presentation
    class Application application
    class Contracts contracts
    class Domain domain
    class Repository,Remote infrastructure
    class Shared shared

    style Presentation fill:#EFF6FF,stroke:#93C5FD,stroke-width:1.5px
    style ApplicationLayer fill:#F0F9FF,stroke:#7DD3FC,stroke-width:1.5px
    style DomainLayer fill:#F0FDF4,stroke:#86EFAC,stroke-width:1.5px
    style SharedInfrastructure fill:#FFF7ED,stroke:#FDBA74,stroke-width:1.5px
```

## Core Capabilities

| Capability            | ADNC Direction                                               |
| --------------------- | ------------------------------------------------------------ |
| API gateway           | Ocelot gateway with routing, Consul integration, authentication, and Polly support |
| Service discovery     | Direct calls, Consul registration and discovery, or Kubernetes Service DNS |
| Configuration         | File or Consul KV configuration for services; Ocelot route storage is configured separately |
| Service communication | Refit-based HTTP clients and gRPC clients via `Grpc.Net.ClientFactory` |
| Event integration     | CAP, RabbitMQ, integration event contracts, and event tracking support |
| Persistence           | EF Core, Dapper, MySQL, SQL Server                            |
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
| Persistence                | EF Core, Dapper, MySQL, SQL Server             |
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

1. Choose a guide: [Microservices](https://docs.aspdotnetcore.net/demos/microservices-en) or [Modulith](https://docs.aspdotnetcore.net/demos/modulith-en).
2. Open `src/Adnc.sln` for framework packages, `src/Adnc.Microservices.sln` for microservices, or `src/Adnc.Modulith.sln` for the Modulith.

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

### Microservices Front-end

An out-of-the-box admin front-end template built with Vue 3, Vite, TypeScript, and Element Plus.

- [adnc-vue3: ADNC's Vue 3 front-end](https://github.com/alphayu/adnc-vue-elementplus)

### Links

- Official website: [https://aspdotnetcore.net](https://aspdotnetcore.net)
- Documentation: [https://docs.aspdotnetcore.net](https://docs.aspdotnetcore.net)
- Online demo: [https://online.aspdotnetcore.net](https://online.aspdotnetcore.net)
- Code generator: [https://code.aspdotnetcore.net](https://code.aspdotnetcore.net)

## Performance Notes

The repository includes JMeter test notes from a demo environment. The scenarios cover gateway routing, service discovery, configuration-center access, synchronous service calls, CRUD operations, local and distributed transactions, caching, Bloom filters, tracing, logging, and operation logs.

Reference environment:

- ECS server: 4 vCPU, 8 GB RAM, 8 Mbps bandwidth.
- Approximate remaining capacity during testing: 50 percent CPU and 50 percent memory.
- Observed throughput around 1000 requests per second, constrained by bandwidth.
- Simulated concurrency: 1200 concurrent threads.
- Read/write ratio: 7:3.

These numbers are environment-specific and should be treated as scenario notes, not benchmark guarantees.

## Contributing

Issues, discussions, and pull requests are welcome. For a larger change, please open an issue first. Describe the problem, the change you have in mind, and any expected impact on existing packages, demo services, or documentation.

When contributing code, try to preserve the project intent:

- Keep infrastructure concerns reusable and service-agnostic.
- Keep business behavior inside the relevant demo service.
- Prefer established .NET ecosystem components over custom infrastructure unless there is a clear reason.
- Update documentation when behavior, configuration, or startup flow changes.

## Community

If you find ADNC useful, a GitHub star is appreciated.

## License

ADNC is released under the [MIT License](./LICENSE).

## About the Author

I am the creator and maintainer of ADNC, an open-source .NET framework for building enterprise applications.

With over 15 years of experience in enterprise software development, I am currently open to full-time opportunities.

**Target Roles:**

- Principal .NET Engineer
- Technical Lead
- Senior .NET Engineer
- Software Architect

**Areas of Expertise:**

- C# and .NET application development
- Enterprise application architecture and design
- Modular monoliths and distributed systems
- Microservices and infrastructure integration
- Engineering practices and software quality

**Location & Work Preferences:**

- Based in Shenzhen, China.
- Open to opportunities in Shenzhen, Shanghai, and Hong Kong.
- Open to full-time remote opportunities worldwide.

If you are interested in discussing a potential opportunity, please feel free to contact me through my [GitHub profile](https://github.com/AlphaYu).
