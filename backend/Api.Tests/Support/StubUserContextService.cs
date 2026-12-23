using Api.Services;
using Logic.Models;
using Logic.Utils;

namespace Api.Tests.Support;

public sealed class StubUserContextService : IUserContextService
{
    private readonly Guid _userId;
    private readonly User? _user;

    public StubUserContextService(Guid userId)
    {
        _userId = userId;
    }

    public StubUserContextService(User user)
    {
        _userId = user.Id;
        _user = user;
    }

    public Result<Guid> GetUserId() => Result<Guid>.Success(_userId);

    public Task<Result<User>> GetUserAsync() =>
        Task.FromResult(Result<User>.Success(_user ?? new User { Id = _userId }));
}

public sealed class FailingUserContextService : IUserContextService
{
    public Result<Guid> GetUserId() => Result<Guid>.Failure("Unauthorized");

    public Task<Result<User>> GetUserAsync() =>
        Task.FromResult(Result<User>.Failure("Unauthorized"));
}
