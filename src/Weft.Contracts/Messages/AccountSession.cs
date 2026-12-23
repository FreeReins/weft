namespace Weft.Contracts.Messages;

/// <summary>An account that has just signed in, or been created or changed in a way that starts a new session.</summary>
/// <param name="User">The account, as shown to people.</param>
/// <param name="Session">What the new sign-in cookie holds.</param>
public sealed record AccountSession(UserResponse User, SessionInfo Session);
