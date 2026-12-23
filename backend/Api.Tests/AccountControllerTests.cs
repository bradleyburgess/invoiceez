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

namespace Api.Tests;

public class AccountControllerTests
{
    private static readonly Guid CurrentUserId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid OtherUserId = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private const string CurrentPassword = "CurrentPass1!";
    private const string NewPassword = "NewPassword1!";

    private static UserManager<User> CreateUserManager(AppDbContext context)
    {
        var identityOptions = new IdentityOptions();
        identityOptions.Password.RequireDigit = true;
        identityOptions.Password.RequireLowercase = true;
        identityOptions.Password.RequireNonAlphanumeric = true;
        identityOptions.Password.RequireUppercase = true;
        identityOptions.Password.RequiredLength = 12;
        identityOptions.Password.RequiredUniqueChars = 1;

        var store = new UserStore<User, IdentityRole<Guid>, AppDbContext, Guid>(context);
        return new UserManager<User>(
            store,
            Options.Create(identityOptions),
            new PasswordHasher<User>(),
            [new UserValidator<User>()],
            [new PasswordValidator<User>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<User>>.Instance
        );
    }

    private static TokenService CreateTokenService(AppDbContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT:Key"] = new string('k', 64),
                ["JWT:Issuer"] = "test-issuer",
                ["JWT:Audience"] = "test-audience",
            })
            .Build();
        return new TokenService(
            context,
            configuration,
            NullLogger<TokenService>.Instance,
            new Sha256HashingService()
        );
    }

    private static AccountController CreateController(
        TestDatabase database,
        UserManager<User> userManager,
        ITokenService tokenService
    )
    {
        var currentUser = database.Context.Users.Find(CurrentUserId)!;
        var controller = new AccountController(
            database.Context,
            new StubUserContextService(currentUser),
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
        await using var database = await TestDatabase.CreateAsync();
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
        await using var database = await TestDatabase.CreateAsync();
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

    private sealed class StubUserContextService(User user) : IUserContextService
    {
        public Result<Guid> GetUserId() => Result<Guid>.Success(user.Id);

        public Task<Result<User>> GetUserAsync() =>
            Task.FromResult(Result<User>.Success(user));
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        private TestDatabase(SqliteConnection connection, AppDbContext context)
        {
            _connection = connection;
            Context = context;
        }

        public AppDbContext Context { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new AppDbContext(options);
            await context.Database.EnsureCreatedAsync();

            var userManager = CreateUserManager(context);
            var currentUser = new User
            {
                Id = CurrentUserId,
                UserName = "current@example.test",
                Email = "current@example.test",
                FirstName = "Current",
                LastName = "User",
            };
            var otherUser = new User
            {
                Id = OtherUserId,
                UserName = "other@example.test",
                Email = "other@example.test",
                FirstName = "Other",
                LastName = "User",
            };
            Assert.True((await userManager.CreateAsync(currentUser, CurrentPassword)).Succeeded);
            Assert.True((await userManager.CreateAsync(otherUser, CurrentPassword)).Succeeded);

            return new TestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
