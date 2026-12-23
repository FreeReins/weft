using System.Text.RegularExpressions;
using Weft.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Services;
using Weft.Utilities;

namespace Weft.Accounts.Engines;

/// <summary>Checks on setup, accounts and passwords.</summary>
internal sealed class AccountValidationEngine(IAccountAccess accounts)
{
    public const int MinimumPasswordLength = 8;

    public const int DisplayNameLength = 100;

    private static readonly Regex ValidUsername = new("^[a-z0-9._-]{3,32}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public async Task<UserAccount> UserAsync(Guid id, CancellationToken cancellationToken) =>
        (await accounts.FindUserAsync(id, cancellationToken)).OrNotFound("That account no longer exists.");

    public async Task SetupIsOpenAsync(CancellationToken cancellationToken)
    {
        Rule.NoConflict(await accounts.AnyUsersAsync(cancellationToken), "Weft is already set up. Sign in instead.");
    }

    /// <summary>Checks the details for a new account and returns its normalized username.</summary>
    public async Task<string> NewAccountAsync(NewAccount account, CancellationToken cancellationToken)
    {
        var username = account.Username.NormalizeUsername();
        Rule.Require(
            ValidUsername.IsMatch(username),
            "A username needs 3 to 32 characters: letters, numbers, dots, dashes or underscores.");
        Rule.Require(
            (account.DisplayName ?? string.Empty).Trim().Length <= DisplayNameLength,
            $"A display name can have at most {DisplayNameLength} characters.");

        Password(account.Password);
        Rule.NoConflict(
            await accounts.FindUserByUsernameAsync(username, cancellationToken) is not null,
            $"The username {username} is already taken. Pick another one.");

        return username;
    }

    public string Password(string? password)
    {
        Rule.Require(
            (password ?? string.Empty).Length >= MinimumPasswordLength,
            $"A password needs at least {MinimumPasswordLength} characters.");
        return password!;
    }
}
