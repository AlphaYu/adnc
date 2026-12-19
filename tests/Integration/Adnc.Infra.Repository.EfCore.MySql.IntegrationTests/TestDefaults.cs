namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

internal static class TestDefaults
{
    public const string MySqlRegistrationConnectionString = "Server=localhost;Database=adnc_infra_efcore_mysql_tests;";

    public const string MySqlIntegrationConnectionStringEnvironmentVariable = "ADNC_MYSQL_TEST_CONNECTION_STRING";

    public const string MySqlIntegrationDatabaseName = "adnc_infra_efcore_mysql_tests";

    public static string? MySqlIntegrationConnectionString
        => Environment.GetEnvironmentVariable(MySqlIntegrationConnectionStringEnvironmentVariable);

    public static Operater CreateOperater()
        => new()
        {
            Id = 99,
            Account = "tester",
            Name = "tester"
        };
}
