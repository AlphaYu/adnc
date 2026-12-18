# 微服务 Demo

微服务 Demo 展示 ADNC 的共享基础设施如何支撑不同业务规模和项目结构的服务。各服务可以独立运行；Ocelot 网关和共享契约用于演示跨服务集成。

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
## 服务组成

| 服务 | 业务范围 | 项目组织方式 |
| --- | --- | --- |
| Admin | 用户、角色、权限和系统配置 | 分层架构，应用契约单独放在 `Application.Contracts` |
| Maint | 运维、日志和审计 | 分层架构，契约与实现合并在 `Application` |
| Cust | 客户管理 | 紧凑的单项目服务 |
| Ord | 订单管理 | 带领域层的 DDD 风格 |
| Whse | 仓库管理 | 带领域层的 DDD 风格 |

`src/Demos/Microservices/Shared` 存放跨服务事件契约、HTTP 和 gRPC 客户端、协议文件及共享配置。Ocelot 网关位于 `src/Gateways/Ocelot`。

## 本地运行

1. 安装 `src/Directory.Build.props` 指定目标框架所需的 .NET SDK。
2. 在 `src/Demos/Microservices/Shared/resources/appsettings.shared.Development.json` 配置共享依赖，并在各 API 项目的 `appsettings.Development.json` 配置服务专属设置。
3. 使用 `docker compose -f deploy/local/docker-compose.yml up -d` 启动共享的 MariaDB、Redis 和 RabbitMQ 依赖。默认本地配置使用文件和直连地址，因此不需要 Consul；如果将服务或网关切换为 Consul 模式，可用 `docker compose -f deploy/local/docker-compose.consul.yml up -d` 启动本地单节点 Consul。
4. 使用仓库中的 `database/mysql/adnc.sql` 初始化微服务 Demo 数据库。
5. 构建 `src/Adnc.Microservices.sln`。本地端到端体验可按快速上手指南启动 Ocelot 网关以及 Admin、Maint、Cust API。

使用 `docker compose -f deploy/local/docker-compose.yml down` 停止共享依赖。
如果启动了 Consul，使用 `docker compose -f deploy/local/docker-compose.consul.yml down` 停止。

部署步骤见[快速 Docker 部署指南](../wiki/zh-cn/03-quickly-docker-deploy-zh)。

## 延伸阅读

- [ADNC 框架文档](../README_ZH)
- [Modulith Demo](modulith-zh)
