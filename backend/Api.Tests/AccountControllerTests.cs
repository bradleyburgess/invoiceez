using Api.Controllers;
using Api.DTOs;
using Api.DTOs.Account;
using Api.Services;
using Logic.Database;
using Logic.Models;
using Logic.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TestDatabase = Api.Tests.Support.TestDatabase;

namespace Api.Tests;

public class AccountControllerTests
{
    private static readonly Guid CurrentUserId = Support.TestDatabase.CurrentUserId;
    private static readonly Guid OtherUserId = Support.TestDatabase.OtherUserId;
    private const string CurrentPassword = Support.TestDatabase.SeedPassword;
    private const string NewPassword = "NewPassword1!";

    private static UserManager<User> CreateUserManager(AppDbContext context) =>
        Support.IdentityTestFactory.CreateUserManager(context);

    private static TokenService CreateTokenService(AppDbContext context) =>
        Support.IdentityTestFactory.CreateTokenService(context);

    private static AccountController CreateController(
        TestDatabase database,
        UserManager<User> userManager,
        ITokenService tokenService
    )
    {
        var currentUser = database.Context.Users.Find(CurrentUserId)!;
        var controller = new AccountController(
            database.Context,
            new Support.StubUserContextService(currentUser),
            userManager,
            tokenService,
            NullLogger<AccountController>.Instance
        );
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Cookie = "RefreshToken=raw-refresh-token";
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return controller;
    }

    private static UserChangePasswordRequestDto MakeDto(
        string currentPassword = CurrentPassword,
        string newPassword = NewPassword
    ) => new()
    {
        CurrentPassword = currentPassword,
        NewPassword = newPassword,
        ConfirmNewPassword = newPassword,
    };

    [Fact]
    public async Task ChangePassword_RevokesRefreshTokensAndClearsCookie()
    {
        await using var database = await TestDatabase.CreateAsync(seedPasswords: true);
        var userManager = CreateUserManager(database.Context);
        var currentUser = await database.Context.Users.SingleAsync(u => u.Id == CurrentUserId);
        var tokenService = CreateTokenService(database.Context);
        database.Context.RefreshTokens.AddRange(
            new RefreshToken
            {
                HashedToken = "current-user-token-1",
                UserId = CurrentUserId,
                ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
            },
            new RefreshToken
            {
                HashedToken = "current-user-token-2",
                UserId = CurrentUserId,
                ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
                IsRevoked = true,
            },
            new RefreshToken
            {
                HashedToken = "other-user-token",
                UserId = OtherUserId,
                ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
            }
        );
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database, userManager, tokenService);

        var result = await controller.ChangePassword(MakeDto());

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(ok.Value);
        Assert.Equal(ApiResponseCode.Ok, response.Code);
        Assert.True(await userManager.CheckPasswordAsync(currentUser, NewPassword));

        var currentUserTokens = await database.Context.RefreshTokens
            .AsNoTracking()
            .Where(rt => rt.UserId == CurrentUserId)
            .ToListAsync();
        Assert.All(currentUserTokens, token => Assert.True(token.IsRevoked));
        var otherUserToken = await database.Context.RefreshTokens
            .AsNoTracking()
            .SingleAsync(rt => rt.UserId == OtherUserId);
        Assert.False(otherUserToken.IsRevoked);

        var setCookie = Assert.Single(controller.HttpContext.Response.Headers.SetCookie);
        Assert.StartsWith("RefreshToken=;", setCookie);
        Assert.Contains("expires=", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_ReturnsBadRequestAndKeepsTokens()
    {
        await using var database = await TestDatabase.CreateAsync(seedPasswords: true);
        var userManager = CreateUserManager(database.Context);
        var tokenService = CreateTokenService(database.Context);
        database.Context.RefreshTokens.Add(new RefreshToken
        {
            HashedToken = "current-user-token",
            UserId = CurrentUserId,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
        });
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database, userManager, tokenService);

        var result = await controller.ChangePassword(MakeDto(currentPassword: "WrongPassword1!"));

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(badRequest.Value);
        Assert.Equal(ApiResponseCode.ValidationError, response.Code);
        Assert.NotNull(response.FormErrors);
        Assert.True(response.FormErrors!.ContainsKey("CurrentPassword"));

        var token = await database.Context.RefreshTokens.AsNoTracking().SingleAsync();
        Assert.False(token.IsRevoked);
    }

