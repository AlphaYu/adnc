namespace Adnc.Infra.Helper.Internal.Encrypt;

public sealed partial class EncryptProivder
{
    internal EncryptProivder()
    {
    }

    private static string CreateRandomString(int length) =>
        RandomNumberGenerator.GetString("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", length);

    private static byte[] GetUtf8Bytes(string value, int length, string parameterName)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(value, parameterName);
        byte[] bytes;
        try
        {
            bytes = new UTF8Encoding(false, true).GetBytes(value);
        }
        catch (EncoderFallbackException ex)
        {
            throw new ArgumentException("The value must contain valid Unicode.", parameterName, ex);
        }
        if (bytes.Length != length)
        {
            throw new ArgumentException($"The UTF-8 encoded value must be exactly {length} bytes.", parameterName);
        }

        return bytes;
    }
}
