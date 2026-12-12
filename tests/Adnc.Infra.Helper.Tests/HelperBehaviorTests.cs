using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Adnc.Infra.Helper;
using Adnc.Shared.Remote.Handlers.Token;

namespace Adnc.Infra.Helper.Tests;

public sealed class HelperBehaviorTests
{
    private const string AesKey = "0123456789abcdef0123456789abcdef";
    private const string AesIv = "0123456789abcdef";
    private const string DesKey = "abcdefghijklmnopqrstuvwx";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DesDecrypt_reads_the_entire_plaintext(bool useIv)
    {
        var plaintext = Enumerable.Range(0, 100).Select(i => (byte)i).ToArray();
        var encrypted = useIv
            ? InfraHelper.Encrypt.DESEncrypt(plaintext, DesKey, "12345678")
            : InfraHelper.Encrypt.DESEncrypt(plaintext, DesKey);

        var decrypted = useIv
            ? InfraHelper.Encrypt.DESDecrypt(encrypted, DesKey, "12345678")
            : InfraHelper.Encrypt.DESDecrypt(encrypted, DesKey);

        Assert.Equal(plaintext, decrypted);
        Assert.ThrowsAny<CryptographicException>(() =>
        {
            if (useIv)
            {
                InfraHelper.Encrypt.DESDecrypt(encrypted[..^1], DesKey, "12345678");
            }
            else
            {
                InfraHelper.Encrypt.DESDecrypt(encrypted[..^1], DesKey);
            }
        });
    }

    [Fact]
    public void Aes_without_iv_authenticates_ciphertext_and_uses_fresh_nonces()
    {
        const string plaintext = "authenticated message";
        var first = InfraHelper.Encrypt.AESEncrypt(plaintext, AesKey);
        var second = InfraHelper.Encrypt.AESEncrypt(plaintext, AesKey);
        Assert.NotEqual(first, second);
        Assert.Equal(plaintext, InfraHelper.Encrypt.AESDecrypt(first, AesKey));

        var bytes = Convert.FromBase64String(first);
        bytes[^1] ^= 1;
        Assert.ThrowsAny<CryptographicException>(() =>
            InfraHelper.Encrypt.AESDecrypt(Convert.ToBase64String(bytes), AesKey));
    }

    [Fact]
    public void Basic_tokens_round_trip_and_reject_modified_ciphertext()
    {
        var options = new BasicOptions { UserName = "service", Password = AesKey };
        var token = BasicTokenValidator.PackToBase64(42, options);
        var result = BasicTokenValidator.UnPackFromBase64(token, options);
        Assert.True(result.IsSuccessful);
        Assert.Equal(42, result.UserId);
        Assert.Equal(options.UserName, result.UserName);

        var contents = Encoding.UTF8.GetString(Convert.FromBase64String(token)).Split(':');
        var ciphertext = Convert.FromBase64String(contents[1]);
        ciphertext[^1] ^= 1;
        var modified = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{contents[0]}:{Convert.ToBase64String(ciphertext)}"));
        Assert.False(BasicTokenValidator.UnPackFromBase64(modified, options).IsSuccessful);
    }

    [Fact]
    public void Aes_with_iv_reports_decryption_errors()
    {
        var encrypted = InfraHelper.Encrypt.AESEncrypt(Encoding.UTF8.GetBytes("message"), AesKey, AesIv)!;
        Assert.ThrowsAny<CryptographicException>(() =>
            InfraHelper.Encrypt.AESDecrypt(encrypted[..^1], AesKey, AesIv));
    }

    [Fact]
    public void Encryption_rejects_keys_and_ivs_that_would_be_truncated()
    {
        var invalidAesKey = new string('\u4e2d', 16) + new string('a', 16);
        var invalidDesKey = new string('\u4e2d', 12) + new string('a', 12);
        var invalidIv = new string('\u4e2d', 8) + new string('a', 8);

        Assert.Throws<ArgumentException>(() => InfraHelper.Encrypt.AESEncrypt("message", invalidAesKey));
        Assert.Throws<ArgumentException>(() => InfraHelper.Encrypt.AESEncrypt("message", AesKey, invalidIv));
        Assert.Throws<ArgumentException>(() => InfraHelper.Encrypt.DESEncrypt("message", invalidDesKey));
    }

    [Fact]
    public void Generated_symmetric_keys_and_ivs_work_with_their_encryptors()
    {
        var aes = InfraHelper.Encrypt.CreateAesKey();
        Assert.Equal(32, Encoding.UTF8.GetByteCount(aes.Key));
        Assert.Equal(16, Encoding.UTF8.GetByteCount(aes.IV));
        var encrypted = InfraHelper.Encrypt.AESEncrypt("message", aes.Key, aes.IV);
        Assert.Equal("message", InfraHelper.Encrypt.AESDecrypt(encrypted, aes.Key, aes.IV));

        var desKey = InfraHelper.Encrypt.CreateDesKey();
        var desIv = InfraHelper.Encrypt.CreateDesIv();
        Assert.Equal(24, Encoding.UTF8.GetByteCount(desKey));
        Assert.Equal(8, Encoding.UTF8.GetByteCount(desIv));
        var plaintext = Encoding.UTF8.GetBytes("message");
        var desEncrypted = InfraHelper.Encrypt.DESEncrypt(plaintext, desKey, desIv);
        Assert.Equal(plaintext, InfraHelper.Encrypt.DESDecrypt(desEncrypted, desKey, desIv));
    }

