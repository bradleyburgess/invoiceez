using System.Net;
using System.Net.Http.Json;
using Api.DTOs;
using Api.DTOs.Account;
using Api.DTOs.Auth;
using Api.IntegrationTests.Support;
using Logic.Database;
using Logic.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

public class AuthFlowTests(PostgreSqlContainerFixture postgres)
    : PostgreSqlIntegrationTestBase(postgres)
{
    [Fact]
    public async Task Registration_ReturnsTokensAndSecureCookie_AndTokenAuthorizesAccount()
    {
        var email = $"user-{Guid.NewGuid():N}@example.test";
        var response = await Client.PostJsonAsync(
            "/api/auth/register",
            new AuthRegisterRequestDto
            {
                Email = email,
                Password = IntegrationTestClient.Password,
                ConfirmPassword = IntegrationTestClient.Password,
                FirstName = "Registered",
                LastName = "Person",
            }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadApiAsync<AuthResponseDto>();
        Assert.Equal(ApiResponseCode.Ok, body.Code);
        Assert.False(string.IsNullOrWhiteSpace(body.Data!.Tokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(body.Data.Tokens.RefreshToken));
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("RefreshToken=", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=", cookie, StringComparison.OrdinalIgnoreCase);

        using var authorized = CreateAuthorizedClient(body.Data.Tokens.AccessToken);
        var accountResponse = await authorized.GetAsync("/api/account");
        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);
        var account = await accountResponse.ReadApiAsync<UserDto>();
        Assert.Equal(email, account.Data!.Email);

        await using var scope = CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await database.Users.AnyAsync(user => user.Email == email));
    }

    [Fact]
    public async Task Login_WithValidCredentialsReturnsTokens_AndInvalidCredentialsReturnUnauthorized()
    {
        var email = $"login-{Guid.NewGuid():N}@example.test";
        await Client.RegisterAsync(email);
        using var loginClient = CreateClient();

        var validResponse = await loginClient.PostJsonAsync(
            "/api/auth/login",
            new AuthLoginRequestDto { Email = email, Password = IntegrationTestClient.Password }
        );
        Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
        var valid = await validResponse.ReadApiAsync<AuthResponseDto>();
        Assert.False(string.IsNullOrWhiteSpace(valid.Data!.Tokens.AccessToken));

        var invalidResponse = await loginClient.PostJsonAsync(
            "/api/auth/login",
            new AuthLoginRequestDto { Email = email, Password = "WrongPassword1!" }
        );
        Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_RotatesTokenAndRejectsReuse()
    {
        var auth = await Client.RegisterAsync();

        async Task<HttpResponseMessage> RefreshWithBodyAsync(string token)
        {
            using var refreshClient = CreateClient();
            return await refreshClient.PostJsonAsync(
                "/api/auth/refresh-token",
                new AuthRefreshRequestDto { RefreshToken = token }
            );
        }

        var firstResponse = await RefreshWithBodyAsync(auth.Tokens.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var first = await firstResponse.ReadApiAsync<AuthResponseDto>();
        var replacement = first.Data!.Tokens.RefreshToken;
        Assert.NotEqual(auth.Tokens.RefreshToken, replacement);

        await using (var scope = CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tokens = await database.RefreshTokens
                .AsNoTracking()
                .Where(token => token.UserId == auth.User.Id)
                .ToListAsync();
            Assert.Equal(2, tokens.Count);
            Assert.Single(tokens, token => token.IsRevoked);
            Assert.Single(tokens, token => !token.IsRevoked);
        }

        var reuseResponse = await RefreshWithBodyAsync(auth.Tokens.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);

        var secondResponse = await RefreshWithBodyAsync(replacement);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_InvalidatesPreviousAccessToken()
    {
        var auth = await Client.RegisterAsync();
        using var authorized = CreateAuthorizedClient(auth.Tokens.AccessToken);
        const string newPassword = "NewStrongPass2!";

        var changeResponse = await authorized.PutJsonAsync(
            "/api/account/change-password",
            new UserChangePasswordRequestDto
            {
                CurrentPassword = IntegrationTestClient.Password,
                NewPassword = newPassword,
                ConfirmNewPassword = newPassword,
            }
        );
        Assert.Equal(HttpStatusCode.OK, changeResponse.StatusCode);

        var oldTokenResponse = await authorized.GetAsync("/api/account");
        Assert.Equal(HttpStatusCode.Unauthorized, oldTokenResponse.StatusCode);

        using var loginClient = CreateClient();
        var oldPasswordResponse = await loginClient.PostJsonAsync(
            "/api/auth/login",
            new AuthLoginRequestDto { Email = auth.User.Email, Password = IntegrationTestClient.Password }
        );
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordResponse.StatusCode);

        var newPasswordResponse = await loginClient.PostJsonAsync(
            "/api/auth/login",
            new AuthLoginRequestDto { Email = auth.User.Email, Password = newPassword }
        );
        Assert.Equal(HttpStatusCode.OK, newPasswordResponse.StatusCode);
    }

    [Fact]
    public async Task RegistrationAvailability_ReturnsConfiguredValue()
    {
        var response = await Client.GetAsync("/api/auth/check-registration-accepted");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await response.Content.ReadFromJsonAsync<bool>());
    }
}
