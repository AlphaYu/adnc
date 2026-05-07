namespace Adnc.Infra.Repository.EfCore.MySql.Tests;

internal static class TestDefaults
{
    public const string MySqlConnectionString = "Server=127.0.0.1;Port=3306;Database=adnc_test;Uid=root;Pwd=123456;";

    public static Operater CreateOperater()
        => new()
        {
            Id = 99,
            Account = "tester",
            Name = "tester"
        };
}
