namespace Adnc.Infra.Helper.Internal.Encrypt;

public partial class EncryptProivder
{
    /// <summary>
    /// Encrypts a string with AES-GCM and a fresh random nonce.
    /// </summary>
    public string AESEncrypt(string data, string key)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(data);
        var keyBytes = GetUtf8Bytes(key, 32, nameof(key));
        var plaintext = Encoding.UTF8.GetBytes(data);
        const int nonceSize = 12;
        const int tagSize = 16;
        var result = new byte[nonceSize + tagSize + plaintext.Length];
        var nonce = result.AsSpan(0, nonceSize);
        var tag = result.AsSpan(nonceSize, tagSize);
        var ciphertext = result.AsSpan(nonceSize + tagSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(keyBytes, tagSize);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);
        return Convert.ToBase64String(result);
    }

    /// <summary>
    /// Decrypts a string previously encrypted with the AES-GCM overload.
    /// </summary>
    public string AESDecrypt(string data, string key)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(data);
        var keyBytes = GetUtf8Bytes(key, 32, nameof(key));
        var encrypted = Convert.FromBase64String(data);
        const int nonceSize = 12;
        const int tagSize = 16;
        if (encrypted.Length < nonceSize + tagSize)
        {
            throw new CryptographicException("Invalid AES-GCM ciphertext.");
        }

        var plaintext = new byte[encrypted.Length - nonceSize - tagSize];
        using var aes = new AesGcm(keyBytes, tagSize);
        aes.Decrypt(encrypted.AsSpan(0, nonceSize), encrypted.AsSpan(nonceSize + tagSize),
            encrypted.AsSpan(nonceSize, tagSize), plaintext);
        return Encoding.UTF8.GetString(plaintext);
    }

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
