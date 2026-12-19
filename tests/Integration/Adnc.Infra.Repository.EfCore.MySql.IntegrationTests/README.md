# MySQL repository tests

This project contains MySQL provider integration tests. They are skipped unless `ADNC_MYSQL_TEST_CONNECTION_STRING` is set. Self-contained repository and unit-of-work tests using SQLite live in `Adnc.Infra.Repository.EfCore.UnitTests`.

Create a dedicated database named `adnc_infra_efcore_mysql_tests`, then set the connection string for the test process. For example, in PowerShell:

```powershell
$env:ADNC_MYSQL_TEST_CONNECTION_STRING = "Server=127.0.0.1;Port=3306;Database=adnc_infra_efcore_mysql_tests;User ID=<test-user>;Password=<test-password>"
dotnet test tests\Integration\Adnc.Infra.Repository.EfCore.MySql.IntegrationTests\Adnc.Infra.Repository.EfCore.MySql.IntegrationTests.csproj -v minimal
```

The fixture rejects any database with a different name. It initializes its model when the dedicated database is empty, refuses to use a non-empty database without `adnc_mysql_repository_test_entities`, and creates the dedicated bulk soft-delete test tables if missing. It clears rows from `adnc_mysql_repository_test_entities`, `adnc_bulk_audited_soft_test_entities`, and `adnc_bulk_soft_test_entities` before and after the integration tests, including soft-deleted rows.

The migration test uses a MySQL advisory lock, a temporary `adnc_mysql_migration_probe` table, and a uniquely named `adnc_mysql_test_history_<guid>` migration history table. It refuses to run if the probe table already exists and removes its temporary tables afterward; it never uses or rolls back the database's normal migration history. Interrupted runs may leave temporary tables that must be inspected and removed manually. The tests do not drop the database.

Run only one instance of this test suite against a given database at a time: the fixture clears the shared test tables, and its test serialization applies only within one test process. The repository integration test resolves the registered repository from dependency injection with the fixture's MySQL context.
