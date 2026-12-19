namespace Adnc.Infra.EventBus.MySql.IntegrationTests;

public sealed class DatabaseGuardTests
{
    [Fact]
    public void Accepts_dedicated_test_database()
    {
        CapMySqlIntegrationTests.EnsureDedicatedDatabase("Server=localhost;Database=adnc_infra_efcore_mysql_tests");
    }

    [Theory]
    [InlineData("Server=localhost;Database=production")]
    [InlineData("Server=localhost")]
    public void Rejects_other_databases(string connectionString)
    {
        Assert.Throws<InvalidOperationException>(() => CapMySqlIntegrationTests.EnsureDedicatedDatabase(connectionString));
    }
}
