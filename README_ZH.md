# <div align="center"><img src="./docs/assets/images/adnc-github.png" alt="ADNC：面向模块化单体和微服务的 .NET 10 开源框架" style="zoom:50%;" /></div>
<div align='center'>
<a href="./LICENSE">
<img alt="GitHub license" src="https://img.shields.io/github/license/AlphaYu/Adnc"/>
</a>
<a href="https://github.com/AlphaYu/Adnc/stargazers">
<img alt="GitHub stars" src="https://img.shields.io/github/stars/AlphaYu/Adnc"/>
</a>
<a href="https://github.com/AlphaYu/Adnc/network">
<img alt="GitHub forks" src="https://img.shields.io/github/forks/AlphaYu/Adnc"/>
</a>
<img alt="Visitors" src="https://komarev.com/ghpvc/?username=alphayu&color=red&label=Visitors"/>
</div>
<p align="center">
  面向业务应用的 .NET 10 开源框架，提供可复用的基础设施组件，以及模块化单体和微服务示例。
</p>
<p align="center">
  <a href="./README.md">English</a> · 简体中文
</p>



## 简介

### ADNC 是什么？

ADNC 是一个基于 .NET 10 的开源框架，用于构建业务应用。它提供了一组可复用的基础设施组件和服务通用组件，覆盖认证授权、服务注册与发现、配置管理、数据访问、缓存、消息通信和可观测性等常见需求。

仓库中包含两个可以运行的示例：一个微服务系统，以及一个模块化单体（Modulith）示例。此外还包括 Ocelot 网关、数据库脚本、Docker Compose 部署文件，以及中英文文档。

两个 Demo 使用了不同的项目组织方式。有些服务采用传统分层结构，有些服务保持为单项目，也有一些服务单独设置了领域层。这些示例展示的是不同场景下的组织方式，并不要求所有业务都采用同一种结构。

### 为什么使用 ADNC？

构建分布式业务系统，不只是编写 API 和访问数据库。服务边界、数据一致性、配置管理、服务间通信，以及系统运行和维护，都会带来实际的工程工作。

ADNC 将其中一些常见能力整理为可复用组件，并通过`微服务`和`模块化单体`两个 Demo 展示这些组件如何配合使用。

如果你希望：

- 在 .NET 项目中直接使用一套已经集成常见基础设施的起点。
- 参考模块化单体和微服务两种架构的实现。
- 复用基础设施组件，同时让业务逻辑留在各自的服务或模块中。
- 了解 Consul、CAP、RabbitMQ、Redis、EF Core、Dapper 和 Ocelot 等组件在实际项目中的集成方式。

那么 ADNC 可以作为一个参考。

ADNC 不会隐藏 .NET 应用本身的架构，也不会替代开发者做业务和架构决策。它也不要求每个业务模块从一开始就拆分成独立部署的微服务。

## 设计原则

**先划分模块边界**

先把业务职责和模块之间的依赖关系理清楚。模块化单体可以作为一个起点；当业务规模、团队协作或部署需求确实需要时，再考虑拆分服务。

**根据服务特点选择项目结构**

简单的 CRUD 服务不一定需要复杂的分层结构。领域逻辑较多的服务，则可能需要单独的 Domain 层。ADNC 的 Demo 有意保留了不同的组织方式。

**基础设施可以复用，业务逻辑由各自服务负责**

数据访问、缓存、消息、认证和日志等通用能力可以放在共享组件中；具体业务规则仍由拥有该业务的服务或模块负责。

**把运行和维护需求纳入设计**

配置、服务发现、日志、链路追踪、健康检查和部署，都是系统运行的一部分。仓库提供了相关组件和示例。

**优先集成成熟的 .NET 生态组件**

ADNC 集成了 Ocelot、Consul、Refit、gRPC、EF Core、Dapper、CAP、RabbitMQ、Redis、Polly 和 NLog 等组件，重点是通过统一的约定将它们组织起来，而不是重复实现已有能力。

## 快速开始

先选择要运行的示例，再按对应指南准备环境：

