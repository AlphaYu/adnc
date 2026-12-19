# CAP MySQL transaction integration tests

These tests exercise `Adnc.Infra.EventBus.Cap` with the `Adnc.Infra.EventBus` contracts and `MySqlUnitOfWork`, using the real CAP publisher and MySQL storage. They verify that business rows and CAP outbox records commit or roll back together. The dispatcher is replaced with an in-memory recorder; no message broker is started, and delivery or consumption is not tested.

Create the dedicated `adnc_infra_efcore_mysql_tests` database and configure a connection with permissions to create and drop tables:

```powershell
$env:ADNC_MYSQL_TEST_CONNECTION_STRING = "Server=127.0.0.1;Port=3306;Database=adnc_infra_efcore_mysql_tests;User ID=<test-user>;Password=<password>"
dotnet test tests\Integration\Adnc.Infra.EventBus.MySql.IntegrationTests\Adnc.Infra.EventBus.MySql.IntegrationTests.csproj -v minimal
```

Integration tests skip when the variable is absent and reject any other database name. Each test creates uniquely named `adnc_cap_business_<guid>` and `adnc_cap_test_<guid>.*` tables and drops only those tables during cleanup. If a test process is interrupted, its temporary tables may need manual removal after inspection. No production CAP tables, normal migration history, or databases are dropped.
