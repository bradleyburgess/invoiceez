using Api.Services;
using Logic.Database;
using Logic.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Api.Tests.Support;

public static class IdentityTestFactory
{
    public static UserManager<User> CreateUserManager(AppDbContext context)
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

    public static TokenService CreateTokenService(AppDbContext context)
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
}
