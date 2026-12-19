using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Adnc.Shared.WebApi.Authentication.Processors;

namespace Adnc.Shared.WebApi.UnitTests;

public sealed class AuthenticationProcessorTests
{
    [Fact]
    public async Task ValidateAsync_uses_server_role_ids_instead_of_token_role_ids()
    {
        var processor = new TestAuthenticationProcessor();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.NameId, "42"),
            new Claim(JwtRegisteredClaimNames.Jti, "session-version"),
            new Claim("roleids", "999")
        ], "Bearer"));

        var result = await processor.ValidateAsync(principal);

        Assert.NotEmpty(result.Claims);
        Assert.Equal(new long[] { 10, 20 }, result.RoleIds);
    }

    private sealed class TestAuthenticationProcessor : AbstractAuthenticationProcessor
    {
        protected override Task<(string? ValidationVersion, bool Status, long[] RoleIds)> GetValidatedInfoAsync(long userId)
            => Task.FromResult<(string?, bool, long[])>(("session-version", true, [10, 20]));
    }
}
