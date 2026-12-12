namespace Adnc.Infra.Helper.Internal.Encrypt.Shared;

internal sealed class RsaProvider
{
    internal static RSA FromPem(string pem)
    {
        var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pem);
            return rsa;
        }
        catch
        {
            rsa.Dispose();
            throw;
        }
    }

    internal static string ToPem(RSA rsa, bool includePrivateParameters, bool isPKCS8 = false)
    {
        if (!includePrivateParameters)
        {
            return rsa.ExportSubjectPublicKeyInfoPem();
        }

        return isPKCS8 ? rsa.ExportPkcs8PrivateKeyPem() : rsa.ExportRSAPrivateKeyPem();
    }
}
