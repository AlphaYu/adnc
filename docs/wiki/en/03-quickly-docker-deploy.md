# ADNC Quick Docker Deployment Guide

[GitHub repository](https://github.com/alphayu/adnc)

## 1. System Requirements

1. Recommended server operating system: `Ubuntu 22.04`
2. `Docker` and `Docker Compose` must be installed on the server.

## 2. Upload the Files

- Upload the `adnc` directory to `/opt/adnc`, or clone the repository to `/opt/adnc`.

  > If you upload local files, run `Delete-BIN-OBJ-Folders.bat` before uploading to clean all `bin` and `obj` directories.

## 3. Create a Custom Docker Network

```bash
docker network create \
  --driver=bridge \
  --subnet=172.80.0.0/16 \
  --ip-range=172.80.5.0/24 \
  --gateway=172.80.5.254 \
  adnc_network_main
```

## 4. Start Middleware Containers

```bash
cd /opt/adnc/deploy/staging
docker compose up -d
```

The `docker-compose.yml` file performs the following tasks:

- Deploys the `Consul` cluster and initializes configuration.
- Deploys `MariaDB` and initializes the database.
- Deploys `Redis`.
- Deploys `RabbitMQ`.
- Deploys `Grafana` and `Loki`.
- Deploys `Nginx`.

After deployment, check container status with:

```bash
docker container ls
```

## 5. Install the .NET 10 SDK

```bash
apt-get update && \
apt-get install -y dotnet-sdk-10.0
```

## 6. Run the Deployment Script

```bash
cd /opt/adnc/deploy/staging
chmod +x deploy_all.sh
bash ./deploy_all.sh
```

`deploy_all.sh` publishes `Adnc.Microservices.sln` (which includes the Ocelot Gateway), then builds and starts the microservice and gateway containers.

## 7. Verify the Gateway and Microservices

- Visit `http://{server-ip}:8590`, open the Consul UI, and check whether the `admin`, `maint`, and `cust` services are registered successfully.
- Visit `http://{server-ip}:5000` to check whether the gateway is working properly.

## 8. Deploy the Front End

```bash
pnpm run build
```

- After the build succeeds, upload the files in the `dist` directory to `/opt/adnc/deploy/staging/adnc-nginx/html`.
- Visit `http://{server-ip}` and log in to check whether the system was deployed successfully.

## 9. Conclusion

At this point, `ADNC` has been deployed.

------
If you can help, welcome [star & fork](https://github.com/alphayu/adnc).
