namespace Weft.Contracts;

/// <summary>The requested board, list, card or account doesn't exist.</summary>
public sealed class NotFoundException(string message) : WeftException(message);
