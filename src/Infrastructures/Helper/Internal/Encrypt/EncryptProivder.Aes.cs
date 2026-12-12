using Adnc.Infra.Core.Guard;
using Adnc.Infra.Helper.Internal.Encrypt.Shared;

namespace Adnc.Infra.Helper.Internal.Encrypt;

public partial class EncryptProivder
{
    /// <summary>
    /// Creates an AES-256 key and a CBC initialization vector.
    /// </summary>
    public AESKey CreateAesKey() => new()
    {
        Key = CreateRandomString(32),
        IV = CreateRandomString(16)
    };

    /// <summary>
    /// Encrypts a string with AES-CBC and a 16-byte UTF-8 IV.
    /// </summary>
    public string AESEncrypt(string data, string key, string vector)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(data);
        return Convert.ToBase64String(AESEncrypt(Encoding.UTF8.GetBytes(data), key, vector));
    }

    /// <summary>
    /// Encrypts bytes with AES-CBC and a 16-byte UTF-8 IV.
    /// </summary>
    public byte[] AESEncrypt(byte[] data, string key, string vector)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        var keyBytes = GetUtf8Bytes(key, 32, nameof(key));
        var ivBytes = GetUtf8Bytes(vector, 16, nameof(vector));

        using var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        using var memory = new MemoryStream();
        using var encryptor = new CryptoStream(memory, aes.CreateEncryptor(keyBytes, ivBytes), CryptoStreamMode.Write);
        encryptor.Write(data);
        encryptor.FlushFinalBlock();
        return memory.ToArray();
    }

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
    /// Decrypts a string with AES-CBC and a 16-byte UTF-8 IV.
    /// </summary>
    public string AESDecrypt(string data, string key, string vector)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(data);
        return Encoding.UTF8.GetString(AESDecrypt(Convert.FromBase64String(data), key, vector));
    }

    /// <summary>
    /// Decrypts bytes with AES-CBC and a 16-byte UTF-8 IV.
    /// </summary>
    public byte[] AESDecrypt(byte[] data, string key, string vector)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        var keyBytes = GetUtf8Bytes(key, 32, nameof(key));
        var ivBytes = GetUtf8Bytes(vector, 16, nameof(vector));

        using var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        using var memory = new MemoryStream(data);
        using var decryptor = new CryptoStream(memory, aes.CreateDecryptor(keyBytes, ivBytes), CryptoStreamMode.Read);
        using var plaintext = new MemoryStream();
        decryptor.CopyTo(plaintext);
        return plaintext.ToArray();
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
}
