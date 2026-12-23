using Weft.ResourceAccess.Contracts.Messages;

namespace Weft.ResourceAccess.Contracts.Services;

/// <summary>Stored accounts and their sign-in counters.</summary>
public interface IAccountAccess
{
    Task<bool> AnyUsersAsync(CancellationToken cancellationToken);

    Task<UserAccount?> FindUserAsync(Guid id, CancellationToken cancellationToken);

    /// <param name="username">The normalized (lower-case) sign-in name.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    Task<UserAccount?> FindUserByUsernameAsync(string username, CancellationToken cancellationToken);

    Task SaveUserAsync(UserAccount user, CancellationToken cancellationToken);

    // The three sign-in counters below change the database straight away, in one statement each, instead of at the
    // next commit. Sign-ins tried at the same moment then each see the others' attempts, so they can't check more
    // passwords between them than the lockout rules allow.

    /// <summary>
    /// Counts a sign-in attempt for an account that isn't locked, before its password is checked. A lockout that has
    /// run out is cleared, and counting starts again from one.
    /// </summary>
    Task<SignInAttempt> CountSignInAttemptAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Forgets the counted attempts and any lockout, after a successful sign-in.</summary>
    Task ClearSignInAttemptsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Refuses sign-in to the account until <paramref name="until"/>.</summary>
    Task LockAsync(Guid userId, DateTimeOffset until, CancellationToken cancellationToken);
}
