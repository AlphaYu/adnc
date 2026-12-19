# Shared Web API integration tests

Run the integration tests with:

```powershell
dotnet test tests\Integration\Adnc.Shared.WebApi.IntegrationTests\Adnc.Shared.WebApi.IntegrationTests.csproj -v minimal
```

RabbitMQ tests are skipped unless `ADNC_RABBITMQ_TEST_HOST` is set. To enable them, also set `ADNC_RABBITMQ_TEST_PORT`, `ADNC_RABBITMQ_TEST_USER`, `ADNC_RABBITMQ_TEST_PASSWORD`, and `ADNC_RABBITMQ_TEST_VHOST`. Set the host to a single hostname or IP address; the tests also exercise a list of endpoints. Use a dedicated test account; the tests open and close connections and do not create or modify queues.

MySQL, Redis and SQL Server tests are enabled independently by setting `ADNC_MYSQL_TEST_CONNECTION_STRING`, `ADNC_REDIS_TEST_CONNECTION_STRING` and `ADNC_SQLSERVER_TEST_CONNECTION_STRING`, respectively. The checks only connect and run `SELECT 1` or Redis `PING`; they do not modify data. Without the relevant variable, each integration test is skipped.
