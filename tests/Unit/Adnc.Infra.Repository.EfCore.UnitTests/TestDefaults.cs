namespace Adnc.Infra.Repository.EfCore.UnitTests;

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
