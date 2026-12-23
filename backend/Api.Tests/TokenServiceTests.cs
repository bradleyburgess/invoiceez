using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Api.Services;
using Logic.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests;

public class TokenServiceTests
{
    private static User CreateUser() => new()
    {
        Id = Support.TestDatabase.CurrentUserId,
        Email = "current@example.test",
        UserName = "current@example.test",
        SecurityStamp = "test-security-stamp",
    };

    [Fact]
    public void GenerateAccessToken_IncludesExpectedClaimsIssuerAudienceAndExpiry()
    {
        var service = Support.IdentityTestFactory.CreateTokenService(null!);
        var before = DateTime.UtcNow;
        var result = service.GenerateAccessToken(CreateUser());
        var after = DateTime.UtcNow;

        var jwt = new JwtSecurityTokenHandler { MapInboundClaims = false }.ReadJwtToken(result.Token);
        Assert.Equal(Support.TestDatabase.CurrentUserId.ToString(), jwt.Subject);
        Assert.Equal(
            Support.TestDatabase.CurrentUserId.ToString(),
            jwt.Claims.Single(c => c.Type == "nameid").Value
        );
        Assert.Equal("current@example.test", jwt.Claims.Single(c => c.Type == "email").Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Jti).Value));
        Assert.Equal(
            "test-security-stamp",
            jwt.Claims.Single(c => c.Type == TokenService.SecurityStampClaim).Value
        );
        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Equal("test-audience", Assert.Single(jwt.Audiences));
        Assert.InRange(result.ExpiresAtUtc, before.AddMinutes(14), after.AddMinutes(16));
    }

    [Fact]
    public async Task CreateRefreshToken_StoresOnlyHashAndReturnsRawToken()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var service = Support.IdentityTestFactory.CreateTokenService(database.Context);
        var before = DateTime.UtcNow;

        var result = await service.CreateRefreshToken(CreateUser());

        Assert.Equal(64, result.Token.Length);
        Assert.All(result.Token, character => Assert.True(char.IsAsciiLetterOrDigit(character)));
        var stored = await database.Context.RefreshTokens.SingleAsync();
        Assert.Equal(new Sha256HashingService().Hash(result.Token), stored.HashedToken);
        Assert.NotEqual(result.Token, stored.HashedToken);
        Assert.Equal(Support.TestDatabase.CurrentUserId, stored.UserId);
        Assert.False(stored.IsRevoked);
        Assert.InRange(stored.ExpiresAtUtc, before.AddDays(7).AddSeconds(-1), DateTime.UtcNow.AddDays(7).AddSeconds(1));
    }

    [Fact]
    public async Task GetRefreshTokenAsync_ReturnsValidToken()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var service = Support.IdentityTestFactory.CreateTokenService(database.Context);
        var created = await service.CreateRefreshToken(CreateUser());

        var result = await service.GetRefreshTokenAsync(created.Token);

        Assert.NotNull(result);
        Assert.Equal(Support.TestDatabase.CurrentUserId, result!.UserId);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("expired")]
    [InlineData("revoked")]
    public async Task GetRefreshTokenAsync_RejectsUnusableToken(string scenario)
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var hashing = new Sha256HashingService();
        const string rawToken = "stored-token";
        if (scenario != "unknown")
        {
            database.Context.RefreshTokens.Add(new RefreshToken
            {
                HashedToken = hashing.Hash(rawToken),
                UserId = Support.TestDatabase.CurrentUserId,
                ExpiresAtUtc = scenario == "expired" ? DateTime.UtcNow.AddMinutes(-1) : DateTime.UtcNow.AddDays(1),
                IsRevoked = scenario == "revoked",
            });
            await database.Context.SaveChangesAsync();
        }
        var service = Support.IdentityTestFactory.CreateTokenService(database.Context);

        Assert.Null(await service.GetRefreshTokenAsync(rawToken));
    }

    [Fact]
    public async Task RevokeRefreshTokenAsync_RevokesOnlySpecifiedToken()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var service = Support.IdentityTestFactory.CreateTokenService(database.Context);
        var first = await service.CreateRefreshToken(CreateUser());
        var second = await service.CreateRefreshToken(CreateUser());
        var firstEntity = await service.GetRefreshTokenAsync(first.Token);

        await service.RevokeRefreshTokenAsync(firstEntity!);

        var tokens = await database.Context.RefreshTokens.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
        Assert.True(tokens[0].IsRevoked);
        Assert.False(tokens[1].IsRevoked);
        Assert.Null(await service.GetRefreshTokenAsync(first.Token));
        Assert.NotNull(await service.GetRefreshTokenAsync(second.Token));
    }

    [Fact]
    public async Task RevokeAllRefreshTokensAsync_RevokesOnlyRequestedUsersTokens()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var service = Support.IdentityTestFactory.CreateTokenService(database.Context);
        await service.CreateRefreshToken(CreateUser());
        await service.CreateRefreshToken(CreateUser());
        await service.CreateRefreshToken(new User
        {
            Id = Support.TestDatabase.OtherUserId,
            Email = "other@example.test",
            UserName = "other@example.test",
        });
        var existing = await database.Context.RefreshTokens.FirstAsync();
        existing.IsRevoked = true;
        await database.Context.SaveChangesAsync();

        await service.RevokeAllRefreshTokensAsync(Support.TestDatabase.CurrentUserId);

        var tokens = await database.Context.RefreshTokens.AsNoTracking().ToListAsync();
        Assert.All(
            tokens.Where(t => t.UserId == Support.TestDatabase.CurrentUserId),
            token => Assert.True(token.IsRevoked)
        );
        Assert.False(tokens.Single(t => t.UserId == Support.TestDatabase.OtherUserId).IsRevoked);
    }
}
