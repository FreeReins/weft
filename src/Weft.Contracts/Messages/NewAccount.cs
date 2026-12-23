namespace Weft.Contracts.Messages;

/// <summary>The details someone enters to create an account.</summary>
/// <param name="Username">The name used to sign in: 3 to 32 letters, numbers, dots, dashes or underscores.</param>
/// <param name="DisplayName">The name shown in the app; the username when blank.</param>
/// <param name="Password">At least 8 characters.</param>
public sealed record NewAccount(string Username, string DisplayName, string Password);
