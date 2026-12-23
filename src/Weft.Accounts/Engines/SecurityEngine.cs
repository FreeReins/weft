using Weft.ResourceAccess.Contracts.Messages;

namespace Weft.Accounts.Engines;

/// <summary>
/// The rules that keep accounts safe: counting wrong passwords, locking accounts, and ending sessions when a password
/// changes. Reads and saves nothing.
/// </summary>
internal sealed class SecurityEngine
{
    public const string WrongDetails = "That username and password don't match an account.";

    /// <summary>Wrong passwords in a row before an account is locked.</summary>
    public const int MaxFailedSignIns = 5;

    /// <summary>How long a locked account stays locked.</summary>
    public const int LockoutMinutes = 15;

    public bool IsLocked(UserAccount user, DateTimeOffset now) => user.LockedUntil is DateTimeOffset until && until > now;

    /// <summary>
    /// What a refused sign-in says, whatever the reason: no such account, a wrong password or a locked account. It is
    /// the same for all three, so sign-in can't be used to find out which usernames exist.
    /// </summary>
    public string RefusedMessage() =>
        $"{WrongDetails} After {MaxFailedSignIns} wrong passwords in a row an account is locked for {LockoutMinutes} minutes, except on devices that have signed in to it before.";

    /// <summary>
    /// True when attempt <paramref name="number"/> is past the limit. That happens when several sign-ins arrive at
    /// once: the earlier ones use up the attempts allowed, so this one's password isn't checked at all.
    /// </summary>
    public bool IsPastLimit(int number) => number > MaxFailedSignIns;

    /// <summary>When the account unlocks if attempt <paramref name="number"/> had a wrong password, or null if it stays unlocked.</summary>
    public DateTimeOffset? LockAfterWrongPassword(int number, DateTimeOffset now) =>
        number >= MaxFailedSignIns ? now + TimeSpan.FromMinutes(LockoutMinutes) : null;

    /// <summary>Sets a new password hash, clears any lockout and ends existing sessions.</summary>
    public void SetPassword(UserAccount user, string passwordHash)
    {
        user.PasswordHash = passwordHash;
        user.FailedSignIns = 0;
        user.LockedUntil = null;
        EndSessions(user);
    }

    /// <summary>Ends the account's sessions everywhere: each sign-in cookie made before stops working.</summary>
    public void EndSessions(UserAccount user) => user.SessionVersion++;
}
