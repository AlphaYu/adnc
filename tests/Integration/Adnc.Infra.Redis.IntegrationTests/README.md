# Redis integration tests

These tests require a running Redis instance. The connection is read from `appsettings.json` and can be overridden with `ADNC_TEST_REDIS_CONNECTION`.

Use an isolated test Redis database; tests create and clean up Redis keys.

```powershell
dotnet test tests\Integration\Adnc.Infra.Redis.IntegrationTests\Adnc.Infra.Redis.IntegrationTests.csproj -v minimal
```
