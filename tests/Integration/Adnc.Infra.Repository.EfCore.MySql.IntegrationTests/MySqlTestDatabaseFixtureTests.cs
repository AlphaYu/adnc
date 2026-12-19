namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

public class MySqlTestDatabaseFixtureTests
{
    [Fact]
    public void EnsureDedicatedDatabase_accepts_only_the_named_test_database()
    {
        MySqlTestDatabaseFixture.EnsureDedicatedDatabase(
            "Server=localhost;Database=adnc_infra_efcore_mysql_tests;");
    }

    [Theory]
    [InlineData("Server=localhost;Database=production;")]
    [InlineData("Server=localhost;")]
    public void EnsureDedicatedDatabase_rejects_other_or_unspecified_databases(string connectionString)
    {
        Assert.Throws<InvalidOperationException>(
            () => MySqlTestDatabaseFixture.EnsureDedicatedDatabase(connectionString));
    }
}
