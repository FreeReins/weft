namespace Weft.Contracts;

/// <summary>The caller isn't signed in, or the sign-in details were wrong.</summary>
public sealed class NotSignedInException(string message) : WeftException(message);
