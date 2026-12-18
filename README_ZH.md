# <div align="center"><img src="./docs/assets/images/adnc-github.png" alt="ADNC-支持模块化单体平滑演进为分布式微服务的 .NET 10 开源框架" style="zoom:50%;" /></div>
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
  一套可落地的 .NET 10 框架，支持模块化单体平滑演进为分布式微服务。
</p>
<p align="center">
  <a href="./README.md">English</a> · 简体中文
</p>



## 简介

### ADNC 是什么？

`ADNC` 是一个基于 `.NET 10` 的开源框架，适合构建边界清晰的模块化业务系统，并支持从模块化单体逐步演进为分布式微服务。它围绕网关路由、服务注册与发现、配置中心、认证授权、服务间通信、事件驱动集成、持久化、缓存、可观测性、弹性治理和部署支持等常见能力，提供了一套可直接落地的基础设施与工程实践。

这个仓库不仅包含框架代码，也提供了两种可运行的示例：展示服务拆分与跨服务协作的微服务 Demo，以及展示进程内模块边界的 Modulith Demo。仓库还包含可复用的 `Adnc.Infra.*` 基础设施包、`Adnc.Shared.*` 服务通用包、数据库脚本、Docker Compose 部署资产，以及中英文配套文档。

ADNC 并不是一套“一刀切”的模板。它展示了不同服务形态如何在同一套基础设施和约定下共存：经典分层服务、紧凑型单项目服务，以及带明确领域层的 DDD 风格服务。

### 为什么选择 ADNC？

**分布式系统最容易失败的地方，往往不是控制器和仓储，而是边界。**
服务归属、数据一致性、不同环境之间的配置不一致、认证授权、调用链路和服务之间的接口约定，才是真正消耗工程成本的地方。ADNC 关注这些边界问题，而不是只生成简单的 CRUD 代码。

ADNC 建立在三个核心支柱之上：

- **模块化单体优先**：从第一天开始设计清晰边界，避免系统过早退化为“大泥球”。
- **战略性演进**：只有当规模、团队或运维收益证明值得时，再拆分为独立服务。分布式系统是一种成本，不是功能本身。
- **企业级基础设施**：围绕 .NET 10 提供生产级基础设施积木，让业务代码专注于业务行为，而不是重复处理技术管道。

#### 当你需要这些能力时，可以选择 ADNC：

- **战略性基线**：一套在简单性和可扩展性之间取得平衡的 .NET 10 框架。
- **平滑演进路径**：帮助模块化单体逐步演进为分布式微服务，避免大规模重写。
- **架构纪律**：在缓存、消息、认证、仓储、远程调用等横切能力上保持一致抽象。
- **贴近生产的示例**：Demo 覆盖网关、身份认证、CAP 事件总线、SkyWalking 链路追踪、缓存、日志和部署资产。

#### ADNC 不是：

- 隐藏 .NET 应用架构细节的黑盒平台。
- 没有架构意图的代码生成器。
- 强制每个限界上下文从第一天开始独立部署的纯微服务模板。
- 性能基准报告。性能说明只是特定场景下的参考，不代表通用承诺。

## 设计原则

**模块化优先，必要时再分布式化**

在系统还没有被拆成多个独立服务之前，就应该先把业务模块和职责边界划清楚。ADNC 支持先建立清晰的模块边界，再根据实际需要逐步引入分布式部署。

**不同领域需要不同形态**

简单 CRUD 服务不应该被迫承担领域复杂服务的结构成本。ADNC 通过多种 Demo 结构帮助团队做出更合适的取舍。

**基础设施共享，业务逻辑归服务所有**

认证、缓存、仓储、事件、日志、健康检查等横切能力集中在可复用构建块中；业务逻辑保留在对应服务的 Application 和 Domain 层中。

**运维能力是一等架构关注点**

配置、注册发现、链路追踪、日志、网关路由、健康检查和部署资产都被视为架构的一部分，而不是事后补上的运维脚本。

