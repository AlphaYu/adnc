namespace Adnc.Infra.Repository.EfCore.MySql.Tests;

public sealed class MySqlIntegrationFactAttribute : FactAttribute
{
    public MySqlIntegrationFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(TestDefaults.MySqlIntegrationConnectionString))
        {
            Skip = $"Set {TestDefaults.MySqlIntegrationConnectionStringEnvironmentVariable} to run MySQL integration tests.";
        }
    }
}
