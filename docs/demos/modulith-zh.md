# Modulith Demo

`src/Demos/Modulith` 使用一个 Host、一个进程、一个数据库 Provider 和一个共享 MariaDB 数据库演示模块化单体边界。

```plaintext
                              MODULITH ARCHITECTURE

┌──────────────────────────────┐       ┌────────────────────────────────┐
│      Adnc.Modulith.Host      │       │    Adnc.Modulith.Migrations    │
└───────────────┬──────────────┘       └────────────────────────────────┘
                │
                ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│                              BUSINESS MODULES                                │
│                                                                              │
│    ┌────────────────────┐  ┌────────────────────┐  ┌────────────────────┐    │
│    │      CUSTOMER      │  │      ORDERING      │  │       CATALOG      │    │
│    ├────────────────────┤  ├────────────────────┤  ├────────────────────┤    │
│    │ Application        │  │ Application        │  │ Application        │    │
│    │ Application.Contracts│ │Application.Contracts││ Application.Contracts│  │
│    │ Repository         │  │ Repository         │  │ Repository         │    │
│    └────────────────────┘  └────────────────────┘  └────────────────────┘    │
│                                                                              │
└───────────────────────────────────┬──────────────────────────────────────────┘
                                    │
                                    ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│                              SHARED SERVICES                                 │
│                                                                              │
│  Adnc.Shared.WebApi                                                          │
│  Adnc.Shared.Application                                                     │
│  Adnc.Shared.Application.Contracts                                           │
│  Adnc.Shared.Repository                                                      │
│  Adnc.Shared                                                                 │                             
└──────────────────────────────────────────────────────────────────────────────┘
```
## 模块与边界

- `Customer` 负责客户资料、余额与退款。
- `Catalog` 负责商品与库存。
- `Ordering` 负责订单及其状态流转。

Host 只依赖模块的应用契约和启动入口。应用服务不能直接引用其他模块的 Repository 或 Entity；模块间同步查询通过 Facade，跨模块写操作通过事件。架构测试负责检查这些边界。

所有模块共用一个 `AdncDbContext`。表名使用 `mod_<module>_<entity>` 前缀，数据库迁移集中在 `Migrations` 工程中。

## 下单 Saga

`CreateAsync` 会读取 Customer 和 Catalog 快照，记录下单时的价格和金额，然后发布 `OrderSubmittedEvent`。Customer 和 Catalog 分别处理事件，并发布确认或失败事件。

| 结果 | 订单状态 |
| --- | --- |
| 扣款和扣库存均确认 | `Completed` |
| 操作失败且需要撤销已成功的操作 | `Compensating`，补偿完成后为 `Compensated` |
| 操作失败且无需补偿 | `Failed` |

通过 `GET /api/ordering/orders/{id}` 查询订单，可查看失败原因和最近处理的事件。重复事件及补偿副作用均有幂等保护；订阅者异常会回滚事务并交由 CAP 重试。

## 交互 UI

Host 根路径 `/` 提供轻量英文页面，可创建客户、充值、创建商品、提交订单，并刷新余额和库存、轮询订单进度。库存不足且客户余额充足时，页面仍允许下单以便观察补偿流程；最终库存校验由 Catalog 执行。客户余额不足时，订单会在创建前被拒绝。创建库存为 `0` 的商品并下单，可以观察退款补偿流程。

CAP Dashboard 地址为 `/host/modulith/cap`。

## 本地启动

本地运行前置条件与命令见独立的 [Modulith 模块化单体快速开始](../modulith/quickstart-zh)。

## 构建与架构测试

在仓库根目录执行：

```powershell
dotnet build src/Adnc.Modulith.sln
dotnet test tests/Modulith.Architecture/Adnc.Modulith.ArchitectureTests.csproj
```

### MariaDB 端到端验收

设置 `ADNC_MODULITH_TEST_CONNECTION_STRING`，使用专用 MariaDB 账号，并确保连接串中的数据库名前缀为 `adnc_modulith_test_`，然后运行：

```powershell
dotnet test tests/Modulith.Acceptance/Adnc.Modulith.AcceptanceTests.csproj -v minimal
```

Fixture 会创建随机命名的临时数据库、应用迁移，并在结束时删除该临时库。这与上文初始化的开发数据库相互独立。数据库名不符合前缀要求时测试会拒绝执行；不要将开发数据库用于此测试。测试账号需要创建和删除数据库的权限，以及读取 `information_schema.innodb_trx` 的权限。

## 排障与恢复

- 先检查 `HealthCheckUrl` 配置的健康检查端点，确认 MariaDB、Redis 和 RabbitMQ 正常，再排查订单进度。
- 使用 `LastEventId` 和 `X-Correlation-Id` 查找对应日志。
- 订阅者异常会回滚数据库事务并交由 CAP 重试。
- `(EventId, TrackerName)` 唯一约束用于事件去重；退款与库存恢复还按 `OrderId` 做业务幂等。
- 订单发起补偿后会保持 `Compensating`，直到补偿完成；迟到事件不能将已补偿订单回退到 `Completed` 或 `Failed`。

微服务示例见[微服务 Demo](microservices-zh)，英文版见 [Modulith Demo (English)](modulith-en)。
