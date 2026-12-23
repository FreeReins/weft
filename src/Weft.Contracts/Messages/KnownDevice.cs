namespace Weft.Contracts.Messages;

/// <summary>
/// The account a browser signed in to before, from its known-device cookie, and the session version it signed in
/// with. A password change or signing out everywhere raises the account's version, so older devices stop counting.
/// </summary>
/// <param name="UserId">The account the device signed in to.</param>
/// <param name="SessionVersion">The account's session version when it did.</param>
public sealed record KnownDevice(Guid UserId, int SessionVersion);
