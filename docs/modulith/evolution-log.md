# ADNC Modulith 演进记录

## 阶段 1：确定方向与命名

- 明确采用 **单库 + 单 provider + 单 DbContext**
- 新建 `src\Demos\Modulith\`
- 新建 `src\Adnc.Modulith.sln`
- 保持整体代码风格、目录结构、启动方式与 ADNC 现有项目一致

## 阶段 2：搭建基础骨架

- 新增 `Customer`、`Catalog`、`Ordering` 三个业务模块
- 新增 `Host` 与 `Migrations` 工程
- `Host\ApiRegistrar` 手动编排模块 `AppRegistrar`
- `Host\Program.cs` 与 `Host\MiddlewareRegistrar.cs` 沿用 ADNC 既有模式

## 阶段 3：建立 Modulith 默认注册入口

- 新增 `AbstractAppRegistrar.Modulith.cs`
- 模块 `AppRegistrar` 改走 `AddApplicaitonModulith()`
- 保留 ADNC 的 Redis、Caching、Dapper、EF Core、CAP、Validator、AutoMapper 等既有能力

## 阶段 4：EF Core 聚合兼容改造

- `IEntityInfo` 从“单实现生效”调整为“可注册多个实现”
- `AdncDbContext` 保留原有单 `IEntityInfo` 构造函数
- 同时新增 `IEnumerable<IEntityInfo>` 聚合构造函数，供 Modulith 场景使用
- Modulith 默认迁移程序集切换到宿主级 `*.Migrations`

这一阶段的目标是：

- **对旧微服务架构零侵入**
- **对 Modulith 多模块单 DbContext 场景增量生效**

## 阶段 5：打通第一条真实业务链

已落地链路：

1. `Ordering` 创建订单前，同步读取 `Customer` 与 `Catalog`
2. 校验客户存在、商品存在、余额足够
3. 订单落库时记录 `UnitPrice` 与 `TotalAmount` 快照
4. 发布 `OrderSubmittedEvent`
5. `Customer` 订阅事件后异步扣减余额并写入交易流水

这条链验证了 Modulith 当前采用的协作原则：

- **同步读：进程内调用**
- **异步写：CAP 事件 + tracker 幂等 + UoW 事务**

## 阶段 6：收敛模块同步读边界

在第一条链跑通后，开始进一步收敛模块边界：

- 新增 `ICustomerReadService`
- 新增 `ICatalogReadService`
- `CustomerAppService` / `CatalogAppService` 同时实现各自的读接口
- `Ordering` 不再依赖完整写服务接口，而是依赖模块公开读接口

这一阶段的目的不是增加功能，而是把“能跑”的链路继续收敛成“有边界”的链路，避免模块之间直接依赖完整应用服务面，导致后续职责扩散。

## 阶段 7：补齐第三个模块的异步写协作

- `Catalog` 的 `Product` 增加 `Stock`
- 创建商品时可以初始化库存
- `Catalog` 新增 `OrderSubmittedEventSubscriber`
- 在订单事件到达后异步扣减库存

这样三模块都参与到了同一条订单链路中：

- `Ordering` 负责订单写模型
- `Customer` 负责资金扣减
- `Catalog` 负责库存扣减

这一阶段让 Modulith 演示样例从“单条事件链”提升为“多模块共同消费同一业务事实”的形态，更接近后续可用于讲解的真实模块协作模型。

## 阶段 8：补上订单回执闭环

- `Customer` 在扣减余额成功后发布 `CustomerBalanceDebitedEvent`
- `Catalog` 在扣减库存成功后发布 `ProductStockDeductedEvent`
- `Ordering` 订阅两个确认事件，并推进订单状态

当前订单状态推进规则：

- 初始创建后为 `Submitted`
- 收到客户扣款确认后更新为 `CustomerConfirmed`
- 收到库存扣减确认后更新为 `CatalogConfirmed`
- 当两边都确认完成后，更新为 `Completed`

这一阶段的意义在于：Modulith 示例不再只有“主事件 + 下游处理”，而是进一步具备了**主模块汇总下游处理结果并回写自身状态**的能力，更接近真实业务系统中的最终一致性闭环。

## 阶段 9：补偿事务链路

结合 CAP 关于补偿事务的思路，在当前“一条主事件、多模块消费”的模型下，采用了**显式失败回执 + 显式补偿请求 + 显式补偿完成回执**的方式实现补偿，而不是直接使用 `callbackName`。

新增的关键消息流包括：

- `CustomerBalanceDebitFailedEvent`
- `ProductStockDeductFailedEvent`
- `CustomerBalanceRefundRequestedEvent`
- `ProductStockRestoreRequestedEvent`
- `CustomerBalanceRefundedEvent`
- `ProductStockRestoredEvent`

补偿逻辑要点：

- 下游业务失败时，不直接依赖重试兜底，而是回发失败事件
- `Ordering` 根据失败事件判断是否需要发起反向补偿
- `Customer` / `Catalog` 收到补偿请求后执行退款或回库存
- `Ordering` 再根据补偿完成事件把订单推进到 `Failed` 或 `Compensated` 终态

这一阶段让 Modulith 示例开始具备“成功链路”和“失败补偿链路”两个层面的演示价值，后续可以用来详细说明 CAP 在单体模块化架构中的最终一致性建模方式。

## 阶段 10：宿主级迁移与运行验证

- 为 `Host` 补齐 EF Core 设计时依赖
- 调整 `Migrations` 与 `Host` 的项目依赖方向，确保宿主能正确加载迁移程序集
- 生成并应用 `Adnc.Modulith.Migrations` 的首个初始化迁移
- 把 `AdncDbContext` 的 provider 注册切换为显式工厂，保留兼容构造函数同时消除设计时二义性

这一阶段的意义在于：Modulith 不再只是“能编译”的骨架，而是开始具备真实数据库初始化与宿主运行能力。

## 阶段 11：修正单宿主下的 CAP 消费组语义

- 在 Host 演示接口上增加方法级 `[AllowAnonymous]`，消除宿主级调用验证对登录态的依赖
- 为 `Customer`、`Catalog`、`Ordering` 三个模块分别新增 `Application\Subscribers\GroupConsts.cs`
- 所有 subscriber 显式指定模块级 `Group`

这一步修复了单宿主 Modulith 下最关键的事件分发偏差：原先多个模块订阅同一事件时，会因为落入同一个默认 group 而退化成竞争消费；显式分组后，恢复为模块级 fan-out。

## 阶段 12：完成宿主级成功链与补偿链验证

已验证链路：

1. 成功链：创建客户 -> 充值 -> 创建商品 -> 下单 -> 订单状态推进到 `Completed`
2. 补偿链：创建客户 -> 充值 -> 创建低库存商品 -> 下单 -> 库存扣减失败 -> 订单状态推进到 `Compensated`

验证结果说明：

- 成功链下，`CustomerConfirmed = true`、`CatalogConfirmed = true`，订单终态为 `Completed`
- 补偿链下，`CustomerConfirmed = true`、`CatalogFailed = true`、`CustomerCompensated = true`，客户余额恢复，订单终态为 `Compensated`

这一阶段说明当前 Modulith 样例已经从“架构草图”推进到“可以演示真实业务闭环”的状态，后续可以继续围绕配置收口与模块通信方式内聚做下一轮演进。

## 阶段 13：收口 Host 配置面

- 删除 `Host\appsettings.Development.json` 中当前 `console` 日志容器并不会使用到的 `Loki` 节点
- 删除当前样例未使用的 `SSOAuthentication`
- 删除 `Host\appsettings.json` 中冗余的 `RegisterType` 与 `Description`

保留项说明：

- `Mysql`：模块主库
- `RabbitMq`：CAP 事件总线
- `Redis` / `Caching`：ID 生成与缓存基础设施
- `JWT`：虽然演示接口已加 `[AllowAnonymous]`，但宿主仍沿用 ADNC 默认认证注册，因此该节点仍保留
- `SysLogDb`：当前 `LogConsumersHostedService` 启动时会读取该节点并把操作日志、登录日志写入数据库，因此暂不能删除

这一阶段的目标不是“删得越多越好”，而是把配置收口到**当前样例真实依赖的最小集合**，避免 Modulith Host 继续携带与演示链路无关的噪声配置。

## 阶段 14：盘点并收口当前模块边界

盘点结果：

- 当前 `src/Demos/Modulith` 中已经不存在 Refit / gRPC 这类跨进程远程调用残留
- `Ordering -> Customer`、`Ordering -> Catalog` 的同步读取，已经通过 `ICustomerReadService`、`ICatalogReadService` 以进程内接口调用完成
- 跨模块写协作仍统一走 CAP 事件总线，这一部分保留为当前 Modulith 样例的默认写边界

在盘点过程中进一步收口了两条无实际消费者的“伪远程边界”：

- 删除 `CustomerRechargedEvent`
- 删除 `ProductCreatedEvent`

同时移除了对应的无效发布逻辑：

- `CustomerAppService.RechargeAsync(...)` 不再发布无人消费的充值事件
- `CatalogAppService.CreateAsync(...)` 不再发布无人消费的商品创建事件

这一阶段的意义在于：Modulith 示例的模块边界开始从“沿用微服务习惯性发事件”收敛为“只有在确实存在跨模块写协作时才发事件”，避免事件总线沦为无意义的样例噪声。

## 阶段 15：把 EF Core 注册权上收给 Host

这一阶段针对的不是功能缺陷，而是注册语义不够清晰的问题。

在此前实现中：

- 各模块 `AppRegistrar` 都会调用 `AddApplicaitonModulith()`
- `AddEfCoreMySqlModule(...)` 仍然沿用“首个调用者完成 `DbContext` / `IUnitOfWork` / provider 注册，后续调用者只补充 `IEntityInfo`”的模式

虽然运行上已经可用，但语义上仍然带有“谁先注册谁生效”的隐性约束。

这一阶段的调整包括：

- 新增 `AddEfCoreMySqlInfrastructure(...)` / `AddEfCoreSqlServerInfrastructure(...)`
- 把 provider、`AdncDbContext`、`IUnitOfWork` 的基础设施注册从“模块注册”拆成“宿主注册”
- 新增 `AddModulithEfCore(...)`，由 `Host\ApiRegistrar` 显式调用一次
- 模块 `AddApplicaitonModulith()` 不再负责 provider 注册，只继续贡献各自的 `EntityInfo` 与通用应用层服务

调整后的语义变为：

- **Host 决定数据库拓扑**
- **Host 决定唯一的 provider / DbContext / UoW**
- **模块只负责贡献自己的模型与业务能力**

这一阶段完成后，Modulith 的 EF 组合方式才真正从“可运行的兼容实现”收敛为“宿主显式聚合”的清晰模型。
