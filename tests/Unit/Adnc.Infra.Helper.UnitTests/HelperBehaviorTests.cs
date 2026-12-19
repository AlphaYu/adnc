using System.Security.Cryptography;
using System.Text;
using Adnc.Infra.Helper;
using Adnc.Shared.Remote.Handlers.Token;

namespace Adnc.Infra.Helper.UnitTests;

public sealed class HelperBehaviorTests
{
    private const string AesKey = "0123456789abcdef0123456789abcdef";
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
    public void Aes_rejects_keys_that_would_be_truncated()
    {
        var invalidAesKey = new string('\u4e2d', 16) + new string('a', 16);
        Assert.Throws<ArgumentException>(() => InfraHelper.Encrypt.AESEncrypt("message", invalidAesKey));
    }

    [Fact]
    public void Keys_with_valid_multibyte_utf8_lengths_round_trip()
    {
        var key = new string('\u4e2d', 8) + "12345678";
        Assert.Equal("message", InfraHelper.Encrypt.AESDecrypt(InfraHelper.Encrypt.AESEncrypt("message", key), key));
    }

    [Fact]
    public void Encryption_rejects_invalid_unicode_key_material()
    {
        var invalidKey = new string('a', 29) + '\ud800';
        Assert.Throws<ArgumentException>(() => InfraHelper.Encrypt.AESEncrypt("message", invalidKey));
    }
}