    [Fact]
    public void Keys_with_valid_multibyte_utf8_lengths_round_trip()
    {
        var key = new string('\u4e2d', 8) + "12345678";
        var iv = new string('\u4e2d', 4) + "1234";
        var ciphertext = InfraHelper.Encrypt.AESEncrypt("message", key, iv);
        Assert.Equal("message", InfraHelper.Encrypt.AESDecrypt(ciphertext, key, iv));
        Assert.Equal("message", InfraHelper.Encrypt.AESDecrypt(InfraHelper.Encrypt.AESEncrypt("message", key), key));
    }

    [Fact]
    public void Encryption_rejects_invalid_unicode_key_material()
    {
        var invalidKey = new string('a', 29) + '\ud800';
        Assert.Throws<ArgumentException>(() => InfraHelper.Encrypt.AESEncrypt("message", invalidKey));
    }

    [Fact]
    public void RsaFromPem_accepts_pkcs1_and_spki_public_keys()
    {
        using var original = RSA.Create(2048);
        using var pkcs1 = InfraHelper.Encrypt.RSAFromPem(original.ExportRSAPublicKeyPem());
        using var spki = InfraHelper.Encrypt.RSAFromPem(original.ExportSubjectPublicKeyInfoPem());
        using var pkcs1Private = InfraHelper.Encrypt.RSAFromPem(original.ExportRSAPrivateKeyPem());
        using var pkcs8Private = InfraHelper.Encrypt.RSAFromPem(original.ExportPkcs8PrivateKeyPem());
        Assert.Equal(original.ExportRSAPublicKey(), pkcs1.ExportRSAPublicKey());
        Assert.Equal(original.ExportRSAPublicKey(), spki.ExportRSAPublicKey());
        Assert.Equal(original.ExportRSAPrivateKey(), pkcs1Private.ExportRSAPrivateKey());
        Assert.Equal(original.ExportRSAPrivateKey(), pkcs8Private.ExportRSAPrivateKey());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Pem_export_encodes_leading_zero_private_parameters_canonically(bool isPkcs8)
    {
        using var original = RSA.Create(2048);
        using var padded = new PaddedPrivateRsa(original);
        var provider = typeof(InfraHelper).Assembly.GetType("Adnc.Infra.Helper.Internal.Encrypt.Shared.RsaProvider")!;
        var export = provider.GetMethod("ToPem", BindingFlags.Static | BindingFlags.NonPublic)!;
        var pem = (string)export.Invoke(null, new object[] { padded, true, isPkcs8 })!;
        using var imported = RSA.Create();
        imported.ImportFromPem(pem);
        Assert.Equal(original.ExportRSAPrivateKey(), imported.ExportRSAPrivateKey());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Generated_pem_keys_round_trip(bool isPkcs8)
    {
        var (publicPem, privatePem) = InfraHelper.Encrypt.RSAToPem(isPkcs8);
        using var publicKey = InfraHelper.Encrypt.RSAFromPem(publicPem);
        using var privateKey = InfraHelper.Encrypt.RSAFromPem(privatePem);
        Assert.Equal(publicKey.ExportRSAPublicKey(), privateKey.ExportRSAPublicKey());
    }

    [Theory]
    [InlineData(17)]
    [InlineData(47)]
    public void Machine_keys_have_the_requested_odd_length(int length)
    {
        Assert.Equal(length, InfraHelper.Encrypt.CreateDecryptionKey(length).Length);
    }

    [Fact]
    public void Validation_machine_keys_have_the_requested_odd_length()
    {
        Assert.Equal(49, InfraHelper.Encrypt.CreateValidationKey(49).Length);
    }

    private sealed class PaddedPrivateRsa(RSA inner) : RSA
    {
        public override string? KeyExchangeAlgorithm => inner.KeyExchangeAlgorithm;
        public override string SignatureAlgorithm => inner.SignatureAlgorithm;
        public override int KeySize { get => inner.KeySize; set => inner.KeySize = value; }

        public override RSAParameters ExportParameters(bool includePrivateParameters)
        {
            var parameters = inner.ExportParameters(includePrivateParameters);
            if (includePrivateParameters)
            {
                parameters.DP = [0, 0, .. parameters.DP!];
            }
            return parameters;
        }

        public override void ImportParameters(RSAParameters parameters) => throw new NotSupportedException();
    }
}
