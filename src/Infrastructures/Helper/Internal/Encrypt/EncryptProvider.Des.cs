using Adnc.Infra.Core.Guard;

namespace Adnc.Infra.Helper.Internal.Encrypt;

public partial class EncryptProivder
{
    /// <summary>
    /// Create des key
    /// </summary>
    /// <returns></returns>
    public string CreateDesKey()
    {
        return CreateRandomString(24);
    }

    /// <summary>
    /// Create des iv
    /// </summary>
    /// <returns></returns>
    public string CreateDesIv()
    {
        return CreateRandomString(8);
    }

    /// <summary>
    /// DES encrypt
    /// </summary>
    /// <param name="data">Raw data</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <returns>Encrypted string</returns>
    public string DESEncrypt(string data, string key)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        var plainBytes = Encoding.UTF8.GetBytes(data);
        var encryptBytes = DESEncrypt(plainBytes, key, CipherMode.ECB);

        if (encryptBytes == null)
        {
            return string.Empty;
        }
        return Convert.ToBase64String(encryptBytes);
    }

    /// <summary>
    /// DES encrypt
    /// </summary>
    /// <param name="data">Raw data byte array</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <returns>Encrypted byte array</returns>
    public byte[] DESEncrypt(byte[] data, string key)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        return DESEncrypt(data, key, CipherMode.ECB);
    }

    /// <summary>
    /// DES encrypt
    /// </summary>
    /// <param name="data">Raw data byte array</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <param name="vector">IV,requires 8 bits</param>
    /// <returns>Encrypted byte array</returns>
    public byte[] DESEncrypt(byte[] data, string key, string vector)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(vector, nameof(vector));

        return DESEncrypt(data, key, CipherMode.CBC, vector);
    }

    /// <summary>
    /// DES encrypt
    /// </summary>
    /// <param name="data">Raw data</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <param name="cipherMode"><see cref="CipherMode"/></param>
    /// <param name="paddingMode"><see cref="PaddingMode"/> default is PKCS7</param>
    /// <param name="vector">IV,requires 8 bits</param>
    /// <returns>Encrypted byte array</returns>
    private static byte[] DESEncrypt(byte[] data, string key, CipherMode cipherMode, string vector = "", PaddingMode paddingMode = PaddingMode.PKCS7)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        using var Memory = new MemoryStream();
        using var des = TripleDES.Create();
        var plainBytes = data;
        var bKey = GetUtf8Bytes(key, 24, nameof(key));

        des.Mode = cipherMode;
        des.Padding = paddingMode;
        des.Key = bKey;

        if (cipherMode == CipherMode.CBC)
        {
            var bVector = GetUtf8Bytes(vector, 8, nameof(vector));
            des.IV = bVector;
        }

        using var cryptoStream = new CryptoStream(Memory, des.CreateEncryptor(), CryptoStreamMode.Write);
        try
        {
            cryptoStream.Write(plainBytes, 0, plainBytes.Length);
            cryptoStream.FlushFinalBlock();
            return Memory.ToArray();
        }
        catch (Exception)
        {
            throw;
        }
    }

    /// <summary>
    /// DES decrypt
    /// </summary>
    /// <param name="data">Encrypted data</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <returns>Decrypted string</returns>
    public string DESDecrypt(string data, string key)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        var encryptedBytes = Convert.FromBase64String(data);
        var bytes = DESDecrypt(encryptedBytes, key, CipherMode.ECB);

        if (bytes == null)
        {
            return string.Empty;
        }
        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>
    /// DES decrypt
    /// </summary>
    /// <param name="data">Encrypted data byte array</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <returns>Decrypted string</returns>
    public byte[] DESDecrypt(byte[] data, string key)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        return DESDecrypt(data, key, CipherMode.ECB);
    }

    /// <summary>
    /// DES encrypt
    /// </summary>
    /// <param name="data">Raw data byte array</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <param name="vector">IV,requires 8 bits</param>
    /// <returns>Encrypted byte array</returns>
    public byte[] DESDecrypt(byte[] data, string key, string vector)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(vector, nameof(vector));

        return DESDecrypt(data, key, CipherMode.CBC, vector);
    }

    /// <summary>
    /// DES decrypt
    /// </summary>
    /// <param name="data">Encrypted data</param>
    /// <param name="key">Key, requires 24 bits</param>
    /// <param name="cipherMode"><see cref="CipherMode"/></param>
    /// <param name="vector">Vector</param>
    /// <param name="paddingMode"><see cref="PaddingMode"/> default is PKCS7</param>
    /// <returns>Decrypted byte array</returns>
    private static byte[] DESDecrypt(byte[] data, string key, CipherMode cipherMode, string vector = "", PaddingMode paddingMode = PaddingMode.PKCS7)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(data, nameof(data));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        var encryptedBytes = data;
        var bKey = GetUtf8Bytes(key, 24, nameof(key));

        using var Memory = new MemoryStream(encryptedBytes);
        using var des = TripleDES.Create();
        des.Mode = cipherMode;
        des.Padding = paddingMode;
        des.Key = bKey;

        if (cipherMode == CipherMode.CBC)
        {
            var bVector = GetUtf8Bytes(vector, 8, nameof(vector));
            des.IV = bVector;
        }

        using var cryptoStream = new CryptoStream(Memory, des.CreateDecryptor(), CryptoStreamMode.Read);
        using var plaintext = new MemoryStream();
        cryptoStream.CopyTo(plaintext);
        return plaintext.ToArray();
    }
}
