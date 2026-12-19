namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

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
