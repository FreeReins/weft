using Weft.Accounts.Engines;
using Weft.Accounts.Mapping;
using Weft.Contracts.Messages;
using Weft.Contracts.Services;
using Weft.ResourceAccess.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Services;
using Weft.Utilities;

namespace Weft.Accounts.Managers;

/// <inheritdoc cref="IAccountManager"/>
internal sealed class AccountManager(
    IAccountAccess accounts,
    IWorkspaceAccess workspaces,
    IMessageAccess messages,
    AccountValidationEngine accountValidation,
    SecurityEngine security,
    IPasswordHasher passwords,
    SetupLock setupLock,
    TimeProvider clock) : IAccountManager
{
    /// <summary>The name every personal workspace starts with.</summary>
    public const string PersonalWorkspaceName = "Personal";

    public async Task<SessionResponse> DescribeSessionAsync(Guid? userId, CancellationToken cancellationToken)
    {
        UserAccount? user = null;
        if (userId is Guid id)
        {
            user = await accounts.FindUserAsync(id, cancellationToken);
        }

        return new SessionResponse(!await accounts.AnyUsersAsync(cancellationToken), user?.ToResponse());
    }

    public async Task<SessionInfo?> FindSessionAsync(Guid userId, CancellationToken cancellationToken) =>
        (await accounts.FindUserAsync(userId, cancellationToken))?.ToSession();

    public async Task<AccountSession> CreateFirstAdminAsync(NewAccount account, CancellationToken cancellationToken)
    {
        // One setup at a time, from the check to the commit, so only one first admin is ever made.
        using var setup = await setupLock.TakeAsync(cancellationToken);
        await accountValidation.SetupIsOpenAsync(cancellationToken);
        var username = await accountValidation.NewAccountAsync(account, cancellationToken);
        var now = clock.GetUtcNow();
        var user = new UserAccount
        {
            Username = username,
            DisplayName = string.IsNullOrWhiteSpace(account.DisplayName) ? username : account.DisplayName.Trim(),
            PasswordHash = passwords.Hash(account.Password),
            IsAdmin = true,
            CreatedAt = now,
        };
        await accounts.SaveUserAsync(user, cancellationToken);
        await AddPersonalWorkspaceAsync(user, now, cancellationToken);
        await messages.CommitAsync(cancellationToken);
        return user.ToAccountSession();
    }

    public async Task<AccountSession> SignInAsync(SignInRequest request, KnownDevice? knownDevice, CancellationToken cancellationToken)
    {
        // Every refusal says the same and checks a password once, so the message never shows whether the username
        // exists or the account is locked. The time mostly doesn't either: an existing account also costs a couple of
        // quick database updates, a small difference next to hashing the password.
        var password = request.Password ?? string.Empty;
        var refused = Rule.SignInRefused(security.RefusedMessage());
        var user = await accounts.FindUserByUsernameAsync(request.Username.NormalizeUsername(), cancellationToken);
        if (user is null)
        {
            passwords.VerifyNothing(password);
            throw refused;
        }

        // A device the account signed in on before isn't locked out: the lockout is for strangers guessing passwords,
        // who could otherwise keep the owner out for as long as they liked. Its wrong passwords aren't counted
        // either; the limit on sign-ins from one address still applies. A device from before the last password change
        // or "sign out everywhere" no longer counts.
        if (knownDevice is not null && knownDevice.UserId == user.Id && knownDevice.SessionVersion == user.SessionVersion)
        {
            return passwords.Verify(user.PasswordHash, password) ? user.ToAccountSession() : throw refused;
        }

        var now = clock.GetUtcNow();
        if (security.IsLocked(user, now))
        {
            passwords.VerifyNothing(password);
            throw refused;
        }

        // The attempt is counted in the database before the password is checked, so many sign-ins sent at once
        // can't check more passwords between them than the rules allow. These counters don't wait for a commit.
        var attempt = await accounts.CountSignInAttemptAsync(user.Id, now, cancellationToken);
        if (attempt.Number is not int number)
        {
            passwords.VerifyNothing(password);
            throw refused;
        }

        // The lock is saved even if the request is cancelled: a count past the limit with no lock would refuse every
        // later attempt without ever unlocking.
        if (security.IsPastLimit(number) && security.LockAfterWrongPassword(number, now) is DateTimeOffset pastLimitUntil)
        {
            // The account was unlocked when this was counted, so the attempt that reached the limit may have been cut
            // short before it locked the account. Lock it now, so counting starts again once the lock ends.
            await accounts.LockAsync(user.Id, pastLimitUntil, CancellationToken.None);
            passwords.VerifyNothing(password);
            throw refused;
        }

        if (passwords.Verify(user.PasswordHash, password))
        {
            await accounts.ClearSignInAttemptsAsync(user.Id, cancellationToken);
            return user.ToAccountSession();
        }

        if (security.LockAfterWrongPassword(number, now) is DateTimeOffset lockedUntil)
        {
            await accounts.LockAsync(user.Id, lockedUntil, CancellationToken.None);
        }

        throw refused;
    }

    public async Task<AccountSession> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await accountValidation.UserAsync(userId, cancellationToken);
        Rule.Require(passwords.Verify(user.PasswordHash, request.CurrentPassword ?? string.Empty), "The current password isn't right.");

        security.SetPassword(user, passwords.Hash(accountValidation.Password(request.NewPassword)));
        await accounts.SaveUserAsync(user, cancellationToken);
        // Sign-ins counted since the user was read changed the row behind this copy, so the copy's cleared counters
        // may look unchanged and not be written. Clear them in the database itself.
        await accounts.ClearSignInAttemptsAsync(user.Id, cancellationToken);
        await messages.CommitAsync(cancellationToken);
        return user.ToAccountSession();
    }

    public async Task<AccountSession> SignOutEverywhereAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await accountValidation.UserAsync(userId, cancellationToken);
        security.EndSessions(user);
        await accounts.SaveUserAsync(user, cancellationToken);
        await messages.CommitAsync(cancellationToken);
        return user.ToAccountSession();
    }

    public async Task<IReadOnlyList<WorkspaceResponse>> ListWorkspacesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var memberships = await workspaces.ListMembershipsAsync(userId, cancellationToken);
        var roles = memberships.ToDictionary(member => member.WorkspaceId, member => member.Role);
        var found = await workspaces.FindWorkspacesAsync(roles.Keys, cancellationToken);
        return found
            .OrderBy(workspace => workspace.Kind == WorkspaceKind.Personal ? 0 : 1)
            .ThenBy(workspace => workspace.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(workspace => workspace.ToResponse(roles[workspace.Id]))
            .ToList();
    }

    private async Task AddPersonalWorkspaceAsync(UserAccount user, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var workspace = new Workspace { Name = PersonalWorkspaceName, Kind = WorkspaceKind.Personal, CreatedAt = now };
        await workspaces.SaveWorkspaceAsync(workspace, cancellationToken);
        await workspaces.SaveMemberAsync(
            new WorkspaceMember { WorkspaceId = workspace.Id, UserId = user.Id, Role = WorkspaceRole.Owner, JoinedAt = now },
            cancellationToken);
    }
}