    [Fact]
    public async Task GetAccountInfo_ReturnsCurrentUser()
    {
        await using var database = await TestDatabase.CreateAsync(seedPasswords: true);
        var userManager = CreateUserManager(database.Context);
        var tokenService = CreateTokenService(database.Context);
        var controller = CreateController(database, userManager, tokenService);

        var result = await controller.GetAccountInfo();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<Api.DTOs.Auth.UserDto>>(ok.Value);
        Assert.Equal(CurrentUserId, response.Data!.Id);
        Assert.Equal("Current", response.Data.FirstName);
        Assert.Equal("User", response.Data.LastName);
        Assert.Equal("current@example.test", response.Data.Email);
    }

    [Fact]
    public async Task UpdateAccountInfo_UpdatesNamesEmailAndUserName()
    {
        await using var database = await TestDatabase.CreateAsync(seedPasswords: true);
        var userManager = CreateUserManager(database.Context);
        var tokenService = CreateTokenService(database.Context);
        var controller = CreateController(database, userManager, tokenService);
        var dto = new UserEditDto
        {
            FirstName = "Updated",
            LastName = "Person",
            Email = "updated@example.test",
        };

        var result = await controller.UpdateAccountInfo(dto);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<Api.DTOs.Auth.UserDto>>(ok.Value);
        Assert.Equal("Updated", response.Data!.FirstName);
        Assert.Equal("Person", response.Data.LastName);
        Assert.Equal("updated@example.test", response.Data.Email);
        var user = await database.Context.Users.SingleAsync(u => u.Id == CurrentUserId);
        Assert.Equal("Updated", user.FirstName);
        Assert.Equal("Person", user.LastName);
        Assert.Equal("updated@example.test", user.Email);
        Assert.Equal("updated@example.test", user.UserName);
    }

    [Fact]
    public async Task GetUpdateAndChangePassword_WhenUserCannotBeResolved_ReturnNotFound()
    {
        await using var database = await TestDatabase.CreateAsync(seedPasswords: true);
        var userManager = CreateUserManager(database.Context);
        var tokenService = CreateTokenService(database.Context);
        var controller = new AccountController(
            database.Context,
            new Support.FailingUserContextService(),
            userManager,
            tokenService,
            NullLogger<AccountController>.Instance
        );

        Assert.IsType<NotFoundObjectResult>((await controller.GetAccountInfo()).Result);
        Assert.IsType<NotFoundObjectResult>(
            (await controller.UpdateAccountInfo(new UserEditDto
            {
                FirstName = "Updated",
                LastName = "Person",
                Email = "updated@example.test",
            })).Result
        );
        Assert.IsType<NotFoundObjectResult>((await controller.ChangePassword(MakeDto())).Result);
    }

    [Fact]
    public async Task ChangePassword_WithWeakNewPassword_ReturnsNewPasswordErrorsAndKeepsTokens()
    {
        await using var database = await TestDatabase.CreateAsync(seedPasswords: true);
        var userManager = CreateUserManager(database.Context);
        var tokenService = CreateTokenService(database.Context);
        database.Context.RefreshTokens.Add(new RefreshToken
        {
            HashedToken = "current-user-token",
            UserId = CurrentUserId,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
        });
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database, userManager, tokenService);
        var weakPassword = "alllowercase1!";

        var result = await controller.ChangePassword(MakeDto(newPassword: weakPassword));

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(badRequest.Value);
        Assert.Equal(ApiResponseCode.ValidationError, response.Code);
        Assert.NotNull(response.FormErrors);
        Assert.True(response.FormErrors!.ContainsKey("NewPassword"));
        var token = await database.Context.RefreshTokens.AsNoTracking().SingleAsync();
        Assert.False(token.IsRevoked);
    }

    [Fact]
    public void GenerateAccessToken_IncludesSecurityStampClaim()
    {
        var user = new User
        {
            Id = CurrentUserId,
            Email = "current@example.test",
            UserName = "current@example.test",
            SecurityStamp = "test-security-stamp",
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT:Key"] = new string('k', 64),
                ["JWT:Issuer"] = "test-issuer",
                ["JWT:Audience"] = "test-audience",
            })
            .Build();
        var tokenService = new TokenService(
            null!,
            configuration,
            NullLogger<TokenService>.Instance,
            new Sha256HashingService()
        );

        var token = tokenService.GenerateAccessToken(user);

        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(token.Token);
        Assert.Equal("test-security-stamp", jwt.Claims.Single(c => c.Type == TokenService.SecurityStampClaim).Value);
    }

}
