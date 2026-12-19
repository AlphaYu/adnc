# Redis caching integration tests

These tests require a running Redis instance. The connection is read from `appsettings.json` and can be overridden with `ADNC_TEST_REDIS_CONNECTION`.

Use an isolated test Redis database; tests exercise cache operations against Redis.

```powershell
dotnet test tests\Integration\Adnc.Infra.Redis.Caching.IntegrationTests\Adnc.Infra.Redis.Caching.IntegrationTests.csproj -v minimal
```
