# Modulith 模块化单体快速开始

本指南以单个 Host 和进程运行模块化单体 Demo，与[微服务快速开始](../wiki/zh-cn/02-quickstart-zh)分开。

## 前置条件

- 安装仓库 `global.json` 指定的 .NET SDK 版本（.NET 10）。
- 安装 Docker Compose。

## 本地运行

以下命令均在仓库根目录执行。

1. 启动 MariaDB、Redis 和 RabbitMQ：

```powershell
docker compose -f deploy/local/docker-compose.yml up -d
```

2. 检查 `src/Demos/Modulith/Host/appsettings.Development.json` 中的连接字符串。默认配置使用 Compose 文件映射到本地的 MariaDB、Redis 和 RabbitMQ 端口。
3. 创建并应用 Modulith 数据库迁移：

```powershell
dotnet ef database update --project src/Demos/Modulith/Migrations/Adnc.Modulith.Migrations.csproj --startup-project src/Demos/Modulith/Host/Adnc.Modulith.Host.csproj --context AdncDbContext
```

4. 启动 Host：

```powershell
dotnet run --project src/Demos/Modulith/Host/Adnc.Modulith.Host.csproj
```

5. 手动访问 `https://localhost:56825` 或 `http://localhost:56826`，交互页面位于根路径 `/`。
6. 体验结束后停止本地依赖服务：

```powershell
docker compose -f deploy/local/docker-compose.yml down
```

模块边界、下单 Saga 和验收测试见 [Modulith Demo 指南](../demos/modulith-zh)。
