# ADNC Modulith 改造实施方案

> 状态说明：本文记录的是 Modulith 开始实施前的初始计划，不代表当前实现状态。当前可运行能力与端到端示例见 [Modulith Demo 指南](../demos/modulith-zh.md)；演进过程见 [演进记录](evolution-log.md)。

## 1. 目标

本轮改造目标是在保持 **ADNC 现有代码风格、目录组织方式、分层约定** 不变的前提下，新建一条独立的 Modulith 演进线，用于承载模块化单体架构实验与后续迭代。

本轮以**搭建骨架并保证编译通过**为目标，不要求应用可启动，不要求数据库可运行，也不要求宿主级 EF Core 聚合能力在这一轮完全落地。

## 2. 命名与目录约定

- **目录**：`src\Demos\Modulith\`
- **解决方案**：`src\Adnc.Modulith.sln`

说明：

- 命名统一使用 **Modulith**，不再混用 `Monolith`。
- 新目录与新解决方案用于承载模块化单体版本，不直接污染现有 `src\Demos\Microservices` 微服务示例。

## 3. 架构选择

当前明确采用：

- **方案 A：单库 + 单 provider + 单 DbContext**

选择该方案的原因：

- 更符合模块化单体的默认实现路径
- 基础设施复杂度最低
- 与当前 ADNC 去 keyed、去模块路由式注册后的收敛方向一致
- 便于先稳定宿主与模块边界，再逐步处理 EF Core 聚合与后续演进

## 4. 本轮实施范围

本轮只完成以下内容：

1. 新建 `src\Demos\Modulith\`
2. 新建 `src\Adnc.Modulith.sln`
3. 在新 solution 中引入 `Infrastructures`、`ServiceShared` 相关工程
4. 在 `src\ServiceShared\Application\Registrar\` 下新增 Modulith 专用 registrar 扩展文件
5. 在 `src\Demos\Modulith\` 下搭建 3 个业务模块、1 个 Host、1 个迁移工程的基础骨架
6. 保证以上工程可以加入 solution 并编译通过

本轮**不做**以下事项：

- 不要求程序可以启动
- 不要求数据库连接可用
- 不要求迁移实际可执行
- 不要求宿主级 EF Core 聚合能力完全实现
- 不要求模块间完整业务闭环跑通

## 5. 项目结构

### 5.1 模块划分

本轮固定为以下三个业务模块：

- `Customer`
- `Catalog`
- `Ordering`

### 5.2 每个业务模块的工程结构

每个业务模块包含以下三个独立工程：

- `Application`
- `Application.Contracts`
- `Repository`

参考结构如下：

```text
Xxx/
├── Application/
│   ├── Services/
│   ├── Validators/
│   ├── Subscribers/
│   ├── MapperProfile.cs
│   └── AppRegistrar.cs
├── Application.Contracts/
│   ├── Dtos/
│   ├── Events/
│   └── Interfaces/
└── Repository/
    ├── Entities/
    │   └── Config/
    └── ModelConfigurationContributor.cs
