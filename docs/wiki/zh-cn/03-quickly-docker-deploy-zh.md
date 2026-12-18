# ADNC 快速 Docker 部署指南

[GitHub 仓库地址](https://github.com/alphayu/adnc)

## 1. 系统要求

1. 推荐服务器操作系统：`Ubuntu 22.04`
2. 服务器需预先安装 `Docker` 与 `Docker Compose`

## 2. 上传文件

- 将 `adnc` 目录上传到 `/opt/adnc`，或将仓库克隆到 `/opt/adnc`。

  > 如果选择上传本地文件，上传前请先执行 `Delete-BIN-OBJ-Folders.bat`，清理所有 `bin` 和 `obj` 目录。

## 3. 创建自定义 Docker 网络

```bash
docker network create \
  --driver=bridge \
  --subnet=172.80.0.0/16 \
  --ip-range=172.80.5.0/24 \
  --gateway=172.80.5.254 \
  adnc_network_main
```

## 4. 启动中间件容器

```bash
cd /opt/adnc/deploy/staging
docker compose up -d
```

`docker-compose.yml` 文件将完成以下操作：

- 部署 `Consul` 集群并初始化配置信息
- 部署 `MariaDB` 并初始化数据库
- 部署 `Redis`
- 部署 `RabbitMQ`
- 部署 `Grafana`、`Loki`
- 部署 `Nginx`

部署完成后，可通过以下命令检查容器运行状态：

```bash
docker container ls
```

## 5. 安装 .NET 10 SDK

```bash
apt-get update && \
apt-get install -y dotnet-sdk-10.0
```

## 6. 执行部署脚本

```bash
cd /opt/adnc/deploy/staging
chmod +x deploy_all.sh
bash ./deploy_all.sh
```

`deploy_all.sh` 会发布 `Adnc.Microservices.sln`（其中已包含 Ocelot Gateway），然后构建并启动微服务与网关容器。

## 7. 验证网关与微服务

- 访问 `http://{服务器IP}:8590` 打开 Consul UI，检查 `admin`、`maint`、`cust` 服务是否注册成功。
- 访问 `http://{服务器IP}:5000` 检查网关是否正常工作。

## 8. 部署前端

```bash
pnpm run build
```

- `build` 成功后，将 `dist` 目录内的文件上传到 `/opt/adnc/deploy/staging/adnc-nginx/html` 目录。
- 访问 `http://{服务器IP}` 并登录，检查系统是否部署成功。

------

## 9. 结语

至此，`ADNC` 已完成部署。

----

如有帮助，欢迎 [star & fork](https://github.com/alphayu/adnc)。
