using Logic.Database;
using Logic.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests.Support;

public sealed class TestDatabase : IAsyncDisposable
{
    public static readonly Guid CurrentUserId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-4222-8222-222222222222");
    public const string SeedPassword = "CurrentPass1!";

    private readonly SqliteConnection _connection;

    private TestDatabase(SqliteConnection connection, AppDbContext context)
    {
        _connection = connection;
        Context = context;
    }

    public AppDbContext Context { get; }

    public static async Task<TestDatabase> CreateAsync(bool seedUsers = true, bool seedPasswords = false)
    {
        var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        if (seedUsers)
        {
            var users = new[]
            {
                TestData.CreateUser(CurrentUserId, "current@example.test", "Current"),
                TestData.CreateUser(OtherUserId, "other@example.test", "Other"),
            };
            if (seedPasswords)
            {
                var userManager = IdentityTestFactory.CreateUserManager(context);
                foreach (var user in users)
                {
                    var result = await userManager.CreateAsync(user, SeedPassword);
                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            string.Join(", ", result.Errors.Select(error => error.Description))
                        );
                    }
                }
            }
            else
            {
                context.Users.AddRange(users);
                await context.SaveChangesAsync();
            }
        }

        return new TestDatabase(connection, context);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
