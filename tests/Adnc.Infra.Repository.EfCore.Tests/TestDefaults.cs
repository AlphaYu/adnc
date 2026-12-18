namespace Adnc.Infra.Repository.EfCore.Tests;

internal static class TestDefaults
{
    public static Operater CreateOperater()
        => new()
        {
            Id = 99,
            Account = "tester",
            Name = "tester"
        };
}