1. [微服务指南](https://docs.aspdotnetcore.net/demos/microservices-zh)
2. [模块化单体指南](https://docs.aspdotnetcore.net/demos/modulith-zh)
3. 打开对应解决方案：`src/Adnc.Microservices.sln` 或 `src/Adnc.Modulith.sln`

安装 `src/Directory.Build.props` 指定目标框架所需的 .NET SDK。微服务 Demo 的 Docker 部署方式见[快速 Docker 部署指南](https://docs.aspdotnetcore.net/wiki/zh-cn/03-quickly-docker-deploy-zh)。

## 目录 / 架构

### 目录结构

```
adnc 
├── .github/                   GitHub Actions 工作流
├── database/                  数据库初始化脚本
├── deploy/                    Docker Compose 部署资产
├── docs/
│   ├── demos/                 Demo 中英文指南
│   ├── architecture/          架构决策记录
│   └── wiki/                  框架中英文文档源文件
├── src/
│   ├── Infrastructures/       ADNC 基础设施包
│   ├── ServiceShared/         服务通用层构建块
│   ├── Gateways/              Ocelot 网关
│   ├── Demos/Microservices/                  Demo 微服务
│   └── Demos/Modulith/          模块化单体 Demo
├── tests/                     测试相关项目
├── README.md
├── README_ZH.md
└── LICENSE
```
### 主要解决方案与配置文件
| 路径                                 | 描述                               |
| -------------------------------------| ---------------------------------- |
| `src/Adnc.sln`                      | 包含 ADNC 框架相关项目的主解决方案 |
| `src/Infrastructures/Adnc.Infra.sln`| 仅包含基础设施项目的解决方案 |
| `src/ServiceShared/Adnc.Shared.sln` | 仅包含服务通用组件的解决方案 |
| `src/Adnc.Microservices.sln`            | 微服务 Demo 解决方案               |
| `src/Adnc.Modulith.sln`             | 模块化单体 Demo 解决方案    |
| `src/Gateways/Ocelot/Adnc.Ocelot.sln` | 该解决方案仅包含 Ocelot 网关工程 |
| `src/.editorconfig`            | 跨编辑器代码风格配置，供 Visual Studio、VS Code 和 JetBrains Rider 等工具使用 |
| `src/Directory.Build.props`             | 集中管理目标框架、语言版本、输出路径等通用构建属性 |
| `src/Directory.Packages.props`          | 使用 Central Package Management（CPM）统一管理 NuGet 包版本 |

### 总体架构图

#### Adnc.Infra.*

[NuGet Gallery | Packages matching adnc.infra](https://www.nuget.org/packages?q=adnc.infra)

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



#### Adnc.Shared.*

[NuGet Gallery | Packages matching adnc.shared](https://www.nuget.org/packages?q=adnc.shared)

> 注：本图只展示 `Adnc.Shared.*` 项目之间的直接 `ProjectReference` 关系，不包含它们对 `Adnc.Infra.*`、第三方 NuGet 包或其他项目的依赖。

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

### 技术栈

| 名称                                                         | 描述                                                         |
| ------------------------------------------------------------ | ------------------------------------------------------------ |
| <a target="_blank" href="https://github.com/ThreeMammals/Ocelot">Ocelot</a> | 基于 .NET 编写的开源网关                                     |
| <a target="_blank" href="https://github.com/hashicorp/consul">Consul</a> | 配置中心、注册中心组件                                       |
| <a target="_blank" href="https://github.com/reactiveui/refit">Refit</a> | 声明式、类型安全的 RESTful 服务调用组件                      |
| <a target="_blank" href="https://github.com/grpc/grpc-dotnet">Grpc.Net.ClientFactory</a><br />Grpc.Tools | gRPC 通讯框架                                                |
| <a target="_blank" href="https://github.com/SkyAPM/SkyAPM-dotnet">SkyAPM.Agent.AspNetCore</a> | SkyWalking .NET 探针，链路追踪与性能监测组件                 |
| <a target="_blank" href="https://github.com/castleproject/Core">Castle DynamicProxy</a> | 动态代理，AOP开源实现组件                                    |
| <a target="_blank" href="https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql">Pomelo.EntityFrameworkCore.MySql</a> | EF Core ORM 组件                                             |
| <a target="_blank" href="https://github.com/StackExchange/Dapper">Dapper</a> | 轻量级 ORM 组件                                              |
| <a target="_blank" href="https://github.com/NLog/NLog">NLog</a><br />NLog.MongoDB<br />NLog.Loki | 日志记录组件                                                 |
| <a target="_blank" href="https://github.com/MapsterMapper/Mapster">Mapster</a> | 模型映射组件                                                 |
| <a target="_blank" href="https://github.com/domaindrivendev/Swashbuckle.AspNetCore">Swashbuckle.AspNetCore</a> | API 文档生成工具（Swagger）                                  |
| <a target="_blank" href="https://github.com/StackExchange/StackExchange.Redis">StackExchange.Redis</a> | Redis 客户端 SDK                                             |
| <a target="_blank" href="https://github.com/dotnetcore/CAP">CAP</a> | 事件总线与最终一致性（分布式事务）组件                       |
| <a target="_blank" href="https://github.com/rabbitmq/rabbitmq-dotnet-client">RabbitMQ</a> | 异步消息队列组件                                             |
| <a target="_blank" href="https://github.com/App-vNext/Polly">Polly</a> | .NET 弹性与瞬态故障处理库                                    |
| <a target="_blank" href="https://github.com/FluentValidation">FluentValidation</a> | .NET 验证框架                                                |
| <a target="_blank" href="https://github.com/mariadb-corporation/MaxScale">MaxScale</a> | MariaDB 开发的一款成熟、高性能、免费开源的数据库中间件       |
| <a target="_blank" href="https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks">AspNetCore.HealthChecks</a> | 健康检查组件，可与 Consul 健康检查配合使用                   |

## Demo 服务概览

仓库提供两个用途不同的 Demo，分别展示微服务和模块化单体的实现方式：

| Demo | 展示内容 | 指南 |
| ---- | -------- | ---- |
| 微服务 Demo | Admin、Maint、Cust、Ord、Whse 五个服务，展示多种项目组织方式、网关与跨服务协作 | [中文指南](https://docs.aspdotnetcore.net/demos/microservices-zh) · [English](https://docs.aspdotnetcore.net/demos/microservices-en) |
| 模块化单体Demo | Customer、Catalog、Ordering 三个模块在同一 Host 和进程内协作，包含 CAP Saga 成功与补偿流程 | [中文指南](https://docs.aspdotnetcore.net/demos/modulith-zh) · [English](https://docs.aspdotnetcore.net/demos/modulith-en) |

各服务的职责、项目结构、配置方式和运行步骤，请参阅对应的 Demo 指南。

## 文档链接

框架文档可在 [Docsify 文档站](https://docs.aspdotnetcore.net/README_ZH)阅读，也可以切换到[英文文档](https://docs.aspdotnetcore.net/)。两个 Demo 的使用指南见上表。

## 截图 / JMeter / 官网

### JMeter测试

> JMeter 测试记录涉及网关、服务发现、配置中心、服务间同步调用、数据库 CRUD、本地事务、分布式事务、缓存、布隆过滤器、SkyAPM 链路追踪、NLog 日志和操作日志等场景。

- ECS 配置：4 核 CPU、8 GB 内存、8 Mbps 带宽。测试时服务器还运行着其他服务，CPU 和内存资源各约有 50% 可用。
- 受服务器带宽限制，测试吞吐量约为 1000 次请求/秒。
- 模拟并发线程数：1200
- 读写比例：7:3

### 微服务前端

这是一个基于 Vue 3、Vite、TypeScript 和 Element Plus 的后台管理前端模板，可配合微服务 Demo 使用。

- [adnc-vue3: ADNC's Vue3 front-end](https://github.com/alphayu/adnc-vue-elementplus)

### 相关链接

#### 项目官网

- [https://aspdotnetcore.net](https://aspdotnetcore.net)

#### 文档网址

- [https://docs.aspdotnetcore.net](https://docs.aspdotnetcore.net)

#### 演示网址

- [https://online.aspdotnetcore.net](https://online.aspdotnetcore.net)

#### 代码生成器

- [https://code.aspdotnetcore.net](https://code.aspdotnetcore.net)

#### 数据库脚本

- [database/mysql/adnc.sql](./database/mysql/adnc.sql)

### 问题交流

- QQ群号：780634162

- 如果这个项目对你有帮助，欢迎点个 `star`。

## License

ADNC 使用 **MIT License** 开源，许可条款见 [LICENSE](./LICENSE)。

## 关于作者

ADNC 的创建者和主要维护者，拥有 15 年以上企业级软件开发经验。

**技术领域**

- C# 和 .NET 应用程序开发
- 企业级应用架构与设计
- 模块化单体与分布式系统
- 微服务架构与基础设施集成
- 软件工程实践与质量保障

**求职意向**

- 目标职位：Principal .NET Engineer（.NET 技术专家）、Technical Lead（技术负责人）、Senior .NET Engineer（高级 .NET 工程师）、Software Architect（软件架构师）。
- 工作性质：全职。
- 工作地点：中国深圳、中国上海、中国香港。
- 远程工作：接受全球范围内的全职远程工作机会。
- 目前常驻：中国深圳。

**联系方式**

欢迎通过 [GitHub](https://github.com/AlphaYu) 联系。
