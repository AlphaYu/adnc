# Web API health check tests

Run the unit tests with:

```powershell
dotnet test tests\Adnc.Shared.WebApi.Tests\Adnc.Shared.WebApi.Tests.csproj -v minimal
```

RabbitMQ integration tests are skipped unless `ADNC_RABBITMQ_TEST_HOST` is set. To enable them, also set `ADNC_RABBITMQ_TEST_PORT`, `ADNC_RABBITMQ_TEST_USER`, `ADNC_RABBITMQ_TEST_PASSWORD`, and `ADNC_RABBITMQ_TEST_VHOST`. Set the host to a single hostname or IP address; the tests also exercise a list of endpoints. Use a dedicated test account; the tests open and close connections and do not create or modify queues.

MySQL, Redis and SQL Server integration tests are enabled independently by setting `ADNC_MYSQL_TEST_CONNECTION_STRING`, `ADNC_REDIS_TEST_CONNECTION_STRING` and `ADNC_SQLSERVER_TEST_CONNECTION_STRING`, respectively. The checks only connect and run `SELECT 1` or Redis `PING`; they do not modify data. Without the relevant variable, each integration test is skipped.
