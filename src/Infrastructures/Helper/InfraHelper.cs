using Adnc.Infra.Helper.Internal.Encrypt;

namespace Adnc.Infra.Helper;

public static class InfraHelper
{
    private static readonly EncryptProivder _encypt = new();

    static InfraHelper()
    {
    }

    public static EncryptProivder Encrypt => _encypt;
}