```

### 5.3 Host 与迁移工程

除三个业务模块外，再新增：

- 一个 `Host` 工程
- 一个数据库迁移工程

`Host` 结构参考如下：

```text
Host/
├── Controllers/
├── Filters/
├── Consts.cs
├── ApiRegistrar.cs
├── MiddlewareRegistrar.cs
├── Program.cs
└── appsettings*.json
```

迁移工程为整个 Modulith 的**唯一迁移入口**，不在每个模块内单独建立 `Migrations`。

## 6. 注册与启动约定

### 6.1 Host 作为唯一入口

Modulith 模式下，`Host` 是唯一启动入口。

- `Host\Program.cs` 继续沿用现有 ADNC 服务启动模式
- 保持 `ServiceInfo`、`AddConfiguration(...)`、`AddAdnc(...)`、`UseAdnc()`、`ChangeThreadPoolSettings()`、`UseRegistrationCenter()` 这套启动约定不变
- `Host\MiddlewareRegistrar.cs` 也继续沿用现有 ADNC 的中间件注册风格与组织方式
- Modulith Host 不单独设计新的中间件编排模型，优先复用 ADNC 既有 middleware registrar 模式
- Modulith 场景下只在 Host 的 registrar 编排层承载模块化差异，不单独设计新的 Program 启动模板
- `Host\ApiRegistrar` 作为唯一入口 registrar
- `Customer`、`Catalog`、`Ordering` 的 `AppRegistrar` 由 `Host\ApiRegistrar` **手动实例化并调用**
- 模块自己的 `AppRegistrar` **不走自动发现**

### 6.2 新增 Modulith registrar 扩展

在以下目录新增文件：

- `src\ServiceShared\Application\Registrar\AbstractAppRegistrar.Modulith.cs`

建议职责：

- 提供 Modulith 场景下的默认应用层注册入口
- 在命名和组织方式上保持与 ADNC 现有 partial registrar 文件风格一致

本轮目标是先把 Modulith 专用注册骨架搭起来，**保证编译通过**。

### 6.3 EF Core 改造边界

本轮暂不要求完成宿主级 EF Core 聚合设计落地。

当前阶段只做：

- 搭出 Modulith 场景下的注册入口
- 为后续宿主聚合 EF Core 预留扩展位置

后续阶段再继续处理：

- 模块级 `ModelConfigurationContributor` 聚合
- 宿主级 `DbContext` 统一注册
- 宿主级 `IUnitOfWork` 与迁移程序集统一决策

## 7. 业务边界约定

### 7.1 Customer

负责：

- 客户资料
- 余额
- 充值
- 发起下单请求

说明：

- “发起下单”可以从 Customer 模块暴露应用服务入口
- 但订单写模型与订单数据所有权仍应归 `Ordering`

### 7.2 Catalog

负责：

- 商品
- 分类
- 商品基础展示信息
- 价格相关信息来源

### 7.3 Ordering

负责：

- 订单
- 订单项
- 下单
- 取消
- 订单状态流转

## 8. 模块间协作约定

### 8.1 总原则

- **跨模块读操作**：允许进程内同步调用
- **跨模块写操作**：统一通过 `Adnc.Infra.EventBus`

补充约定：

- 模块间同步读优先通过**模块公开读接口**完成
- 不默认把完整应用服务接口直接作为跨模块调用边界
- 写模型仍归各模块自己的应用服务或领域服务维护

### 8.2 事件定义与订阅位置

- **事件定义位置**：各模块 `Application.Contracts\Events`
- **事件订阅实现位置**：各模块 `Application\Subscribers`

### 8.3 事件发起端模式

事件发起端参考现有 `src\Demos\Microservices\Cust` 的实现模式：

1. 在应用服务或领域服务中注入 `IEventPublisher`
2. 先完成本地数据写入
3. 再构造强类型事件对象
4. 最后通过 `eventPublisher.PublishAsync(...)` 发布事件

默认约定：

- 使用 `IEventPublisher`
- 事件主题默认采用 `typeof(T).Name`
- 事件中包含必要的业务主键与来源信息，例如 `EventSource`

### 8.4 事件消费端模式

事件消费端参考现有 `src\Demos\Microservices\Cust\Api\Application\Subscribers\`：

- 使用 `ICapSubscribe`
- 使用 `IMessageTracker<EventTracker>`
- 使用 `IUnitOfWork`
- 在订阅者内部通过 `tracker.TryAcquireAsync(...)` 做消费侧幂等控制

本轮不重新设计新的事件幂等模型，直接沿用 ADNC 已有模式。

## 9. 代码风格前提

Modulith 方案下的所有代码和目录组织，都必须保持与 ADNC 现有风格一致，包括但不限于：

- 分层方式
- 项目命名
- registrar 组织方式
- `Application / Contracts / Repository` 分层
- `ApiRegistrar / MiddlewareRegistrar / Program` 启动结构

不引入一套独立于 ADNC 之外的新风格。

## 10. 当前阶段验收标准

本轮完成后，以以下标准作为验收基线：

1. `src\Adnc.Modulith.sln` 已创建
2. `src\Demos\Modulith\` 目录结构已建立
3. `Customer`、`Catalog`、`Ordering`、`Host`、迁移工程骨架已创建
4. `AbstractAppRegistrar.Modulith.cs` 已创建
5. Host 可以手动编排三个模块的 `AppRegistrar`
6. 解决方案整体可以编译通过

不以运行效果作为当前阶段验收条件。
