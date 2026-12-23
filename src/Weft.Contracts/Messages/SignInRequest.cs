namespace Weft.Contracts.Messages;

/// <summary>Sign in with a username and password.</summary>
/// <param name="Username">The name used to sign in, in any case.</param>
/// <param name="Password">The account's password.</param>
public sealed record SignInRequest(string Username, string Password);
