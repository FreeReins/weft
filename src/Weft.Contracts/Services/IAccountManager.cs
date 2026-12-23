using Weft.Contracts.Messages;

namespace Weft.Contracts.Services;

/// <summary>First-run setup, signing in, passwords and lockout, and the workspaces a person belongs to.</summary>
public interface IAccountManager
{
    /// <summary>Whether setup is needed and who is signed in.</summary>
    Task<SessionResponse> DescribeSessionAsync(Guid? userId, CancellationToken cancellationToken);

    /// <summary>The current state of an account, to check a sign-in cookie against. Null when it no longer exists.</summary>
    Task<SessionInfo?> FindSessionAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Creates the first account, as an admin, with its personal workspace. Refused once any account exists.</summary>
    /// <exception cref="ConflictException">Weft is already set up.</exception>
    /// <exception cref="RuleViolationException">The username or password doesn't meet the rules.</exception>
    Task<AccountSession> CreateFirstAdminAsync(NewAccount account, CancellationToken cancellationToken);

    /// <summary>
    /// Checks a username and password. Wrong passwords are counted, and too many in a row lock the account for a while.
    /// A device that signed in to the account before (<paramref name="knownDevice"/> names the account) isn't
    /// held up by the lockout and doesn't add to it, so someone guessing passwords can't lock the owner out. A device
    /// stops counting as known once the password changes or the account signs out everywhere.
    /// </summary>
    /// <param name="request">The username and password.</param>
    /// <param name="knownDevice">The account this device signed in to before, from its known-device cookie, or null.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <exception cref="NotSignedInException">The details are wrong, or the account is locked.</exception>
    Task<AccountSession> SignInAsync(SignInRequest request, KnownDevice? knownDevice, CancellationToken cancellationToken);

    /// <summary>Changes the signed-in person's own password. Their other sessions are signed out.</summary>
    /// <exception cref="RuleViolationException">The current password is wrong, or the new one is too short.</exception>
    Task<AccountSession> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);

    /// <summary>Ends every session the person has, on every device. The session returned is a new one, for the device that asked.</summary>
    Task<AccountSession> SignOutEverywhereAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>The workspaces the person belongs to: their personal one first, then teams by name.</summary>
    Task<IReadOnlyList<WorkspaceResponse>> ListWorkspacesAsync(Guid userId, CancellationToken cancellationToken);
}