**优先集成成熟组件，而不是重复造轮子**

ADNC 将 Ocelot、Consul、Refit、gRPC、EF Core、Dapper、CAP、RabbitMQ、Redis、Polly、NLog、SkyAPM 和 HealthChecks 等 .NET 生态组件组织在一致的工程约定之下。

## 快速开始

先选择要运行的示例，再按对应指南准备环境：

1. [微服务 Demo 指南](https://docs.aspdotnetcore.net/demos/microservices-zh)
2. [Modulith Demo 指南](https://docs.aspdotnetcore.net/demos/modulith-zh)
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
### 重要文件
| 路径                                 | 描述                               |
| -------------------------------------| ---------------------------------- |
| `src/Adnc.sln`                      | 该解决方案包含`adnc`所有工程       |
| `src/Infrastructures/Adnc.Infra.sln`| 该解决方案仅包含基础架构层相关工程 |
| `src/ServiceShared/Adnc.Shared.sln` | 该解决方案仅包含服务通用层相关工程 |
| `src/Adnc.Microservices.sln`            | 微服务 Demo 解决方案               |
| `src/Adnc.Modulith.sln`             | Modulith Demo 解决方案             |
| `src/Gateways/Ocelot/Adnc.Ocelot.sln` | 该解决方案仅包含 Ocelot 网关工程 |
| `src/.editorconfig`            | 用于统一代码风格的跨编辑器配置文件，确保团队中无论谁用 VS、VS Code 还是 JetBrains Rider，写出的代码格式都是一致的     |
| `src/Directory.Build.props`             | 用于管理通用构建属性（如目标框架、语言版本、输出路径等）  |
| `src/Directory.Packages.props`          | 用于中央包管理 (CPM)，统一管理整个解决方案中 NuGet 包的版本号  |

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

> 注：本图仅展示 `Adnc.Shared.*` 项目之间的直接 `ProjectReference` 关系；对 `Adnc.Infra.*`、第三方 NuGet 包及其他项目的依赖未绘出。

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

ADNC 提供两个架构不同、用途互补的 Demo：

| Demo | 展示内容 | 指南 |
| ---- | -------- | ---- |
| 微服务 Demo | Admin、Maint、Cust、Ord、Whse 五个服务，展示多种项目组织方式、网关与跨服务协作 | [中文指南](https://docs.aspdotnetcore.net/demos/microservices-zh) · [English](https://docs.aspdotnetcore.net/demos/microservices-en) |
| Modulith Demo | Customer、Catalog、Ordering 三个模块在同一 Host 和进程内协作，包含 CAP Saga 成功与补偿流程 | [中文指南](https://docs.aspdotnetcore.net/demos/modulith-zh) · [English](https://docs.aspdotnetcore.net/demos/modulith-en) |

各服务职责、项目结构、配置和运行步骤见对应的 Demo 指南。

## 文档链接

全部框架文档见 [Docsify 文档站](https://docs.aspdotnetcore.net/README_ZH)，也可切换到[英文文档](https://docs.aspdotnetcore.net/)。Demo 指南见上表。

## 截图 / JMeter / 官网

### JMeter测试

> JMeter 相关测试场景覆盖了网关、服务发现、配置中心、服务间同步调用、数据库 CRUD、本地事务、分布式事务、缓存、布隆过滤器、SkyAPM 链路、NLog 日志记录、操作日志记录。

- ECS服务器配置：4核8G，带宽8M。服务器上装了很多东西，剩余大约50%的CPU资源，50%的内存资源。
- 因为服务器带宽限制，吞吐率约1000/s左右。
- 模拟并发线程数：1200
- 读写比率7:3

### 微服务前端

基于 Vue 3、Vite、TypeScript 和 Element Plus 的开箱即用后台管理前端模板。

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

- 都看到这里了，那就点个`star`吧！

## License

本项目基于 **MIT License** 开源，详见 [LICENSE](./LICENSE)。
