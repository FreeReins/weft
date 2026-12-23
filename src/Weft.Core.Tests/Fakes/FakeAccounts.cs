using Weft.ResourceAccess.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Services;

namespace Weft.Core.Tests.Fakes;

internal sealed class FakeAccounts : IAccountAccess
{
    public List<UserAccount> Users { get; } = [];

    public UserAccount User(string username) => Users.Single(u => u.Username == username);

    public Task<bool> AnyUsersAsync(CancellationToken cancellationToken) => Task.FromResult(Users.Count > 0);

    public Task<UserAccount?> FindUserAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id) is { } row ? Copies.Of(row) : null);

    public Task<UserAccount?> FindUserByUsernameAsync(string username, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Username == username) is { } row ? Copies.Of(row) : null);

    public Task SaveUserAsync(UserAccount user, CancellationToken cancellationToken)
    {
        Users.RemoveAll(u => u.Id == user.Id);
        Users.Add(Copies.Of(user));
        return Task.CompletedTask;
    }

    public Task<SignInAttempt> CountSignInAttemptAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var user = Users.FirstOrDefault(u => u.Id == userId);
        if (user is null || user.LockedUntil > now)
        {
            return Task.FromResult(new SignInAttempt(null, user?.LockedUntil));
        }

        user.FailedSignIns = user.LockedUntil is null ? user.FailedSignIns + 1 : 1;
        user.LockedUntil = null;
        return Task.FromResult(new SignInAttempt(user.FailedSignIns, null));
    }

    public Task ClearSignInAttemptsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (var user in Users.Where(u => u.Id == userId))
        {
            user.FailedSignIns = 0;
            user.LockedUntil = null;
        }

        return Task.CompletedTask;
    }

    public Task LockAsync(Guid userId, DateTimeOffset until, CancellationToken cancellationToken)
    {
        foreach (var user in Users.Where(u => u.Id == userId))
        {
            user.LockedUntil = until;
        }

        return Task.CompletedTask;
    }
}
