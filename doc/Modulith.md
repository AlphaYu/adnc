# Modulith Demo

## 目标

`ModulithDemo` 使用一个进程、一个数据库 Provider 和一个共享数据库演示模块化单体边界。

模块包括：

- `Customer`
- `Catalog`
- `Ordering`

## 模块边界

- Host 只允许依赖模块的 Application.Contracts 和模块启动入口。
- AppService 不允许直接引用其他模块的 Repository 或 Entity。
- 模块间同步查询通过 Facade；跨模块写操作通过事件。
- Repository 和 Entity 不得跨模块引用。
- 订阅者入口必须薄封装并通过统一事务基类处理幂等和回滚。

架构测试负责阻止这些边界被破坏。

## 数据库与迁移

- 所有模块共用一个 `AdncDbContext` 和 MySQL 数据库。
- 每个模块的表使用独立的 `mod_<module>_<entity>` 前缀。
- `Migrations` 项目负责集中生成和应用数据库迁移。
- 未来拆分微服务时，模块迁移和表前缀是后续物理拆库的边界依据。

## 下单 Saga

`CreateAsync` 同时检查 Customer 和 Catalog 快照，创建 Order 后发布 `OrderSubmittedEvent`。

Customer 和 Catalog 分别扣减余额或库存，并发布确认或失败事件。

- 两个确认事件到达后，Order 进入 `Completed`。
- 任一确认事件与另一失败事件到达后，Order 进入 `Compensating`。
- 补偿完成事件到达后，Order 进入 `Compensated`。
- 无需补偿且任一操作失败时，Order 进入 `Failed`。

所有结果和补偿进度都可以通过 `GET /api/ordering/orders/{id}` 查询。

返回结果还包含：

- `CustomerFailureReason`
- `CatalogFailureReason`
- `LastEventId`
- `LastEventName`

这些字段用于定位 Saga 的最新失败原因、补偿进度和最近处理事件。

## 本地启动

需要 MySQL、Redis 和 RabbitMQ。以仓库根目录为工作目录执行：

```powershell
dotnet build src\Adnc.Modulith.sln
dotnet test src\Adnc.Modulith.sln
```

本地基础设施端口、账号和数据库配置以 `src\ModulithDemo\Host\appsettings.Development.json` 为准。

MySQL 端到端验收测试必须显式提供专用测试连接串：

```powershell
$env:ADNC_MODULITH_TEST_CONNECTION_STRING = "Server=127.0.0.1;Port=13308;Database=adnc_modulith_test;User ID=<user>;Password=<password>;"
dotnet test tests\Modulith.Acceptance\Adnc.Modulith.AcceptanceTests.csproj -v minimal
```

Fixture 会拒绝非 `adnc_modulith_test` 前缀的数据库名，并基于该连接串创建随机命名的临时数据库、应用迁移，结束后删除临时库；不会使用或清空开发库。连接用户需要创建/删除数据库的权限，以及读取 `information_schema.innodb_trx` 的权限。未设置连接串时，这组测试会跳过。

使用仓库根目录下的容器编排启动或停止基础设施：

```powershell
docker compose -f docker-compose.modulith.yml up -d
docker compose -f docker-compose.modulith.yml ps
docker compose -f docker-compose.modulith.yml down
```

## 运行与排障

- 所有 HTTP 响应会返回 `X-Correlation-Id`；调用方可传入该请求头关联跨模块日志。
- 共享配置中的 `HealthCheckUrl` 返回 MySQL、Redis 和 RabbitMQ 的健康状态。
- RabbitMQ 管理端为 `http://127.0.0.1:15672`，默认账号为 `admin` / `football`。
- 排查订单时先调用 `GET /api/ordering/orders/{id}`，再按 `LastEventId` 与 `X-Correlation-Id` 搜索日志。
- Host 重启后先确认基础设施健康，再观察现有订单是否通过 CAP 重试收敛。

## 故障恢复

- 重复事件由 `EventTracker` 的 `(EventId, TrackerName)` 唯一约束和订阅者事务共同去重。
- 客户退款和商品库存恢复另按 `OrderId` 做业务幂等；即使重试产生不同事件 ID，同一订单的副作用也只执行一次。
- 应用包含补偿幂等迁移 `AddCompensationIdempotency` 后，再启动使用该版本的 Host。
- 订阅者异常会回滚数据库事务并交给 CAP 重试。
- Host 重启后，应先确认 RabbitMQ、Redis、MySQL 与迁移状态，再观察已有订单的状态收敛。
- 通过 `GET /api/ordering/orders/{id}` 可查看失败原因、补偿请求、补偿完成和最近事件。
- 补偿截止时间从首次发出补偿请求起算 30 分钟，不因后续补偿请求或手动重试延长；超时用于状态观察，不禁止手动重试。可通过 `POST /api/ordering/orders/{id}/retry-compensations` 重发未完成补偿。
- 订单响应包含 `SagaTrace`、补偿重试次数、最近重试时间和超时状态。
- MySQL 端到端验收覆盖消息处理中途重启 Host 后的 CAP 重投与订单收敛，以及退款、库存恢复和补偿确认事件以相同 `EventId` 重投时的数据库去重。

## 后续待办与风险

- **事件乱序覆盖**：现有测试覆盖部分状态转换，但尚未确定性覆盖确认/失败事件的关键顺序组合及其补偿行为。
- **补偿超时语义**：明确手动重试是否只能在超时后调用，以及重试是否重置超时窗口；目前缺少对应行为测试。
- **完整验收基线**：修正 .NET 目标版本路径后，重新运行完整解决方案测试与 CI 工作流，确认真实基础设施下的 Saga 收敛行为。

## 微服务拆分路线

1. 保持模块 API 和事件契约不变，先拆部署进程，不拆数据库。
2. 按模块导出独立迁移程序集，并移除模块间数据库外键与实体引用。
3. 按 `Customer`、`Catalog`、`Ordering` 顺序拆库或表组，保留每次迁移的回滚脚本。
4. 将模块间同步查询 Facade 替换为 RPC 或 HTTP Client。
5. 将模块间补偿与确认事件迁移到独立交换机，并保留原事件契约版本兼容期。
6. 最后拆基础设施：独立 Redis、RabbitMQ、配置中心和健康检查。
