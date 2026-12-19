# Test projects

Test projects are grouped by test purpose:

| Directory | Purpose |
| --- | --- |
| `Unit` | Fast, self-contained tests that do not require externally managed services. In-memory SQLite is used where relational behavior matters. |
| `Integration` | Tests that verify integrations with real services or providers. Required services and connection settings are documented in the relevant project README. |
| `Architecture` | Tests for project dependency rules and architectural boundaries. |
| `Acceptance` | End-to-end business scenarios that run the application with its infrastructure. |
| `Support` | Shared test fixtures and helper programs; these are not test suites. |

Run a category with its solution:

```powershell
dotnet test tests\Adnc.UnitTests.sln -v minimal
dotnet test tests\Adnc.IntegrationTests.sln -v minimal
dotnet test tests\Adnc.ArchitectureTests.sln -v minimal
dotnet test tests\Adnc.AcceptanceTests.sln -v minimal
```

## Unit test configuration

Unit tests do not require environment variables or externally managed services. Tests that need relational behavior use in-memory SQLite; other configuration-dependent tests supply in-memory settings or test doubles. Run them directly:

```powershell
dotnet test tests\Adnc.UnitTests.sln -v minimal
```

## Integration test configuration

The Redis and MySQL integration projects need reachable services. Set connection strings in the same PowerShell session that runs `dotnet test`; these environment variables override the Redis test projects' `appsettings.json` values.

```powershell
# Used by both Redis integration projects; use a Redis instance/database isolated for tests.
$env:ADNC_TEST_REDIS_CONNECTION = "127.0.0.1:6379,defaultDatabase=15,ssl=false,connectTimeout=4000"

# Used by the MySQL repository and CAP EventBus integration projects.
$env:ADNC_MYSQL_TEST_CONNECTION_STRING = "Server=127.0.0.1;Port=3306;Database=adnc_infra_efcore_mysql_tests;User ID=<test-user>;Password=<test-password>"

dotnet test tests\Adnc.IntegrationTests.sln -v minimal
```

The MySQL projects require the dedicated database `adnc_infra_efcore_mysql_tests` and an account permitted to create/drop tables and perform the test operations. The repository tests clear rows from their dedicated test tables; the CAP tests create and drop uniquely named test tables. The CAP tests use an in-memory dispatcher and do not require RabbitMQ. Do not use a development or production database, and run only one copy of the MySQL repository test project against a given database at a time. MySQL tests are skipped when the connection variable is unset. Redis suites require Redis to be reachable; use `ADNC_TEST_REDIS_CONNECTION` rather than relying on the checked-in defaults when those do not point to your test instance.

`Adnc.Shared.WebApi.IntegrationTests` also contains optional connectivity checks. Each check runs only when its variables are set: MySQL uses `ADNC_MYSQL_TEST_CONNECTION_STRING`, Redis uses `ADNC_REDIS_TEST_CONNECTION_STRING`, and SQL Server uses `ADNC_SQLSERVER_TEST_CONNECTION_STRING`. These checks only connect and run `SELECT 1` or Redis `PING`.

RabbitMQ checks in the same project are optional. Set all of the following to enable them; the host should be one hostname or IP address:

```powershell
$env:ADNC_RABBITMQ_TEST_HOST = "localhost"
$env:ADNC_RABBITMQ_TEST_PORT = "5672"
$env:ADNC_RABBITMQ_TEST_USER = "<test-user>"
$env:ADNC_RABBITMQ_TEST_PASSWORD = "<test-password>"
$env:ADNC_RABBITMQ_TEST_VHOST = "/"

dotnet test tests\Integration\Adnc.Shared.WebApi.IntegrationTests\Adnc.Shared.WebApi.IntegrationTests.csproj -v minimal
```

The RabbitMQ checks open and close connections but do not create or modify queues. Without the relevant optional variables, these connectivity checks are skipped.

The Modulith acceptance tests require MariaDB and RabbitMQ. RabbitMQ settings are read from `src\Demos\Modulith\Host\appsettings.Development.json`. In PowerShell, set the MariaDB connection string for the current session before running them:

```powershell
$env:ADNC_MODULITH_TEST_CONNECTION_STRING = "Server=localhost;Port=3306;Database=adnc_modulith_test_base;User ID=<test-user>;Password=<test-password>"
dotnet test tests\Adnc.AcceptanceTests.sln -v minimal
```

Use a dedicated test account with permission to create and drop databases and read `information_schema.innodb_trx`. The database name in the connection string must start with `adnc_modulith_test_`; the fixture creates and drops a uniquely named temporary database. Without this environment variable, the Modulith acceptance tests are skipped. Do not commit credentials to the repository.

Run the complete test-project set with:

```powershell
dotnet test src\Adnc.Tests.sln -v minimal
```
