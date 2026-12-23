namespace Weft.Contracts.Messages;

/// <summary>Change your own password while signed in.</summary>
/// <param name="CurrentPassword">The password in use now.</param>
/// <param name="NewPassword">The new one, at least 8 characters.</param>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
